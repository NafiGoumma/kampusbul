using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;

namespace KampusBul.Business.Servisler;

/// <summary>
/// Site içi mesajlaşma: yalnızca bir eşleşmenin iki tarafı arasında, talep açıldıktan teslime kadar.
/// Telefon numarası paylaşımını önlemek için numara benzeri diziler gizlenir.
/// </summary>
public interface IMesajServisi
{
    Task<IReadOnlyList<KonusmaDto>> KonusmalarAsync(int kullaniciId, CancellationToken ct = default);
    Task<IReadOnlyList<MesajDto>> ListeleAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default);
    Task<MesajDto> GonderAsync(int kullaniciId, int eslesmeId, string icerik, CancellationToken ct = default);
}

public sealed class MesajServisi : IMesajServisi
{
    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly TimeProvider _saat;

    public MesajServisi(IUnitOfWork uow, IBildirimServisi bildirim, TimeProvider saat)
    {
        _uow = uow;
        _bildirim = bildirim;
        _saat = saat;
    }

    public async Task<IReadOnlyList<KonusmaDto>> KonusmalarAsync(int kullaniciId, CancellationToken ct = default)
    {
        var eslesmeler = await _uow.Eslesmeler.SorguIzlemesiz()
            .Include(e => e.BulunanEsya)
            .Where(e => (e.KaybedenKullaniciId == kullaniciId || e.BulunanEsya!.KullaniciId == kullaniciId)
                        && e.Durum != EslesmeDurumu.Onerildi
                        && (e.Durum == EslesmeDurumu.TalepEdildi || e.Durum == EslesmeDurumu.Onaylandi || e.Mesajlar.Any()))
            .ToListAsync(ct);
        if (eslesmeler.Count == 0) return [];

        var idler = eslesmeler.Select(e => e.Id).ToList();
        var mesajlar = await _uow.Mesajlar.SorguIzlemesiz()
            .Where(m => idler.Contains(m.EslesmeId))
            .Select(m => new { m.EslesmeId, m.Icerik, m.GonderimTarihi, m.AliciKullaniciId, m.OkunmaTarihi })
            .ToListAsync(ct);

        return eslesmeler.Select(e =>
            {
                var buKonusma = mesajlar.Where(m => m.EslesmeId == e.Id).OrderBy(m => m.GonderimTarihi).ToList();
                var son = buKonusma.LastOrDefault();
                return new KonusmaDto(
                    e.Id, e.BulunanEsya!.Baslik,
                    e.BulunanEsya.KullaniciId == kullaniciId ? SahiplikServisi.RolBulan : SahiplikServisi.RolKaybeden,
                    e.Durum, Etiketler.Durum(e.Durum),
                    son?.Icerik, son?.GonderimTarihi,
                    buKonusma.Count(m => m.AliciKullaniciId == kullaniciId && m.OkunmaTarihi == null));
            })
            .OrderByDescending(k => k.SonMesajTarihi ?? DateTime.MinValue)
            .ToList();
    }

    public async Task<IReadOnlyList<MesajDto>> ListeleAsync(int kullaniciId, int eslesmeId, CancellationToken ct = default)
    {
        await TaraflariGetirAsync(kullaniciId, eslesmeId, ct);

        var simdi = _saat.GetUtcNow().UtcDateTime;
        await _uow.Mesajlar.Sorgu()
            .Where(m => m.EslesmeId == eslesmeId && m.AliciKullaniciId == kullaniciId && m.OkunmaTarihi == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.OkunmaTarihi, simdi), ct);

        return await _uow.Mesajlar.SorguIzlemesiz()
            .Where(m => m.EslesmeId == eslesmeId)
            .OrderBy(m => m.GonderimTarihi).ThenBy(m => m.Id)
            .Select(m => new MesajDto(m.Id, m.EslesmeId, m.GonderenKullaniciId == kullaniciId, m.Icerik, m.GonderimTarihi, m.OkunmaTarihi))
            .ToListAsync(ct);
    }

    public async Task<MesajDto> GonderAsync(int kullaniciId, int eslesmeId, string icerik, CancellationToken ct = default)
    {
        var (eslesme, karsiTarafId) = await TaraflariGetirAsync(kullaniciId, eslesmeId, ct);
        if (eslesme.Durum is not (EslesmeDurumu.TalepEdildi or EslesmeDurumu.Onaylandi))
            throw new IsKuraliHatasi("Bu eşleşmede mesajlaşma kapalı.", cakisma: true);

        var temiz = TelefonMaskeleyici.Maskele(icerik.Trim());
        if (temiz.Length == 0) throw new IsKuraliHatasi("Mesaj boş olamaz.");
        if (temiz.Length > 1000) throw new IsKuraliHatasi("Mesaj en fazla 1000 karakter olabilir.");

        var simdi = _saat.GetUtcNow().UtcDateTime;
        var mesaj = new Mesaj
        {
            EslesmeId = eslesme.Id,
            GonderenKullaniciId = kullaniciId,
            AliciKullaniciId = karsiTarafId,
            Icerik = temiz,
            GonderimTarihi = simdi
        };
        await _uow.Mesajlar.EkleAsync(mesaj, ct);

        // Bildirim yağmurunu önle: alıcının bu konuşma için okunmamış mesaj bildirimi yoksa bildir.
        var bekleyenBildirimVar = await _uow.Bildirimler.SorguIzlemesiz().AnyAsync(b =>
            b.KullaniciId == karsiTarafId && b.Tur == BildirimTuru.YeniMesaj && b.IlgiliEslesmeId == eslesme.Id && !b.Okundu, ct);
        if (!bekleyenBildirimVar)
        {
            await _bildirim.EkleAsync(karsiTarafId, BildirimTuru.YeniMesaj, "Yeni mesajınız var",
                $"\"{eslesme.BulunanEsya!.Baslik}\" hakkında yeni bir mesaj aldınız.",
                eslesme: eslesme, ct: ct);
        }

        await _uow.KaydetAsync(ct);
        return new MesajDto(mesaj.Id, mesaj.EslesmeId, true, mesaj.Icerik, mesaj.GonderimTarihi, null);
    }

    private async Task<(Eslesme Eslesme, int KarsiTarafId)> TaraflariGetirAsync(int kullaniciId, int eslesmeId, CancellationToken ct)
    {
        var e = await _uow.Eslesmeler.Sorgu().Include(x => x.BulunanEsya)
                    .FirstOrDefaultAsync(x => x.Id == eslesmeId, ct)
                ?? throw new BulunamadiHatasi("Konuşma bulunamadı.");
        var bulanId = e.BulunanEsya!.KullaniciId;
        if (e.Durum == EslesmeDurumu.Onerildi) throw new BulunamadiHatasi("Konuşma bulunamadı.");
        if (kullaniciId == e.KaybedenKullaniciId) return (e, bulanId);
        if (kullaniciId == bulanId) return (e, e.KaybedenKullaniciId);
        throw new BulunamadiHatasi("Konuşma bulunamadı.");
    }
}
