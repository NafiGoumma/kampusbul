using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace KampusBul.Business.Altyapi;

public sealed record IslenmisFotograf(byte[] Veri, string IcerikTuru, int Genislik, int Yukseklik);

public interface IFotografIsleyici
{
    /// <summary>
    /// Fotoğrafı doğrular (gerçek dosya türü ve boyut), EXIF yönünü piksele uygular, küçültür ve
    /// JPEG olarak yeniden kodlar. Yeniden kodlama yalnızca pikselleri yazar: EXIF (GPS konumu dahil),
    /// XMP, IPTC ve ICC meta verilerinin hiçbiri yeni dosyaya taşınmaz.
    /// </summary>
    Task<IslenmisFotograf> IsleAsync(Stream girdi, long uzunluk, CancellationToken ct = default);
}

public sealed class FotografIsleyici : IFotografIsleyici
{
    public const int MaksKenar = 1600;
    private const long MaksPiksel = 40_000_000; // "sıkıştırma bombası" koruması
    private const int JpegKalitesi = 85;

    private static readonly SKEncodedImageFormat[] IzinliBicimler =
        [SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Png, SKEncodedImageFormat.Webp];

    private readonly IlanAyarlari _ayar;

    public FotografIsleyici(IOptions<IlanAyarlari> ayar) => _ayar = ayar.Value;

    public async Task<IslenmisFotograf> IsleAsync(Stream girdi, long uzunluk, CancellationToken ct = default)
    {
        if (uzunluk <= 0) throw new IsKuraliHatasi("Fotoğraf dosyası boş.");
        if (uzunluk > _ayar.MaksFotografBayt)
            throw new IsKuraliHatasi($"Fotoğraf en fazla {_ayar.MaksFotografBayt / (1024 * 1024)} MB olabilir.");

        // İstemcinin bildirdiği türe/uzantıya güvenme: içeriği oku ve imzasından çöz.
        using var bellek = new MemoryStream();
        await girdi.CopyToAsync(bellek, ct);
        if (bellek.Length == 0) throw new IsKuraliHatasi("Fotoğraf dosyası boş.");
        if (bellek.Length > _ayar.MaksFotografBayt) throw new IsKuraliHatasi("Fotoğraf boyutu sınırı aşıyor.");

        ct.ThrowIfCancellationRequested();
        return Isle(bellek.ToArray());
    }

