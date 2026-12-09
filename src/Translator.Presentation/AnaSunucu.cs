using MediatR;
using Microsoft.Extensions.Logging;
using Translator.Application.Ceviriler;
using Translator.Application.Diller;
using Translator.Application.Gecmis;
using Translator.Application.Ortak;
using Translator.Application.Seslendirme;
using Translator.Domain.Ceviriler;

namespace Translator.Presentation;

// Ana ekranin sunucusu (MVP). Gorunumun olaylarini dinler, istegi Application'a MediatR ile gonderir, sonucu gorunume
// gosterir. BEKLENEN hatalar burada, turleriyle yakalanir:
//   DogrulamaHatasi -> durum cubugunda uyari (pencere acilmaz, kullanici hemen duzeltir)
//   CeviriHatasi, SesHatasi, GecmisHatasi -> mesaj penceresi + durum cubugu + log
// Bunlarin disindaki her hata bug'dir: yakalanmaz, genel yakalayiciya gider.
public sealed class AnaSunucu : IDisposable
{
    public const string VarsayilanKaynakDil = "tr";
    public const string VarsayilanHedefDil = "en";

    private readonly IAnaGorunum gorunum;
    private readonly ISender arabulucu;
    private readonly ILogger<AnaSunucu> log;

    // Pencere kapaninca suren ceviri/okuma birakilir.
    private readonly CancellationTokenSource kapanis = new();
    private CancellationTokenSource? okumaIptali;

    private List<CeviriKaydiDto> gecmis = [];
    private CeviriKaydiDto? gosterilen;   // ekrandaki ceviri (sesli okuma ve dil degistirme bunu kullanir)
    private bool ceviriyor;

    public AnaSunucu(IAnaGorunum gorunum, ISender arabulucu, ILogger<AnaSunucu> log)
    {
        this.gorunum = gorunum;
        this.arabulucu = arabulucu;
        this.log = log;

        // Olay -> gorev. Gorevler testlerde dogrudan cagrilir.
        gorunum.Yuklendi += async (_, _) => await BaslatAsync();
        gorunum.MetinDegisti += (_, _) => SayaciGuncelle();
        gorunum.CevirIstendi += async (_, _) => await CevirAsync();
        gorunum.DilleriDegistirIstendi += (_, _) => DilleriDegistir();
        gorunum.SesliOkuIstendi += async (_, _) => await SesliOkuAsync();
        gorunum.GecmisSecildi += (_, id) => GecmistenYukle(id);
        gorunum.GecmisiTemizleIstendi += async (_, _) => await GecmisiTemizleAsync();
        gorunum.DisaAktarIstendi += async (_, _) => await DisaAktarAsync();
        gorunum.Kapaniyor += (_, _) => Kapat();
    }

    public async Task BaslatAsync()
    {
        gorunum.DilleriGoster(await arabulucu.Send(new DillerSorgusu(), kapanis.Token));
        gorunum.DilleriSec(VarsayilanKaynakDil, VarsayilanHedefDil);
        SayaciGuncelle();
        gorunum.OkumaDurumunuGoster(okunabilir: false, okuyor: false);
        try
        {
            gecmis = (await arabulucu.Send(new GecmisSorgusu(), kapanis.Token)).ToList();
            gorunum.GecmisiGoster(gecmis);
            gorunum.DurumGoster("Hazır. Metni yazıp Çevir'e (Ctrl+Enter) basın.", DurumTuru.Bilgi);
        }
        catch (GecmisHatasi hata)
        {
            // Gecmis okunamasa da ceviri yapilabilir: uygulama acilir, uyari verilir.
            log.LogWarning(hata, "Gecmis yuklenemedi");
            gorunum.DurumGoster(hata.Message, DurumTuru.Uyari);
        }
    }

    public void SayaciGuncelle() =>
        gorunum.SayaciGoster(MetinKurallari.BaytSayisi(gorunum.KaynakMetin), MetinKurallari.AzamiBayt);

