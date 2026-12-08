using Microsoft.Extensions.DependencyInjection;
using Translator.Application.Ceviriler;
using Translator.Infrastructure;
using Translator.Infrastructure.Ayarlar;

namespace Translator.UnitTests.Sahteler;

// Gercek Infrastructure kaydi (HttpClient + yeniden deneme hatti dahil), ag yerine SahteHttpIsleyici.
// Sureler kisa: deneme 300 ms, bekleme 1 ms, toplam 3 sn.
internal sealed class AltyapiKurulumu : IDisposable
{
    private readonly ServiceProvider saglayici;

    public SahteHttpIsleyici Http { get; } = new();
    public ICeviriServisi Servis => saglayici.GetRequiredService<ICeviriServisi>();

    public AltyapiKurulumu(string? eposta = null)
    {
        var ayarlar = new MyMemoryAyarlari
        {
            Eposta = eposta,
            DenemeZamanAsimi = TimeSpan.FromMilliseconds(300),
            ToplamZamanAsimi = TimeSpan.FromSeconds(3),
            YenidenDenemeBeklemesi = TimeSpan.FromMilliseconds(1),
        };
        var servisler = new ServiceCollection();
        servisler.AddLogging();
        servisler.AltyapiKatmaniniEkle(new UygulamaYollari(Path.GetTempPath()), ayarlar);
        servisler.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => Http));
        saglayici = servisler.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    public void Dispose() => saglayici.Dispose();
}
