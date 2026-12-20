using System.ComponentModel.DataAnnotations;
using KampusBul.API.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KampusBul.API.Controllers;

public class TarifDto
{
    [Required(ErrorMessage = "Eşyayı tarif etmeniz gerekir.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Tarif 10–500 karakter olmalıdır.")]
    public string Aciklama { get; set; } = string.Empty;
}

/// <summary>Eşleşmeler, "Bu benim" talepleri, sahiplik doğrulama, teslim kodu ve mesajlaşma.</summary>
[ApiController]
[Route("api/eslesmeler")]
[Authorize]
public class EslesmelerController : ControllerBase
{
    private readonly ISahiplikServisi _sahiplik;
    private readonly IMesajServisi _mesaj;

    public EslesmelerController(ISahiplikServisi sahiplik, IMesajServisi mesaj)
    {
        _sahiplik = sahiplik;
        _mesaj = mesaj;
    }

    [HttpGet]
    public Task<IReadOnlyList<EslesmeDto>> Listele(CancellationToken ct) => _sahiplik.ListeleAsync(User.KullaniciId(), null, ct);

    [HttpGet("{id:int}")]
    public Task<EslesmeDto> Detay(int id, CancellationToken ct) => _sahiplik.DetayAsync(User.KullaniciId(), id, ct);

    /// <summary>Bulunan eşya ilanından doğrudan "Bu benim" talebi.</summary>
    [HttpPost("talep")]
    [EnableRateLimiting(HizSiniri.Hassas)]
    public Task<EslesmeDto> Talep(SahiplikTalebiDto dto, CancellationToken ct) => _sahiplik.TalepOlusturAsync(User.KullaniciId(), dto, ct);

    /// <summary>Otomatik önerilen eşleşme için "Bu benim" talebi.</summary>
    [HttpPost("{id:int}/talep")]
    [EnableRateLimiting(HizSiniri.Hassas)]
    public Task<EslesmeDto> OneriyiTalepEt(int id, TarifDto dto, CancellationToken ct) =>
        _sahiplik.OneriyiTalepEtAsync(User.KullaniciId(), id, dto.Aciklama, ct);

    /// <summary>Bulan kişi: tarif gizli ayrıntıyla uyuşuyor → Sahiplik Doğrulandı.</summary>
    [HttpPost("{id:int}/onayla")]
    public Task<EslesmeDto> Onayla(int id, CancellationToken ct) => _sahiplik.OnaylaAsync(User.KullaniciId(), id, ct);

    [HttpPost("{id:int}/reddet")]
    public Task<EslesmeDto> Reddet(int id, RedDto dto, CancellationToken ct) => _sahiplik.ReddetAsync(User.KullaniciId(), id, dto.Neden, ct);

    [HttpPost("{id:int}/iptal")]
    public Task<EslesmeDto> Iptal(int id, CancellationToken ct) => _sahiplik.IptalEtAsync(User.KullaniciId(), id, ct);

    /// <summary>Eşyanın sahibi: tek kullanımlık teslim kodunu oluşturur (kod yalnızca bu yanıtta görünür).</summary>
    [HttpPost("{id:int}/teslim-kodu")]
    public Task<TeslimKoduDto> TeslimKodu(int id, CancellationToken ct) => _sahiplik.TeslimKoduOlusturAsync(User.KullaniciId(), id, ct);

    /// <summary>Bulan kişi: kartta adı kontrol eder ve sahibin söylediği kodu girer → Teslim Edildi.</summary>
    [HttpPost("{id:int}/teslim")]
    [EnableRateLimiting(HizSiniri.Hassas)]
    public Task<EslesmeDto> Teslim(int id, TeslimDto dto, CancellationToken ct) =>
        _sahiplik.TeslimEtAsync(User.KullaniciId(), id, dto.Kod, dto.AdKontroluYapildi, ct);

