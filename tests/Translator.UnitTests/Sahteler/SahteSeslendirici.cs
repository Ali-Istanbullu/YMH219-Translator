using Translator.Application.Seslendirme;
using Translator.Domain.Diller;

namespace Translator.UnitTests.Sahteler;

// Hoparlor yerine: okunan metinleri saklar. Hata verilirse onu firlatir. IptaleKadarSur ise okuma iptal edilene
// kadar surer (durdurma testi).
internal sealed class SahteSeslendirici : ISeslendirici
{
    public List<(string Metin, Dil Dil)> Okunanlar { get; } = [];
    public Exception? Hata { get; set; }
    public bool IptaleKadarSur { get; set; }

    // Okuma basladiginda tamamlanir (test, okuma surerken bir sey yapabilsin diye).
    public TaskCompletionSource Basladi { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task OkuAsync(string metin, Dil dil, CancellationToken iptal)
    {
        Okunanlar.Add((metin, dil));
        Basladi.TrySetResult();
        if (Hata is not null)
        {
            throw Hata;
        }
        if (IptaleKadarSur)
        {
            await Task.Delay(Timeout.Infinite, iptal);
        }
    }
}
