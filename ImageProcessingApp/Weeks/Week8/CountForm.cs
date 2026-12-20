using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using M = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week8;

public enum CountMode { Nuts, Coins }

/// <summary>
/// Hafta 8 - Ödev 1 (ceviz / fındık) ve Ödev 4 (para) sayma penceresi.
/// Adımlar: zemin rengi (kenarlardan) → uzaklık eşiği (Otsu veya sürgü) → delik doldurma → açma (gölge / toz silme)
/// → bölge etiketleme → alan (ceviz / fındık) veya çap oranı (para) ile sınıflama.
/// </summary>
public class CountForm : ToolForm
{
    private readonly CountMode _mode;
    private readonly PixelView _left = new();
    private readonly PixelView _right = new() { Cursor = Cursors.Hand };
    private readonly ComboBox _view = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly CheckBox _autoTol = new() { Text = "Otomatik eşik (Otsu)", AutoSize = true, Checked = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly CheckBox _autoSplit = new() { Text = "Otomatik sınır (2-ortalama)", AutoSize = true, Checked = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly ComboBox _reference = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly SliderRow _tol = new("Zemin eşiği", 5, 250, 60, 120);
    private readonly SliderRow _minArea = new("En küçük alan", 0, 3000, 100, 120);
    private readonly SliderRow _open = new("Açma adımı", 0, 6, 2, 120);
    private readonly SliderRow _split = new("Ceviz alanı >", 0, 20000, 2500, 120);
    private readonly Label _summary = new() { AutoSize = true, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.DarkRed, Margin = new Padding(6, 6, 0, 0) };
    private int _sample;
    private bool _busy;
    private bool _flipFaces;
    private double _manualPxPerMm = -1;
    private M.CountResult _result;
    private double _pxPerMm;
    private string _annotation = "";

    public CountForm(CountMode mode, RgbImage input)
        : base(mode == CountMode.Nuts ? "Hafta 8 - Ödev 1: Ceviz / Fındık Sayma" : "Hafta 8 - Ödev 4: Para Sayma ve Yazı / Tura", input)
    {
        _mode = mode;
        _view.Items.AddRange(new object[] { "Sonuç (işaretli)", "Maske (siyah-beyaz)", "Renklendirilmiş bölgeler", "Zemin rengine uzaklık" });
        _view.SelectedIndex = 0;
        _view.SelectedIndexChanged += (_, _) => ShowView();

        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("Örnek resim (1-5)", (_, _) => NextSample(), 140));
        row1.Controls.Add(new Label { Text = "Gösterim:", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        row1.Controls.Add(_view);
        row1.Controls.Add(_autoTol);
        if (mode == CountMode.Nuts) row1.Controls.Add(_autoSplit);
        else
        {
            _reference.Items.AddRange(new object[] { "Ölçek: otomatik (çap oranları)", "Tıklanan para = 25 kr", "Tıklanan para = 50 kr", "Tıklanan para = 1 TL" });
            _reference.SelectedIndex = 0;
            _reference.SelectedIndexChanged += (_, _) => { if (_reference.SelectedIndex == 0) { _manualPxPerMm = -1; Recompute(); } };
            row1.Controls.Add(_reference);
            row1.Controls.Add(Ui.Button("Yazı / Tura etiketlerini değiştir", (_, _) => { _flipFaces = !_flipFaces; Recompute(); }, 210));
        }

        var sliders = Ui.Table("50%,50%", "auto,auto");
        sliders.Put(_tol, 0, 0);
        sliders.Put(_minArea, 1, 0);
        sliders.Put(_open, 0, 1);
        if (mode == CountMode.Nuts) sliders.Put(_split, 1, 1);
        sliders.AutoSize = true;

        var t = Ui.Table("50%,50%", "auto,auto,auto,auto,100%");
        t.Put(row1, 0, 0, 2);
        t.Put(sliders, 0, 1, 2);
        t.Put(_summary, 0, 2, 2);
        t.Put(Ui.Caption("Orijinal"), 0, 3);
        t.Put(Ui.Caption(mode == CountMode.Coins ? "Sonuç (ölçek için paraya tıklayabilirsiniz)" : "Sonuç"), 1, 3);
        t.Put(_left, 0, 4);
        t.Put(_right, 1, 4);
        Body.Controls.Add(t);

        _left.PixelHover += ShowPixelInfo;
        _right.PixelClick += OnResultClick;
        foreach (var s in new[] { _minArea, _open }) s.ValueChanged += (_, _) => { if (!_busy) Recompute(); };
        _tol.ValueChanged += (_, _) => { if (!_busy) { _busy = true; _autoTol.Checked = false; _busy = false; Recompute(); } };
        _split.ValueChanged += (_, _) => { if (!_busy) { _busy = true; _autoSplit.Checked = false; _busy = false; Recompute(); } };
        _autoTol.CheckedChanged += (_, _) => { if (!_busy) Recompute(); };
        _autoSplit.CheckedChanged += (_, _) => { if (!_busy) Recompute(); };
    }

    private RgbImage _work;

    protected override void OnSourceChanged()
    {
        _work = Source;
        _manualPxPerMm = -1;
        if (_reference.Items.Count > 0) _reference.SelectedIndex = 0;
        _left.Image = _work.ToBitmap();
        _busy = true;
        // En küçük alan resim boyutuna göre başlar (toz ve küçük gölgeler silinsin)
        _minArea.Value = Math.Max(20, _work.Width * _work.Height / (_mode == CountMode.Nuts ? 4000 : 3000));
        _autoTol.Checked = true;
        _autoSplit.Checked = true;
        _busy = false;
        Recompute();
    }

    private void NextSample()
    {
        _sample = _sample % 5 + 1;
        _work = _mode == CountMode.Nuts ? Week8Samples.Nuts(_sample) : Week8Samples.Coins(_sample, out _);
        _left.Image = _work.ToBitmap();
        _manualPxPerMm = -1;
        if (_reference.Items.Count > 0) _reference.SelectedIndex = 0;
        _busy = true;
        _minArea.Value = Math.Max(20, _work.Width * _work.Height / (_mode == CountMode.Nuts ? 4000 : 3000));
        _autoTol.Checked = true;
        _autoSplit.Checked = true;
        _busy = false;
        Recompute();
        Info.Text = $"Örnek resim {_sample} (yapay). Kendi fotoğrafınız için 'Resim Aç'.";
    }

    private void Recompute()
    {
        if (_work == null) return;
        Cursor = Cursors.WaitCursor;
        int tol = _autoTol.Checked ? -1 : _tol.Value;
        if (_mode == CountMode.Nuts)
        {
            _result = M.CountNuts(_work, tol, _minArea.Value, _autoSplit.Checked ? -1 : _split.Value, _open.Value);
            int c = _result.Blobs.Count(b => b.Class == "Ceviz");
            _annotation = $"Ceviz: {c}   Fındık: {_result.Blobs.Count - c}";
            _summary.Text = $"{_annotation}    (toplam {_result.Blobs.Count} nesne, sınır alan {_result.Split:0} piksel)";
            _busy = true;
            if (_autoSplit.Checked && _result.Blobs.Count > 0)
            {
                int max = Math.Max(_split.Maximum, _result.Blobs.Max(b => b.Area));
                _split.Value = (int)Math.Min(max, _result.Split);
            }
            _busy = false;
        }
        else
        {
            var (r, ppm, total) = M.CountCoins(_work, tol, _minArea.Value, _manualPxPerMm, _open.Value);
            M.HeadsTails(_work, r);
            if (_flipFaces) foreach (var b in r.Blobs) b.Group = 1 - b.Group;
            _result = r;
            _pxPerMm = ppm;
            _annotation = Week8Assignments.CoinSummary(r.Blobs, total);
            _summary.Text = _annotation + $"   [ölçek {ppm:0.00} piksel/mm]";
        }
        _busy = true;
        if (_autoTol.Checked) _tol.Value = _result.Tolerance;
        _busy = false;
        Cursor = Cursors.Default;
        ShowView();
    }

    private void ShowView()
    {
        if (_result == null) return;
        switch (_view.SelectedIndex)
        {
            case 1: ShowResult(_right, M.MaskImage(_result.Mask)); break;
            case 2: ShowResult(_right, M.ColorLabels(_result.Labels, _result.Blobs.Count)); break;
            case 3:
                ShowResult(_right, Week7Algorithms.ToImage(ToDouble(M.DistanceFrom(_work, _result.Background))));
                break;
            default:
                var bmp = _mode == CountMode.Nuts
                    ? Week8Assignments.Annotate(_work, _result.Blobs, Week8Assignments.NutColor, b => $"{b.Class} ({b.Area})", _annotation)
                    : Week8Assignments.Annotate(_work, _result.Blobs, Week8Assignments.CoinColor, b => $"{b.Class} {M.FaceName(b.Group)}", _annotation);
                var old = _right.Image;
                ResultBitmap = bmp;
                _right.Image = bmp;
                old?.Dispose();
                break;
        }
    }

    private static double[,] ToDouble(int[,] a)
    {
        var d = new double[a.GetLength(0), a.GetLength(1)];
        for (int y = 0; y < a.GetLength(0); y++) for (int x = 0; x < a.GetLength(1); x++) d[y, x] = a[y, x];
        return d;
    }

    /// <summary>Para modunda: tıklanan paranın türü seçiliyse ölçek o paraya göre belirlenir.</summary>
    private void OnResultClick(Point p, MouseButtons button)
    {
        if (_mode != CountMode.Coins || _result == null || _reference.SelectedIndex == 0) return;
        int id = _result.Labels[p.Y, p.X];
        var blob = _result.Blobs.FirstOrDefault(b => b.Id == id);
        if (blob == null) { Info.Text = "Bir paranın üzerine tıklayın."; return; }
        var coin = M.Coins[_reference.SelectedIndex - 1];
        _manualPxPerMm = blob.Diameter / coin.Diameter;
        Info.Text = $"{blob.Id} numaralı para {coin.Name} kabul edildi: çap {blob.Diameter} piksel → ölçek {_manualPxPerMm:0.00} piksel/mm.";
        Recompute();
    }
}
