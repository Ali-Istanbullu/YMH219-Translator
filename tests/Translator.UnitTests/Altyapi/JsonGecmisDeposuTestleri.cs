using Microsoft.Extensions.Logging.Abstractions;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Infrastructure.Ayarlar;
using Translator.Infrastructure.Gecmis;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Altyapi;

[TestClass]
public sealed class JsonGecmisDeposuTestleri
{
    private static readonly DateTimeOffset Baslangic = new(2026, 12, 8, 12, 0, 0, TimeSpan.FromHours(3));

    private static CeviriKaydi Kayit(string metin, int dakika = 0) => CeviriKaydi.Olustur(metin, DilListesi.Turkce,
        DilListesi.Ingilizce, new Ceviri(metin + " (en)", [new Alternatif("alt", 50)]), Baslangic.AddMinutes(dakika));

    private static JsonGecmisDeposu Depo(UygulamaYollari yollar) => new(yollar, NullLogger<JsonGecmisDeposu>.Instance);

    [TestMethod]
    public async Task Ekle_DosyayaYazilir_YeniAcilistaEnYeniOnceOkunur()
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(klasor.Yol);
        using (JsonGecmisDeposu depo = Depo(yollar))
        {
            await depo.EkleAsync(Kayit("bir", 1), default);
            await depo.EkleAsync(Kayit("iki", 2), default);
        }

        using JsonGecmisDeposu yeniAcilis = Depo(yollar);
        IReadOnlyList<CeviriKaydi> liste = await yeniAcilis.TumunuGetirAsync(default);

        CollectionAssert.AreEqual(new[] { "iki", "bir" }, liste.Select(k => k.Metin).ToArray());
        Assert.AreEqual(Baslangic.AddMinutes(2), liste[0].Zaman);
        Assert.AreEqual(new Alternatif("alt", 50), liste[0].Alternatifler.Single());
        Assert.IsFalse(File.Exists(yollar.GecmisDosyasi + ".tmp"));
    }

    [TestMethod]
    public async Task Ekle_SinirAsilinca_EnEskilerSilinir()
    {
        using var klasor = new GeciciKlasor();
        using JsonGecmisDeposu depo = Depo(new UygulamaYollari(klasor.Yol));

        for (int i = 0; i < GecmisKurallari.AzamiKayit + 5; i++)
        {
            await depo.EkleAsync(Kayit($"k{i}", i), default);
        }

        IReadOnlyList<CeviriKaydi> liste = await depo.TumunuGetirAsync(default);
        Assert.HasCount(GecmisKurallari.AzamiKayit, liste);
        Assert.AreEqual("k5", liste[^1].Metin);
    }

    [TestMethod]
    public async Task BozukDosya_YedeklenirBosBaslar_SonraYazilabilir()
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(klasor.Yol);
        File.WriteAllText(yollar.GecmisDosyasi, "{ bozuk json");
        using JsonGecmisDeposu depo = Depo(yollar);

        Assert.IsEmpty(await depo.TumunuGetirAsync(default));
        Assert.HasCount(1, Directory.GetFiles(klasor.Yol, "gecmis.bozuk-*.json"));

        await depo.EkleAsync(Kayit("yeni"), default);
        Assert.HasCount(1, await Depo(yollar).TumunuGetirAsync(default));
    }

    [TestMethod]
    public async Task KlasorSilinmis_IlkYazmadaYenidenOlusur()
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(Path.Combine(klasor.Yol, "Translator"));
        using JsonGecmisDeposu depo = Depo(yollar);

        Assert.IsEmpty(await depo.TumunuGetirAsync(default));
        await depo.EkleAsync(Kayit("bir"), default);

        Assert.IsTrue(File.Exists(yollar.GecmisDosyasi));
    }

    [TestMethod]
    public async Task Temizle_DosyaBosKalir()
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(klasor.Yol);
        using JsonGecmisDeposu depo = Depo(yollar);
        await depo.EkleAsync(Kayit("bir"), default);

        await depo.TemizleAsync(default);

        Assert.IsEmpty(await depo.TumunuGetirAsync(default));
        Assert.IsEmpty(await Depo(yollar).TumunuGetirAsync(default));
    }

    [TestMethod]
    public async Task DisaAktar_OkunurJson_TurkceHarflerKacirilmaz()
    {
        using var klasor = new GeciciKlasor();
        using JsonGecmisDeposu depo = Depo(new UygulamaYollari(klasor.Yol));
        await depo.EkleAsync(Kayit("Çay şekerli mi?"), default);
        string hedef = Path.Combine(klasor.Yol, "disari.json");

        await depo.DisaAktarAsync(hedef, default);

        string json = File.ReadAllText(hedef);
        Assert.Contains("Çay şekerli mi?", json);
        Assert.Contains("\"kayitlar\"", json);
        using JsonGecmisDeposu okuyan = Depo(new UygulamaYollari(klasor.Yol));
        File.Copy(hedef, Path.Combine(klasor.Yol, "gecmis.json"), overwrite: true);
        Assert.AreEqual("Çay şekerli mi?", (await okuyan.TumunuGetirAsync(default)).Single().Metin);
    }

    [TestMethod]
    public async Task DisaAktar_KlasorYok_GecmisHatasiTurkceSebep()
    {
        using var klasor = new GeciciKlasor();
        using JsonGecmisDeposu depo = Depo(new UygulamaYollari(klasor.Yol));

        var hata = await Assert.ThrowsExactlyAsync<GecmisHatasi>(() =>
            depo.DisaAktarAsync(Path.Combine(klasor.Yol, "olmayan", "gecmis.json"), default));

        Assert.AreEqual("Geçmiş dışa aktarılamadı: klasör bulunamadı.", hata.Message);
    }

    [TestMethod]
    public async Task ElleBozulmusKayit_AtlanirDigerleriOkunur()
    {
        using var klasor = new GeciciKlasor();
        var yollar = new UygulamaYollari(klasor.Yol);
        File.WriteAllText(yollar.GecmisDosyasi, """
            { "surum": 1, "kayitlar": [
              { "id": "6f1b2c4e-0000-0000-0000-000000000001", "kaynakDilKodu": "tr", "hedefDilKodu": "en",
                "metin": "iyi", "ceviriMetni": "good", "alternatifler": [], "zaman": "2026-12-08T12:00:00+03:00" },
              { "id": "6f1b2c4e-0000-0000-0000-000000000002", "kaynakDilKodu": "xx", "hedefDilKodu": "en",
                "metin": "kotu", "ceviriMetni": "bad", "alternatifler": [], "zaman": "2026-12-08T12:00:00+03:00" },
              null
            ] }
            """);

        IReadOnlyList<CeviriKaydi> liste = await Depo(yollar).TumunuGetirAsync(default);

        Assert.AreEqual("iyi", liste.Single().Metin);
    }
}
