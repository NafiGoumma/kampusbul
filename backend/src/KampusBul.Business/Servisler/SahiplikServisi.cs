using System.Security.Cryptography;
using System.Text;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

/// <summary>
/// Doğrulama ve teslim akışı (rehber, Bölüm 3):
/// 1. Kaybeden "Bu benim" talebinde gizli ayrıntıyı tarif eder (Talep Edildi).
/// 2. Bulan kişi tarifi kendi girdiği gizli ayrıntıyla karşılaştırıp onaylar ya da reddeder (Sahiplik Doğrulandı).
/// 3. Kaybeden tek kullanımlık teslim kodunu üretir; buluşmada bulan kişiye söyler.
/// 4. Bulan kişi kartta adı kontrol eder ve kodu girer → teslim kayda geçer (Teslim Edildi).
/// </summary>
public interface ISahiplikServisi
{
    Task<IReadOnlyList<EslesmeDto>> ListeleAsync(int kullaniciId, int? esyaId = null, CancellationToken ct = default);
    Task<EslesmeDto> DetayAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    Task<EslesmeDto> TalepOlusturAsync(int kullaniciId, SahiplikTalebiDto dto, CancellationToken ct = default);
    /// <summary>Otomatik önerilen eşleşme için "Bu benim" talebi.</summary>
    Task<EslesmeDto> OneriyiTalepEtAsync(int kullaniciId, int eslesmeId, string aciklama, CancellationToken ct = default);
    Task<EslesmeDto> OnaylaAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    Task<EslesmeDto> ReddetAsync(int kullaniciId, int eslesmeId, string? neden, CancellationToken ct = default);
    Task<EslesmeDto> IptalEtAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    Task<TeslimKoduDto> TeslimKoduOlusturAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    Task<EslesmeDto> TeslimEtAsync(int kullaniciId, int eslesmeId, string kod, bool adKontroluYapildi, CancellationToken ct = default);
    /// <summary>Eşya kampüs güvenliğine bırakıldıysa: sahibi eşyayı aldığını onaylar → Teslim Edildi.</summary>
    Task<EslesmeDto> GuvenliktenTeslimAldimAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    /// <summary>Eşleşmedeki karşı tarafı yöneticiye bildirir.</summary>
    Task BildirAsync(int kullaniciId, int eslesmeId, string neden, CancellationToken ct = default);
    /// <summary>Açık eşleşmeyi kapatır ve mesajlaşmayı durdurur; bulan engellediyse aynı kişi bu eşyaya yeniden talep açamaz.</summary>
    Task<EslesmeDto> EngelleAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
}

public sealed class SahiplikServisi : ISahiplikServisi
{
    public const string RolBulan = "Bulan";
    public const string RolKaybeden = "Kaybeden";
    private const string GuvenlikteMesaji =
        "Eşya kampüs güvenlik biriminde; teslim kodu kullanılmaz. Sahibi eşyayı güvenlikten aldıktan sonra \"Teslim aldım\" der.";

    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly IKullaniciSorgulari _kullanicilar;
    private readonly TimeProvider _saat;
    private readonly IlanAyarlari _ilan;
    private readonly TeslimAyarlari _teslim;

    public SahiplikServisi(IUnitOfWork uow, IBildirimServisi bildirim, IKullaniciSorgulari kullanicilar, TimeProvider saat,
        IOptions<IlanAyarlari> ilan, IOptions<TeslimAyarlari> teslim)
    {
        _uow = uow;
        _bildirim = bildirim;
        _kullanicilar = kullanicilar;
        _saat = saat;
        _ilan = ilan.Value;
        _teslim = teslim.Value;
    }

    private DateTime Simdi => _saat.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ Sorgular

