namespace KampusBul.Entity;

/// <summary>Sabit eşya kategorileri listesi ("Kategoriler" tablosu).</summary>
public class Kategori
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public int Sira { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Sabit kampüs konumları listesi ("Konumlar" tablosu).</summary>
public class Konum
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public int Sira { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>Uygulamadaki iki rol (rehber, Bölüm 3).</summary>
public static class Roller
{
    public const string Ogrenci = "Ogrenci";
    public const string Yonetici = "Yonetici";
}
