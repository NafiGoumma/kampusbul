using KampusBul.Business;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KampusBul.Tests;

/// <summary>Yöneticinin hesabı askıya alması ve KVKK "Hesabımı sil" (anonimleştirme).</summary>
public class HesapTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private Task<T> Calistir<T>(Func<IServiceProvider, Task<T>> f) => _o.CalistirAsync(f);
    private Task Hesap(Func<IHesapServisi, Task> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<IHesapServisi>()));
    private Task<bool> EtkinMi(int id) => Calistir(sp => sp.GetRequiredService<IHesapDurumu>().EtkinMiAsync(id));
    private Task<GirisSonucu> Giris(string eposta, string sifre) =>
        Calistir(sp => sp.GetRequiredService<IKimlikServisi>().GirisAsync(new GirisDto { Eposta = eposta, Sifre = sifre }));
    private Task<(string Eposta, string No)> Bilgi(int id) =>
        _o.DbAsync(db => db.Users.Where(u => u.Id == id).Select(u => new ValueTuple<string, string>(u.Email!, u.OgrenciNo)).SingleAsync());

    // ------------------------------------------------------------------ Askıya alma

    [Fact]
    public async Task AskiyaAlinanHesap_GirisYapamaz_OturumuDuser_AskidanCikinca_Acilir()
    {
        var yonetici = await _o.KullaniciEkleAsync(yonetici: true);
        var ogrenci = await _o.KullaniciEkleAsync();
        var (eposta, no) = await Bilgi(ogrenci);
        Assert.True(await EtkinMi(ogrenci));

        await Hesap(h => h.AskiyaAlAsync(yonetici, no, "Sahte ilanlar veriyor"));

        Assert.False(await EtkinMi(ogrenci)); // önbellek temizlendi → JWT de geçersiz
        var hata = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "Test1234"));
        Assert.Contains("askıya alındı", hata.Message);
        // Yanlış şifrede askı bilgisi sızdırılmaz.
        var yanlis = await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "Yanlis1234"));
        Assert.Equal("E-posta veya şifre hatalı.", yanlis.Message);

        var liste = await Calistir(sp => sp.GetRequiredService<IHesapServisi>().AskidakilerAsync());
        Assert.Equal("Sahte ilanlar veriyor", Assert.Single(liste).Neden);
        Assert.Contains(await _o.DbAsync(db => db.Bildirimler.Where(b => b.KullaniciId == ogrenci).Select(b => b.Baslik).ToListAsync()),
            b => b.Contains("askıya"));

        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Hesap(h => h.AskiyaAlAsync(yonetici, no, "İkinci kez")));
        await Hesap(h => h.AskidanCikarAsync(yonetici, no));
        Assert.True(await EtkinMi(ogrenci));
        Assert.Equal(ogrenci, (await Giris(eposta, "Test1234")).Kullanici.Id);
    }

    [Fact]
    public async Task YoneticiVeKendiHesabi_AskiyaAlinamaz_OlmayanNumaraBulunamaz()
    {
        var y1 = await _o.KullaniciEkleAsync(yonetici: true);
        var y2 = await _o.KullaniciEkleAsync(yonetici: true);
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Hesap(async h => await h.AskiyaAlAsync(y1, (await Bilgi(y1)).No, "Kendim")));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Hesap(async h => await h.AskiyaAlAsync(y1, (await Bilgi(y2)).No, "Diğer yönetici")));
        await Assert.ThrowsAsync<BulunamadiHatasi>(() => Hesap(h => h.AskiyaAlAsync(y1, "000000001", "Yok böyle biri")));
    }

    // ------------------------------------------------------------------ Hesabımı sil

    [Fact]
    public async Task HesapSilme_KisiselVeriyiAnonimlestirir_AcikIsleriKapatir_TeslimKaydiniKorur()
    {
        var silinen = await _o.KullaniciEkleAsync();
        var diger = await _o.KullaniciEkleAsync();
        var (eposta, no) = await Bilgi(silinen);

        // a) Daha önce tamamlanmış bir teslim (silinen = kaybeden) – istatistikte kalmalı.
        var eskiBulunan = await _o.IlanVerAsync(diger, EsyaTuru.Bulunan, kategoriId: 7);
        var eski = await Calistir(sp => sp.GetRequiredService<ISahiplikServisi>().TalepOlusturAsync(silinen,
            new SahiplikTalebiDto { BulunanEsyaId = eskiBulunan.Id, Aciklama = "Kutunun üstünde çizik var" }));
        await _o.CalistirAsync(async sp =>
        {
            var s = sp.GetRequiredService<ISahiplikServisi>();
            await s.OnaylaAsync(diger, eski.Id);
            var kod = await s.TeslimKoduOlusturAsync(silinen, eski.Id);
            await s.TeslimEtAsync(diger, eski.Id, kod.Kod, true);
        });
        var oncekiIstatistik = await Calistir(sp => sp.GetRequiredService<IYoneticiServisi>().IstatistiklerAsync());

        // b) Silinenin fotoğraflı bulunan ilanı + ona gelen açık talep + mesaj
        var benimBulunan = await _o.IlanVerAsync(silinen, EsyaTuru.Bulunan, kategoriId: 6, gizli: "Sapında kişisel bir not var",
            renk: "Lacivert", marka: "Örnek Marka", enlem: 37.9975, boylam: 32.5085);
        Assert.NotNull(benimBulunan.Enlem);
        var gelenTalep = await Calistir(sp => sp.GetRequiredService<ISahiplikServisi>().TalepOlusturAsync(diger,
            new SahiplikTalebiDto { BulunanEsyaId = benimBulunan.Id, Aciklama = "Mavi bir şemsiye, sapı siyah" }));
        await Calistir(sp => sp.GetRequiredService<IMesajServisi>().GonderAsync(silinen, gelenTalep.Id, "Kişisel bilgi içeren bir mesaj"));
        var dosyalar = await _o.DbAsync(db => db.EsyaFotograflari.Where(f => f.EsyaId == benimBulunan.Id).Select(f => f.DosyaAdi).ToListAsync());
        Assert.NotEmpty(dosyalar);

        // Şifre doğrulaması
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Hesap(h => h.HesabimiSilAsync(silinen, "Yanlis1234")));

        await Hesap(h => h.HesabimiSilAsync(silinen, "Test1234"));

        // Kimlik anonim, giriş kapalı, token geçersiz
        var k = await _o.DbAsync(db => db.Users.SingleAsync(u => u.Id == silinen));
        Assert.NotNull(k.SilinmeTarihi);
        Assert.Equal("Silinmiş", k.Ad);
        Assert.DoesNotContain(no, k.OgrenciNo);
        Assert.EndsWith("@silindi.invalid", k.Email);
        Assert.Null(k.PasswordHash);
        Assert.False(await EtkinMi(silinen));
        Assert.Equal("E-posta veya şifre hatalı.", (await Assert.ThrowsAsync<KimlikHatasi>(() => Giris(eposta, "Test1234"))).Message);

        // Açık eşleşme kapandı, karşı taraf bilgilendirildi
        Assert.Equal(EslesmeDurumu.Iptal, await _o.DbAsync(db => db.Eslesmeler.Where(e => e.Id == gelenTalep.Id).Select(e => e.Durum).SingleAsync()));
        Assert.Contains(await _o.DbAsync(db => db.Bildirimler.Where(b => b.KullaniciId == diger).Select(b => b.Icerik).ToListAsync()),
            i => i.Contains("hesabını sildiği"));

        // İlan kapatıldı ve temizlendi; fotoğraflar diskten ve veritabanından silindi
        var ilan = await _o.DbAsync(db => db.Esyalar.SingleAsync(e => e.Id == benimBulunan.Id));
        Assert.Equal(EsyaDurumu.Kapatildi, ilan.Durum);
        Assert.Equal(HesapServisi.SilinmisIlanBasligi, ilan.Baslik);
        Assert.Null(ilan.GizliAyrinti);
        Assert.Null(ilan.Renk);
        Assert.Null(ilan.Marka);
        Assert.Null(ilan.Enlem);
        Assert.Null(ilan.Boylam);
        Assert.Equal(0, await _o.DbAsync(db => db.EsyaFotograflari.CountAsync(f => f.EsyaId == benimBulunan.Id)));
        var depo = _o.Saglayici.GetRequiredService<KampusBul.Business.Altyapi.IDosyaDeposu>();
        Assert.All(dosyalar, d => Assert.Null(depo.Ac(d)));

        // Mesajlar, tarifler ve kendi bildirimleri temizlendi
        Assert.All(await _o.DbAsync(db => db.Mesajlar.Where(m => m.GonderenKullaniciId == silinen).Select(m => m.Icerik).ToListAsync()),
            m => Assert.Equal(HesapServisi.SilinmisMesaj, m));
        Assert.All(await _o.DbAsync(db => db.Eslesmeler.Where(e => e.KaybedenKullaniciId == silinen).Select(e => e.TalepAciklamasi).ToListAsync()),
            Assert.Null);
        Assert.Equal(0, await _o.DbAsync(db => db.Bildirimler.CountAsync(b => b.KullaniciId == silinen)));

        // Teslim kaydı ve etki ölçümü korunur
        Assert.Equal(1, await _o.DbAsync(db => db.TeslimKayitlari.CountAsync(t => t.TeslimTarihi != null)));
        var sonraki = await Calistir(sp => sp.GetRequiredService<IYoneticiServisi>().IstatistiklerAsync());
        Assert.Equal(oncekiIstatistik.TeslimEdilenEsya, sonraki.TeslimEdilenEsya);

        // Aynı öğrenci e-postası ve numarasıyla yeniden kayıt olunabilir
        await Calistir(async sp => { await sp.GetRequiredService<IKimlikServisi>().KayitAsync(new KayitDto
        {
            OgrenciNo = no, Ad = "Yeniden", Soyad = "Kayıt", Eposta = eposta, Sifre = "Guclu1234", KvkkOnay = true
        }); return 0; });
    }

    [Fact]
    public async Task YoneticiHesabi_BuYollaSilinemez()
    {
        var y = await _o.KullaniciEkleAsync(yonetici: true);
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Hesap(h => h.HesabimiSilAsync(y, "Test1234")));
    }

    // ------------------------------------------------------------------ Kullanıcı arama (yönetici: askıya alma ekranı)

    [Fact]
    public async Task KullaniciArama_OgrenciNoVeyaAdSoyadlaBulur_AskidaVeYoneticiDurumunuGosterir()
    {
        var yonetici = await _o.KullaniciEkleAsync(yonetici: true);
        var askidaki = await _o.KullaniciEkleAsync();
        var etkin = await _o.KullaniciEkleAsync();
        var (_, askidakiNo) = await Bilgi(askidaki);
        var (_, etkinNo) = await Bilgi(etkin);
        await Hesap(h => h.AskiyaAlAsync(yonetici, askidakiNo, "Test amaçlı"));

        var numarayla = await Hesap2(h => h.KullanicilariAraAsync(etkinNo));
        var sonuc = Assert.Single(numarayla);
        Assert.Equal(etkinNo, sonuc.OgrenciNo);
        Assert.False(sonuc.AskidaMi);
        Assert.False(sonuc.YoneticiMi);

        var adla = await Hesap2(h => h.KullanicilariAraAsync("Öğrenci"));
        Assert.True(adla.Count >= 2); // soyadları "ÖğrenciN" olan test kullanıcıları
        Assert.Contains(adla, k => k.OgrenciNo == askidakiNo && k.AskidaMi);

        var yoneticiNo = (await Bilgi(yonetici)).No;
        var yoneticiIcin = await Hesap2(h => h.KullanicilariAraAsync(yoneticiNo));
        Assert.True(Assert.Single(yoneticiIcin).YoneticiMi);
    }

    [Fact]
    public async Task KullaniciArama_SilinmisHesabiGetirmez()
    {
        var silinen = await _o.KullaniciEkleAsync();
        var (_, no) = await Bilgi(silinen);
        await Hesap(h => h.HesabimiSilAsync(silinen, "Test1234"));

        var sonuc = await Hesap2(h => h.KullanicilariAraAsync(no));
        Assert.Empty(sonuc);
    }

    private Task<T> Hesap2<T>(Func<IHesapServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<IHesapServisi>()));
}
