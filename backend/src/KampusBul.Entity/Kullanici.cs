using Microsoft.AspNetCore.Identity;

namespace KampusBul.Entity;

/// <summary>
/// Öğrenci / yönetici hesabı ("Kullanicilar" tablosu). ASP.NET Core Identity kullanıcısıdır.
/// Telefon numarası TOPLANMAZ: Identity'nin PhoneNumber alanları veritabanına eşlenmez.
/// </summary>
public class Kullanici : IdentityUser<int>
{
    public string OgrenciNo { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public DateTime KayitTarihi { get; set; }

    /// <summary>KVKK aydınlatma metninin onaylandığı an (açık onay).</summary>
    public DateTime KvkkOnayTarihi { get; set; }

    /// <summary>Onaylanan aydınlatma metninin sürümü.</summary>
    public string KvkkMetinSurumu { get; set; } = string.Empty;

    /// <summary>Yönetici tarafından askıya alındı: giriş yapamaz, mevcut oturumu geçersizdir.</summary>
    public bool AskiyaAlindi { get; set; }
    public DateTime? AskiyaAlmaTarihi { get; set; }
    public string? AskiyaAlmaNedeni { get; set; }

    /// <summary>
    /// Kullanıcı "Hesabımı sil" dedi (KVKK): kişisel veriler silindi / anonimleştirildi.
    /// Satır, anonim istatistikler ve teslim kayıtları için kişiye bağlanmadan kalır.
    /// </summary>
    public DateTime? SilinmeTarihi { get; set; }

    public ICollection<Esya> Esyalar { get; set; } = new List<Esya>();

    public string AdSoyad => $"{Ad} {Soyad}";
}