    public async Task CevirAsync()
    {
        if (ceviriyor)
        {
            return;   // cift tiklama / Ctrl+Enter tekrari
        }
        ceviriyor = true;
        gorunum.CeviriyorGoster(true);
        gorunum.DurumGoster("Çevriliyor...", DurumTuru.Bilgi);
        try
        {
            var komut = new CevirKomutu(gorunum.KaynakMetin, gorunum.KaynakDilKodu ?? "", gorunum.HedefDilKodu ?? "");
            CeviriSonucu sonuc = await arabulucu.Send(komut, kapanis.Token);

            Goster(sonuc.Kayit);
            gecmis.Insert(0, sonuc.Kayit);
            gecmis = gecmis.Take(GecmisKurallari.AzamiKayit).ToList();
            gorunum.GecmisiGoster(gecmis);
            if (sonuc.GecmisUyarisi is null)
            {
                gorunum.DurumGoster($"Çevrildi ({sonuc.Kayit.KaynakDilAdi} → {sonuc.Kayit.HedefDilAdi}).", DurumTuru.Basari);
            }
            else
            {
                gorunum.DurumGoster($"Çevrildi, ama {KucukHarfle(sonuc.GecmisUyarisi)}", DurumTuru.Uyari);
            }
        }
        catch (DogrulamaHatasi hata)
        {
            gorunum.DurumGoster(string.Join(" ", hata.Mesajlar), DurumTuru.Uyari);
        }
        catch (CeviriHatasi hata)
        {
            log.LogWarning(hata, "Ceviri yapilamadi: {Tur}", hata.Tur);
            gorunum.DurumGoster(hata.Message, DurumTuru.Hata);
            gorunum.HataGoster("Çeviri yapılamadı", hata.Message);
        }
        catch (OperationCanceledException) when (kapanis.IsCancellationRequested)
        {
            // pencere kapaniyor: sonucu gosterecek yer yok
        }
        finally
        {
            ceviriyor = false;
            if (!kapanis.IsCancellationRequested)
            {
                gorunum.CeviriyorGoster(false);
            }
        }
    }

    // Kaynak ve hedef dil yer degistirir; ekranda ceviri varsa o, yeni kaynak metin olur (geri ceviri icin).
    public void DilleriDegistir()
    {
        if (gorunum.KaynakDilKodu is not { } kaynak || gorunum.HedefDilKodu is not { } hedef)
        {
            return;
        }
        OkumayiDurdur();
        gorunum.DilleriSec(hedef, kaynak);
        if (gosterilen is not null)
        {
            gorunum.KaynakMetin = gosterilen.CeviriMetni;
            gosterilen = null;
            gorunum.CeviriyiGoster("", []);
            gorunum.OkumaDurumunuGoster(okunabilir: false, okuyor: false);
        }
        SayaciGuncelle();
    }

    // Ceviriyi okur; okurken tekrar basilirsa durdurur.
    public async Task SesliOkuAsync()
    {
        if (okumaIptali is not null)
        {
            OkumayiDurdur();
            return;
        }
        if (gosterilen is null)
        {
            gorunum.DurumGoster("Okunacak çeviri yok. Önce çevirin.", DurumTuru.Uyari);
            return;
        }

        using var iptal = CancellationTokenSource.CreateLinkedTokenSource(kapanis.Token);
        okumaIptali = iptal;
        gorunum.OkumaDurumunuGoster(okunabilir: true, okuyor: true);
        gorunum.DurumGoster($"Okunuyor ({gosterilen.HedefDilAdi})...", DurumTuru.Bilgi);
        try
        {
            await arabulucu.Send(new SesliOkuKomutu(gosterilen.CeviriMetni, gosterilen.HedefDilKodu), iptal.Token);
            gorunum.DurumGoster("Okuma bitti.", DurumTuru.Bilgi);
        }
        catch (DogrulamaHatasi hata)
        {
            gorunum.DurumGoster(string.Join(" ", hata.Mesajlar), DurumTuru.Uyari);
        }
        catch (SesHatasi hata)
        {
            log.LogWarning(hata, "Sesli okuma yapilamadi");
            gorunum.DurumGoster(hata.Message, DurumTuru.Hata);
            gorunum.HataGoster("Sesli okuma yapılamadı", hata.Message);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            if (!kapanis.IsCancellationRequested)
            {
                gorunum.DurumGoster("Okuma durduruldu.", DurumTuru.Bilgi);
            }
        }
        finally
        {
            okumaIptali = null;
            if (!kapanis.IsCancellationRequested)
            {
                gorunum.OkumaDurumunuGoster(okunabilir: gosterilen is not null, okuyor: false);
            }
        }
    }

