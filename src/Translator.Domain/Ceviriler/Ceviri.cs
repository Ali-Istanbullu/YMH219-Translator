namespace Translator.Domain.Ceviriler;

// Servisten gelen sonuc: asil ceviri + sozluk icin alternatifler (en iyisi once, asil ceviriyle ayni olanlar yok).
public sealed record Ceviri(string Metin, IReadOnlyList<Alternatif> Alternatifler);
