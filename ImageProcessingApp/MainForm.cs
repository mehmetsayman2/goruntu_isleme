using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using ImageProcessingApp.Weeks;
using System.Drawing.Imaging;

namespace ImageProcessingApp;

/// <summary>
/// Ana pencere: solda gelen (açılan) resim, sağda seçilen ödevin sonuçları.
/// Her hafta menüde ayrı bir başlık olarak yer alır.
/// </summary>
public class MainForm : Form, IAppHost
{
    // Yeni hafta eklemek için bu listeye bir satır eklemek yeterli.
    public static readonly IWeek[] Weeks =
    {
        new Week1(),
        new Week2Assignments(),
        new Week3Assignments(),
        new Week4Assignments(),
        new Week5Assignments(),
        new Week6Assignments(),
        new Week7Assignments(),
        new Week8Assignments(),
        new Week9Assignments(),
        new Week10Assignments(),
        new Week11Assignments(),
    };

    private readonly PixelView _inputView;
    private readonly FlowLayoutPanel _results;
    private readonly Label _description;
    private readonly ToolStripStatusLabel _status;
    private readonly ToolStripStatusLabel _pixelInfo;
    private readonly ToolStripComboBox _boxSize;

    private RgbImage _input;
    private string _inputName = "Örnek resim";
    private List<ImageResult> _lastResults = new();
    private Assignment _lastAssignment;

    public MainForm()
    {
        Text = "Görüntü İşleme Ödevleri";
        Width = 1400;
        Height = 900;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        // ---- Menü
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("Dosya");
        file.DropDownItems.Add(new ToolStripMenuItem("Resim Aç...", null, (_, _) => OpenImage(), Keys.Control | Keys.O));
        file.DropDownItems.Add("Örnek Resmi Kullan", null, (_, _) => SetInput(SampleImage.Create(), "Örnek resim"));
        file.DropDownItems.Add(new ToolStripMenuItem("Sonuçları Klasöre Kaydet...", null, (_, _) => SaveAllResults(), Keys.Control | Keys.S));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("Çıkış", null, (_, _) => Close());
        menu.Items.Add(file);

        foreach (var week in Weeks)
        {
            var weekMenu = new ToolStripMenuItem(week.Title);
            foreach (var a in week.Assignments)
            {
                var item = new ToolStripMenuItem(a.Name) { ToolTipText = a.Description };
                item.Click += (_, _) => RunAssignment(a);
                weekMenu.DropDownItems.Add(item);
            }
            menu.Items.Add(weekMenu);
        }

        var view = new ToolStripMenuItem("Görünüm");
        _boxSize = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _boxSize.Items.AddRange(new object[] { "Küçük kutular (200)", "Orta kutular (300)", "Büyük kutular (450)" });
        _boxSize.SelectedIndex = 1;
        _boxSize.SelectedIndexChanged += (_, _) => ShowResults(_lastResults);
        view.DropDownItems.Add(_boxSize);
        menu.Items.Add(view);

        MainMenuStrip = menu;

        // ---- Durum çubuğu
        var status = new StatusStrip();
        _status = new ToolStripStatusLabel("Hazır") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _pixelInfo = new ToolStripStatusLabel("");
        status.Items.Add(_status);
        status.Items.Add(_pixelInfo);

        // ---- Sol: gelen resim
        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 380, FixedPanel = FixedPanel.Panel1 };
        var inputTitle = new Label
        {
            Text = "Gelen Resim",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        };
        _inputView = new PixelView { Dock = DockStyle.Fill };
        _inputView.PixelHover += ShowPixel;
        var openButton = new Button { Text = "Resim Aç...", Dock = DockStyle.Bottom, Height = 34 };
        openButton.Click += (_, _) => OpenImage();
        split.Panel1.Controls.Add(_inputView);
        split.Panel1.Controls.Add(inputTitle);
        split.Panel1.Controls.Add(openButton);

