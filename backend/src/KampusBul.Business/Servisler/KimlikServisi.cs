using System.Text;
using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

public sealed record GirisSonucu(Kullanici Kullanici, IReadOnlyList<string> Roller);

/// <summary>
/// Üyelik: yalnızca @ogr.selcuk.edu.tr adresiyle, KVKK açık onayıyla ve e-posta doğrulamasıyla.
/// Giriş: ASP.NET Core Identity şifre özeti + hatalı denemede hesap kilitleme.
/// </summary>
public interface IKimlikServisi
{
    Task KayitAsync(KayitDto dto, CancellationToken ct = default);
    Task EpostaDogrulaAsync(EpostaDogrulaDto dto, CancellationToken ct = default);
    Task DogrulamaTekrarGonderAsync(string eposta, CancellationToken ct = default);
    Task<GirisSonucu> GirisAsync(GirisDto dto, CancellationToken ct = default);
    Task<KullaniciDto> BenAsync(int kullaniciId, CancellationToken ct = default);
    /// <summary>"Şifremi unuttum": hesap varsa ve doğrulanmışsa sıfırlama bağlantısı gönderir; her durumda sessizce döner.</summary>
    Task SifreSifirlamaIsteAsync(string eposta, CancellationToken ct = default);
    Task SifreSifirlaAsync(SifreSifirlaDto dto, CancellationToken ct = default);
}

public sealed class KimlikServisi : IKimlikServisi
{
    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly IEpostaGonderici _eposta;
    private readonly TimeProvider _saat;
    private readonly UygulamaAyarlari _ayar;
    private readonly ILogger<KimlikServisi> _log;

    public KimlikServisi(UserManager<Kullanici> kullanicilar, IEpostaGonderici eposta, TimeProvider saat,
        IOptions<UygulamaAyarlari> ayar, ILogger<KimlikServisi> log)
    {
        _kullanicilar = kullanicilar;
        _eposta = eposta;
        _saat = saat;
        _ayar = ayar.Value;
        _log = log;
    }

    public async Task KayitAsync(KayitDto dto, CancellationToken ct = default)
    {
        var eposta = dto.Eposta.Trim().ToLowerInvariant();
        if (!OgrenciEpostaKurali.GecerliMi(eposta, _ayar.IzinliEpostaAlanAdi))
            throw new IsKuraliHatasi($"Kayıt yalnızca @{_ayar.IzinliEpostaAlanAdi} uzantılı öğrenci e-postasıyla yapılabilir.");
        if (!dto.KvkkOnay)
            throw new IsKuraliHatasi("Kayıt için KVKK aydınlatma metnini okuyup açık onay vermeniz gerekir.");

        var ogrenciNo = dto.OgrenciNo.Trim();
        if (await _kullanicilar.Users.AnyAsync(u => u.OgrenciNo == ogrenciNo, ct))
            throw new IsKuraliHatasi("Bu öğrenci numarasıyla kayıtlı bir hesap var.", cakisma: true);

        var simdi = _saat.GetUtcNow().UtcDateTime;
        var kullanici = new Kullanici
        {
            UserName = eposta,
            Email = eposta,
            OgrenciNo = ogrenciNo,
            Ad = dto.Ad.Trim(),
            Soyad = dto.Soyad.Trim(),
            KayitTarihi = simdi,
            KvkkOnayTarihi = simdi,
            KvkkMetinSurumu = _ayar.KvkkMetinSurumu,
            LockoutEnabled = true
        };

        var sonuc = await _kullanicilar.CreateAsync(kullanici, dto.Sifre);
        if (!sonuc.Succeeded) throw new IsKuraliHatasi(IdentityHatalari(sonuc));

        var rol = await _kullanicilar.AddToRoleAsync(kullanici, Roller.Ogrenci);
        if (!rol.Succeeded) throw new InvalidOperationException(IdentityHatalari(rol));

        await DogrulamaEpostasiGonderAsync(kullanici, ct);
    }

