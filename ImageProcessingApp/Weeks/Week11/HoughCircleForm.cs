using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using H = ImageProcessingApp.Weeks.Week11Algorithms;

namespace ImageProcessingApp.Weeks.Week11;

/// <summary>
/// Hafta 11: Hough daire tespiti (notlardaki adımlar): gri → Gauss → Canny → A[a, b, r] = 0 →
/// her kenar pikseli olası merkezleri oylar → eşik üstündeki tepeler daire olarak çizilir.
/// Akümülatörün seçilen yarıçap dilimi (a, b düzlemi) gösterilir.
/// </summary>
public class HoughCircleForm : ToolForm
{
    private readonly PixelView _edgeView = new(), _accView = new(), _res = new();
    private readonly SliderRow _rMin = new("En küçük r", 3, 200, 20, 80) { Width = 260, Dock = DockStyle.None };
    private readonly SliderRow _rMax = new("En büyük r", 3, 250, 70, 80) { Width = 260, Dock = DockStyle.None };
    private readonly SliderRow _thr = new("Eşik (% çevre)", 10, 100, 45, 100) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _max = new("En çok daire", 1, 60, 20, 90) { Width = 280, Dock = DockStyle.None };
    private readonly SliderRow _showR = new("Gösterilen r", 3, 250, 40, 90) { Width = 290, Dock = DockStyle.None };
    private readonly StudioCheckBox _grad = new() { Text = "Gradyan yönü ile oyla (hızlı)", AutoSize = true, Checked = true, Margin = new Padding(10, 8, 0, 0) };
    private readonly Label _accCaption = Ui.Caption("Akümülatör dilimi");
    private readonly StudioList _list = new() { Dock = DockStyle.Fill, Font = Theme.Mono(9f) };

    private RgbImage _img;
    private bool _loaded;
    private bool[,] _edgeMap;
    private int[][,] _acc;
    private int _accRMin;
    private List<(int A, int B, int R)> _truth;

    public HoughCircleForm(RgbImage input) : base("Hafta 11: Hough Dönüşümü ile Daire Tespiti", input)
    {
        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("Örnek: daireler (kesik, örtüşen)", (_, _) => { _img = Week11Samples.Circles(new Random().Next(1000), out var t); _truth = t; SetRange(20, 70); }, 220));
        row1.Controls.Add(Ui.Button("Örnek: madeni paralar (Hafta 8)", (_, _) => { _img = Week8Samples.Coins(new Random().Next(1000), out _); _truth = null; SetRange(25, 60); }, 220));
        row1.Controls.Add(_grad);
        row1.Controls.Add(Ui.Button("Hesapla", (_, _) => Recompute(), 90));
        var row2 = Ui.Flow();
        row2.Controls.AddRange(new Control[] { _rMin, _rMax, _thr, _max, _showR });

        var t = Ui.Table("30%,30%,40%", "auto,auto,auto,78%,22%");
        t.Put(row1, 0, 0, 3);
        t.Put(row2, 0, 1, 3);
        t.Put(Ui.Caption("Kenarlar (Canny)"), 0, 2);
        t.Put(_accCaption, 1, 2);
        t.Put(Ui.Caption("Bulunan daireler (yeşil), merkez (kırmızı)"), 2, 2);
        t.Put(_edgeView, 0, 3);
        t.Put(_accView, 1, 3);
        t.Put(_res, 2, 3);
        t.Put(_list, 0, 4, 3);
        Body.Controls.Add(t);

