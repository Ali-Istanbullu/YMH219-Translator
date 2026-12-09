using System.Globalization;
using System.Net;
using System.Text.Json;
using Translator.Application.Ortak;
using Translator.Domain.Ceviriler;

namespace Translator.Infrastructure.MyMemory;

// MyMemory'nin JSON cevabini Ceviri'ye cevirir (System.Text.Json, JsonDocument).
// Ornek: { "responseData": { "translatedText": "Merhaba", "match": 1 }, "quotaFinished": false,
//          "responseStatus": 200, "responseDetails": "", "matches": [ { "translation": "Selam", "match": 0.74 } ] }
// Dikkat: MyMemory bazi alanlari bazen sayi bazen metin dondurur ("responseStatus": "429", "quality": "74");
// ikisi de kabul edilir. Gunluk hak dolunca HTTP 200 + quotaFinished=true doner.
// "matches" herkesin katki yaptigi ceviri hafizasindan gelir; benzer ama FARKLI cumlelerin cevirileri de olur
// (08.12.2026: "selam naber" icin "selam naber kiz" -> "Naber kiz"). Sozluge sadece kaynak cumlesi bizim
// metinle ayni olanlar girer (Ali karari).
internal static class MyMemoryCevapCozucu
{
    public const int AzamiAlternatif = 10;

    public static Ceviri Coz(string govde, string kaynakMetin)
    {
        JsonDocument belge;
        try
        {
            belge = JsonDocument.Parse(govde);
        }
        catch (JsonException hata)
        {
            throw new CeviriHatasi(CeviriHataTuru.GecersizCevap, hata);
        }

        using (belge)
        {
            JsonElement kok = belge.RootElement;
            if (kok.ValueKind != JsonValueKind.Object)
            {
                throw GecersizCevap("Cevap bir JSON nesnesi degil");
            }

            int? durum = Sayi(kok, "responseStatus");
            string? ceviri = Metin(kok, "responseData", "translatedText");
            bool kotaBitti = kok.TryGetProperty("quotaFinished", out JsonElement kota) && kota.ValueKind == JsonValueKind.True;
            if (kotaBitti || durum == 429 || (ceviri?.StartsWith("MYMEMORY WARNING", StringComparison.Ordinal) ?? false))
            {
                throw new CeviriHatasi(CeviriHataTuru.KotaDoldu);
            }
            if (durum is not null and not 200)
            {
                // Ornek: 403 "INVALID LANGUAGE PAIR". Ayrinti loga gitsin diye ic hataya yazilir.
                string ayrinti = Metin(kok, "responseDetails") ?? "";
                throw new CeviriHatasi(CeviriHataTuru.SunucuHatasi,
                    new InvalidOperationException($"MyMemory responseStatus {durum}: {ayrinti}"));
            }
            if (string.IsNullOrWhiteSpace(ceviri))
            {
                throw GecersizCevap("translatedText yok ya da bos");
            }

            string anaCeviri = Temizle(ceviri);
            return new Ceviri(anaCeviri, Alternatifler(kok, anaCeviri, kaynakMetin));
        }
    }

    // Sozluk listesi: kaynak cumlesi bizim metinle ayni olanlar; ana ceviriyle ayni olanlar ve tekrarlar cikar,
    // en benzer once, en fazla 10.
    private static IReadOnlyList<Alternatif> Alternatifler(JsonElement kok, string anaCeviri, string kaynakMetin)
    {
        if (!kok.TryGetProperty("matches", out JsonElement eslesmeler) || eslesmeler.ValueKind != JsonValueKind.Array)
        {
            return [];
        }
        string arananCumle = Sadelestir(kaynakMetin);
        var gorulen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase) { anaCeviri };
        var liste = new List<Alternatif>();
        foreach (JsonElement eslesme in eslesmeler.EnumerateArray())
        {
            string? metin = Metin(eslesme, "translation");
            if (string.IsNullOrWhiteSpace(metin) || Sadelestir(Metin(eslesme, "segment") ?? "") != arananCumle)
            {
                continue;
            }
            metin = Temizle(metin);
            if (gorulen.Add(metin))
            {
                liste.Add(new Alternatif(metin, Benzerlik(eslesme)));
            }
        }
        return liste.OrderByDescending(a => a.Benzerlik).Take(AzamiAlternatif).ToList();
    }

    // "match" 0-1 arasi oran (0.74 -> 74); yoksa "quality" yuzde. 0-100 disina cikmaz.
    private static int Benzerlik(JsonElement eslesme)
    {
        double? oran = Ondalik(eslesme, "match");
        int benzerlik = oran is not null ? (int)Math.Round(oran.Value * 100) : Sayi(eslesme, "quality") ?? 0;
        return Math.Clamp(benzerlik, 0, 100);
    }

    // Karsilastirma icin: harf/rakam disi atilir, bosluklar teklenir, kucuk harf; Turkce I/ı/İ/i ayni sayilir.
    // "Selam, naber?" == "selam naber"
    private static string Sadelestir(string cumle)
    {
        var sonuc = new System.Text.StringBuilder(cumle.Length);
        bool boslukBekliyor = false;
        foreach (char harf in cumle)
        {
            if (char.IsLetterOrDigit(harf))
            {
                if (boslukBekliyor && sonuc.Length > 0)
                {
                    sonuc.Append(' ');
                }
                boslukBekliyor = false;
                char kucuk = char.ToLowerInvariant(harf);
                sonuc.Append(kucuk == 'ı' ? 'i' : kucuk);
            }
            else if (char.IsWhiteSpace(harf) || char.IsPunctuation(harf))
            {
                boslukBekliyor = true;
            }
        }
        return sonuc.ToString();
    }

    // MyMemory bazen HTML karakterleri doner (&#39; -> ').
    private static string Temizle(string metin) => WebUtility.HtmlDecode(metin).Trim();

    private static CeviriHatasi GecersizCevap(string neden) =>
        new(CeviriHataTuru.GecersizCevap, new InvalidOperationException(neden));

    private static string? Metin(JsonElement nesne, params string[] yol)
    {
        JsonElement eleman = nesne;
        foreach (string ad in yol)
        {
            if (eleman.ValueKind != JsonValueKind.Object || !eleman.TryGetProperty(ad, out eleman))
            {
                return null;
            }
        }
        return eleman.ValueKind == JsonValueKind.String ? eleman.GetString() : null;
    }

    private static int? Sayi(JsonElement nesne, string ad)
    {
        if (!nesne.TryGetProperty(ad, out JsonElement eleman))
        {
            return null;
        }
        return eleman.ValueKind switch
        {
            JsonValueKind.Number when eleman.TryGetInt32(out int sayi) => sayi,
            JsonValueKind.String when int.TryParse(eleman.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int sayi) => sayi,
            _ => null,
        };
    }

    private static double? Ondalik(JsonElement nesne, string ad)
    {
        if (!nesne.TryGetProperty(ad, out JsonElement eleman))
        {
            return null;
        }
        return eleman.ValueKind switch
        {
            JsonValueKind.Number => eleman.GetDouble(),
            JsonValueKind.String when double.TryParse(eleman.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double sayi) => sayi,
            _ => null,
        };
    }
}
