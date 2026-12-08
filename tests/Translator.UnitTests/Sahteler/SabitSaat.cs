using Translator.Application.Ortak;

namespace Translator.UnitTests.Sahteler;

internal sealed class SabitSaat : ISaat
{
    public DateTimeOffset Simdi { get; set; } = new(2026, 12, 8, 20, 0, 0, TimeSpan.FromHours(3));
}
