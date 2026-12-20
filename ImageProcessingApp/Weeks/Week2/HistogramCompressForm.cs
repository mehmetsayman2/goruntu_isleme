using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 3: Histogram ile resim sıkıştırma.
///  a) Tek sürgü: 0..255 → 0..üst. (Üst = 180 ise eski 255 yeni 180 olur.)
///  b) Çift sürgü: 0..255 → alt..üst.
///  c) Yeni resimde fare ile tıklanan noktanın X, Y ve R, G, B değerleri.
/// </summary>
public class HistogramCompressForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new();
    private readonly HistogramView _histOriginal = new() { BarColor = Color.SlateBlue };
    private readonly HistogramView _histResult = new() { BarColor = Color.SlateBlue };
    private readonly SliderRow _hi = new("Üst sınır", 0, 255, 255);
    private readonly SliderRow _lo = new("Alt sınır", 0, 255, 0);
    private readonly CheckBox _dual = new() { Text = "Çift sürgü (b)", AutoSize = true, Margin = new Padding(6, 8, 12, 0) };
    private readonly TextBox _tx, _ty, _tr, _tg, _tb;
    private readonly Label _live = new() { AutoSize = true, Margin = new Padding(12, 9, 0, 0), ForeColor = Color.DimGray };
    private RgbImage _gray, _current;

    public HistogramCompressForm(RgbImage input) : base("Hafta 2 - Ödev 3: Histogram ile Resim Sıkıştırma", input)
    {
        var t = Ui.Table("50%,50%", "auto,55%,auto,45%,auto,auto,auto");
        t.Put(Ui.Caption("Orijinal Resim"), 0, 0);
        t.Put(Ui.Caption("Yeni Resim (tıklayın)"), 1, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        t.Put(Ui.Caption("Orijinal Histogram"), 0, 2);
        t.Put(Ui.Caption("Yeni Histogram"), 1, 2);
        t.Put(_histOriginal, 0, 3);
        t.Put(_histResult, 1, 3);
        t.Put(_hi, 1, 4);
        t.Put(_lo, 1, 5);

        var flow = Ui.Flow();
        flow.Controls.Add(_dual);
        _tx = Ui.LabeledBox(flow, "X:", 50, true);
        _ty = Ui.LabeledBox(flow, "Y:", 50, true);
        _tr = Ui.LabeledBox(flow, "R:", 40, true);
        _tg = Ui.LabeledBox(flow, "G:", 40, true);
        _tb = Ui.LabeledBox(flow, "B:", 40, true);
        flow.Controls.Add(_live);
        t.Put(flow, 0, 6, 2);
        Body.Controls.Add(t);

        _lo.Enabled = false;
        _dual.CheckedChanged += (_, _) =>
        {
            _lo.Enabled = _dual.Checked;
            if (!_dual.Checked) _lo.Value = 0;
            UpdateResult();
        };
        _hi.ValueChanged += (_, _) => UpdateResult();
        _lo.ValueChanged += (_, _) => UpdateResult();

        _original.PixelHover += ShowPixelInfo;
        // c) MouseMove: anlık değer, MouseDown: TextBox'lara yaz
        _result.PixelHover += (p, c) => _live.Text = $"Fare: ({p.X}, {p.Y})  R={c.R} G={c.G} B={c.B}";
        _result.PixelClick += (p, _) =>
        {
            _tx.Text = p.X.ToString();
            _ty.Text = p.Y.ToString();
            _tr.Text = _current.R[p.Y, p.X].ToString();
            _tg.Text = _current.G[p.Y, p.X].ToString();
            _tb.Text = _current.B[p.Y, p.X].ToString();
        };
    }

    protected override void OnSourceChanged()
    {
        _gray = Ops.ToGray(Source);
        _original.Image = _gray.ToBitmap();
        _histOriginal.SetHistogram(Ops.Histogram(_gray.R));
        UpdateResult();
    }

    private void UpdateResult()
    {
        int lo = _dual.Checked ? _lo.Value : 0;
        int hi = _hi.Value;
        _current = Ops.ApplyLut(_gray, Week2Algorithms.CompressLut(lo, hi));
        ShowResult(_result, _current);
        _histResult.SetHistogram(Ops.Histogram(_current.R));   // histogram yenilenir
        _histResult.SetMarkers((lo, Color.Red), (hi, Color.Red));
    }
}
