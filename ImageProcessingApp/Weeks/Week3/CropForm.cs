using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week3;

/// <summary>
/// Hafta 3 - Ödev 5 ve Ödev 13: Kırpma.
/// İlk tıklama dikdörtgenin bir köşesi, ikinci tıklama karşı köşesidir. Arada fareyi takip eden
/// kesikli çizgili dikdörtgen çizilir. Dikdörtgenin dışı ikinci resimde yer almaz.
/// </summary>
public class CropForm : ToolForm
{
    private readonly PixelView _original = new() { Cursor = Cursors.Cross };
    private readonly PixelView _result = new();
    private Point? _a, _b, _mouse;

    public CropForm(RgbImage input) : base("Hafta 3 - Kırpma (Ödev 5 / Ödev 13)", input)
    {
        var t = Ui.Table("60%,40%", "auto,100%");
        t.Put(Ui.Caption("Orijinal: iki köşeye tıklayın"), 0, 0);
        t.Put(Ui.Caption("Kırpılmış resim"), 1, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        Body.Controls.Add(t);

        _original.PixelHover += (p, c) =>
        {
            ShowPixelInfo(p, c);
            _mouse = p;
            if (_a != null && _b == null) _original.Invalidate();   // çizgi fareyi takip eder
        };
        _result.PixelHover += ShowPixelInfo;
        _original.PixelClick += (p, button) =>
        {
            if (button != MouseButtons.Left) return;
            if (_a == null || _b != null) { _a = p; _b = null; }
            else { _b = p; DoCrop(); }
            _original.Invalidate();
        };
        _original.PaintOverlay += DrawRect;
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _a = _b = null;
        _result.Image = null;
    }

    private static Rectangle RectOf(Point a, Point b)
        => Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1);

    private void DoCrop()
    {
        var r = RectOf(_a.Value, _b.Value);
        var img = Week3Algorithms.Crop(Source, r);
        if (img == null) return;
        ShowResult(_result, img);
        Info.Text = $"Kırpılan alan: x = {r.X}, y = {r.Y}, {r.Width} x {r.Height}";
    }

    private void DrawRect(Graphics g)
    {
        if (_a is not Point a) return;
        var b = _b ?? _mouse ?? a;
        var r = RectOf(a, b);
        var p1 = _original.ImageToClient(new PointF(r.Left, r.Top));
        var p2 = _original.ImageToClient(new PointF(r.Right, r.Bottom));
        var rect = RectangleF.FromLTRB(p1.X, p1.Y, p2.X, p2.Y);
        using var white = new Pen(Color.White, 1);
        using var dash = new Pen(Color.Black, 1) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(white, rect.X, rect.Y, rect.Width, rect.Height);
        g.DrawRectangle(dash, rect.X, rect.Y, rect.Width, rect.Height);
        foreach (var c in new[] { p1, p2, new PointF(p1.X, p2.Y), new PointF(p2.X, p1.Y) })
        {
            g.FillRectangle(Brushes.White, c.X - 3, c.Y - 3, 6, 6);
            g.DrawRectangle(Pens.Black, c.X - 3, c.Y - 3, 6, 6);
        }
    }
}
