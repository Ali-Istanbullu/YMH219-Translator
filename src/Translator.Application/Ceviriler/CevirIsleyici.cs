using MediatR;
using Microsoft.Extensions.Logging;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;

namespace Translator.Application.Ceviriler;

// Buraya gelen komut dogrulamadan gecmistir (DogrulamaDavranisi). Sira: servis -> kayit -> gecmis.
// Servis hatasi (CeviriHatasi) oldugu gibi yukari gider. Gecmise yazilamazsa ceviri KAYBOLMAZ: sonuc doner,
// uyari ayrica gosterilir.
internal sealed class CevirIsleyici(
    ICeviriServisi servis,
    IGecmisDeposu gecmis,
    ISaat saat,
    ILogger<CevirIsleyici> log) : IRequestHandler<CevirKomutu, CeviriSonucu>
{
    public async Task<CeviriSonucu> Handle(CevirKomutu komut, CancellationToken iptal)
    {
        Dil kaynak = DilListesi.Getir(komut.KaynakDilKodu);
        Dil hedef = DilListesi.Getir(komut.HedefDilKodu);

        Ceviri ceviri = await servis.CevirAsync(komut.Metin.Trim(), kaynak, hedef, iptal);
        var kayit = CeviriKaydi.Olustur(komut.Metin, kaynak, hedef, ceviri, saat.Simdi);

        string? uyari = null;
        try
        {
            await gecmis.EkleAsync(kayit, iptal);
        }
        catch (GecmisHatasi hata)
        {
            // Beklenen dosya hatasi: logla, kullaniciya uyari olarak goster, ceviriyi yine dondur.
            log.LogWarning(hata, "Ceviri gecmise yazilamadi");
            uyari = hata.Message;
        }
        return new CeviriSonucu(kayit.DtoyaCevir(), uyari);
    }
}
