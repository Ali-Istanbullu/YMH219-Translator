namespace Translator.Application.Ortak;

// Sesli okutma yapilamadi (o dilin sesi yuklu degil, ses cihazi yok).
public sealed class SesHatasi(string mesaj, Exception? icHata = null) : Exception(mesaj, icHata);