        // Yarıçap aralığı ve oylama yöntemi akümülatörü değiştirir; eşik ve sayı sadece tepe seçimini
        _rMin.ValueChanged += (_, _) => Recompute();
        _rMax.ValueChanged += (_, _) => Recompute();
        _grad.CheckedChanged += (_, _) => Recompute();
        _thr.ValueChanged += (_, _) => ShowPeaks();
        _max.ValueChanged += (_, _) => ShowPeaks();
        _showR.ValueChanged += (_, _) => ShowSlice();
        _accView.PixelHover += AccHover;
        _res.PixelHover += ShowPixelInfo;
    }

    private bool _suspend;

    private void SetRange(int lo, int hi)
    {
        _suspend = true;
        _rMin.Value = lo; _rMax.Value = hi;
        _suspend = false;
        Recompute();
    }

    protected override void OnSourceChanged()
    {
        if (_img == null || _loaded) { _img = Source; _truth = null; }
        _loaded = true;
        Recompute();
    }

    private void Recompute()
    {
        if (_img == null || _suspend) return;
        int lo = Math.Min(_rMin.Value, _rMax.Value), hi = Math.Max(_rMin.Value, _rMax.Value);
        Cursor = Cursors.WaitCursor;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        _edgeMap = H.Edges(_img, EdgeSource.Canny);
        double[,] ang = _grad.Checked ? Week7Algorithms.Sobel(Filters.Apply(FilterKind.Gauss, _img, 5)).Angle : null;
        _acc = H.CircleAccumulator(_edgeMap, lo, hi, ang);
        _accRMin = lo;
        long ms = sw.ElapsedMilliseconds;
        var oldE = _edgeView.Image; _edgeView.Image = Week7Algorithms.BoolImage(_edgeMap).ToBitmap(); oldE?.Dispose();
        long cells = (long)_img.Width * _img.Height * (hi - lo + 1);
        Info.Text = $"Akümülatör A[a, b, r]: {_img.Width} × {_img.Height} × {hi - lo + 1} = {cells:N0} hücre, oylama {ms} ms.";
        _suspend = true;
        _showR.Value = Math.Clamp(lo + H.BestRadiusIndex(_acc), _showR.Minimum, _showR.Maximum);
        _suspend = false;
        ShowPeaks();
        ShowSlice();
        Cursor = Cursors.Default;
    }

    private void ShowPeaks()
    {
        if (_acc == null) return;
        var circles = H.CirclePeaks(_acc, _accRMin, _thr.Value / 100.0, _max.Value, Math.Max(4, _accRMin / 2));
        ShowResult(_res, H.Overlay(_img, circles));
        var lines = new List<string>();
        lines.Add($"{circles.Count} daire bulundu" + (_truth != null ? $" (resimde {_truth.Count} daire var)" : ""));
        foreach (var c in circles)
        {
            string match = "";
            if (_truth != null)
            {
                var near = _truth.OrderBy(t => (t.A - c.A) * (t.A - c.A) + (t.B - c.B) * (t.B - c.B)).First();
                match = $"   gerçek: merkez ({near.A}, {near.B}), r = {near.R}";
            }
            lines.Add($"merkez ({c.A,3}, {c.B,3})  r = {c.R,3}  oy = {c.Votes,4}  çevre doluluğu = %{c.Score * 100:0}{match}");
        }
        _list.SetItems(lines);
    }

    private void ShowSlice()
    {
        if (_acc == null || _suspend) return;
        int i = Math.Clamp(_showR.Value - _accRMin, 0, _acc.Length - 1);
        _accCaption.Text = $"Akümülatör dilimi r = {_accRMin + i}: her nokta o merkezli dairenin oyu";
        var oldA = _accView.Image; _accView.Image = H.AccumulatorImage(_acc[i]).ToBitmap(); oldA?.Dispose();
    }

    private void AccHover(Point p, Color _)
    {
        if (_acc == null) return;
        int i = Math.Clamp(_showR.Value - _accRMin, 0, _acc.Length - 1);
        var a = _acc[i];
        if (p.X < 0 || p.Y < 0 || p.X >= a.GetLength(1) || p.Y >= a.GetLength(0)) return;
        Info.Text = $"a = {p.X}, b = {p.Y}, r = {_accRMin + i}: oy = {a[p.Y, p.X]} (çevre {2 * Math.PI * (_accRMin + i):0} piksel)";
    }
}
