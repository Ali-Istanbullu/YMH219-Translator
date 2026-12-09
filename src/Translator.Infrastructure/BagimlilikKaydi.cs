using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Translator.Application.Ceviriler;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;
using Translator.Infrastructure.Ag;
using Translator.Infrastructure.Ayarlar;
using Translator.Infrastructure.Gecmis;
using Translator.Infrastructure.MyMemory;
using Translator.Infrastructure.Seslendirme;
using Translator.Infrastructure.Zaman;

namespace Translator.Infrastructure;

// Infrastructure servisleri. WinForms'un Program.cs'i cagirir (DI container sadece orada kurulur).
// Loglama (AddLogging + Serilog) Program.cs'te eklenir.
public static class BagimlilikKaydi
{
    public static IServiceCollection AltyapiKatmaniniEkle(this IServiceCollection servisler, UygulamaYollari yollar,
        MyMemoryAyarlari ayarlar)
    {
        servisler.AddSingleton(yollar);
        servisler.AddSingleton(ayarlar);
        servisler.AddSingleton<ISaat, SistemSaati>();
        servisler.AddSingleton<IAgDurumu, SistemAgDurumu>();
        servisler.AddSingleton<IGecmisDeposu, JsonGecmisDeposu>();
        servisler.AddSingleton<ISeslendirici, WindowsSeslendirici>();

        // HttpClient fabrikadan (soket tukenmesi yok). Hat disaridan iceriye:
        //   toplam sure siniri -> yeniden deneme (gecici hatada 2 kez, 1 sn / 2 sn bekleyerek) -> tek deneme siniri.
        servisler.AddHttpClient<ICeviriServisi, MyMemoryCeviriServisi>(istemci =>
            {
                istemci.BaseAddress = ayarlar.AdresTabani;
                istemci.Timeout = Timeout.InfiniteTimeSpan;   // sureler asagidaki hatta
                istemci.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
            })
            .AddResilienceHandler("mymemory", hat =>
            {
                hat.AddTimeout(ayarlar.ToplamZamanAsimi);
                hat.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = ayarlar.YenidenDenemeSayisi,
                    Delay = ayarlar.YenidenDenemeBeklemesi,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = false,
                    ShouldHandle = arguman => ValueTask.FromResult(GeciciHata.Mi(arguman.Outcome)),
                });
                hat.AddTimeout(ayarlar.DenemeZamanAsimi);
            });
        return servisler;
    }
}
