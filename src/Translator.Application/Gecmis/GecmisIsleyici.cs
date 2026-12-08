using MediatR;
using Translator.Application.Ceviriler;

namespace Translator.Application.Gecmis;

internal sealed class GecmisIsleyici(IGecmisDeposu depo) : IRequestHandler<GecmisSorgusu, IReadOnlyList<CeviriKaydiDto>>
{
    public async Task<IReadOnlyList<CeviriKaydiDto>> Handle(GecmisSorgusu sorgu, CancellationToken iptal)
    {
        var kayitlar = await depo.TumunuGetirAsync(iptal);
        return kayitlar.OrderByDescending(k => k.Zaman).Select(k => k.DtoyaCevir()).ToList();
    }
}
