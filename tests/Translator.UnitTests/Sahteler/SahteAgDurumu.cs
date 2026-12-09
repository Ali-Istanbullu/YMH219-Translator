using Translator.Infrastructure.Ag;

namespace Translator.UnitTests.Sahteler;

// Ag karti yerine: Bagli'yi test belirler. Sirali cevap icin BagliSirasi (bitince sonuncusu tekrarlanir).
internal sealed class SahteAgDurumu : IAgDurumu
{
    private int sira;

    public bool[] BagliSirasi { get; set; } = [true];

    public bool BagliMi() => BagliSirasi[Math.Min(sira++, BagliSirasi.Length - 1)];
}
