using FluentValidation;
using MediatR;

namespace Translator.Application.Ortak;

// MediatR hatti: her komut/sorgu isleyiciye gitmeden once o istek turunun FluentValidation dogrulayicilarindan gecer.
// Hata varsa isleyici hic calismaz (yani servise istek gitmez), Turkce mesajlarla DogrulamaHatasi firlatilir.
internal sealed class DogrulamaDavranisi<TIstek, TCevap>(IEnumerable<IValidator<TIstek>> dogrulayicilar)
    : IPipelineBehavior<TIstek, TCevap> where TIstek : notnull
{
    public async Task<TCevap> Handle(TIstek istek, RequestHandlerDelegate<TCevap> sonraki, CancellationToken iptal)
    {
        if (dogrulayicilar.Any())
        {
            var baglam = new ValidationContext<TIstek>(istek);
            FluentValidation.Results.ValidationResult[] sonuclar =
                await Task.WhenAll(dogrulayicilar.Select(d => d.ValidateAsync(baglam, iptal)));
            List<string> mesajlar = sonuclar
                .SelectMany(s => s.Errors)
                .Select(h => h.ErrorMessage)
                .Distinct()
                .ToList();
            if (mesajlar.Count > 0)
            {
                throw new DogrulamaHatasi(mesajlar);
            }
        }
        return await sonraki(iptal);
    }
}
