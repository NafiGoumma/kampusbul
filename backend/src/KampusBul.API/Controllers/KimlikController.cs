using KampusBul.API.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KampusBul.API.Controllers;

public record GirisYanitiDto(string Token, DateTime SonGecerlilik, KullaniciDto Kullanici);
public record MesajYanitiDto(string Mesaj);

/// <summary>Üyelik, e-posta doğrulama ve giriş. Tüm uç noktalar IP başına hız sınırlıdır.</summary>
[ApiController]
[Route("api/kimlik")]
[EnableRateLimiting(HizSiniri.Kimlik)]
public class KimlikController : ControllerBase
{
    private readonly IKimlikServisi _kimlik;
    private readonly JwtTokenUretici _token;

    public KimlikController(IKimlikServisi kimlik, JwtTokenUretici token)
    {
        _kimlik = kimlik;
        _token = token;
    }

    /// <summary>Yalnızca @ogr.selcuk.edu.tr e-postasıyla kayıt; KVKK açık onayı zorunlu. Doğrulama e-postası gönderilir.</summary>
    [HttpPost("kayit")]
    [AllowAnonymous]
    public async Task<ActionResult<MesajYanitiDto>> Kayit(KayitDto dto, CancellationToken ct)
    {
        await _kimlik.KayitAsync(dto, ct);
        return Ok(new MesajYanitiDto("Kayıt alındı. Hesabınızı etkinleştirmek için öğrenci e-postanıza gönderilen bağlantıya tıklayın."));
    }

    [HttpPost("eposta-dogrula")]
    [AllowAnonymous]
    public async Task<ActionResult<MesajYanitiDto>> EpostaDogrula(EpostaDogrulaDto dto, CancellationToken ct)
    {
        await _kimlik.EpostaDogrulaAsync(dto, ct);
        return Ok(new MesajYanitiDto("E-posta adresiniz doğrulandı. Artık giriş yapabilirsiniz."));
    }

    [HttpPost("dogrulama-tekrar")]
    [AllowAnonymous]
    public async Task<ActionResult<MesajYanitiDto>> DogrulamaTekrar(DogrulamaTekrarDto dto, CancellationToken ct)
    {
        await _kimlik.DogrulamaTekrarGonderAsync(dto.Eposta, ct);
        return Ok(new MesajYanitiDto("Hesap varsa ve henüz doğrulanmadıysa yeni bir doğrulama e-postası gönderildi."));
    }

    /// <summary>"Şifremi unuttum": hesap varsa sıfırlama bağlantısı gönderilir (yanıt her durumda aynıdır).</summary>
    [HttpPost("sifre-sifirlama-iste")]
    [AllowAnonymous]
    public async Task<ActionResult<MesajYanitiDto>> SifreSifirlamaIste(SifreSifirlamaIsteDto dto, CancellationToken ct)
    {
        await _kimlik.SifreSifirlamaIsteAsync(dto.Eposta, ct);
        return Ok(new MesajYanitiDto("Bu e-postayla doğrulanmış bir hesap varsa şifre sıfırlama bağlantısı gönderildi."));
    }

    [HttpPost("sifre-sifirla")]
    [AllowAnonymous]
    public async Task<ActionResult<MesajYanitiDto>> SifreSifirla(SifreSifirlaDto dto, CancellationToken ct)
    {
        await _kimlik.SifreSifirlaAsync(dto, ct);
        return Ok(new MesajYanitiDto("Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz."));
    }

    /// <summary>JWT döner. 5 hatalı denemede hesap 15 dakika kilitlenir.</summary>
    [HttpPost("giris")]
    [AllowAnonymous]
    public async Task<ActionResult<GirisYanitiDto>> Giris(GirisDto dto, CancellationToken ct)
    {
        var sonuc = await _kimlik.GirisAsync(dto, ct);
        var (token, bitis) = _token.Uret(sonuc.Kullanici, sonuc.Roller);
        var k = sonuc.Kullanici;
        return Ok(new GirisYanitiDto(token, bitis, new KullaniciDto(k.Id, k.OgrenciNo, k.Ad, k.Soyad, k.Email ?? string.Empty, sonuc.Roller)));
    }

    [HttpGet("ben")]
    [Authorize]
    [DisableRateLimiting]
    public Task<KullaniciDto> Ben(CancellationToken ct) => _kimlik.BenAsync(User.KullaniciId(), ct);

    /// <summary>KVKK silme hakkı: şifreyle onaylanır; kişisel veriler silinir/anonimleştirilir, oturum kapanır.</summary>
    [HttpPost("hesabimi-sil")]
    [Authorize]
    public async Task<ActionResult<MesajYanitiDto>> HesabimiSil(HesapSilDto dto, [FromServices] IHesapServisi hesap, CancellationToken ct)
    {
        await hesap.HesabimiSilAsync(User.KullaniciId(), dto.Sifre, ct);
        return Ok(new MesajYanitiDto("Hesabınız ve kişisel verileriniz silindi. KampüsBul'u kullandığınız için teşekkürler."));
    }
}
