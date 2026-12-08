using MediatR;

namespace Translator.Application.Gecmis;

// "Disa aktar": gecmis, kullanicinin sectigi .json dosyasina yazilir.
public sealed record GecmisiDisaAktarKomutu(string HedefYol) : IRequest;
