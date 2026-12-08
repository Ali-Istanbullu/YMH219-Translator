using Translator.Domain.Ceviriler;

namespace Translator.Infrastructure.Gecmis;

// gecmis.json'un bicimi. Surum, ileride bicim degisirse eski dosyayi tanimak icin.
internal sealed record GecmisDosyasi(int Surum, List<CeviriKaydi>? Kayitlar)
{
    public const int GuncelSurum = 1;
}
