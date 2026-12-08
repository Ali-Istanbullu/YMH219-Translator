using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Translator.Infrastructure.Ayarlar;

// ayarlar.json'u okur. Dosya istege bagli: yoksa, bozuksa ya da e-posta gecersizse varsayilanlarla devam edilir
// (uygulama acilmaya engel olmaz, sebebi loglanir). Ornek dosya: { "MyMemoryEposta": "ad@ornek.com" }
public static class AyarOkuyucu
{
    public static MyMemoryAyarlari Oku(UygulamaYollari yollar, ILogger log)
    {
        var varsayilan = new MyMemoryAyarlari();
        string json;
        try
        {
            json = File.ReadAllText(yollar.AyarDosyasi);
        }
        catch (Exception hata) when (hata is FileNotFoundException or DirectoryNotFoundException)
        {
            return varsayilan;   // normal durum: ayar dosyasi yok
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            log.LogWarning(hata, "ayarlar.json okunamadi, varsayilan ayarlar kullaniliyor");
            return varsayilan;
        }

        AyarDosyasi? dosya;
        try
        {
            dosya = JsonSerializer.Deserialize<AyarDosyasi>(json);
        }
        catch (JsonException hata)
        {
            log.LogWarning(hata, "ayarlar.json bozuk, varsayilan ayarlar kullaniliyor");
            return varsayilan;
        }

        string? eposta = dosya?.MyMemoryEposta?.Trim();
        if (string.IsNullOrEmpty(eposta))
        {
            return varsayilan;
        }
        if (!MailAddress.TryCreate(eposta, out _))
        {
            log.LogWarning("ayarlar.json'daki e-posta gecersiz, kullanilmiyor");
            return varsayilan;
        }
        return varsayilan with { Eposta = eposta };
    }

    private sealed record AyarDosyasi(string? MyMemoryEposta);
}
