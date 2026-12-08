using Translator.Domain.Diller;
using Translator.Domain.Ortak;

namespace Translator.UnitTests.Domain;

[TestClass]
public sealed class DilListesiTestleri
{
    [TestMethod]
    public void Liste_OnDil_TurkceIlk_KodlarTekil()
    {
        Assert.HasCount(10, DilListesi.Hepsi);
        Assert.AreEqual(DilListesi.Turkce, DilListesi.Hepsi[0]);
        Assert.HasCount(10, DilListesi.Hepsi.Select(d => d.Kod.ToLowerInvariant()).Distinct());
        Assert.IsTrue(DilListesi.Hepsi.All(d => d.KulturKodu.Length >= 5 && d.Ad.Length > 0));
    }

    [TestMethod]
    public void Bul_BuyukKucukHarfeBakmaz() => Assert.AreEqual("中文", DilListesi.Bul("ZH-cn")?.Ad);

    [TestMethod]
    [DataRow("xx")]
    [DataRow("")]
    [DataRow(null)]
    public void Bul_BilinmeyenDil_Null(string? kod) => Assert.IsNull(DilListesi.Bul(kod));

    [TestMethod]
    public void Getir_BilinmeyenDil_DomainHatasi() =>
        Assert.ThrowsExactly<DomainHatasi>(() => DilListesi.Getir("xx"));
}
