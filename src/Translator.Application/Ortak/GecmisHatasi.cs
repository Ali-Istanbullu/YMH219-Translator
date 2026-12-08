namespace Translator.Application.Ortak;

// Gecmis dosyasi okunamadi/yazilamadi (disk dolu, izin yok, dosya kilitli). Mesaj ne yapilamadigini soyler.
public sealed class GecmisHatasi(string mesaj, Exception icHata) : Exception(mesaj, icHata);
