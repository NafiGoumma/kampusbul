using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;

namespace KampusBul.Business.Servisler;

/// <summary>Varlık → DTO dönüşümleri. Gizli ayrıntı hiçbir DTO'ya aktarılmaz.</summary>
internal static class Donusturucu
{
    public static EsyaOzetDto Ozet(Esya e, int kullaniciId) => new(
        e.Id,
        e.Tur,
        e.Baslik,
        e.KategoriId,
        e.Kategori?.Ad ?? string.Empty,
        e.KonumId,
        e.Konum?.Ad ?? string.Empty,
        e.OlayTarihi,
        e.Durum,
        Etiketler.Durum(e.Tur, e.Durum),
        e.OlusturmaTarihi,
        e.Fotograflar.OrderBy(f => f.Sira).Select(f => (int?)f.Id).FirstOrDefault(),
        e.KullaniciId == kullaniciId,
        e.GuvenligeBirakildi);
}

/// <summary>Rol sorguları (Identity üzerinden).</summary>
public interface IKullaniciSorgulari
{
    Task<IReadOnlyList<int>> YoneticiIdleriAsync(CancellationToken ct = default);
}

public sealed class KullaniciSorgulari : IKullaniciSorgulari
{
    private readonly UserManager<Kullanici> _kullanicilar;

    public KullaniciSorgulari(UserManager<Kullanici> kullanicilar) => _kullanicilar = kullanicilar;

    public async Task<IReadOnlyList<int>> YoneticiIdleriAsync(CancellationToken ct = default) =>
        (await _kullanicilar.GetUsersInRoleAsync(Roller.Yonetici)).Select(u => u.Id).ToList();
}

/// <summary>
/// Eşleşmeler değiştikten (ve kaydedildikten) sonra ilgili ilanların durumunu
/// veritabanındaki açık eşleşmelere göre yeniden hesaplar.
/// </summary>
internal static class IlanDurumGuncelleyici
{
    public static async Task GuncelleAsync(IUnitOfWork uow, DateTime simdi, CancellationToken ct, params Esya?[] esyalar)
    {
        foreach (var esya in esyalar.Where(e => e is not null).DistinctBy(e => e!.Id))
        {
            var acik = (await uow.Eslesmeler.AcikEslesmeleriGetirAsync(esya!.Id, ct))
                .Where(e => EslesmeRepository.AcikDurumlar.Contains(e.Durum));
            DurumMakinesi.DurumuEslesmelereGoreGuncelle(esya, acik, simdi);
        }
    }

    public static bool AcikMi(EslesmeDurumu d) => EslesmeRepository.AcikDurumlar.Contains(d);
}