        // ---- Sağ: sonuçlar
        _description = new Label
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 4, 8, 4),
            Font = new Font("Segoe UI", 9.5f),
            Text = "Menüden bir hafta ve ödev seçin. Sonuç resimlerine çift tıklayarak büyük açabilir ve kaydedebilirsiniz.",
        };
        _results = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(245, 245, 245),
            Padding = new Padding(6),
        };
        split.Panel2.Controls.Add(_results);
        split.Panel2.Controls.Add(_description);

        Controls.Add(split);
        Controls.Add(status);
        Controls.Add(menu);

        SetInput(SampleImage.Create(), "Örnek resim");
    }

    // ------------------------------------------------------------ IAppHost
    public RgbImage InputImage => _input;

    public int? AskNumber(string title, string label, int defaultValue, int min, int max)
    {
        using var dlg = new NumberInputDialog(title, label, defaultValue, min, max);
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Value : null;
    }

    // ------------------------------------------------------------ İşlemler
    private void OpenImage()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var bmp = new Bitmap(dlg.FileName);
            SetInput(RgbImage.FromBitmap(bmp), Path.GetFileName(dlg.FileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Resim açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetInput(RgbImage img, string name)
    {
        _input = img;
        _inputName = name;
        _inputView.Image = img.ToBitmap();
        _status.Text = $"Gelen resim: {name} ({img.Width}x{img.Height})";
    }

    private void RunAssignment(Assignment a)
    {
        if (a.OpenForm != null)
        {
            // Etkileşimli ödev: kendi penceresini açar
            try { a.OpenForm(this).Show(this); }
            catch (Exception ex) { MessageBox.Show(this, ex.ToString(), "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return;
        }
        Cursor = Cursors.WaitCursor;
        _status.Text = a.Name + " çalışıyor...";
        Application.DoEvents();
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var results = a.Run(this);
            if (results == null) { _status.Text = "İptal edildi"; return; }
            _lastAssignment = a;
            _description.Text = a.Name + "\n" + a.Description;
            ShowResults(results);
            _status.Text = $"{a.Name} tamamlandı ({results.Count} görüntü, {sw.ElapsedMilliseconds} ms) - Gelen resim: {_inputName}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.ToString(), "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _status.Text = "Hata oluştu";
        }
        finally { Cursor = Cursors.Default; }
    }

    private void ShowResults(List<ImageResult> results)
    {
        _lastResults = results;
        int box = _boxSize.SelectedIndex switch { 0 => 200, 2 => 450, _ => 300 };

        _results.SuspendLayout();
        foreach (Control c in _results.Controls) c.Dispose();
        _results.Controls.Clear();
        foreach (var r in results)
        {
            var card = new ResultCard(r, box);
            card.View.PixelHover += ShowPixel;
            card.View.DoubleClick += (_, _) => new ViewerForm(r).Show(this);
            _results.Controls.Add(card);
        }
        _results.ResumeLayout();
    }

    private void ShowPixel(Point p, Color c)
        => _pixelInfo.Text = $"x = {p.X}, y = {p.Y}   R = {c.R}, G = {c.G}, B = {c.B}";

    private void SaveAllResults()
    {
        if (_lastResults.Count == 0)
        {
            MessageBox.Show(this, "Kaydedilecek sonuç yok. Önce bir ödev çalıştırın.");
            return;
        }
        using var dlg = new FolderBrowserDialog { Description = "Sonuçların kaydedileceği klasör" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        string prefix = ImageFiles.SafeName(_lastAssignment?.Name.Split(' ')[0] + "_" + _lastAssignment?.Name.Split(' ')[1]);
        for (int i = 0; i < _lastResults.Count; i++)
        {
            string file = Path.Combine(dlg.SelectedPath, $"{prefix}_{i + 1:00}_{ImageFiles.SafeName(_lastResults[i].Title)}.png");
            _lastResults[i].Image.Save(file, ImageFormat.Png);
        }
        _status.Text = $"{_lastResults.Count} resim kaydedildi: {dlg.SelectedPath}";
    }
}
