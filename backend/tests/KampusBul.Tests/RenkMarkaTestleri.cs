using System.ComponentModel.DataAnnotations;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity.Enumlar;
using Microsoft.Extensions.DependencyInjection;

namespace KampusBul.Tests;

/// <summary>İlanlardaki isteğe bağlı "Renk" ve "Marka/model" alanları.</summary>
public class RenkMarkaTestleri : IAsyncLifetime
{
    private TestOrtami _o = null!;
    public async Task InitializeAsync() => _o = await TestOrtami.OlusturAsync();
    public async Task DisposeAsync() => await _o.DisposeAsync();

    private Task<T> Esya<T>(Func<IEsyaServisi, Task<T>> f) => _o.CalistirAsync(sp => f(sp.GetRequiredService<IEsyaServisi>()));

    [Fact]
    public async Task RenkVeMarka_IlandaGorunur_BosluklarKirpilir()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var baskasi = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip, renk: "  Siyah ", marka: " Casio  ");

        var detay = await Esya(s => s.DetayAsync(baskasi, ilan.Id, false));
        Assert.Equal("Siyah", detay.Renk);
        Assert.Equal("Casio", detay.Marka);
    }

    [Fact]
    public async Task BosBirakilanRenkVeMarka_NullKaydedilir()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip, renk: "   ", marka: "");

        Assert.Null(ilan.Renk);
        Assert.Null(ilan.Marka);
    }

    [Fact]
    public async Task MarkayaYazilanTelefonNumarasi_Gizlenir()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip, marka: "Ara 0555 123 45 67");

        Assert.DoesNotContain("123 45 67", ilan.Marka);
    }

    [Fact]
    public async Task AnahtarKelimeAramasi_RenkVeMarkadaDaArar()
    {
        var sahip = await _o.KullaniciEkleAsync();
        var arayan = await _o.KullaniciEkleAsync();
        var ilan = await _o.IlanVerAsync(sahip, EsyaTuru.Kayip, renk: "Turuncu", marka: "Zebrano");
        await _o.IlanVerAsync(sahip, EsyaTuru.Kayip);

        var renkle = await Esya(s => s.AraAsync(arayan, new EsyaAramaKriteri { AnahtarKelime = "Turuncu" }));
        var markayla = await Esya(s => s.AraAsync(arayan, new EsyaAramaKriteri { AnahtarKelime = "Zebrano" }));

        Assert.Equal(ilan.Id, Assert.Single(renkle.Ogeler).Id);
        Assert.Equal(ilan.Id, Assert.Single(markayla.Ogeler).Id);
    }

    [Fact]
    public async Task RenkVeMarka_EslestirmeKuraliniDegistirmez()
    {
        // Rehber: eşleştirme yalnızca kategori + konum + ±3 gün; renk/marka farklı olsa da öneri oluşur.
        var kaybeden = await _o.KullaniciEkleAsync();
        var bulan = await _o.KullaniciEkleAsync();
        await _o.IlanVerAsync(kaybeden, EsyaTuru.Kayip, renk: "Siyah", marka: "A");
        var bulunan = await _o.IlanVerAsync(bulan, EsyaTuru.Bulunan, renk: "Kahverengi", marka: "B");

        Assert.Equal(EsyaDurumu.EslesmeBulundu, (await Esya(s => s.DetayAsync(bulan, bulunan.Id, false))).Durum);
    }

    [Theory]
    [InlineData(31, 0, "Renk")]
    [InlineData(0, 51, "Marka")]
    public void UzunRenkVeMarka_DogrulamadanGecmez(int renkUzunlugu, int markaUzunlugu, string alan)
    {
        var dto = new EsyaOlusturDto
        {
            Tur = EsyaTuru.Kayip, Baslik = "Saat", Aciklama = "Kantinde unutulan saat.", KategoriId = 1, KonumId = 1,
            OlayTarihi = new DateOnly(2026, 11, 1),
            Renk = renkUzunlugu > 0 ? new string('a', renkUzunlugu) : null,
            Marka = markaUzunlugu > 0 ? new string('b', markaUzunlugu) : null
        };
        var sonuclar = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), sonuclar, true));
        Assert.Contains(sonuclar, s => s.MemberNames.Contains(alan));
    }
}
