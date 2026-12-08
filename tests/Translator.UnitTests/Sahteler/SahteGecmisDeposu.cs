using Translator.Application.Gecmis;
using Translator.Domain.Ceviriler;

namespace Translator.UnitTests.Sahteler;

// Dosya yerine bellekte liste. YazmaHatasi verilirse Ekle/Temizle/DisaAktar onu firlatir (dosya hatasi taklidi).
internal sealed class SahteGecmisDeposu : IGecmisDeposu
{
    public List<CeviriKaydi> Kayitlar { get; } = [];
    public Exception? YazmaHatasi { get; set; }
    public bool Temizlendi { get; private set; }
    public string? DisaAktarilanYol { get; private set; }

    public Task<IReadOnlyList<CeviriKaydi>> TumunuGetirAsync(CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<CeviriKaydi>>(Kayitlar.ToList());

    public Task EkleAsync(CeviriKaydi kayit, CancellationToken iptal)
    {
        HataVarsaFirlat();
        Kayitlar.Add(kayit);
        return Task.CompletedTask;
    }

    public Task TemizleAsync(CancellationToken iptal)
    {
        HataVarsaFirlat();
        Kayitlar.Clear();
        Temizlendi = true;
        return Task.CompletedTask;
    }

    public Task DisaAktarAsync(string hedefYol, CancellationToken iptal)
    {
        HataVarsaFirlat();
        DisaAktarilanYol = hedefYol;
        return Task.CompletedTask;
    }

    private void HataVarsaFirlat()
    {
        if (YazmaHatasi is not null)
        {
            throw YazmaHatasi;
        }
    }
}
