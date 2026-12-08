using FluentValidation;
using Translator.Domain.Diller;

namespace Translator.Application.Ortak;

// Birden fazla dogrulayicinin kullandigi ortak kurallar.
internal static class DogrulamaKurallari
{
    // Kod hazir dil listesinde olmali.
    public static IRuleBuilderOptions<T, string> BilinenDil<T>(this IRuleBuilder<T, string> kural, string alanAdi) =>
        kural.Must(kod => DilListesi.Bul(kod) is not null).WithMessage($"{alanAdi} listeden seçilmeli.");
}
