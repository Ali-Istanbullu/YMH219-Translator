using MediatR;

namespace Translator.Application.Diller;

// Hazir dil menusu: listenin sirasi menudeki siradir.
public sealed record DillerSorgusu : IRequest<IReadOnlyList<DilDto>>;
