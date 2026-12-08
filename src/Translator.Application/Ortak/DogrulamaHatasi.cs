namespace Translator.Application.Ortak;

// Uygulamanin BEKLENEN hatalari (DogrulamaHatasi, CeviriHatasi, GecmisHatasi, SesHatasi): mesajlari Turkce ve
// kullaniciya aynen gosterilir; arayuz bunlari yakalar, ekranda gosterir ve loglar. Bunlarin disindaki her hata
// bug sayilir ve genel yakalayiciya gider.

// Girilen bilgi gecersiz (bos metin, 500 bayttan uzun, ayni dil...). Istek servise HIC gitmez.
public sealed class DogrulamaHatasi(IReadOnlyList<string> mesajlar)
    : Exception(string.Join(Environment.NewLine, mesajlar))
{
    public IReadOnlyList<string> Mesajlar { get; } = mesajlar;
}
