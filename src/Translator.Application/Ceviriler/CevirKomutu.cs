using MediatR;

namespace Translator.Application.Ceviriler;

// "Cevir" dugmesi: metni kaynak dilden hedef dile cevirir, basariliysa gecmise ekler.
public sealed record CevirKomutu(string Metin, string KaynakDilKodu, string HedefDilKodu) : IRequest<CeviriSonucu>;
