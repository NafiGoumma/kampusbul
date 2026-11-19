using System.Text;
using KampusBul.Business;
using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace KampusBul.Tests;

public class KimlikTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private static KayitDto Kayit(string eposta = "test.kayit@ogr.selcuk.edu.tr", bool kvkk = true, string no = "990001234") => new()
    {
        OgrenciNo = no, Ad = "Deneme", Soyad = "Kullanıcı", Eposta = eposta, Sifre = "Guclu1234", KvkkOnay = kvkk
    };

    private Task Kaydet(KayitDto dto) => _o.CalistirAsync(sp => sp.GetRequiredService<IKimlikServisi>().KayitAsync(dto));
    private Task<GirisSonucu> Giris(string eposta, string sifre) =>
        _o.CalistirAsync(sp => sp.GetRequiredService<IKimlikServisi>().GirisAsync(new GirisDto { Eposta = eposta, Sifre = sifre }));

    [Theory]
    [InlineData("test@gmail.com")]
    [InlineData("test@selcuk.edu.tr")]
    [InlineData("test@x.ogr.selcuk.edu.tr")]
    public async Task OgrenciDisiEposta_Reddedilir(string eposta)
    {
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Kaydet(Kayit(eposta)));
        Assert.Contains("ogr.selcuk.edu.tr", hata.Message);
    }

    [Fact]
    public async Task KvkkOnayiOlmadan_KayitOlmaz() =>
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Kaydet(Kayit(kvkk: false)));

    [Fact]
    public async Task Kayit_DogrulamaEpostasiGonderir_DogrulanmadanGirisYapilamaz_SonraYapilir()
    {
        await Kaydet(Kayit());
        var eposta = Assert.Single(_o.Eposta.Gonderilenler);
        Assert.Equal("test.kayit@ogr.selcuk.edu.tr", eposta.Alici);

        var hata = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris("test.kayit@ogr.selcuk.edu.tr", "Guclu1234"));
        Assert.Contains("doğrulayın", hata.Message);

        // Bağlantıdaki kullanıcı ve kodu çıkar.
        var m = System.Text.RegularExpressions.Regex.Match(eposta.Govde, @"kullanici=(\d+)&amp;kod=([A-Za-z0-9_\-]+)");
        Assert.True(m.Success);
        await _o.CalistirAsync(sp => sp.GetRequiredService<IKimlikServisi>().EpostaDogrulaAsync(
            new EpostaDogrulaDto { KullaniciId = int.Parse(m.Groups[1].Value), Kod = m.Groups[2].Value }));

        var sonuc = await Giris("test.kayit@ogr.selcuk.edu.tr", "Guclu1234");
        Assert.Contains(Roller.Ogrenci, sonuc.Roller);

        // Şifre düz metin saklanmaz; telefon kolonu yoktur.
        var k = await _o.DbAsync(db => db.Users.SingleAsync());
        Assert.NotEqual("Guclu1234", k.PasswordHash);
        Assert.DoesNotContain(_o.Saglayici.CreateScope().ServiceProvider.GetRequiredService<KampusBul.DataAccess.KampusBulDbContext>()
            .Model.FindEntityType(typeof(Kullanici))!.GetProperties(), p => p.Name.Contains("Phone"));
    }

    [Fact]
    public async Task AyniOgrenciNoIleIkinciKayit_Reddedilir()
    {
        await Kaydet(Kayit());
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Kaydet(Kayit("baska@ogr.selcuk.edu.tr")));
    }

    [Fact]
    public async Task BesHataliGiris_HesabiKilitler()
    {
        var id = await _o.KullaniciEkleAsync();
        var eposta = await _o.DbAsync(db => db.Users.Where(u => u.Id == id).Select(u => u.Email!).SingleAsync());

        for (var i = 0; i < 4; i++)
        {
            var h = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "YanlisSifre1"));
            Assert.False(h.Kilitli);
        }
        var kilit = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "YanlisSifre1"));
        Assert.True(kilit.Kilitli);

        // Doğru şifre de kilit süresince reddedilir.
        var yine = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "Test1234"));
        Assert.True(yine.Kilitli);
    }

    [Fact]
    public async Task OlmayanHesap_GenelHataDondurur()
    {
        var h = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris("yok@ogr.selcuk.edu.tr", "Test1234"));
        Assert.Equal("E-posta veya şifre hatalı.", h.Message);
    }
}

