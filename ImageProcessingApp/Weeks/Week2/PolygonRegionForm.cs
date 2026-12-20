using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 6: Fare ile tıklayarak kapalı bir bölge (poligon) çizip sadece o bölgede
/// parlaklık, kontrast (histogram ile ve hazır formül ile) ve R, G, B renk değişimi.
///  - Sol tık: köşe ekle. Sağ tık: bölgeyi kapat.
///  - Bölge kapandıktan sonra sol tık: noktanın bölgenin içinde mi dışında mı olduğunu söyler.
/// </summary>
public class PolygonRegionForm : ToolForm
{
    private readonly PixelView _view = new();
    private readonly List<PointF> _points = new();
    private bool _closed;
    private bool[,] _mask;
    private RgbImage _current;
    private Point? _testPoint;
    private bool _testInside;

    private readonly Label _state = new() { Dock = DockStyle.Fill, Height = 60, Font = new Font("Segoe UI", 9.5f) };
    private readonly SliderRow _brightness = new("Parlaklık", -255, 255, 0);
    private readonly SliderRow _contrast = new("Kontrast (formül)", -255, 255, 0);
    private readonly CheckBox _useStretch = new() { Text = "Histogram ile kontrast (germe) uygula", AutoSize = true, Dock = DockStyle.Fill };
    private readonly HistogramView _hist = new() { Height = 150 };
    private readonly TextBox _x1, _x2;
    private readonly SliderRow _dr = new("Kırmızı (R)", -255, 255, 0);
    private readonly SliderRow _dg = new("Yeşil (G)", -255, 255, 0);
    private readonly SliderRow _db = new("Mavi (B)", -255, 255, 0);

    public PolygonRegionForm(RgbImage input) : base("Hafta 2 - Ödev 6: Bölge Seçip Renk Değiştirme", input)
    {
        var t = Ui.Table("65%,35%", "100%");
        t.Put(_view, 0, 0);

        var side = Ui.Table("100%", "auto,auto,auto,auto,auto,auto,auto,150,auto,auto,auto,auto,auto,100%");
        int r = 0;
        side.Put(_state, 0, r++);
        var buttons = Ui.Flow();
        buttons.Controls.Add(Ui.Button("Yeni Bölge", (_, _) => ResetPolygon(), 110));
        buttons.Controls.Add(Ui.Button("Bölgeyi Kapat", (_, _) => ClosePolygon(), 110));
        buttons.Controls.Add(Ui.Button("Ayarları Sıfırla", (_, _) => ResetSliders(), 110));
        side.Put(buttons, 0, r++);
        side.Put(Ui.Caption("i. Parlaklık"), 0, r++);
        side.Put(_brightness, 0, r++);
        side.Put(Ui.Caption("ii. Kontrast"), 0, r++);
        side.Put(_contrast, 0, r++);
        side.Put(_useStretch, 0, r++);
        side.Put(_hist, 0, r++);
        var flow = Ui.Flow();
        _x1 = Ui.LabeledBox(flow, "X1 (sol tık):");
        _x2 = Ui.LabeledBox(flow, "X2 (sağ tık):");
        side.Put(flow, 0, r++);
        side.Put(Ui.Caption("iii. Renk değişimi"), 0, r++);
        side.Put(_dr, 0, r++);
        side.Put(_dg, 0, r++);
        side.Put(_db, 0, r++);
        t.Put(side, 1, 0);
        Body.Controls.Add(t);

        _view.PixelHover += ShowPixelInfo;
        _view.PixelClick += OnImageClick;
        _view.PaintOverlay += DrawPolygon;
        foreach (var s in new[] { _brightness, _contrast, _dr, _dg, _db }) s.ValueChanged += (_, _) => UpdateResult();
        _useStretch.CheckedChanged += (_, _) => UpdateResult();
        _hist.ValueClicked += (v, b) =>
        {
            if (b == MouseButtons.Left) _x1.Text = v.ToString();
            if (b == MouseButtons.Right) _x2.Text = v.ToString();
            UpdateHistMarkers();
            UpdateResult();
        };
        _x1.Leave += (_, _) => { UpdateHistMarkers(); UpdateResult(); };
        _x2.Leave += (_, _) => { UpdateHistMarkers(); UpdateResult(); };
    }

    protected override void OnSourceChanged()
    {
        ResetPolygon();
    }

