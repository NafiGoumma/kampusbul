using KampusBul.Business;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace KampusBul.API.Altyapi;

/// <summary>
/// İş katmanı hatalarını RFC 7807 ProblemDetails yanıtına çevirir. Beklenmeyen hatalarda
/// ayrıntı (yığın izi, SQL vb.) istemciye sızdırılmaz.
/// </summary>
public sealed class HataYoneticisi : IExceptionHandler
{
    private readonly IProblemDetailsService _problem;
    private readonly ILogger<HataYoneticisi> _log;

    public HataYoneticisi(IProblemDetailsService problem, ILogger<HataYoneticisi> log)
    {
        _problem = problem;
        _log = log;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception hata, CancellationToken ct)
    {
        var (durum, baslik, ayrinti) = hata switch
        {
            IsKuraliHatasi h => (h.Cakisma ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest, "İşlem yapılamadı", h.Message),
            BulunamadiHatasi h => (StatusCodes.Status404NotFound, "Bulunamadı", h.Message),
            YetkiHatasi h => (StatusCodes.Status403Forbidden, "Yetkisiz işlem", h.Message),
            KimlikHatasi h => (StatusCodes.Status401Unauthorized, h.Kilitli ? "Hesap geçici olarak kilitli" : "Giriş yapılamadı", h.Message),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Oturum gerekli", "Lütfen giriş yapın."),
            BadHttpRequestException h => (h.StatusCode, "Geçersiz istek", "İstek işlenemedi (boyut sınırı aşılmış olabilir)."),
            OperationCanceledException => (499, "İstek iptal edildi", "İstek iptal edildi."),
            _ => (StatusCodes.Status500InternalServerError, "Sunucu hatası", "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.")
        };

        if (durum >= 500) _log.LogError(hata, "İşlenmeyen hata: {Yol}", ctx.Request.Path);

        ctx.Response.StatusCode = durum;
        return await _problem.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = hata,
            ProblemDetails = new ProblemDetails { Status = durum, Title = baslik, Detail = ayrinti }
        });
    }
}

/// <summary>
/// Temel güvenlik başlıkları. API yanıtlarına en katı CSP; API ön yüzü de sunuyorsa (tek uygulama yayını)
/// ön yüz sayfalarına nginx yapılandırmasıyla aynı CSP uygulanır.
/// </summary>
public sealed class GuvenlikBasliklariMiddleware
{
    public const string ApiCsp = "default-src 'none'; img-src 'self'; frame-ancestors 'none'";
    // style-src'de 'unsafe-inline' yok: React ve Chart.js stilleri betikle (CSSOM) verir, bu CSP'den etkilenmez.
    // img-src'deki OpenStreetMap adresi harita karoları içindir (Harita.jsx); frontend/nginx.conf ile aynı tutulmalıdır.
    public const string OnYuzCsp =
        "default-src 'self'; img-src 'self' blob: data: https://tile.openstreetmap.org; style-src 'self'; script-src 'self'; " +
        "connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    // geolocation=(self): ilan formundaki "Bulunduğum konumu kullan" düğmesi için; yalnızca sitenin kendisi isteyebilir
    // ve tarayıcı yine de kullanıcıdan izin ister. Kamera ve mikrofon tamamen kapalıdır.
    public const string IzinPolitikasi = "camera=(), microphone=(), geolocation=(self)";

    private readonly RequestDelegate _sonraki;

    public GuvenlikBasliklariMiddleware(RequestDelegate sonraki) => _sonraki = sonraki;

    public Task InvokeAsync(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        h["Permissions-Policy"] = IzinPolitikasi;
        var yol = ctx.Request.Path;
        if (!yol.StartsWithSegments("/swagger"))
        {
            // Spectre türü yan kanal saldırılarına karşı sayfayı başka kökenlerden yalıt (güvenlik taraması bulgusu).
            h["Cross-Origin-Opener-Policy"] = "same-origin";
            h["Cross-Origin-Resource-Policy"] = "same-origin";
            h["Cross-Origin-Embedder-Policy"] = "require-corp";
        }
        if (yol.StartsWithSegments("/api") || yol.StartsWithSegments("/openapi") || yol.StartsWithSegments("/saglik"))
            h["Content-Security-Policy"] = ApiCsp;
        else if (!yol.StartsWithSegments("/swagger"))
            h["Content-Security-Policy"] = OnYuzCsp;
        return _sonraki(ctx);
    }
}
