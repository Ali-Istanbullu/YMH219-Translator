# Translator: Çok Dilli Sözlük ve Çeviri

[![CI](https://github.com/Ali-Istanbullu/YMH219-Translator/actions/workflows/ci.yml/badge.svg)](https://github.com/Ali-Istanbullu/YMH219-Translator/actions/workflows/ci.yml)

<p align="center"><img src="assets/translator.png" width="96" alt="Translator ikonu"></p>

Yazılan metni 10 dil arasında çeviren Windows Forms uygulaması. Çeviri **MyMemory** web servisine `HttpClient`
ile **asenkron** istekle yapılır, cevap `System.Text.Json` ile çözülür; istek sürerken pencere donmaz. Aynı cümlenin
başka çevirileri **sözlük** listesinde gösterilir. **YMH219 Nesne Tabanlı Programlama**, Ek Ödev 8.

**Ali İstanbullu, 250542019**

## Ekran Görüntüleri

| Çeviri ve sözlük | İnternet yokken |
|---|---|
| ![Çeviri ve sözlük](docs/screenshots/ceviri.png) | ![İnternet yokken hata mesajı](docs/screenshots/cevrimdisi.png) |

## Özellikler

- **Dil seçimi:** hazır menüden kaynak ve hedef dil (Türkçe, English, Deutsch, Français, Español, Italiano, Русский,
  العربية, 日本語, 中文). **⇄** dilleri değiştirir; ekrandaki çeviri yeni metin olur (geri çeviri için).
- **Çeviri:** Çevir düğmesi ya da **Ctrl+Enter**. İstek sürerken düğme "Çevriliyor..." olur, pencere kullanılabilir kalır.
- **Sözlük / alternatif çeviriler:** MyMemory'nin çeviri hafızasında aynı cümlenin başka çevirileri, benzerlik
  yüzdesiyle (örnek: "book" → Rezervasyon; sözlükte "kitap", "rezervasyon yapın").
- **Sesli okuma:** çeviri, hedef dilin Windows sesiyle okunur (Türkçe: Microsoft Tolga). Okurken aynı düğme "Durdur" olur.
- **Geçmiş:** her çeviri listeye ve dosyaya (`%LocalAppData%\Translator\gecmis.json`) yazılır, açılışta yüklenir.
  Satıra tıklayınca o çeviri geri gelir. En fazla 200 kayıt (en eskisi silinir).
  **Geçmişi temizle** (onay sorar) ve **Dışa aktar (.json)**.
- **Bayt sayacı:** MyMemory tek istekte en fazla 500 bayt (UTF-8) kabul ediyor. Sayaç bunu gösterir; "ş" 2 bayt sayılır.
- **Hatalar uygulamayı kapatmaz.** Her biri ne olduğunu ve ne yapılacağını Türkçe söyler:

| Durum | Uygulama ne yapıyor |
|---|---|
| Boş metin, 500 bayttan uzun metin, aynı dil | Durum çubuğunda uyarı; istek gönderilmez |
| İnternet yok | Ağ kartı bağlı değilse hemen, bağlantı istek sırasında koptuysa denemelerden sonra: "Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edin" |
| Servis cevap vermiyor / 5xx | 2 kez daha dener (1 sn, 2 sn bekleyerek); tek deneme en fazla 10 sn, toplam 30 sn |
| Günlük ücretsiz hak doldu | Tekrar denemez; yarın ya da e-posta ile hakkı artırmayı söyler |
| Bozuk cevap | "Anlaşılamayan bir cevap geldi" |
| O dilin Windows sesi yok | Sesin nereden ekleneceğini söyler |
| Geçmiş dosyası bozuk | Yedeğini alır (`gecmis.bozuk-<zaman>.json`), boş geçmişle devam eder |

## API Seçimi: MyMemory

**Anahtarsız** MyMemory (`https://api.mymemory.translated.net/get?q=...&langpair=tr|en`) seçildi: hesap ve API
anahtarı gerekmez, repoya sır girmez. Sınırları (MyMemory belgesi):

- Tek istekte en fazla 500 bayt metin.
- Günde 5.000 karakter (IP başına). `%LocalAppData%\Translator\ayarlar.json` dosyasına e-posta yazılırsa 50.000:

```json
{ "MyMemoryEposta": "ad@ornek.com" }
```

Bu dosya isteğe bağlıdır ve repoya girmez. Yoksa, bozuksa ya da e-posta geçersizse varsayılanla devam edilir.

## Kurulum

[Releases](https://github.com/Ali-Istanbullu/YMH219-Translator/releases) sayfasından `Translator-Kurulum-1.0.0.exe`
(6,5 MB) indirilip çalıştırılır. .NET 10 Desktop Runtime yoksa kurulum onu indirip sessizce kurar; inmez ya da
kurulamazsa kurulum hata verip durur.

| Gereksinim | Kurulum ne yapıyor |
|---|---|
| Windows 10 (2004 ve sonrası) / 11, x64 | Daha eski Windows ve Arm64'te kurulum başlamaz |
| .NET 10 Desktop Runtime (x64) | Yoksa indirip kurar |
| İnternet | Çeviri için gerekir (geçmiş ve sesli okuma internetsiz çalışır) |
| Hedef dilin Windows sesi | Kurulum ekleyemez. Ayarlar → Saat ve dil → Konuşma → Ses ekle |

Kaldırınca program klasörü silinir; `%LocalAppData%\Translator` (geçmiş, ayarlar, loglar) kalır, yeniden kurulunca
geçmiş geri gelir.

### Kaynak koddan

Windows x64, .NET SDK 10.0.401:

```powershell
dotnet test Translator.slnx
dotnet run --project src/Translator.WinForms -c Release
```

Kurulum dosyası için: `installer\kurulum-olustur.ps1` (Inno Setup gerekir).

## Mimari

Clean Architecture; bağımlılık hep içe doğru (WinForms → Presentation/Infrastructure → Application → Domain).

```
src/Translator.Domain          Paketsiz çekirdek: diller, 500 bayt kuralı, çeviri kaydı, geçmiş sınırı
src/Translator.Application     CQRS + MediatR: CevirKomutu, GecmisSorgusu, SesliOkuKomutu...; FluentValidation hattı;
                               dış dünya arayüzleri (ICeviriServisi, IGecmisDeposu, ISeslendirici, ISaat)
src/Translator.Infrastructure  MyMemory (HttpClient + yeniden deneme), JSON geçmiş dosyası, Windows sesi, Serilog, ayarlar
src/Translator.Presentation    MVP: AnaSunucu ekranın davranışını yönetir, formu sadece IAnaGorunum olarak bilir
src/Translator.WinForms        Translator.exe: pasif görünüm (AnaForm), genel hata yakalayıcı, DI (sadece Program.cs)
tests/...                      Birim, smoke, performans testleri
installer/                     Inno Setup betiği ve kurulum oluşturma betiği
.github/workflows              CI (her push'ta derle + test), Release (v* etiketiyle kurulum dosyası)
```

**Hata yaklaşımı:** beklenen hatalar (ağ, zaman aşımı, kota, dosya, ses) oluştukları yerde **türleriyle** yakalanır ve
adlandırılmış hatalara çevrilir (`CeviriHatasi`, `GecmisHatasi`, `SesHatasi`, `DogrulamaHatasi`); ekranda Türkçe
gösterilir ve loglanır. Kodda `catch (Exception)` yoktur. Beklenmeyen hata (bug) yakalanmaz: Debug'da debugger hatanın
satırında durur, Release'te genel yakalayıcı loglar ve tek bir genel mesaj gösterir.

## Testler

| Proje | Ne test ediliyor | Sayı |
|---|---|---|
| `Translator.UnitTests` | Domain kuralları; doğrulama ve işleyiciler (gerçek MediatR hattı, sahte servisler); MyMemory cevabı ve yeniden deneme hattı (sahte HTTP ve ağ, **gerçek MyMemory cevapları** dahil); geçmiş dosyası (geçici klasörde); ayarlar; `AnaSunucu` (sahte görünümle) | 87 |
| `Translator.SmokeTests` | Gerçek DI kayıtları, exe açılıp kapanıyor mu, gerçek MyMemory çevirisi, gerçek Türkçe ses (Windows) | 4 |
| `Translator.PerformanceTests` | Cevap çözme hızı, 200 kayıtlık geçmişi yazma/okuma | 2 |

İnternet, MyMemory hakkı ya da Türkçe ses gerektiren smoke testleri, bunlar yoksa atlanır (GitHub'ın sunucusunda ses yok).

Ölçümler (geliştirici bilgisayarı: AMD Athlon Silver 7120U, 2 çekirdek, Release):

| Ölçüm | Sonuç | Eşik |
|---|---|---|
| MyMemory cevabını çözme (20 eşleşmeli cevap) | 155 µs | 700 µs |
| Dolu geçmişe ekleme (200 kayıt yeniden yazılır) | 24,2 ms | 100 ms |
| Açılışta 200 kaydı okuma (405 KB) | 46,2 ms | 300 ms |

## Teknolojiler

C# / .NET 10, Windows Forms, Windows.Media.SpeechSynthesis (WinRT). NuGet paketleri:
- MediatR 15.0.0, FluentValidation 12.2.0
- Microsoft.Extensions.Http 10.0.15 ve Microsoft.Extensions.Http.Resilience 10.11.1 (yeniden deneme, zaman aşımı)
- Microsoft.Extensions.DependencyInjection / Logging 10.0.15
- Serilog 4.4.2, Serilog.Extensions.Logging 10.0.0, Serilog.Sinks.File 7.0.0
- MSTest 4.0.2

`HttpClient`, `async/await`, `System.Text.Json` (`JsonDocument`) .NET'in kendisinden. Kurulum Inno Setup, CI/CD GitHub Actions.

## Kod Sözlüğü

| Kod | Anlamı |
|---|---|
| `Dil`, `DilListesi` | Bir dil (MyMemory kodu, menü adı, Windows ses kültürü); hazır 10 dillik menü |
| `MetinKurallari` | 500 bayt (UTF-8) sınırı ve bayt sayımı |
| `Ceviri`, `Alternatif` | Servisin sonucu: asıl çeviri + sözlük için alternatifler (benzerlik %) |
| `CeviriKaydi` | Geçmişteki bir çeviri |
| `CevirKomutu` / `CevirIsleyici` | Çevir: servis → kayıt → geçmiş; geçmişe yazılamazsa çeviri kaybolmaz |
| `DogrulamaDavranisi` | MediatR hattı: geçersiz istek işleyiciye (servise) hiç gitmez |
| `ICeviriServisi` / `MyMemoryCeviriServisi` | Metni çevirir; hataları `CeviriHatasi` türlerine çevirir |
| `MyMemoryCevapCozucu` | MyMemory JSON'unu çözer (alanlar bazen sayı bazen metin), kota ve sözlük filtresi |
| `GeciciHata` | Hangi hatada yeniden denenir (ağ, zaman aşımı, 408, 5xx; 429 ve 4xx değil) |
| `IAgDurumu` / `SistemAgDurumu` | Varsayılan ağı (gateway) olan bağlı bir ağ kartı var mı (Docker/WSL sanal kartları sayılmaz) |
| `IGecmisDeposu` / `JsonGecmisDeposu` | Geçmiş dosyası: güvenli yazma, bozuk dosya yedeği |
| `ISeslendirici` / `WindowsSeslendirici` | Hedef dilin Windows sesiyle okuma |
| `AnaSunucu`, `IAnaGorunum`, `AnaForm` | MVP: davranış, görünüm arayüzü, pencere |
| `CeviriHatasi`, `GecmisHatasi`, `SesHatasi`, `DogrulamaHatasi` | Beklenen hatalar; mesajları kullanıcıya aynen gösterilir |
| `GenelHataYakalayici` | Beklenmeyen hatalar (bug): Debug'da debugger durur, Release'te log + tek mesaj |

## Sınırlamalar

- **Çeviri internet ister** ve MyMemory'nin ücretsiz sınırlarına bağlıdır: tek istekte 500 bayt, günde 5.000
  karakter (e-postayla 50.000).
- **Sözlük, MyMemory'nin herkesin katkı yaptığı çeviri hafızasından gelir;** hatalı kayıt olabilir. Bu yüzden sadece
  kaynak cümlesi metinle **aynı** olan kayıtlar gösterilir (benzer ama farklı cümleler elenir). Kayıt yoksa liste boştur.
- Sesli okuma, hedef dilin Windows'ta yüklü sesine bağlı.
- Sadece Windows 10 (2004+) / 11 x64. Kurulum dosyası imzasız: SmartScreen uyarısında "Ek bilgi → Yine de çalıştır".
- Çevrilen metinler loga yazılmaz (sadece dil çifti, HTTP durumu, süre). Loglar `%LocalAppData%\Translator\logs`
  altında, 1 MB × 5 dosya.

## Lisans

[MIT](LICENSE) © 2026 Ali İstanbullu. Çeviriler MyMemory (Translated srl) servisinden gelir.
