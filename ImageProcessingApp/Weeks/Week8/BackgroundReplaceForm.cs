using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using M = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week8;

/// <summary>
/// Hafta 8 - Ödev 2: Düz duvar önündeki kişiyi arka plandan ayırıp manzaranın önüne yerleştirme.
/// Arka plan renkleri resmin kenarlarından otomatik alınır; sol tık ile duvardan ek örnek eklenebilir, sağ tık sıfırlar.
/// Maske: renk uzaklığı eşiği → kapama / açma → küçük parçaları silme → delik doldurma → kenar yumuşatma.
/// </summary>
public class BackgroundReplaceForm : ToolForm
{
    private readonly PixelView _left = new() { Cursor = Cursors.Cross };
    private readonly PixelView _right = new();
    private readonly ComboBox _view = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly SliderRow _tol = new("Renk toleransı", 5, 160, 40, 110);
    private readonly SliderRow _feather = new("Kenar yumuşatma", 0, 10, 2, 110);
    private RgbImage _person;
    private RgbImage _landscape = Week8Samples.Landscape();
    private readonly List<(byte R, byte G, byte B)> _clicked = new();
    private bool[,] _mask;

    public BackgroundReplaceForm(RgbImage input) : base("Hafta 8 - Ödev 2: Arka Planı Değiştirme", input)
    {
        _view.Items.AddRange(new object[] { "Birleştirilmiş resim", "Kişi maskesi", "Sadece kişi (arka plan siyah)", "Manzara" });
        _view.SelectedIndex = 0;
        _view.SelectedIndexChanged += (_, _) => ShowView();

        var row = Ui.Flow();
        row.Controls.Add(Ui.Button("Manzara Aç...", (_, _) => OpenLandscape(), 120));
        row.Controls.Add(Ui.Button("Örnek kişi resmi", (_, _) => { _person = Week8Samples.Person(); _clicked.Clear(); _left.Image = _person.ToBitmap(); Recompute(); }, 130));
        row.Controls.Add(Ui.Button("Örnek manzara", (_, _) => { _landscape = Week8Samples.Landscape(); ShowView(); }, 120));
        row.Controls.Add(Ui.Button("Örnekleri sıfırla", (_, _) => { _clicked.Clear(); Recompute(); }, 120));
        row.Controls.Add(new Label { Text = "Gösterim:", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        row.Controls.Add(_view);

        var sliders = Ui.Table("50%,50%", "auto");
        sliders.Put(_tol, 0, 0);
        sliders.Put(_feather, 1, 0);
        sliders.AutoSize = true;

        var t = Ui.Table("50%,50%", "auto,auto,auto,100%");
        t.Put(row, 0, 0, 2);
        t.Put(sliders, 0, 1, 2);
        t.Put(Ui.Caption("Kişi resmi: duvara sol tık = arka plan örneği ekle, sağ tık = otomatiğe dön"), 0, 2);
        t.Put(Ui.Caption("Sonuç"), 1, 2);
        t.Put(_left, 0, 3);
        t.Put(_right, 1, 3);
        Body.Controls.Add(t);

        _left.PixelHover += ShowPixelInfo;
        _left.PixelClick += (p, b) =>
        {
            if (b == MouseButtons.Right) _clicked.Clear();
            else _clicked.Add((_person.R[p.Y, p.X], _person.G[p.Y, p.X], _person.B[p.Y, p.X]));
            Recompute();
        };
        _tol.ValueChanged += (_, _) => Recompute();
        _feather.ValueChanged += (_, _) => ShowView();
    }

    protected override void OnSourceChanged()
    {
        _person = Source;
        _clicked.Clear();
        _left.Image = _person.ToBitmap();
        Recompute();
    }

    private void OpenLandscape()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter, Title = "Manzara resmi seçin" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var bmp = new Bitmap(dlg.FileName);
            _landscape = Ops.LimitSize(RgbImage.FromBitmap(bmp), 1600);
            ShowView();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Resim açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Recompute()
    {
        if (_person == null) return;
        Cursor = Cursors.WaitCursor;
        // Kenar örnekleri her zaman kullanılır; tıklanan duvar renkleri bunlara eklenir
        var samples = M.BorderSamples(_person);
        samples.AddRange(_clicked);
        _mask = M.ForegroundMask(_person, samples, _tol.Value);
        Info.Text = $"Arka plan örneği: {samples.Count} renk ({_clicked.Count} tanesi tıklanarak). Kişi pikselleri: {_mask.Cast<bool>().Count(v => v)}";
        Cursor = Cursors.Default;
        ShowView();
    }

    private void ShowView()
    {
        if (_mask == null) return;
        switch (_view.SelectedIndex)
        {
            case 1: ShowResult(_right, M.MaskImage(_mask)); break;
            case 2:
                var only = _person.Clone();
                for (int y = 0; y < only.Height; y++) for (int x = 0; x < only.Width; x++) if (!_mask[y, x]) only.SetPixel(x, y, 0, 0, 0);
                ShowResult(_right, only);
                break;
            case 3: ShowResult(_right, _landscape); break;
            default: ShowResult(_right, M.Composite(_person, M.Feather(_mask, _feather.Value), _landscape)); break;
        }
    }
}
