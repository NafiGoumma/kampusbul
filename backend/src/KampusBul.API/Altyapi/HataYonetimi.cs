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

/// <summary>Temel güvenlik başlıkları (API yanıtları için).</summary>
public sealed class GuvenlikBasliklariMiddleware
{
    private readonly RequestDelegate _sonraki;

    public GuvenlikBasliklariMiddleware(RequestDelegate sonraki) => _sonraki = sonraki;

    public Task InvokeAsync(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        if (!ctx.Request.Path.StartsWithSegments("/swagger"))
            h["Content-Security-Policy"] = "default-src 'none'; img-src 'self'; frame-ancestors 'none'";
        return _sonraki(ctx);
    }
}
