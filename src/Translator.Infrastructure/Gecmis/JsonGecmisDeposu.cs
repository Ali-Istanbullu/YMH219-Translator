using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.Extensions.Logging;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;
using Translator.Domain.Diller;
using Translator.Infrastructure.Ayarlar;

namespace Translator.Infrastructure.Gecmis;

// Ceviri gecmisi: %LocalAppData%\Translator\gecmis.json. Dosya ilk istekte bir kez okunur, sonra bellekte tutulur;
// her degisiklikte butunuyle yeniden yazilir (once gecici dosyaya, sonra yerine: yari yazilmis dosya kalmaz).
// - Dosya yoksa: bos gecmis. Klasor silinmisse ilk yazmada yeniden olusur.
// - Dosya bozuksa (elle bozulmus JSON): yedeklenir (gecmis.bozuk-<zaman>.json), bos gecmisle devam edilir, loglanir.
// - Dosya okunamaz/yazilamazsa (izin yok, kilitli, disk dolu): GecmisHatasi (Turkce sebep), ayrinti loga.
internal sealed class JsonGecmisDeposu(UygulamaYollari yollar, ILogger<JsonGecmisDeposu> log) : IGecmisDeposu, IDisposable
{
    // Turkce/Japonca harfler dosyada okunur kalsin (ş yerine ş).
    private static readonly JsonSerializerOptions JsonAyarlari = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    private readonly SemaphoreSlim kilit = new(1, 1);
    private List<CeviriKaydi>? kayitlar;

    public async Task<IReadOnlyList<CeviriKaydi>> TumunuGetirAsync(CancellationToken iptal)
    {
        await kilit.WaitAsync(iptal);
        try
        {
            return (await YukleAsync(iptal)).OrderByDescending(k => k.Zaman).ToList();
        }
        finally
        {
            kilit.Release();
        }
    }

    public async Task EkleAsync(CeviriKaydi kayit, CancellationToken iptal)
    {
        await kilit.WaitAsync(iptal);
        try
        {
            List<CeviriKaydi> yeni = (await YukleAsync(iptal))
                .Append(kayit)
                .OrderByDescending(k => k.Zaman)
                .Take(GecmisKurallari.AzamiKayit)
                .ToList();
            await YazAsync(yollar.GecmisDosyasi, yeni, "Çeviri geçmişe kaydedilemedi", atomik: true, iptal);
            kayitlar = yeni;
        }
        finally
        {
            kilit.Release();
        }
    }

    public async Task TemizleAsync(CancellationToken iptal)
    {
        await kilit.WaitAsync(iptal);
        try
        {
            await YazAsync(yollar.GecmisDosyasi, [], "Geçmiş temizlenemedi", atomik: true, iptal);
            kayitlar = [];
        }
        finally
        {
            kilit.Release();
        }
    }

    public async Task DisaAktarAsync(string hedefYol, CancellationToken iptal)
    {
        await kilit.WaitAsync(iptal);
        try
        {
            List<CeviriKaydi> liste = (await YukleAsync(iptal)).OrderByDescending(k => k.Zaman).ToList();
            await YazAsync(hedefYol, liste, "Geçmiş dışa aktarılamadı", atomik: false, iptal);
        }
        finally
        {
            kilit.Release();
        }
    }

    public void Dispose() => kilit.Dispose();

    private async Task<List<CeviriKaydi>> YukleAsync(CancellationToken iptal)
    {
        if (kayitlar is not null)
        {
            return kayitlar;
        }

        string json;
        try
        {
            json = await File.ReadAllTextAsync(yollar.GecmisDosyasi, iptal);
        }
        catch (Exception hata) when (hata is FileNotFoundException or DirectoryNotFoundException)
        {
            return kayitlar = [];   // ilk acilis ya da kullanici sildi
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new GecmisHatasi($"Geçmiş okunamadı: {Neden(hata)}", hata);
        }

        GecmisDosyasi? dosya;
        try
        {
            dosya = JsonSerializer.Deserialize<GecmisDosyasi>(json, JsonAyarlari);
        }
        catch (JsonException hata)
        {
            BozukDosyayiYedekle(hata);
            return kayitlar = [];
        }
        return kayitlar = GecerliKayitlar(dosya);
    }

    // Elle duzenlenmis dosyada eksik alanli ya da bilinmeyen dilli kayit olabilir: onlar atlanir (loglanir).
    private List<CeviriKaydi> GecerliKayitlar(GecmisDosyasi? dosya)
    {
        List<CeviriKaydi> hepsi = dosya?.Kayitlar ?? [];
        List<CeviriKaydi> gecerli = hepsi.Where(k =>
                k is { Metin: not null, CeviriMetni: not null, Alternatifler: not null }
                && DilListesi.Bul(k.KaynakDilKodu) is not null
                && DilListesi.Bul(k.HedefDilKodu) is not null)
            .ToList();
        if (gecerli.Count != hepsi.Count)
        {
            log.LogWarning("Gecmis dosyasinda {Sayi} gecersiz kayit atlandi", hepsi.Count - gecerli.Count);
        }
        return gecerli;
    }

    private void BozukDosyayiYedekle(JsonException hata)
    {
        string yedek = Path.Combine(yollar.KokKlasor, $"gecmis.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        try
        {
            File.Move(yollar.GecmisDosyasi, yedek, overwrite: true);
            log.LogWarning(hata, "Gecmis dosyasi bozuk; {Yedek} olarak yedeklendi, bos gecmisle devam ediliyor", yedek);
        }
        catch (Exception tasimaHatasi) when (tasimaHatasi is IOException or UnauthorizedAccessException)
        {
            throw new GecmisHatasi($"Geçmiş dosyası bozuk ve yedeklenemedi: {Neden(tasimaHatasi)}", tasimaHatasi);
        }
    }

    private static async Task YazAsync(string yol, List<CeviriKaydi> liste, string islem, bool atomik,
        CancellationToken iptal)
    {
        string json = JsonSerializer.Serialize(new GecmisDosyasi(GecmisDosyasi.GuncelSurum, liste), JsonAyarlari);
        try
        {
            if (!atomik)
            {
                await File.WriteAllTextAsync(yol, json, iptal);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            string gecici = yol + ".tmp";
            await File.WriteAllTextAsync(gecici, json, iptal);
            File.Move(gecici, yol, overwrite: true);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new GecmisHatasi($"{islem}: {Neden(hata)}", hata);
        }
    }

    // Kullaniciya giden Turkce sebep (ayrintili Ingilizce mesaj sadece logda).
    private static string Neden(Exception hata) => hata switch
    {
        UnauthorizedAccessException => "dosyaya erişim izni yok.",
        DirectoryNotFoundException => "klasör bulunamadı.",
        _ => "dosya başka bir programda açık ya da disk dolu.",
    };
}
