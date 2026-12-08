namespace Translator.Infrastructure.Ayarlar;

// MyMemory baglanti ayarlari. Sadece Eposta kullanicidan gelir (ayarlar.json, istege bagli): verilirse gunluk ucretsiz
// hak 5000 karakterden 50000'e cikar (MyMemory "de" parametresi). Sureler/deneme sayisi sabit; testler kisaltir.
public sealed record MyMemoryAyarlari
{
    public Uri AdresTabani { get; init; } = new("https://api.mymemory.translated.net/");
    public string? Eposta { get; init; }

    // Tek denemenin en uzun suresi ve yeniden denemeler dahil toplam sure.
    public TimeSpan DenemeZamanAsimi { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan ToplamZamanAsimi { get; init; } = TimeSpan.FromSeconds(30);

    // Gecici hatada (ag, zaman asimi, 5xx) kac kez daha denenir; bekleme her seferinde ikiye katlanir (1 sn, 2 sn).
    public int YenidenDenemeSayisi { get; init; } = 2;
    public TimeSpan YenidenDenemeBeklemesi { get; init; } = TimeSpan.FromSeconds(1);
}