    /// <summary>Eşya kampüs güvenliğindeyse: sahibi eşyayı aldığını onaylar → Teslim Edildi.</summary>
    [HttpPost("{id:int}/guvenlikten-teslim-aldim")]
    public Task<EslesmeDto> GuvenliktenTeslimAldim(int id, CancellationToken ct) =>
        _sahiplik.GuvenliktenTeslimAldimAsync(User.KullaniciId(), id, ct);

    /// <summary>Karşı tarafı yöneticiye bildir.</summary>
    [HttpPost("{id:int}/bildir")]
    [EnableRateLimiting(HizSiniri.Hassas)]
    public async Task<ActionResult<MesajYanitiDto>> Bildir(int id, BildirDto dto, CancellationToken ct)
    {
        await _sahiplik.BildirAsync(User.KullaniciId(), id, dto.Neden, ct);
        return Ok(new MesajYanitiDto("Bildiriminiz yöneticiye iletildi."));
    }

    /// <summary>Eşleşmeyi kapat ve mesajlaşmayı durdur.</summary>
    [HttpPost("{id:int}/engelle")]
    public Task<EslesmeDto> Engelle(int id, CancellationToken ct) => _sahiplik.EngelleAsync(User.KullaniciId(), id, ct);

    [HttpGet("{id:int}/mesajlar")]
    public Task<IReadOnlyList<MesajDto>> Mesajlar(int id, CancellationToken ct) => _mesaj.ListeleAsync(User.KullaniciId(), id, ct);

    [HttpPost("{id:int}/mesajlar")]
    [EnableRateLimiting(HizSiniri.Hassas)]
    public Task<MesajDto> MesajGonder(int id, MesajGonderDto dto, CancellationToken ct) =>
        _mesaj.GonderAsync(User.KullaniciId(), id, dto.Icerik, ct);
}

[ApiController]
[Route("api/mesajlar")]
[Authorize]
public class MesajlarController : ControllerBase
{
    private readonly IMesajServisi _mesaj;
    public MesajlarController(IMesajServisi mesaj) => _mesaj = mesaj;

    /// <summary>Kullanıcının konuşmaları (eşleşme bazında).</summary>
    [HttpGet]
    public Task<IReadOnlyList<KonusmaDto>> Konusmalar(CancellationToken ct) => _mesaj.KonusmalarAsync(User.KullaniciId(), ct);
}

[ApiController]
[Route("api/bildirimler")]
[Authorize]
public class BildirimlerController : ControllerBase
{
    private readonly IBildirimServisi _bildirim;
    public BildirimlerController(IBildirimServisi bildirim) => _bildirim = bildirim;

    [HttpGet]
    public Task<KampusBul.DataAccess.Depolar.SayfaliSonuc<BildirimDto>> Listele([FromQuery, Range(1, 10_000)] int sayfa = 1,
        [FromQuery, Range(1, 50)] int sayfaBoyutu = 20, [FromQuery] bool okunmamis = false, CancellationToken ct = default) =>
        _bildirim.ListeleAsync(User.KullaniciId(), sayfa, sayfaBoyutu, okunmamis, ct);

    [HttpGet("okunmamis-sayi")]
    public async Task<object> OkunmamisSayi(CancellationToken ct) => new { sayi = await _bildirim.OkunmamisSayisiAsync(User.KullaniciId(), ct) };

    [HttpPost("{id:int}/okundu")]
    public async Task<IActionResult> Okundu(int id, CancellationToken ct)
    {
        await _bildirim.OkunduAsync(User.KullaniciId(), id, ct);
        return NoContent();
    }

    [HttpPost("tumu-okundu")]
    public async Task<IActionResult> TumuOkundu(CancellationToken ct)
    {
        await _bildirim.TumunuOkunduAsync(User.KullaniciId(), ct);
        return NoContent();
    }
}

/// <summary>Yönetici paneli: uygunsuz ilan denetimi ve istatistikler.</summary>
[ApiController]
[Route("api/yonetici")]
[Authorize(Policy = YetkiPolitikalari.Yonetici)]
public class YoneticiController : ControllerBase
{
    private readonly IYoneticiServisi _yonetici;
    public YoneticiController(IYoneticiServisi yonetici) => _yonetici = yonetici;

