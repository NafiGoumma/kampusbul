using KampusBul.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KampusBul.DataAccess.Tohum;

/// <summary>
/// Migration ile gelen sabit veriler: roller, kategoriler, konumlar.
/// Konum listesi pilot alan (Teknoloji Fakültesi, Alaeddin Keykubat Yerleşkesi) için ÖRNEKTİR;
/// ekip gerçek bina/alan adlarına göre güncelleyip yeni bir migration üretmelidir.
/// </summary>
public static class TohumVerisi
{
    public static readonly string[] KategoriAdlari =
    [
        "Telefon",
        "Cüzdan",
        "Öğrenci Kartı",
        "Kimlik / Ehliyet",
        "Anahtar",
        "Şemsiye",
        "Kulaklık",
        "Çanta",
        "Bilgisayar / Tablet",
        "Şarj Aleti / Kablo",
        "Gözlük",
        "Saat / Takı",
        "Kitap / Defter",
        "Giyim",
        "Matara / Termos",
        "Diğer"
    ];

    public static readonly string[] KonumAdlari =
    [
        "Teknoloji Fakültesi – Giriş ve Fuaye",
        "Teknoloji Fakültesi – Derslikler",
        "Teknoloji Fakültesi – Amfiler",
        "Teknoloji Fakültesi – Laboratuvarlar",
        "Teknoloji Fakültesi – Kantin",
        "Teknoloji Fakültesi – Çalışma Salonu",
        "Teknoloji Fakültesi – Koridor ve Merdivenler",
        "Teknoloji Fakültesi – Bahçe ve Otopark",
        "Merkez Kütüphane",
        "Merkez Yemekhane",
        "Kampüs Ulaşım Durakları",
        "Kampüs İçi – Diğer"
    ];

    public static void Uygula(ModelBuilder builder)
    {
        builder.Entity<IdentityRole<int>>().HasData(
            new IdentityRole<int> { Id = 1, Name = Roller.Ogrenci, NormalizedName = Roller.Ogrenci.ToUpperInvariant(), ConcurrencyStamp = "8f3d8b1e-2b51-4d5c-9b31-6c0b4f3c0a01" },
            new IdentityRole<int> { Id = 2, Name = Roller.Yonetici, NormalizedName = Roller.Yonetici.ToUpperInvariant(), ConcurrencyStamp = "1d4b7a2c-7e93-4a8f-8c55-0f2e9d6b5a02" });

        builder.Entity<Kategori>().HasData(
            KategoriAdlari.Select((ad, i) => new Kategori { Id = i + 1, Ad = ad, Sira = i + 1, Aktif = true }));

        builder.Entity<Konum>().HasData(
            KonumAdlari.Select((ad, i) => new Konum { Id = i + 1, Ad = ad, Sira = i + 1, Aktif = true }));
    }
}
