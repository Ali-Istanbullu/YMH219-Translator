using System.ComponentModel;
using Translator.Application.Ceviriler;
using Translator.Application.Diller;
using Translator.Presentation;
using Translator.WinForms.Platform;
using WinFormsUygulamasi = System.Windows.Forms.Application;

namespace Translator.WinForms.Formlar;

// Tek pencere (pasif gorunum): sadece gosterir ve kullanicinin yaptigini olayla AnaSunucu'ya bildirir.
// Karar yok, try/catch yok: beklenen hatalari sunucu yakalar, burada sadece gosterilir.
//   Ust:   kaynak dil [⇄] hedef dil
//   Orta:  metin | ceviri | sozluk (alternatifler)
//   Alt:   gecmis (tiklayinca yuklenir), temizle, disa aktar
//   En alt: durum cubugu
internal sealed class AnaForm : Form, IAnaGorunum
{
    private static readonly Font MetinYazisi = new("Segoe UI", 11f);

    private readonly ComboBox kaynakDil = DilKutusu();
    private readonly ComboBox hedefDil = DilKutusu();
    private readonly Button degistir = new() { Text = "⇄", Width = 44, Height = 30, Font = new Font("Segoe UI", 12f) };

    private readonly TextBox kaynakMetin = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
        Font = MetinYazisi,
    };
    private readonly Label sayac = new() { AutoSize = true, Margin = new Padding(3, 9, 12, 3), ForeColor = Color.DimGray };
    private readonly Button cevir = Dugme("Çevir (Ctrl+Enter)", 150);

    private readonly TextBox ceviri = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true,
        BackColor = SystemColors.Window, Font = MetinYazisi,
    };
    private readonly Button sesliOku = Dugme("🔊 Sesli oku", 120);

    private readonly ListView alternatifler = Liste(("Çeviri", 170), ("Benzerlik", 75));
    private readonly ListView gecmis = Liste(("Zaman", 120), ("Diller", 150), ("Metin", 320), ("Çeviri", 320));
    private readonly Button gecmisiTemizle = Dugme("Geçmişi temizle", 120);
    private readonly Button disaAktar = Dugme("Dışa aktar (.json)...", 150);

    private readonly ToolStripStatusLabel durum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolTip ipucu = new();

    // Gecmis listesi doldurulurken secim olayi "kullanici tikladi" sayilmasin.
    private bool gecmisDolduruluyor;

    public event EventHandler? Yuklendi;
    public event EventHandler? MetinDegisti;
    public event EventHandler? CevirIstendi;
    public event EventHandler? DilleriDegistirIstendi;
    public event EventHandler? SesliOkuIstendi;
    public event EventHandler<Guid>? GecmisSecildi;
    public event EventHandler? GecmisiTemizleIstendi;
    public event EventHandler? DisaAktarIstendi;
    public event EventHandler? Kapaniyor;

    public AnaForm()
    {
        Text = "Translator — Çok Dilli Sözlük ve Çeviri";
        Font = new Font("Segoe UI", 9.75f);
        Icon = Icon.ExtractAssociatedIcon(WinFormsUygulamasi.ExecutablePath) ?? Icon;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        EkranaSigdir();

        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8, 6, 8, 4) };
        ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        ana.Controls.Add(DilCubugu(), 0, 0);
        ana.Controls.Add(CeviriBolumu(), 0, 1);
        ana.Controls.Add(GecmisBolumu(), 0, 2);
        Controls.Add(ana);

        var durumCubugu = new StatusStrip { SizingGrip = true };
        durumCubugu.Items.Add(durum);
        Controls.Add(durumCubugu);

        // Sozluk: "Benzerlik" sabit, "Ceviri" kalan genisligi doldurur (yatay kaydirma cubugu cikmaz).
        alternatifler.ClientSizeChanged += (_, _) =>
            alternatifler.Columns[0].Width = Math.Max(80, alternatifler.ClientSize.Width - alternatifler.Columns[1].Width);

        ipucu.SetToolTip(degistir, "Dilleri değiştir (çeviri, yeni metin olur)");
        ipucu.SetToolTip(gecmis, "Bir satıra tıklayınca o çeviri yeniden yüklenir");

        // Kullanici bir sey yapti -> olay (ne yapilacagina sunucu karar verir)
        Load += (_, _) => Yuklendi?.Invoke(this, EventArgs.Empty);
        kaynakMetin.TextChanged += (_, _) => MetinDegisti?.Invoke(this, EventArgs.Empty);
        cevir.Click += (_, _) => CevirIstendi?.Invoke(this, EventArgs.Empty);
        degistir.Click += (_, _) => DilleriDegistirIstendi?.Invoke(this, EventArgs.Empty);
        sesliOku.Click += (_, _) => SesliOkuIstendi?.Invoke(this, EventArgs.Empty);
        gecmisiTemizle.Click += (_, _) => GecmisiTemizleIstendi?.Invoke(this, EventArgs.Empty);
        disaAktar.Click += (_, _) => DisaAktarIstendi?.Invoke(this, EventArgs.Empty);
        gecmis.ItemSelectionChanged += (_, e) =>
        {
            if (e.IsSelected && !gecmisDolduruluyor && e.Item?.Tag is Guid id)
            {
                GecmisSecildi?.Invoke(this, id);
            }
        };
        KeyDown += (_, e) =>
        {
            if (e is { Control: true, KeyCode: Keys.Enter })
            {
                e.SuppressKeyPress = true;
                CevirIstendi?.Invoke(this, EventArgs.Empty);
            }
        };
        FormClosing += (_, _) => Kapaniyor?.Invoke(this, EventArgs.Empty);
    }

    // ============================ IAnaGorunum ============================

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string KaynakMetin
    {
        get => kaynakMetin.Text;
        set => kaynakMetin.Text = value;
    }

    public string? KaynakDilKodu => (kaynakDil.SelectedItem as DilDto)?.Kod;
    public string? HedefDilKodu => (hedefDil.SelectedItem as DilDto)?.Kod;

    public void DilleriGoster(IReadOnlyList<DilDto> diller)
    {
        foreach (ComboBox kutu in new[] { kaynakDil, hedefDil })
        {
            kutu.Items.Clear();
            kutu.Items.AddRange(diller.Cast<object>().ToArray());
        }
    }

    public void DilleriSec(string kaynakDilKodu, string hedefDilKodu)
    {
        Sec(kaynakDil, kaynakDilKodu);
        Sec(hedefDil, hedefDilKodu);
    }

    public void CeviriyiGoster(string ceviriMetni, IReadOnlyList<AlternatifDto> liste)
    {
        ceviri.Text = ceviriMetni;
        alternatifler.BeginUpdate();
        alternatifler.Items.Clear();
        foreach (AlternatifDto alternatif in liste)
        {
            alternatifler.Items.Add(new ListViewItem([alternatif.Metin, $"%{alternatif.Benzerlik}"]));
        }
        alternatifler.EndUpdate();
    }

    public void GecmisiGoster(IReadOnlyList<CeviriKaydiDto> kayitlar)
    {
        gecmisDolduruluyor = true;
        gecmis.BeginUpdate();
        gecmis.Items.Clear();
        foreach (CeviriKaydiDto kayit in kayitlar)
        {
            gecmis.Items.Add(new ListViewItem(
            [
                kayit.Zaman.LocalDateTime.ToString("dd.MM.yyyy HH:mm"),
                $"{kayit.KaynakDilAdi} → {kayit.HedefDilAdi}",
                TekSatir(kayit.Metin),
                TekSatir(kayit.CeviriMetni),
            ]) { Tag = kayit.Id });
        }
        gecmis.EndUpdate();
        gecmisDolduruluyor = false;
    }

    public void SayaciGoster(int bayt, int azamiBayt)
    {
        sayac.Text = $"{bayt} / {azamiBayt} bayt";
        sayac.ForeColor = bayt > azamiBayt ? Color.Firebrick : Color.DimGray;
    }

    public void CeviriyorGoster(bool ceviriyor)
    {
        cevir.Enabled = !ceviriyor;
        cevir.Text = ceviriyor ? "Çevriliyor..." : "Çevir (Ctrl+Enter)";
    }

    public void OkumaDurumunuGoster(bool okunabilir, bool okuyor)
    {
        sesliOku.Enabled = okunabilir || okuyor;
        sesliOku.Text = okuyor ? "■ Durdur" : "🔊 Sesli oku";
    }

    public void DurumGoster(string mesaj, DurumTuru tur)
    {
        durum.Text = mesaj;
        durum.ForeColor = tur switch
        {
            DurumTuru.Basari => Color.SeaGreen,
            DurumTuru.Uyari => Color.DarkOrange,
            DurumTuru.Hata => Color.Firebrick,
            _ => SystemColors.ControlText,
        };
    }

    public void HataGoster(string baslik, string mesaj) =>
        MessageBox.Show(this, mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public bool OnayIste(string soru) =>
        MessageBox.Show(this, soru, GenelHataYakalayici.Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public string? KaydetmeYoluSor(string onerilenAd)
    {
        using var pencere = new SaveFileDialog
        {
            Title = "Geçmişi dışa aktar",
            Filter = "JSON dosyası (*.json)|*.json",
            DefaultExt = "json",
            FileName = onerilenAd,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        return pencere.ShowDialog(this) == DialogResult.OK ? pencere.FileName : null;
    }

    // ============================ Yerlesim ============================

    private Control DilCubugu()
    {
        var cubuk = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        cubuk.Controls.AddRange([Etiket("Kaynak dil:"), kaynakDil, degistir, Etiket("Hedef dil:"), hedefDil]);
        return cubuk;
    }

    private Control CeviriBolumu()
    {
        var uc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Margin = Padding.Empty };
        uc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        uc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        uc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        uc.Controls.Add(Grup("Metin", kaynakMetin, sayac, cevir), 0, 0);
        uc.Controls.Add(Grup("Çeviri", ceviri, sesliOku), 1, 0);
        uc.Controls.Add(Grup("Sözlük / alternatif çeviriler", alternatifler), 2, 0);
        return uc;
    }

    private Control GecmisBolumu() =>
        Grup("Geçmiş (tıklayınca yüklenir)", gecmis, gecmisiTemizle, disaAktar);

    // Ustte doldurulan icerik, altta sagdan sola dugmeler.
    private static GroupBox Grup(string baslik, Control icerik, params Control[] altSatir)
    {
        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.Controls.Add(icerik, 0, 0);
        if (altSatir.Length > 0)
        {
            var dugmeler = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
            };
            dugmeler.Controls.AddRange(altSatir.Reverse().ToArray());
            tablo.Controls.Add(dugmeler, 0, 1);
        }
        var grup = new GroupBox { Text = baslik, Dock = DockStyle.Fill, Padding = new Padding(6) };
        grup.Controls.Add(tablo);
        return grup;
    }

    // Ali'nin ekrani 1280x720: pencere calisma alanina sigar (kapat dugmesi her zaman gorunur).
    private void EkranaSigdir()
    {
        Rectangle alan = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min(1100, alan.Width - 20), Math.Min(650, alan.Height - 20));
        MinimumSize = new Size(Math.Min(860, alan.Width), Math.Min(520, alan.Height));
    }

    private static void Sec(ComboBox kutu, string kod) =>
        kutu.SelectedItem = kutu.Items.OfType<DilDto>().FirstOrDefault(d => d.Kod == kod);

    private static string TekSatir(string metin) => metin.ReplaceLineEndings(" ");

    private static ComboBox DilKutusu() =>
        new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Margin = new Padding(3, 5, 3, 3) };

    private static Button Dugme(string yazi, int genislik) =>
        new() { Text = yazi, Width = genislik, Height = 30, Margin = new Padding(4, 3, 0, 3) };

    private static Label Etiket(string yazi) => new() { Text = yazi, AutoSize = true, Margin = new Padding(8, 9, 3, 3) };

    private static ListView Liste(params (string Baslik, int Genislik)[] sutunlar)
    {
        var liste = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false,
            HeaderStyle = ColumnHeaderStyle.Nonclickable, HideSelection = false,
        };
        foreach ((string baslik, int genislik) in sutunlar)
        {
            liste.Columns.Add(baslik, genislik);
        }
        return liste;
    }
}
