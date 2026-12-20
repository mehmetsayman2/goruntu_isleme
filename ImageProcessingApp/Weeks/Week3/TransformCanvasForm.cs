using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week3;

public enum CanvasMode
{
    MoveClick,    // Ödev 1a
    MoveDrag,     // Ödev 1b
    Shear,        // Ödev 2
    RotatePoint,  // Ödev 7
    Scale,        // Ödev 8
    RotateMouse,  // Ödev 10
}

/// <summary>
/// Hafta 3 - Geometrik dönüşüm tuvali: taşıma, kaydırma (shear), ölçekleme ve döndürme.
/// Resim her zaman ORİJİNAL pikselleri ve birikmiş bir dönüşüm matrisi (M) ile tutulur.
/// Her işlem sadece M'yi değiştirir; ekrandaki resim orijinalden yeniden hesaplanır.
/// Böylece tuval dışına taşan pikseller kaybolmaz ve art arda işlem yapılabilir.
/// </summary>
public class TransformCanvasForm : ToolForm
{
    private readonly CanvasView _canvas = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<CanvasMode, RadioButton> _modeButtons = new();
    private readonly ComboBox _sampling = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly TextBox _angle = new() { Width = 50, Text = "30" };
    private readonly Button _rotateButton;
    private readonly Label _help = new() { AutoSize = true, Margin = new Padding(8, 8, 0, 0), ForeColor = Color.DimGray };

    private CanvasMode _mode;
    private Affine _m = Affine.Identity;
    private Affine _m0;               // fare basıldığı andaki matris
    private Point _down;              // fare basılan nokta
    private bool _dragging;
    private int _activeEdge = -1;     // kaydırma: 0 üst, 1 sağ, 2 alt, 3 sol
    private int _activeHandle = -1;   // ölçekleme: 0-3 köşe, 4-7 kenar ortası
    private double _dAngle;           // fare ile döndürme açısı
    private Point? _p1, _p2;          // tıklayarak taşıma noktaları
    private Point? _pivot;            // döndürme noktası

