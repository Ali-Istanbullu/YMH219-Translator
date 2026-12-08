using FluentValidation;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;

namespace Translator.Application.Seslendirme;

internal sealed class SesliOkuDogrulayici : AbstractValidator<SesliOkuKomutu>
{
    public SesliOkuDogrulayici()
    {
        RuleFor(k => k.Metin).Must(m => !MetinKurallari.BosMu(m)).WithMessage("Okunacak çeviri yok.");
        RuleFor(k => k.DilKodu).BilinenDil("Okuma dili");
    }
}
