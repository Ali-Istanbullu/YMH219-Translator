using System.Net;
using Polly;
using Polly.Timeout;

namespace Translator.Infrastructure.MyMemory;

// Yeniden denemeye deger mi? Ag hatasi, deneme zaman asimi, 408 ve 5xx: evet (gecici olabilir).
// 429 (cok istek / kota) ve 4xx: hayir (tekrar denemek ayni sonucu verir, hakki bosa harcar).
internal static class GeciciHata
{
    public static bool Mi(Outcome<HttpResponseMessage> sonuc) => sonuc switch
    {
        { Exception: HttpRequestException } => true,
        { Exception: TimeoutRejectedException } => true,
        { Result: { } cevap } => cevap.StatusCode == HttpStatusCode.RequestTimeout || (int)cevap.StatusCode >= 500,
        _ => false,
    };
}
