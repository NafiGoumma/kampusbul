using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using KampusBul.API.Altyapi;
using KampusBul.Business.Altyapi;
using KampusBul.Business.ArkaPlan;
using KampusBul.DataAccess;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace KampusBul.Tests;

/// <summary>Gerçek API ardışık düzeni (JWT, roller, hız sınırı, hata eşleme) – bellek içi SQLite ile.</summary>
public sealed class KampusBulApiFabrikasi : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _baglanti = new("DataSource=:memory:");
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "kampusbul-api-" + Guid.NewGuid().ToString("N"));
    public SahteEpostaGonderici Eposta { get; } = new();

    public KampusBulApiFabrikasi() => _baglanti.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.UseSetting("ConnectionStrings:Varsayilan", "Server=kullanilmiyor");
        builder.UseSetting("Jwt:Anahtar", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("Veritabani:OtomatikMigration", "false");
        builder.UseSetting("Https:Yonlendir", "false");
        builder.UseSetting("TersVekil:Guven", "true"); // testler istemci IP'sini X-Forwarded-For ile taklit eder
        builder.UseSetting("HizSiniri:KimlikDakikaBasina", "10");
        builder.UseSetting("Depolama:Klasor", Path.Combine(_klasor, "yuklemeler"));
        builder.UseSetting("VeriKoruma:Klasor", Path.Combine(_klasor, "anahtarlar"));

        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<DbContextOptions<KampusBulDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<KampusBulDbContext>>();
            s.AddDbContext<KampusBulDbContext>(o => o.UseSqlite(_baglanti));

            foreach (var d in s.Where(d => d.ImplementationType == typeof(SuresiDolanIlanGorevi) || d.ImplementationType == typeof(EpostaGonderimGorevi)).ToList())
                s.Remove(d);
            s.RemoveAll<IEpostaGonderici>();
            s.AddSingleton<IEpostaGonderici>(Eposta);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KampusBulDbContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _baglanti.Dispose();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}

/// <summary>Ters vekil arkasında olmayan (doğrudan erişilen) API.</summary>
public sealed class VekilsizApiFabrikasi : WebApplicationFactory<Program>
{
    private readonly KampusBulApiFabrikasi _ic = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        typeof(KampusBulApiFabrikasi).GetMethod(nameof(ConfigureWebHost), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(_ic, [builder]);
        builder.UseSetting("TersVekil:Guven", "false");
        // TestServer uzak IP'yi boş bırakır; gerçek Kestrel gibi doğrudan bağlanan bir istemci IP'si ata.
        builder.ConfigureTestServices(s => s.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, UzakIpFiltresi>());
    }

    private sealed class UzakIpFiltresi : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> sonraki) => app =>
        {
            app.Use(devam => ctx =>
            {
                ctx.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.7");
                return devam(ctx);
            });
            sonraki(app);
        };
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KampusBulDbContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _ic.Dispose();
    }
}

public class VekilGuvenligiTestleri : IClassFixture<VekilsizApiFabrikasi>
{
    private readonly VekilsizApiFabrikasi _f;
    public VekilGuvenligiTestleri(VekilsizApiFabrikasi f) => _f = f;

    [Fact]
    public async Task SahteXForwardedFor_HizSiniriniAtlatamaz()
    {
        var c = _f.CreateClient();
        var kodlar = new List<HttpStatusCode>();
        for (var i = 0; i < 12; i++)
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, "/api/kimlik/giris")
            {
                Content = JsonContent.Create(new { eposta = "yok@ogr.selcuk.edu.tr", sifre = "Yanlis1234" })
            };
            istek.Headers.Add("X-Forwarded-For", $"203.0.113.{i}"); // her istekte farklı sahte IP
            kodlar.Add((await c.SendAsync(istek)).StatusCode);
        }
        Assert.Contains(HttpStatusCode.TooManyRequests, kodlar);
    }
}

public class ApiTestleri : IClassFixture<KampusBulApiFabrikasi>
{
    private readonly KampusBulApiFabrikasi _f;
    public ApiTestleri(KampusBulApiFabrikasi f) => _f = f;

    private HttpClient Istemci(string? ip = null)
    {
        var c = _f.CreateClient();
        // Hız sınırı IP'ye göre bölümlenir; testler birbirini etkilemesin diye farklı IP gibi davran.
        if (ip is not null) c.DefaultRequestHeaders.Add("X-Forwarded-For", ip);
        return c;
    }

