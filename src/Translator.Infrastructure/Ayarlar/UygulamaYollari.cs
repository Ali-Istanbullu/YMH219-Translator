namespace Translator.Infrastructure.Ayarlar;

// Uygulamanin yazdigi her sey %LocalAppData%\Translator altinda (program klasorune degisen veri yazilmaz).
// Klasor silinirse ilk yazmada yeniden olusturulur. Testler gecici bir kok klasor verir.
public sealed class UygulamaYollari(string kokKlasor)
{
    public string KokKlasor { get; } = kokKlasor;
    public string GecmisDosyasi => Path.Combine(KokKlasor, "gecmis.json");
    public string AyarDosyasi => Path.Combine(KokKlasor, "ayarlar.json");
    public string LogKlasoru => Path.Combine(KokKlasor, "logs");

    public static UygulamaYollari Varsayilan() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Translator"));
}
