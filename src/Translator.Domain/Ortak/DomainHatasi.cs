namespace Translator.Domain.Ortak;

// Is kurali ihlali (bos metin, bilinmeyen dil...). Normalde Application'daki dogrulama bunlari once yakalar;
// bu hata gelirse bir yerde dogrulama atlanmis demektir (bug), o yuzden arayuzde yakalanmaz, genel yakalayiciya gider.
public sealed class DomainHatasi(string mesaj) : Exception(mesaj);
