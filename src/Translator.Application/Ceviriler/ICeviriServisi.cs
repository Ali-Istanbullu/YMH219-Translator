using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;

namespace Translator.Application.Ceviriler;

// Metni bir dilden digerine ceviren dis servis (gercegi: MyMemory, Infrastructure'da).
// Basarisiz olursa SADECE CeviriHatasi firlatir (turuyle); iptal edilirse OperationCanceledException.
public interface ICeviriServisi
{
    Task<Ceviri> CevirAsync(string metin, Dil kaynak, Dil hedef, CancellationToken iptal);
}
