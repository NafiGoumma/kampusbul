using Microsoft.IdentityModel.JsonWebTokens;

namespace KampusBul.API.Altyapi;

public static class YetkiPolitikalari
{
    public const string Yonetici = "Yonetici";
}

public static class HizSiniri
{
    /// <summary>Kayıt / giriş / doğrulama / şifre sıfırlama: IP başına dakikada HizSiniri:KimlikDakikaBasina (varsayılan 30) istek.</summary>
    public const string Kimlik = "kimlik";

    /// <summary>Talep, teslim kodu girişi, mesaj: kullanıcı başına dakikada 30 istek.</summary>
    public const string Hassas = "hassas";

    public static string IpAnahtari(HttpContext ctx) =>
        "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor");

    public static string KullaniciAnahtari(HttpContext ctx) =>
        ctx.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value is { } id ? "k:" + id : IpAnahtari(ctx);
}
