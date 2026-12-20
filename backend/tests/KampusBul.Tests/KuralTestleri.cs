using System.Reflection;
using KampusBul.Business;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;

namespace KampusBul.Tests;

/// <summary>Eşleştirme kuralı: aynı kategori + aynı konum + ±3 gün.</summary>
public class EslestirmeKuraliTestleri
{
    private static readonly DateOnly Gun = new(2026, 11, 10);

    private static Esya Ilan(EsyaTuru tur, int kullanici = 1, int kategori = 1, int konum = 1, int gunFarki = 0,
        EsyaDurumu durum = EsyaDurumu.Acik, bool kaldirildi = false) => new()
    {
        Tur = tur, KullaniciId = kullanici, KategoriId = kategori, KonumId = konum,
        OlayTarihi = Gun.AddDays(gunFarki), Durum = durum, YayindanKaldirildi = kaldirildi
    };

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(-3)]
    public void AyniKategoriKonumVeUcGunIcinde_Eslesir(int gunFarki)
    {
        var kayip = Ilan(EsyaTuru.Kayip, kullanici: 1);
        var bulunan = Ilan(EsyaTuru.Bulunan, kullanici: 2, gunFarki: gunFarki);
        Assert.True(EslestirmeKurali.EslesirMi(kayip, bulunan, 3));
        Assert.True(EslestirmeKurali.EslesirMi(bulunan, kayip, 3)); // simetrik
    }

    [Theory]
    [InlineData(4)]
    [InlineData(-4)]
    [InlineData(30)]
    public void UcGundenFazlaFark_Eslesmez(int gunFarki) =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1), Ilan(EsyaTuru.Bulunan, 2, gunFarki: gunFarki), 3));

    [Fact]
    public void FarkliKategori_Eslesmez() =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1, kategori: 1), Ilan(EsyaTuru.Bulunan, 2, kategori: 2), 3));

    [Fact]
    public void FarkliKonum_Eslesmez() =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1, konum: 1), Ilan(EsyaTuru.Bulunan, 2, konum: 5), 3));

    [Fact]
    public void AyniTur_Eslesmez() =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1), Ilan(EsyaTuru.Kayip, 2), 3));

    [Fact]
    public void AyniKullanicininIlanlari_Eslesmez() =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 7), Ilan(EsyaTuru.Bulunan, 7), 3));

    [Theory]
    [InlineData(EsyaDurumu.TeslimEdildi)]
    [InlineData(EsyaDurumu.SuresiDoldu)]
    [InlineData(EsyaDurumu.SahiplikDogrulandi)]
    public void EtkinOlmayanIlan_Eslesmez(EsyaDurumu durum) =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1), Ilan(EsyaTuru.Bulunan, 2, durum: durum), 3));

    [Fact]
    public void EslesmeBulunduDurumundakiIlan_YineEslesebilir() =>
        Assert.True(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1), Ilan(EsyaTuru.Bulunan, 2, durum: EsyaDurumu.EslesmeBulundu), 3));

    [Fact]
    public void YayindanKaldirilmisIlan_Eslesmez() =>
        Assert.False(EslestirmeKurali.EslesirMi(Ilan(EsyaTuru.Kayip, 1), Ilan(EsyaTuru.Bulunan, 2, kaldirildi: true), 3));
}

/// <summary>Durum akışı: Kayıp/Bulundu → Eşleşme Bulundu → Sahiplik Doğrulandı → Teslim Edildi; Süresi Doldu.</summary>
public class DurumMakinesiTestleri
{
    private static readonly DateTime Simdi = new(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(EsyaDurumu.Acik, EsyaDurumu.EslesmeBulundu)]
    [InlineData(EsyaDurumu.EslesmeBulundu, EsyaDurumu.SahiplikDogrulandi)]
    [InlineData(EsyaDurumu.SahiplikDogrulandi, EsyaDurumu.TeslimEdildi)]
    [InlineData(EsyaDurumu.Acik, EsyaDurumu.SuresiDoldu)]
    [InlineData(EsyaDurumu.EslesmeBulundu, EsyaDurumu.SuresiDoldu)]
    [InlineData(EsyaDurumu.EslesmeBulundu, EsyaDurumu.Acik)]          // tüm talepler reddedildi
    [InlineData(EsyaDurumu.SahiplikDogrulandi, EsyaDurumu.EslesmeBulundu)] // onay geri alındı
    [InlineData(EsyaDurumu.Acik, EsyaDurumu.Kapatildi)]              // ilan sahibi kapattı
    [InlineData(EsyaDurumu.EslesmeBulundu, EsyaDurumu.Kapatildi)]
    public void GecerliIlanGecisleri(EsyaDurumu once, EsyaDurumu sonra)
    {
        var e = new Esya { Durum = once };
        DurumMakinesi.GecisYap(e, sonra, Simdi);
        Assert.Equal(sonra, e.Durum);
    }