    public async Task<IReadOnlyList<EslesmeDto>> ListeleAsync(int kullaniciId, int? esyaId = null, CancellationToken ct = default)
    {
        var q = _uow.Eslesmeler.SorguIzlemesiz()
            .Include(e => e.BulunanEsya!).ThenInclude(b => b.Kategori)
            .Include(e => e.BulunanEsya!).ThenInclude(b => b.Konum)
            .Include(e => e.BulunanEsya!).ThenInclude(b => b.Fotograflar)
            .Include(e => e.BulunanEsya!).ThenInclude(b => b.Kullanici)
            .Include(e => e.KayipEsya)
            .Include(e => e.KaybedenKullanici)
            .Include(e => e.TeslimKaydi)
            .AsSplitQuery()
            // Kaybeden tüm eşleşmelerini görür; bulan kişi otomatik önerileri değil, yalnızca gelen talepleri görür.
            .Where(e => e.KaybedenKullaniciId == kullaniciId
                        || (e.BulunanEsya!.KullaniciId == kullaniciId && e.Durum != EslesmeDurumu.Onerildi));
        if (esyaId is { } id) q = q.Where(e => e.BulunanEsyaId == id || e.KayipEsyaId == id);

        var liste = await q.OrderByDescending(e => e.OlusturmaTarihi).ToListAsync(ct);
        var okunmamis = await OkunmamisMesajlarAsync(kullaniciId, liste.Select(e => e.Id).ToList(), ct);
        return liste.Select(e => Dto(e, kullaniciId, okunmamis.GetValueOrDefault(e.Id))).ToList();
    }