    public void GecmistenYukle(Guid id)
    {
        CeviriKaydiDto? kayit = gecmis.FirstOrDefault(k => k.Id == id);
        if (kayit is null)
        {
            return;
        }
        OkumayiDurdur();
        gorunum.DilleriSec(kayit.KaynakDilKodu, kayit.HedefDilKodu);
        gorunum.KaynakMetin = kayit.Metin;
        Goster(kayit);
        SayaciGuncelle();
        gorunum.DurumGoster($"Geçmişten yüklendi ({kayit.Zaman.LocalDateTime:dd.MM.yyyy HH:mm}).", DurumTuru.Bilgi);
    }

    public async Task GecmisiTemizleAsync()
    {
        if (gecmis.Count == 0)
        {
            gorunum.DurumGoster("Geçmiş zaten boş.", DurumTuru.Bilgi);
            return;
        }
        if (!gorunum.OnayIste($"Geçmişteki {gecmis.Count} çeviri silinsin mi? Bu işlem geri alınamaz."))
        {
            return;
        }
        try
        {
            await arabulucu.Send(new GecmisiTemizleKomutu(), kapanis.Token);
            gecmis = [];
            gorunum.GecmisiGoster(gecmis);
            gorunum.DurumGoster("Geçmiş temizlendi.", DurumTuru.Basari);
        }
        catch (GecmisHatasi hata)
        {
            GecmisHatasiniGoster(hata);
        }
    }

    public async Task DisaAktarAsync()
    {
        if (gecmis.Count == 0)
        {
            gorunum.DurumGoster("Dışa aktarılacak geçmiş yok.", DurumTuru.Bilgi);
            return;
        }
        string? yol = gorunum.KaydetmeYoluSor($"ceviri-gecmisi-{DateTime.Now:yyyyMMdd-HHmm}.json");
        if (yol is null)
        {
            return;   // kullanici vazgecti
        }
        try
        {
            await arabulucu.Send(new GecmisiDisaAktarKomutu(yol), kapanis.Token);
            gorunum.DurumGoster($"Geçmiş kaydedildi: {Path.GetFileName(yol)}", DurumTuru.Basari);
        }
        catch (DogrulamaHatasi hata)
        {
            gorunum.DurumGoster(string.Join(" ", hata.Mesajlar), DurumTuru.Uyari);
        }
        catch (GecmisHatasi hata)
        {
            GecmisHatasiniGoster(hata);
        }
    }

    public void Kapat()
    {
        if (!kapanis.IsCancellationRequested)
        {
            kapanis.Cancel();
        }
    }

    public void Dispose()
    {
        Kapat();
        kapanis.Dispose();
    }

    private void Goster(CeviriKaydiDto kayit)
    {
        gosterilen = kayit;
        gorunum.CeviriyiGoster(kayit.CeviriMetni, kayit.Alternatifler);
        gorunum.OkumaDurumunuGoster(okunabilir: true, okuyor: okumaIptali is not null);
    }

    private void OkumayiDurdur()
    {
        if (okumaIptali is { IsCancellationRequested: false } iptal)
        {
            iptal.Cancel();
        }
    }

    private void GecmisHatasiniGoster(GecmisHatasi hata)
    {
        log.LogWarning(hata, "Gecmis islemi yapilamadi");
        gorunum.DurumGoster(hata.Message, DurumTuru.Hata);
        gorunum.HataGoster("Geçmiş", hata.Message);
    }

    // "Çeviri geçmişe..." -> "çeviri geçmişe..." (cumlenin ortasina girerken)
    private static string KucukHarfle(string metin) =>
        metin.Length == 0 ? metin : char.ToLower(metin[0], new System.Globalization.CultureInfo("tr-TR")) + metin[1..];
}
