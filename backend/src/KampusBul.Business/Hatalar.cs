namespace KampusBul.Business;

/// <summary>Kullanıcıya gösterilebilir iş kuralı ihlali (HTTP 400/409).</summary>
public class IsKuraliHatasi : Exception
{
    public IsKuraliHatasi(string mesaj, bool cakisma = false) : base(mesaj) => Cakisma = cakisma;

    /// <summary>true ise HTTP 409 (Conflict) döner.</summary>
    public bool Cakisma { get; }
}

/// <summary>Kayıt bulunamadı (HTTP 404). Yetkisiz erişimlerde de bilgi sızdırmamak için kullanılır.</summary>
public class BulunamadiHatasi : Exception
{
    public BulunamadiHatasi(string mesaj = "Kayıt bulunamadı.") : base(mesaj) { }
}

/// <summary>Kullanıcının bu işlemi yapmaya yetkisi yok (HTTP 403).</summary>
public class YetkiHatasi : Exception
{
    public YetkiHatasi(string mesaj = "Bu işlem için yetkiniz yok.") : base(mesaj) { }
}

/// <summary>Kimlik doğrulama hatası (HTTP 401 / 423 kilit).</summary>
public class KimlikHatasi : Exception
{
    public KimlikHatasi(string mesaj, bool kilitli = false) : base(mesaj) => Kilitli = kilitli;

    public bool Kilitli { get; }
}
