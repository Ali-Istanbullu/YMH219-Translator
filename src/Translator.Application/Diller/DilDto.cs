namespace Translator.Application.Diller;

// Menude gosterilecek dil. ToString menude gorunen ad.
public sealed record DilDto(string Kod, string Ad)
{
    public override string ToString() => Ad;
}
