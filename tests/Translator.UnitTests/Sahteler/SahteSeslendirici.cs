using Translator.Application.Seslendirme;
using Translator.Domain.Diller;

namespace Translator.UnitTests.Sahteler;

// Hoparlor yerine: okunan metinleri saklar.
internal sealed class SahteSeslendirici : ISeslendirici
{
    public List<(string Metin, Dil Dil)> Okunanlar { get; } = [];

    public Task OkuAsync(string metin, Dil dil, CancellationToken iptal)
    {
        Okunanlar.Add((metin, dil));
        return Task.CompletedTask;
    }
}
