using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

public interface IEsyaServisi
{
    Task<EsyaDetayDto> OlusturAsync(int kullaniciId, EsyaOlusturDto dto, IReadOnlyList<YuklenenDosya> fotograflar, CancellationToken ct = default);
    Task<SayfaliSonuc<EsyaOzetDto>> AraAsync(int kullaniciId, EsyaAramaKriteri kriter, CancellationToken ct = default);
    Task<IReadOnlyList<EsyaOzetDto>> BenimIlanlarimAsync(int kullaniciId, CancellationToken ct = default);
    Task<EsyaDetayDto> DetayAsync(int kullaniciId, int esyaId, bool yonetici, CancellationToken ct = default);
    Task<GizliAyrintiDto> GizliAyrintiAsync(int kullaniciId, int esyaId, CancellationToken ct = default);
    Task<FotografIcerigi> FotografAsync(int kullaniciId, int esyaId, int fotografId, bool yonetici, CancellationToken ct = default);
    Task SikayetEtAsync(int kullaniciId, int esyaId, string neden, CancellationToken ct = default);
    /// <summary>Bulan kişi: eşyayı kampüs güvenlik birimine bıraktığını işaretler.</summary>
    Task<EsyaDetayDto> GuvenligeBirakAsync(int kullaniciId, int esyaId, CancellationToken ct = default);
    /// <summary>İlan sahibi: Açık / Eşleşme Bulundu ilanını kapatır (ör. eşyasını kendisi buldu) → Kapatıldı.</summary>
    Task<EsyaDetayDto> KapatAsync(int kullaniciId, int esyaId, string neden, CancellationToken ct = default);
    /// <summary>İlan sahibi: başlık, açıklama, renk/marka, gizli ayrıntı ve harita konumunu düzenler (yazım hatası / eksik bilgi).</summary>
    Task<EsyaDetayDto> DuzenleAsync(int kullaniciId, int esyaId, EsyaDuzenleDto dto, CancellationToken ct = default);
    Task<IReadOnlyList<SozlukOgesiDto>> KategorilerAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SozlukOgesiDto>> KonumlarAsync(CancellationToken ct = default);
}

public sealed class EsyaServisi : IEsyaServisi
{
    private readonly IUnitOfWork _uow;
    private readonly IEslestirmeServisi _eslestirme;
    private readonly IBildirimServisi _bildirim;
    private readonly IFotografIsleyici _fotografIsleyici;
    private readonly IDosyaDeposu _depo;
    private readonly IKullaniciSorgulari _kullanicilar;
    private readonly TimeProvider _saat;
    private readonly IlanAyarlari _ayar;
    private readonly ILogger<EsyaServisi> _log;

    public EsyaServisi(IUnitOfWork uow, IEslestirmeServisi eslestirme, IBildirimServisi bildirim,
        IFotografIsleyici fotografIsleyici, IDosyaDeposu depo, IKullaniciSorgulari kullanicilar,
        TimeProvider saat, IOptions<IlanAyarlari> ayar, ILogger<EsyaServisi> log)
    {
        _uow = uow;
        _eslestirme = eslestirme;
        _bildirim = bildirim;
        _fotografIsleyici = fotografIsleyici;
        _depo = depo;
        _kullanicilar = kullanicilar;
        _saat = saat;
        _ayar = ayar.Value;
        _log = log;
    }

