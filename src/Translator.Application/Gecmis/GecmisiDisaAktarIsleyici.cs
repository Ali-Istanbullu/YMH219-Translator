using MediatR;

namespace Translator.Application.Gecmis;

internal sealed class GecmisiDisaAktarIsleyici(IGecmisDeposu depo) : IRequestHandler<GecmisiDisaAktarKomutu>
{
    public Task Handle(GecmisiDisaAktarKomutu komut, CancellationToken iptal) =>
        depo.DisaAktarAsync(komut.HedefYol, iptal);
}
