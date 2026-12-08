using Translator.Application.Ortak;

namespace Translator.Infrastructure.Zaman;

public sealed class SistemSaati : ISaat
{
    public DateTimeOffset Simdi => DateTimeOffset.Now;
}