    [HttpGet("ilanlar")]
    public Task<IReadOnlyList<DenetimIlaniDto>> Ilanlar([FromQuery] bool incelemeBekleyen = true, CancellationToken ct = default) =>
        _yonetici.DenetimListesiAsync(incelemeBekleyen, ct);

    [HttpPost("ilanlar/{id:int}/kaldir")]
    public async Task<IActionResult> Kaldir(int id, KaldirmaDto dto, CancellationToken ct)
    {
        await _yonetici.KaldirAsync(User.KullaniciId(), id, dto.Neden, ct);
        return NoContent();
    }

    [HttpPost("ilanlar/{id:int}/uygun")]
    public async Task<IActionResult> Uygun(int id, CancellationToken ct)
    {
        await _yonetici.UygunBulAsync(User.KullaniciId(), id, ct);
        return NoContent();
    }

    [HttpPost("ilanlar/{id:int}/yayinla")]
    public async Task<IActionResult> Yayinla(int id, CancellationToken ct)
    {
        await _yonetici.YenidenYayinlaAsync(User.KullaniciId(), id, ct);
        return NoContent();
    }

    [HttpGet("istatistikler")]
    public Task<IstatistikDto> Istatistikler(CancellationToken ct) => _yonetici.IstatistiklerAsync(ct);

    [HttpGet("kullanici-bildirimleri")]
    public Task<IReadOnlyList<KullaniciBildirimiDto>> KullaniciBildirimleri([FromQuery] bool incelenmemis = true, CancellationToken ct = default) =>
        _yonetici.KullaniciBildirimleriAsync(incelenmemis, ct);

    [HttpPost("kullanici-bildirimleri/{bildirimId:int}/incelendi")]
    public async Task<IActionResult> Incelendi(int bildirimId, CancellationToken ct)
    {
        await _yonetici.BildirimIncelendiAsync(bildirimId, ct);
        return NoContent();
    }

    /// <summary>Öğrenci numarası, ad ya da soyadla hesap arama (askıya alma ekranında kullanıcı bulmak için).</summary>
    [HttpGet("kullanicilar")]
    public Task<IReadOnlyList<KullaniciAramaDto>> Kullanicilar([FromQuery] string? q, [FromServices] IHesapServisi hesap, CancellationToken ct) =>
        hesap.KullanicilariAraAsync(q, ct);

    [HttpGet("kullanicilar/askidakiler")]
    public Task<IReadOnlyList<AskidakiHesapDto>> Askidakiler([FromServices] IHesapServisi hesap, CancellationToken ct) =>
        hesap.AskidakilerAsync(ct);

    /// <summary>Öğrenci numarasıyla hesabı askıya al: giriş ve mevcut oturum engellenir.</summary>
    [HttpPost("kullanicilar/askiya-al")]
    public async Task<IActionResult> AskiyaAl(AskiyaAlDto dto, [FromServices] IHesapServisi hesap, CancellationToken ct)
    {
        await hesap.AskiyaAlAsync(User.KullaniciId(), dto.OgrenciNo, dto.Neden, ct);
        return NoContent();
    }

    [HttpPost("kullanicilar/askidan-cikar")]
    public async Task<IActionResult> AskidanCikar(AskidanCikarDto dto, [FromServices] IHesapServisi hesap, CancellationToken ct)
    {
        await hesap.AskidanCikarAsync(User.KullaniciId(), dto.OgrenciNo, ct);
        return NoContent();
    }

    [HttpPost("eslesmeler/{id:int}/kapat")]
    public async Task<IActionResult> EslesmeyiKapat(int id, CancellationToken ct)
    {
        await _yonetici.EslesmeyiKapatAsync(User.KullaniciId(), id, ct);
        return NoContent();
    }
}
