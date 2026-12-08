using MediatR;

namespace Translator.Application.Seslendirme;

// "Sesli oku": cevrilen metni hedef dilin sesiyle okur. Durdurmak icin gonderirken verilen iptal kullanilir.
public sealed record SesliOkuKomutu(string Metin, string DilKodu) : IRequest;
