using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace KampusBul.Business.Altyapi;

public interface IEpostaGonderici
{
    Task GonderAsync(string alici, string konu, string htmlGovde, CancellationToken ct = default);
}

/// <summary>MailKit ile SMTP gönderimi. Sunucu bilgileri "Eposta" ayarlarından, şifre ortam değişkeninden gelir.</summary>
public sealed class SmtpEpostaGonderici : IEpostaGonderici
{
    private readonly EpostaAyarlari _ayar;
    private readonly ILogger<SmtpEpostaGonderici> _log;

    public SmtpEpostaGonderici(IOptions<EpostaAyarlari> ayar, ILogger<SmtpEpostaGonderici> log)
    {
        _ayar = ayar.Value;
        _log = log;
    }

    public async Task GonderAsync(string alici, string konu, string htmlGovde, CancellationToken ct = default)
    {
        var mesaj = new MimeMessage();
        mesaj.From.Add(new MailboxAddress(_ayar.GonderenAd, _ayar.GonderenAdres));
        mesaj.To.Add(MailboxAddress.Parse(alici));
        mesaj.Subject = konu;
        mesaj.Body = new BodyBuilder { HtmlBody = htmlGovde }.ToMessageBody();

        var guvenlik = _ayar.Guvenlik switch
        {
            "SslOnConnect" => SecureSocketOptions.SslOnConnect,
            "Yok" => SecureSocketOptions.None,
            _ => SecureSocketOptions.StartTls
        };

        using var istemci = new SmtpClient();
        await istemci.ConnectAsync(_ayar.SmtpSunucu, _ayar.Port, guvenlik, ct);
        if (!string.IsNullOrEmpty(_ayar.KullaniciAdi))
            await istemci.AuthenticateAsync(_ayar.KullaniciAdi, _ayar.Sifre ?? string.Empty, ct);
        await istemci.SendAsync(mesaj, ct);
        await istemci.DisconnectAsync(true, ct);
        _log.LogInformation("E-posta gönderildi: {Konu}", konu);
    }
}

/// <summary>
/// Geliştirme ortamı: e-posta göndermez, içeriği günlüğe yazar (doğrulama bağlantısı dahil).
/// "Eposta:Etkin" false iken kullanılır.
/// </summary>
public sealed class GunlugeYazanEpostaGonderici : IEpostaGonderici
{
    private readonly ILogger<GunlugeYazanEpostaGonderici> _log;

    public GunlugeYazanEpostaGonderici(ILogger<GunlugeYazanEpostaGonderici> log) => _log = log;

    public Task GonderAsync(string alici, string konu, string htmlGovde, CancellationToken ct = default)
    {
        _log.LogWarning("[E-POSTA GÖNDERİLMEDİ – geliştirme modu] Alıcı: {Alici} | Konu: {Konu}\n{Govde}", alici, konu, htmlGovde);
        return Task.CompletedTask;
    }
}

/// <summary>Basit, HTML'e kaçışlı (encode) e-posta şablonu.</summary>
public static class EpostaSablonu
{
    public static string Olustur(string baslik, string metin, string? baglanti, string? baglantiMetni)
    {
        var b = System.Net.WebUtility.HtmlEncode(baslik);
        var m = System.Net.WebUtility.HtmlEncode(metin).Replace("\n", "<br>");
        var dugme = string.IsNullOrEmpty(baglanti)
            ? string.Empty
            : $"<p><a href=\"{System.Net.WebUtility.HtmlEncode(baglanti)}\" style=\"background:#0b5ed7;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none\">{System.Net.WebUtility.HtmlEncode(baglantiMetni ?? "Aç")}</a></p>";
        return $"""
            <!doctype html>
            <html lang="tr"><body style="font-family:Arial,sans-serif;color:#212529">
            <h2 style="color:#0b5ed7">KampüsBul</h2>
            <h3>{b}</h3>
            <p>{m}</p>
            {dugme}
            <hr>
            <p style="font-size:12px;color:#555">KampüsBul resmî bir Selçuk Üniversitesi hizmeti değildir; Topluma Hizmet Uygulamaları dersi kapsamında geliştirilen bir öğrenci projesidir.
            Telefon numaranızı paylaşmayın; iletişim için site içi mesajlaşmayı kullanın.</p>
            </body></html>
            """;
    }
}
