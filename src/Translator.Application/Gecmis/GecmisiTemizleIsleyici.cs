using MediatR;

namespace Translator.Application.Gecmis;

internal sealed class GecmisiTemizleIsleyici(IGecmisDeposu depo) : IRequestHandler<GecmisiTemizleKomutu>
{
    public Task Handle(GecmisiTemizleKomutu komut, CancellationToken iptal) => depo.TemizleAsync(iptal);
}
