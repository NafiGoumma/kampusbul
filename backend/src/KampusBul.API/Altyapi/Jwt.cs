using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using KampusBul.Entity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace KampusBul.API.Altyapi;

/// <summary>appsettings.json → "Jwt". "Anahtar" asla koda/appsettings'e yazılmaz: Jwt__Anahtar ortam değişkeni ya da user-secrets.</summary>
public class JwtAyarlari
{
    public const string Bolum = "Jwt";

    public string? Anahtar { get; set; }
    public string Yayinci { get; set; } = "KampusBul";
    public string Hedef { get; set; } = "KampusBul.Web";
    public int SureDakika { get; set; } = 120;

    /// <summary>
    /// İmzalama anahtarını döndürür. Anahtar en az 32 bayt olmalıdır. Yalnızca geliştirme ortamında,
    /// anahtar verilmemişse her açılışta rastgele geçici anahtar üretilir (oturumlar yeniden başlatmada düşer).
    /// </summary>
    public SymmetricSecurityKey ImzaAnahtari(bool gelistirme, ILogger? log = null)
    {
        if (string.IsNullOrWhiteSpace(Anahtar))
        {
            if (!gelistirme)
                throw new InvalidOperationException("Jwt:Anahtar tanımlı değil. Jwt__Anahtar ortam değişkenini (en az 32 karakter) ayarlayın.");
            log?.LogWarning("Jwt:Anahtar tanımlı değil; geliştirme için geçici rastgele anahtar üretildi.");
            Anahtar = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        }
        var bayt = Encoding.UTF8.GetBytes(Anahtar);
        if (bayt.Length < 32) throw new InvalidOperationException("Jwt:Anahtar en az 32 bayt olmalıdır.");
        return new SymmetricSecurityKey(bayt);
    }
}

public sealed class JwtTokenUretici
{
    private readonly JwtAyarlari _ayar;
    private readonly SymmetricSecurityKey _anahtar;
    private readonly TimeProvider _saat;

    public JwtTokenUretici(IOptions<JwtAyarlari> ayar, SymmetricSecurityKey anahtar, TimeProvider saat)
    {
        _ayar = ayar.Value;
        _anahtar = anahtar;
        _saat = saat;
    }

    public (string Token, DateTime Bitis) Uret(Kullanici k, IEnumerable<string> roller)
    {
        var simdi = _saat.GetUtcNow().UtcDateTime;
        var bitis = simdi.AddMinutes(_ayar.SureDakika);
        var talepler = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, k.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, k.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, k.AdSoyad),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        talepler.AddRange(roller.Select(r => new Claim("role", r)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(talepler),
            Issuer = _ayar.Yayinci,
            Audience = _ayar.Hedef,
            IssuedAt = simdi,
            NotBefore = simdi,
            Expires = bitis,
            SigningCredentials = new SigningCredentials(_anahtar, SecurityAlgorithms.HmacSha256)
        });
        return (token, bitis);
    }
}

public static class KullaniciUzantilari
{
    public static int KullaniciId(this ClaimsPrincipal u) =>
        int.TryParse(u.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new UnauthorizedAccessException();

    public static bool YoneticiMi(this ClaimsPrincipal u) => u.IsInRole(Roller.Yonetici);
}
