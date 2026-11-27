using System.Globalization;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;

namespace KampusBul.Business.Servisler;

/// <summary>Uygunsuz ilan denetimi ve istatistik paneli (rehber: yönetici rolü proje ekibindedir).</summary>
public interface IYoneticiServisi
{
    Task<IReadOnlyList<DenetimIlaniDto>> DenetimListesiAsync(bool yalnizcaIncelemeBekleyen, CancellationToken ct = default);
    Task KaldirAsync(int yoneticiId, int esyaId, string neden, CancellationToken ct = default);
    Task UygunBulAsync(int yoneticiId, int esyaId, CancellationToken ct = default);
    Task YenidenYayinlaAsync(int yoneticiId, int esyaId, CancellationToken ct = default);
    Task<IstatistikDto> IstatistiklerAsync(CancellationToken ct = default);

    /// <summary>Eşleşmelerde karşı tarafın bildirilmesi (buluşma güvenliği / anlaşmazlık).</summary>
    Task<IReadOnlyList<KullaniciBildirimiDto>> KullaniciBildirimleriAsync(bool yalnizcaIncelenmemis, CancellationToken ct = default);
    Task BildirimIncelendiAsync(int bildirimId, CancellationToken ct = default);
    /// <summary>Bildirilen eşleşmeyi kapatır (mesajlaşma durur, teslim kodu geçersizleşir).</summary>
    Task EslesmeyiKapatAsync(int yoneticiId, int eslesmeId, CancellationToken ct = default);
}

public sealed class YoneticiServisi : IYoneticiServisi
{
    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly TimeProvider _saat;

    public YoneticiServisi(IUnitOfWork uow, IBildirimServisi bildirim, TimeProvider saat)
    {
        _uow = uow;
        _bildirim = bildirim;
        _saat = saat;
    }

    public async Task<IReadOnlyList<DenetimIlaniDto>> DenetimListesiAsync(bool yalnizcaIncelemeBekleyen, CancellationToken ct = default)
    {
        var q = _uow.Esyalar.SorguIzlemesiz()
            .Include(e => e.Kategori).Include(e => e.Konum).Include(e => e.Fotograflar).Include(e => e.Kullanici)
            .AsSplitQuery();
        q = yalnizcaIncelemeBekleyen
            ? q.Where(e => e.IncelemeBekliyor)
            : q.Where(e => e.SikayetSayisi > 0 || e.YayindanKaldirildi);

        var ilanlar = await q.OrderByDescending(e => e.IncelemeBekliyor).ThenByDescending(e => e.SikayetSayisi)
            .ThenByDescending(e => e.OlusturmaTarihi).Take(200).ToListAsync(ct);
        var idler = ilanlar.Select(e => e.Id).ToList();

        // Şikâyetler her yöneticiye ayrı bildirim olarak düşer; şikâyet eden kişiye göre tekilleştir.
        var sikayetler = await _uow.Bildirimler.SorguIzlemesiz()
            .Where(b => b.Tur == BildirimTuru.UygunsuzIlanBildirimi && b.IlgiliEsyaId != null && idler.Contains(b.IlgiliEsyaId.Value))
            .Select(b => new { EsyaId = b.IlgiliEsyaId!.Value, b.GonderenKullaniciId, b.Icerik, b.OlusturmaTarihi })
            .ToListAsync(ct);

        return ilanlar.Select(e => new DenetimIlaniDto(
                Donusturucu.Ozet(e, kullaniciId: 0),
                e.Aciklama,
                e.Renk,
                e.Marka,
                e.SikayetSayisi,
                e.IncelemeBekliyor,
                e.YayindanKaldirildi,
                e.KaldirmaNedeni,
                e.Kullanici?.OgrenciNo ?? string.Empty,
                sikayetler.Where(s => s.EsyaId == e.Id)
                    .DistinctBy(s => s.GonderenKullaniciId)
                    .OrderByDescending(s => s.OlusturmaTarihi)
                    .Select(s => new SikayetOzetDto(s.Icerik, s.OlusturmaTarihi))
                    .ToList()))
            .ToList();
    }

