using System.Buffers.Binary;
using System.Text;
using KampusBul.Business.Dtolar;
using SkiaSharp;

namespace KampusBul.Tests;

/// <summary>
/// Uydurma test fotoğrafları. JPEG'e elle bir EXIF (APP1) bloğu eklenir:
/// kamera markası, yönelim ve GPS enlemi — EXIF silme testinin "önce var, sonra yok" diyebilmesi için.
/// </summary>
public static class TestFotografUretici
{
    public const string KameraMarkasi = "TestKameraMarkasi";

    public static byte[] Jpeg(int genislik = 64, int yukseklik = 48, ushort? yonelim = null, bool exifIle = true)
    {
        using var bitmap = new SKBitmap(genislik, yukseklik);
        bitmap.Erase(new SKColor(100, 149, 237));
        using var resim = SKImage.FromBitmap(bitmap);
        using var veri = resim.Encode(SKEncodedImageFormat.Jpeg, 90);
        var jpeg = veri.ToArray();
        return exifIle ? ExifEkle(jpeg, yonelim ?? 1) : jpeg;
    }

    public static byte[] Png(int genislik, int yukseklik)
    {
        using var bitmap = new SKBitmap(genislik, yukseklik);
        bitmap.Erase(SKColors.Transparent);
        using var resim = SKImage.FromBitmap(bitmap);
        using var veri = resim.Encode(SKEncodedImageFormat.Png, 100);
        return veri.ToArray();
    }

    public static YuklenenDosya Dosya(byte[] veri) => new(new MemoryStream(veri), veri.Length, "image/jpeg");

    /// <summary>SOI (FFD8) işaretinden hemen sonra bir APP1 "Exif" bloğu ekler.</summary>
    private static byte[] ExifEkle(byte[] jpeg, ushort yonelim)
    {
        var tiff = TiffBlogu(yonelim);
        var baslik = "Exif\0\0"u8.ToArray();
        var segmentUzunlugu = 2 + baslik.Length + tiff.Length;

        using var ms = new MemoryStream();
        ms.Write(jpeg, 0, 2);                       // FF D8
        ms.WriteByte(0xFF); ms.WriteByte(0xE1);     // APP1
        ms.WriteByte((byte)(segmentUzunlugu >> 8)); ms.WriteByte((byte)segmentUzunlugu);
        ms.Write(baslik);
        ms.Write(tiff);
        ms.Write(jpeg, 2, jpeg.Length - 2);
        return ms.ToArray();
    }

    /// <summary>Küçük, geçerli bir TIFF/EXIF yapısı (little-endian): IFD0 {Make, Orientation, GPS işaretçisi} + GPS IFD {LatRef, Lat}.</summary>
    private static byte[] TiffBlogu(ushort yonelim)
    {
        var make = Encoding.ASCII.GetBytes(KameraMarkasi + "\0");
        const int ifd0 = 8;
        const int ifd0Boyut = 2 + 3 * 12 + 4;
        var gpsIfd = ifd0 + ifd0Boyut;
        const int gpsBoyut = 2 + 2 * 12 + 4;
        var makeOfs = gpsIfd + gpsBoyut;
        var latOfs = makeOfs + make.Length;
        var toplam = latOfs + 24;

        var b = new byte[toplam];
        var s = b.AsSpan();
        "II"u8.CopyTo(s);
        BinaryPrimitives.WriteUInt16LittleEndian(s[2..], 42);
        BinaryPrimitives.WriteUInt32LittleEndian(s[4..], ifd0);

        var p = ifd0;
        BinaryPrimitives.WriteUInt16LittleEndian(s[p..], 3); p += 2;
        Giris(s, ref p, 0x010F, 2, (uint)make.Length, (uint)makeOfs); // Make (ASCII)
        Giris(s, ref p, 0x0112, 3, 1, yonelim);                        // Orientation (SHORT)
        Giris(s, ref p, 0x8825, 4, 1, (uint)gpsIfd);                   // GPS IFD işaretçisi
        BinaryPrimitives.WriteUInt32LittleEndian(s[p..], 0); p += 4;

        BinaryPrimitives.WriteUInt16LittleEndian(s[p..], 2); p += 2;
        Giris(s, ref p, 0x0001, 2, 2, 'N');                            // GPSLatitudeRef = "N"
        Giris(s, ref p, 0x0002, 5, 3, (uint)latOfs);                   // GPSLatitude (3 × RATIONAL)
        BinaryPrimitives.WriteUInt32LittleEndian(s[p..], 0);

        make.CopyTo(s[makeOfs..]);
        uint[] lat = [37, 1, 52, 1, 0, 1];
        for (var i = 0; i < lat.Length; i++) BinaryPrimitives.WriteUInt32LittleEndian(s[(latOfs + i * 4)..], lat[i]);
        return b;
    }

    private static void Giris(Span<byte> s, ref int p, ushort etiket, ushort tur, uint adet, uint deger)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(s[p..], etiket);
        BinaryPrimitives.WriteUInt16LittleEndian(s[(p + 2)..], tur);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(p + 4)..], adet);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(p + 8)..], deger);
        p += 12;
    }
}
