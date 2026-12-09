using Translator.Application.Ceviriler;
using Translator.Application.Diller;

namespace Translator.Presentation;

// Ana pencerenin sunucuya gosterdigi yuz (pasif gorunum): sadece gosterir ve kullanicinin ne yaptigini olayla bildirir.
// Hicbir karar vermez; ne gosterilecegine AnaSunucu karar verir. Testlerde SahteGorunum bunu uygular.
public interface IAnaGorunum
{
    // ---- Kullanici bir sey yapti ----
    event EventHandler? Yuklendi;
    event EventHandler? MetinDegisti;
    event EventHandler? CevirIstendi;
    event EventHandler? DilleriDegistirIstendi;
    event EventHandler? SesliOkuIstendi;
    event EventHandler<Guid>? GecmisSecildi;
    event EventHandler? GecmisiTemizleIstendi;
    event EventHandler? DisaAktarIstendi;
    event EventHandler? Kapaniyor;

    // ---- Kullanicinin girdigi/sectigi ----
    string KaynakMetin { get; set; }
    string? KaynakDilKodu { get; }
    string? HedefDilKodu { get; }

    // ---- Gosterilecekler ----
    void DilleriGoster(IReadOnlyList<DilDto> diller);
    void DilleriSec(string kaynakDilKodu, string hedefDilKodu);
    void CeviriyiGoster(string ceviri, IReadOnlyList<AlternatifDto> alternatifler);
    void GecmisiGoster(IReadOnlyList<CeviriKaydiDto> kayitlar);
    void SayaciGoster(int bayt, int azamiBayt);
    void CeviriyorGoster(bool ceviriyor);
    void OkumaDurumunuGoster(bool okunabilir, bool okuyor);
    void DurumGoster(string mesaj, DurumTuru tur);

    // ---- Kullaniciya sorulacaklar (pencere acar) ----
    void HataGoster(string baslik, string mesaj);
    bool OnayIste(string soru);
    string? KaydetmeYoluSor(string onerilenAd);
}