    public async Task<EsyaDetayDto> OlusturAsync(int kullaniciId, EsyaOlusturDto dto, IReadOnlyList<YuklenenDosya> fotograflar, CancellationToken ct = default)
    {
        // ---- Doğrulama ----
        if (!Enum.IsDefined(dto.Tur)) throw new IsKuraliHatasi("Geçersiz ilan türü.");
        if (fotograflar.Count > _ayar.MaksFotografSayisi)
            throw new IsKuraliHatasi($"En fazla {_ayar.MaksFotografSayisi} fotoğraf yükleyebilirsiniz.");

        string? gizli = null;
        if (dto.Tur == EsyaTuru.Bulunan)
        {
            if (fotograflar.Count == 0)
                throw new IsKuraliHatasi("Bulunan eşya kaydı için en az bir fotoğraf zorunludur.");
            gizli = dto.GizliAyrinti?.Trim();
            if (string.IsNullOrWhiteSpace(gizli) || gizli.Length < 3)
                throw new IsKuraliHatasi("Bulunan eşya için ilanda görünmeyecek bir gizli ayırt edici bilgi girmelisiniz.");
        }

        var bugun = TurkiyeSaati.Bugun(_saat);
        if (dto.OlayTarihi > bugun) throw new IsKuraliHatasi("Tarih ileri bir gün olamaz.");
        if (dto.OlayTarihi < bugun.AddDays(-_ayar.GecerlilikGun))
            throw new IsKuraliHatasi($"Tarih en fazla {_ayar.GecerlilikGun} gün öncesi olabilir.");

        if (!await _uow.Kategoriler.SorguIzlemesiz().AnyAsync(k => k.Id == dto.KategoriId && k.Aktif, ct))
            throw new IsKuraliHatasi("Geçersiz kategori.");
        if (!await _uow.Konumlar.SorguIzlemesiz().AnyAsync(k => k.Id == dto.KonumId && k.Aktif, ct))
            throw new IsKuraliHatasi("Geçersiz konum.");

        // ---- Fotoğrafları işle (tür/boyut kontrolü + EXIF silme) – veritabanına yazmadan önce ----
        var islenmis = new List<IslenmisFotograf>();
        foreach (var f in fotograflar)
            islenmis.Add(await _fotografIsleyici.IsleAsync(f.Icerik, f.Uzunluk, ct));

        // Haritadan konum: yalnızca ikisi birden gelirse kaydedilir (tek koordinat anlamsızdır).
        var haritaKonumuTam = dto.Enlem.HasValue && dto.Boylam.HasValue;
        double? enlem = haritaKonumuTam ? dto.Enlem : null;
        double? boylam = haritaKonumuTam ? dto.Boylam : null;

        var simdi = _saat.GetUtcNow().UtcDateTime;
        var esya = new Esya
        {
            Tur = dto.Tur,
            Baslik = TelefonMaskeleyici.Maskele(dto.Baslik.Trim()),
            Aciklama = TelefonMaskeleyici.Maskele(dto.Aciklama.Trim()),
            Renk = IstegeBagliMetin(dto.Renk),
            Marka = IstegeBagliMetin(dto.Marka),
            KategoriId = dto.KategoriId,
            KonumId = dto.KonumId,
            Enlem = enlem,
            Boylam = boylam,
            OlayTarihi = dto.OlayTarihi,
            GizliAyrinti = gizli is null ? null : TelefonMaskeleyici.Maskele(gizli),
            Durum = EsyaDurumu.Acik,
            KullaniciId = kullaniciId,
            OlusturmaTarihi = simdi
        };

        var kaydedilenDosyalar = new List<string>();
        try
        {
            var sira = 1;
            foreach (var f in islenmis)
            {
                var ad = await _depo.KaydetAsync(f.Veri, "jpg", ct);
                kaydedilenDosyalar.Add(ad);
                esya.Fotograflar.Add(new EsyaFotografi
                {
                    DosyaAdi = ad,
                    IcerikTuru = f.IcerikTuru,
                    BoyutBayt = f.Veri.LongLength,
                    Genislik = f.Genislik,
                    Yukseklik = f.Yukseklik,
                    Sira = sira++,
                    YuklemeTarihi = simdi
                });
            }

            await using var islem = await _uow.IslemBaslatAsync(ct);
            await _uow.Esyalar.EkleAsync(esya, ct);
            await _uow.KaydetAsync(ct);
            await _eslestirme.EslestirAsync(esya, ct);
            await islem.CommitAsync(ct);
        }
        catch
        {
            foreach (var ad in kaydedilenDosyalar) _depo.Sil(ad);
            throw;
        }

        _log.LogInformation("İlan {Id} oluşturuldu ({Tur}).", esya.Id, esya.Tur);
        return await DetayAsync(kullaniciId, esya.Id, yonetici: false, ct);
    }

