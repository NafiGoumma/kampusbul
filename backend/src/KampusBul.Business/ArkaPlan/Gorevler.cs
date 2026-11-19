using KampusBul.Business.Servisler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.ArkaPlan;

/// <summary>Zamanlanmış görev: 60 günü dolan ilanları "Süresi Doldu" yapar (rehber, Bölüm 3).</summary>
public sealed class SuresiDolanIlanGorevi : BackgroundService
{
    private readonly IServiceScopeFactory _kapsam;
    private readonly IlanAyarlari _ayar;
    private readonly ILogger<SuresiDolanIlanGorevi> _log;

    public SuresiDolanIlanGorevi(IServiceScopeFactory kapsam, IOptions<IlanAyarlari> ayar, ILogger<SuresiDolanIlanGorevi> log)
    {
        _kapsam = kapsam;
        _ayar = ayar.Value;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, _ayar.SureKontrolAraligiDakika)));
        do
        {
            try
            {
                await using var scope = _kapsam.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IIlanSuresiServisi>().SuresiDolanlariKapatAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Süre dolumu görevi çalışırken hata oluştu.");
            }
        } while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}

/// <summary>Giden kutusundaki bildirim e-postalarını MailKit ile gönderir.</summary>
public sealed class EpostaGonderimGorevi : BackgroundService
{
    private readonly IServiceScopeFactory _kapsam;
    private readonly EpostaAyarlari _ayar;
    private readonly ILogger<EpostaGonderimGorevi> _log;

    public EpostaGonderimGorevi(IServiceScopeFactory kapsam, IOptions<EpostaAyarlari> ayar, ILogger<EpostaGonderimGorevi> log)
    {
        _kapsam = kapsam;
        _ayar = ayar.Value;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(5, _ayar.GonderimAraligiSaniye)));
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _kapsam.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IBildirimEpostaServisi>().BekleyenleriGonderAsync(50, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "E-posta gönderim görevi çalışırken hata oluştu.");
            }
        }
    }
}
