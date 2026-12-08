using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Translator.Application;
using Translator.Application.Ceviriler;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;

namespace Translator.UnitTests.Sahteler;

// Gercek Application kaydi (MediatR + dogrulama hatti) + sahte dis servisler. Her test kendi kurulumunu olusturur.
internal sealed class UygulamaKurulumu : IDisposable
{
    private readonly ServiceProvider saglayici;

    public SahteCeviriServisi Servis { get; } = new();
    public SahteGecmisDeposu Gecmis { get; } = new();
    public SahteSeslendirici Seslendirici { get; } = new();
    public SabitSaat Saat { get; } = new();
    public IMediator Arabulucu { get; }

    public UygulamaKurulumu()
    {
        var servisler = new ServiceCollection();
        // Log yok: MediatR'in lisans kontrolu de ILoggerFactory ister.
        servisler.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        servisler.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        servisler.UygulamaKatmaniniEkle();
        servisler.AddSingleton<ICeviriServisi>(Servis);
        servisler.AddSingleton<IGecmisDeposu>(Gecmis);
        servisler.AddSingleton<ISeslendirici>(Seslendirici);
        servisler.AddSingleton<ISaat>(Saat);
        saglayici = servisler.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Arabulucu = saglayici.GetRequiredService<IMediator>();
    }

    public void Dispose() => saglayici.Dispose();
}
