namespace Translator.Application.Ortak;

// Ceviri neden yapilamadi. Arayuz ayni mesaji gosterir; tur log ve testler icin.
public enum CeviriHataTuru
{
    Cevrimdisi,     // internet yok / sunucu adi cozulemedi / baglanti kurulamadi
    ZamanAsimi,     // servis zamaninda cevap vermedi (yeniden denemelerden sonra)
    SunucuHatasi,   // servis 5xx ya da beklenmeyen bir durum kodu dondu (yeniden denemelerden sonra)
    KotaDoldu,      // gunluk ucretsiz kullanim siniri doldu
    GecersizCevap,  // cevap geldi ama cozulemedi (bozuk JSON, ceviri alani yok)
}
