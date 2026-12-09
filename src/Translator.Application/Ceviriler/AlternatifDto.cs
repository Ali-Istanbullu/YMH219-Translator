namespace Translator.Application.Ceviriler;

// Sozluk listesindeki bir satir. Benzerlik yuzde (0-100).
public sealed record AlternatifDto(string Metin, int Benzerlik);
