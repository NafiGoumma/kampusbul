using KampusBul.DataAccess.Tohum;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KampusBul.DataAccess;

/// <summary>
/// KampüsBul veritabanı bağlamı (EF Core Code-First).
/// İş tabloları (9): Kullanicilar, Kategoriler, Konumlar, Esyalar, EsyaFotograflari,
/// Eslesmeler, Mesajlar, TeslimKayitlari, Bildirimler.
/// Ek olarak ASP.NET Core Identity'nin rol/token altyapı tabloları oluşur.
/// Tüm sorgular LINQ üzerinden parametreli SQL'e çevrilir; ham SQL birleştirmesi yapılmaz.
/// </summary>
public class KampusBulDbContext : IdentityDbContext<Kullanici, IdentityRole<int>, int>
{
    public KampusBulDbContext(DbContextOptions<KampusBulDbContext> options) : base(options)
    {
    }

    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Konum> Konumlar => Set<Konum>();
    public DbSet<Esya> Esyalar => Set<Esya>();
    public DbSet<EsyaFotografi> EsyaFotograflari => Set<EsyaFotografi>();
    public DbSet<Eslesme> Eslesmeler => Set<Eslesme>();
    public DbSet<Mesaj> Mesajlar => Set<Mesaj>();
    public DbSet<TeslimKaydi> TeslimKayitlari => Set<TeslimKaydi>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ---- Identity tabloları (Türkçe adlar) ----
        builder.Entity<Kullanici>(b =>
        {
            b.ToTable("Kullanicilar");
            // Telefon numarası toplanmaz: kolonlar hiç oluşturulmaz.
            b.Ignore(u => u.PhoneNumber);
            b.Ignore(u => u.PhoneNumberConfirmed);

            b.Property(u => u.OgrenciNo).HasMaxLength(20).IsRequired();
            b.HasIndex(u => u.OgrenciNo).IsUnique();
            b.Property(u => u.Ad).HasMaxLength(50).IsRequired();
            b.Property(u => u.Soyad).HasMaxLength(50).IsRequired();
            b.Property(u => u.KvkkMetinSurumu).HasMaxLength(20).IsRequired();
            b.Property(u => u.AskiyaAlmaNedeni).HasMaxLength(300);
        });
        builder.Entity<IdentityRole<int>>().ToTable("Roller");
        builder.Entity<IdentityUserRole<int>>().ToTable("KullaniciRolleri");
        builder.Entity<IdentityUserClaim<int>>().ToTable("KullaniciTalepleri");
        builder.Entity<IdentityUserLogin<int>>().ToTable("KullaniciGirisleri");
        builder.Entity<IdentityUserToken<int>>().ToTable("KullaniciTokenlari");
        builder.Entity<IdentityRoleClaim<int>>().ToTable("RolTalepleri");

        // ---- Sözlük tabloları ----
        builder.Entity<Kategori>(b =>
        {
            b.ToTable("Kategoriler");
            b.Property(k => k.Ad).HasMaxLength(50).IsRequired();
            b.HasIndex(k => k.Ad).IsUnique();
        });
        builder.Entity<Konum>(b =>
        {
            b.ToTable("Konumlar");
            b.Property(k => k.Ad).HasMaxLength(100).IsRequired();
            b.HasIndex(k => k.Ad).IsUnique();
        });

