namespace Translator.Application.Ceviriler;

// Arayuzun gordugu ceviri kaydi (gecmis satiri + son ceviri). Dil adlari hazir, arayuz kodla ugrasmaz.
public sealed record CeviriKaydiDto(
    Guid Id,
    string KaynakDilKodu,
    string KaynakDilAdi,
    string HedefDilKodu,
    string HedefDilAdi,
    string Metin,
    string CeviriMetni,
    IReadOnlyList<AlternatifDto> Alternatifler,
    DateTimeOffset Zaman);