    [Theory]
    [InlineData(EsyaDurumu.Acik, EsyaDurumu.SahiplikDogrulandi)]   // eşleşme/talep olmadan doğrulama yok
    [InlineData(EsyaDurumu.Acik, EsyaDurumu.TeslimEdildi)]         // doğrulamasız teslim yok
    [InlineData(EsyaDurumu.EslesmeBulundu, EsyaDurumu.TeslimEdildi)]
    [InlineData(EsyaDurumu.SahiplikDogrulandi, EsyaDurumu.SuresiDoldu)] // teslim bekleyen ilanın süresi dolmaz
    [InlineData(EsyaDurumu.TeslimEdildi, EsyaDurumu.Acik)]
    [InlineData(EsyaDurumu.TeslimEdildi, EsyaDurumu.SuresiDoldu)]
    [InlineData(EsyaDurumu.SuresiDoldu, EsyaDurumu.Acik)]
    [InlineData(EsyaDurumu.SuresiDoldu, EsyaDurumu.EslesmeBulundu)]
    [InlineData(EsyaDurumu.SahiplikDogrulandi, EsyaDurumu.Kapatildi)] // teslim süreci atlanamaz
    [InlineData(EsyaDurumu.TeslimEdildi, EsyaDurumu.Kapatildi)]
    [InlineData(EsyaDurumu.Kapatildi, EsyaDurumu.Acik)]
    [InlineData(EsyaDurumu.Kapatildi, EsyaDurumu.EslesmeBulundu)]
    public void GecersizIlanGecisleri_HataFirlatir(EsyaDurumu once, EsyaDurumu sonra)
    {
        var e = new Esya { Durum = once };
        Assert.Throws<IsKuraliHatasi>(() => DurumMakinesi.GecisYap(e, sonra, Simdi));
        Assert.Equal(once, e.Durum);
    }

    [Fact]
    public void SonDurumaGecis_KapanisTarihiniYazar()
    {
        var e = new Esya { Durum = EsyaDurumu.SahiplikDogrulandi };
        DurumMakinesi.GecisYap(e, EsyaDurumu.TeslimEdildi, Simdi);
        Assert.Equal(Simdi, e.KapanisTarihi);
    }

    [Theory]
    [InlineData(EslesmeDurumu.Onerildi, EslesmeDurumu.TalepEdildi)]
    [InlineData(EslesmeDurumu.TalepEdildi, EslesmeDurumu.Onaylandi)]
    [InlineData(EslesmeDurumu.TalepEdildi, EslesmeDurumu.Reddedildi)]
    [InlineData(EslesmeDurumu.Onaylandi, EslesmeDurumu.TeslimEdildi)]
    [InlineData(EslesmeDurumu.Onaylandi, EslesmeDurumu.Iptal)]
    [InlineData(EslesmeDurumu.Onerildi, EslesmeDurumu.Iptal)]
    public void GecerliEslesmeGecisleri(EslesmeDurumu once, EslesmeDurumu sonra)
    {
        var e = new Eslesme { Durum = once };
        DurumMakinesi.GecisYap(e, sonra, Simdi);
        Assert.Equal(sonra, e.Durum);
    }

    [Theory]
    [InlineData(EslesmeDurumu.Onerildi, EslesmeDurumu.Onaylandi)]    // tarif (talep) olmadan onay yok
    [InlineData(EslesmeDurumu.Onerildi, EslesmeDurumu.TeslimEdildi)]
    [InlineData(EslesmeDurumu.TalepEdildi, EslesmeDurumu.TeslimEdildi)] // onaysız teslim yok
    [InlineData(EslesmeDurumu.Reddedildi, EslesmeDurumu.Onaylandi)]
    [InlineData(EslesmeDurumu.TeslimEdildi, EslesmeDurumu.Iptal)]
    [InlineData(EslesmeDurumu.Iptal, EslesmeDurumu.TalepEdildi)]
    public void GecersizEslesmeGecisleri_HataFirlatir(EslesmeDurumu once, EslesmeDurumu sonra) =>
        Assert.Throws<IsKuraliHatasi>(() => DurumMakinesi.GecisYap(new Eslesme { Durum = once }, sonra, Simdi));

