using System.Net;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Altyapi;

[TestClass]
public sealed class MyMemoryCeviriServisiTestleri
{
    private const string BasariliCevap = """
        {
          "responseData": { "translatedText": "Merhaba d&#252;nya", "match": 1 },
          "quotaFinished": false,
          "responseStatus": 200,
          "responseDetails": "",
          "matches": [
            { "segment": "Hello world", "translation": "Merhaba dünya", "match": 1 },
            { "segment": "Hello, world!", "translation": "Selam dünya", "match": 0.74 },
            { "segment": "hello world", "translation": "selam DÜNYA", "match": 0.7 },
            { "segment": "HELLO WORLD", "translation": "Merhabalar", "quality": "85" },
            { "segment": "Hello world", "translation": "  ", "match": 0.5 },
            { "segment": "Hello world again", "translation": "Yine merhaba dünya", "match": 0.9 },
            { "translation": "Segmentsiz", "match": 0.9 }
          ]
        }
        """;

    private static readonly Dil Fransizca = DilListesi.Getir("fr");

    [TestMethod]
    public async Task Basarili_SadeceAyniCumleninTekilAlternatifleri_BenzerlikSirasiyla()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json(BasariliCevap);

        Ceviri ceviri = await kurulum.Servis.CevirAsync("Hello world", DilListesi.Ingilizce, DilListesi.Turkce, default);

