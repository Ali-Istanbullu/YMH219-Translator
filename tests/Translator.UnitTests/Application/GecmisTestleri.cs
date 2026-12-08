using Translator.Application.Ceviriler;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Application;

[TestClass]
public sealed class GecmisTestleri
{
    private static CeviriKaydi Kayit(string metin, int gun) => CeviriKaydi.Olustur(metin, DilListesi.Turkce,
        DilListesi.Ingilizce, new Ceviri(metin + " (en)", []), new DateTimeOffset(2026, 12, gun, 12, 0, 0, TimeSpan.Zero));

    [TestMethod]
    public async Task Sorgu_EnYeniOnce()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Gecmis.Kayitlar.AddRange([Kayit("bir", 1), Kayit("uc", 3), Kayit("iki", 2)]);

        IReadOnlyList<CeviriKaydiDto> liste = await kurulum.Arabulucu.Send(new GecmisSorgusu());

        CollectionAssert.AreEqual(new[] { "uc", "iki", "bir" }, liste.Select(k => k.Metin).ToArray());
    }

    [TestMethod]
    public async Task Temizle_DepoyuTemizler()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Gecmis.Kayitlar.Add(Kayit("bir", 1));

        await kurulum.Arabulucu.Send(new GecmisiTemizleKomutu());

        Assert.IsTrue(kurulum.Gecmis.Temizlendi);
        Assert.IsEmpty(kurulum.Gecmis.Kayitlar);
    }

    [TestMethod]
    public async Task DisaAktar_JsonYolu_DepoyaGider()
    {
        using var kurulum = new UygulamaKurulumu();

        await kurulum.Arabulucu.Send(new GecmisiDisaAktarKomutu(@"C:\Users\ali\Desktop\gecmis.JSON"));

        Assert.AreEqual(@"C:\Users\ali\Desktop\gecmis.JSON", kurulum.Gecmis.DisaAktarilanYol);
    }

    [TestMethod]
    [DataRow("", "Kaydedilecek dosyayı seçin.")]
    [DataRow(@"C:\gecmis.txt", "Geçmiş .json dosyası olarak kaydedilir.")]
    public async Task DisaAktar_GecersizYol_DogrulamaHatasi(string yol, string beklenen)
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new GecmisiDisaAktarKomutu(yol)));

        Assert.AreEqual(beklenen, hata.Mesajlar[0]);
        Assert.IsNull(kurulum.Gecmis.DisaAktarilanYol);
    }

    [TestMethod]
    public async Task DosyaHatasi_GecmisHatasiOlarakGelir()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Gecmis.YazmaHatasi = new GecmisHatasi("Geçmiş temizlenemedi.", new UnauthorizedAccessException());

        await Assert.ThrowsExactlyAsync<GecmisHatasi>(() => kurulum.Arabulucu.Send(new GecmisiTemizleKomutu()));
    }
}