    public async Task EpostaDogrulaAsync(EpostaDogrulaDto dto, CancellationToken ct = default)
    {
        var kullanici = await _kullanicilar.FindByIdAsync(dto.KullaniciId.ToString());
        if (kullanici is null) throw new IsKuraliHatasi("Doğrulama bağlantısı geçersiz.");
        if (kullanici.EmailConfirmed) return;

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Kod));
        }
        catch (FormatException)
        {
            throw new IsKuraliHatasi("Doğrulama bağlantısı geçersiz.");
        }

        var sonuc = await _kullanicilar.ConfirmEmailAsync(kullanici, token);
        if (!sonuc.Succeeded) throw new IsKuraliHatasi("Doğrulama bağlantısı geçersiz ya da süresi dolmuş. Yeni bağlantı isteyin.");
    }

    public async Task DogrulamaTekrarGonderAsync(string eposta, CancellationToken ct = default)
    {
        // Hesabın var olup olmadığını belli etmemek için her durumda sessizce döner.
        var kullanici = await _kullanicilar.FindByEmailAsync(eposta.Trim());
        if (kullanici is null || kullanici.EmailConfirmed) return;
        await DogrulamaEpostasiGonderAsync(kullanici, ct);
    }

    public async Task<GirisSonucu> GirisAsync(GirisDto dto, CancellationToken ct = default)
    {
        const string genelHata = "E-posta veya şifre hatalı.";
        var kullanici = await _kullanicilar.FindByEmailAsync(dto.Eposta.Trim());
        if (kullanici is null) throw new KimlikHatasi(genelHata);

        if (await _kullanicilar.IsLockedOutAsync(kullanici))
            throw new KimlikHatasi(KilitMesaji(kullanici), kilitli: true);

        if (!await _kullanicilar.CheckPasswordAsync(kullanici, dto.Sifre))
        {
            await _kullanicilar.AccessFailedAsync(kullanici);
            if (await _kullanicilar.IsLockedOutAsync(kullanici))
            {
                _log.LogWarning("Hesap çok sayıda hatalı giriş nedeniyle kilitlendi: {Id}", kullanici.Id);
                throw new KimlikHatasi(KilitMesaji(kullanici), kilitli: true);
            }
            throw new KimlikHatasi(genelHata);
        }

        if (!kullanici.EmailConfirmed)
            throw new KimlikHatasi("Giriş yapmadan önce e-posta adresinizi doğrulayın. Gelen kutunuzu (ve gereksiz klasörünü) kontrol edin.");
        if (kullanici.AskiyaAlindi)
            throw new KimlikHatasi("Hesabınız yönetici tarafından askıya alındı. İtiraz için proje ekibiyle iletişime geçin.");

        await _kullanicilar.ResetAccessFailedCountAsync(kullanici);
        var roller = (await _kullanicilar.GetRolesAsync(kullanici)).ToList();
        return new GirisSonucu(kullanici, roller);
    }

    public async Task<KullaniciDto> BenAsync(int kullaniciId, CancellationToken ct = default)
    {
        var k = await _kullanicilar.FindByIdAsync(kullaniciId.ToString()) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
        var roller = (await _kullanicilar.GetRolesAsync(k)).ToList();
        return new KullaniciDto(k.Id, k.OgrenciNo, k.Ad, k.Soyad, k.Email ?? string.Empty, roller);
    }

    public async Task SifreSifirlamaIsteAsync(string eposta, CancellationToken ct = default)
    {
        // Hesabın var olup olmadığı yanıttan anlaşılmamalı (kullanıcı adı numaralandırmaya karşı).
        var kullanici = await _kullanicilar.FindByEmailAsync(eposta.Trim());
        if (kullanici is null || !kullanici.EmailConfirmed) return;

        var token = await _kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
        var kod = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var baglanti = $"{_ayar.OnYuzAdresi.TrimEnd('/')}/sifre-sifirla?kullanici={kullanici.Id}&kod={kod}";
        try
        {
            await _eposta.GonderAsync(kullanici.Email!, "KampüsBul: Şifre sıfırlama",
                EpostaSablonu.Olustur("Şifre sıfırlama",
                    $"Merhaba {kullanici.Ad},\nŞifrenizi sıfırlamak için aşağıdaki bağlantıyı kullanın. Bağlantı 24 saat geçerlidir ve bir kez kullanılabilir.\n" +
                    "Bu isteği siz yapmadıysanız e-postayı yok sayın; şifreniz değişmez.",
                    baglanti, "Yeni şifre belirle"), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Şifre sıfırlama e-postası gönderilemedi (kullanıcı {Id}).", kullanici.Id);
        }
    }

    public async Task SifreSifirlaAsync(SifreSifirlaDto dto, CancellationToken ct = default)
    {
        const string gecersiz = "Sıfırlama bağlantısı geçersiz ya da süresi dolmuş. Yeni bağlantı isteyin.";
        var kullanici = await _kullanicilar.FindByIdAsync(dto.KullaniciId.ToString()) ?? throw new IsKuraliHatasi(gecersiz);

        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Kod)); }
        catch (FormatException) { throw new IsKuraliHatasi(gecersiz); }

        var sonuc = await _kullanicilar.ResetPasswordAsync(kullanici, token, dto.YeniSifre);
        if (!sonuc.Succeeded)
        {
            var sifreHatasi = sonuc.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal));
            throw new IsKuraliHatasi(sifreHatasi ? IdentityHatalari(sonuc) : gecersiz);
        }

        // Şifre sıfırlandı: hatalı giriş kilidini kaldır.
        await _kullanicilar.ResetAccessFailedCountAsync(kullanici);
        await _kullanicilar.SetLockoutEndDateAsync(kullanici, null);
        _log.LogInformation("Kullanıcı {Id} şifresini sıfırladı.", kullanici.Id);
    }

    private async Task DogrulamaEpostasiGonderAsync(Kullanici kullanici, CancellationToken ct)
    {
        var token = await _kullanicilar.GenerateEmailConfirmationTokenAsync(kullanici);
        var kod = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var baglanti = $"{_ayar.OnYuzAdresi.TrimEnd('/')}/eposta-dogrula?kullanici={kullanici.Id}&kod={kod}";
        try
        {
            await _eposta.GonderAsync(kullanici.Email!, "KampüsBul: E-posta adresinizi doğrulayın",
                EpostaSablonu.Olustur("E-posta adresinizi doğrulayın",
                    $"Merhaba {kullanici.Ad},\nKampüsBul hesabınızı etkinleştirmek için aşağıdaki bağlantıya tıklayın. Bu işlemi siz yapmadıysanız e-postayı yok sayabilirsiniz.",
                    baglanti, "E-postamı doğrula"), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Kayıt geri alınmaz; kullanıcı "doğrulama e-postasını yeniden gönder" diyebilir.
            _log.LogError(ex, "Doğrulama e-postası gönderilemedi (kullanıcı {Id}).", kullanici.Id);
        }
    }

    private string KilitMesaji(Kullanici k)
    {
        var bitis = k.LockoutEnd?.UtcDateTime;
        var dakika = bitis is null ? 15 : Math.Max(1, (int)Math.Ceiling((bitis.Value - _saat.GetUtcNow().UtcDateTime).TotalMinutes));
        return $"Çok sayıda hatalı giriş denemesi. Hesabınız {dakika} dakika sonra yeniden açılacak.";
    }

    private static string IdentityHatalari(IdentityResult r) =>
        string.Join(" ", r.Errors.Select(e => e.Code switch
        {
            "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle kayıtlı bir hesap var.",
            "PasswordTooShort" => "Şifre en az 8 karakter olmalıdır.",
            "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
            "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
            "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermelidir.",
            "InvalidEmail" => "Geçersiz e-posta adresi.",
            _ => e.Description
        }).Distinct());
}
