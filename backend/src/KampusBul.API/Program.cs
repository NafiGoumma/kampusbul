using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using KampusBul.API.Altyapi;
using KampusBul.Business;
using KampusBul.DataAccess;
using KampusBul.Entity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var gelistirme = builder.Environment.IsDevelopment();
var baslangicLog = LoggerFactory.Create(l => l.AddConsole()).CreateLogger("Baslangic");

// Yanıtlarda sunucu yazılımını ("Server: Kestrel") açık etme (güvenlik taraması bulgusu).
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

// ---------------------------------------------------------------- Veri ve iş katmanı
var baglanti = config.GetConnectionString("Varsayilan");
if (string.IsNullOrWhiteSpace(baglanti))
    throw new InvalidOperationException("ConnectionStrings:Varsayilan tanımlı değil (ConnectionStrings__Varsayilan ortam değişkeni).");

builder.Services.AddDbContext<KampusBulDbContext>(o => o.UseSqlServer(baglanti));
builder.Services.AddKampusBulKimlik();
builder.Services.AddKampusBulIsKatmani(config);
builder.Services.AddKampusBulArkaPlanGorevleri();

// E-posta doğrulama token'ları yeniden başlatmada geçersiz olmasın diye veri koruma anahtarlarını kalıcı tut.
var anahtarKlasoru = config["VeriKoruma:Klasor"] ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "anahtarlar");
builder.Services.AddDataProtection()
    .SetApplicationName("KampusBul")
    .PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru));

// ---------------------------------------------------------------- Kimlik doğrulama (JWT) ve yetki
builder.Services.Configure<JwtAyarlari>(config.GetSection(JwtAyarlari.Bolum));
var jwt = config.GetSection(JwtAyarlari.Bolum).Get<JwtAyarlari>() ?? new JwtAyarlari();
var imzaAnahtari = jwt.ImzaAnahtari(gelistirme, baslangicLog);
builder.Services.AddSingleton(imzaAnahtari);
builder.Services.AddSingleton<JwtTokenUretici>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Yayinci,
            ValidateAudience = true,
            ValidAudience = jwt.Hedef,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = imzaAnahtari,
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        o.Events = new JwtBearerEvents
        {
            // Askıya alınan ya da silinen hesabın elindeki token, süresi dolmadan da geçersiz olur.
            OnTokenValidated = async ctx =>
            {
                var sub = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var durum = ctx.HttpContext.RequestServices.GetRequiredService<KampusBul.Business.Servisler.IHesapDurumu>();
                if (!int.TryParse(sub, out var id) || !await durum.EtkinMiAsync(id, ctx.HttpContext.RequestAborted))
                    ctx.Fail("Hesap etkin değil.");
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(YetkiPolitikalari.Yonetici, p => p.RequireAuthenticatedUser().RequireRole(Roller.Yonetici))
    // Varsayılan: her uç nokta oturum ister; açık uç noktalar [AllowAnonymous] ile işaretlenir.
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// ---------------------------------------------------------------- Hız sınırları (giriş denemesi sınırı dahil)
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/problem+json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            status = 429,
            title = "Çok fazla istek",
            detail = "Kısa sürede çok fazla istek gönderdiniz. Lütfen biraz bekleyip tekrar deneyin."
        }, ct);
    };
    // Kampüs ağında çok sayıda öğrenci aynı genel IP'yi (NAT) paylaşır; hesap bazında kaba kuvvet koruması
    // Identity kilidiyle (5 hatada 15 dk) sağlanır. IP sınırı bu yüzden ayarlanabilir ve varsayılanı 30/dk.
    var kimlikSiniri = Math.Max(1, config.GetValue("HizSiniri:KimlikDakikaBasina", 30));
    o.AddPolicy(HizSiniri.Kimlik, ctx => RateLimitPartition.GetFixedWindowLimiter(
        HizSiniri.IpAnahtari(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = kimlikSiniri, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy(HizSiniri.Hassas, ctx => RateLimitPartition.GetFixedWindowLimiter(
        HizSiniri.KullaniciAnahtari(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx => RateLimitPartition.GetFixedWindowLimiter(
        HizSiniri.KullaniciAnahtari(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) }));
});

// ---------------------------------------------------------------- MVC, hata yönetimi, CORS, OpenAPI
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<HataYoneticisi>();

var izinliKaynaklar = config.GetSection("Cors:IzinliKaynaklar").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (izinliKaynaklar.Length > 0)
        p.WithOrigins(izinliKaynaklar).AllowAnyHeader().WithMethods("GET", "POST", "PUT", "DELETE");
}));

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Varsayılan: yalnızca yerel (loopback) vekile güvenilir. API yalnızca bir ters vekil (nginx / Azure) üzerinden
    // erişilebiliyorsa TersVekil__Guven=true verilir; aksi hâlde istemci X-Forwarded-For ile IP sahteleyip
    // hız sınırını atlatabilirdi. ForwardLimit = 1: yalnızca vekilin eklediği son adres kullanılır.
    if (config.GetValue<bool>("TersVekil:Guven"))
    {
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    }
});

builder.Services.AddOpenApi(o =>
{
    o.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info = new OpenApiInfo
        {
            Title = "KampüsBul API",
            Version = "v1",
            Description = "Web Tabanlı Üniversite Kayıp Eşya Sistemi – Topluma Hizmet Uygulamaları öğrenci projesi. Resmî bir üniversite hizmeti değildir."
        };
        doc.Components ??= new OpenApiComponents();
        doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "POST /api/kimlik/giris yanıtındaki token"
        };
        doc.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] }];
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// ---------------------------------------------------------------- Ara katmanlar
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<GuvenlikBasliklariMiddleware>();

if (!gelistirme) app.UseHsts();
if (config.GetValue("Https:Yonlendir", true)) app.UseHttpsRedirection();

if (gelistirme || config.GetValue<bool>("Swagger:Etkin"))
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "KampüsBul API v1");
        o.DocumentTitle = "KampüsBul API";
    });
}

// Tek uygulama yayını (ör. Azure App Service): derlenmiş ön yüz wwwroot/ altına konduysa onu da sun.
var onYuzIndex = app.Environment.WebRootPath is { } kok ? Path.Combine(kok, "index.html") : null;
var onYuzVar = onYuzIndex is not null && File.Exists(onYuzIndex);
if (onYuzVar)
{
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = c =>
        {
            // Vite çıktısındaki dosya adları içerik özetli: uzun süre önbelleklenebilir.
            if (c.Context.Request.Path.StartsWithSegments("/assets"))
                c.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
    });
}

app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/saglik", () => Results.Ok(new { durum = "ayakta" })).AllowAnonymous().DisableRateLimiting();

if (onYuzVar)
{
    // React Router yolları (/ilanlar/5 vb.) index.html'e düşer; bilinmeyen /api yolları 404 kalır.
    app.MapFallback(async ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        ctx.Response.ContentType = "text/html; charset=utf-8";
        ctx.Response.Headers.CacheControl = "no-cache";
        await ctx.Response.SendFileAsync(onYuzIndex!);
    }).AllowAnonymous().DisableRateLimiting();
}

await BaslangicVerisi.UygulaAsync(app);
await app.RunAsync();

/// <summary>WebApplicationFactory ile entegrasyon testleri için.</summary>
public partial class Program;