    public async Task KaldirAsync(int yoneticiId, int esyaId, string neden, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct) ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (e.YayindanKaldirildi) throw new IsKuraliHatasi("İlan zaten yayından kaldırılmış.", cakisma: true);
        var simdi = _saat.GetUtcNow().UtcDateTime;

        await using var islem = await _uow.IslemBaslatAsync(ct);
        e.YayindanKaldirildi = true;
        e.IncelemeBekliyor = false;
        e.KaldirmaNedeni = neden.Trim();
        e.GuncellemeTarihi = simdi;

        // Kaldırılan ilana bağlı açık eşleşmeleri kapat.
        var acik = await _uow.Eslesmeler.Sorgu()
            .Include(x => x.BulunanEsya).Include(x => x.KayipEsya).Include(x => x.TeslimKaydi)
            .Where(x => (x.BulunanEsyaId == e.Id || x.KayipEsyaId == e.Id) && EslesmeRepository.AcikDurumlar.Contains(x.Durum))
            .ToListAsync(ct);
        var etkilenen = new List<Esya>();
        foreach (var x in acik)
        {
            if (x.KayipEsyaId == e.Id && x.BulunanEsyaId != e.Id && x.Durum != EslesmeDurumu.Onerildi)
            {
                // Kaybedenin kayıp ilanı kaldırıldıysa bile bulunan eşyaya talebi sürebilir; yalnızca bağı kopar.
                x.KayipEsyaId = null;
                continue;
            }
            DurumMakinesi.GecisYap(x, EslesmeDurumu.Iptal, simdi);
            if (x.TeslimKaydi is not null) x.TeslimKaydi.KodOzeti = null;
            if (x.BulunanEsya is not null && x.BulunanEsyaId != e.Id) etkilenen.Add(x.BulunanEsya);
            if (x.KayipEsya is not null && x.KayipEsyaId != e.Id) etkilenen.Add(x.KayipEsya);
            var digerTaraf = x.BulunanEsyaId == e.Id ? x.KaybedenKullaniciId : x.BulunanEsya!.KullaniciId;
            if (x.Durum != EslesmeDurumu.Onerildi && digerTaraf != e.KullaniciId)
                await _bildirim.EkleAsync(digerTaraf, BildirimTuru.EslesmeIptal, "Eşleşme kapatıldı",
                    "Eşleşmenize konu olan ilan yönetici tarafından yayından kaldırıldı.", eslesme: x, ct: ct);
        }

