using System.Text;

namespace Translator.Domain.Ceviriler;

// Cevrilecek metnin kurallari. Sinir MyMemory'den geliyor: tek istekte "q" en fazla 500 bayt (UTF-8).
// Bayt sayilir, karakter degil: "ş" 2 bayt, "日" 3 bayt. Yani 500 Turkce harf sigmayabilir.
public static class MetinKurallari
{
    public const int AzamiBayt = 500;

    public static int BaytSayisi(string? metin) => metin is null ? 0 : Encoding.UTF8.GetByteCount(metin);

    public static bool BosMu(string? metin) => string.IsNullOrWhiteSpace(metin);

    public static bool SigarMi(string? metin) => BaytSayisi(metin) <= AzamiBayt;
}
