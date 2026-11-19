namespace KampusBul.Business;

/// <summary>appsettings.json → "Ilan" bölümü.</summary>
public class IlanAyarlari
{
    public const string Bolum = "Ilan";

    /// <summary>Sahibi çıkmayan ilanın "Süresi Doldu" olacağı gün sayısı (rehber: 60).</summary>
    public int GecerlilikGun { get; set; } = 60;
    /// <summary>Eşleştirme penceresi: olay tarihleri arasındaki en fazla fark (rehber: ±3 gün).</summary>
    public int EslestirmeGunAraligi { get; set; } = 3;
    public int MaksFotografSayisi { get; set; } = 3;
    public long MaksFotografBayt { get; set; } = 5 * 1024 * 1024;
    /// <summary>Bir kullanıcının aynı eşya için reddedilebilecek en fazla talep sayısı (gizli ayrıntı tahminini engeller).</summary>
    public int MaksReddedilenTalep { get; set; } = 2;
    /// <summary>Süre dolumu görevinin çalışma aralığı.</summary>
    public int SureKontrolAraligiDakika { get; set; } = 60;
}

/// <summary>appsettings.json → "Teslim" bölümü.</summary>
public class TeslimAyarlari
{
    public const string Bolum = "Teslim";

    public int KodUzunlugu { get; set; } = 6;
    public int MaksHataliDeneme { get; set; } = 5;
    public int KodGecerlilikSaat { get; set; } = 72;
}

/// <summary>appsettings.json → "Eposta" bölümü. Şifre yalnızca ortam değişkeni / user-secrets ile verilir.</summary>
public class EpostaAyarlari
{
    public const string Bolum = "Eposta";

    /// <summary>false ise e-postalar gönderilmez, yalnızca günlüğe (log) yazılır (geliştirme ortamı).</summary>
    public bool Etkin { get; set; }
    public string SmtpSunucu { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    /// <summary>"StartTls" (587), "SslOnConnect" (465) ya da "Yok" (yalnızca yerel test sunucusu).</summary>
    public string Guvenlik { get; set; } = "StartTls";
    public string? KullaniciAdi { get; set; }
    public string? Sifre { get; set; }
    public string GonderenAdres { get; set; } = "no-reply@kampusbul.local";
    public string GonderenAd { get; set; } = "KampüsBul";
    public int GonderimAraligiSaniye { get; set; } = 30;
    public int MaksDeneme { get; set; } = 5;
}

/// <summary>appsettings.json → "Uygulama" bölümü.</summary>
public class UygulamaAyarlari
{
    public const string Bolum = "Uygulama";

    /// <summary>E-postalardaki bağlantıların açılacağı ön yüz adresi.</summary>
    public string OnYuzAdresi { get; set; } = "https://localhost:5173";
    /// <summary>Kayıt yalnızca bu alan adıyla yapılabilir (rehber: @ogr.selcuk.edu.tr).</summary>
    public string IzinliEpostaAlanAdi { get; set; } = "ogr.selcuk.edu.tr";
    public string KvkkMetinSurumu { get; set; } = "1.0";
}

/// <summary>appsettings.json → "Depolama" bölümü.</summary>
public class DepolamaAyarlari
{
    public const string Bolum = "Depolama";

    /// <summary>Fotoğrafların saklanacağı klasör (göreli ise uygulama köküne göre).</summary>
    public string Klasor { get; set; } = "App_Data/yuklemeler";
}
