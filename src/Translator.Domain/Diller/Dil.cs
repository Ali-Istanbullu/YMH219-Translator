namespace Translator.Domain.Diller;

// Uygulamanin destekledigi bir dil.
//   Kod: MyMemory'ye "langpair" icinde giden kod (ornek "tr", "zh-CN").
//   Ad: menude gorunen ad, dilin kendi yazisiyla (Türkçe, Deutsch, 日本語...).
//   KulturKodu: Windows'ta bu dilin sesini bulmak icin (ornek "tr-TR").
public sealed record Dil(string Kod, string Ad, string KulturKodu)
{
    public override string ToString() => Ad;
}
