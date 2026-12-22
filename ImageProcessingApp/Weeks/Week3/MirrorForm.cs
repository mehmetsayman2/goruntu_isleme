using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week3;

/// <summary>
/// Hafta 3 - Ödev 1c ve Ödev 3: Bir eksen etrafında aynalama.
///  - Ödev 3: Resme tıklanan iki nokta ekseni belirler.
///  - Ödev 1c: Resmin merkezinden (x0, y0) geçen ve θ açısı yapan eksen.
/// Formül: Δ = (x1 - x0) sinθ - (y1 - y0) cosθ,  x2 = x1 + 2Δ(-sinθ),  y2 = y1 + 2Δ cosθ
/// </summary>
public class MirrorForm : ToolForm
{
    private readonly PixelView _original = new() { Cursor = Cursors.Cross };
    private readonly PixelView _result = new();
    private readonly TextBox _angle = new() { Width = 50, Text = "45" };
    private readonly StudioCheckBox _bilinear = new() { Text = "İnterpolasyon", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
    private PointF? _a, _b;
    private double _x0, _y0, _theta;
    private bool _hasAxis;

    public MirrorForm(RgbImage input, bool centerMode) : base("Hafta 3 - Aynalama (Ödev 1c / Ödev 3)", input)
    {
        var t = Ui.Table("50%,50%", "auto,auto,100%");
        var flow = Ui.Flow();
        flow.Controls.Add(new Label { Text = "Ödev 3: orijinal resimde eksenin iki noktasına tıklayın.   Ödev 1c: merkezden geçen eksen, açı (°):", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        flow.Controls.Add(_angle);
        flow.Controls.Add(Ui.Button("Merkeze göre aynala", (_, _) => CenterMirror(), 160));
        flow.Controls.Add(_bilinear);
        t.Put(flow, 0, 0, 2);
        t.Put(Ui.Caption("Orijinal (eksen)"), 0, 1);
        t.Put(Ui.Caption("Aynalanmış"), 1, 1);
        t.Put(_original, 0, 2);
        t.Put(_result, 1, 2);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _original.PixelClick += OnClick;
        _original.PaintOverlay += g => DrawAxis(g, _original, true);
        _result.PaintOverlay += g => DrawAxis(g, _result, false);
        _bilinear.CheckedChanged += (_, _) => Apply();
        _centerMode = centerMode;
    }

    private readonly bool _centerMode;

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _a = _b = null;
        _hasAxis = false;
        if (_centerMode) CenterMirror();
        else ShowResult(_result, Source);
    }

    private void OnClick(Point p, MouseButtons button)
    {
        if (button != MouseButtons.Left) return;
        if (_a == null || _b != null) { _a = new PointF(p.X + 0.5f, p.Y + 0.5f); _b = null; }
        else
        {
            _b = new PointF(p.X + 0.5f, p.Y + 0.5f);
            // Eksen: A noktasından geçen, A→B doğrultusundaki doğru
            _x0 = _a.Value.X; _y0 = _a.Value.Y;
            _theta = Math.Atan2(_b.Value.Y - _a.Value.Y, _b.Value.X - _a.Value.X);
            _hasAxis = true;
            Apply();
        }
        _original.Invalidate();
    }

    private void CenterMirror()
    {
        if (!double.TryParse(_angle.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out double deg)) return;
        _x0 = Source.Width / 2.0; _y0 = Source.Height / 2.0;
        _theta = deg * Math.PI / 180;
        _a = _b = null;
        _hasAxis = true;
        Apply();
        _original.Invalidate();
    }

    private void Apply()
    {
        if (!_hasAxis) return;
        // Aynalama kendi kendisinin tersidir: hedef pikselin kaynağı da aynı formülle bulunur,
        // bu yüzden ters dönüşüm ile boşluksuz sonuç elde edilir.
        var m = Affine.MirrorLine(_x0, _y0, _theta);
        var res = Week3Algorithms.Transform(Source, m, Source.Width, Source.Height,
            _bilinear.Checked ? Sampling.Bilinear : Sampling.Nearest);
        ShowResult(_result, res.WithChecker());
        Info.Text = $"Eksen: ({_x0:0.#}, {_y0:0.#}) noktasından geçen, θ = {_theta * 180 / Math.PI:0.#}°";
    }

    private void DrawAxis(Graphics g, PixelView view, bool showPoints)
    {
        if (view.Image == null) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (showPoints && _a is PointF a)
        {
            var ca = view.ImageToClient(a);
            g.FillRectangle(Brushes.Red, ca.X - 4, ca.Y - 4, 8, 8);
            if (_b is PointF b)
            {
                var cb = view.ImageToClient(b);
                g.FillRectangle(Brushes.Red, cb.X - 4, cb.Y - 4, 8, 8);
            }
        }
        if (!_hasAxis) return;
        double len = Source.Width + Source.Height;
        var p1 = view.ImageToClient(new PointF((float)(_x0 - Math.Cos(_theta) * len), (float)(_y0 - Math.Sin(_theta) * len)));
        var p2 = view.ImageToClient(new PointF((float)(_x0 + Math.Cos(_theta) * len), (float)(_y0 + Math.Sin(_theta) * len)));
        var r = view.ImageRect();
        g.SetClip(r);
        using var pen = new Pen(Color.Red, 2) { DashStyle = DashStyle.Dash };
        g.DrawLine(pen, p1, p2);
        g.ResetClip();
    }
}
