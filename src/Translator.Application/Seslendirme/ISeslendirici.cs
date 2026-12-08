using Translator.Domain.Diller;

namespace Translator.Application.Seslendirme;

// Metni o dilin Windows sesiyle okur (gercegi: Windows.Media.SpeechSynthesis, Infrastructure'da).
// Okuma bitince tamamlanir. Durdurmak icin iptal kullanilir (OperationCanceledException).
// Ses yoksa/cihaz yoksa SADECE SesHatasi firlatir.
public interface ISeslendirici
{
    Task OkuAsync(string metin, Dil dil, CancellationToken iptal);
}