    private async Task<string> KayitOlVeGirAsync(HttpClient c, string kullanici, string no)
    {
        var eposta = $"{kullanici}@ogr.selcuk.edu.tr";
        var kayit = await c.PostAsJsonAsync("/api/kimlik/kayit", new
        {
            ogrenciNo = no, ad = "Api", soyad = "Testi", eposta, sifre = "Guclu1234", kvkkOnay = true
        });
        Assert.Equal(HttpStatusCode.OK, kayit.StatusCode);

        string govde;
        lock (_f.Eposta.Gonderilenler) govde = _f.Eposta.Gonderilenler.Last(g => g.Alici == eposta).Govde;
        var m = Regex.Match(govde, @"kullanici=(\d+)&amp;kod=([A-Za-z0-9_\-]+)");
        var dogrula = await c.PostAsJsonAsync("/api/kimlik/eposta-dogrula", new { kullaniciId = int.Parse(m.Groups[1].Value), kod = m.Groups[2].Value });
        Assert.Equal(HttpStatusCode.OK, dogrula.StatusCode);

        var giris = await c.PostAsJsonAsync("/api/kimlik/giris", new { eposta, sifre = "Guclu1234" });
        Assert.Equal(HttpStatusCode.OK, giris.StatusCode);
        var json = JsonDocument.Parse(await giris.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task OturumsuzIstek_401_SaglikVeSozluk_Acik()
    {
        var c = Istemci("10.0.0.1");
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/esyalar")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/yonetici/istatistikler")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/saglik")).StatusCode);
        var kategoriler = await c.GetFromJsonAsync<JsonElement>("/api/kategoriler");
        Assert.True(kategoriler.GetArrayLength() >= 10);
    }

    [Fact]
    public async Task KayitDogrulamaGiris_VeOgrenciYoneticiPanelineGiremez()
    {
        var c = Istemci("10.0.0.2");
        var token = await KayitOlVeGirAsync(c, "api.test1", "990100001");
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var ben = await c.GetFromJsonAsync<JsonElement>("/api/kimlik/ben");
        Assert.Equal("990100001", ben.GetProperty("ogrenciNo").GetString());
        Assert.Contains("Ogrenci", ben.GetProperty("roller").EnumerateArray().Select(r => r.GetString()));

        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/yonetici/istatistikler")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/esyalar")).StatusCode);
    }

    [Fact]
    public async Task FotografsizBulunanIlan_TurkceHataIleReddedilir_KayipIlanKabulEdilir()
    {
        var c = Istemci("10.0.0.3");
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await KayitOlVeGirAsync(c, "api.test2", "990100002"));
        var bugun = KampusBul.Business.Kurallar.TurkiyeSaati.Bugun(TimeProvider.System).ToString("yyyy-MM-dd");

        MultipartFormDataContent Form(string tur) => new()
        {
            { new StringContent(tur), "Tur" },
            { new StringContent("Gri sırt çantası"), "Baslik" },
            { new StringContent("Çalışma salonunda masanın altında kaldı."), "Aciklama" },
            { new StringContent("8"), "KategoriId" },
            { new StringContent("6"), "KonumId" },
            { new StringContent(bugun), "OlayTarihi" },
            { new StringContent("Fermuarında kırmızı ip var"), "GizliAyrinti" }
        };

        var red = await c.PostAsync("/api/esyalar", Form("Bulunan"));
        Assert.Equal(HttpStatusCode.BadRequest, red.StatusCode);
        Assert.Contains("fotoğraf", (await red.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());

        var form = Form("Bulunan");
        var foto = new ByteArrayContent(TestFotografUretici.Jpeg());
        foto.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(foto, "fotograflar", "telefon-fotografi.jpg");
        var ok = await c.PostAsync("/api/esyalar", form);
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        var ilan = await ok.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(ilan.TryGetProperty("gizliAyrinti", out _));

        var fotoId = ilan.GetProperty("fotografIdleri")[0].GetInt32();
        var resim = await c.GetAsync($"/api/esyalar/{ilan.GetProperty("id").GetInt32()}/fotograflar/{fotoId}");
        Assert.Equal("image/jpeg", resim.Content.Headers.ContentType!.MediaType);
        var bayt = await resim.Content.ReadAsByteArrayAsync();
        Assert.DoesNotContain("Exif", System.Text.Encoding.ASCII.GetString(bayt));
    }

    [Fact]
    public async Task GirisDenemeleri_HizSinirinaTakilir()
    {
        var c = Istemci("10.0.0.99");
        var kodlar = new List<HttpStatusCode>();
        for (var i = 0; i < 12; i++)
            kodlar.Add((await c.PostAsJsonAsync("/api/kimlik/giris", new { eposta = "yok@ogr.selcuk.edu.tr", sifre = "Yanlis1234" })).StatusCode);

        Assert.All(kodlar.Take(10), k => Assert.Equal(HttpStatusCode.Unauthorized, k));
        Assert.Equal(HttpStatusCode.TooManyRequests, kodlar[10]);
    }

    [Fact]
    public async Task AskiyaAlinanVeSilinenHesabinTokeni_HemenGecersizOlur()
    {
        var c = Istemci("10.0.0.7");
        var token = await KayitOlVeGirAsync(c, "api.aski", "990100007");
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/kimlik/ben")).StatusCode);

        int yoneticiId;
        using (var scope = _f.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<KampusBul.Entity.Kullanici>>();
            var y = new KampusBul.Entity.Kullanici
            {
                UserName = "api.yonetici@ornek.invalid", Email = "api.yonetici@ornek.invalid", EmailConfirmed = true,
                OgrenciNo = "990100099", Ad = "Api", Soyad = "Yönetici", KvkkMetinSurumu = "1.0"
            };
            Assert.True((await um.CreateAsync(y, "Guclu1234")).Succeeded);
            await um.AddToRoleAsync(y, KampusBul.Entity.Roller.Yonetici);
            yoneticiId = y.Id;
            await scope.ServiceProvider.GetRequiredService<KampusBul.Business.Servisler.IHesapServisi>()
                .AskiyaAlAsync(yoneticiId, "990100007", "Test amaçlı askı");
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/kimlik/ben")).StatusCode);

        using (var scope = _f.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<KampusBul.Business.Servisler.IHesapServisi>()
                .AskidanCikarAsync(yoneticiId, "990100007");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/kimlik/ben")).StatusCode);

        var sil = await c.PostAsJsonAsync("/api/kimlik/hesabimi-sil", new { sifre = "Guclu1234" });
        Assert.Equal(HttpStatusCode.OK, sil.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/kimlik/ben")).StatusCode);
    }

    [Fact]
    public async Task GuvenlikBasliklari_Eklenir()
    {
        var y = await Istemci("10.0.0.5").GetAsync("/saglik");
        Assert.Equal("nosniff", y.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", y.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("same-origin", y.Headers.GetValues("Cross-Origin-Opener-Policy").Single());
        Assert.Equal("same-origin", y.Headers.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Equal("require-corp", y.Headers.GetValues("Cross-Origin-Embedder-Policy").Single());
        Assert.Equal(GuvenlikBasliklariMiddleware.IzinPolitikasi, y.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public void OnYuzCsp_HaritaKarolarinaVeKonumDugmesineIzinVerir()
    {
        // Harita.jsx karoları bu adresten yükler; izin verilmezse harita yayında (Docker/Azure) boş görünür.
        Assert.Contains("https://tile.openstreetmap.org", GuvenlikBasliklariMiddleware.OnYuzCsp);
        // "Bulunduğum konumu kullan" düğmesi: geolocation=() olursa tarayıcı konum servisini tamamen kapatır.
        Assert.Contains("geolocation=(self)", GuvenlikBasliklariMiddleware.IzinPolitikasi);
        Assert.Contains("camera=()", GuvenlikBasliklariMiddleware.IzinPolitikasi);
    }

    [Fact]
    public void NginxBasliklari_ApiIleAyni()
    {
        // Docker yayınında başlıkları nginx, tek uygulama (Azure) yayınında API verir: ikisi ayrışmamalı.
        var dizin = new DirectoryInfo(AppContext.BaseDirectory);
        while (dizin is not null && !File.Exists(Path.Combine(dizin.FullName, "frontend", "nginx.conf")))
            dizin = dizin.Parent;
        Assert.NotNull(dizin);
        var nginx = File.ReadAllText(Path.Combine(dizin!.FullName, "frontend", "nginx.conf"));

        Assert.Contains($"add_header Content-Security-Policy \"{GuvenlikBasliklariMiddleware.OnYuzCsp}\"", nginx);
        Assert.Contains($"add_header Permissions-Policy \"{GuvenlikBasliklariMiddleware.IzinPolitikasi}\"", nginx);
    }

    [Fact]
    public void OnYuzCsp_SatirIciBetikVeStileIzinVermez()
    {
        Assert.DoesNotContain("unsafe-inline", GuvenlikBasliklariMiddleware.OnYuzCsp);
        Assert.DoesNotContain("unsafe-eval", GuvenlikBasliklariMiddleware.OnYuzCsp);
        Assert.Contains("frame-ancestors 'none'", GuvenlikBasliklariMiddleware.OnYuzCsp);
    }
}
