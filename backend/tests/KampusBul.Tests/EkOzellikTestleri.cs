using System.Text.RegularExpressions;
using KampusBul.Business;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KampusBul.Tests;

/// <summary>Kampüs güvenliği seçeneği, eşleşme bazlı bildir/engelle ve şifre sıfırlama.</summary>
public class EkOzellikTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private Task<T> Sahiplik<T>(Func<ISahiplikServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<ISahiplikServisi>()));
    private Task<T> Esya<T>(Func<IEsyaServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<IEsyaServisi>()));

    private async Task<(int Bulan, int Kaybeden, int BulunanId, int TalepId)> TalepliEsyaAsync()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var talep = await Sahiplik(s => s.TalepOlusturAsync(kaybeden,
            new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Arkasında mavi bir çıkartma var" }));
        return (bulan, kaybeden, bulunan.Id, talep.Id);
    }

    // ------------------------------------------------------------------ Kampüs güvenliği

    [Fact]
    public async Task GuvenligeBirakilanEsya_SahibiTeslimAldimDeyinceTeslimEdilir()
    {
        var (bulan, kaybeden, bulunanId, talepId) = await TalepliEsyaAsync();

        var detay = await Esya(s => s.GuvenligeBirakAsync(bulan, bulunanId));
        Assert.True(detay.GuvenligeBirakildi);
        Assert.False(detay.GuvenligeBirakabilir);
        Assert.Contains(await _o.DbAsync(db => db.Bildirimler.Where(b => b.KullaniciId == kaybeden).Select(b => b.Tur).ToListAsync()),
            t => t == BildirimTuru.GuvenligeBirakildi);

        var onay = await Sahiplik(s => s.OnaylaAsync(bulan, talepId)); // bulanın görünümü
        Assert.False(onay.Islemler.GuvenliktenTeslimAlabilir);           // yalnızca sahibi onaylar
        Assert.False(onay.Islemler.TeslimAlabilir);                      // kod akışı kapalı

        // Teslim kodu akışı kapalıdır.
        var kaybedenGorunumu = await Sahiplik(s => s.DetayAsync(kaybeden, talepId));
        Assert.False(kaybedenGorunumu.Islemler.TeslimKoduOlusturabilir);
        Assert.True(kaybedenGorunumu.Islemler.GuvenliktenTeslimAlabilir);
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, talepId)));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, talepId, "123456", true)));

        // Yalnızca sahibi "Teslim aldım" diyebilir.
        await Assert.ThrowsAsync<YetkiHatasi>(() => Sahiplik(s => s.GuvenliktenTeslimAldimAsync(bulan, talepId)));
        var teslim = await Sahiplik(s => s.GuvenliktenTeslimAldimAsync(kaybeden, talepId));

        Assert.Equal(EslesmeDurumu.TeslimEdildi, teslim.Durum);
        Assert.Equal(EsyaDurumu.TeslimEdildi, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunanId).Select(e => e.Durum).SingleAsync()));
        var kayit = await _o.DbAsync(db => db.TeslimKayitlari.SingleAsync());
        Assert.True(kayit.GuvenlikBirimindenAlindi);
        Assert.False(kayit.KodKullanildi);
        Assert.NotNull(kayit.TeslimTarihi);
    }

    [Fact]
    public async Task GuvenlikteOlmayanEsyada_TeslimAldimKullanilamaz()
    {
        var (bulan, kaybeden, _, talepId) = await TalepliEsyaAsync();
        await Sahiplik(s => s.OnaylaAsync(bulan, talepId));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.GuvenliktenTeslimAldimAsync(kaybeden, talepId)));
    }

    [Fact]
    public async Task GuvenligeBirakma_YalnizcaBulanKisiVeBulunanEsyaIcin()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var baskasi = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var kayip = await _o.IlanVerAsync(baskasi, EsyaTuru.Kayip, kategoriId: 9);

        await Assert.ThrowsAsync<YetkiHatasi>(() => Esya(s => s.GuvenligeBirakAsync(baskasi, bulunan.Id)));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.GuvenligeBirakAsync(baskasi, kayip.Id)));
        await Esya(s => s.GuvenligeBirakAsync(bulan, bulunan.Id));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.GuvenligeBirakAsync(bulan, bulunan.Id)));

        // Listede de görünür.
        var liste = await Esya(s => s.AraAsync(baskasi, new()));
        Assert.True(liste.Ogeler.Single(i => i.Id == bulunan.Id).GuvenligeBirakildi);
    }

    // ------------------------------------------------------------------ Bildir / engelle

    [Fact]
    public async Task BulanEngellerse_EslesmeKapanir_MesajlasmaDurur_YenidenTalepAcilamaz()
    {
        var (bulan, kaybeden, bulunanId, talepId) = await TalepliEsyaAsync();
        await _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(kaybeden, talepId, "Merhaba"));

        var sonuc = await Sahiplik(s => s.EngelleAsync(bulan, talepId));
        Assert.Equal(EslesmeDurumu.Iptal, sonuc.Durum);
        Assert.False(sonuc.MesajlasmaAcik);
        Assert.Equal(EsyaDurumu.Acik, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunanId).Select(e => e.Durum).SingleAsync()));

        await Assert.ThrowsAsync<IsKuraliHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(kaybeden, talepId, "Neden?")));

        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TalepOlusturAsync(kaybeden,
            new SahiplikTalebiDto { BulunanEsyaId = bulunanId, Aciklama = "Yine benim, lütfen bakın" })));
        Assert.Contains("talep açamazsınız", hata.Message);
        Assert.False((await Esya(s => s.DetayAsync(kaybeden, bulunanId, false))).TalepEdebilir);

        // Başka bir öğrenci yine talep açabilir.
        var diger = await _o.KullaniciEkleAsync();
        Assert.True((await Esya(s => s.DetayAsync(diger, bulunanId, false))).TalepEdebilir);

        // Kapalı eşleşme yeniden engellenemez.
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.EngelleAsync(bulan, talepId)));
    }

    [Fact]
    public async Task OnaylanmisEslesmeEngellenirse_TeslimKoduGecersizOlur()
    {
        var (bulan, kaybeden, bulunanId, talepId) = await TalepliEsyaAsync();
        await Sahiplik(s => s.OnaylaAsync(bulan, talepId));
        await Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, talepId));

        await Sahiplik(s => s.EngelleAsync(kaybeden, talepId));
        Assert.Null(await _o.DbAsync(db => db.TeslimKayitlari.Select(t => t.KodOzeti).SingleAsync()));
        Assert.Equal(EsyaDurumu.Acik, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunanId).Select(e => e.Durum).SingleAsync()));
    }

    [Fact]
    public async Task KarsiTarafBildirilir_YoneticiListesindeGorunur_VeKapatilabilir()
    {
        var yonetici = await _o.KullaniciEkleAsync(yonetici: true);
        var (bulan, kaybeden, _, talepId) = await TalepliEsyaAsync();
        var yabanci = await _o.KullaniciEkleAsync();

        await _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().BildirAsync(bulan, talepId, "Mesajlarda rahatsız edici dil kullandı"));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().BildirAsync(bulan, talepId, "Tekrar bildiriyorum")));
        await Assert.ThrowsAsync<BulunamadiHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().BildirAsync(yabanci, talepId, "Ben de bildireyim")));

        var b = await _o.DbAsync(db => db.Bildirimler.SingleAsync(x => x.Tur == BildirimTuru.KullaniciBildirimi));
        Assert.Equal(yonetici, b.KullaniciId);
        Assert.Equal(bulan, b.GonderenKullaniciId);

        var yon = _o.Saglayici.CreateScope().ServiceProvider.GetRequiredService<IYoneticiServisi>();
        var liste = await yon.KullaniciBildirimleriAsync(yalnizcaIncelenmemis: true);
        var d = Assert.Single(liste);
        var numaralar = await _o.DbAsync(db => db.Users.ToDictionaryAsync(u => u.Id, u => u.OgrenciNo));
        Assert.Equal(numaralar[bulan], d.BildirenOgrenciNo);
        Assert.Equal(numaralar[kaybeden], d.BildirilenOgrenciNo);
        Assert.Contains("rahatsız edici", d.Neden);

        await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().EslesmeyiKapatAsync(yonetici, talepId));
        Assert.Equal(EslesmeDurumu.Iptal, await _o.DbAsync(db => db.Eslesmeler.Select(e => e.Durum).SingleAsync()));

        await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().BildirimIncelendiAsync(d.BildirimId));
        Assert.Empty(await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().KullaniciBildirimleriAsync(true)));
        Assert.Single(await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().KullaniciBildirimleriAsync(false)));
    }

    // ------------------------------------------------------------------ İlanı kapatma

    [Fact]
    public async Task KayipIlanKapatilinca_EslesmelerIptal_KarsiIlanAcigaDoner_AramadaGorunmez()
    {
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulan = await _o.KullaniciEkleAsync();
        var kayip = await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip);
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        Assert.Equal(1, await _o.DbAsync(db => db.Eslesmeler.CountAsync()));
        Assert.True((await Esya(s => s.DetayAsync(kaybeden, kayip.Id, false))).Kapatabilir);
        Assert.False((await Esya(s => s.DetayAsync(bulan, kayip.Id, false))).Kapatabilir);

        var sonuc = await Esya(s => s.KapatAsync(kaybeden, kayip.Id, "Eşyamı kendim buldum"));

        Assert.Equal(EsyaDurumu.Kapatildi, sonuc.Durum);
        Assert.Equal("Kapatıldı", sonuc.DurumEtiketi);
        Assert.Equal("Eşyamı kendim buldum", sonuc.KapatmaNedeni);
        Assert.False(sonuc.Kapatabilir);
        Assert.Equal(EslesmeDurumu.Iptal, await _o.DbAsync(db => db.Eslesmeler.Select(e => e.Durum).SingleAsync()));
        Assert.Equal(EsyaDurumu.Acik, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunan.Id).Select(e => e.Durum).SingleAsync()));

        var arama = await Esya(s => s.AraAsync(bulan, new()));
        Assert.DoesNotContain(arama.Ogeler, i => i.Id == kayip.Id);
        // Başkası nedeni göremez.
        Assert.Null((await Esya(s => s.DetayAsync(bulan, kayip.Id, false))).KapatmaNedeni);

        // Kapanan ilan yeni ilanlarla eşleşmez; süre dolumu da ona dokunmaz.
        var yeni = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(yeni, EsyaTuru.Bulunan);
        Assert.Equal(0, await _o.DbAsync(db => db.Eslesmeler.CountAsync(e => e.KayipEsyaId == kayip.Id && e.Durum != EslesmeDurumu.Iptal)));
        _o.Saat.Advance(TimeSpan.FromDays(61));
        await _o.CalistirAsync(sp => sp.GetRequiredService<IIlanSuresiServisi>().SuresiDolanlariKapatAsync());
        Assert.Equal(EsyaDurumu.Kapatildi, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == kayip.Id).Select(e => e.Durum).SingleAsync()));
    }

    [Fact]
    public async Task BulunanIlanKapatilinca_TalepEdeneBildirimGider()
    {
        var (bulan, kaybeden, bulunanId, talepId) = await TalepliEsyaAsync();
        await Esya(s => s.KapatAsync(bulan, bulunanId, "Eşyayı sahibine site dışında ulaştırdım"));

        Assert.Equal(EslesmeDurumu.Iptal, await _o.DbAsync(db => db.Eslesmeler.Where(e => e.Id == talepId).Select(e => e.Durum).SingleAsync()));
        Assert.Contains(await _o.DbAsync(db => db.Bildirimler.Where(b => b.KullaniciId == kaybeden).Select(b => b.Tur).ToListAsync()),
            t => t == BildirimTuru.EslesmeIptal);
    }

    [Fact]
    public async Task IlanKapatma_Kurallari()
    {
        var (bulan, kaybeden, bulunanId, talepId) = await TalepliEsyaAsync();
        await Assert.ThrowsAsync<YetkiHatasi>(() => Esya(s => s.KapatAsync(kaybeden, bulunanId, "Benim değil ama kapatayım")));

        await Sahiplik(s => s.OnaylaAsync(bulan, talepId));
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.KapatAsync(bulan, bulunanId, "Vazgeçtim")));
        Assert.Contains("onayı geri alın", hata.Message);
        Assert.False((await Esya(s => s.DetayAsync(bulan, bulunanId, false))).Kapatabilir);

        await Sahiplik(s => s.IptalEtAsync(bulan, talepId));
        await Esya(s => s.KapatAsync(bulan, bulunanId, "Vazgeçtim"));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.KapatAsync(bulan, bulunanId, "Tekrar")));
    }

    // ------------------------------------------------------------------ Şifre sıfırlama

    [Fact]
    public async Task SifreSifirlama_EpostadakiBaglantiylaYeniSifreBelirlenir()
    {
        var id = await _o.KullaniciEkleAsync();
        var eposta = await _o.DbAsync(db => db.Users.Where(u => u.Id == id).Select(u => u.Email!).SingleAsync());
        var kimlik = () => _o.Saglayici.CreateScope().ServiceProvider.GetRequiredService<IKimlikServisi>();

        // Kilitli hesap da sıfırlamayla açılır.
        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<KimlikHatasi>(() => kimlik().GirisAsync(new GirisDto { Eposta = eposta, Sifre = "Yanlis1234" }));

        await kimlik().SifreSifirlamaIsteAsync(eposta);
        var govde = _o.Eposta.Gonderilenler.Single(g => g.Alici == eposta && g.Konu.Contains("Şifre")).Govde;
        var m = Regex.Match(govde, @"sifre-sifirla\?kullanici=(\d+)&amp;kod=([A-Za-z0-9_\-]+)");
        Assert.True(m.Success);

        var zayif = await Assert.ThrowsAsync<IsKuraliHatasi>(() => kimlik().SifreSifirlaAsync(
            new SifreSifirlaDto { KullaniciId = id, Kod = m.Groups[2].Value, YeniSifre = "zayifsifre" }));
        Assert.Contains("büyük harf", zayif.Message);

        await kimlik().SifreSifirlaAsync(new SifreSifirlaDto { KullaniciId = id, Kod = m.Groups[2].Value, YeniSifre = "YeniGuclu123" });

        var giris = await kimlik().GirisAsync(new GirisDto { Eposta = eposta, Sifre = "YeniGuclu123" });
        Assert.Equal(id, giris.Kullanici.Id);
        await Assert.ThrowsAsync<KimlikHatasi>(() => kimlik().GirisAsync(new GirisDto { Eposta = eposta, Sifre = "Test1234" }));

        // Bağlantı tek kullanımlıktır (güvenlik damgası değişti).
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => kimlik().SifreSifirlaAsync(
            new SifreSifirlaDto { KullaniciId = id, Kod = m.Groups[2].Value, YeniSifre = "BaskaGuclu123" }));
    }

    [Fact]
    public async Task SifreSifirlama_OlmayanHesaptaSessizceDoner()
    {
        var kimlik = _o.Saglayici.CreateScope().ServiceProvider.GetRequiredService<IKimlikServisi>();
        await kimlik.SifreSifirlamaIsteAsync("yok@ogr.selcuk.edu.tr");
        Assert.Empty(_o.Eposta.Gonderilenler);
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => kimlik.SifreSifirlaAsync(
            new SifreSifirlaDto { KullaniciId = 999, Kod = "abc", YeniSifre = "YeniGuclu123" }));
    }
}
