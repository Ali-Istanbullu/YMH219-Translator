using Translator.Domain.Ceviriler;

namespace Translator.Application.Gecmis;

// Ceviri gecmisinin saklandigi yer (gercegi: JSON dosyasi, Infrastructure'da).
// Dosya hatalarinda SADECE GecmisHatasi firlatir.
public interface IGecmisDeposu
{
    // En yeni once.
    Task<IReadOnlyList<CeviriKaydi>> TumunuGetirAsync(CancellationToken iptal);

    // En fazla GecmisKurallari.AzamiKayit kayit tutar; fazlasi (en eskiler) silinir.
    Task EkleAsync(CeviriKaydi kayit, CancellationToken iptal);

    Task TemizleAsync(CancellationToken iptal);

    // Gecmisin kopyasini kullanicinin sectigi dosyaya JSON olarak yazar.
    Task DisaAktarAsync(string hedefYol, CancellationToken iptal);
}
