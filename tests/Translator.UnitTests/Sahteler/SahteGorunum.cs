using Translator.Application.Ceviriler;
using Translator.Application.Diller;
using Translator.Presentation;

namespace Translator.UnitTests.Sahteler;

// Form yerine: sunucunun gosterdiklerini saklar; sorulara testin verdigi cevabi doner.
internal sealed class SahteGorunum : IAnaGorunum
{
#pragma warning disable CS0067 // olaylar testte tetiklenmiyor: testler sunucunun gorevlerini dogrudan cagirir
    public event EventHandler? Yuklendi;
    public event EventHandler? MetinDegisti;
    public event EventHandler? CevirIstendi;
    public event EventHandler? DilleriDegistirIstendi;
    public event EventHandler? SesliOkuIstendi;
    public event EventHandler<Guid>? GecmisSecildi;
    public event EventHandler? GecmisiTemizleIstendi;
    public event EventHandler? DisaAktarIstendi;
    public event EventHandler? Kapaniyor;
#pragma warning restore CS0067

    public string KaynakMetin { get; set; } = "";
    public string? KaynakDilKodu { get; set; }
    public string? HedefDilKodu { get; set; }

    public IReadOnlyList<DilDto> Diller { get; private set; } = [];
    public string Ceviri { get; private set; } = "";
    public IReadOnlyList<AlternatifDto> Alternatifler { get; private set; } = [];
    public IReadOnlyList<CeviriKaydiDto> Gecmis { get; private set; } = [];
    public (int Bayt, int Azami) Sayac { get; private set; }
    public List<bool> CeviriyorGecmisi { get; } = [];
    public (bool Okunabilir, bool Okuyor) Okuma { get; private set; }
    public (string Mesaj, DurumTuru Tur) Durum { get; private set; }
    public List<(string Baslik, string Mesaj)> Hatalar { get; } = [];
    public List<string> Sorular { get; } = [];

    public bool OnayCevabi { get; set; }
    public string? KaydetmeYolu { get; set; }

    public void DilleriGoster(IReadOnlyList<DilDto> diller) => Diller = diller;

    public void DilleriSec(string kaynakDilKodu, string hedefDilKodu)
    {
        KaynakDilKodu = kaynakDilKodu;
        HedefDilKodu = hedefDilKodu;
    }

    public void CeviriyiGoster(string ceviri, IReadOnlyList<AlternatifDto> alternatifler)
    {
        Ceviri = ceviri;
        Alternatifler = alternatifler;
    }

    public void GecmisiGoster(IReadOnlyList<CeviriKaydiDto> kayitlar) => Gecmis = kayitlar.ToList();
    public void SayaciGoster(int bayt, int azamiBayt) => Sayac = (bayt, azamiBayt);
    public void CeviriyorGoster(bool ceviriyor) => CeviriyorGecmisi.Add(ceviriyor);
    public void OkumaDurumunuGoster(bool okunabilir, bool okuyor) => Okuma = (okunabilir, okuyor);
    public void DurumGoster(string mesaj, DurumTuru tur) => Durum = (mesaj, tur);
    public void HataGoster(string baslik, string mesaj) => Hatalar.Add((baslik, mesaj));

    public bool OnayIste(string soru)
    {
        Sorular.Add(soru);
        return OnayCevabi;
    }

    public string? KaydetmeYoluSor(string onerilenAd) => KaydetmeYolu;
}