        Assert.AreEqual("Merhaba dünya", ceviri.Metin);   // &#252; -> ü
        CollectionAssert.AreEqual(
            new[] { new Alternatif("Merhabalar", 85), new Alternatif("Selam dünya", 74) },
            ceviri.Alternatifler.ToArray());
    }

    [TestMethod]
    public async Task GercekCevap_Book_SozlukAlternatifleri()
    {
        // MyMemory'nin gercek cevabi (08.12.2026, "book" en|tr), alanlar kisaltildi. "quality" metin, "match" oran.
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json("""
            {"responseData":{"translatedText":"Rezervasyon","match":1},"quotaFinished":false,"mtLangSupported":null,
             "responseDetails":"","responseStatus":200,"responderId":null,"exception_code":null,"matches":[
              {"id":"1","segment":"book","translation":"Rezervasyon","quality":"74","match":1,"penalty":0},
              {"id":"2","segment":"book","translation":"rezervasyon yap\u0131n","quality":"74","match":0.99,"penalty":0},
              {"id":"3","segment":"book","translation":"kitap","quality":"74","match":0.99,"penalty":0}]}
            """);

        Ceviri ceviri = await kurulum.Servis.CevirAsync("book", DilListesi.Ingilizce, DilListesi.Turkce, default);

        Assert.AreEqual("Rezervasyon", ceviri.Metin);
        CollectionAssert.AreEqual(
            new[] { new Alternatif("rezervasyon yapın", 99), new Alternatif("kitap", 99) },
            ceviri.Alternatifler.ToArray());
    }

    [TestMethod]
    public async Task GercekCevap_SelamNaber_BenzerAmaFarkliCumleElenir()
    {
        // MyMemory'nin gercek cevabi (09.12.2026, "selam naber" tr|en). "selam naber kiz" -> "Naber kiz" baska bir
        // cumlenin (hatali) cevirisi: sozluge GIRMEZ. "Selam, naber?" ana ceviriyle ayni: tekrar etmez.
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json("""
            {"responseData":{"translatedText":"Hey, what's up?","match":0.95},"quotaFinished":false,
             "responseDetails":"","responseStatus":200,"matches":[
              {"segment":"Selam, naber?","translation":"Hey, what's up?","source":"tr-TR","target":"en-GB","quality":"74","match":0.95},
              {"segment":"selam naber kiz","translation":"Naber kiz","source":"tr-TR","target":"en-US","quality":"100","match":0.88},
              {"segment":"selam naber","translation":"Hi, how are you?","source":"tr-TR","target":"en-GB","quality":70,"match":0.85}]}
            """);

        Ceviri ceviri = await kurulum.Servis.CevirAsync("selam naber", DilListesi.Turkce, DilListesi.Ingilizce, default);

        Assert.AreEqual("Hey, what's up?", ceviri.Metin);
        Assert.AreEqual(new Alternatif("Hi, how are you?", 85), ceviri.Alternatifler.Single());
    }

    [TestMethod]
    public async Task TurkceBuyukKucukHarf_AyniCumleSayilir()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json("""
            {"responseData":{"translatedText":"light"},"responseStatus":200,"matches":[
              {"segment":"IŞIK","translation":"lamp","match":0.9}]}
            """);

        Ceviri ceviri = await kurulum.Servis.CevirAsync("ışık", DilListesi.Turkce, DilListesi.Ingilizce, default);

        Assert.AreEqual("lamp", ceviri.Alternatifler.Single().Metin);
    }

    [TestMethod]
    public async Task Istek_MetinVeDilCiftiKacirilir_EpostaYoksaDeYok()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json(BasariliCevap);

        await kurulum.Servis.CevirAsync("Çay & şeker?", DilListesi.Turkce, Fransizca, default);

        Uri adres = kurulum.Http.Istekler.Single();
        Assert.AreEqual("https://api.mymemory.translated.net/get", adres.GetLeftPart(UriPartial.Path));
        Assert.AreEqual("?q=Çay & şeker?&langpair=tr|fr", Uri.UnescapeDataString(adres.Query));
        Assert.Contains("q=%C3%87ay%20%26%20%C5%9Feker%3F", adres.AbsoluteUri);
    }

    [TestMethod]
    public async Task Istek_EpostaVarsaDeParametresiEklenir()
    {
        using var kurulum = new AltyapiKurulumu(eposta: "ali@ornek.com");
        kurulum.Http.Json(BasariliCevap);

        await kurulum.Servis.CevirAsync("Merhaba", DilListesi.Turkce, DilListesi.Ingilizce, default);

        StringAssert.EndsWith(Uri.UnescapeDataString(kurulum.Http.Istekler.Single().Query), "&de=ali@ornek.com");
    }

    [TestMethod]
    [DataRow("""{ "responseData": { "translatedText": "MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY" }, "quotaFinished": true, "responseStatus": 429 }""")]
    [DataRow("""{ "responseData": { "translatedText": "x" }, "responseStatus": "429" }""")]
    // Gercek cevap (08.12.2026, gunluk hak dolu IP'den): quotaFinished null, matches bos METIN.
    [DataRow("""{"responseData":{"translatedText":"MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY. NEXT AVAILABLE IN  24 HOURS 00 MINUTES 00 SECONDS VISIT HTTPS:\/\/MYMEMORY.TRANSLATED.NET\/DOC\/USAGELIMITS.PHP TO TRANSLATE MORE"},"quotaFinished":null,"mtLangSupported":null,"responseDetails":"MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY.","responseStatus":429,"responderId":null,"exception_code":null,"matches":""}""")]
    [DataRow("""{ "responseData": { "translatedText": "MYMEMORY WARNING: ..." }, "responseStatus": 200 }""")]
    public async Task GunlukHakDoldu_KotaDoldu_TekrarDenenmez(string govde)
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json(govde);

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.KotaDoldu);
        Assert.HasCount(1, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task Http429_KotaDoldu_TekrarDenenmez()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Durum(HttpStatusCode.TooManyRequests);

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.KotaDoldu);
        Assert.HasCount(1, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task Http500Hep_IkiKezDahaDenenir_SonraSunucuHatasi()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Durum(HttpStatusCode.InternalServerError);

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.SunucuHatasi);
        Assert.HasCount(3, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task GeciciHatadanSonraBasari_KullaniciHataGormez()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Durum(HttpStatusCode.ServiceUnavailable).Hata(new HttpRequestException("baglanti koptu"))
            .Json(BasariliCevap);

        Ceviri ceviri = await kurulum.Servis.CevirAsync("Hello", DilListesi.Ingilizce, DilListesi.Turkce, default);

        Assert.AreEqual("Merhaba dünya", ceviri.Metin);
        Assert.HasCount(3, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task Http404_TekrarDenenmez_SunucuHatasi()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Durum(HttpStatusCode.NotFound);

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.SunucuHatasi);
        Assert.HasCount(1, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task InternetYok_Cevrimdisi()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Hata(new HttpRequestException("Ad cozulemedi (api.mymemory.translated.net:443)"));

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.Cevrimdisi);
        Assert.HasCount(3, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task ServisCevapVermiyor_ZamanAsimi()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Bekle(TimeSpan.FromSeconds(30));

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.ZamanAsimi);
        Assert.HasCount(3, kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task AgKartiBagliDegil_IstekGonderilmeden_Cevrimdisi()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Ag.BagliSirasi = [false];

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.Cevrimdisi);
        Assert.IsEmpty(kurulum.Http.Istekler);
    }

    [TestMethod]
    public async Task SureDolduVeAgYok_ZamanAsimiDegilCevrimdisi()
    {
        // 09.12.2026, Ali'nin bilgisayari: Wi-Fi kapaliyken Windows sunucu adini cozerken bekledi, sure doldu ve
        // "zamaninda cevap vermedi" yazdi. Istek gonderilirken ag gorunuyordu, sure dolunca yoktu.
        using var kurulum = new AltyapiKurulumu();
        kurulum.Ag.BagliSirasi = [true, false];
        kurulum.Http.Bekle(TimeSpan.FromSeconds(30));

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.Cevrimdisi);
    }

    [TestMethod]
    public async Task KullaniciIptalEtti_CeviriHatasiDegil_IptalGelir()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Bekle(TimeSpan.FromSeconds(30));
        using var iptal = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            kurulum.Servis.CevirAsync("Hello", DilListesi.Ingilizce, DilListesi.Turkce, iptal.Token));
    }

    [TestMethod]
    [DataRow("bu json degil")]
    [DataRow("[1, 2]")]
    [DataRow("""{ "responseData": { "translatedText": "" }, "responseStatus": 200 }""")]
    [DataRow("""{ "responseStatus": 200 }""")]
    public async Task AnlasilmayanCevap_GecersizCevap(string govde)
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json(govde);

        await CeviriHatasiBekle(kurulum, CeviriHataTuru.GecersizCevap);
    }

    [TestMethod]
    public async Task DilCiftiReddedildi_SunucuHatasi_AyrintiIcHatada()
    {
        using var kurulum = new AltyapiKurulumu();
        kurulum.Http.Json("""{ "responseData": { "translatedText": "INVALID LANGUAGE PAIR" }, "responseStatus": 403, "responseDetails": "INVALID LANGUAGE PAIR" }""");

        CeviriHatasi hata = await CeviriHatasiBekle(kurulum, CeviriHataTuru.SunucuHatasi);
        StringAssert.Contains(hata.InnerException?.Message, "403");
    }

    private static async Task<CeviriHatasi> CeviriHatasiBekle(AltyapiKurulumu kurulum, CeviriHataTuru beklenen)
    {
        CeviriHatasi hata = await Assert.ThrowsExactlyAsync<CeviriHatasi>(() =>
            kurulum.Servis.CevirAsync("Hello", DilListesi.Ingilizce, DilListesi.Turkce, default));
        Assert.AreEqual(beklenen, hata.Tur);
        return hata;
    }
}
