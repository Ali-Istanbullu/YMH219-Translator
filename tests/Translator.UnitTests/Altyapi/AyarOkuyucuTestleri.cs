using Microsoft.Extensions.Logging.Abstractions;
using Translator.Infrastructure.Ayarlar;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Altyapi;

[TestClass]
public sealed class AyarOkuyucuTestleri
{
    [TestMethod]
    [DataRow(null, null)]                                        // dosya yok
    [DataRow("""{ "MyMemoryEposta": " ali@ornek.com " }""", "ali@ornek.com")]
    [DataRow("""{ "MyMemoryEposta": "eposta-degil" }""", null)]
    [DataRow("""{ "MyMemoryEposta": "" }""", null)]
    [DataRow("{ bozuk", null)]
    public void Oku_EpostaSadeceGecerliyseKullanilir(string? dosyaIcerigi, string? beklenen)
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(klasor.Yol);
        if (dosyaIcerigi is not null)
        {
            File.WriteAllText(yollar.AyarDosyasi, dosyaIcerigi);
        }

        MyMemoryAyarlari ayarlar = AyarOkuyucu.Oku(yollar, NullLogger.Instance);

        Assert.AreEqual(beklenen, ayarlar.Eposta);
        Assert.AreEqual(2, ayarlar.YenidenDenemeSayisi);   // gerisi varsayilan
    }
}
