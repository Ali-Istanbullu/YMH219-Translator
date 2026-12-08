using MediatR;
using Translator.Application.Ceviriler;

namespace Translator.Application.Gecmis;

// Gecmis listesi, en yeni once.
public sealed record GecmisSorgusu : IRequest<IReadOnlyList<CeviriKaydiDto>>;
