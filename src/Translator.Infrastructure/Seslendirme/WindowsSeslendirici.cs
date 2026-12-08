using Microsoft.Extensions.Logging;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;
using Translator.Domain.Diller;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace Translator.Infrastructure.Seslendirme;

// Windows'un kendi sesleriyle okur (Windows.Media.SpeechSynthesis; Turkce icin "Microsoft Tolga").
// Metin once bellekte sese cevrilir, sonra Windows MediaPlayer ile calinir (ek paket yok).
// Iptal edilirse calma hemen durur. Ses yuklu degilse ya da calinamazsa SesHatasi (Turkce sebep).
internal sealed class WindowsSeslendirici(ILogger<WindowsSeslendirici> log) : ISeslendirici
{
    public async Task OkuAsync(string metin, Dil dil, CancellationToken iptal)
    {
        VoiceInformation ses = SesBul(dil) ?? throw new SesHatasi(
            $"{dil.Ad} için Windows'ta ses yüklü değil. Ayarlar > Zaman ve dil > Konuşma bölümünden bu dilin sesini ekleyebilirsiniz.");
        log.LogInformation("Sesli okuma: {Ses} ({Dil})", ses.DisplayName, ses.Language);

        using var sentezleyici = new SpeechSynthesizer { Voice = ses };
        using SpeechSynthesisStream akis = await sentezleyici.SynthesizeTextToStreamAsync(metin).AsTask(iptal);
        using MediaSource kaynak = MediaSource.CreateFromStream(akis, akis.ContentType);
        using var oynatici = new MediaPlayer { AutoPlay = false, Source = kaynak };

        // MediaPlayer olaylari arka plan is parcaciginda gelir; sonuc gorevle forma doner.
        var bitti = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        oynatici.MediaEnded += (_, _) => bitti.TrySetResult();
        oynatici.MediaFailed += (_, olay) => bitti.TrySetException(new SesHatasi(
            "Ses çalınamadı. Hoparlör ya da kulaklık bağlı mı kontrol edin.",
            new InvalidOperationException($"MediaPlayer {olay.Error}: {olay.ErrorMessage}")));
        using CancellationTokenRegistration iptalKaydi = iptal.Register(() =>
        {
            oynatici.Pause();
            bitti.TrySetCanceled(iptal);
        });

        oynatici.Play();
        await bitti.Task;
    }

    // Once tam kultur (tr-TR), yoksa ayni dilin baska bir bolgesi (en-GB gibi).
    private static VoiceInformation? SesBul(Dil dil)
    {
        IReadOnlyList<VoiceInformation> sesler = SpeechSynthesizer.AllVoices;
        string anaDil = dil.KulturKodu.Split('-')[0] + "-";
        return sesler.FirstOrDefault(s => string.Equals(s.Language, dil.KulturKodu, StringComparison.OrdinalIgnoreCase))
            ?? sesler.FirstOrDefault(s => s.Language.StartsWith(anaDil, StringComparison.OrdinalIgnoreCase));
    }
}