    public TransformCanvasForm(RgbImage input, CanvasMode mode) : base("Hafta 3 - Geometrik Dönüşümler", input)
    {
        var top = Ui.Flow();
        AddMode(top, CanvasMode.MoveClick, "1a Tıklayarak taşı");
        AddMode(top, CanvasMode.MoveDrag, "1b Sürükleyerek taşı");
        AddMode(top, CanvasMode.Shear, "2 Kaydırma");
        AddMode(top, CanvasMode.RotatePoint, "7 Noktada döndür");
        AddMode(top, CanvasMode.Scale, "8 Ölçekleme");
        AddMode(top, CanvasMode.RotateMouse, "10 Fare ile döndür");

        var opts = Ui.Flow();
        opts.Controls.Add(new Label { Text = "Örnekleme:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        _sampling.Items.AddRange(new object[] { "Piksel değiştirme (en yakın)", "Piksel interpolasyonu (bilineer)", "İleri dönüşüm (boşluklu)" });
        _sampling.SelectedIndex = 0;
        _sampling.SelectedIndexChanged += (_, _) => Render();
        opts.Controls.Add(_sampling);
        opts.Controls.Add(new Label { Text = "Açı (°):", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        opts.Controls.Add(_angle);
        _rotateButton = Ui.Button("Döndür", (_, _) => RotateAtPivot(), 80);
        opts.Controls.Add(_rotateButton);
        opts.Controls.Add(Ui.Button("Sıfırla", (_, _) => ResetTransform(), 80));
        opts.Controls.Add(_help);

        var t = Ui.Table("100%", "auto,auto,100%");
        t.Put(top, 0, 0);
        t.Put(opts, 0, 1);
        t.Put(_canvas, 0, 2);
        Body.Controls.Add(t);

        _canvas.MouseDown += OnDown;
        _canvas.MouseMove += OnMove;
        _canvas.MouseUp += OnUp;
        _canvas.PaintOverlay += DrawOverlay;
        _canvas.Resize += (_, _) => Render();

        _modeButtons[mode].Checked = true;
        SetMode(mode);
    }

    private void AddMode(FlowLayoutPanel p, CanvasMode mode, string text)
    {
        var rb = new RadioButton { Text = text, AutoSize = true, Appearance = Appearance.Button, Margin = new Padding(3) };
        rb.CheckedChanged += (_, _) => { if (rb.Checked) SetMode(mode); };
        _modeButtons[mode] = rb;
        p.Controls.Add(rb);
    }

    private void SetMode(CanvasMode mode)
    {
        _mode = mode;
        _p1 = _p2 = null;
        _pivot = null;
        _rotateButton.Enabled = mode == CanvasMode.RotatePoint;
        _angle.Enabled = mode == CanvasMode.RotatePoint;
        _help.Text = mode switch
        {
            CanvasMode.MoveClick => "Resimde bir noktaya, sonra o noktanın gideceği yere tıklayın.",
            CanvasMode.MoveDrag => "Fare basılıyken sürükleyin; resim fareyi takip eder.",
            CanvasMode.Shear => "Bir kenarın yakınına basıp kenar boyunca sürükleyin (üst/alt: yatay, sol/sağ: dikey).",
            CanvasMode.RotatePoint => "Resimde bir noktaya tıklayın, açıyı yazıp Döndür'e basın.",
            CanvasMode.Scale => "Köşe kutucukları: orantılı ölçek. Kenar ortaları: yatay / dikey uzatma.",
            CanvasMode.RotateMouse => "Sol tuş basılıyken fareyi merkez etrafında döndürün, bırakınca resim döner.",
            _ => "",
        };
        _canvas.Invalidate();
    }

    protected override void OnSourceChanged() => ResetTransform();

    /// <summary>Resmi tuvalin ortasına koyar; tuvale sığmıyorsa küçültür.</summary>
    private void ResetTransform()
    {
        int cw = Math.Max(100, _canvas.ClientSize.Width), ch = Math.Max(100, _canvas.ClientSize.Height);
        double s = Math.Min(1.0, Math.Min(cw * 0.6 / Source.Width, ch * 0.6 / Source.Height));
        _m = Affine.Translate((cw - Source.Width * s) / 2, (ch - Source.Height * s) / 2) * Affine.Scale(s, s);
        _p1 = _p2 = null;
        _pivot = null;
        Render();
    }

    private Sampling CurrentSampling => _sampling.SelectedIndex switch
    {
        1 => Sampling.Bilinear,
        2 => Sampling.Forward,
        _ => Sampling.Nearest,
    };

    private void Render(bool fast = false)
    {
        int w = _canvas.ClientSize.Width, h = _canvas.ClientSize.Height;
        if (w < 2 || h < 2 || Source == null) return;
        var sampling = fast && CurrentSampling == Sampling.Bilinear ? Sampling.Nearest : CurrentSampling;
        try
        {
            var res = Week3Algorithms.Transform(Source, _m, w, h, sampling);
            var bmp = res.WithChecker().ToBitmap();
            _canvas.Image = bmp;
            ResultBitmap = bmp;
        }
        catch (InvalidOperationException) { /* tersinir olmayan matris: çizme */ }
    }

    // ------------------------------------------------------------ Fare olayları
    private void OnDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _down = e.Location;
        _m0 = _m;
        switch (_mode)
        {
            case CanvasMode.MoveClick:
                if (_p1 == null || _p2 != null) { _p1 = e.Location; _p2 = null; }
                else
                {
                    _p2 = e.Location;
                    _m = Affine.Translate(_p2.Value.X - _p1.Value.X, _p2.Value.Y - _p1.Value.Y) * _m;
                    Render();
                }
                break;
            case CanvasMode.MoveDrag:
                _dragging = true;
                break;
            case CanvasMode.Shear:
                _activeEdge = NearestEdge(e.Location);
                _dragging = _activeEdge >= 0;
                break;
            case CanvasMode.Scale:
                _activeHandle = HandleAt(e.Location);
                _dragging = _activeHandle >= 0;
                break;
            case CanvasMode.RotateMouse:
                _dragging = true;
                _dAngle = 0;
                break;
            case CanvasMode.RotatePoint:
                _pivot = e.Location;
                break;
        }
        _canvas.Invalidate();
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) { if (_mode == CanvasMode.MoveClick && _p1 != null && _p2 == null) _canvas.Invalidate(); return; }
        int dx = e.X - _down.X, dy = e.Y - _down.Y;
        switch (_mode)
        {
            case CanvasMode.MoveDrag:
                _m = Affine.Translate(dx, dy) * _m0;
                Render(true);
                break;
            case CanvasMode.Shear:
                _m = _m0 * ShearForEdge(_activeEdge, dx, dy);
                Render(true);
                break;
            case CanvasMode.Scale:
                _m = _m0 * ScaleForHandle(_activeHandle, e.Location);
                Render(true);
                break;
            case CanvasMode.RotateMouse:
                var c = _m0.Apply(Source.Width / 2.0, Source.Height / 2.0);
                double a0 = Math.Atan2(_down.Y - c.Y, _down.X - c.X);
                double a1 = Math.Atan2(e.Y - c.Y, e.X - c.X);
                _dAngle = a1 - a0;
                _canvas.Invalidate();   // sadece çerçeve çizilir
                Info.Text = $"Açı: {_dAngle * 180 / Math.PI:0.0}°";
                break;
        }
    }

    private void OnUp(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (_mode == CanvasMode.RotateMouse)
        {
            var c = _m0.Apply(Source.Width / 2.0, Source.Height / 2.0);
            _m = Affine.RotateAround(_dAngle, c.X, c.Y) * _m0;
            _dAngle = 0;
        }
        _activeEdge = -1;
        _activeHandle = -1;
        Render();   // bırakınca seçilen örnekleme ile tam kalite
    }

    private void RotateAtPivot()
    {
        if (_pivot is not Point p) { MessageBox.Show(this, "Önce resim üzerinde döndürme noktasına tıklayın."); return; }
        if (!double.TryParse(_angle.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out double deg))
        { MessageBox.Show(this, "Açı sayı olmalı."); return; }
        _m = Affine.RotateAround(deg * Math.PI / 180, p.X, p.Y) * _m;
        _pivot = null;   // döndürmeden sonra işaret kalkar
        Render();
    }

    // ------------------------------------------------------------ Kaydırma (shear)
    private PointF[] CornerPoints(Affine m)
        => Week3Algorithms.Corners(m, Source.Width, Source.Height).Select(p => new PointF((float)p.X, (float)p.Y)).ToArray();

    private int NearestEdge(Point p)
    {
        var c = CornerPoints(_m);
        int best = -1; double bestD = 20;   // 20 pikselden yakın olmalı
        for (int i = 0; i < 4; i++)
        {
            double d = DistanceToSegment(p, c[i], c[(i + 1) % 4]);
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    private static double DistanceToSegment(Point p, PointF a, PointF b)
    {
        double vx = b.X - a.X, vy = b.Y - a.Y;
        double t = Math.Clamp(((p.X - a.X) * vx + (p.Y - a.Y) * vy) / (vx * vx + vy * vy + 1e-9), 0, 1);
        double qx = a.X + t * vx - p.X, qy = a.Y + t * vy - p.Y;
        return Math.Sqrt(qx * qx + qy * qy);
    }

    /// <summary>
    /// Resim koordinatında kaydırma matrisi. Sürüklenen kenar hareket eder, karşı kenar sabit kalır.
    /// Üst kenar: x' = x + k(H - y), alt: x' = x + k·y, sol: y' = y + k(W - x), sağ: y' = y + k·x
    /// </summary>
    private Affine ShearForEdge(int edge, int dx, int dy)
    {
        var (ix, iy) = _m0.Inverse().ApplyVector(dx, dy);   // fare hareketi resim koordinatında
        double w = Source.Width, h = Source.Height;
        return edge switch
        {
            0 => new Affine(1, -ix / h, ix, 0, 1, 0),
            2 => new Affine(1, ix / h, 0, 0, 1, 0),
            3 => new Affine(1, 0, 0, -iy / w, 1, iy),
            1 => new Affine(1, 0, 0, iy / w, 1, 0),
            _ => Affine.Identity,
        };
    }

    // ------------------------------------------------------------ Ölçekleme
    private PointF[] HandlePoints(Affine m)
    {
        double w = Source.Width, h = Source.Height;
        (double, double)[] pts = { (0, 0), (w, 0), (w, h), (0, h), (w / 2, 0), (w, h / 2), (w / 2, h), (0, h / 2) };
        return pts.Select(p => { var q = m.Apply(p.Item1, p.Item2); return new PointF((float)q.X, (float)q.Y); }).ToArray();
    }

    private int HandleAt(Point p)
    {
        var hp = HandlePoints(_m);
        for (int i = 0; i < hp.Length; i++)
            if (Math.Abs(hp[i].X - p.X) <= 7 && Math.Abs(hp[i].Y - p.Y) <= 7) return i;
        return -1;
    }

    /// <summary>
    /// Köşe: karşı köşe sabit, orantılı ölçek s = ((p - A)·(C - A)) / |C - A|².
    /// Kenar ortası: karşı kenar sabit, sadece o yönde ölçek (orantı bozulur).
    /// </summary>
    private Affine ScaleForHandle(int handle, Point mouse)
    {
        var (px, py) = _m0.Inverse().Apply(mouse.X, mouse.Y);   // fare, resim koordinatında
        double w = Source.Width, h = Source.Height;
        const double min = 0.05;
        if (handle < 4)
        {
            (double X, double Y)[] corners = { (0, 0), (w, 0), (w, h), (0, h) };
            var c = corners[handle];
            var a = corners[(handle + 2) % 4];
            double vx = c.X - a.X, vy = c.Y - a.Y;
            double s = Math.Max(min, ((px - a.X) * vx + (py - a.Y) * vy) / (vx * vx + vy * vy));
            return Affine.Translate(a.X, a.Y) * Affine.Scale(s, s) * Affine.Translate(-a.X, -a.Y);
        }
        return handle switch
        {
            4 => Affine.Translate(0, h) * Affine.Scale(1, Math.Max(min, (h - py) / h)) * Affine.Translate(0, -h),
            6 => Affine.Scale(1, Math.Max(min, py / h)),
            7 => Affine.Translate(w, 0) * Affine.Scale(Math.Max(min, (w - px) / w), 1) * Affine.Translate(-w, 0),
            5 => Affine.Scale(Math.Max(min, px / w), 1),
            _ => Affine.Identity,
        };
    }

    // ------------------------------------------------------------ Çizimler
    private void DrawOverlay(Graphics g)
    {
        if (Source == null) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        switch (_mode)
        {
            case CanvasMode.MoveClick:
                if (_p1 is Point a)
                {
                    DrawSquare(g, a, Color.Red);
                    var target = _p2 ?? _canvas.PointToClient(Cursor.Position);
                    using var pen = new Pen(Color.Red) { DashStyle = DashStyle.Dash };
                    g.DrawLine(pen, a, target);
                    if (_p2 is Point b) DrawSquare(g, b, Color.Blue);
                }
                break;
            case CanvasMode.Shear:
            {
                var c = CornerPoints(_m);
                using var pen = new Pen(Color.DodgerBlue, 1);
                g.DrawPolygon(pen, c);
                if (_activeEdge >= 0)
                {
                    using var act = new Pen(Color.Red, 3);
                    g.DrawLine(act, c[_activeEdge], c[(_activeEdge + 1) % 4]);
                }
                foreach (var p in HandlePoints(_m)) DrawHandle(g, p);
                break;
            }
            case CanvasMode.Scale:
                foreach (var p in HandlePoints(_m)) DrawHandle(g, p);
                break;
            case CanvasMode.RotatePoint:
                if (_pivot is Point pv)
                {
                    using var pen = new Pen(Color.Red, 2);
                    g.DrawLine(pen, pv.X - 8, pv.Y, pv.X + 8, pv.Y);   // artı işareti
                    g.DrawLine(pen, pv.X, pv.Y - 8, pv.X, pv.Y + 8);
                }
                break;
            case CanvasMode.RotateMouse:
                if (_dragging)
                {
                    var c = _m0.Apply(Source.Width / 2.0, Source.Height / 2.0);
                    var m = Affine.RotateAround(_dAngle, c.X, c.Y) * _m0;
                    using var pen = new Pen(Color.Red, 2);
                    g.DrawPolygon(pen, CornerPoints(m));   // 4 kenar fareyi takip eder
                    g.FillEllipse(Brushes.Red, (float)c.X - 3, (float)c.Y - 3, 6, 6);
                }
                break;
        }
    }

    private static void DrawSquare(Graphics g, Point p, Color color)
    {
        using var pen = new Pen(color, 2);
        g.DrawRectangle(pen, p.X - 4, p.Y - 4, 8, 8);
    }

    private static void DrawHandle(Graphics g, PointF p)
    {
        g.FillRectangle(Brushes.White, p.X - 4, p.Y - 4, 8, 8);
        g.DrawRectangle(Pens.Black, p.X - 4, p.Y - 4, 8, 8);
    }
}
