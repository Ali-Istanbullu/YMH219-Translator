using Translator.Application.Ceviriler;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;

namespace Translator.UnitTests.Sahteler;

// Ag yerine: verilen ceviriyi dondurur ya da verilen hatayi firlatir; gelen istekleri saklar.
internal sealed class SahteCeviriServisi : ICeviriServisi
{
    public Ceviri Cevap { get; set; } = new("Merhaba dünya", [new Alternatif("Selam dünya", 74)]);
    public Exception? Hata { get; set; }
    public List<(string Metin, Dil Kaynak, Dil Hedef)> Istekler { get; } = [];

    public Task<Ceviri> CevirAsync(string metin, Dil kaynak, Dil hedef, CancellationToken iptal)
    {
        Istekler.Add((metin, kaynak, hedef));
        return Hata is null ? Task.FromResult(Cevap) : Task.FromException<Ceviri>(Hata);
    }
}