    public async Task<SayfaliSonuc<EsyaOzetDto>> AraAsync(int kullaniciId, EsyaAramaKriteri kriter, CancellationToken ct = default)
    {
        var sonuc = await _uow.Esyalar.AraAsync(kriter, ct);
        return new SayfaliSonuc<EsyaOzetDto>(
            sonuc.Ogeler.Select(e => Donusturucu.Ozet(e, kullaniciId)).ToList(),
            sonuc.ToplamKayit, sonuc.Sayfa, sonuc.SayfaBoyutu);
    }

    public async Task<IReadOnlyList<EsyaOzetDto>> BenimIlanlarimAsync(int kullaniciId, CancellationToken ct = default)
    {
        var liste = await _uow.Esyalar.SorguIzlemesiz()
            .Include(e => e.Kategori).Include(e => e.Konum).Include(e => e.Fotograflar)
            .Where(e => e.KullaniciId == kullaniciId)
            .OrderByDescending(e => e.OlusturmaTarihi)
            .ToListAsync(ct);
        return liste.Select(e => Donusturucu.Ozet(e, kullaniciId)).ToList();
    }

    public async Task<EsyaDetayDto> DetayAsync(int kullaniciId, int esyaId, bool yonetici, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.SorguIzlemesiz()
                    .Include(x => x.Kategori).Include(x => x.Konum).Include(x => x.Fotograflar)
                    .FirstOrDefaultAsync(x => x.Id == esyaId, ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");

        var benim = e.KullaniciId == kullaniciId;
        if (e.YayindanKaldirildi && !benim && !yonetici) throw new BulunamadiHatasi("İlan bulunamadı.");

        int? aktifTalebim = null;
        var talepEdebilir = false;
        if (!benim && e.Tur == EsyaTuru.Bulunan)
        {
            var benimEslesmelerim = await _uow.Eslesmeler.SorguIzlemesiz()
                .Where(x => x.BulunanEsyaId == e.Id && x.KaybedenKullaniciId == kullaniciId)
                .Select(x => new { x.Id, x.Durum, x.EngelleyenKullaniciId })
                .ToListAsync(ct);
            aktifTalebim = benimEslesmelerim.Where(x => IlanDurumGuncelleyici.AcikMi(x.Durum)).Select(x => (int?)x.Id).FirstOrDefault();
            var aktifTalepVar = benimEslesmelerim.Any(x => x.Durum is EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi);
            var redSayisi = benimEslesmelerim.Count(x => x.Durum == EslesmeDurumu.Reddedildi);
            var engellendi = benimEslesmelerim.Any(x => x.EngelleyenKullaniciId == e.KullaniciId);
            talepEdebilir = EslestirmeKurali.EtkinMi(e) && !aktifTalepVar && !engellendi && redSayisi < _ayar.MaksReddedilenTalep;
        }

        return new EsyaDetayDto(
            e.Id, e.Tur, e.Baslik, e.Aciklama, e.Renk, e.Marka,
            e.KategoriId, e.Kategori?.Ad ?? string.Empty,
            e.KonumId, e.Konum?.Ad ?? string.Empty,
            e.Enlem, e.Boylam,
            e.OlayTarihi, e.Durum, Etiketler.Durum(e.Tur, e.Durum),
            e.OlusturmaTarihi, e.OlusturmaTarihi.AddDays(_ayar.GecerlilikGun),
            e.Fotograflar.OrderBy(f => f.Sira).Select(f => f.Id).ToList(),
            benim, talepEdebilir, aktifTalebim,
            e.YayindanKaldirildi, (benim || yonetici) ? e.KaldirmaNedeni : null,
            e.GuvenligeBirakildi, e.GuvenligeBirakmaTarihi,
            benim && GuvenligeBirakilabilirMi(e),
            benim && KapatilabilirMi(e),
            benim && DuzenlenebilirMi(e),
            (benim || yonetici) ? e.KapatmaNedeni : null);
    }

    /// <summary>Boş bırakılan isteğe bağlı alanı null yapar; telefon numarası yazılmışsa gizler.</summary>
    private static string? IstegeBagliMetin(string? metin) =>
        string.IsNullOrWhiteSpace(metin) ? null : TelefonMaskeleyici.Maskele(metin.Trim());

    private static bool KapatilabilirMi(Esya e) => e.Durum is EsyaDurumu.Acik or EsyaDurumu.EslesmeBulundu;

    // Sahiplik doğrulandıktan sonra düzenlemeye kapalıdır: gizli ayrıntı artık doğrulamada kullanılmış olabilir.
    private static bool DuzenlenebilirMi(Esya e) => !e.YayindanKaldirildi && KapatilabilirMi(e);

    public async Task<EsyaDetayDto> DuzenleAsync(int kullaniciId, int esyaId, EsyaDuzenleDto dto, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.KullaniciId != kullaniciId) throw new YetkiHatasi("İlanı yalnızca sahibi düzenleyebilir.");
        if (!DuzenlenebilirMi(e)) throw new IsKuraliHatasi("Bu ilan artık düzenlenemez.", cakisma: true);

        string? gizli = e.GizliAyrinti;
        if (e.Tur == EsyaTuru.Bulunan)
        {
            var yeniGizli = dto.GizliAyrinti?.Trim();
            if (string.IsNullOrWhiteSpace(yeniGizli) || yeniGizli.Length < 3)
                throw new IsKuraliHatasi("Bulunan eşya için ilanda görünmeyecek bir gizli ayırt edici bilgi girmelisiniz.");
            gizli = TelefonMaskeleyici.Maskele(yeniGizli);
        }

        var haritaKonumuTam = dto.Enlem.HasValue && dto.Boylam.HasValue;

        e.Baslik = TelefonMaskeleyici.Maskele(dto.Baslik.Trim());
        e.Aciklama = TelefonMaskeleyici.Maskele(dto.Aciklama.Trim());
        e.Renk = IstegeBagliMetin(dto.Renk);
        e.Marka = IstegeBagliMetin(dto.Marka);
        e.GizliAyrinti = gizli;
        e.Enlem = haritaKonumuTam ? dto.Enlem : null;
        e.Boylam = haritaKonumuTam ? dto.Boylam : null;
        e.GuncellemeTarihi = _saat.GetUtcNow().UtcDateTime;

        await _uow.KaydetAsync(ct);
        _log.LogInformation("İlan {Id} sahibi tarafından düzenlendi.", e.Id);
        return await DetayAsync(kullaniciId, esyaId, yonetici: false, ct);
    }