        await _bildirim.EkleAsync(e.KullaniciId, BildirimTuru.IlanKaldirildi, "İlanınız yayından kaldırıldı",
            $"\"{e.Baslik}\" ilanınız yönetici incelemesi sonucu yayından kaldırıldı. Neden: {e.KaldirmaNedeni}",
            esya: e, gonderenId: yoneticiId, ct: ct);

        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, etkilenen.ToArray());
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, e);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
    }

    public async Task UygunBulAsync(int yoneticiId, int esyaId, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct) ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        e.IncelemeBekliyor = false;
        e.GuncellemeTarihi = _saat.GetUtcNow().UtcDateTime;
        await _uow.KaydetAsync(ct);
    }

    public async Task YenidenYayinlaAsync(int yoneticiId, int esyaId, CancellationToken ct = default)
    {
        var e = await _uow.Esyalar.Sorgu().FirstOrDefaultAsync(x => x.Id == esyaId, ct) ?? throw new BulunamadiHatasi("İlan bulunamadı.");
        if (!e.YayindanKaldirildi) throw new IsKuraliHatasi("İlan zaten yayında.", cakisma: true);
        e.YayindanKaldirildi = false;
        e.KaldirmaNedeni = null;
        e.IncelemeBekliyor = false;
        e.GuncellemeTarihi = _saat.GetUtcNow().UtcDateTime;
        await _bildirim.EkleAsync(e.KullaniciId, BildirimTuru.Sistem, "İlanınız yeniden yayında",
            $"\"{e.Baslik}\" ilanınız yönetici tarafından yeniden yayına alındı.", esya: e, gonderenId: yoneticiId, ct: ct);
        await _uow.KaydetAsync(ct);
    }

    public async Task<IReadOnlyList<KullaniciBildirimiDto>> KullaniciBildirimleriAsync(bool yalnizcaIncelenmemis, CancellationToken ct = default)
    {
        // Her bildirim her yöneticiye ayrı satır olarak düşer; (bildiren, eşleşme) çiftine göre tekilleştirilir.
        // "İncelendi" = o çiftin tüm kopyaları okundu.
        var satirlar = await _uow.Bildirimler.SorguIzlemesiz()
            .Where(b => b.Tur == BildirimTuru.KullaniciBildirimi && b.IlgiliEslesmeId != null && b.GonderenKullaniciId != null)
            .Select(b => new
            {
                b.Id,
                EslesmeId = b.IlgiliEslesmeId!.Value,
                GonderenId = b.GonderenKullaniciId!.Value,
                b.Icerik,
                b.OlusturmaTarihi,
                b.Okundu,
                Baslik = b.IlgiliEslesme!.BulunanEsya!.Baslik,
                BulanId = b.IlgiliEslesme.BulunanEsya.KullaniciId,
                b.IlgiliEslesme.KaybedenKullaniciId,
                b.IlgiliEslesme.Durum
            })
            .ToListAsync(ct);

        var kullaniciIdleri = satirlar.SelectMany(s => new[] { s.GonderenId, s.BulanId, s.KaybedenKullaniciId }).Distinct().ToList();
        var numaralar = await _uow.Kullanicilar.SorguIzlemesiz()
            .Where(u => kullaniciIdleri.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.OgrenciNo, ct);

        var liste = satirlar
            .GroupBy(s => (s.EslesmeId, s.GonderenId))
            .Select(g =>
            {
                var s = g.OrderBy(x => x.Id).First();
                var bildirilenId = s.GonderenId == s.BulanId ? s.KaybedenKullaniciId : s.BulanId;
                return new KullaniciBildirimiDto(
                    s.Id, s.EslesmeId, s.Baslik,
                    numaralar.GetValueOrDefault(s.GonderenId, "?"),
                    numaralar.GetValueOrDefault(bildirilenId, "?"),
                    s.Icerik, s.OlusturmaTarihi, s.Durum, Etiketler.Durum(s.Durum),
                    g.All(x => x.Okundu));
            })
            .Where(d => !yalnizcaIncelenmemis || !d.Incelendi)
            .OrderBy(d => d.Incelendi).ThenByDescending(d => d.Tarih)
            .ToList();
        return liste;
    }

    public async Task BildirimIncelendiAsync(int bildirimId, CancellationToken ct = default)
    {
        var b = await _uow.Bildirimler.SorguIzlemesiz()
                    .FirstOrDefaultAsync(x => x.Id == bildirimId && x.Tur == BildirimTuru.KullaniciBildirimi, ct)
                ?? throw new BulunamadiHatasi("Bildirim bulunamadı.");
        await _uow.Bildirimler.Sorgu()
            .Where(x => x.Tur == BildirimTuru.KullaniciBildirimi && x.IlgiliEslesmeId == b.IlgiliEslesmeId && x.GonderenKullaniciId == b.GonderenKullaniciId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Okundu, true), ct);
    }

    public async Task EslesmeyiKapatAsync(int yoneticiId, int eslesmeId, CancellationToken ct = default)
    {
        var e = await _uow.Eslesmeler.Sorgu()
                    .Include(x => x.BulunanEsya).Include(x => x.KayipEsya).Include(x => x.TeslimKaydi)
                    .FirstOrDefaultAsync(x => x.Id == eslesmeId, ct)
                ?? throw new BulunamadiHatasi("Eşleşme bulunamadı.");
        if (DurumMakinesi.SonDurumMu(e.Durum)) throw new IsKuraliHatasi("Eşleşme zaten kapalı.", cakisma: true);

        var simdi = _saat.GetUtcNow().UtcDateTime;
        await using var islem = await _uow.IslemBaslatAsync(ct);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Iptal, simdi);
        if (e.TeslimKaydi is not null) { e.TeslimKaydi.KodOzeti = null; e.TeslimKaydi.KodGecerlilikBitis = null; }
        foreach (var alici in new[] { e.KaybedenKullaniciId, e.BulunanEsya!.KullaniciId })
        {
            await _bildirim.EkleAsync(alici, BildirimTuru.EslesmeIptal, "Eşleşme yönetici tarafından kapatıldı",
                $"\"{e.BulunanEsya.Baslik}\" eşleşmesi bir bildirim üzerine yönetici tarafından kapatıldı.",
                esya: e.BulunanEsya, eslesme: e, gonderenId: yoneticiId, ct: ct);
        }
        await _uow.KaydetAsync(ct);
        await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, e.BulunanEsya, e.KayipEsya);
        await _uow.KaydetAsync(ct);
        await islem.CommitAsync(ct);
    }

    public async Task<IstatistikDto> IstatistiklerAsync(CancellationToken ct = default)
    {
        var kullanici = await _uow.Kullanicilar.SorguIzlemesiz().CountAsync(u => u.EmailConfirmed, ct);

        // Pilot ölçeğinde (yüzlerce ilan) özet satırları belleğe almak, sağlayıcıdan bağımsız ve yeterince hızlıdır.
        var ilanlar = await _uow.Esyalar.SorguIzlemesiz()
            .Select(e => new { e.Id, e.Tur, e.Durum, KategoriAd = e.Kategori!.Ad, KonumAd = e.Konum!.Ad, e.OlusturmaTarihi, e.IncelemeBekliyor })
            .ToListAsync(ct);
        var teslimler = await _uow.TeslimKayitlari.SorguIzlemesiz()
            .Where(t => t.TeslimTarihi != null)
            .Select(t => new { t.TeslimTarihi, BulunanOlusturma = t.Eslesme!.BulunanEsya!.OlusturmaTarihi })
            .ToListAsync(ct);

        var bulunan = ilanlar.Count(e => e.Tur == EsyaTuru.Bulunan);
        var teslimEdilenBulunan = ilanlar.Count(e => e.Tur == EsyaTuru.Bulunan && e.Durum == EsyaDurumu.TeslimEdildi);
        double? ortalamaGun = teslimler.Count == 0
            ? null
            : Math.Round(teslimler.Average(t => (t.TeslimTarihi!.Value - t.BulunanOlusturma).TotalDays), 2);

        var durumlar = Enum.GetValues<EsyaDurumu>()
            .Select(d => new EtiketDegerDto(
                d == EsyaDurumu.Acik ? "Kayıp / Bulundu" : Etiketler.Durum(EsyaTuru.Bulunan, d),
                ilanlar.Count(e => e.Durum == d)))
            .ToList();

        var aylar = ilanlar.GroupBy(e => e.OlusturmaTarihi.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .OrderBy(g => g.Key)
            .Select(g => new AylikIlanDto(g.Key,
                g.Count(e => e.Tur == EsyaTuru.Kayip),
                g.Count(e => e.Tur == EsyaTuru.Bulunan),
                g.Count(e => e.Tur == EsyaTuru.Bulunan && e.Durum == EsyaDurumu.TeslimEdildi)))
            .ToList();

        return new IstatistikDto(
            kullanici,
            ilanlar.Count,
            ilanlar.Count(e => e.Tur == EsyaTuru.Kayip),
            bulunan,
            teslimEdilenBulunan,
            bulunan == 0 ? 0 : Math.Round(100.0 * teslimEdilenBulunan / bulunan, 1),
            ortalamaGun,
            ilanlar.Count(e => e.IncelemeBekliyor),
            durumlar,
            ilanlar.GroupBy(e => e.KategoriAd).Select(g => new EtiketDegerDto(g.Key, g.Count())).OrderByDescending(x => x.Deger).ToList(),
            ilanlar.GroupBy(e => e.KonumAd).Select(g => new EtiketDegerDto(g.Key, g.Count())).OrderByDescending(x => x.Deger).ToList(),
            aylar);
    }
}
