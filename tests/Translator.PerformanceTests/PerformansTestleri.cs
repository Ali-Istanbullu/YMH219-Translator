using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Infrastructure.Ayarlar;
using Translator.Infrastructure.Gecmis;
using Translator.Infrastructure.MyMemory;

namespace Translator.PerformanceTests;

[TestClass]
[TestCategory("Performance")]
public sealed class PerformansTestleri
{
    public TestContext TestContext { get; set; } = null!;

    // 20 eslesmeli bir MyMemory cevabi (gercekte genelde 3-10).
    private static string BuyukCevap()
    {
        var eslesmeler = new StringBuilder();
        for (int i = 0; i < 20; i++)
        {
            eslesmeler.Append($$"""{"id":"{{i}}","segment":"book","translation":"çeviri {{i}}","quality":"74","match":0.{{50 + i}}},""");
        }
        return $$"""{"responseData":{"translatedText":"Rezervasyon","match":1},"quotaFinished":false,"responseStatus":200,"responseDetails":"","matches":[{{eslesmeler.ToString().TrimEnd(',')}}]}""";
    }

    [TestMethod]
    public void MyMemoryCevabiCozme_10000Kez()
    {
        string govde = BuyukCevap();
        MyMemoryCevapCozucu.Coz(govde, "book");   // isinma

        var olcum = Stopwatch.StartNew();
        for (int i = 0; i < 10_000; i++)
        {
            MyMemoryCevapCozucu.Coz(govde, "book");
        }
        olcum.Stop();

        double tekCozumMikrosaniye = olcum.Elapsed.TotalMicroseconds / 10_000;
        TestContext.WriteLine($"Tek cevap cozme: {tekCozumMikrosaniye:F1} µs (10.000 kez {olcum.ElapsedMilliseconds} ms)");
        Assert.IsLessThan(ESIK_COZME_MIKROSANIYE, tekCozumMikrosaniye);
    }

    [TestMethod]
    public async Task Gecmis200Kayit_YazmaVeIlkOkuma()
    {
        string klasor = Path.Combine(Path.GetTempPath(), "translator-perf-" + Guid.NewGuid().ToString("N"));
        var yollar = new UygulamaYollari(klasor);
        try
        {
            using (var depo = new JsonGecmisDeposu(yollar, NullLogger<JsonGecmisDeposu>.Instance))
            {
                for (int i = 0; i < GecmisKurallari.AzamiKayit; i++)
                {
                    await depo.EkleAsync(Kayit(i), default);
                }

                // Gecmis doluyken bir ceviri daha: butun dosya yeniden yazilir.
                var yazma = Stopwatch.StartNew();
                await depo.EkleAsync(Kayit(999), default);
                yazma.Stop();
                TestContext.WriteLine($"Dolu gecmise ekleme (200 kayit yazilir): {yazma.Elapsed.TotalMilliseconds:F1} ms");
                Assert.IsLessThan(ESIK_EKLEME_MS, yazma.Elapsed.TotalMilliseconds);
            }

            // Uygulama acilisi: dosyadan ilk okuma.
            using var yeni = new JsonGecmisDeposu(yollar, NullLogger<JsonGecmisDeposu>.Instance);
            var okuma = Stopwatch.StartNew();
            IReadOnlyList<CeviriKaydi> liste = await yeni.TumunuGetirAsync(default);
            okuma.Stop();
            TestContext.WriteLine($"Acilista 200 kaydi okuma: {okuma.Elapsed.TotalMilliseconds:F1} ms " +
                $"(dosya {new FileInfo(yollar.GecmisDosyasi).Length / 1024} KB)");
            Assert.HasCount(GecmisKurallari.AzamiKayit, liste);
            Assert.IsLessThan(ESIK_OKUMA_MS, okuma.Elapsed.TotalMilliseconds);
        }
        finally
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    // 500 baytlik metin + 10 alternatifli kayit (en buyuk gercekci kayit).
    private static CeviriKaydi Kayit(int sira) => CeviriKaydi.Olustur(
        new string('ş', 240) + sira, DilListesi.Turkce, DilListesi.Ingilizce,
        new Ceviri(new string('s', 480), Enumerable.Range(0, 10).Select(i => new Alternatif($"alternatif {i}", 70)).ToList()),
        new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero).AddSeconds(sira));

    // Esikler olcumle kondu. Gelistirici bilgisayari (09.12.2026, AMD Athlon Silver 7120U, 2 cekirdek, Release):
    // cozme 155 µs, dolu gecmise ekleme 24,2 ms, acilista okuma 46,2 ms (dosya 405 KB) -> esikler ~4-6 kat pay birakir.
    // (Linux kapsayicida 3 calisma: 58-71 µs, 3-7 ms, 24-26 ms.)
    private const double ESIK_COZME_MIKROSANIYE = 700;
    private const double ESIK_EKLEME_MS = 100;
    private const double ESIK_OKUMA_MS = 300;
}
