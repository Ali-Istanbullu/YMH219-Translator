using Translator.Domain.Ortak;

namespace Translator.Domain.Diller;

// Hazir dil menusu. Liste sabit: kullanici kod yazmaz, menuden secer.
public static class DilListesi
{
    public static readonly Dil Turkce = new("tr", "Türkçe", "tr-TR");
    public static readonly Dil Ingilizce = new("en", "English", "en-US");

    public static IReadOnlyList<Dil> Hepsi { get; } =
    [
        Turkce,
        Ingilizce,
        new("de", "Deutsch", "de-DE"),
        new("fr", "Français", "fr-FR"),
        new("es", "Español", "es-ES"),
        new("it", "Italiano", "it-IT"),
        new("ru", "Русский", "ru-RU"),
        new("ar", "العربية", "ar-SA"),
        new("ja", "日本語", "ja-JP"),
        new("zh-CN", "中文", "zh-CN"),
    ];

    // Kod listede yoksa null (dogrulama "bilinmeyen dil" der).
    public static Dil? Bul(string? kod) =>
        Hepsi.FirstOrDefault(d => string.Equals(d.Kod, kod, StringComparison.OrdinalIgnoreCase));

    // Listede olmasi KESIN olan kod icin (gecmis dosyasindan okunan kayit gibi). Yoksa bug: DomainHatasi.
    public static Dil Getir(string kod) => Bul(kod) ?? throw new DomainHatasi($"Bilinmeyen dil kodu: {kod}");
}
