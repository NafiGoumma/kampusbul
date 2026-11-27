using KampusBul.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KampusBul.DataAccess.Tohum;

/// <summary>
/// Migration ile gelen sabit veriler: roller, kategoriler, konumlar.
/// Konum listesi pilot alan (Teknoloji Fakültesi, Alaeddin Keykubat Yerleşkesi) için kamuya açık
/// kaynaklara göre hazırlanmıştır (bkz. docs/KONUMLAR.md); pilot öncesi yerinde doğrulanmalıdır.
/// Eşleştirme "aynı konum" şartı aradığından liste bilerek kaba tutulmuştur (blok/oda düzeyine inilmez).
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

    /// <summary>
    /// (Id, Ad, Sıra). Id'ler kalıcıdır: mevcut ilanlar bu Id'lere bağlıdır, bir konum kaldırılacaksa
    /// silinmez, Aktif=false yapılır. Sıra, listede görünme sırasıdır ("Diğer" her zaman en sonda).
    /// </summary>
    public static readonly (int Id, string Ad, int Sira)[] Konumlar =
    [
        (1, "Teknoloji Fakültesi – Giriş ve Fuaye (A ve B Blok)", 1),
        (2, "Teknoloji Fakültesi – Derslikler", 2),
        (3, "Teknoloji Fakültesi – Seminer ve Toplantı Salonları", 3),
        (4, "Teknoloji Fakültesi – Bilgisayar Laboratuvarları", 4),
        (6, "Teknoloji Fakültesi – Diğer Laboratuvarlar", 5),
        (5, "Teknoloji Fakültesi – Kantinler", 6),
        (7, "Teknoloji Fakültesi – Koridor ve Merdivenler", 7),
        (8, "Teknoloji Fakültesi – Bahçe ve Otopark", 8),
        (14, "Diğer Fakülte Binaları", 9),
        (9, "Merkez Kütüphane", 10),
        (10, "Merkezi Kafeterya (Yemekhane)", 11),
        (13, "Spor Tesisleri", 12),
        (11, "Kampüs İçi Tramvay Durakları", 13),
        (15, "Kampüs İçi – Yollar ve Yeşil Alanlar", 14),
        (12, "Kampüs İçi – Diğer", 15)
    ];

    public static void Uygula(ModelBuilder builder)
    {
        builder.Entity<IdentityRole<int>>().HasData(
            new IdentityRole<int> { Id = 1, Name = Roller.Ogrenci, NormalizedName = Roller.Ogrenci.ToUpperInvariant(), ConcurrencyStamp = "8f3d8b1e-2b51-4d5c-9b31-6c0b4f3c0a01" },
            new IdentityRole<int> { Id = 2, Name = Roller.Yonetici, NormalizedName = Roller.Yonetici.ToUpperInvariant(), ConcurrencyStamp = "1d4b7a2c-7e93-4a8f-8c55-0f2e9d6b5a02" });

        builder.Entity<Kategori>().HasData(
            KategoriAdlari.Select((ad, i) => new Kategori { Id = i + 1, Ad = ad, Sira = i + 1, Aktif = true }));

        builder.Entity<Konum>().HasData(
            Konumlar.Select(k => new Konum { Id = k.Id, Ad = k.Ad, Sira = k.Sira, Aktif = true }));
    }
}