    [Fact]
    public void EslesmeGecisleri_TarihleriYazar()
    {
        var e = new Eslesme { Durum = EslesmeDurumu.Onerildi };
        DurumMakinesi.GecisYap(e, EslesmeDurumu.TalepEdildi, Simdi);
        Assert.Equal(Simdi, e.TalepTarihi);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.Onaylandi, Simdi.AddHours(1));
        Assert.Equal(Simdi.AddHours(1), e.KararTarihi);
        DurumMakinesi.GecisYap(e, EslesmeDurumu.TeslimEdildi, Simdi.AddHours(2));
        Assert.Equal(Simdi.AddHours(2), e.KapanisTarihi);
    }

    [Fact]
    public void BeklenenDurum_EslesmelereGoreHesaplanir()
    {
        Assert.Equal(EsyaDurumu.Acik, DurumMakinesi.BeklenenDurum([]));
        Assert.Equal(EsyaDurumu.EslesmeBulundu, DurumMakinesi.BeklenenDurum([new Eslesme { Durum = EslesmeDurumu.Onerildi }]));
        Assert.Equal(EsyaDurumu.SahiplikDogrulandi, DurumMakinesi.BeklenenDurum(
            [new Eslesme { Durum = EslesmeDurumu.TalepEdildi }, new Eslesme { Durum = EslesmeDurumu.Onaylandi }]));
    }
}

public class YardimciKuralTestleri
{
    [Theory]
    [InlineData("990000122@ogr.selcuk.edu.tr", true)]
    [InlineData("Ad.Soyad@OGR.SELCUK.EDU.TR", true)]
    [InlineData("ogrenci@selcuk.edu.tr", false)]         // personel alan adı
    [InlineData("ogrenci@gmail.com", false)]
    [InlineData("ogrenci@sahte.ogr.selcuk.edu.tr", false)] // alt alan adı
    [InlineData("ogrenci@ogr.selcuk.edu.tr.kotu.com", false)]
    [InlineData("Ad <ogrenci@ogr.selcuk.edu.tr>", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OgrenciEpostasi(string? eposta, bool beklenen) =>
        Assert.Equal(beklenen, OgrenciEpostaKurali.GecerliMi(eposta, "ogr.selcuk.edu.tr"));

    [Theory]
    [InlineData("Beni 0532 123 45 67 numarasından arayın")]
    [InlineData("tel: +90 (532) 123-45-67")]
    [InlineData("05321234567")]
    [InlineData("0332.223.00.00")]
    public void TelefonNumarasi_Gizlenir(string metin)
    {
        var sonuc = TelefonMaskeleyici.Maskele(metin);
        Assert.Contains(TelefonMaskeleyici.Yerine, sonuc);
        Assert.DoesNotContain("123", sonuc.Replace(TelefonMaskeleyici.Yerine, ""));
    }

    [Theory]
    [InlineData("Öğrenci no 990000122 olan kart")] // 9 hane: öğrenci numarası, dokunulmaz
    [InlineData("Saat 14:30'da B blokta buluşalım")]
    [InlineData("3 adet anahtar, 1 tanesi kırmızı")]
    public void TelefonOlmayanSayilar_Korunur(string metin) =>
        Assert.Equal(metin, TelefonMaskeleyici.Maskele(metin));

    [Fact]
    public void HicbirIlanDtosu_GizliAyrintiTasimaz()
    {
        // Gizli ayırt edici bilgi hiçbir ilanda gösterilmez: yalnızca GizliAyrintiDto (bulan kişiye özel) ile
        // girdi DTO'ları (ilan verme / düzenleme; bulan kişinin kendi gizli ayrıntısını yazdığı/güncellediği) taşıyabilir.
        var izinliTurler = new[] { typeof(GizliAyrintiDto), typeof(EsyaOlusturDto), typeof(EsyaDuzenleDto) };
        var dtolar = typeof(EsyaDetayDto).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(EsyaDetayDto).Namespace && !izinliTurler.Contains(t));
        foreach (var t in dtolar)
        {
            var alanlar = t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name);
            Assert.DoesNotContain(alanlar, a => a.Contains("Gizli", StringComparison.OrdinalIgnoreCase));
        }
    }
}
