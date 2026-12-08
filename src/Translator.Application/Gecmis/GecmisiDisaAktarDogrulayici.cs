using FluentValidation;

namespace Translator.Application.Gecmis;

internal sealed class GecmisiDisaAktarDogrulayici : AbstractValidator<GecmisiDisaAktarKomutu>
{
    public GecmisiDisaAktarDogrulayici()
    {
        RuleFor(k => k.HedefYol)
            .NotEmpty().WithMessage("Kaydedilecek dosyayı seçin.")
            .Must(y => string.Equals(Path.GetExtension(y), ".json", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Geçmiş .json dosyası olarak kaydedilir.");
    }
}
