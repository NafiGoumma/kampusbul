using KampusBul.Entity.Enumlar;

namespace KampusBul.Entity;

/// <summary>Kayıp ya da bulunan eşya ilanı ("Esyalar" tablosu).</summary>
public class Esya
{
    public int Id { get; set; }
    public EsyaTuru Tur { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;

    /// <summary>İsteğe bağlı renk (ör. "Siyah"). İlanda görünür; gizli ayırt edici bilgi buraya yazılmamalıdır.</summary>
    public string? Renk { get; set; }

    /// <summary>İsteğe bağlı marka/model (ör. "Casio"). İlanda görünür.</summary>
    public string? Marka { get; set; }

    public int KategoriId { get; set; }
    public Kategori? Kategori { get; set; }

    public int KonumId { get; set; }
    public Konum? Konum { get; set; }

    /// <summary>
    /// İsteğe bağlı: ilan sahibinin haritada işaretlediği hassas konum (enlem).
    /// Eşleştirme kuralı yalnızca <see cref="KonumId"/>'ye bakar; bu alan yalnızca gösterim içindir.
    /// </summary>
    public double? Enlem { get; set; }

    /// <summary>İsteğe bağlı: haritada işaretlenen hassas konum (boylam). Bkz. <see cref="Enlem"/>.</summary>
    public double? Boylam { get; set; }

    /// <summary>Eşyanın kaybedildiği ya da bulunduğu gün.</summary>
    public DateOnly OlayTarihi { get; set; }

    public EsyaDurumu Durum { get; set; } = EsyaDurumu.Acik;

    /// <summary>
    /// Yalnızca bulunan eşyada: bulan kişinin girdiği, ilanda GÖRÜNMEYEN ayırt edici bilgi.
    /// Hiçbir liste/detay DTO'suna konmaz; yalnızca bulan kişiye ayrı uç noktadan gösterilir.
    /// </summary>
    public string? GizliAyrinti { get; set; }

    /// <summary>İlanı veren öğrenci (kaybeden ya da bulan).</summary>
    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public DateTime? KapanisTarihi { get; set; }

    /// <summary>İlan sahibi kapattıysa seçtiği neden (Durum = Kapatildi).</summary>
    public string? KapatmaNedeni { get; set; }

    // Uygunsuz ilan denetimi (şikâyetlerin kendisi Bildirimler tablosunda tutulur).
    public int SikayetSayisi { get; set; }
    public bool IncelemeBekliyor { get; set; }
    public bool YayindanKaldirildi { get; set; }
    public string? KaldirmaNedeni { get; set; }

    /// <summary>
    /// Yalnızca bulunan eşyada: bulan kişi eşyayı kampüs güvenlik birimine bıraktı
    /// (rehber: değerli eşyada kampüs güvenliği seçeneği). Teslimi sahibi "Teslim aldım" diyerek kayda geçirir.
    /// </summary>
    public bool GuvenligeBirakildi { get; set; }
    public DateTime? GuvenligeBirakmaTarihi { get; set; }

    public ICollection<EsyaFotografi> Fotograflar { get; set; } = new List<EsyaFotografi>();
}

/// <summary>
/// Eşya fotoğrafı ("EsyaFotograflari" tablosu). Dosyanın kendisi diskte durur;
/// kaydedilmeden önce yeniden kodlanır ve EXIF (konum dahil) meta verisi silinir.
/// </summary>
public class EsyaFotografi
{
    public int Id { get; set; }
    public int EsyaId { get; set; }
    public Esya? Esya { get; set; }

    /// <summary>Sunucuda üretilen rastgele dosya adı (kullanıcının dosya adı saklanmaz).</summary>
    public string DosyaAdi { get; set; } = string.Empty;
    public string IcerikTuru { get; set; } = "image/jpeg";
    public long BoyutBayt { get; set; }
    public int Genislik { get; set; }
    public int Yukseklik { get; set; }
    public int Sira { get; set; }
    public DateTime YuklemeTarihi { get; set; }
}
