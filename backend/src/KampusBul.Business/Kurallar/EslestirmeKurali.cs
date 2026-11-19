using KampusBul.Entity;
using KampusBul.Entity.Enumlar;

namespace KampusBul.Business.Kurallar;

/// <summary>
/// Eşleştirme kuralı (rehber, Bölüm 3): aynı kategori + aynı konum + olay tarihleri arasında en fazla ±3 gün.
/// Yalnızca karşı türdeki (kayıp ↔ bulunan), etkin, yayında olan ve farklı öğrencilere ait ilanlar eşleşir.
/// Aynı kural EsyaRepository.EslesmeAdaylariniGetirAsync içinde SQL sorgusu olarak da uygulanır.
/// </summary>
public static class EslestirmeKurali
{
    public static bool EtkinMi(Esya e) =>
        !e.YayindanKaldirildi && e.Durum is EsyaDurumu.Acik or EsyaDurumu.EslesmeBulundu;

    public static bool EslesirMi(Esya a, Esya b, int gunAraligi)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Tur == b.Tur) return false;
        if (a.KullaniciId == b.KullaniciId) return false;
        if (a.KategoriId != b.KategoriId) return false;
        if (a.KonumId != b.KonumId) return false;
        if (!EtkinMi(a) || !EtkinMi(b)) return false;

        var fark = Math.Abs(a.OlayTarihi.DayNumber - b.OlayTarihi.DayNumber);
        return fark <= gunAraligi;
    }
}
