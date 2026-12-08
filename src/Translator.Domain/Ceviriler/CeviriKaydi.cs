using Translator.Domain.Diller;
using Translator.Domain.Ortak;

namespace Translator.Domain.Ceviriler;

// Gecmisteki bir ceviri. Sadece Olustur ile (kurallar kontrol edilerek) ya da dosyadan geri yuklenerek olusur.
public sealed record CeviriKaydi(
    Guid Id,
    string KaynakDilKodu,
    string HedefDilKodu,
    string Metin,
    string CeviriMetni,
    IReadOnlyList<Alternatif> Alternatifler,
    DateTimeOffset Zaman)
{
    public static CeviriKaydi Olustur(string metin, Dil kaynak, Dil hedef, Ceviri ceviri, DateTimeOffset zaman)
    {
        if (MetinKurallari.BosMu(metin))
        {
            throw new DomainHatasi("Çevrilecek metin boş olamaz.");
        }
        if (kaynak == hedef)
        {
            throw new DomainHatasi("Kaynak ve hedef dil aynı olamaz.");
        }
        return new CeviriKaydi(Guid.NewGuid(), kaynak.Kod, hedef.Kod, metin.Trim(), ceviri.Metin,
            ceviri.Alternatifler, zaman);
    }
}
