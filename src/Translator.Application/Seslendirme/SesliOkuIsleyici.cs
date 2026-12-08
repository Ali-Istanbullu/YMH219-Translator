using MediatR;
using Translator.Domain.Diller;

namespace Translator.Application.Seslendirme;

internal sealed class SesliOkuIsleyici(ISeslendirici seslendirici) : IRequestHandler<SesliOkuKomutu>
{
    public Task Handle(SesliOkuKomutu komut, CancellationToken iptal) =>
        seslendirici.OkuAsync(komut.Metin, DilListesi.Getir(komut.DilKodu), iptal);
}