public class FotografTestleri
{
    private static readonly FotografIsleyici Isleyici = new(Microsoft.Extensions.Options.Options.Create(new IlanAyarlari()));

    private static Task<IslenmisFotograf> Isle(byte[] veri) => Isleyici.IsleAsync(new MemoryStream(veri), veri.Length);

    [Fact]
    public async Task ExifVeGpsBilgisi_Silinir()
    {
        var girdi = TestFotografUretici.Jpeg();
        // Ön koşul: girdide EXIF bloğu ve kamera bilgisi gerçekten var.
        var hamGirdi = Encoding.ASCII.GetString(girdi);
        Assert.Contains("Exif\0\0", hamGirdi);
        Assert.Contains(TestFotografUretici.KameraMarkasi, hamGirdi);
        using (var codec = SKCodec.Create(new MemoryStream(girdi))) Assert.NotNull(codec);

        var sonuc = await Isle(girdi);

        Assert.Equal("image/jpeg", sonuc.IcerikTuru);
        var ham = Encoding.ASCII.GetString(sonuc.Veri);
        Assert.DoesNotContain(TestFotografUretici.KameraMarkasi, ham);
        Assert.DoesNotContain("Exif\0\0", ham);           // EXIF (GPS dahil) yok
        Assert.DoesNotContain("http://ns.adobe.com/xap", ham); // XMP yok
        Assert.DoesNotContain("ICC_PROFILE", ham);
        using var cikti = SKCodec.Create(new MemoryStream(sonuc.Veri));
        Assert.Equal(SKEncodedImageFormat.Jpeg, cikti.EncodedFormat);
    }

    [Fact]
    public async Task ExifYonelimi_PikseleUygulanir()
    {
        // Yönelim 6 = 90° döndür: 64×48 kaydedilmiş fotoğraf 48×64 görüntülenmeli.
        var sonuc = await Isle(TestFotografUretici.Jpeg(64, 48, yonelim: 6));
        Assert.Equal(48, sonuc.Genislik);
        Assert.Equal(64, sonuc.Yukseklik);
        using var cikti = SKCodec.Create(new MemoryStream(sonuc.Veri));
        Assert.Equal(SKEncodedOrigin.TopLeft, cikti.EncodedOrigin);
    }

    [Fact]
    public async Task ResimOlmayanDosya_Reddedilir()
    {
        var sahte = new MemoryStream(Encoding.UTF8.GetBytes("<script>alert(1)</script> bu bir resim değil"));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Isleyici.IsleAsync(sahte, sahte.Length));
    }

    [Fact]
    public async Task BoyutSiniriniAsan_Reddedilir()
    {
        var isleyici = new FotografIsleyici(Microsoft.Extensions.Options.Options.Create(new IlanAyarlari { MaksFotografBayt = 100 }));
        var girdi = TestOrtami.TestFotografi();
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => isleyici.IsleAsync(girdi.Icerik, girdi.Uzunluk));
        Assert.Contains("MB", hata.Message);
    }

    [Fact]
    public async Task BuyukSaydamPng_KucultulurVeJpegOlur()
    {
        var png = TestFotografUretici.Png(3000, 2000);
        var sonuc = await new FotografIsleyici(Microsoft.Extensions.Options.Options.Create(new IlanAyarlari { MaksFotografBayt = 50 * 1024 * 1024 }))
            .IsleAsync(new MemoryStream(png), png.Length);
        Assert.Equal(FotografIsleyici.MaksKenar, sonuc.Genislik);
        Assert.Equal(1067, sonuc.Yukseklik);
        Assert.Equal("image/jpeg", sonuc.IcerikTuru);
    }

    [Fact]
    public async Task UzantisiResimAmaIcerigiGif_Reddedilir()
    {
        // GIF89a imzası: izinli türler dışında.
        var gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Isleyici.IsleAsync(new MemoryStream(gif), gif.Length));
    }
}

