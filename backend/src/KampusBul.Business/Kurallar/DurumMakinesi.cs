using KampusBul.Entity;
using KampusBul.Entity.Enumlar;

namespace KampusBul.Business.Kurallar;

/// <summary>
/// İlan ve eşleşme durum geçişlerinin tek kaynağı. İzin verilmeyen her geçiş <see cref="IsKuraliHatasi"/> fırlatır.
///
/// İlan: Açık → Eşleşme Bulundu → Sahiplik Doğrulandı → Teslim Edildi; Açık / Eşleşme Bulundu → Süresi Doldu;
/// Açık / Eşleşme Bulundu → Kapatıldı (ilan sahibi kapattı).
/// Geri dönüşler yalnızca talep reddedildiğinde ya da onay iptal edildiğinde olur.
/// </summary>
public static class DurumMakinesi
{
    private static readonly Dictionary<EsyaDurumu, EsyaDurumu[]> EsyaGecisleri = new()
    {
        [EsyaDurumu.Acik] = [EsyaDurumu.EslesmeBulundu, EsyaDurumu.SuresiDoldu, EsyaDurumu.Kapatildi],
        [EsyaDurumu.EslesmeBulundu] = [EsyaDurumu.Acik, EsyaDurumu.SahiplikDogrulandi, EsyaDurumu.SuresiDoldu, EsyaDurumu.Kapatildi],
        // Sahiplik doğrulanmış ilan doğrudan kapatılamaz: önce onay geri alınmalı (teslim süreci atlanmasın).
        [EsyaDurumu.SahiplikDogrulandi] = [EsyaDurumu.TeslimEdildi, EsyaDurumu.EslesmeBulundu, EsyaDurumu.Acik],
        [EsyaDurumu.TeslimEdildi] = [],
        [EsyaDurumu.SuresiDoldu] = [],
        [EsyaDurumu.Kapatildi] = []
    };

    private static readonly Dictionary<EslesmeDurumu, EslesmeDurumu[]> EslesmeGecisleri = new()
    {
        [EslesmeDurumu.Onerildi] = [EslesmeDurumu.TalepEdildi, EslesmeDurumu.Iptal],
        [EslesmeDurumu.TalepEdildi] = [EslesmeDurumu.Onaylandi, EslesmeDurumu.Reddedildi, EslesmeDurumu.Iptal],
        [EslesmeDurumu.Onaylandi] = [EslesmeDurumu.TeslimEdildi, EslesmeDurumu.Iptal],
        [EslesmeDurumu.Reddedildi] = [],
        [EslesmeDurumu.TeslimEdildi] = [],
        [EslesmeDurumu.Iptal] = []
    };

    public static bool GecisGecerliMi(EsyaDurumu mevcut, EsyaDurumu yeni) =>
        mevcut == yeni || EsyaGecisleri[mevcut].Contains(yeni);

    public static bool GecisGecerliMi(EslesmeDurumu mevcut, EslesmeDurumu yeni) =>
        EslesmeGecisleri[mevcut].Contains(yeni);

    public static bool SonDurumMu(EsyaDurumu d) => EsyaGecisleri[d].Length == 0;
    public static bool SonDurumMu(EslesmeDurumu d) => EslesmeGecisleri[d].Length == 0;

    public static void GecisYap(Esya esya, EsyaDurumu yeni, DateTime simdi)
    {
        if (esya.Durum == yeni) return;
        if (!GecisGecerliMi(esya.Durum, yeni))
            throw new IsKuraliHatasi(
                $"İlan durumu '{Etiketler.Durum(esya.Tur, esya.Durum)}' iken '{Etiketler.Durum(esya.Tur, yeni)}' yapılamaz.",
                cakisma: true);

        esya.Durum = yeni;
        esya.GuncellemeTarihi = simdi;
        if (SonDurumMu(yeni)) esya.KapanisTarihi = simdi;
    }

    public static void GecisYap(Eslesme eslesme, EslesmeDurumu yeni, DateTime simdi)
    {
        if (!GecisGecerliMi(eslesme.Durum, yeni))
            throw new IsKuraliHatasi(
                $"Eşleşme durumu '{Etiketler.Durum(eslesme.Durum)}' iken '{Etiketler.Durum(yeni)}' yapılamaz.",
                cakisma: true);

        eslesme.Durum = yeni;
        switch (yeni)
        {
            case EslesmeDurumu.TalepEdildi:
                eslesme.TalepTarihi = simdi;
                break;
            case EslesmeDurumu.Onaylandi:
            case EslesmeDurumu.Reddedildi:
                eslesme.KararTarihi = simdi;
                break;
        }
        if (SonDurumMu(yeni)) eslesme.KapanisTarihi = simdi;
    }

    /// <summary>
    /// İlanın, ona bağlı açık eşleşmelere göre olması gereken durumu.
    /// Onaylı eşleşme varsa Sahiplik Doğrulandı; açık öneri/talep varsa Eşleşme Bulundu; hiçbiri yoksa Açık.
    /// </summary>
    public static EsyaDurumu BeklenenDurum(IEnumerable<Eslesme> acikEslesmeler)
    {
        var liste = acikEslesmeler.ToList();
        if (liste.Any(e => e.Durum == EslesmeDurumu.Onaylandi)) return EsyaDurumu.SahiplikDogrulandi;
        if (liste.Any(e => e.Durum is EslesmeDurumu.Onerildi or EslesmeDurumu.TalepEdildi)) return EsyaDurumu.EslesmeBulundu;
        return EsyaDurumu.Acik;
    }

    /// <summary>Son durumdaki (teslim edilmiş / süresi dolmuş) ilanlara dokunmadan durumu yeniden hesaplar.</summary>
    public static void DurumuEslesmelereGoreGuncelle(Esya esya, IEnumerable<Eslesme> acikEslesmeler, DateTime simdi)
    {
        if (SonDurumMu(esya.Durum)) return;
        GecisYap(esya, BeklenenDurum(acikEslesmeler), simdi);
    }
}
