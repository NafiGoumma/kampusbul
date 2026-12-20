using KampusBul.Business;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.Entity.Enumlar;
using Microsoft.Extensions.DependencyInjection;

namespace KampusBul.Tests;

/// <summary>İlan sahibinin ilanını düzenlemesi: yazım hatası / eksik bilgi düzeltme (tür/kategori/konum/tarih sabit kalır).</summary>
public class IlanDuzenlemeTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private Task<T> Esya<T>(Func<IEsyaServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<IEsyaServisi>()));

    private static EsyaDuzenleDto Dto(string baslik = "Güncellenmiş başlık", string aciklama = "Güncellenmiş açıklama, en az on karakter.",
        string? renk = null, string? marka = null, string? gizli = "Yeni gizli ayrıntı, iç cepte bir not var", double? enlem = null, double? boylam = null) =>
        new() { Baslik = baslik, Aciklama = aciklama, Renk = renk, Marka = marka, GizliAyrinti = gizli, Enlem = enlem, Boylam = boylam };

    [Fact]
    public async Task Sahibi_BaslikAciklamaRenkMarka_Duzenler_TelefonMaskelenir()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip);

        var guncel = await Esya(s => s.DuzenleAsync(sahip, ilan.Id,
            Dto(baslik: "Yeni başlık", aciklama: "Ara 0555 123 45 67, teşekkürler.", renk: "Kırmızı", marka: "Casio", gizli: null)));

        Assert.Equal("Yeni başlık", guncel.Baslik);
        Assert.DoesNotContain("123 45 67", guncel.Aciklama);
        Assert.Equal("Kırmızı", guncel.Renk);
        Assert.Equal("Casio", guncel.Marka);
    }

    [Fact]
    public async Task BulunanEsyada_GizliAyrintiGuncellenir_BaskasiGoremez()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var baskasi = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, gizli: "Eski ayrıntı");

        await Esya(s => s.DuzenleAsync(bulan, ilan.Id, Dto(gizli: "Yeni ayrıntı, iç cepte bir not var")));

        var gizli = await Esya(s => s.GizliAyrintiAsync(bulan, ilan.Id));
        Assert.Equal("Yeni ayrıntı, iç cepte bir not var", gizli.GizliAyrinti);
        await Assert.ThrowsAsync<BulunamadiHatasi>(() => Esya(s => s.GizliAyrintiAsync(baskasi, ilan.Id)));
    }

    [Fact]
    public async Task BulunanEsyada_GizliAyrintiBosBirakilamaz()
    {
        var bulan = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);

        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.DuzenleAsync(bulan, ilan.Id, Dto(gizli: "  "))));
    }

    [Fact]
    public async Task BaskasininIlani_Duzenlenemez()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var baskasi = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip);

        await Assert.ThrowsAsync<YetkiHatasi>(() => Esya(s => s.DuzenleAsync(baskasi, ilan.Id, Dto())));
    }

    [Fact]
    public async Task SahiplikDogrulandiktanSonra_Duzenlenemez()
    {
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulan = await _o.KullaniciEkleAsync();
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan);

        var eslesme = await _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().TalepOlusturAsync(kaybeden,
            new SahiplikTalebiDto { BulunanEsyaId = bulunan.Id, Aciklama = "Arkasında mavi bir çıkartma var" }));
        // Düzenleme hâlâ serbest: talep aşamasında (Eşleşme Bulundu) ilan kilitlenmez.
        await Esya(s => s.DuzenleAsync(bulan, bulunan.Id, Dto()));

        await _o.CalistirAsync(sp => sp.GetRequiredService<ISahiplikServisi>().OnaylaAsync(bulan, eslesme.Id));

        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.DuzenleAsync(bulan, bulunan.Id, Dto())));
    }

    [Fact]
    public async Task HaritaKonumu_TekBasinaGonderilirseKaydedilmez_IkisiBirdenGonderilirseKaydedilir()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip);

        var tekBasina = await Esya(s => s.DuzenleAsync(sahip, ilan.Id, Dto(enlem: 37.998, boylam: null)));
        Assert.Null(tekBasina.Enlem);
        Assert.Null(tekBasina.Boylam);

        var ikisiBirden = await Esya(s => s.DuzenleAsync(sahip, ilan.Id, Dto(enlem: 37.998, boylam: 32.5)));
        Assert.Equal(37.998, ikisiBirden.Enlem);
        Assert.Equal(32.5, ikisiBirden.Boylam);
    }

    [Fact]
    public async Task YayindanKaldirilmisIlan_Duzenlenemez()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var yonetici = await _o.KullaniciEkleAsync(yonetici: true);
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip);
        await _o.CalistirAsync(sp => sp.GetRequiredService<IYoneticiServisi>().KaldirAsync(yonetici, ilan.Id, "Uygunsuz içerik"));

        await Assert.ThrowsAsync<IsKuraliHatasi>(() => Esya(s => s.DuzenleAsync(sahip, ilan.Id, Dto())));
    }
}
