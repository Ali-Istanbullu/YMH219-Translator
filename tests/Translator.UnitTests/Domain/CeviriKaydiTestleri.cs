using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Domain.Ortak;

namespace Translator.UnitTests.Domain;

[TestClass]
public sealed class CeviriKaydiTestleri
{
    private static readonly Ceviri Sonuc = new("Hello", []);
    private static readonly DateTimeOffset Zaman = new(2026, 12, 8, 20, 0, 0, TimeSpan.FromHours(3));

    [TestMethod]
    public void Olustur_MetniKirpar_DilKodlariniVeZamaniYazar()
    {
        var kayit = CeviriKaydi.Olustur("  Merhaba \n", DilListesi.Turkce, DilListesi.Ingilizce, Sonuc, Zaman);

        Assert.AreEqual("Merhaba", kayit.Metin);
        Assert.AreEqual("tr", kayit.KaynakDilKodu);
        Assert.AreEqual("en", kayit.HedefDilKodu);
        Assert.AreEqual("Hello", kayit.CeviriMetni);
        Assert.AreEqual(Zaman, kayit.Zaman);
        Assert.AreNotEqual(Guid.Empty, kayit.Id);
    }

    [TestMethod]
    public void Olustur_AyniDil_DomainHatasi() =>
        Assert.ThrowsExactly<DomainHatasi>(() =>
            CeviriKaydi.Olustur("Merhaba", DilListesi.Turkce, DilListesi.Turkce, Sonuc, Zaman));

    [TestMethod]
    public void Olustur_BosMetin_DomainHatasi() =>
        Assert.ThrowsExactly<DomainHatasi>(() =>
            CeviriKaydi.Olustur("  ", DilListesi.Turkce, DilListesi.Ingilizce, Sonuc, Zaman));
}
