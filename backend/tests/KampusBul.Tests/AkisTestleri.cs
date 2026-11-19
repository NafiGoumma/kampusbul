using KampusBul.Business;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KampusBul.Tests;

/// <summary>Uçtan uca iş akışları: eşleştirme, doğrulama, teslim kodu, süre dolumu.</summary>
public class AkisTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;

    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private Task<T> Sahiplik<T>(Func<ISahiplikServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<ISahiplikServisi>()));

    // ------------------------------------------------------------------ Eşleştirme

    [Fact]
    public async Task KayipSonraBulunan_OtomatikEslesir_KaybedeneBildirimVeEpostaGider()
    {
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulan = await _o.KullaniciEkleAsync();

        var kayip = await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip, gunOnce: 2);
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, gunOnce: 0);

        var eslesme = await _o.DbAsync(db => db.Eslesmeler.SingleAsync());
        Assert.Equal(bulunan.Id, eslesme.BulunanEsyaId);
        Assert.Equal(kayip.Id, eslesme.KayipEsyaId);
        Assert.Equal(kaybeden, eslesme.KaybedenKullaniciId);
        Assert.Equal(EslesmeDurumu.Onerildi, eslesme.Durum);
        Assert.Equal(EslesmeKaynagi.Otomatik, eslesme.Kaynak);

        var durumlar = await _o.DbAsync(db => db.Esyalar.Select(e => e.Durum).ToListAsync());
        Assert.All(durumlar, d => Assert.Equal(EsyaDurumu.EslesmeBulundu, d));

        var bildirim = await _o.DbAsync(db => db.Bildirimler.SingleAsync());
        Assert.Equal(kaybeden, bildirim.KullaniciId);
        Assert.Equal(BildirimTuru.EslesmeBulundu, bildirim.Tur);
        Assert.Equal(EpostaDurumu.Bekliyor, bildirim.EpostaDurumu);

        // E-posta giden kutusu gönderir.
        var gonderilen = await _o.CalistirAsync(sp => sp.GetRequiredService<IBildirimEpostaServisi>().BekleyenleriGonderAsync(10));
        Assert.Equal(1, gonderilen);
        Assert.Contains(_o.Eposta.Gonderilenler, g => g.Konu.Contains("eşleşen"));
    }

    [Fact]
    public async Task BulunanSonraKayip_DeEslesir()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var kaybeden = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, gunOnce: 5);
        await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip, gunOnce: 2); // 3 gün fark: sınırda

        Assert.Equal(1, await _o.DbAsync(db => db.Eslesmeler.CountAsync()));
    }

    [Theory]
    [InlineData(4, 1, 1)] // 4 gün fark
    [InlineData(0, 2, 1)] // farklı kategori
    [InlineData(0, 1, 2)] // farklı konum
    public async Task KuralDisindaKalanlar_Eslesmez(int gunFarki, int kategori, int konum)
    {
        var a = await _o.KullaniciEkleAsync();
        var b = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(a, EsyaTuru.Kayip, gunOnce: gunFarki);
        await _o.IlanVerAsync(b, EsyaTuru.Bulunan, kategoriId: kategori, konumId: konum, gunOnce: 0);

        Assert.Equal(0, await _o.DbAsync(db => db.Eslesmeler.CountAsync()));
        Assert.All(await _o.DbAsync(db => db.Esyalar.Select(e => e.Durum).ToListAsync()), d => Assert.Equal(EsyaDurumu.Acik, d));
    }

    [Fact]
    public async Task AyniKisininIlanlari_Eslesmez()
    {
        var a = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(a, EsyaTuru.Kayip);
        await _o.IlanVerAsync(a, EsyaTuru.Bulunan);
        Assert.Equal(0, await _o.DbAsync(db => db.Eslesmeler.CountAsync()));
    }

    // ------------------------------------------------------------------ İlan doğrulama

    [Fact]
    public async Task BulunanEsya_FotografsizKabulEdilmez()
    {
        var a = await _o.KullaniciEkleAsync();
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => _o.IlanVerAsync(a, EsyaTuru.Bulunan, fotografSayisi: 0));
        Assert.Contains("fotoğraf", hata.Message);
    }

    [Fact]
    public async Task BulunanEsya_GizliAyrintisizKabulEdilmez()
    {
        var a = await _o.KullaniciEkleAsync();
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => _o.IlanVerAsync(a, EsyaTuru.Bulunan, gizli: " "));
    }

    [Fact]
    public async Task KayipIlan_FotografsizVerilebilir()
    {
        var a = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(a, EsyaTuru.Kayip, fotografSayisi: 0);
        Assert.Equal(EsyaDurumu.Acik, ilan.Durum);
        Assert.Empty(ilan.FotografIdleri);
    }

    [Fact]
    public async Task GeleceginTarihi_KabulEdilmez()
    {
        var a = await _o.KullaniciEkleAsync();
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => _o.IlanVerAsync(a, EsyaTuru.Kayip, gunOnce: -1));
    }

    [Fact]
    public async Task GizliAyrinti_YalnizcaBulanKisiyeGorunur()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var baskasi = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, gizli: "İçinde 3 adet kırmızı kart var");

        var kendi = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().GizliAyrintiAsync(bulan, ilan.Id));
        Assert.Equal("İçinde 3 adet kırmızı kart var", kendi.GizliAyrinti);

        await Assert.ThrowsAsync<BulunamadiHatasi>(() =>
            _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().GizliAyrintiAsync(baskasi, ilan.Id)));

        // Liste ve detay yanıtlarında gizli ayrıntı metni hiçbir biçimde yer almaz.
        var detay = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().DetayAsync(baskasi, ilan.Id, false));
        var liste = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().AraAsync(baskasi, new()));
        var json = System.Text.Json.JsonSerializer.Serialize(new object[] { detay, liste });
        Assert.DoesNotContain("kırmızı kart", json);
    }

    [Fact]
    public async Task IlanMetnindekiTelefonNumarasi_Gizlenir()
    {
        var a = await _o.KullaniciEkleAsync();
        var dto = new EsyaOlusturDto
        {
            Tur = EsyaTuru.Kayip, Baslik = "Anahtarlık kayboldu", KategoriId = 5, KonumId = 1,
            Aciklama = "Bulan olursa 0532 111 22 33 numarasını arasın lütfen.", OlayTarihi = _o.Bugun
        };
        var ilan = await _o.CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().OlusturAsync(a, dto, []));
        Assert.DoesNotContain("0532", ilan.Aciklama);
    }

    // ------------------------------------------------------------------ Doğrulama ve teslim

    private async Task<(int Kaybeden, int Bulan, int EslesmeId, int KayipId, int BulunanId)> OnerilmisEslesmeAsync()
    {
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulan = await _o.KullaniciEkleAsync();
        var kayip = await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip, gunOnce: 1);
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var id = await _o.DbAsync(db => db.Eslesmeler.Select(e => e.Id).SingleAsync());
        return (kaybeden, bulan, id, kayip.Id, bulunan.Id);
    }

    [Fact]
    public async Task TamAkis_TalepOnayKodTeslim()
    {
        var (kaybeden, bulan, eslesmeId, kayipId, bulunanId) = await OnerilmisEslesmeAsync();

        // Bulan kişi otomatik öneriyi görmez.
        Assert.Empty(await Sahiplik(s => s.ListeleAsync(bulan)));

        // 1) "Bu benim" – gizli ayrıntı tarifi
        var talep = await Sahiplik(s => s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Arkasında mavi bir çıkartma olmalı"));
        Assert.Equal(EslesmeDurumu.TalepEdildi, talep.Durum);
        Assert.Null(talep.KarsiTarafAdSoyad); // onaydan önce ad paylaşılmaz

        var bulanGorunumu = Assert.Single(await Sahiplik(s => s.ListeleAsync(bulan)));
        Assert.True(bulanGorunumu.Islemler.KararVerebilir);
        Assert.Equal("Arkasında mavi bir çıkartma olmalı", bulanGorunumu.TalepAciklamasi);

        // Onaydan önce kod üretilemez, teslim yapılamaz.
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, eslesmeId)));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, "123456", true)));

        // Kaybeden kendi talebini onaylayamaz.
        await Assert.ThrowsAsync<YetkiHatasi>(() => Sahiplik(s => s.OnaylaAsync(kaybeden, eslesmeId)));

        // 2) Bulan onaylar → Sahiplik Doğrulandı
        var onay = await Sahiplik(s => s.OnaylaAsync(bulan, eslesmeId));
        Assert.Equal(EslesmeDurumu.Onaylandi, onay.Durum);
        Assert.NotNull(onay.KarsiTarafAdSoyad); // kartta ad kontrolü için
        Assert.Equal(EsyaDurumu.SahiplikDogrulandi, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunanId).Select(e => e.Durum).SingleAsync()));
        Assert.Equal(EsyaDurumu.SahiplikDogrulandi, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == kayipId).Select(e => e.Durum).SingleAsync()));

        // 3) Kaybeden tek kullanımlık kodu üretir (yalnızca o)
        await Assert.ThrowsAsync<YetkiHatasi>(() => Sahiplik(s => s.TeslimKoduOlusturAsync(bulan, eslesmeId)));
        var kod = await Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, eslesmeId));
        Assert.Matches(@"^\d{6}$", kod.Kod);
        var kayit = await _o.DbAsync(db => db.TeslimKayitlari.SingleAsync());
        Assert.DoesNotContain(kod.Kod, kayit.KodOzeti); // düz metin saklanmaz

        // Ad kontrolü yapılmadan teslim olmaz
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, false)));

        // Yanlış kod
        var yanlis = kod.Kod == "000000" ? "111111" : "000000";
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, yanlis, true)));
        Assert.Contains("Kalan deneme", hata.Message);

        // 4) Doğru kod → Teslim Edildi
        var teslim = await Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, true));
        Assert.Equal(EslesmeDurumu.TeslimEdildi, teslim.Durum);
        Assert.NotNull(teslim.TeslimTarihi);
        var ilanlar = await _o.DbAsync(db => db.Esyalar.Select(e => e.Durum).ToListAsync());
        Assert.All(ilanlar, d => Assert.Equal(EsyaDurumu.TeslimEdildi, d));

        // Kod tek kullanımlıktır.
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, true)));

        var kayitSon = await _o.DbAsync(db => db.TeslimKayitlari.SingleAsync());
        Assert.True(kayitSon.KodKullanildi);
        Assert.True(kayitSon.AdKontroluYapildi);
        Assert.Null(kayitSon.KodOzeti);
        Assert.Equal(bulan, kayitSon.TeslimEdenKullaniciId);
        Assert.Equal(kaybeden, kayitSon.TeslimAlanKullaniciId);
    }

    [Fact]
    public async Task Reddedilen_Talep_IlanlariAcikDurumaDondurur()
    {
        var (kaybeden, bulan, eslesmeId, kayipId, bulunanId) = await OnerilmisEslesmeAsync();
        await Sahiplik(s => s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Kırmızı bir anahtarlık takılı"));
        var red = await Sahiplik(s => s.ReddetAsync(bulan, eslesmeId, "Tarif uymuyor"));

        Assert.Equal(EslesmeDurumu.Reddedildi, red.Durum);
        var durumlar = await _o.DbAsync(db => db.Esyalar.Select(e => e.Durum).ToListAsync());
        Assert.All(durumlar, d => Assert.Equal(EsyaDurumu.Acik, d));
        Assert.Contains(await _o.DbAsync(db => db.Bildirimler.Select(b => b.Tur).ToListAsync()), t => t == BildirimTuru.TalepReddedildi);
    }

    [Fact]
    public async Task DogrudanTalep_IlanOlmadan_VeTalepHakkiSiniri()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var talepEden = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);

        for (var i = 0; i < 2; i++)
        {
            var t = await Sahiplik(s => s.TalepOlusturAsync(talepEden, new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = $"Tahmin numarası {i} uzun tarif" }));
            Assert.Equal(EslesmeKaynagi.SahiplikTalebi, t.Kaynak);
            Assert.Equal(EsyaDurumu.EslesmeBulundu, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunan.Id).Select(e => e.Durum).SingleAsync()));

            // Aynı anda ikinci açık talep olmaz.
            await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TalepOlusturAsync(talepEden,
                new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Bir tarif daha deniyorum" })));

            await Sahiplik(s => s.ReddetAsync(bulan, t.Id, null));
        }

        // Gizli ayrıntıyı tahmin etmeyi önlemek için red hakkı (2) dolunca yeni talep açılamaz.
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TalepOlusturAsync(talepEden,
            new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Üçüncü deneme tarifi" })));
        Assert.Contains("hakkınız doldu", hata.Message);
    }

    [Fact]
    public async Task KendiBuldugunEsyayaTalepAcilamaz()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TalepOlusturAsync(bulan,
            new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Bu benim olmalı aslında" })));
    }

    [Fact]
    public async Task TarafOlmayan_EslesmeyiGoremez()
    {
        var (kaybeden, _, eslesmeId, _, _) = await OnerilmisEslesmeAsync();
        var yabanci = await _o.KullaniciEkleAsync();
        await Assert.ThrowsAsync<BulunamadiHatasi>(() => Sahiplik(s => s.DetayAsync(yabanci, eslesmeId)));
        await Assert.ThrowsAsync<BulunamadiHatasi>(() => Sahiplik(s => s.OneriyiTalepEtAsync(yabanci, eslesmeId, "Benim olduğunu düşünüyorum")));
        Assert.NotNull(await Sahiplik(s => s.DetayAsync(kaybeden, eslesmeId)));
    }

    [Fact]
    public async Task BesHataliKod_KoduIptalEder()
    {
        var (kaybeden, bulan, eslesmeId, _, _) = await OnerilmisEslesmeAsync();
        await Sahiplik(s => s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Arkasında mavi bir çıkartma"));
        await Sahiplik(s => s.OnaylaAsync(bulan, eslesmeId));
        var kod = await Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, eslesmeId));
        var yanlis = kod.Kod == "999999" ? "888888" : "999999";

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, yanlis, true)));

        // Artık doğru kod da çalışmaz; sahibi yeni kod üretmeli.
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, true)));
        Assert.Contains("yeni kod", hata.Message);

        var yeni = await Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, eslesmeId));
        var teslim = await Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, yeni.Kod, true));
        Assert.Equal(EslesmeDurumu.TeslimEdildi, teslim.Durum);
    }

    [Fact]
    public async Task SuresiGecenKod_Reddedilir()
    {
        var (kaybeden, bulan, eslesmeId, _, _) = await OnerilmisEslesmeAsync();
        await Sahiplik(s => s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Arkasında mavi bir çıkartma"));
        await Sahiplik(s => s.OnaylaAsync(bulan, eslesmeId));
        var kod = await Sahiplik(s => s.TeslimKoduOlusturAsync(kaybeden, eslesmeId));

        _o.Saat.Advance(TimeSpan.FromHours(73));
        var hata = await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, eslesmeId, kod.Kod, true)));
        Assert.Contains("süresi doldu", hata.Message);
    }

    [Fact]
    public async Task OnayGeriAlinirsa_IlanTekrarEslesmeBulundu_VeKodGecersiz()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var a = await _o.KullaniciEkleAsync();
        var b = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var ta = await Sahiplik(s => s.TalepOlusturAsync(a, new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "A kişisinin tarifi burada" }));
        var tb = await Sahiplik(s => s.TalepOlusturAsync(b, new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "B kişisinin tarifi burada" }));

        await Sahiplik(s => s.OnaylaAsync(bulan, ta.Id));
        // Aynı anda ikinci onay verilemez.
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.OnaylaAsync(bulan, tb.Id)));

        var kod = await Sahiplik(s => s.TeslimKoduOlusturAsync(a, ta.Id));
        await Sahiplik(s => s.IptalEtAsync(bulan, ta.Id)); // A buluşmaya gelmedi

        Assert.Equal(EsyaDurumu.EslesmeBulundu, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunan.Id).Select(e => e.Durum).SingleAsync()));
        Assert.Null(await _o.DbAsync(db => db.TeslimKayitlari.Select(t => t.KodOzeti).SingleAsync()));

        // B onaylanıp teslim alırsa ilan kapanır.
        await Sahiplik(s => s.OnaylaAsync(bulan, tb.Id));
        var kodB = await Sahiplik(s => s.TeslimKoduOlusturAsync(b, tb.Id));
        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Sahiplik(s => s.TeslimEtAsync(bulan, ta.Id, kod.Kod, true)));
        await Sahiplik(s => s.TeslimEtAsync(bulan, tb.Id, kodB.Kod, true));
        Assert.Equal(EsyaDurumu.TeslimEdildi, await _o.DbAsync(db => db.Esyalar.Where(e => e.Id == bulunan.Id).Select(e => e.Durum).SingleAsync()));
    }

    [Fact]
    public async Task Teslim_DigerAcikTalepleriKapatir()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var a = await _o.KullaniciEkleAsync();
        var b = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);
        var ta = await Sahiplik(s => s.TalepOlusturAsync(a, new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "A kişisinin tarifi burada" }));
        var tb = await Sahiplik(s => s.TalepOlusturAsync(b, new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "B kişisinin tarifi burada" }));

        await Sahiplik(s => s.OnaylaAsync(bulan, ta.Id));
        var kod = await Sahiplik(s => s.TeslimKoduOlusturAsync(a, ta.Id));
        await Sahiplik(s => s.TeslimEtAsync(bulan, ta.Id, kod.Kod, true));

        var bDurum = await _o.DbAsync(db => db.Eslesmeler.Where(e => e.Id == tb.Id).Select(e => e.Durum).SingleAsync());
        Assert.Equal(EslesmeDurumu.Iptal, bDurum);
    }

    // ------------------------------------------------------------------ 60 gün süre dolumu

    [Fact]
    public async Task AltmisGunSonra_IlanSuresiDoldu_TeslimBekleyenEtkilenmez()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var kaybeden = await _o.KullaniciEkleAsync();
        var sahipsiz = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, kategoriId: 3);
        var (k2, b2, eslesmeId, _, bulunanId) = await OnerilmisEslesmeAsync();
        await Sahiplik(s => s.OneriyiTalepEtAsync(k2, eslesmeId, "Arkasında mavi bir çıkartma"));
        await Sahiplik(s => s.OnaylaAsync(b2, eslesmeId));
        var kayipTek = await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip, kategoriId: 4);

        _o.Saat.Advance(TimeSpan.FromDays(59));
        Assert.Equal(0, await _o.CalistirAsync(sp => sp.GetRequiredService<IIlanSuresiServisi>().SuresiDolanlariKapatAsync()));

        _o.Saat.Advance(TimeSpan.FromDays(1).Add(TimeSpan.FromMinutes(1)));
        var kapanan = await _o.CalistirAsync(sp => sp.GetRequiredService<IIlanSuresiServisi>().SuresiDolanlariKapatAsync());
        Assert.Equal(2, kapanan);

        var durum = await _o.DbAsync(db => db.Esyalar.ToDictionaryAsync(e => e.Id, e => e.Durum));
        Assert.Equal(EsyaDurumu.SuresiDoldu, durum[sahipsiz.Id]);
        Assert.Equal(EsyaDurumu.SuresiDoldu, durum[kayipTek.Id]);
        Assert.Equal(EsyaDurumu.SahiplikDogrulandi, durum[bulunanId]); // teslim bekliyor, kapanmaz

        // Bulan kişiye kampüs güvenliği / kolluk hatırlatması
        var hatirlatma = await _o.DbAsync(db => db.Bildirimler.SingleAsync(b => b.KullaniciId == bulan && b.Tur == BildirimTuru.SuresiDoldu));
        Assert.Contains("kampüs güvenlik", hatirlatma.Icerik);

        // Süresi dolan ilan yeni ilanlarla eşleşmez
        var yeni = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(yeni, EsyaTuru.Kayip, kategoriId: 3);
        Assert.Equal(0, await _o.DbAsync(db => db.Eslesmeler.CountAsync(e => e.BulunanEsyaId == sahipsiz.Id)));
    }

    [Fact]
    public async Task SuresiDolanBulunanEsya_AcikTalepleriKapatir()
    {
        var (kaybeden, _, eslesmeId, _, _) = await OnerilmisEslesmeAsync();
        await Sahiplik(s => s.OneriyiTalepEtAsync(kaybeden, eslesmeId, "Arkasında mavi bir çıkartma"));
        _o.Saat.Advance(TimeSpan.FromDays(61));
        await _o.CalistirAsync(sp => sp.GetRequiredService<IIlanSuresiServisi>().SuresiDolanlariKapatAsync());
        Assert.Equal(EslesmeDurumu.Iptal, await _o.DbAsync(db => db.Eslesmeler.Select(e => e.Durum).SingleAsync()));
    }
}
