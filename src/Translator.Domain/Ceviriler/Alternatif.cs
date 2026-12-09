namespace Translator.Domain.Ceviriler;

// Sozluk bolumu: ayni metnin baska bir cevirisi. Benzerlik 0-100: ceviri hafizasindaki kaynak cumlenin bizim metne
// ne kadar benzedigi (MyMemory "match", yuzde). Cevirinin dogrulugu degil.
public sealed record Alternatif(string Metin, int Benzerlik);