    public async Task<EsyaDetayDto> KapatAsync(int kullaniciId, int esyaId, string neden, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.KullaniciId != kullaniciId) throw new YetkiHatasi("İlanı yalnızca sahibi kapatabilir.");
        if (e.Durum == EsyaDurumu.SahiplikDogrulandi)
            throw new IsKuraliHatasi("Sahiplik doğrulanmış bir ilan kapatılamaz. Önce eşleşmedeki onayı geri alın.", cakisma: true);
        if (!KapatilabilirMi(e)) throw new IsKuraliHatasi("Bu ilan zaten kapanmış.", cakisma: true);

        var simdi = _saat.GetUtcNow().UtcDateTime;
        await using var islem = await _uow.IslemBaslatAsync(ct);
        DurumMakinesi.GecisYap(e, EsyaDurumu.Kapatildi, simdi);
        e.KapatmaNedeni = TelefonMaskeleyici.Maskele(neden.Trim());

        // Bu ilana bağlı açık eşleşmeleri kapat; talep etmiş karşı tarafa haber ver.
        var acik = await _uow.Eslesmeler.Sorgu()
            .Include(x => x.BulunanEsya).Include(x => x.KayipEsya)
            .Where(x => (x.BulunanEsyaId == e.Id || x.KayipEsyaId == e.Id) && EslesmeRepository.AcikDurumlar.Contains(x.Durum))
            .ToListAsync(ct);
        var etkilenen = new List<Esya>();
        foreach (var x in acik)
        {
            var oncekiDurum = x.Durum;
            DurumMakinesi.GecisYap(x, EslesmeDurumu.Iptal, simdi);
            if (x.BulunanEsyaId != e.Id && x.BulunanEsya is not null) etkilenen.Add(x.BulunanEsya);
            if (x.KayipEsyaId != e.Id && x.KayipEsya is not null) etkilenen.Add(x.KayipEsya);

            if (oncekiDurum == EslesmeDurumu.TalepEdildi)
            {
                var digerTaraf = x.BulunanEsyaId == e.Id ? x.KaybedenKullaniciId : x.BulunanEsya!.KullaniciId;
                await _bildirim.EkleAsync(digerTaraf, BildirimTuru.EslesmeIptal, "Eşleşme kapandı",
                    $"\"{x.BulunanEsya!.Baslik}\" eşleşmesi, ilan sahibi ilanını kapattığı için kapatıldı.",
                    esya: x.BulunanEsya, eslesme: x, ct: ct);
            }
        }

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, etkilenen.ToArray());
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        _log.LogInformation("İlan {Id} sahibi tarafından kapatıldı.", e.Id);
        return await DetayAsync(kullaniciId, esyaId, yonetici: false, ct);
    }

    private static bool GuvenligeBirakilabilirMi(Esya e) =>
        e.Tur == EsyaTuru.Bulunan && !e.GuvenligeBirakildi && !e.YayindanKaldirildi
        && e.Durum is EsyaDurumu.Acik or EsyaDurumu.EslesmeBulundu or EsyaDurumu.SahiplikDogrulandi;

    public async Task<EsyaDetayDto> GuvenligeBirakAsync(int kullaniciId, int esyaId, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.KullaniciId != kullaniciId) throw new YetkiHatasi("Bu işlemi yalnızca eşyayı bulan kişi yapabilir.");
        if (e.GuvenligeBirakildi) throw new IsKuraliHatasi("Eşya zaten kampüs güvenliğine bırakılmış olarak işaretli.", cakisma: true);
        if (!GuvenligeBirakilabilirMi(e)) throw new IsKuraliHatasi("Bu ilan için bu işlem yapılamaz.", cakisma: true);

        var simdi = _saat.GetUtcNow().UtcDateTime;
        e.GuvenligeBirakildi = true;
        e.GuvenligeBirakmaTarihi = simdi;
        e.GuncellemeTarihi = simdi;

        // Eşleşmenin karşı tarafına (talep etmiş ya da onaylanmış kişilere) haber ver; teslim kodu artık kullanılmaz.
        var acik = await _uow.Eslesmeler.Sorgu().Include(x => x.TeslimKaydi)
            .Where(x => x.BulunanEsyaId == e.Id
                        && (x.Durum == EslesmeDurumu.TalepEdildi || x.Durum == EslesmeDurumu.Onaylandi))
            .ToListAsync(ct);
        foreach (var x in acik)
        {
            if (x.TeslimKaydi is not null) { x.TeslimKaydi.KodOzeti = null; x.TeslimKaydi.KodGecerlilikBitis = null; }
            await _bildirim.EkleAsync(x.KaybedenKullaniciId, BildirimTuru.GuvenligeBirakildi,
                "Eşya kampüs güvenliğine bırakıldı",
                $"\"{e.Baslik}\" eşyayı bulan kişi tarafından kampüs güvenlik birimine bırakıldı. " +
                (x.Durum == EslesmeDurumu.Onaylandi
                    ? "Öğrenci kartınızla güvenlik biriminden alabilir, ardından KampüsBul'da \"Teslim aldım\" diyebilirsiniz."
                    : "Talebiniz onaylanırsa eşyayı öğrenci kartınızla güvenlik biriminden alabileceksiniz."),
                esya: e, eslesme: x, ct: ct);
        }

        await _uow.KaydetAsync(ct);
        return await DetayAsync(kullaniciId, esyaId, yonetici: false, ct);
    }

    public async Task<GizliAyrintiDto> GizliAyrintiAsync(int kullaniciId, int esyaId, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.SorguIzlemesiz()
                    .Where(x => x.Id == esyaId)
                    .Select(x => new { x.Id, x.KullaniciId, x.GizliAyrinti, x.Tur })
                    .FirstOrDefaultAsync(ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        // Yalnızca bulan kişinin kendisi görür (yönetici dahil başka kimse göremez).
        if (e.KullaniciId != kullaniciId || e.Tur != EsyaTuru.Bulunan) throw new BulunamadiHatasi("İlan bulunamadı.");
        return new GizliAyrintiDto(e.Id, e.GizliAyrinti);
    }

    public async Task<FotografIcerigi> FotografAsync(int kullaniciId, int esyaId, int fotografId, bool yonetici, CancellationToken ct = default)
    {
        var f = await _uow.Fotograflar.SorguIzlemesiz()
                    .Where(x => x.Id == fotografId && x.EsyaId == esyaId)
                    .Select(x => new { x.DosyaAdi, x.IcerikTuru, x.Esya!.YayindanKaldirildi, x.Esya.KullaniciId })
                    .FirstOrDefaultAsync(ct)
                ?? throw new BulunamadiHatasi("Fotoğraf bulunamadı.");
        if (f.YayindanKaldirildi && f.KullaniciId != kullaniciId && !yonetici) throw new BulunamadiHatasi("Fotoğraf bulunamadı.");

        var akis = _depo.Ac(f.DosyaAdi) ?? throw new BulunamadiHatasi("Fotoğraf bulunamadı.");
        return new FotografIcerigi(akis, f.IcerikTuru);
    }

    public async Task SikayetEtAsync(int kullaniciId, int esyaId, string neden, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct)
                ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.YayindanKaldirildi) throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.KullaniciId == kullaniciId) throw new IsKuraliHatasi("Kendi ilanınızı bildiremezsiniz.");

        var dahaOnce = await _uow.Bildirimler.SorguIzlemesiz().AnyAsync(b =>
            b.Tur == BildirimTuru.UygunsuzIlanBildirimi && b.IlgiliEsyaId == esyaId && b.GonderenKullaniciId == kullaniciId, ct);
        if (dahaOnce) throw new IsKuraliHatasi("Bu ilanı zaten bildirdiniz; yönetici inceleyecek.", cakisma: true);

        var yoneticiler = await _kullanicilar.YoneticiIdleriAsync(ct);
        if (yoneticiler.Count == 0) _log.LogWarning("Uygunsuz ilan bildirimi alındı ama tanımlı yönetici yok (ilan {Id}).", esyaId);

        e.SikayetSayisi++;
        e.IncelemeBekliyor = true;
        var temizNeden = TelefonMaskeleyici.Maskele(neden.Trim());
        foreach (var yoneticiId in yoneticiler)
        {
            await _bildirim.EkleAsync(yoneticiId, BildirimTuru.UygunsuzIlanBildirimi,
                "Uygunsuz ilan bildirimi", $"\"{e.Baslik}\" ilanı bildirildi. Neden: {temizNeden}",
                esya: e, gonderenId: kullaniciId, eposta: false, ct: ct);
        }
        await _uow.KaydetAsync(ct);
    }

    public async Task<IReadOnlyList<SozlukOgesiDto>> KategorilerAsync(CancellationToken ct = default) =>
        await _uow.Kategoriler.SorguIzlemesiz().Where(k => k.Aktif).OrderBy(k => k.Sira)
            .Select(k => new SozlukOgesiDto(k.Id, k.Ad)).ToListAsync(ct);

    public async Task<IReadOnlyList<SozlukOgesiDto>> KonumlarAsync(CancellationToken ct = default) =>
        await _uow.Konumlar.SorguIzlemesiz().Where(k => k.Aktif).OrderBy(k => k.Sira)
            .Select(k => new SozlukOgesiDto(k.Id, k.Ad)).ToListAsync(ct);
}
