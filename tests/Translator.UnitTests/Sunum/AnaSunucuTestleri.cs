using System.Net.Http;
using Translator.Application.Ceviriler;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Presentation;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Sunum;

[TestClass]
public sealed class AnaSunucuTestleri
{
    private static async Task<UygulamaKurulumu> Baslamis(string metin = "Hello world")
    {
        var kurulum = new UygulamaKurulumu();
        await kurulum.Sunucu.BaslatAsync();
        kurulum.Gorunum.KaynakMetin = metin;
        return kurulum;
    }

    [TestMethod]
    public async Task Baslat_DillerTrdenEnye_GecmisGosterilir_OkumaKapali()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Gecmis.Kayitlar.Add(CeviriKaydi.Olustur("eski", DilListesi.Turkce, DilListesi.Ingilizce,
            new Ceviri("old", []), kurulum.Saat.Simdi));

        await kurulum.Sunucu.BaslatAsync();

        SahteGorunum g = kurulum.Gorunum;
        Assert.HasCount(10, g.Diller);
        Assert.AreEqual(("tr", "en"), (g.KaynakDilKodu, g.HedefDilKodu));
        Assert.AreEqual("eski", g.Gecmis.Single().Metin);
        Assert.AreEqual((false, false), g.Okuma);
        Assert.AreEqual(DurumTuru.Bilgi, g.Durum.Tur);
    }

    [TestMethod]
    public async Task Sayac_UTF8Bayt()
    {
        using var kurulum = await Baslamis("şeker");

        kurulum.Sunucu.SayaciGuncelle();

        Assert.AreEqual((6, 500), kurulum.Gorunum.Sayac);   // ş = 2 bayt
    }

    [TestMethod]
    public async Task Cevir_Basarili_CeviriAlternatiflerGecmisGosterilir()
    {
        using var kurulum = await Baslamis();
        kurulum.Gorunum.DilleriSec("en", "tr");

        await kurulum.Sunucu.CevirAsync();

        SahteGorunum g = kurulum.Gorunum;
        Assert.AreEqual("Merhaba dünya", g.Ceviri);
        Assert.AreEqual("Selam dünya", g.Alternatifler.Single().Metin);
        Assert.AreEqual("Hello world", g.Gecmis[0].Metin);
        Assert.AreEqual(("Çevrildi (English → Türkçe).", DurumTuru.Basari), g.Durum);
        CollectionAssert.AreEqual(new[] { true, false }, g.CeviriyorGecmisi);   // dugme kilitlenip acildi
        Assert.AreEqual((true, false), g.Okuma);
        Assert.IsEmpty(g.Hatalar);
    }

    [TestMethod]
    public async Task Cevir_BosMetin_DurumdaUyari_PencereAcilmaz_ServiseGitmez()
    {
        using var kurulum = await Baslamis("  ");

        await kurulum.Sunucu.CevirAsync();

        Assert.AreEqual(("Çevrilecek metni yazın.", DurumTuru.Uyari), kurulum.Gorunum.Durum);
        Assert.IsEmpty(kurulum.Gorunum.Hatalar);
        Assert.IsEmpty(kurulum.Servis.Istekler);
        CollectionAssert.AreEqual(new[] { true, false }, kurulum.Gorunum.CeviriyorGecmisi);
    }

    [TestMethod]
    public async Task Cevir_Cevrimdisi_MesajPenceresiVeDurum_UygulamaDevamEder()
    {
        using var kurulum = await Baslamis();
        kurulum.Servis.Hata = new CeviriHatasi(CeviriHataTuru.Cevrimdisi, new HttpRequestException("yok"));

        await kurulum.Sunucu.CevirAsync();

        string mesaj = new CeviriHatasi(CeviriHataTuru.Cevrimdisi).Message;
        Assert.AreEqual(("Çeviri yapılamadı", mesaj), kurulum.Gorunum.Hatalar.Single());
        Assert.AreEqual((mesaj, DurumTuru.Hata), kurulum.Gorunum.Durum);
        Assert.IsFalse(kurulum.Gorunum.CeviriyorGecmisi[^1]);   // dugme tekrar acik
        Assert.IsEmpty(kurulum.Gorunum.Gecmis);
    }

    [TestMethod]
    public async Task Cevir_GecmiseYazilamadi_CeviriGorunur_DurumdaUyari()
    {
        using var kurulum = await Baslamis();
        kurulum.Gecmis.YazmaHatasi = new GecmisHatasi("Çeviri geçmişe kaydedilemedi: disk dolu.", new IOException());

        await kurulum.Sunucu.CevirAsync();

        Assert.AreEqual("Merhaba dünya", kurulum.Gorunum.Ceviri);
        Assert.AreEqual(("Çevrildi, ama çeviri geçmişe kaydedilemedi: disk dolu.", DurumTuru.Uyari),
            kurulum.Gorunum.Durum);
    }

    [TestMethod]
    public async Task DilleriDegistir_CeviriKaynagaGecer_CeviriTemizlenir()
    {
        using var kurulum = await Baslamis();
        kurulum.Gorunum.DilleriSec("en", "tr");
        await kurulum.Sunucu.CevirAsync();

        kurulum.Sunucu.DilleriDegistir();

        SahteGorunum g = kurulum.Gorunum;
        Assert.AreEqual(("tr", "en"), (g.KaynakDilKodu, g.HedefDilKodu));
        Assert.AreEqual("Merhaba dünya", g.KaynakMetin);
        Assert.AreEqual("", g.Ceviri);
        Assert.AreEqual((false, false), g.Okuma);
        Assert.AreEqual((14, 500), g.Sayac);
    }

    [TestMethod]
    public async Task GecmistenYukle_DillerMetinCeviriGeriGelir()
    {
        using var kurulum = await Baslamis();
        kurulum.Gorunum.DilleriSec("en", "tr");
        await kurulum.Sunucu.CevirAsync();
        Guid id = kurulum.Gorunum.Gecmis[0].Id;
        kurulum.Gorunum.DilleriSec("de", "fr");
        kurulum.Gorunum.KaynakMetin = "baska";

        kurulum.Sunucu.GecmistenYukle(id);

        SahteGorunum g = kurulum.Gorunum;
        Assert.AreEqual(("en", "tr", "Hello world", "Merhaba dünya"), (g.KaynakDilKodu, g.HedefDilKodu, g.KaynakMetin, g.Ceviri));
        StringAssert.StartsWith(g.Durum.Mesaj, "Geçmişten yüklendi");
    }

    [TestMethod]
    public async Task SesliOku_CeviriYok_Uyari()
    {
        using var kurulum = await Baslamis();

        await kurulum.Sunucu.SesliOkuAsync();

        Assert.AreEqual(("Okunacak çeviri yok. Önce çevirin.", DurumTuru.Uyari), kurulum.Gorunum.Durum);
        Assert.IsEmpty(kurulum.Seslendirici.Okunanlar);
    }

    [TestMethod]
    public async Task SesliOku_HedefDilinSesiyle()
    {
        using var kurulum = await Baslamis();
        kurulum.Gorunum.DilleriSec("en", "tr");
        await kurulum.Sunucu.CevirAsync();

        await kurulum.Sunucu.SesliOkuAsync();

        Assert.AreEqual(("Merhaba dünya", DilListesi.Turkce), kurulum.Seslendirici.Okunanlar.Single());
        Assert.AreEqual(("Okuma bitti.", DurumTuru.Bilgi), kurulum.Gorunum.Durum);
        Assert.AreEqual((true, false), kurulum.Gorunum.Okuma);
    }

    [TestMethod]
    public async Task SesliOku_OkurkenTekrarBasilinca_Durur()
    {
        using var kurulum = await Baslamis();
        await kurulum.Sunucu.CevirAsync();
        kurulum.Seslendirici.IptaleKadarSur = true;

        Task okuma = kurulum.Sunucu.SesliOkuAsync();
        await kurulum.Seslendirici.Basladi.Task;
        Assert.AreEqual((true, true), kurulum.Gorunum.Okuma);
        await kurulum.Sunucu.SesliOkuAsync();   // "Durdur"
        await okuma;

        Assert.AreEqual(("Okuma durduruldu.", DurumTuru.Bilgi), kurulum.Gorunum.Durum);
        Assert.AreEqual((true, false), kurulum.Gorunum.Okuma);
    }

    [TestMethod]
    public async Task SesliOku_SesYok_MesajPenceresi()
    {
        using var kurulum = await Baslamis();
        await kurulum.Sunucu.CevirAsync();
        kurulum.Seslendirici.Hata = new SesHatasi("English için Windows'ta ses yüklü değil.");

        await kurulum.Sunucu.SesliOkuAsync();

        Assert.AreEqual(("Sesli okuma yapılamadı", "English için Windows'ta ses yüklü değil."),
            kurulum.Gorunum.Hatalar.Single());
    }

    [TestMethod]
    public async Task GecmisiTemizle_OnaySorulur_HayirdaDokunulmaz_EvetteSilinir()
    {
        using var kurulum = await Baslamis();
        await kurulum.Sunucu.CevirAsync();

        await kurulum.Sunucu.GecmisiTemizleAsync();
        Assert.HasCount(1, kurulum.Gorunum.Gecmis);
        Assert.AreEqual("Geçmişteki 1 çeviri silinsin mi? Bu işlem geri alınamaz.", kurulum.Gorunum.Sorular.Single());

        kurulum.Gorunum.OnayCevabi = true;
        await kurulum.Sunucu.GecmisiTemizleAsync();
        Assert.IsEmpty(kurulum.Gorunum.Gecmis);
        Assert.IsTrue(kurulum.Gecmis.Temizlendi);
    }

    [TestMethod]
    public async Task DisaAktar_VazgecilirseBirSeyYapilmaz_YolVerilinceKaydedilir()
    {
        using var kurulum = await Baslamis();
        await kurulum.Sunucu.CevirAsync();

        await kurulum.Sunucu.DisaAktarAsync();
        Assert.IsNull(kurulum.Gecmis.DisaAktarilanYol);

        kurulum.Gorunum.KaydetmeYolu = @"C:\Users\ali\Desktop\gecmis.json";
        await kurulum.Sunucu.DisaAktarAsync();
        Assert.AreEqual(@"C:\Users\ali\Desktop\gecmis.json", kurulum.Gecmis.DisaAktarilanYol);
        Assert.AreEqual(DurumTuru.Basari, kurulum.Gorunum.Durum.Tur);
    }

    [TestMethod]
    public async Task DisaAktar_GecmisBos_DosyaSorulmaz()
    {
        using var kurulum = await Baslamis();
        kurulum.Gorunum.KaydetmeYolu = @"C:\x.json";

        await kurulum.Sunucu.DisaAktarAsync();

        Assert.AreEqual(("Dışa aktarılacak geçmiş yok.", DurumTuru.Bilgi), kurulum.Gorunum.Durum);
        Assert.IsNull(kurulum.Gecmis.DisaAktarilanYol);
    }
}
