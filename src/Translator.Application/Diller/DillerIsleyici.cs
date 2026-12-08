using MediatR;
using Translator.Domain.Diller;

namespace Translator.Application.Diller;

internal sealed class DillerIsleyici : IRequestHandler<DillerSorgusu, IReadOnlyList<DilDto>>
{
    public Task<IReadOnlyList<DilDto>> Handle(DillerSorgusu sorgu, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<DilDto>>(DilListesi.Hepsi.Select(d => new DilDto(d.Kod, d.Ad)).ToList());
}
