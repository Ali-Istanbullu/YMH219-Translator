using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Extensions.Logging;
using Translator.Application;
using Translator.Infrastructure;
using Translator.Infrastructure.Ayarlar;
using Translator.Infrastructure.Gunluk;
using Translator.Presentation;
using Translator.WinForms.Formlar;
using Translator.WinForms.Platform;
using WinFormsUygulamasi = System.Windows.Forms.Application;

namespace Translator.WinForms;

// ================================================================================
//  TRANSLATOR BASLANGIC NOKTASI ve "KOMPOZISYON KOKU"
//   1) Genel hata yakalayici ve log
//   2) Katmanlar birbirine baglanir: DI container SADECE burada kurulur
//   3) Pencere acilir; kapaninca suren ceviri/okuma birakilir
// ================================================================================
internal static class Program
{
    // Smoke testi exe'yi gecici bir veri klasoruyle acar (gercek gecmisine dokunmaz).
    internal const string VeriKlasoruDegiskeni = "TRANSLATOR_VERI_KLASORU";

    [STAThread]
    private static void Main()
    {
        var genelHataYakalayici = new GenelHataYakalayici();
        genelHataYakalayici.Kur();

        ApplicationConfiguration.Initialize();

        UygulamaYollari yollar = Environment.GetEnvironmentVariable(VeriKlasoruDegiskeni) is { Length: > 0 } klasor
            ? new UygulamaYollari(klasor)
            : UygulamaYollari.Varsayilan();
        using Logger gunluk = GunlukKurulumu.Olustur(yollar);
        genelHataYakalayici.GunluguAta(gunluk);
        gunluk.Information("Translator {Surum} acildi", WinFormsUygulamasi.ProductVersion);

        try
        {
            using ServiceProvider servisler = ServisleriKur(yollar, gunluk);
            servisler.GetRequiredService<AnaSunucu>();   // sunucu olusurken formun olaylarina baglanir
            WinFormsUygulamasi.Run(servisler.GetRequiredService<AnaForm>());
        }
        catch (Exception hata) when (!DerlemeModu.HataAyiklamaMi)   // Debug'da debugger dursun
        {
            gunluk.Fatal(hata, "Translator baslatilamadi");
            MessageBox.Show("Translator başlatılamadı. Ayrıntı log dosyasında.", GenelHataYakalayici.Baslik,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            gunluk.Information("Translator kapandi");
        }
    }

    // ================= DI KURULUMU (hepsi Singleton: tek pencere) =================
    // internal: smoke testleri ayni kayitlarla container'i kurabilsin.
    internal static ServiceProvider ServisleriKur(UygulamaYollari yollar, Serilog.ILogger gunluk)
    {
        // Ayarlar DI kurulmadan once okunur (HttpClient adresi/e-posta onlara bagli).
        using var gunlukFabrikasi = new SerilogLoggerFactory(gunluk);
        MyMemoryAyarlari ayarlar = AyarOkuyucu.Oku(yollar, gunlukFabrikasi.CreateLogger("Ayarlar"));

        var servisler = new ServiceCollection();
        servisler.AddLogging(log => log.AddSerilog(gunluk));
        servisler.UygulamaKatmaniniEkle();
        servisler.AltyapiKatmaniniEkle(yollar, ayarlar);
        servisler.SunumKatmaniniEkle();

        // ---- Pencere: hem kendisi (Application.Run) hem gorunum (AnaSunucu) olarak ayni ornek ----
        servisler.AddSingleton<AnaForm>();
        servisler.AddSingleton<IAnaGorunum>(saglayici => saglayici.GetRequiredService<AnaForm>());

        return servisler.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
