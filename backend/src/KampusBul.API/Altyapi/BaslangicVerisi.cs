using System.Security.Cryptography;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.DataAccess;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace KampusBul.API.Altyapi;

/// <summary>Uygulama açılışında: migration, yönetici hesabı ve (yalnızca geliştirmede) örnek veri.</summary>
public static class BaslangicVerisi
{
    public static async Task UygulaAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var config = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("BaslangicVerisi");

        if (config.GetValue<bool>("Veritabani:OtomatikMigration"))
        {
            log.LogInformation("Bekleyen migration'lar uygulanıyor…");
            await sp.GetRequiredService<KampusBulDbContext>().Database.MigrateAsync();
        }

        await YoneticiOlusturAsync(sp, config, log);

        if (app.Environment.IsDevelopment() && config.GetValue<bool>("OrnekVeri:Etkin"))
            await OrnekVeriOlusturAsync(sp, config, log);
    }

    /// <summary>
    /// YoneticiTohum__Eposta ve YoneticiTohum__Sifre ortam değişkenleri verilmişse yönetici hesabını oluşturur
    /// (rehber: yönetici rolü proje ekibindedir).
    /// </summary>
    private static async Task YoneticiOlusturAsync(IServiceProvider sp, IConfiguration config, ILogger log)
    {
        var eposta = config["YoneticiTohum:Eposta"];
        var sifre = config["YoneticiTohum:Sifre"];
        if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(sifre)) return;

        var um = sp.GetRequiredService<UserManager<Kullanici>>();
        var k = await um.FindByEmailAsync(eposta);
        if (k is null)
        {
            k = new Kullanici
            {
                UserName = eposta, Email = eposta, EmailConfirmed = true,
                OgrenciNo = config["YoneticiTohum:OgrenciNo"] ?? "000000000",
                Ad = config["YoneticiTohum:Ad"] ?? "KampüsBul",
                Soyad = config["YoneticiTohum:Soyad"] ?? "Yönetici",
                KayitTarihi = DateTime.UtcNow, KvkkOnayTarihi = DateTime.UtcNow, KvkkMetinSurumu = config["Uygulama:KvkkMetinSurumu"] ?? "1.0",
                LockoutEnabled = true
            };
            var r = await um.CreateAsync(k, sifre);
            if (!r.Succeeded)
            {
                log.LogError("Yönetici hesabı oluşturulamadı: {Hatalar}", string.Join(", ", r.Errors.Select(e => e.Description)));
                return;
            }
            log.LogInformation("Yönetici hesabı oluşturuldu: {Eposta}", eposta);
        }
        foreach (var rol in new[] { Roller.Yonetici, Roller.Ogrenci })
            if (!await um.IsInRoleAsync(k, rol)) await um.AddToRoleAsync(k, rol);
    }

    /// <summary>
    /// Yalnızca geliştirme: uydurma kullanıcılar ve ilanlar. Gerçek kişi verisi içermez; e-posta adresleri
    /// teslim edilemeyen ".invalid" alan adındadır (RFC 2606), böylece yanlışlıkla gerçek kişiye e-posta gitmez.
    /// </summary>
    private static async Task OrnekVeriOlusturAsync(IServiceProvider sp, IConfiguration config, ILogger log)
    {
        var db = sp.GetRequiredService<KampusBulDbContext>();
        if (await db.Esyalar.AnyAsync()) return;

        var sifre = config["OrnekVeri:Sifre"];
        var uretildi = string.IsNullOrWhiteSpace(sifre);
        if (uretildi) sifre = "Ornek" + RandomNumberGenerator.GetInt32(100000, 999999) + "x";

        var um = sp.GetRequiredService<UserManager<Kullanici>>();
        async Task<Kullanici> Olustur(string kullaniciAdi, string no, string ad, string soyad, bool yonetici = false)
        {
            var eposta = $"{kullaniciAdi}@ornek.invalid";
            var k = await um.FindByEmailAsync(eposta);
            if (k is not null) return k;
            k = new Kullanici
            {
                UserName = eposta, Email = eposta, EmailConfirmed = true, OgrenciNo = no, Ad = ad, Soyad = soyad,
                KayitTarihi = DateTime.UtcNow, KvkkOnayTarihi = DateTime.UtcNow, KvkkMetinSurumu = "1.0", LockoutEnabled = true
            };
            var r = await um.CreateAsync(k, sifre!);
            if (!r.Succeeded) throw new InvalidOperationException(string.Join(", ", r.Errors.Select(e => e.Description)));
            await um.AddToRoleAsync(k, Roller.Ogrenci);
            if (yonetici) await um.AddToRoleAsync(k, Roller.Yonetici);
            return k;
        }

        var ayse = await Olustur("ornek.ogrenci1", "990000001", "Örnek", "Öğrenci Bir");
        var mehmet = await Olustur("ornek.ogrenci2", "990000002", "Örnek", "Öğrenci İki");
        var zeynep = await Olustur("ornek.ogrenci3", "990000003", "Örnek", "Öğrenci Üç");
        await Olustur("ornek.yonetici", "990000099", "Örnek", "Yönetici", yonetici: true);

        var esya = sp.GetRequiredService<IEsyaServisi>();
        var bugun = KampusBul.Business.Kurallar.TurkiyeSaati.Bugun(sp.GetRequiredService<TimeProvider>());

        await esya.OlusturAsync(ayse.Id, new EsyaOlusturDto
        {
            Tur = EsyaTuru.Kayip, Baslik = "Siyah deri cüzdan", Renk = "Siyah", KategoriId = 2, KonumId = 5, OlayTarihi = bugun.AddDays(-1),
            Aciklama = "Öğle arası kantinde masada unutmuş olabilirim. İçinde öğrenci kartım var."
        }, []);
        await esya.OlusturAsync(mehmet.Id, new EsyaOlusturDto
        {
            Tur = EsyaTuru.Bulunan, Baslik = "Kantinde siyah cüzdan bulundu", Renk = "Siyah", KategoriId = 2, KonumId = 5, OlayTarihi = bugun,
            Aciklama = "Kantin girişine yakın masada buldum. Sahibi tarif ederse teslim ederim.",
            GizliAyrinti = "Cüzdanın iç cebinde bir sinema bileti var."
        }, [OrnekFotograf(new SKColor(40, 40, 40))]);
        await esya.OlusturAsync(zeynep.Id, new EsyaOlusturDto
        {
            Tur = EsyaTuru.Bulunan, Baslik = "Mavi şemsiye", Renk = "Mavi", KategoriId = 6, KonumId = 2, OlayTarihi = bugun.AddDays(-2),
            Aciklama = "Derslik çıkışında, sıraların yanında bulundu.",
            GizliAyrinti = "Sapında küçük bir isim etiketi var."
        }, [OrnekFotograf(new SKColor(30, 90, 200))]);
        await esya.OlusturAsync(ayse.Id, new EsyaOlusturDto
        {
            Tur = EsyaTuru.Kayip, Baslik = "Kablosuz kulaklık kutusu", Renk = "Beyaz", Marka = "Örnek Marka", KategoriId = 7, KonumId = 4, OlayTarihi = bugun.AddDays(-3),
            Aciklama = "Beyaz şarj kutusu, laboratuvar derslerinden sonra kayboldu."
        }, []);

        if (uretildi)
            log.LogWarning("Örnek veri oluşturuldu. Örnek hesaplar: ornek.ogrenci1..3@ornek.invalid, ornek.yonetici@ornek.invalid — geçici şifre: {Sifre} (OrnekVeri__Sifre ile sabitleyebilirsiniz)", sifre);
        else
            log.LogInformation("Örnek veri oluşturuldu (şifre: OrnekVeri:Sifre).");
    }

    /// <summary>Düz renkli yer tutucu fotoğraf (gerçek fotoğraf kullanılmaz).</summary>
    private static YuklenenDosya OrnekFotograf(SKColor renk)
    {
        using var bitmap = new SKBitmap(480, 360);
        bitmap.Erase(renk);
        using var resim = SKImage.FromBitmap(bitmap);
        using var veri = resim.Encode(SKEncodedImageFormat.Jpeg, 85);
        var ms = new MemoryStream(veri.ToArray());
        return new YuklenenDosya(ms, ms.Length, "image/jpeg");
    }
}
