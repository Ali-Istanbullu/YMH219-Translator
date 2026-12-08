namespace Translator.Application.Ceviriler;

// Ceviri basarili. GecmisUyarisi doluysa ceviri yapildi ama gecmise yazilamadi (kullaniciya uyari olarak gosterilir).
public sealed record CeviriSonucu(CeviriKaydiDto Kayit, string? GecmisUyarisi);