    public async Task<EslesmeDto> DetayAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await _uow.Eslesmeler.AyrintiliGetirAsync(eslesmeId, ct) ?? throw new BulunamadiHatasi("Eşleşme bulunamadı.");
        TarafOldugunuDogrula(e, kullaniciId);
        var okunmamis = await OkunmamisMesajlarAsync(kullaniciId, [e.Id], ct);
        return Dto(e, kullaniciId, okunmamis.GetValueOrDefault(e.Id));
    }

    // ------------------------------------------------------------------ "Bu benim" talebi

    public async Task<EslesmeDto> TalepOlusturAsync(int kullaniciId, SahiplikTalebiDto dto, CancellationToken ct = default)
    {
        var bulunan = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(e => e.Id == dto.BulunanEsyaId, ct);
        if (bulunan is null || bulunan.Tur != EsyaTuru.Bulunan || bulunan.YayindanKaldirildi)
            throw new BulunamadiHatasi("Bulunan eşya ilanı bulunamadı.");
        if (bulunan.KullaniciId == kullaniciId) throw new IsKuraliHatasi("Kendi bulduğunuz eşya için talep açamazsınız.");
        if (bulunan.Durum == EsyaDurumu.SahiplikDogrulandi)
            throw new IsKuraliHatasi("Bu eşya için başka bir sahiplik talebi onaylandı.", cakisma: true);
        if (!EslestirmeKurali.EtkinMi(bulunan)) throw new IsKuraliHatasi("Bu ilan artık talep kabul etmiyor.", cakisma: true);

        Esya? kayip = null;
        if (dto.KayipEsyaId is { } kayipId)
        {
            kayip = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(e => e.Id == kayipId, ct);
            if (kayip is null || kayip.KullaniciId != kullaniciId || kayip.Tur != EsyaTuru.Kayip)
                throw new IsKuraliHatasi("Seçilen kayıp ilan size ait değil.");
            if (!EslestirmeKurali.EtkinMi(kayip)) throw new IsKuraliHatasi("Seçilen kayıp ilan artık etkin değil.");
        }

        var oncekiler = await _uow.Eslesmeler.Sorgu()
            .Where(e => e.BulunanEsyaId == bulunan.Id && e.KaybedenKullaniciId == kullaniciId)
            .ToListAsync(ct);
        if (oncekiler.Any(e => e.EngelleyenKullaniciId == bulunan.KullaniciId))
            throw new IsKuraliHatasi("Bu eşya için talep açamazsınız.", cakisma: true);
        if (oncekiler.Any(e => e.Durum is EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi))
            throw new IsKuraliHatasi("Bu eşya için zaten açık bir talebiniz var.", cakisma: true);
        if (oncekiler.Count(e => e.Durum == EslesmeDurumu.Reddedildi) >= _ilan.MaksReddedilenTalep)
            throw new IsKuraliHatasi("Bu eşya için talep hakkınız doldu.", cakisma: true);

        await using var islem = await _uow.IslemBaslatAsync(ct);

        // Otomatik öneri varsa onu talebe çevir; yoksa yeni talep aç.
        var eslesme = oncekiler.FirstOrDefault(e => e.Durum == EslesmeDurumu.Onerildi);
        if (eslesme is null)
        {
            eslesme = new Eslesme
            {
                BulunanEsyaId = bulunan.Id,
                KayipEsyaId = kayip?.Id,
                KaybedenKullaniciId = kullaniciId,
                Kaynak = EslesmeKaynagi.SahiplikTalebi,
                Durum = EslesmeDurumu.Onerildi,
                OlusturmaTarihi = Simdi
            };
            await _uow.Eslesmeler.EkleAsync(eslesme, ct);
        }
        else if (eslesme.KayipEsyaId is null && kayip is not null)
        {
            eslesme.KayipEsyaId = kayip.Id;
        }

        await TalepEtVeBildirAsync(eslesme, bulunan, dto.Aciklama, ct);
        await _uow.KaydetAsync(ct);

        var kayipIlan = kayip ?? (eslesme.KayipEsyaId is { } kid ? await _uow.Esyalar.GetirAsync(kid, ct) : null);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, Simdi, ct, bulunan, kayipIlan);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);

        return await DetayAsync(kullaniciId, eslesme.Id, ct);
    }

    public async Task<EslesmeDto> OneriyiTalepEtAsync(int kullaniciId, int eslesmeId, string aciklama, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        if (e.KaybedenKullaniciId != kullaniciId) throw new YetkiHatasi("Bu talebi yalnızca kaybeden kişi açabilir.");
        if (e.Durum != EslesmeDurumu.Onerildi) throw new IsKuraliHatasi("Bu eşleşme için zaten işlem yapılmış.", cakisma: true);
        var bulunan = e.BulunanEsya!;
        if (bulunan.Durum == EsyaDurumu.SahiplikDogrulandi)
            throw new IsKuraliHatasi("Bu eşya için başka bir sahiplik talebi onaylandı.", cakisma: true);
        if (!EslestirmeKurali.EtkinMi(bulunan)) throw new IsKuraliHatasi("Bu ilan artık talep kabul etmiyor.", cakisma: true);

        await TalepEtVeBildirAsync(e, bulunan, aciklama, ct);
        await _uow.KaydetAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    private async Task TalepEtVeBildirAsync(Eslesme eslesme, Esya bulunan, string aciklama, CancellationToken ct)
    {
        var temiz = TelefonMaskeleyici.Maskele(aciklama.Trim());
        if (temiz.Length < 10) throw new IsKuraliHatasi("Eşyayı en az 10 karakterle tarif edin.");

        DurumMakinesi.GecisYap(eslesme, EslesmeDurumu.TalepEdildi, Simdi);
        eslesme.TalepAciklamasi = temiz;

        await _bildirim.EkleAsync(bulunan.KullaniciId, BildirimTuru.SahiplikTalebi,
            "Bulduğunuz eşya için sahiplik talebi var",
            $"\"{bulunan.Baslik}\" için bir öğrenci \"Bu benim\" dedi. Tarifi, girdiğiniz gizli ayrıntıyla karşılaştırıp onaylayın ya da reddedin.",
            esya: bulunan, eslesme: eslesme, ct: ct);
    }

    // ------------------------------------------------------------------ Bulanın kararı

    public async Task<EslesmeDto> OnaylaAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        var bulunan = e.BulunanEsya!;
        if (bulunan.KullaniciId != kullaniciId) throw new YetkiHatasi("Talebi yalnızca eşyayı bulan kişi onaylayabilir.");
        if (e.Durum != EslesmeDurumu.TalepEdildi) throw new IsKuraliHatasi("Yalnızca bekleyen talepler onaylanabilir.", cakisma: true);

        var baskaOnayli = await _uow.Eslesmeler.SorguIzlemesiz()
            .AnyAsync(x => x.BulunanEsyaId == bulunan.Id && x.Id != e.Id && x.Durum == EslesmeDurumu.Onaylandi, ct);
        if (baskaOnayli) throw new IsKuraliHatasi("Bu eşya için başka bir talep zaten onaylı.", cakisma: true);

        await using var islem = await _uow.IslemBaslatAsync(ct);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Onaylandi, Simdi);

        e.TeslimKaydi ??= new TeslimKaydi();
        e.TeslimKaydi.TeslimEdenKullaniciId = bulunan.KullaniciId;
        e.TeslimKaydi.TeslimAlanKullaniciId = e.KaybedenKullaniciId;
        KoduGecersizKil(e.TeslimKaydi);

        await _bildirim.EkleAsync(e.KaybedenKullaniciId, BildirimTuru.TalepOnaylandi,
            "Sahiplik talebiniz onaylandı",
            $"\"{bulunan.Baslik}\" için talebiniz onaylandı. Site içi mesajlaşmayla gündüz ve kalabalık bir noktada buluşun; " +
            "teslim kodunuzu oluşturup buluşmada eşyayı bulan kişiye söyleyin. Öğrenci kartınızı yanınızda bulundurun.",
            esya: bulunan, eslesme: e, ct: ct);

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, Simdi, ct, bulunan, e.KayipEsya);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    public async Task<EslesmeDto> ReddetAsync(int kullaniciId, int eslesmeId, string? neden, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        var bulunan = e.BulunanEsya!;
        if (bulunan.KullaniciId != kullaniciId) throw new YetkiHatasi("Talebi yalnızca eşyayı bulan kişi reddedebilir.");
        if (e.Durum != EslesmeDurumu.TalepEdildi) throw new IsKuraliHatasi("Yalnızca bekleyen talepler reddedilebilir.", cakisma: true);

        await using var islem = await _uow.IslemBaslatAsync(ct);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Reddedildi, Simdi);
        e.RedNedeni = string.IsNullOrWhiteSpace(neden) ? null : TelefonMaskeleyici.Maskele(neden.Trim());

        await _bildirim.EkleAsync(e.KaybedenKullaniciId, BildirimTuru.TalepReddedildi,
            "Sahiplik talebiniz reddedildi",
            $"\"{bulunan.Baslik}\" için yaptığınız tarif, bulan kişinin kaydettiği ayrıntıyla eşleşmedi." +
            (e.RedNedeni is null ? string.Empty : $" Not: {e.RedNedeni}"),
            esya: bulunan, eslesme: e, ct: ct);

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, Simdi, ct, bulunan, e.KayipEsya);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    public async Task<EslesmeDto> IptalEtAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        var bulunan = e.BulunanEsya!;
        var kaybedenMi = e.KaybedenKullaniciId == kullaniciId;

        // Kaybeden: öneriyi ("bu benim değil"), bekleyen talebini ya da onaylı talebini geri çekebilir.
        // Bulan: yalnızca onayını geri alabilir (ör. kişi buluşmaya gelmedi).
        var izinli = kaybedenMi
            ? e.Durum is EslesmeDurumu.Onerildi or EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi
            : e.Durum == EslesmeDurumu.Onaylandi;
        if (!izinli) throw new IsKuraliHatasi("Bu eşleşme bu aşamada iptal edilemez.", cakisma: true);

        await using var islem = await _uow.IslemBaslatAsync(ct);
        var oncekiDurum = e.Durum;
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Iptal, Simdi);
        if (e.TeslimKaydi is not null) KoduGecersizKil(e.TeslimKaydi);

        if (oncekiDurum != EslesmeDurumu.Onerildi)
        {
            var aliciId = kaybedenMi ? bulunan.KullaniciId : e.KaybedenKullaniciId;
            await _bildirim.EkleAsync(aliciId, BildirimTuru.EslesmeIptal,
                "Eşleşme iptal edildi",
                kaybedenMi
                    ? $"\"{bulunan.Baslik}\" için yapılan sahiplik talebi geri çekildi."
                    : $"\"{bulunan.Baslik}\" için talebinizin onayı, eşyayı bulan kişi tarafından geri alındı.",
                esya: bulunan, eslesme: e, ct: ct);
        }

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, Simdi, ct, bulunan, e.KayipEsya);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    // ------------------------------------------------------------------ Teslim

    public async Task<TeslimKoduDto> TeslimKoduOlusturAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        if (e.KaybedenKullaniciId != kullaniciId) throw new YetkiHatasi("Teslim kodunu yalnızca eşyanın sahibi oluşturabilir.");
        if (e.Durum != EslesmeDurumu.Onaylandi || e.TeslimKaydi is null)
            throw new IsKuraliHatasi("Teslim kodu yalnızca sahiplik doğrulandıktan sonra oluşturulabilir.", cakisma: true);
        if (e.BulunanEsya!.GuvenligeBirakildi)
            throw new IsKuraliHatasi(GuvenlikteMesaji, cakisma: true);

        var ust = (int)Math.Pow(10, _teslim.KodUzunlugu);
        var kod = RandomNumberGenerator.GetInt32(0, ust).ToString($"D{_teslim.KodUzunlugu}");

        var kayit = e.TeslimKaydi;
        kayit.KodOzeti = KodOzeti(kod, tuz: null);
        kayit.KodOlusturmaTarihi = Simdi;
        kayit.KodGecerlilikBitis = Simdi.AddHours(_teslim.KodGecerlilikSaat);
        kayit.HataliDenemeSayisi = 0;
        kayit.KodKullanildi = false;
        await _uow.KaydetAsync(ct);

        // Kod yalnızca bu yanıtta döner; düz metin olarak hiçbir yerde saklanmaz.
        return new TeslimKoduDto(kod, kayit.KodGecerlilikBitis.Value);
    }

    public async Task<EslesmeDto> TeslimEtAsync(int kullaniciId, int eslesmeId, string kod, bool adKontroluYapildi, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        var bulunan = e.BulunanEsya!;
        if (bulunan.KullaniciId != kullaniciId) throw new YetkiHatasi("Teslim kodunu eşyayı bulan kişi girer.");
        if (e.Durum != EslesmeDurumu.Onaylandi || e.TeslimKaydi is null)
            throw new IsKuraliHatasi("Teslim yalnızca sahiplik doğrulandıktan sonra yapılabilir.", cakisma: true);
        if (bulunan.GuvenligeBirakildi) throw new IsKuraliHatasi(GuvenlikteMesaji, cakisma: true);
        if (!adKontroluYapildi)
            throw new IsKuraliHatasi("Teslimden önce öğrenci kartındaki adın hesap adıyla aynı olduğunu kontrol edin.");

        var kayit = e.TeslimKaydi;
        if (kayit.KodKullanildi) throw new IsKuraliHatasi("Bu teslim kodu zaten kullanıldı.", cakisma: true);
        if (kayit.KodOzeti is null)
            throw new IsKuraliHatasi("Geçerli bir teslim kodu yok. Eşyanın sahibinden yeni kod oluşturmasını isteyin.");
        if (kayit.KodGecerlilikBitis < Simdi)
        {
            KoduGecersizKil(kayit);
            await _uow.KaydetAsync(ct);
            throw new IsKuraliHatasi("Teslim kodunun süresi doldu. Eşyanın sahibinden yeni kod oluşturmasını isteyin.");
        }

        if (!KodDogruMu(kod, kayit.KodOzeti))
        {
            kayit.HataliDenemeSayisi++;
            var kalan = _teslim.MaksHataliDeneme - kayit.HataliDenemeSayisi;
            if (kalan <= 0)
            {
                KoduGecersizKil(kayit);
                await _bildirim.EkleAsync(e.KaybedenKullaniciId, BildirimTuru.Sistem,
                    "Teslim kodunuz iptal edildi",
                    $"\"{bulunan.Baslik}\" için teslim kodu çok kez hatalı girildi ve iptal edildi. Buluşmada yeni bir kod oluşturun.",
                    esya: bulunan, eslesme: e, ct: ct);
            }
            await _uow.KaydetAsync(ct);
            throw new IsKuraliHatasi(kalan > 0
                ? $"Teslim kodu hatalı. Kalan deneme hakkı: {kalan}."
                : "Teslim kodu çok kez hatalı girildi ve iptal edildi. Eşyanın sahibi yeni kod oluşturmalı.");
        }

        kayit.KodKullanildi = true;
        kayit.KodOzeti = null; // tek kullanımlık
        kayit.AdKontroluYapildi = true;
        return await TeslimiTamamlaAsync(kullaniciId, e, kayit, ct);
    }

    public async Task<EslesmeDto> GuvenliktenTeslimAldimAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        if (e.KaybedenKullaniciId != kullaniciId) throw new YetkiHatasi("Bu onayı yalnızca eşyanın sahibi verebilir.");
        if (!e.BulunanEsya!.GuvenligeBirakildi)
            throw new IsKuraliHatasi("Eşya güvenlik birimine bırakılmamış; teslim, bulan kişiyle buluşup teslim koduyla yapılır.");
        if (e.Durum != EslesmeDurumu.Onaylandi || e.TeslimKaydi is null)
            throw new IsKuraliHatasi("Teslim yalnızca sahiplik doğrulandıktan sonra yapılabilir.", cakisma: true);

        e.TeslimKaydi.GuvenlikBirimindenAlindi = true;
        e.TeslimKaydi.KodOzeti = null;
        return await TeslimiTamamlaAsync(kullaniciId, e, e.TeslimKaydi, ct);
    }

    /// <summary>Teslimi kayda geçirir; eşya ve kayıp ilanını kapatır, diğer açık eşleşmeleri iptal eder.</summary>
    private async Task<EslesmeDto> TeslimiTamamlaAsync(int kullaniciId, Eslesme e, TeslimKaydi kayit, CancellationToken ct)
    {
        var bulunan = e.BulunanEsya!;
        await using var islem = await _uow.IslemBaslatAsync(ct);
        var simdi = Simdi;
        kayit.TeslimTarihi = simdi;

        DurumMakinesi.GecisYap(e, EslesmeDurumu.TeslimEdildi, simdi);
        DurumMakinesi.GecisYap(bulunan, EsyaDurumu.TeslimEdildi, simdi);
        if (e.KayipEsya is { } kayip && !DurumMakinesi.SonDurumMu(kayip.Durum))
            DurumMakinesi.GecisYap(kayip, EsyaDurumu.TeslimEdildi, simdi);

        // Bu eşyaya ya da bu kayıp ilana bağlı diğer açık eşleşmeleri kapat.
        var digerleri = await _uow.Eslesmeler.Sorgu()
            .Include(x => x.KayipEsya)
            .Where(x => x.Id != e.Id
                        && (x.BulunanEsyaId == bulunan.Id || (e.KayipEsyaId != null && x.KayipEsyaId == e.KayipEsyaId))
                        && EslesmeRepository.AcikDurumlar.Contains(x.Durum))
            .ToListAsync(ct);
        var etkilenenIlanlar = new List<Esya>();
        foreach (var d in digerleri)
        {
            DurumMakinesi.GecisYap(d, EslesmeDurumu.Iptal, simdi);
            if (d.BulunanEsyaId == bulunan.Id && d.Durum != EslesmeDurumu.Onerildi)
            {
                await _bildirim.EkleAsync(d.KaybedenKullaniciId, BildirimTuru.EslesmeIptal,
                    "Talep kapandı", $"\"{bulunan.Baslik}\" sahibine teslim edildi; talebiniz kapatıldı.",
                    esya: bulunan, eslesme: d, ct: ct);
            }
            if (d.BulunanEsyaId != bulunan.Id)
                etkilenenIlanlar.Add(await _uow.Esyalar.GetirAsync(d.BulunanEsyaId, ct) ?? throw new InvalidOperationException());
            if (d.KayipEsya is not null && d.KayipEsyaId != e.KayipEsyaId) etkilenenIlanlar.Add(d.KayipEsya);
        }

        await _bildirim.EkleAsync(e.KaybedenKullaniciId, BildirimTuru.TeslimEdildi,
            "Eşyanız teslim edildi", $"\"{bulunan.Baslik}\" teslimi kayda geçti. KampüsBul'u kullandığınız için teşekkürler!",
            esya: bulunan, eslesme: e, ct: ct);
        await _bildirim.EkleAsync(bulunan.KullaniciId, BildirimTuru.TeslimEdildi,
            "Teslim tamamlandı", $"\"{bulunan.Baslik}\" sahibine teslim edildi. Yardımınız için teşekkürler!",
            esya: bulunan, eslesme: e, ct: ct);

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, etkilenenIlanlar.ToArray());
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    // ------------------------------------------------------------------ Bildir / engelle (eşleşme bazlı)

    public async Task BildirAsync(int kullaniciId, int eslesmeId, string neden, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        if (e.Durum == EslesmeDurumu.Onerildi)
            throw new IsKuraliHatasi("Henüz karşı tarafla bir etkileşim yok; bildirilecek bir durum bulunmuyor.");

        var dahaOnce = await _uow.Bildirimler.SorguIzlemesiz().AnyAsync(b =>
            b.Tur == BildirimTuru.KullaniciBildirimi && b.IlgiliEslesmeId == e.Id && b.GonderenKullaniciId == kullaniciId, ct);
        if (dahaOnce) throw new IsKuraliHatasi("Bu eşleşmeyi zaten bildirdiniz; yönetici inceleyecek.", cakisma: true);

        var yoneticiler = await _kullanicilar.YoneticiIdleriAsync(ct);
        var temiz = TelefonMaskeleyici.Maskele(neden.Trim());
        var bulunan = e.BulunanEsya!;
        var rol = bulunan.KullaniciId == kullaniciId ? "eşyayı bulan kişi" : "sahiplik talep eden kişi";
        foreach (var y in yoneticiler)
        {
            await _bildirim.EkleAsync(y, BildirimTuru.KullaniciBildirimi, "Kullanıcı bildirimi",
                $"\"{bulunan.Baslik}\" eşleşmesinde {rol} karşı tarafı bildirdi. Neden: {temiz}",
                esya: bulunan, eslesme: e, gonderenId: kullaniciId, ct: ct);
        }
        await _uow.KaydetAsync(ct);
    }

    public async Task<EslesmeDto> EngelleAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await YukleAsync(eslesmeId, kullaniciId, ct);
        if (e.Durum is not (EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi))
            throw new IsKuraliHatasi("Yalnızca açık bir eşleşme engellenebilir.", cakisma: true);

        var bulunan = e.BulunanEsya!;
        var bulanMi = bulunan.KullaniciId == kullaniciId;

        await using var islem = await _uow.IslemBaslatAsync(ct);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Iptal, Simdi);
        e.EngelleyenKullaniciId = kullaniciId;
        if (e.TeslimKaydi is not null) KoduGecersizKil(e.TeslimKaydi);

        await _bildirim.EkleAsync(bulanMi ? e.KaybedenKullaniciId : bulunan.KullaniciId, BildirimTuru.EslesmeIptal,
            "Eşleşme kapatıldı", $"\"{bulunan.Baslik}\" eşleşmesi karşı tarafça kapatıldı; mesajlaşma sona erdi.",
            esya: bulunan, eslesme: e, ct: ct);

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, Simdi, ct, bulunan, e.KayipEsya);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
        return await DetayAsync(kullaniciId, e.Id, ct);
    }

    // ------------------------------------------------------------------ Yardımcılar

    private async Task<Eslesme> YukleAsync(int eslesmeId, int kullaniciId, CancellationToken ct)
    {
        var e = await _uow.Eslesmeler.AyrintiliGetirAsync(eslesmeId, ct) ?? throw new BulunamadiHatasi("Eşleşme bulunamadı.");
        TarafOldugunuDogrula(e, kullaniciId);
        return e;
    }

    private static void TarafOldugunuDogrula(Eslesme e, int kullaniciId)
    {
        var kaybeden = e.KaybedenKullaniciId == kullaniciId;
        var bulan = e.BulunanEsya!.KullaniciId == kullaniciId && e.Durum != EslesmeDurumu.Onerildi;
        // Taraf olmayanlara kaydın varlığını bile belli etme.
        if (!kaybeden && !bulan) throw new BulunamadiHatasi("Eşleşme bulunamadı.");
    }

    private static void KoduGecersizKil(TeslimKaydi kayit)
    {
        kayit.KodOzeti = null;
        kayit.KodGecerlilikBitis = null;
        kayit.HataliDenemeSayisi = 0;
    }

    /// <summary>Tuzlu SHA-256 özeti: "tuz.ozet" (Base64). Kod düz metin saklanmaz.</summary>
    internal static string KodOzeti(string kod, byte[]? tuz)
    {
        tuz ??= RandomNumberGenerator.GetBytes(16);
        var ozet = SHA256.HashData([.. tuz, .. Encoding.UTF8.GetBytes(kod)]);
        return $"{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(ozet)}";
    }

    internal static bool KodDogruMu(string kod, string kayitliOzet)
    {
        var parcalar = kayitliOzet.Split('.');
        if (parcalar.Length != 2) return false;
        var tuz = Convert.FromBase64String(parcalar[0]);
        var beklenen = Convert.FromBase64String(parcalar[1]);
        var gelen = SHA256.HashData([.. tuz, .. Encoding.UTF8.GetBytes(kod.Trim())]);
        return CryptographicOperations.FixedTimeEquals(beklenen, gelen);
    }

    private async Task<Dictionary<int, int>> OkunmamisMesajlarAsync(int kullaniciId, List<int> eslesmeIdleri, CancellationToken ct)
    {
        if (eslesmeIdleri.Count == 0) return [];
        return await _uow.Mesajlar.SorguIzlemesiz()
            .Where(m => eslesmeIdleri.Contains(m.EslesmeId) && m.AliciKullaniciId == kullaniciId && m.OkunmaTarihi == null)
            .GroupBy(m => m.EslesmeId)
            .Select(g => new { g.Key, Adet = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Adet, ct);
    }

    private EslesmeDto Dto(Eslesme e, int kullaniciId, int okunmamis)
    {
        var bulunan = e.BulunanEsya!;
        var bulanMi = bulunan.KullaniciId == kullaniciId;
        var rol = bulanMi ? RolBulan : RolKaybeden;
        var etkin = EslestirmeKurali.EtkinMi(bulunan);
        var kayit = e.TeslimKaydi;
        var kodGecerli = kayit?.KodOzeti is not null && kayit.KodGecerlilikBitis >= Simdi;

        string? karsiTaraf = null;
        if (e.Durum is EslesmeDurumu.Onaylandi or EslesmeDurumu.TeslimEdildi)
            karsiTaraf = bulanMi ? e.KaybedenKullanici?.AdSoyad : bulunan.Kullanici?.AdSoyad;

        var onayli = e.Durum == EslesmeDurumu.Onaylandi;
        var guvenlikte = bulunan.GuvenligeBirakildi;
        var islemler = new EslesmeIslemleriDto(
            TalepEdebilir: !bulanMi && e.Durum == EslesmeDurumu.Onerildi && etkin,
            KararVerebilir: bulanMi && e.Durum == EslesmeDurumu.TalepEdildi && bulunan.Durum != EsyaDurumu.SahiplikDogrulandi,
            IptalEdebilir: bulanMi
                ? onayli
                : e.Durum is EslesmeDurumu.Onerildi or EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi,
            TeslimKoduOlusturabilir: !bulanMi && onayli && !guvenlikte,
            TeslimAlabilir: bulanMi && onayli && kodGecerli && !guvenlikte,
            GuvenliktenTeslimAlabilir: !bulanMi && onayli && guvenlikte,
            Bildirebilir: e.Durum != EslesmeDurumu.Onerildi,
            Engelleyebilir: e.Durum is EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi);

        return new EslesmeDto(
            e.Id, e.Durum, Etiketler.Durum(e.Durum), e.Kaynak, rol,
            Donusturucu.Ozet(bulunan, kullaniciId),
            e.KayipEsyaId, e.KayipEsya?.Baslik,
            e.TalepAciklamasi, e.RedNedeni,
            e.OlusturmaTarihi, e.TalepTarihi, e.KararTarihi,
            karsiTaraf,
            kodGecerli,
            kodGecerli ? kayit!.KodGecerlilikBitis : null,
            kayit?.TeslimTarihi,
            e.Durum is EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi,
            okunmamis,
            islemler);
    }
}