public class MesajVeDenetimTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    [Fact]
    public async Task Mesajlasma_YalnizcaTaraflarArasinda_TelefonGizlenir()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var kaybeden = await _o.KullaniciEkleAsync();
        var yabanci = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var talep = await _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().TalepOlusturAsync(kaybeden,
            new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Arkasında mavi çıkartma var" }));

        var mesaj = await _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(kaybeden, talep.Id, "Merhaba, 0555 444 33 22 numaramdan ulaşabilirsiniz"));
        Assert.DoesNotContain("0555", mesaj.Icerik);
        Assert.Contains("gizlendi", mesaj.Icerik);

        await Assert.ThrowsAsync<BulunamadiHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().ListeleAsync(yabanci, talep.Id)));
        await Assert.ThrowsAsync<BulunamadiHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(yabanci, talep.Id, "selam")));

        // Alıcı okuyunca okundu işaretlenir.
        var liste = await _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().ListeleAsync(bulan, talep.Id));
        Assert.Single(liste);
        Assert.Equal(0, await _o.DbAsync(db => db.Mesajlar.CountAsync(m => m.OkunmaTarihi == null)));

        // Peş peşe mesajlar tek "yeni mesaj" bildirimi üretir.
        await _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(kaybeden, talep.Id, "İkinci mesaj"));
        await _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(kaybeden, talep.Id, "Üçüncü mesaj"));
        Assert.Equal(1, await _o.DbAsync(db => db.Bildirimler.CountAsync(b => b.Tur == BildirimTuru.YeniMesaj)));
    }

    [Fact]
    public async Task UygunsuzIlanBildirimi_YoneticiyeDuser_VeKaldirilabilir()
    {
        var yonetici = await _o.KullaniciEkleAsync(yonetici: true);
        var sahibi = await _o.KullaniciEkleAsync();
        var bildiren = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahibi, EsyaTuru.Kayip);

        await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().SikayetEtAsync(bildiren, ilan.Id, "Reklam içeriyor"));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().SikayetEtAsync(bildiren, ilan.Id, "Tekrar bildiriyorum")));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().SikayetEtAsync(sahibi, ilan.Id, "Kendi ilanım")));

        var bildirim = await _o.DbAsync(db => db.Bildirimler.SingleAsync(b => b.Tur == BildirimTuru.UygunsuzIlanBildirimi));
        Assert.Equal(yonetici, bildirim.KullaniciId);
        Assert.Equal(bildiren, bildirim.GonderenKullaniciId);

        var liste = await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().DenetimListesiAsync(true));
        var d = Assert.Single(liste);
        Assert.Equal(1, d.SikayetSayisi);
        Assert.Single(d.Sikayetler);

        await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().KaldirAsync(yonetici, ilan.Id, "Kurallara aykırı içerik"));

        // Kaldırılan ilan aramada görünmez, başkası detayını göremez; sahibi görür.
        var arama = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().AraAsync(bildiren, new()));
        Assert.Empty(arama.Ogeler);
        await Assert.ThrowsAsync<BulunamadiHatasi>(() => _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().DetayAsync(bildiren, ilan.Id, false)));
        var sahibininGorunumu = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().DetayAsync(sahibi, ilan.Id, false));
        Assert.True(sahibininGorunumu.YayindanKaldirildi);
    }

    [Fact]
    public async Task Istatistikler_TeslimOraniVeSuresiniHesaplar()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var kaybeden = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip);
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, kategoriId: 9);
        var eslesmeId = await _o.DbAsync(db => db.Eslesmeler.Select(e => e.Id).SingleAsync());

        await _o.CalistirAsync(async sp =>
        {
            var s = sp.GetRequiredService<ISahiplikServisi>();
            await s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Arkasında mavi bir çıkartma");
            await s.OnaylaAsync(bulan, eslesmeId);
        });
        _o.Saat.Advance(TimeSpan.FromDays(2));
        await _o.CalistirAsync(async sp =>
        {
            var s = sp.GetRequiredService<ISahiplikServisi>();
            var kod = await s.TeslimKoduOlusturAsync(kaybeden, eslesmeId);
            await s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, true);
        });

        var ist = await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().IstatistiklerAsync());
        Assert.Equal(3, ist.ToplamIlan);
        Assert.Equal(2, ist.BulunanIlan);
        Assert.Equal(1, ist.TeslimEdilenEsya);
        Assert.Equal(50.0, ist.TeslimOraniYuzde);
        Assert.Equal(2.0, ist.OrtalamaTeslimSuresiGun);
        Assert.Equal(2, ist.KayitliKullanici);
    }
}
