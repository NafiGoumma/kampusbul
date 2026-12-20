using System.ComponentModel.DataAnnotations;
using KampusBul.Entity.Enumlar;

namespace KampusBul.Business.Dtolar;

// ÖNEMLİ: Bu dosyadaki ilan DTO'larının HİÇBİRİ "GizliAyrinti" alanı taşımaz (birim testi bunu denetler).
// Gizli ayrıntı yalnızca bulan kişiye GizliAyrintiDto ile, ayrı bir uç noktadan döner.

public record SozlukOgesiDto(int Id, string Ad);

public record EsyaOzetDto(
    int Id,
    EsyaTuru Tur,
    string Baslik,
    int KategoriId,
    string KategoriAd,
    int KonumId,
    string KonumAd,
    DateOnly OlayTarihi,
    EsyaDurumu Durum,
    string DurumEtiketi,
    DateTime OlusturmaTarihi,
    int? KapakFotografId,
    bool BenimIlanim,
    bool GuvenligeBirakildi);

public record EsyaDetayDto(
    int Id,
    EsyaTuru Tur,
    string Baslik,
    string Aciklama,
    string? Renk,
    string? Marka,
    int KategoriId,
    string KategoriAd,
    int KonumId,
    string KonumAd,
    double? Enlem,
    double? Boylam,
    DateOnly OlayTarihi,
    EsyaDurumu Durum,
    string DurumEtiketi,
    DateTime OlusturmaTarihi,
    DateTime SonGecerlilikTarihi,
    IReadOnlyList<int> FotografIdleri,
    bool BenimIlanim,
    bool TalepEdebilir,
    int? AktifTalebimId,
    bool YayindanKaldirildi,
    string? KaldirmaNedeni,
    bool GuvenligeBirakildi,
    DateTime? GuvenligeBirakmaTarihi,
    bool GuvenligeBirakabilir,
    bool Kapatabilir,
    bool Duzenlenebilir,
    string? KapatmaNedeni);

public class IlanKapatDto
{
    [Required(ErrorMessage = "Kapatma nedeni seçiniz.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Neden 3–200 karakter olmalıdır.")]
    public string Neden { get; set; } = string.Empty;
}

/// <summary>Yalnızca bulunan eşyanın sahibine (bulan kişiye) döner.</summary>
public record GizliAyrintiDto(int EsyaId, string? GizliAyrinti);

