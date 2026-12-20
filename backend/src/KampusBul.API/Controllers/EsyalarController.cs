using System.ComponentModel.DataAnnotations;
using KampusBul.API.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Servisler;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KampusBul.API.Controllers;

[ApiController]
[Route("api")]
[AllowAnonymous]
public class SozlukController : ControllerBase
{
    private readonly IEsyaServisi _esya;
    public SozlukController(IEsyaServisi esya) => _esya = esya;

    /// <summary>Sabit kategori listesi.</summary>
    [HttpGet("kategoriler")]
    public Task<IReadOnlyList<SozlukOgesiDto>> Kategoriler(CancellationToken ct) => _esya.KategorilerAsync(ct);

    /// <summary>Sabit konum listesi.</summary>
    [HttpGet("konumlar")]
    public Task<IReadOnlyList<SozlukOgesiDto>> Konumlar(CancellationToken ct) => _esya.KonumlarAsync(ct);
}

public class IlanAramaSorgusu
{
    public EsyaTuru? Tur { get; set; }
    public int? KategoriId { get; set; }
    public int? KonumId { get; set; }
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }

    [StringLength(100)]
    public string? Q { get; set; }

    /// <summary>Boşsa yalnızca etkin ilanlar (Kayıp/Bulundu, Eşleşme Bulundu).</summary>
    public List<EsyaDurumu>? Durum { get; set; }

    [Range(1, 10_000)]
    public int Sayfa { get; set; } = 1;

    [Range(1, 50)]
    public int SayfaBoyutu { get; set; } = 12;
}

/// <summary>İlanlar: arama, ilan verme (fotoğraf yükleme), detay, şikâyet.</summary>
[ApiController]
[Route("api/esyalar")]
[Authorize]
public class EsyalarController : ControllerBase
{
    private const long MaksIstekBoyutu = 20 * 1024 * 1024;

    private readonly IEsyaServisi _esya;
    private readonly ISahiplikServisi _sahiplik;

    public EsyalarController(IEsyaServisi esya, ISahiplikServisi sahiplik)
    {
        _esya = esya;
        _sahiplik = sahiplik;
    }

    /// <summary>Kategori, konum, tarih aralığı ve anahtar kelimeyle arama.</summary>
    [HttpGet]
    public Task<SayfaliSonuc<EsyaOzetDto>> Ara([FromQuery] IlanAramaSorgusu s, CancellationToken ct) =>
        _esya.AraAsync(User.KullaniciId(), new EsyaAramaKriteri
        {
            Tur = s.Tur, KategoriId = s.KategoriId, KonumId = s.KonumId,
            Baslangic = s.Baslangic, Bitis = s.Bitis, AnahtarKelime = s.Q,
            Durumlar = s.Durum, Sayfa = s.Sayfa, SayfaBoyutu = s.SayfaBoyutu
        }, ct);

    [HttpGet("benim")]
    public Task<IReadOnlyList<EsyaOzetDto>> Benim(CancellationToken ct) => _esya.BenimIlanlarimAsync(User.KullaniciId(), ct);

    [HttpGet("{id:int}")]
    public Task<EsyaDetayDto> Detay(int id, CancellationToken ct) => _esya.DetayAsync(User.KullaniciId(), id, User.YoneticiMi(), ct);

    /// <summary>Yalnızca bulan kişiye: ilanda görünmeyen gizli ayırt edici bilgi.</summary>
    [HttpGet("{id:int}/gizli-ayrinti")]
    public Task<GizliAyrintiDto> GizliAyrinti(int id, CancellationToken ct) => _esya.GizliAyrintiAsync(User.KullaniciId(), id, ct);

    /// <summary>İlana bağlı eşleşmeler / talepler (yalnızca taraflar görür).</summary>
    [HttpGet("{id:int}/eslesmeler")]
    public Task<IReadOnlyList<EslesmeDto>> Eslesmeler(int id, CancellationToken ct) => _sahiplik.ListeleAsync(User.KullaniciId(), id, ct);

    /// <summary>EXIF'i silinmiş, yeniden kodlanmış fotoğraf.</summary>
    [HttpGet("{id:int}/fotograflar/{fotografId:int}")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Fotograf(int id, int fotografId, CancellationToken ct)
    {
        var f = await _esya.FotografAsync(User.KullaniciId(), id, fotografId, User.YoneticiMi(), ct);
        return File(f.Icerik, f.IcerikTuru);
    }

    /// <summary>
    /// İlan ver (multipart/form-data). Bulunan eşyada en az bir fotoğraf ve gizli ayrıntı zorunludur.
    /// Fotoğraflar: JPEG/PNG/WEBP, en fazla 3 adet, her biri en fazla 5 MB.
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(MaksIstekBoyutu)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaksIstekBoyutu)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<EsyaDetayDto>> Olustur([FromForm] EsyaOlusturDto dto, [FromForm] List<IFormFile>? fotograflar, CancellationToken ct)
    {
        var dosyalar = new List<YuklenenDosya>();
        try
        {
            foreach (var f in fotograflar ?? [])
                dosyalar.Add(new YuklenenDosya(f.OpenReadStream(), f.Length, f.ContentType));

            var ilan = await _esya.OlusturAsync(User.KullaniciId(), dto, dosyalar, ct);
            return CreatedAtAction(nameof(Detay), new { id = ilan.Id }, ilan);
        }
        finally
        {
            foreach (var d in dosyalar) await d.Icerik.DisposeAsync();
        }
    }

    /// <summary>Bulan kişi: eşyayı kampüs güvenlik birimine bıraktığını işaretler (değerli eşyalar için önerilir).</summary>
    [HttpPost("{id:int}/guvenlige-birakildi")]
    public Task<EsyaDetayDto> GuvenligeBirakildi(int id, CancellationToken ct) => _esya.GuvenligeBirakAsync(User.KullaniciId(), id, ct);

    /// <summary>İlan sahibi: ilanını kapatır (ör. eşyasını kendisi buldu) → Kapatıldı.</summary>
    [HttpPost("{id:int}/kapat")]
    public Task<EsyaDetayDto> Kapat(int id, IlanKapatDto dto, CancellationToken ct) => _esya.KapatAsync(User.KullaniciId(), id, dto.Neden, ct);

    /// <summary>İlan sahibi: başlık, açıklama, renk/marka, gizli ayrıntı ve harita konumunu düzenler (tür/kategori/konum/tarih değişmez).</summary>
    [HttpPut("{id:int}")]
    public Task<EsyaDetayDto> Duzenle(int id, EsyaDuzenleDto dto, CancellationToken ct) => _esya.DuzenleAsync(User.KullaniciId(), id, dto, ct);

    /// <summary>"Uygunsuz ilan bildir": yönetici incelemesine düşer.</summary>
    [HttpPost("{id:int}/sikayet")]
    public async Task<ActionResult<MesajYanitiDto>> Sikayet(int id, SikayetDto dto, CancellationToken ct)
    {
        await _esya.SikayetEtAsync(User.KullaniciId(), id, dto.Neden, ct);
        return Ok(new MesajYanitiDto("Bildiriminiz alındı. Yönetici inceleyecek."));
    }
}
