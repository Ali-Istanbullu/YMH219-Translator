using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Translator.Application.Ceviriler;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Infrastructure.Ayarlar;
using Translator.Presentation;
using Translator.WinForms.Formlar;
using TranslatorProgram = Translator.WinForms.Program;

namespace Translator.SmokeTests;

[TestClass]
[TestCategory("Smoke")]
public sealed class UygulamaSmokeTestleri
{
    private string klasor = null!;

    [TestInitialize]
    public void Hazirla()
    {
        klasor = Path.Combine(Path.GetTempPath(), "translator-smoke-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(klasor);
    }

    [TestCleanup]
    public void Temizle()
    {
        if (Directory.Exists(klasor))
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    private ServiceProvider Servisler() => TranslatorProgram.ServisleriKur(new UygulamaYollari(klasor), Logger.None);

    // Translator.exe'deki GERCEK DI kayitlari eksiksiz mi (ValidateOnBuild), pencere ve sunucu olusuyor mu?
    [TestMethod]
    public void DI_GercekKayitlarlaKurulur()
    {
        using ServiceProvider servisler = Servisler();

        Assert.IsNotNull(servisler.GetRequiredService<AnaSunucu>());
        Assert.AreSame(servisler.GetRequiredService<AnaForm>(), servisler.GetRequiredService<IAnaGorunum>());
    }

    // Exe acilir, pencere gelir, kapat denince duzgun (0 koduyla) kapanir; log yazilir.
    [TestMethod]
    public void Exe_AcilirVeDuzgunKapanir()
    {
        string exe = Path.Combine(AppContext.BaseDirectory, "Translator.exe");
        if (!File.Exists(exe))
        {
            Assert.Inconclusive($"Exe bulunamadi: {exe}");
        }

        var bilgi = new ProcessStartInfo(exe) { UseShellExecute = false };
        bilgi.Environment[TranslatorProgram.VeriKlasoruDegiskeni] = klasor;
        using Process surec = Process.Start(bilgi)!;
        try
        {
            var sayac = Stopwatch.StartNew();
            while (surec.MainWindowHandle == IntPtr.Zero && !surec.HasExited && sayac.ElapsedMilliseconds < 15000)
            {
                Thread.Sleep(100);
                surec.Refresh();
            }
            Assert.IsFalse(surec.HasExited, $"Translator acilir acilmaz kapandi. Log: {klasor}\\logs");
            Assert.AreNotEqual(IntPtr.Zero, surec.MainWindowHandle, "15 sn icinde pencere acilmadi.");

            surec.CloseMainWindow();
            Assert.IsTrue(surec.WaitForExit(10000), "Kapat denince 10 sn icinde kapanmadi.");
            Assert.AreEqual(0, surec.ExitCode);
        }
        finally
        {
            if (!surec.HasExited)
            {
                surec.Kill();
            }
        }
        string log = File.ReadAllText(Directory.GetFiles(Path.Combine(klasor, "logs")).Single());
        StringAssert.Contains(log, "acildi");
        StringAssert.Contains(log, "kapandi");
    }

    // Gercek MyMemory: "book" en -> tr (08.12.2026'da "Rezervasyon" + "kitap" dondu).
    [TestMethod]
    public async Task GercekMyMemory_CeviriVeAlternatifGelir()
    {
        using ServiceProvider servisler = Servisler();
        var servis = servisler.GetRequiredService<ICeviriServisi>();

        Ceviri ceviri;
        try
        {
            ceviri = await servis.CevirAsync("book", DilListesi.Ingilizce, DilListesi.Turkce, CancellationToken.None);
        }
        catch (CeviriHatasi hata) when (hata.Tur is CeviriHataTuru.Cevrimdisi or CeviriHataTuru.KotaDoldu)
        {
            Assert.Inconclusive($"MyMemory'ye ulasilamadi ya da gunluk hak dolu: {hata.Tur}");
            return;
        }

        Assert.IsFalse(string.IsNullOrWhiteSpace(ceviri.Metin));
        Assert.IsNotEmpty(ceviri.Alternatifler);
    }

    // Gercek Windows sesi: Turkce kisa bir cumle okunur (bilgisayarda "Merhaba" duyulur).
    [TestMethod]
    public async Task GercekSes_TurkceOkunur()
    {
        using ServiceProvider servisler = Servisler();
        var seslendirici = servisler.GetRequiredService<ISeslendirici>();
        using var sinir = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        try
        {
            await seslendirici.OkuAsync("Merhaba", DilListesi.Turkce, sinir.Token);
        }
        catch (SesHatasi hata)
        {
            Assert.Inconclusive($"Turkce ses ya da ses cihazi yok: {hata.Message}");
        }
    }
}
