using KampusBul.Entity.Enumlar;

namespace KampusBul.Entity;

/// <summary>
/// Bulunan bir eşya ile onu sahiplenen (kaybeden) kişi arasındaki eşleşme ("Eslesmeler" tablosu).
/// Otomatik eşleştirmeyle ya da "Bu benim" talebiyle oluşur.
/// </summary>
public class Eslesme
{
    public int Id { get; set; }

    public int BulunanEsyaId { get; set; }
    public Esya? BulunanEsya { get; set; }

    /// <summary>Kaybedenin kendi kayıp ilanı (talep ilan olmadan açıldıysa boş).</summary>
    public int? KayipEsyaId { get; set; }
    public Esya? KayipEsya { get; set; }

    /// <summary>Sahiplik iddia eden kişi (kaybeden).</summary>
    public int KaybedenKullaniciId { get; set; }
    public Kullanici? KaybedenKullanici { get; set; }

    public EslesmeKaynagi Kaynak { get; set; }
    public EslesmeDurumu Durum { get; set; }

    /// <summary>Kaybedenin gizli ayrıntıya dair tarifi ("Bu benim" talebi).</summary>
    public string? TalepAciklamasi { get; set; }
    public string? RedNedeni { get; set; }

    /// <summary>
    /// Eşleşmeyi "Engelle" ile kapatan taraf. Bulan kişi engellediyse aynı kişi bu eşyaya yeniden talep açamaz.
    /// </summary>
    public int? EngelleyenKullaniciId { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? TalepTarihi { get; set; }
    public DateTime? KararTarihi { get; set; }
    public DateTime? KapanisTarihi { get; set; }

    public ICollection<Mesaj> Mesajlar { get; set; } = new List<Mesaj>();
    public TeslimKaydi? TeslimKaydi { get; set; }
}

/// <summary>Bir eşleşmenin tarafları arasındaki site içi mesaj ("Mesajlar" tablosu).</summary>
public class Mesaj
{
    public int Id { get; set; }
    public int EslesmeId { get; set; }
    public Eslesme? Eslesme { get; set; }

    public int GonderenKullaniciId { get; set; }
    public Kullanici? GonderenKullanici { get; set; }

    public int AliciKullaniciId { get; set; }
    public Kullanici? AliciKullanici { get; set; }

    public string Icerik { get; set; } = string.Empty;
    public DateTime GonderimTarihi { get; set; }
    public DateTime? OkunmaTarihi { get; set; }
}

/// <summary>
/// Teslim kaydı ve tek kullanımlık teslim kodu ("TeslimKayitlari" tablosu).
/// Kod düz metin olarak saklanmaz; yalnızca HMAC özeti tutulur.
/// </summary>
public class TeslimKaydi
{
    public int Id { get; set; }
    public int EslesmeId { get; set; }
    public Eslesme? Eslesme { get; set; }

    /// <summary>Bulan kişi (eşyayı teslim eden).</summary>
    public int TeslimEdenKullaniciId { get; set; }
    public Kullanici? TeslimEdenKullanici { get; set; }

    /// <summary>Kaybeden kişi (eşyayı teslim alan).</summary>
    public int TeslimAlanKullaniciId { get; set; }
    public Kullanici? TeslimAlanKullanici { get; set; }

    public string? KodOzeti { get; set; }
    public DateTime? KodOlusturmaTarihi { get; set; }
    public DateTime? KodGecerlilikBitis { get; set; }
    public int HataliDenemeSayisi { get; set; }
    public bool KodKullanildi { get; set; }

    /// <summary>Bulan kişi, kartın üzerindeki adın hesap adıyla eşleştiğini onayladı.</summary>
    public bool AdKontroluYapildi { get; set; }

    /// <summary>Eşya kampüs güvenlik biriminden alındı; teslimi sahibi onayladı (teslim kodu kullanılmadı).</summary>
    public bool GuvenlikBirimindenAlindi { get; set; }
    public DateTime? TeslimTarihi { get; set; }
}

/// <summary>
/// Site içi bildirim ("Bildirimler" tablosu). E-posta gönderimi için giden kutusu görevi de görür.
/// "Uygunsuz ilan bildir" şikâyetleri de yöneticilere bu tabloda (Tur = UygunsuzIlanBildirimi) düşer.
/// </summary>
public class Bildirim
{
    public int Id { get; set; }

    /// <summary>Alıcı.</summary>
    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public BildirimTuru Tur { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Icerik { get; set; } = string.Empty;

    public int? IlgiliEsyaId { get; set; }
    public Esya? IlgiliEsya { get; set; }
    public int? IlgiliEslesmeId { get; set; }
    public Eslesme? IlgiliEslesme { get; set; }

    /// <summary>Bildirimi tetikleyen kullanıcı (ör. şikâyet eden). Sistem bildirimlerinde boş.</summary>
    public int? GonderenKullaniciId { get; set; }
    public Kullanici? GonderenKullanici { get; set; }

    public bool Okundu { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    public EpostaDurumu EpostaDurumu { get; set; }
    public int EpostaDenemeSayisi { get; set; }
    public DateTime? EpostaGonderimTarihi { get; set; }
}
