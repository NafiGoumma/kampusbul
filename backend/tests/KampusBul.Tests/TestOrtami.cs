using KampusBul.Business;
using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.DataAccess;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace KampusBul.Tests;

/// <summary>
/// Gerçek servis kayıtlarıyla (AddKampusBulIsKatmani + AddKampusBulKimlik) ama
/// bellek içi SQLite, sahte saat ve sahte e-posta göndericiyle çalışan test ortamı.
/// Yalnızca uydurma test verisi kullanılır.
/// </summary>
public sealed class TestOrtami : IAsyncDisposable
{
    public const string Alan = "ogr.selcuk.edu.tr";

    private readonly SqliteConnection _baglanti;
    private readonly string _klasor;
    private int _sayac;

    public ServiceProvider Saglayici { get; }
    public FakeTimeProvider Saat { get; }
    public SahteEpostaGonderici Eposta { get; }

    private TestOrtami(SqliteConnection baglanti, string klasor, ServiceProvider saglayici, FakeTimeProvider saat, SahteEpostaGonderici eposta)
    {
        _baglanti = baglanti;
        _klasor = klasor;
        Saglayici = saglayici;
        Saat = saat;
        Eposta = eposta;
    }

    public static async Task<TestOrtami> OlusturAsync(Dictionary<string, string?>? ekAyarlar = null)
    {
        var baglanti = new SqliteConnection("DataSource=:memory:");
        await baglanti.OpenAsync();
        var klasor = Path.Combine(Path.GetTempPath(), "kampusbul-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(klasor);

        var ayarlar = new Dictionary<string, string?>
        {
            ["Depolama:Klasor"] = klasor,
            ["Uygulama:IzinliEpostaAlanAdi"] = Alan,
            ["Uygulama:OnYuzAdresi"] = "https://test.local",
            ["Eposta:Etkin"] = "false"
        };
        foreach (var (k, v) in ekAyarlar ?? []) ayarlar[k] = v;
        var config = new ConfigurationBuilder().AddInMemoryCollection(ayarlar).Build();

        // 2026-11-19 10:00 UTC (Türkiye: 13:00)
        var saat = new FakeTimeProvider(new DateTimeOffset(2026, 11, 19, 10, 0, 0, TimeSpan.Zero));
        var eposta = new SahteEpostaGonderici();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new SahteOrtam(klasor));
        services.AddSingleton<TimeProvider>(saat);
        services.AddDbContext<KampusBulDbContext>(o => o.UseSqlite(baglanti));
        services.AddKampusBulKimlik();
        services.AddKampusBulIsKatmani(config);
        services.AddSingleton<IEpostaGonderici>(eposta);

        var saglayici = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var gercek = new TestOrtami(baglanti, klasor, saglayici, saat, eposta);

        await using var scope = saglayici.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<KampusBulDbContext>().Database.EnsureCreatedAsync();
        return gercek;
    }

    /// <summary>Her işlem için yeni bir kapsam (HTTP isteği gibi).</summary>
    public async Task<T> CalistirAsync<T>(Func<IServiceProvider, Task<T>> islem)
    {
        await using var scope = Saglayici.CreateAsyncScope();
        return await islem(scope.ServiceProvider);
    }

    public async Task CalistirAsync(Func<IServiceProvider, Task> islem)
    {
        await using var scope = Saglayici.CreateAsyncScope();
        await islem(scope.ServiceProvider);
    }

    public Task<T> DbAsync<T>(Func<KampusBulDbContext, Task<T>> sorgu) =>
        CalistirAsync(sp => sorgu(sp.GetRequiredService<KampusBulDbContext>()));

    public async Task<int> KullaniciEkleAsync(bool yonetici = false)
    {
        var n = Interlocked.Increment(ref _sayac);
        return await CalistirAsync(async sp =>
        {
            var um = sp.GetRequiredService<UserManager<Kullanici>>();
            var k = new Kullanici
            {
                UserName = $"test.ogrenci{n}@{Alan}",
                Email = $"test.ogrenci{n}@{Alan}",
                EmailConfirmed = true,
                OgrenciNo = $"99000000{n}",
                Ad = "Test",
                Soyad = $"Öğrenci{n}",
                KayitTarihi = Saat.GetUtcNow().UtcDateTime,
                KvkkOnayTarihi = Saat.GetUtcNow().UtcDateTime,
                KvkkMetinSurumu = "1.0"
            };
            var r = await um.CreateAsync(k, "Test1234");
            Assert.True(r.Succeeded, string.Join(",", r.Errors.Select(e => e.Code)));
            await um.AddToRoleAsync(k, yonetici ? Roller.Yonetici : Roller.Ogrenci);
            return k.Id;
        });
    }

    public DateOnly Bugun => Business.Kurallar.TurkiyeSaati.Bugun(Saat);

    public async Task<EsyaDetayDto> IlanVerAsync(int kullaniciId, EsyaTuru tur, int kategoriId = 1, int konumId = 1,
        int gunOnce = 0, string? gizli = "Arkasında mavi bir çıkartma var", int fotografSayisi = -1,
        string? renk = null, string? marka = null, double? enlem = null, double? boylam = null)
    {
        var dto = new EsyaOlusturDto
        {
            Tur = tur,
            Baslik = tur == EsyaTuru.Kayip ? "Siyah cüzdan kayboldu" : "Siyah cüzdan buldum",
            Aciklama = "Kantinin yanındaki masada, öğle saatlerinde.",
            KategoriId = kategoriId,
            KonumId = konumId,
            OlayTarihi = Bugun.AddDays(-gunOnce),
            GizliAyrinti = tur == EsyaTuru.Bulunan ? gizli : null,
            Enlem = enlem,
            Boylam = boylam,
            Renk = renk,
            Marka = marka
        };
        var adet = fotografSayisi >= 0 ? fotografSayisi : (tur == EsyaTuru.Bulunan ? 1 : 0);
        var dosyalar = Enumerable.Range(0, adet).Select(_ => TestFotografi()).ToList();
        return await CalistirAsync(sp => sp.GetRequiredService<IEsyaServisi>().OlusturAsync(kullaniciId, dto, dosyalar));
    }

    public static YuklenenDosya TestFotografi(bool gpsIle = true) =>
        TestFotografUretici.Dosya(TestFotografUretici.Jpeg(exifIle: gpsIle));

    public async ValueTask DisposeAsync()
    {
        await Saglayici.DisposeAsync();
        await _baglanti.DisposeAsync();
        try { Directory.Delete(_klasor, recursive: true); } catch (IOException) { }
    }

    private sealed class SahteOrtam(string kok) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "KampusBul.Tests";
        public string ContentRootPath { get; set; } = kok;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

public sealed class SahteEpostaGonderici : IEpostaGonderici
{
    public List<(string Alici, string Konu, string Govde)> Gonderilenler { get; } = [];

    public Task GonderAsync(string alici, string konu, string htmlGovde, CancellationToken ct = default)
    {
        lock (Gonderilenler) Gonderilenler.Add((alici, konu, htmlGovde));
        return Task.CompletedTask;
    }
}