        // ---- Esyalar ----
        builder.Entity<Esya>(b =>
        {
            b.ToTable("Esyalar");
            b.Property(e => e.Baslik).HasMaxLength(100).IsRequired();
            b.Property(e => e.Aciklama).HasMaxLength(1000).IsRequired();
            b.Property(e => e.Renk).HasMaxLength(30);
            b.Property(e => e.Marka).HasMaxLength(50);
            b.Property(e => e.GizliAyrinti).HasMaxLength(500);
            b.Property(e => e.KaldirmaNedeni).HasMaxLength(300);
            b.Property(e => e.KapatmaNedeni).HasMaxLength(200);
            b.Property(e => e.Tur).HasConversion<byte>();
            b.Property(e => e.Durum).HasConversion<byte>();

            b.HasOne(e => e.Kategori).WithMany().HasForeignKey(e => e.KategoriId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(e => e.Konum).WithMany().HasForeignKey(e => e.KonumId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(e => e.Kullanici).WithMany(u => u.Esyalar).HasForeignKey(e => e.KullaniciId).OnDelete(DeleteBehavior.Restrict);

            // Eşleştirme sorgusu: tür + kategori + konum + tarih aralığı.
            b.HasIndex(e => new { e.Tur, e.KategoriId, e.KonumId, e.OlayTarihi });
            b.HasIndex(e => new { e.Durum, e.OlusturmaTarihi });
            b.HasIndex(e => e.KullaniciId);
        });

        builder.Entity<EsyaFotografi>(b =>
        {
            b.ToTable("EsyaFotograflari");
            b.Property(f => f.DosyaAdi).HasMaxLength(100).IsRequired();
            b.Property(f => f.IcerikTuru).HasMaxLength(50).IsRequired();
            b.HasIndex(f => f.DosyaAdi).IsUnique();
            b.HasOne(f => f.Esya).WithMany(e => e.Fotograflar).HasForeignKey(f => f.EsyaId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Eslesmeler ----
        builder.Entity<Eslesme>(b =>
        {
            b.ToTable("Eslesmeler");
            b.Property(e => e.Kaynak).HasConversion<byte>();
            b.Property(e => e.Durum).HasConversion<byte>();
            b.Property(e => e.TalepAciklamasi).HasMaxLength(500);
            b.Property(e => e.RedNedeni).HasMaxLength(300);

            b.HasOne(e => e.BulunanEsya).WithMany().HasForeignKey(e => e.BulunanEsyaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(e => e.KayipEsya).WithMany().HasForeignKey(e => e.KayipEsyaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(e => e.KaybedenKullanici).WithMany().HasForeignKey(e => e.KaybedenKullaniciId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Kullanici>().WithMany().HasForeignKey(e => e.EngelleyenKullaniciId).OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(e => new { e.BulunanEsyaId, e.Durum });
            b.HasIndex(e => new { e.KayipEsyaId, e.Durum });
            b.HasIndex(e => e.KaybedenKullaniciId);
        });

        builder.Entity<Mesaj>(b =>
        {
            b.ToTable("Mesajlar");
            b.Property(m => m.Icerik).HasMaxLength(1000).IsRequired();
            b.HasOne(m => m.Eslesme).WithMany(e => e.Mesajlar).HasForeignKey(m => m.EslesmeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(m => m.GonderenKullanici).WithMany().HasForeignKey(m => m.GonderenKullaniciId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(m => m.AliciKullanici).WithMany().HasForeignKey(m => m.AliciKullaniciId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(m => new { m.EslesmeId, m.GonderimTarihi });
            b.HasIndex(m => new { m.AliciKullaniciId, m.OkunmaTarihi });
        });

        builder.Entity<TeslimKaydi>(b =>
        {
            b.ToTable("TeslimKayitlari");
            b.Property(t => t.KodOzeti).HasMaxLength(128);
            b.HasIndex(t => t.EslesmeId).IsUnique();
            b.HasOne(t => t.Eslesme).WithOne(e => e.TeslimKaydi).HasForeignKey<TeslimKaydi>(t => t.EslesmeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(t => t.TeslimEdenKullanici).WithMany().HasForeignKey(t => t.TeslimEdenKullaniciId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(t => t.TeslimAlanKullanici).WithMany().HasForeignKey(t => t.TeslimAlanKullaniciId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Bildirim>(b =>
        {
            b.ToTable("Bildirimler");
            b.Property(n => n.Baslik).HasMaxLength(150).IsRequired();
            b.Property(n => n.Icerik).HasMaxLength(1000).IsRequired();
            b.Property(n => n.Tur).HasConversion<byte>();
            b.Property(n => n.EpostaDurumu).HasConversion<byte>();

            b.HasOne(n => n.Kullanici).WithMany().HasForeignKey(n => n.KullaniciId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(n => n.GonderenKullanici).WithMany().HasForeignKey(n => n.GonderenKullaniciId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(n => n.IlgiliEsya).WithMany().HasForeignKey(n => n.IlgiliEsyaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(n => n.IlgiliEslesme).WithMany().HasForeignKey(n => n.IlgiliEslesmeId).OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(n => new { n.KullaniciId, n.Okundu, n.OlusturmaTarihi });
            b.HasIndex(n => n.EpostaDurumu);
            b.HasIndex(n => new { n.Tur, n.IlgiliEsyaId, n.GonderenKullaniciId });
        });

        TohumVerisi.Uygula(builder);
    }
}
