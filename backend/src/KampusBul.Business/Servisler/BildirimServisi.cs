using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

public interface IBildirimServisi
{
    /// <summary>
    /// Bildirimi iş birimine (UoW) ekler; kaydetmez. <paramref name="eposta"/> true ise bildirim
    /// giden kutusuna alınır ve arka plan görevi e-postayı gönderir.
    /// </summary>
    Task EkleAsync(int aliciId, BildirimTuru tur, string baslik, string icerik,
        Esya? esya = null, Eslesme? eslesme = null, int? gonderenId = null, bool eposta = true,
        CancellationToken ct = default);

    Task<SayfaliSonuc<BildirimDto>> ListeleAsync(int kullaniciId, int sayfa, int sayfaBoyutu, bool yalnizcaOkunmamis, CancellationToken ct = default);
    Task<int> OkunmamisSayisiAsync(int kullaniciId, CancellationToken ct = default);
    Task OkunduAsync(int kullaniciId, int bildirimId, CancellationToken ct = default);
    Task TumunuOkunduAsync(int kullaniciId, CancellationToken ct = default);
}

public sealed class BildirimServisi : IBildirimServisi
{
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _saat;

    public BildirimServisi(IUnitOfWork uow, TimeProvider saat)
    {
        _uow = uow;
        _saat = saat;
    }

    public async Task EkleAsync(int aliciId, BildirimTuru tur, string baslik, string icerik,
        Esya? esya = null, Eslesme? eslesme = null, int? gonderenId = null, bool eposta = true,
        CancellationToken ct = default)
    {
        var bildirim = new Bildirim
        {
            KullaniciId = aliciId,
            Tur = tur,
            Baslik = Kisalt(baslik, 150),
            Icerik = Kisalt(icerik, 1000),
            GonderenKullaniciId = gonderenId,
            OlusturmaTarihi = _saat.GetUtcNow().UtcDateTime,
            EpostaDurumu = eposta ? EpostaDurumu.Bekliyor : EpostaDurumu.Gerekmiyor
        };
        // Navigasyon üzerinden bağla: henüz kaydedilmemiş ilan/eşleşmelerin kimliği kayıtta düzelir.
        if (esya is not null) { if (esya.Id > 0) bildirim.IlgiliEsyaId = esya.Id; else bildirim.IlgiliEsya = esya; }
        if (eslesme is not null) { if (eslesme.Id > 0) bildirim.IlgiliEslesmeId = eslesme.Id; else bildirim.IlgiliEslesme = eslesme; }

        await _uow.Bildirimler.EkleAsync(bildirim, ct);
    }

    public async Task<SayfaliSonuc<BildirimDto>> ListeleAsync(int kullaniciId, int sayfa, int sayfaBoyutu, bool yalnizcaOkunmamis, CancellationToken ct = default)
    {
        sayfa = Math.Max(1, sayfa);
        sayfaBoyutu = Math.Clamp(sayfaBoyutu, 1, 50);
        var q = _uow.Bildirimler.SorguIzlemesiz().Where(b => b.KullaniciId == kullaniciId);
        if (yalnizcaOkunmamis) q = q.Where(b => !b.Okundu);

        var toplam = await q.CountAsync(ct);
        var ogeler = await q.OrderByDescending(b => b.OlusturmaTarihi).ThenByDescending(b => b.Id)
            .Skip((sayfa - 1) * sayfaBoyutu).Take(sayfaBoyutu)
            .Select(b => new BildirimDto(b.Id, b.Tur, b.Baslik, b.Icerik, b.IlgiliEsyaId, b.IlgiliEslesmeId, b.Okundu, b.OlusturmaTarihi))
            .ToListAsync(ct);
        return new SayfaliSonuc<BildirimDto>(ogeler, toplam, sayfa, sayfaBoyutu);
    }

    public Task<int> OkunmamisSayisiAsync(int kullaniciId, CancellationToken ct = default) =>
        _uow.Bildirimler.SorguIzlemesiz().CountAsync(b => b.KullaniciId == kullaniciId && !b.Okundu, ct);

