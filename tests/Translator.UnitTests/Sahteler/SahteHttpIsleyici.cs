using System.Net;
using System.Text;

namespace Translator.UnitTests.Sahteler;

// Gercek ag yerine: sirayla verilen cevaplari dondurur (bitince sonuncuyu tekrarlar), gelen istekleri saklar.
internal sealed class SahteHttpIsleyici : HttpMessageHandler
{
    private readonly List<Func<CancellationToken, Task<HttpResponseMessage>>> cevaplar = [];
    private int sira;

    public List<Uri> Istekler { get; } = [];

    public SahteHttpIsleyici Json(string govde, HttpStatusCode durum = HttpStatusCode.OK)
    {
        cevaplar.Add(_ => Task.FromResult(new HttpResponseMessage(durum)
        {
            Content = new StringContent(govde, Encoding.UTF8, "application/json"),
        }));
        return this;
    }

    public SahteHttpIsleyici Durum(HttpStatusCode durum) => Json("{}", durum);

    public SahteHttpIsleyici Hata(Exception hata)
    {
        cevaplar.Add(_ => Task.FromException<HttpResponseMessage>(hata));
        return this;
    }

    // Cevap vermeden bekler (zaman asimi taklidi); iptal gelince durur.
    public SahteHttpIsleyici Bekle(TimeSpan sure)
    {
        cevaplar.Add(async iptal =>
        {
            await Task.Delay(sure, iptal);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
    {
        lock (Istekler)
        {
            Istekler.Add(istek.RequestUri!);
            var cevap = cevaplar[Math.Min(sira, cevaplar.Count - 1)];
            sira++;
            return cevap(iptal);
        }
    }
}
