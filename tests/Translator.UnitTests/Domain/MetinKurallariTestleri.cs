using Translator.Domain.Ceviriler;

namespace Translator.UnitTests.Domain;

[TestClass]
public sealed class MetinKurallariTestleri
{
    [TestMethod]
    [DataRow("abc", 3)]
    [DataRow("ş", 2)]      // Turkce harfler UTF-8'de 2 bayt
    [DataRow("日", 3)]     // Japonca/Cince 3 bayt
    [DataRow("", 0)]
    public void BaytSayisi_UTF8BaytiniSayar(string metin, int beklenen) =>
        Assert.AreEqual(beklenen, MetinKurallari.BaytSayisi(metin));

    [TestMethod]
    public void SigarMi_Sinir500Bayt()
    {
        Assert.IsTrue(MetinKurallari.SigarMi(new string('a', 500)));
        Assert.IsFalse(MetinKurallari.SigarMi(new string('a', 501)));
        Assert.IsTrue(MetinKurallari.SigarMi(new string('ş', 250)));
        Assert.IsFalse(MetinKurallari.SigarMi(new string('ş', 251)));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   \n\t ")]
    public void BosMu_BoslukDaBostur(string? metin) => Assert.IsTrue(MetinKurallari.BosMu(metin));
}