    private static IslenmisFotograf Isle(byte[] veri)
    {
        using var skData = SKData.CreateCopy(veri);
        using var codec = SKCodec.Create(skData);
        if (codec is null || !IzinliBicimler.Contains(codec.EncodedFormat))
            throw new IsKuraliHatasi("Yalnızca JPEG, PNG veya WEBP fotoğraf yükleyebilirsiniz.");

        var kaynakG = codec.Info.Width;
        var kaynakY = codec.Info.Height;
        if (kaynakG <= 0 || kaynakY <= 0 || (long)kaynakG * kaynakY > MaksPiksel)
            throw new IsKuraliHatasi("Fotoğraf çözünürlüğü desteklenmiyor.");

        using var bitmap = SKBitmap.Decode(codec, new SKImageInfo(kaynakG, kaynakY, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (bitmap is null) throw new IsKuraliHatasi("Fotoğraf okunamadı; dosya bozuk olabilir.");

        // Ölçekle (uzun kenar en fazla 1600 px).
        var oran = Math.Min(1.0, (double)MaksKenar / Math.Max(kaynakG, kaynakY));
        var g = Math.Max(1, (int)Math.Round(kaynakG * oran));
        var y = Math.Max(1, (int)Math.Round(kaynakY * oran));

        // EXIF yönü: meta veri silineceği için dönüşü piksellere uygula.
        var origin = codec.EncodedOrigin;
        var yanDonuk = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var hedefG = yanDonuk ? y : g;
        var hedefY = yanDonuk ? g : y;

        using var yuzey = SKSurface.Create(new SKImageInfo(hedefG, hedefY, SKColorType.Rgba8888, SKAlphaType.Premul));
        var tuval = yuzey.Canvas;
        tuval.Clear(SKColors.White); // saydam PNG'ler JPEG'de beyaz zemine otursun
        tuval.SetMatrix(YonMatrisi(origin, g, y));
        using (var resim = SKImage.FromBitmap(bitmap))
        {
            tuval.DrawImage(resim, new SKRect(0, 0, g, y), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        tuval.Flush();

        using var sonuc = yuzey.Snapshot();
        using var kodlanmis = sonuc.Encode(SKEncodedImageFormat.Jpeg, JpegKalitesi)
                              ?? throw new InvalidOperationException("Fotoğraf kodlanamadı.");
        return new IslenmisFotograf(kodlanmis.ToArray(), "image/jpeg", hedefG, hedefY);
    }

    /// <summary>EXIF yönelim değerine göre (g × y boyutunda çizilen) görüntüyü dik konuma getiren dönüşüm.</summary>
    private static SKMatrix YonMatrisi(SKEncodedOrigin origin, int g, int y) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, g, 0, 1, 0, 0, 0, 1),     // yatay ayna
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, g, 0, -1, y, 0, 0, 1), // 180°
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, y, 0, 0, 1),   // dikey ayna
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),       // transpoze
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, y, 1, 0, 0, 0, 0, 1),     // 90° saat yönü
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, y, -1, 0, g, 0, 0, 1), // ters transpoze
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, g, 0, 0, 1),   // 90° saat yönü tersi
        _ => SKMatrix.Identity
    };
}

public interface IDosyaDeposu
{
    Task<string> KaydetAsync(byte[] veri, string uzanti, CancellationToken ct = default);
    Stream? Ac(string dosyaAdi);
    void Sil(string dosyaAdi);
}

/// <summary>
/// Fotoğrafları web kökünün DIŞINDAKİ bir klasörde saklar; dosyalar yalnızca yetkili API uç noktasından sunulur.
/// Dosya adları sunucuda üretilir ve dizin geçişine (../) karşı doğrulanır.
/// </summary>
public sealed partial class YerelDosyaDeposu : IDosyaDeposu
{
    private readonly string _kok;

    [GeneratedRegex("^[a-f0-9]{32}\\.(jpg)$", RegexOptions.CultureInvariant)]
    private static partial Regex GecerliAd();

    public YerelDosyaDeposu(IOptions<DepolamaAyarlari> ayar, IHostEnvironment ortam)
    {
        var klasor = ayar.Value.Klasor;
        _kok = Path.GetFullPath(Path.IsPathRooted(klasor) ? klasor : Path.Combine(ortam.ContentRootPath, klasor));
        Directory.CreateDirectory(_kok);
    }

    public async Task<string> KaydetAsync(byte[] veri, string uzanti, CancellationToken ct = default)
    {
        var ad = $"{Guid.NewGuid():N}.{uzanti}";
        if (!GecerliAd().IsMatch(ad)) throw new InvalidOperationException("Geçersiz dosya uzantısı.");
        await File.WriteAllBytesAsync(Yol(ad), veri, ct);
        return ad;
    }

    public Stream? Ac(string dosyaAdi)
    {
        if (!GecerliAd().IsMatch(dosyaAdi)) return null;
        var yol = Yol(dosyaAdi);
        return File.Exists(yol) ? File.OpenRead(yol) : null;
    }

    public void Sil(string dosyaAdi)
    {
        if (!GecerliAd().IsMatch(dosyaAdi)) return;
        var yol = Yol(dosyaAdi);
        if (File.Exists(yol)) File.Delete(yol);
    }

    private string Yol(string ad)
    {
        var yol = Path.GetFullPath(Path.Combine(_kok, ad));
        if (!yol.StartsWith(_kok, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geçersiz dosya yolu.");
        return yol;
    }
}
