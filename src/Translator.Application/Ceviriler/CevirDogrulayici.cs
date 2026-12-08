using FluentValidation;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;

namespace Translator.Application.Ceviriler;

internal sealed class CevirDogrulayici : AbstractValidator<CevirKomutu>
{
    public CevirDogrulayici()
    {
        RuleFor(k => k.Metin)
            .Must(m => !MetinKurallari.BosMu(m)).WithMessage("Çevrilecek metni yazın.")
            .Must(MetinKurallari.SigarMi).WithMessage(k =>
                $"Metin en fazla {MetinKurallari.AzamiBayt} bayt olabilir (şu an {MetinKurallari.BaytSayisi(k.Metin)}). " +
                "Metni kısaltın ya da parça parça çevirin.");
        RuleFor(k => k.KaynakDilKodu).BilinenDil("Kaynak dil");
        RuleFor(k => k.HedefDilKodu).BilinenDil("Hedef dil");
        RuleFor(k => k.HedefDilKodu)
            .Must((k, hedef) => !string.Equals(k.KaynakDilKodu, hedef, StringComparison.OrdinalIgnoreCase))
            .WithMessage("Kaynak ve hedef dil aynı olamaz.");
    }
}
