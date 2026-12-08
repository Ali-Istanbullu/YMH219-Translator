using Translator.Application.Ceviriler;
using Translator.Application.Ortak;
using Translator.Domain.Diller;
using Translator.UnitTests.Sahteler;

namespace Translator.UnitTests.Application;

[TestClass]
public sealed class CevirTestleri
{
    [TestMethod]
    public async Task GecerliKomut_ServisiCagirir_GecmiseEkler_SonucDondurur()
    {
        using var kurulum = new UygulamaKurulumu();

        CeviriSonucu sonuc = await kurulum.Arabulucu.Send(new CevirKomutu("  Hello world ", "en", "tr"));

        Assert.HasCount(1, kurulum.Servis.Istekler);
        Assert.AreEqual("Hello world", kurulum.Servis.Istekler[0].Metin);   // kirpilmis gider
        Assert.AreEqual(DilListesi.Ingilizce, kurulum.Servis.Istekler[0].Kaynak);
        Assert.AreEqual(DilListesi.Turkce, kurulum.Servis.Istekler[0].Hedef);
        Assert.HasCount(1, kurulum.Gecmis.Kayitlar);
        Assert.IsNull(sonuc.GecmisUyarisi);
        Assert.AreEqual("Merhaba dünya", sonuc.Kayit.CeviriMetni);
        Assert.AreEqual("English", sonuc.Kayit.KaynakDilAdi);
        Assert.AreEqual("Türkçe", sonuc.Kayit.HedefDilAdi);
        Assert.AreEqual(kurulum.Saat.Simdi, sonuc.Kayit.Zaman);
        Assert.AreEqual(new AlternatifDto("Selam dünya", 74), sonuc.Kayit.Alternatifler.Single());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task BosMetin_DogrulamaHatasi_ServiseGitmez(string metin)
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new CevirKomutu(metin, "tr", "en")));

        CollectionAssert.Contains(hata.Mesajlar.ToList(), "Çevrilecek metni yazın.");
        Assert.IsEmpty(kurulum.Servis.Istekler);
    }

    [TestMethod]
    public async Task UzunMetin_DogrulamaHatasi_BaytSayisiniSoyler()
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new CevirKomutu(new string('ğ', 251), "tr", "en")));

        Assert.Contains("şu an 502", hata.Message);
        Assert.IsEmpty(kurulum.Servis.Istekler);
    }

    [TestMethod]
    public async Task AyniDil_DogrulamaHatasi()
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new CevirKomutu("Merhaba", "tr", "TR")));

        CollectionAssert.AreEqual(new[] { "Kaynak ve hedef dil aynı olamaz." }, hata.Mesajlar.ToArray());
    }

    [TestMethod]
    public async Task BilinmeyenDil_DogrulamaHatasi()
    {
        using var kurulum = new UygulamaKurulumu();

        var hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            kurulum.Arabulucu.Send(new CevirKomutu("Merhaba", "xx", "en")));

        CollectionAssert.Contains(hata.Mesajlar.ToList(), "Kaynak dil listeden seçilmeli.");
        Assert.IsEmpty(kurulum.Servis.Istekler);
    }

    [TestMethod]
    public async Task ServisHatasi_OldugGibiGelir_GecmiseYazilmaz()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Servis.Hata = new CeviriHatasi(CeviriHataTuru.Cevrimdisi);

        var hata = await Assert.ThrowsExactlyAsync<CeviriHatasi>(() =>
            kurulum.Arabulucu.Send(new CevirKomutu("Merhaba", "tr", "en")));

        Assert.AreEqual(CeviriHataTuru.Cevrimdisi, hata.Tur);
        Assert.IsEmpty(kurulum.Gecmis.Kayitlar);
    }

    [TestMethod]
    public async Task GecmiseYazilamazsa_CeviriYineDoner_UyariVerilir()
    {
        using var kurulum = new UygulamaKurulumu();
        kurulum.Gecmis.YazmaHatasi = new GecmisHatasi("Geçmiş kaydedilemedi: disk dolu.", new IOException());

        CeviriSonucu sonuc = await kurulum.Arabulucu.Send(new CevirKomutu("Merhaba", "tr", "en"));

        Assert.AreEqual("Merhaba dünya", sonuc.Kayit.CeviriMetni);
        Assert.AreEqual("Geçmiş kaydedilemedi: disk dolu.", sonuc.GecmisUyarisi);
    }

    [TestMethod]
    public void CeviriHatasi_HerTurunAyriTurkceMesajiVar()
    {
        string[] mesajlar = Enum.GetValues<CeviriHataTuru>().Select(t => new CeviriHatasi(t).Message).ToArray();

        Assert.HasCount(mesajlar.Length, mesajlar.Distinct());
        Assert.IsTrue(mesajlar.All(m => m.Length > 20));
    }
}
