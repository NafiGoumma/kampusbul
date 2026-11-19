using System.Net.Mail;
using System.Text.RegularExpressions;
using KampusBul.Entity.Enumlar;

namespace KampusBul.Business.Kurallar;

/// <summary>Kayıt e-postası kuralı: yalnızca izinli alan adı (rehber: @ogr.selcuk.edu.tr).</summary>
public static class OgrenciEpostaKurali
{
    public static bool GecerliMi(string? eposta, string izinliAlanAdi)
    {
        if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(izinliAlanAdi)) return false;
        eposta = eposta.Trim();
        if (eposta.Length > 256) return false;
        if (!MailAddress.TryCreate(eposta, out var adres)) return false;
        // "Ad <x@y>" gibi biçimleri ve alt alan adlarını (x@sahte.ogr.selcuk.edu.tr) reddet.
        if (!string.Equals(adres.Address, eposta, StringComparison.OrdinalIgnoreCase)) return false;
        return string.Equals(adres.Host, izinliAlanAdi, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Telefon numarası toplanmaz ve paylaşılmaz: ilan metinlerinde ve mesajlarda 10–13 haneli
/// numara benzeri dizileri gizler (öğrenci numaraları 9 hanedir, etkilenmez).
/// </summary>
public static partial class TelefonMaskeleyici
{
    public const string Yerine = "[telefon numarası gizlendi]";

    [GeneratedRegex(@"(?<!\d)\+?\d(?:[\s\-\.\(\)]{0,2}\d){9,12}(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex NumaraDeseni();

    public static string Maskele(string metin)
    {
        if (string.IsNullOrEmpty(metin)) return metin;
        try
        {
            return NumaraDeseni().Replace(metin, Yerine);
        }
        catch (RegexMatchTimeoutException)
        {
            return metin;
        }
    }
}

/// <summary>Türkiye saatine göre "bugün" (olay tarihleri gün bazındadır).</summary>
public static class TurkiyeSaati
{
    private static readonly TimeZoneInfo Bolge = Bul();

    private static TimeZoneInfo Bul()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT"); }
    }

    public static DateOnly Bugun(TimeProvider saat) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(saat.GetUtcNow().UtcDateTime, Bolge));
}

/// <summary>Kullanıcıya gösterilen Türkçe durum adları.</summary>
public static class Etiketler
{
    public static string Tur(EsyaTuru t) => t == EsyaTuru.Kayip ? "Kayıp" : "Bulunan";

    public static string Durum(EsyaTuru tur, EsyaDurumu d) => d switch
    {
        EsyaDurumu.Acik => tur == EsyaTuru.Kayip ? "Kayıp" : "Bulundu",
        EsyaDurumu.EslesmeBulundu => "Eşleşme Bulundu",
        EsyaDurumu.SahiplikDogrulandi => "Sahiplik Doğrulandı",
        EsyaDurumu.TeslimEdildi => "Teslim Edildi",
        EsyaDurumu.SuresiDoldu => "Süresi Doldu",
        EsyaDurumu.Kapatildi => "Kapatıldı",
        _ => d.ToString()
    };

    public static string Durum(EslesmeDurumu d) => d switch
    {
        EslesmeDurumu.Onerildi => "Önerildi",
        EslesmeDurumu.TalepEdildi => "Talep Edildi",
        EslesmeDurumu.Onaylandi => "Onaylandı",
        EslesmeDurumu.Reddedildi => "Reddedildi",
        EslesmeDurumu.TeslimEdildi => "Teslim Edildi",
        EslesmeDurumu.Iptal => "İptal",
        _ => d.ToString()
    };
}
