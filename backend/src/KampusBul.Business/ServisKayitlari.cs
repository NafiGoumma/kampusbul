using KampusBul.Business.Altyapi;
using KampusBul.Business.ArkaPlan;
using KampusBul.Business.Servisler;
using KampusBul.DataAccess;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace KampusBul.Business;

public static class ServisKayitlari
{
    /// <summary>İş katmanı servisleri, ayarlar ve repository'ler. DbContext ve Identity çağıran tarafından eklenir.</summary>
    public static IServiceCollection AddKampusBulIsKatmani(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<IlanAyarlari>(config.GetSection(IlanAyarlari.Bolum));
        services.Configure<TeslimAyarlari>(config.GetSection(TeslimAyarlari.Bolum));
        services.Configure<EpostaAyarlari>(config.GetSection(EpostaAyarlari.Bolum));
        services.Configure<UygulamaAyarlari>(config.GetSection(UygulamaAyarlari.Bolum));
        services.Configure<DepolamaAyarlari>(config.GetSection(DepolamaAyarlari.Bolum));

        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IBildirimServisi, BildirimServisi>();
        services.AddScoped<IBildirimEpostaServisi, BildirimEpostaServisi>();
        services.AddScoped<IEslestirmeServisi, EslestirmeServisi>();
        services.AddScoped<IEsyaServisi, EsyaServisi>();
        services.AddScoped<ISahiplikServisi, SahiplikServisi>();
        services.AddScoped<IMesajServisi, MesajServisi>();
        services.AddScoped<IYoneticiServisi, YoneticiServisi>();
        services.AddScoped<IIlanSuresiServisi, IlanSuresiServisi>();
        services.AddScoped<IKimlikServisi, KimlikServisi>();
        services.AddScoped<IKullaniciSorgulari, KullaniciSorgulari>();
        services.AddScoped<IHesapServisi, HesapServisi>();
        services.AddScoped<IHesapDurumu, HesapDurumu>();
        services.AddMemoryCache();

        services.AddSingleton<IFotografIsleyici, FotografIsleyici>();
        services.AddSingleton<IDosyaDeposu, YerelDosyaDeposu>();

        var epostaEtkin = config.GetSection(EpostaAyarlari.Bolum).GetValue<bool>(nameof(EpostaAyarlari.Etkin));
        if (epostaEtkin) services.AddSingleton<IEpostaGonderici, SmtpEpostaGonderici>();
        else services.AddSingleton<IEpostaGonderici, GunlugeYazanEpostaGonderici>();

        return services;
    }

    /// <summary>
    /// ASP.NET Core Identity: şifreler PBKDF2 ile özetlenir; 5 hatalı girişte 15 dk kilit;
    /// benzersiz e-posta; e-posta doğrulaması zorunlu.
    /// </summary>
    public static IServiceCollection AddKampusBulKimlik(this IServiceCollection services)
    {
        services.AddDataProtection();
        services.AddIdentityCore<Kullanici>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedEmail = true;

                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;

                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<KampusBulDbContext>()
            .AddDefaultTokenProviders();
        return services;
    }

    /// <summary>BackgroundService görevleri: 60 gün kontrolü ve e-posta giden kutusu.</summary>
    public static IServiceCollection AddKampusBulArkaPlanGorevleri(this IServiceCollection services)
    {
        services.AddHostedService<SuresiDolanIlanGorevi>();
        services.AddHostedService<EpostaGonderimGorevi>();
        return services;
    }
}
