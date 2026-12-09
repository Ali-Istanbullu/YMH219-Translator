using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Logging;
using Polly.Timeout;
using Translator.Application.Ceviriler;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Infrastructure.Ag;
using Translator.Infrastructure.Ayarlar;

namespace Translator.Infrastructure.MyMemory;

// MyMemory ceviri servisi: GET /get?q=<metin>&langpair=<kaynak>|<hedef>[&de=<e-posta>]
// HttpClient DI'dan gelir (IHttpClientFactory); yeniden deneme ve zaman asimlari HttpClient'in hattinda
// (BagimlilikKaydi). Buraya gelen hata, denemeler bittikten SONRAKI sonuctur; adlandirilmis CeviriHatasi'na cevrilir.
// Ag hic yoksa istek gonderilmeden (denemeler beklenmeden) Cevrimdisi denir. Wi-Fi kapaliyken Windows sunucu adini
// cozerken "yok" demeyip bekleyebiliyor: o zaman sure dolar; sure dolunca ag yoksa yine Cevrimdisi denir.
// Kullanicinin metni loglanmaz.
internal sealed class MyMemoryCeviriServisi(HttpClient istemci, MyMemoryAyarlari ayarlar, IAgDurumu ag,
    ILogger<MyMemoryCeviriServisi> log) : ICeviriServisi
{
    public async Task<Ceviri> CevirAsync(string metin, Dil kaynak, Dil hedef, CancellationToken iptal)
    {
        if (!ag.BagliMi())
        {
            log.LogWarning("Ag baglantisi yok, istek gonderilmedi");
            throw new CeviriHatasi(CeviriHataTuru.Cevrimdisi);
        }
        string dilCifti = $"{kaynak.Kod}|{hedef.Kod}";
        var olcum = Stopwatch.StartNew();
        string govde;
        try
        {
            using HttpResponseMessage cevap = await istemci.GetAsync(Adres(metin, dilCifti), iptal);
            log.LogInformation("MyMemory {DilCifti}: HTTP {Durum}, {Sure} ms", dilCifti, (int)cevap.StatusCode,
                olcum.ElapsedMilliseconds);
            if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new CeviriHatasi(CeviriHataTuru.KotaDoldu);
            }
            if (!cevap.IsSuccessStatusCode)
            {
                throw new CeviriHatasi(CeviriHataTuru.SunucuHatasi,
                    new HttpRequestException($"MyMemory HTTP {(int)cevap.StatusCode}", null, cevap.StatusCode));
            }
            govde = await cevap.Content.ReadAsStringAsync(iptal);
        }
        catch (HttpRequestException hata)
        {
            // Internet yok, sunucu adi cozulemedi, baglanti koptu (denemelerden sonra).
            throw new CeviriHatasi(CeviriHataTuru.Cevrimdisi, hata);
        }
        catch (TimeoutRejectedException hata)
        {
            // Tek deneme ya da toplam sure doldu (Polly). Bu arada ag gittiyse asil sebep o.
            throw new CeviriHatasi(SureDolduSebebi(), hata);
        }
        catch (OperationCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            // Iptali kullanici istemediyse bu da zaman asimidir. Kullanici iptali oldugu gibi yukari gider.
            throw new CeviriHatasi(SureDolduSebebi(), hata);
        }
        return MyMemoryCevapCozucu.Coz(govde, metin);
    }

    private CeviriHataTuru SureDolduSebebi() => ag.BagliMi() ? CeviriHataTuru.ZamanAsimi : CeviriHataTuru.Cevrimdisi;

    // Metin ve e-posta URL'e kacirilarak yazilir ("|" -> %7C, bosluk -> %20, Turkce harfler UTF-8).
    private string Adres(string metin, string dilCifti)
    {
        string adres = $"get?q={Uri.EscapeDataString(metin)}&langpair={Uri.EscapeDataString(dilCifti)}";
        return ayarlar.Eposta is null ? adres : $"{adres}&de={Uri.EscapeDataString(ayarlar.Eposta)}";
    }
}