public class EsyaOlusturDto
{
    [Required(ErrorMessage = "İlan türü zorunludur.")]
    [EnumDataType(typeof(EsyaTuru), ErrorMessage = "Geçersiz ilan türü.")]
    public EsyaTuru Tur { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Başlık 3–100 karakter olmalıdır.")]
    public string Baslik { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Açıklama 10–1000 karakter olmalıdır.")]
    public string Aciklama { get; set; } = string.Empty;

    /// <summary>İsteğe bağlı; ilanda görünür.</summary>
    [StringLength(30, ErrorMessage = "Renk en fazla 30 karakter olabilir.")]
    public string? Renk { get; set; }

    /// <summary>İsteğe bağlı; ilanda görünür.</summary>
    [StringLength(50, ErrorMessage = "Marka/model en fazla 50 karakter olabilir.")]
    public string? Marka { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Kategori seçiniz.")]
    public int KategoriId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Konum seçiniz.")]
    public int KonumId { get; set; }

    /// <summary>İsteğe bağlı: haritada işaretlenen hassas konum. Yalnızca gösterim için; eşleştirmeyi etkilemez.</summary>
    [Range(-90, 90, ErrorMessage = "Geçersiz enlem.")]
    public double? Enlem { get; set; }

    /// <summary>İsteğe bağlı: haritada işaretlenen hassas konum. Yalnızca gösterim için; eşleştirmeyi etkilemez.</summary>
    [Range(-180, 180, ErrorMessage = "Geçersiz boylam.")]
    public double? Boylam { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    public DateOnly OlayTarihi { get; set; }

    /// <summary>Yalnızca bulunan eşyada zorunlu; ilanda görünmez.</summary>
    [StringLength(500, ErrorMessage = "Gizli ayrıntı en fazla 500 karakter olabilir.")]
    public string? GizliAyrinti { get; set; }
}

/// <summary>
/// İlan düzenleme: yalnızca başlık, açıklama, renk/marka, (bulunan eşyada) gizli ayrıntı ve harita konumu değişir.
/// Tür, kategori, konum ve olay tarihi değişmez (eşleştirme kuralını etkiler); bunlar için ilan kapatılıp yeniden verilir.
/// </summary>
public class EsyaDuzenleDto
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Başlık 3–100 karakter olmalıdır.")]
    public string Baslik { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Açıklama 10–1000 karakter olmalıdır.")]
    public string Aciklama { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Renk en fazla 30 karakter olabilir.")]
    public string? Renk { get; set; }

    [StringLength(50, ErrorMessage = "Marka/model en fazla 50 karakter olabilir.")]
    public string? Marka { get; set; }

    /// <summary>Yalnızca bulunan eşyada zorunlu; ilanda görünmez.</summary>
    [StringLength(500, ErrorMessage = "Gizli ayrıntı en fazla 500 karakter olabilir.")]
    public string? GizliAyrinti { get; set; }

    /// <summary>İsteğe bağlı; haritada işaretlenen hassas konum. Yalnızca gösterim için.</summary>
    [Range(-90, 90, ErrorMessage = "Geçersiz enlem.")]
    public double? Enlem { get; set; }

    [Range(-180, 180, ErrorMessage = "Geçersiz boylam.")]
    public double? Boylam { get; set; }
}

/// <summary>Yüklenen dosyanın API katmanından bağımsız temsili.</summary>
public sealed record YuklenenDosya(Stream Icerik, long Uzunluk, string IcerikTuru);

public sealed record FotografIcerigi(Stream Icerik, string IcerikTuru);

public class SikayetDto
{
    [Required(ErrorMessage = "Şikâyet nedeni zorunludur.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Neden 5–300 karakter olmalıdır.")]
    public string Neden { get; set; } = string.Empty;
}

// ---------------- Eşleşme / sahiplik / teslim ----------------

public class SahiplikTalebiDto
{
    [Range(1, int.MaxValue)]
    public int BulunanEsyaId { get; set; }

    /// <summary>İsteğe bağlı: talebi kendi kayıp ilanına bağla.</summary>
    public int? KayipEsyaId { get; set; }

    [Required(ErrorMessage = "Eşyayı tarif etmeniz gerekir.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Tarif 10–500 karakter olmalıdır.")]
    public string Aciklama { get; set; } = string.Empty;
}

public class RedDto
{
    [StringLength(300, ErrorMessage = "Neden en fazla 300 karakter olabilir.")]
    public string? Neden { get; set; }
}

public class TeslimDto
{
    [Required(ErrorMessage = "Teslim kodu zorunludur.")]
    [RegularExpression(@"^\d{4,10}$", ErrorMessage = "Teslim kodu yalnızca rakamlardan oluşur.")]
    public string Kod { get; set; } = string.Empty;

    /// <summary>Bulan kişi, karttaki adın hesap adıyla eşleştiğini kontrol ettiğini onaylar.</summary>
    public bool AdKontroluYapildi { get; set; }
}

public record TeslimKoduDto(string Kod, DateTime GecerlilikBitis);

public record EslesmeDto(
    int Id,
    EslesmeDurumu Durum,
    string DurumEtiketi,
    EslesmeKaynagi Kaynak,
    string Rolum, // "Bulan" ya da "Kaybeden"
    EsyaOzetDto BulunanEsya,
    int? KayipEsyaId,
    string? KayipEsyaBaslik,
    string? TalepAciklamasi,
    string? RedNedeni,
    DateTime OlusturmaTarihi,
    DateTime? TalepTarihi,
    DateTime? KararTarihi,
    string? KarsiTarafAdSoyad, // yalnızca sahiplik onaylandıktan sonra (kartta ad kontrolü için)
    bool TeslimKoduOlusturuldu,
    DateTime? TeslimKoduGecerlilikBitis,
    DateTime? TeslimTarihi,
    bool MesajlasmaAcik,
    int OkunmamisMesajSayisi,
    EslesmeIslemleriDto Islemler);

public record EslesmeIslemleriDto(
    bool TalepEdebilir,
    bool KararVerebilir,
    bool IptalEdebilir,
    bool TeslimKoduOlusturabilir,
    bool TeslimAlabilir,
    bool GuvenliktenTeslimAlabilir, // eşya güvenlikteyse sahibi "Teslim aldım" der
    bool Bildirebilir,             // karşı tarafı yöneticiye bildir
    bool Engelleyebilir);          // açık eşleşmeyi kapat + yeniden talebi engelle

public class BildirDto
{
    [Required(ErrorMessage = "Bildirim nedeni zorunludur.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Neden 5–500 karakter olmalıdır.")]
    public string Neden { get; set; } = string.Empty;
}

/// <summary>Yönetici: eşleşmedeki karşı tarafın bildirilmesi.</summary>
public record KullaniciBildirimiDto(
    int BildirimId,
    int EslesmeId,
    string EsyaBaslik,
    string BildirenOgrenciNo,
    string BildirilenOgrenciNo,
    string Neden,
    DateTime Tarih,
    EslesmeDurumu EslesmeDurumu,
    string EslesmeDurumEtiketi,
    bool Incelendi);

public record MesajDto(int Id, int EslesmeId, bool BenimMesajim, string Icerik, DateTime GonderimTarihi, DateTime? OkunmaTarihi);

public class MesajGonderDto
{
    [Required(ErrorMessage = "Mesaj boş olamaz.")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "Mesaj en fazla 1000 karakter olabilir.")]
    public string Icerik { get; set; } = string.Empty;
}

public record KonusmaDto(int EslesmeId, string EsyaBaslik, string Rolum, EslesmeDurumu Durum, string DurumEtiketi, string? SonMesaj, DateTime? SonMesajTarihi, int OkunmamisMesajSayisi);

// ---------------- Bildirim ----------------

public record BildirimDto(int Id, BildirimTuru Tur, string Baslik, string Icerik, int? IlgiliEsyaId, int? IlgiliEslesmeId, bool Okundu, DateTime OlusturmaTarihi);

// ---------------- Yönetici ----------------

public record SikayetOzetDto(string Neden, DateTime Tarih);

public record DenetimIlaniDto(
    EsyaOzetDto Esya,
    string Aciklama,
    string? Renk,
    string? Marka,
    int SikayetSayisi,
    bool IncelemeBekliyor,
    bool YayindanKaldirildi,
    string? KaldirmaNedeni,
    string IlanSahibiOgrenciNo,
    IReadOnlyList<SikayetOzetDto> Sikayetler);

public class KaldirmaDto
{
    [Required(ErrorMessage = "Kaldırma nedeni zorunludur.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Neden 5–300 karakter olmalıdır.")]
    public string Neden { get; set; } = string.Empty;
}

public record EtiketDegerDto(string Etiket, int Deger);

public record AylikIlanDto(string Ay, int Kayip, int Bulunan, int TeslimEdilen);

public record IstatistikDto(
    int KayitliKullanici,
    int ToplamIlan,
    int KayipIlan,
    int BulunanIlan,
    int TeslimEdilenEsya,
    double TeslimOraniYuzde, // Teslim Edildi / Bulunan Eşya kayıtları (%). Rehber hedefi: %50+
    double? OrtalamaTeslimSuresiGun, // kayıt ile teslim arasındaki ortalama gün. Rehber hedefi: < 3
    int IncelemeBekleyenIlan,
    IReadOnlyList<EtiketDegerDto> DurumDagilimi,
    IReadOnlyList<EtiketDegerDto> KategoriDagilimi,
    IReadOnlyList<EtiketDegerDto> KonumDagilimi,
    IReadOnlyList<AylikIlanDto> AylikIlanlar);

// ---------------- Kimlik ----------------

public class KayitDto
{
    [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
    [RegularExpression(@"^\d{6,12}$", ErrorMessage = "Öğrenci numarası 6–12 haneli olmalıdır.")]
    public string OgrenciNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2–50 karakter olmalıdır.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyad 2–50 karakter olmalıdır.")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256)]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    public string Sifre { get; set; } = string.Empty;

    /// <summary>KVKK aydınlatma metni okundu ve açık onay verildi.</summary>
    public bool KvkkOnay { get; set; }
}

public class GirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [StringLength(256)]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100)]
    public string Sifre { get; set; } = string.Empty;
}

public class EpostaDogrulaDto
{
    [Range(1, int.MaxValue)]
    public int KullaniciId { get; set; }

    [Required]
    [StringLength(2000)]
    public string Kod { get; set; } = string.Empty;
}

public class DogrulamaTekrarDto
{
    [Required]
    [StringLength(256)]
    public string Eposta { get; set; } = string.Empty;
}

public class AskiyaAlDto
{
    [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
    [StringLength(20)]
    public string OgrenciNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Neden zorunludur.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Neden 5–300 karakter olmalıdır.")]
    public string Neden { get; set; } = string.Empty;
}

public class AskidanCikarDto
{
    [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
    [StringLength(20)]
    public string OgrenciNo { get; set; } = string.Empty;
}

public record AskidakiHesapDto(string OgrenciNo, string AdSoyad, DateTime? AskiyaAlmaTarihi, string? Neden);

/// <summary>Yönetici: öğrenci numarası, ad ya da soyadla hesap arama sonucu (askıya alma ekranında kullanıcı bulmak için).</summary>
public record KullaniciAramaDto(string OgrenciNo, string AdSoyad, bool AskidaMi, bool YoneticiMi);

public class HesapSilDto
{
    [Required(ErrorMessage = "Şifrenizi girin.")]
    [StringLength(100)]
    public string Sifre { get; set; } = string.Empty;
}

public class SifreSifirlamaIsteDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [StringLength(256)]
    public string Eposta { get; set; } = string.Empty;
}

public class SifreSifirlaDto
{
    [Range(1, int.MaxValue)]
    public int KullaniciId { get; set; }

    [Required]
    [StringLength(2000)]
    public string Kod { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    public string YeniSifre { get; set; } = string.Empty;
}

public record KullaniciDto(int Id, string OgrenciNo, string Ad, string Soyad, string Eposta, IReadOnlyList<string> Roller);
