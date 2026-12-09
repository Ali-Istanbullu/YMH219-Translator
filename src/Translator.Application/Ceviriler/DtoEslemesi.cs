using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;

namespace Translator.Application.Ceviriler;

// Domain kaydi -> arayuz kaydi.
internal static class DtoEslemesi
{
    public static CeviriKaydiDto DtoyaCevir(this CeviriKaydi kayit) => new(
        kayit.Id,
        kayit.KaynakDilKodu,
        DilListesi.Getir(kayit.KaynakDilKodu).Ad,
        kayit.HedefDilKodu,
        DilListesi.Getir(kayit.HedefDilKodu).Ad,
        kayit.Metin,
        kayit.CeviriMetni,
        kayit.Alternatifler.Select(a => new AlternatifDto(a.Metin, a.Benzerlik)).ToList(),
        kayit.Zaman);
}
