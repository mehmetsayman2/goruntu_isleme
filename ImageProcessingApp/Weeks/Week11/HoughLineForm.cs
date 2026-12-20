using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using H = ImageProcessingApp.Weeks.Week11Algorithms;

namespace ImageProcessingApp.Weeks.Week11;

/// <summary>
/// Hafta 11: Hough doğru tespiti. Parametre uzayı olarak notlardaki Kartezyen (m, c) ya da polar (ρ, θ) seçilir.
/// Akümülatör ısı haritası olarak gösterilir; bir hücreye tıklanınca o hücrenin doğrusu resme çizilir.
/// </summary>
public class HoughLineForm : ToolForm
{
    private readonly PixelView _edgeView = new(), _accView = new() { Cursor = Cursors.Cross }, _res = new();
    private readonly ComboBox _space = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly ComboBox _edges = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly ComboBox _step = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };
    private readonly SliderRow _thr = new("Eşik (% en çok oy)", 5, 100, 30, 120) { Width = 330, Dock = DockStyle.None };
    private readonly SliderRow _max = new("En çok doğru", 1, 40, 10, 90) { Width = 280, Dock = DockStyle.None };
    private readonly CheckBox _seg = new() { Text = "Kenar parçasını göster", AutoSize = true, Checked = true, Margin = new Padding(10, 8, 0, 0) };
    private readonly Label _accCaption = Ui.Caption("Akümülatör");
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, Font = new Font("Consolas", 9f) };

    private RgbImage _img;
    private bool _loaded;
    private bool[,] _edgeMap;
    private int[,] _acc;
    private int _diag;
    private double _thetaStep;
    private const double MMax = 3;
    private double _cMin, _cMax;
    private (double A, double B)? _picked;   // tıklanan hücre: polar (ρ, θ) ya da Kartezyen (m, c)

    public HoughLineForm(RgbImage input) : base("Hafta 11: Hough Dönüşümü ile Doğru Tespiti", input)
    {
        _space.Items.AddRange(new object[] { "Polar: x cosθ + y sinθ = ρ", "Kartezyen (notlar): y = mx + c" });
        _edges.Items.AddRange(new object[] { "Siyah pikseller (R < 128)", "Gri + Gauss + Canny" });
        _step.Items.AddRange(new object[] { "0.5°", "1°", "2°", "5°" });
        _space.SelectedIndex = 0; _edges.SelectedIndex = 0; _step.SelectedIndex = 1;

        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("Örnek: kesik ve gürültülü çizgiler", (_, _) => Use(Week11Samples.Lines(1), 0), 230));
        row1.Controls.Add(Ui.Button("Örnek: tek çizgi (notlar)", (_, _) => Use(Week11Samples.SingleLine(), 0), 170));
        row1.Controls.Add(Ui.Button("Örnek: aynı doğrudaki 4 nokta", (_, _) => Use(Week11Samples.Points(true), 0), 200));
        row1.Controls.Add(Ui.Button("Örnek: 4 dağınık nokta", (_, _) => Use(Week11Samples.Points(false), 0), 160));
        var row2 = Ui.Flow();
        row2.Controls.Add(new Label { Text = "Uzay:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row2.Controls.Add(_space);
        row2.Controls.Add(new Label { Text = "Kenar:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row2.Controls.Add(_edges);
        row2.Controls.Add(new Label { Text = "θ adımı:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row2.Controls.Add(_step);
        row2.Controls.Add(_thr);
        row2.Controls.Add(_max);
        row2.Controls.Add(_seg);

        var t = Ui.Table("30%,30%,40%", "auto,auto,auto,75%,25%");
        t.Put(row1, 0, 0, 3);
        t.Put(row2, 0, 1, 3);
        t.Put(Ui.Caption("Kenar noktaları (oy veren pikseller)"), 0, 2);
        t.Put(_accCaption, 1, 2);
        t.Put(Ui.Caption("Sonuç: sarı = bulunan doğru, kırmızı = resimdeki parça, camgöbeği = tıklanan hücre"), 2, 2);
        t.Put(_edgeView, 0, 3);
        t.Put(_accView, 1, 3);
        t.Put(_res, 2, 3);
        t.Put(_list, 0, 4, 3);
        Body.Controls.Add(t);

        _space.SelectedIndexChanged += (_, _) => { _picked = null; Recompute(); };
        _edges.SelectedIndexChanged += (_, _) => Recompute();
        _step.SelectedIndexChanged += (_, _) => { _picked = null; Recompute(); };
        _thr.ValueChanged += (_, _) => Recompute(false);
        _max.ValueChanged += (_, _) => Recompute(false);
        _seg.CheckedChanged += (_, _) => Recompute(false);
        _accView.PixelHover += AccHover;
        _accView.PixelClick += AccClick;
        _res.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        if (_img == null || _loaded) _img = Source;
        _loaded = true;
        Recompute();
    }

    private void Use(RgbImage img, int edges)
    {
        _img = img;
        _picked = null;
        _edges.SelectedIndex = edges;
        Recompute();
    }

    private bool Polar => _space.SelectedIndex == 0;
    private static readonly double[] Steps = { 0.5, 1, 2, 5 };

    // Akümülatör ekranda en az bu genişlikte gösterilir; tıklama/üzerinde gezinme koordinatları buna göre çevrilir
    private int _accDispW, _accDispH;

    private void Recompute(bool full = true)
    {
        if (_img == null) return;
        Cursor = Cursors.WaitCursor;
        if (full || _acc == null)
        {
            _edgeMap = H.Edges(_img, (EdgeSource)_edges.SelectedIndex);
            _thetaStep = Steps[_step.SelectedIndex];
            if (Polar) _acc = H.LineAccumulator(_edgeMap, _thetaStep, out _diag);
            else
            {
                _cMin = -_img.Height; _cMax = 2.0 * _img.Height;
                _acc = H.SlopeInterceptAccumulator(H.Points(_edgeMap), 400, 400, MMax, _cMin, _cMax);
            }
            var oldE = _edgeView.Image; _edgeView.Image = Week7Algorithms.BoolImage(_edgeMap).ToBitmap(); oldE?.Dispose();
        }

        int max = H.Max(_acc);
        var res = _img.Clone();
        var accImg = H.AccumulatorImage(_acc);
        _list.Items.Clear();
        if (Polar)
        {
            int thr = Math.Max(2, max * _thr.Value / 100);
            var lines = H.LinePeaks(_acc, _diag, _thetaStep, thr, _max.Value);
            res = H.Overlay(_img, _edgeMap, lines, _seg.Checked);
            accImg = H.MarkPeaks(accImg, lines, _diag, _thetaStep);
            _accCaption.Text = $"Akümülatör A[ρ, θ]: {_acc.GetLength(1)} θ × {_acc.GetLength(0)} ρ (yatay θ 0→180°, dikey ρ −{_diag}→{_diag})";
            for (int i = 0; i < lines.Count; i++) _list.Items.Add($"{i + 1,2}. {H.Describe(lines[i])}");
            if (_picked is { } p) H.DrawLine(res, new HoughLine(p.A, p.B, 0), 0, 220, 255, 2);
        }
        else
        {
            var (m, c, v) = H.SlopeInterceptPeak(_acc, MMax, _cMin, _cMax);
            DrawMc(res, m, c, 255, 220, 0);
            _accCaption.Text = $"Notlardaki parametre uzayı: yatay m (−{MMax}→{MMax}), dikey c ({_cMax:0}→{_cMin:0})";
            _list.Items.Add($"En çok oy: m = {m:0.###}, c = {c:0.#}  →  y = {m:0.###}·x + {c:0.#}   ({v} oy, {H.Points(_edgeMap).Count} nokta)");
            _list.Items.Add("Kartezyen uzayda dik doğrular (m → ∞) gösterilemez; bu yüzden polar (ρ, θ) gösterimi kullanılır.");
            if (_picked is { } p) DrawMc(res, p.A, p.B, 0, 220, 255);
        }
        // θ ekseni kısa olduğu için akümülatör yatayda genişletilir
        _accDispW = Math.Max(accImg.Width, 360);
        _accDispH = Math.Min(accImg.Height, 900);
        var disp = H.Stretch(accImg, _accDispW, _accDispH);
        var oldA = _accView.Image; _accView.Image = disp.ToBitmap(); oldA?.Dispose();
        ShowResult(_res, res);
        Info.Text = $"En çok oy: {max}. Akümülatöre tıklayın: o hücrenin doğrusu çizilir.";
        Cursor = Cursors.Default;
    }

    private static void DrawMc(RgbImage img, double m, double c, int r, int g, int b)
    {
        int x0 = 0, x1 = img.Width - 1;
        H.DrawSegment(img, x0, (int)Math.Round(m * x0 + c), x1, (int)Math.Round(m * x1 + c), r, g, b, 2);
    }

    private (int Row, int Col) ToCell(Point p) =>
        (p.Y * _acc.GetLength(0) / _accDispH, p.X * _acc.GetLength(1) / _accDispW);

    private (double A, double B) CellParams(int row, int col)
    {
        if (Polar) return (row - _diag, col * _thetaStep);
        double m = -MMax + 2 * MMax * col / (_acc.GetLength(1) - 1);
        double c = _cMax - (_cMax - _cMin) * row / (_acc.GetLength(0) - 1);
        return (m, c);
    }

    private void AccHover(Point p, Color _)
    {
        if (_acc == null) return;
        var (row, col) = ToCell(p);
        if (row < 0 || col < 0 || row >= _acc.GetLength(0) || col >= _acc.GetLength(1)) return;
        var (a, b) = CellParams(row, col);
        Info.Text = Polar ? $"ρ = {a:0}, θ = {b:0.#}°, oy = {_acc[row, col]}" : $"m = {a:0.###}, c = {b:0.#}, oy = {_acc[row, col]}";
    }

    private void AccClick(Point p, MouseButtons _)
    {
        if (_acc == null) return;
        var (row, col) = ToCell(p);
        if (row < 0 || col < 0 || row >= _acc.GetLength(0) || col >= _acc.GetLength(1)) return;
        _picked = CellParams(row, col);
        Recompute(false);
    }
}