    private void ResetPolygon()
    {
        _points.Clear();
        _closed = false;
        _mask = null;
        _testPoint = null;
        _current = Source;
        ShowResult(_view, Source);
        _hist.SetHistogram(new int[256]);
        _x1.Text = "0"; _x2.Text = "255";
        UpdateState();
    }

    private void ResetSliders()
    {
        foreach (var s in new[] { _brightness, _contrast, _dr, _dg, _db }) s.Value = 0;
        _useStretch.Checked = false;
        UpdateResult();
    }

    private void OnImageClick(Point p, MouseButtons button)
    {
        if (!_closed)
        {
            if (button == MouseButtons.Left) _points.Add(new PointF(p.X, p.Y));
            else if (button == MouseButtons.Right) ClosePolygon();
        }
        else if (button == MouseButtons.Left)
        {
            // b) Tıklanan nokta poligonun içinde mi?
            _testPoint = p;
            _testInside = Week2Algorithms.PointInPolygon(_points, p.X + 0.5, p.Y + 0.5);
        }
        UpdateState();
        _view.Invalidate();
    }

    private void ClosePolygon()
    {
        if (_closed) return;
        if (_points.Count < 3)
        {
            MessageBox.Show(this, "Bölgeyi kapatmak için en az 3 nokta seçin.");
            return;
        }
        _closed = true;
        _mask = Week2Algorithms.PolygonMask(_points, Source.Width, Source.Height);
        var h = Week2Algorithms.MaskedGrayHistogram(Source, _mask);
        _hist.SetHistogram(h);
        var (lo, hi) = Week2Algorithms.PercentileRange(h, 0.01);
        _x1.Text = lo.ToString(); _x2.Text = hi.ToString();
        UpdateHistMarkers();
        UpdateState();
        UpdateResult();
    }

    private void UpdateHistMarkers()
    {
        int x1 = Ui.ParseInt(_x1, 0), x2 = Ui.ParseInt(_x2, 255);
        _hist.TransferLine = (x1, x2);
        _hist.SetMarkers((x1, Color.Cyan), (x2, Color.Cyan));
    }

    private void UpdateResult()
    {
        if (!_closed || _mask == null) return;
        byte[] stretch = null;
        if (_useStretch.Checked)
        {
            int x1 = Ui.ParseInt(_x1, 0), x2 = Ui.ParseInt(_x2, 255);
            if (x1 != x2) stretch = Week2Algorithms.StretchLut(x1, x2);
        }
        _current = Week2Algorithms.AdjustRegion(Source, _mask, stretch, _contrast.Value,
            _brightness.Value, _dr.Value, _dg.Value, _db.Value);
        ShowResult(_view, _current);
    }

    private void UpdateState()
    {
        if (!_closed)
            _state.Text = $"Sol tık ile köşe ekleyin, sağ tık ile bölgeyi kapatın.\nNokta sayısı: {_points.Count}";
        else
        {
            string test = _testPoint is Point tp
                ? $"\nTıklanan nokta ({tp.X}, {tp.Y}) bölgenin {(_testInside ? "İÇİNDE" : "DIŞINDA")}."
                : "\nBir noktaya tıklayarak içinde mi dışında mı test edin.";
            _state.Text = $"Bölge kapalı ({_points.Count} köşe). Sürgüler sadece bölgeyi etkiler." + test;
        }
    }

    private void DrawPolygon(Graphics g)
    {
        if (_points.Count == 0) return;
        var pts = _points.Select(_view.ImageToClient).ToArray();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var white = new Pen(Color.White, 2);
        using var dash = new Pen(Color.Black, 2) { DashStyle = DashStyle.Dash };   // kesikli çerçeve
        if (pts.Length > 1)
        {
            if (_closed) { g.DrawPolygon(white, pts); g.DrawPolygon(dash, pts); }
            else { g.DrawLines(white, pts); g.DrawLines(dash, pts); }
        }
        foreach (var p in pts) g.FillEllipse(Brushes.Yellow, p.X - 3, p.Y - 3, 6, 6);

        if (_testPoint is Point tp)
        {
            var c = _view.ImageToClient(new PointF(tp.X + 0.5f, tp.Y + 0.5f));
            var brush = _testInside ? Brushes.LimeGreen : Brushes.Red;
            g.FillEllipse(brush, c.X - 5, c.Y - 5, 10, 10);
            g.DrawEllipse(Pens.Black, c.X - 5, c.Y - 5, 10, 10);
        }
    }
}
