using MediatR;

namespace Translator.Application.Gecmis;

// "Gecmisi temizle": butun kayitlar silinir (arayuz once onay sorar).
public sealed record GecmisiTemizleKomutu : IRequest;
