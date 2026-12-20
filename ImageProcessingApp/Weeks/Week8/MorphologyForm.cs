using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using M = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week8;

/// <summary>
/// Hafta 8 - Ödev 3: Morfoloji aracı. Menüden şablon (9'luk kare / 5'lik artı) ve işlem
/// (genişlet / daralt / açma / kapama) seçilir. "Komşu" sayılacak renkler R, G, B aralıklarıyla belirlenir
/// (ör. 50 &lt; R &lt; 120, 0 &lt; G &lt; 200, 150 &lt; B &lt; 180). Gri tonlu modda işlem tüm resme (en büyük / en küçük değer) uygulanır.
/// </summary>
public class MorphologyForm : ToolForm
{
    private enum Op { Dilate, Erode, Open, Close }

    private readonly PixelView _orig = new();
    private readonly PixelView _maskView = new();
    private readonly PixelView _resultView = new();
    private readonly NumericUpDown _times = new() { Minimum = 1, Maximum = 20, Value = 1, Width = 45 };
    private readonly NumericUpDown[] _range = new NumericUpDown[6];
    private readonly ToolStripMenuItem _square = new("9'luk kare şablon (3x3)") { Checked = true };
    private readonly ToolStripMenuItem _plus = new("5'lik artı şablon");
    private readonly ToolStripMenuItem[] _ops;
    private readonly ToolStripMenuItem _rangeMode = new("Renk aralığı (ikili maske)") { Checked = true };
    private readonly ToolStripMenuItem _grayMode = new("Gri tonlu (tüm resim, tuz-biber için)");
    private readonly Label _state = new() { AutoSize = true, Margin = new Padding(8, 8, 0, 0), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
    private RgbImage _input;
    private RgbImage _output;

    public MorphologyForm(RgbImage input) : base("Hafta 8 - Ödev 3: Morfoloji (Genişletme / Daraltma)", input)
    {
        _ops = new[]
        {
            new ToolStripMenuItem("Genişlet (dilation)") { Tag = Op.Dilate, Checked = true },
            new ToolStripMenuItem("Daralt (erosion)") { Tag = Op.Erode },
            new ToolStripMenuItem("Açma (daralt + genişlet)") { Tag = Op.Open },
            new ToolStripMenuItem("Kapama (genişlet + daralt)") { Tag = Op.Close },
        };
        var menu = new MenuStrip();
        var mTemplate = new ToolStripMenuItem("Şablon");
        mTemplate.DropDownItems.AddRange(new ToolStripItem[] { _square, _plus });
        var mOp = new ToolStripMenuItem("İşlem");
        mOp.DropDownItems.AddRange(_ops);
        var mMode = new ToolStripMenuItem("Mod");
        mMode.DropDownItems.AddRange(new ToolStripItem[] { _rangeMode, _grayMode });
        var mTools = new ToolStripMenuItem("Araçlar");
        mTools.DropDownItems.Add("Tuz-biber gürültüsü ekle (%5)", null, (_, _) => { _input = Filters.SaltPepper(_input, 0.05); _orig.Image = _input.ToBitmap(); Apply(); });
        mTools.DropDownItems.Add("Sonucu girdi yap (işlemleri zincirle)", null, (_, _) => { if (_output != null) { _input = _output; _orig.Image = _input.ToBitmap(); Apply(); } });
        mTools.DropDownItems.Add("Orijinale dön", null, (_, _) => { _input = Source; _orig.Image = _input.ToBitmap(); Apply(); });
        menu.Items.AddRange(new ToolStripItem[] { mTemplate, mOp, mMode, mTools });

        Group(new[] { _square, _plus });
        Group(_ops);
        Group(new[] { _rangeMode, _grayMode });

        var row = Ui.Flow();
        row.Controls.Add(new Label { Text = "Tekrar:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row.Controls.Add(_times);
        string[] names = { "R", "G", "B" };
        int[] defaults = { 0, 120, 0, 120, 0, 120 };
        for (int i = 0; i < 6; i++)
        {
            _range[i] = new NumericUpDown { Minimum = -1, Maximum = 256, Value = defaults[i], Width = 50, Margin = new Padding(0, 5, 2, 0) };
            if (i % 2 == 0)
            {
                row.Controls.Add(_range[i]);
                row.Controls.Add(new Label { Text = $"< {names[i / 2]} <", AutoSize = true, Margin = new Padding(2, 8, 2, 0) });
            }
            else
            {
                row.Controls.Add(_range[i]);
                row.Controls.Add(new Label { Text = "   ", AutoSize = true });
            }
            _range[i].ValueChanged += (_, _) => Apply();
        }
        row.Controls.Add(Ui.Button("Örnek: 50<R<120, 0<G<200, 150<B<180", (_, _) => SetRange(50, 120, 0, 200, 150, 180), 260));
        row.Controls.Add(Ui.Button("Koyu pikseller", (_, _) => SetRange(-1, 90, -1, 90, -1, 90), 110));
        row.Controls.Add(_state);
        _times.ValueChanged += (_, _) => Apply();

        var t = Ui.Table("33%,34%,33%", "auto,auto,100%");
        t.Put(row, 0, 0, 3);
        t.Put(Ui.Caption("Girdi"), 0, 1);
        t.Put(Ui.Caption("Maske: beyaz = kalan, yeşil = eklenen, kırmızı = silinen"), 1, 1);
        t.Put(Ui.Caption("Sonuç"), 2, 1);
        t.Put(_orig, 0, 2);
        t.Put(_maskView, 1, 2);
        t.Put(_resultView, 2, 2);
        Body.Controls.Add(t);
        Controls.Add(menu);
        MainMenuStrip = menu;

        _orig.PixelHover += ShowPixelInfo;
        _resultView.PixelHover += ShowPixelInfo;
    }

    private void Group(ToolStripMenuItem[] items)
    {
        foreach (var it in items)
            it.Click += (_, _) =>
            {
                foreach (var o in items) o.Checked = o == it;
                Apply();
            };
    }

    private void SetRange(params int[] v)
    {
        for (int i = 0; i < 6; i++) _range[i].Value = v[i];
        Apply();
    }

    protected override void OnSourceChanged()
    {
        _input = Ops.LimitSize(Source, 700);
        _orig.Image = _input.ToBitmap();
        Apply();
    }

    private StructElem Elem => _plus.Checked ? StructElem.Plus5 : StructElem.Square9;
    private Op SelectedOp => (Op)_ops.First(o => o.Checked).Tag;

    private void Apply()
    {
        if (_input == null) return;
        Cursor = Cursors.WaitCursor;
        var e = Elem;
        int n = (int)_times.Value;
        string opName = _ops.First(o => o.Checked).Text;
        if (_grayMode.Checked)
        {
            var img = _input;
            for (int i = 0; i < n; i++)
                img = SelectedOp switch
                {
                    Op.Dilate => M.GrayMorph(img, e, true),
                    Op.Erode => M.GrayMorph(img, e, false),
                    Op.Open => M.GrayOpen(img, e),
                    _ => M.GrayClose(img, e),
                };
            _output = img;
            ShowMask(null, null);
            _state.Text = $"{M.Name(e)}, {opName} x{n} (gri tonlu)";
        }
        else
        {
            var before = M.ColorRangeMask(_input, (int)_range[0].Value, (int)_range[1].Value, (int)_range[2].Value,
                (int)_range[3].Value, (int)_range[4].Value, (int)_range[5].Value);
            var after = SelectedOp switch
            {
                Op.Dilate => M.Repeat(before, m => M.Dilate(m, e), n),
                Op.Erode => M.Repeat(before, m => M.Erode(m, e), n),
                Op.Open => M.Open(before, e, n),
                _ => M.Close(before, e, n),
            };
            _output = M.ApplyMaskChange(_input, before, after);
            ShowMask(before, after);
            int cb = before.Cast<bool>().Count(v => v), ca = after.Cast<bool>().Count(v => v);
            _state.Text = $"{M.Name(e)}, {opName} x{n}: aralıktaki piksel {cb} → {ca}";
        }
        ShowResult(_resultView, _output);
        Cursor = Cursors.Default;
    }

    private void ShowMask(bool[,] before, bool[,] after)
    {
        var old = _maskView.Image;
        if (before == null)
        {
            _maskView.Image = null;
        }
        else
        {
            int h = before.GetLength(0), w = before.GetLength(1);
            var img = new RgbImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (before[y, x] && after[y, x]) img.SetPixel(x, y, 255, 255, 255);
                    else if (after[y, x]) img.SetPixel(x, y, 0, 220, 0);
                    else if (before[y, x]) img.SetPixel(x, y, 230, 0, 0);
                }
            _maskView.Image = img.ToBitmap();
        }
        old?.Dispose();
    }
}
