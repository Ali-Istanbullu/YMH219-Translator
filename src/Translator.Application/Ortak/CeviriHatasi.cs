namespace Translator.Application.Ortak;

// Ceviri servisine ulasilamadi ya da servis cevap veremedi. Mesaj ture gore TEK yerde (burada) yazilir.
public sealed class CeviriHatasi(CeviriHataTuru tur, Exception? icHata = null)
    : Exception(MesajOlustur(tur), icHata)
{
    public CeviriHataTuru Tur { get; } = tur;

    private static string MesajOlustur(CeviriHataTuru tur) => tur switch
    {
        CeviriHataTuru.Cevrimdisi =>
            "Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.",
        CeviriHataTuru.ZamanAsimi =>
            "Çeviri servisi zamanında cevap vermedi. Biraz sonra tekrar deneyin.",
        CeviriHataTuru.SunucuHatasi =>
            "Çeviri servisi şu an hata veriyor. Biraz sonra tekrar deneyin.",
        CeviriHataTuru.KotaDoldu =>
            "Bugünkü ücretsiz çeviri hakkı doldu. Yarın tekrar deneyin ya da ayarlar.json'a e-posta ekleyerek hakkı artırın.",
        CeviriHataTuru.GecersizCevap =>
            "Çeviri servisinden anlaşılamayan bir cevap geldi. Tekrar deneyin.",
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, null),
    };
}
