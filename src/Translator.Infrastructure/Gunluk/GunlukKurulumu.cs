using Serilog;
using Serilog.Core;
using Translator.Infrastructure.Ayarlar;

namespace Translator.Infrastructure.Gunluk;

// Serilog: logs klasorunde tarih-saatli satirlar, dosya 1 MB'a gelince yenisi acilir, en fazla 5 dosya (en eskisi
// otomatik silinir). Kullanicinin metni ve cevirisi LOGLANMAZ (sadece dil cifti, sure, hata).
public static class GunlukKurulumu
{
    public static Logger Olustur(UygulamaYollari yollar) => new LoggerConfiguration()
        .MinimumLevel.Information()
        .WriteTo.File(
            Path.Combine(yollar.LogKlasoru, "translator.log"),
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}",
            fileSizeLimitBytes: 1024 * 1024,
            rollOnFileSizeLimit: true,
            retainedFileCountLimit: 5)
        .CreateLogger();
}