    public async Task OkunduAsync(int kullaniciId, int bildirimId, CancellationToken ct = default)
    {
        var b = await _uow.Bildirimler.Sorgu().FirstOrDefaultAsync(x => x.Id == bildirimId && x.KullaniciId == kullaniciId, ct)
                ?? throw new BulunamadiHatasi("Bildirim bulunamadı.");
        b.Okundu = true;
        await _uow.KaydetAsync(ct);
    }

    public Task TumunuOkunduAsync(int kullaniciId, CancellationToken ct = default) =>
        _uow.Bildirimler.Sorgu()
            .Where(b => b.KullaniciId == kullaniciId && !b.Okundu)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Okundu, true), ct);

    private static string Kisalt(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";
}

public interface IBildirimEpostaServisi
{
    /// <summary>Giden kutusundaki (EpostaDurumu = Bekliyor) bildirimlerin e-postalarını gönderir.</summary>
    Task<int> BekleyenleriGonderAsync(int adet, CancellationToken ct = default);
}

public sealed class BildirimEpostaServisi : IBildirimEpostaServisi
{
    private readonly IUnitOfWork _uow;
    private readonly IEpostaGonderici _gonderici;
    private readonly TimeProvider _saat;
    private readonly EpostaAyarlari _eposta;
    private readonly UygulamaAyarlari _uygulama;
    private readonly ILogger<BildirimEpostaServisi> _log;

    public BildirimEpostaServisi(IUnitOfWork uow, IEpostaGonderici gonderici, TimeProvider saat,
        IOptions<EpostaAyarlari> eposta, IOptions<UygulamaAyarlari> uygulama, ILogger<BildirimEpostaServisi> log)
    {
        _uow = uow;
        _gonderici = gonderici;
        _saat = saat;
        _eposta = eposta.Value;
        _uygulama = uygulama.Value;
        _log = log;
    }

    public async Task<int> BekleyenleriGonderAsync(int adet, CancellationToken ct = default)
    {
        var bekleyenler = await _uow.Bildirimler.Sorgu()
            .Include(b => b.Kullanici)
            .Where(b => b.EpostaDurumu == EpostaDurumu.Bekliyor)
            .OrderBy(b => b.Id)
            .Take(adet)
            .ToListAsync(ct);

        var gonderilen = 0;
        foreach (var b in bekleyenler)
        {
            var alici = b.Kullanici;
            if (alici?.Email is null || !alici.EmailConfirmed)
            {
                b.EpostaDurumu = EpostaDurumu.Gerekmiyor;
                continue;
            }

            var baglanti = b.IlgiliEslesmeId is { } eid
                ? $"{_uygulama.OnYuzAdresi.TrimEnd('/')}/eslesmeler/{eid}"
                : b.IlgiliEsyaId is { } iid
                    ? $"{_uygulama.OnYuzAdresi.TrimEnd('/')}/ilanlar/{iid}"
                    : $"{_uygulama.OnYuzAdresi.TrimEnd('/')}/bildirimler";
            try
            {
                b.EpostaDenemeSayisi++;
                await _gonderici.GonderAsync(alici.Email, $"KampüsBul: {b.Baslik}",
                    EpostaSablonu.Olustur(b.Baslik, b.Icerik, baglanti, "KampüsBul'da görüntüle"), ct);
                b.EpostaDurumu = EpostaDurumu.Gonderildi;
                b.EpostaGonderimTarihi = _saat.GetUtcNow().UtcDateTime;
                gonderilen++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogWarning(ex, "Bildirim {Id} e-postası gönderilemedi (deneme {Deneme}).", b.Id, b.EpostaDenemeSayisi);
                if (b.EpostaDenemeSayisi >= _eposta.MaksDeneme) b.EpostaDurumu = EpostaDurumu.Basarisiz;
            }
        }

        await _uow.KaydetAsync(ct);
        return gonderilen;
    }
}
