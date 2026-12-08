namespace Translator.Domain.Ceviriler;

// Sozluk bolumu: ayni metnin baska bir cevirisi. Kalite 0-100 (MyMemory'nin eslesme puani, yuzde).
public sealed record Alternatif(string Metin, int Kalite);
