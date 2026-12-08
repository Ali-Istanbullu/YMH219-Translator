using Translator.Application.Diller;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;
using Translator.Domain.Diller;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Application;

[TestClass]
public sealed class SesVeDilTestleri
{
    [TestMethod]
    public async Task SesliOku_HedefDilinSesiyleOkur()
    {
        using var kurulum = new UygulamaKurulumu();

        await kurulum.Arabulucu.Send(new SesliOkuKomutu("Merhaba dünya", "tr"));

        Assert.AreEqual(("Merhaba dünya", DilListesi.Turkce), kurulum.Seslendirici.Okunanlar.Single());
    }

    [TestMethod]
    public async Task SesliOku_BosMetin_DogrulamaHatasi()
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new SesliOkuKomutu(" ", "tr")));

        Assert.AreEqual("Okunacak çeviri yok.", hata.Mesajlar.Single());
        Assert.IsEmpty(kurulum.Seslendirici.Okunanlar);
    }

    [TestMethod]
    public async Task Diller_MenuSirasiyla()
    {
        using var kurulum = new UygulamaKurulumu();

        IReadOnlyList<DilDto> diller = await kurulum.Arabulucu.Send(new DillerSorgusu());

        Assert.HasCount(10, diller);
        Assert.AreEqual(new DilDto("tr", "Türkçe"), diller[0]);
        Assert.AreEqual("English", diller[1].ToString());
    }
}
