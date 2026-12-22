using System.Drawing.Drawing2D;

namespace ImageProcessingApp.UI;

/// <summary>
/// Resmi kutuya sığacak şekilde, pikselleri bulanıklaştırmadan (en yakın komşu) çizer.
/// Fare olaylarını ekran koordinatından resim (piksel) koordinatına çevirerek bildirir.
/// </summary>
public class PixelView : Control
{
    private Bitmap _image;

    /// <summary>Fare resmin üzerinde gezerken (MouseMove): piksel koordinatı ve rengi.</summary>
    public event Action<Point, Color> PixelHover;

    /// <summary>Resme tıklanınca (MouseDown): piksel koordinatı ve basılan tuş.</summary>
    public event Action<Point, MouseButtons> PixelClick;

    /// <summary>Resmin üstüne ek çizim yapmak için (ör. poligon, işaret noktaları).</summary>
    public event Action<Graphics> PaintOverlay;

    public PixelView()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public Bitmap Image
    {
        get => _image;
        set { _image = value; Invalidate(); }
    }

    /// <summary>Resmin kontrol üzerinde kapladığı dikdörtgen.</summary>
    public RectangleF ImageRect()
    {
        if (_image == null) return RectangleF.Empty;
        float scale = Math.Min((float)Width / _image.Width, (float)Height / _image.Height);
        if (scale > 1) scale = (float)Math.Floor(scale);   // büyütürken tam katlar
        float w = _image.Width * scale, h = _image.Height * scale;
        return new RectangleF((Width - w) / 2, (Height - h) / 2, w, h);
    }

    /// <summary>Resim koordinatı → kontrol (ekran) koordinatı.</summary>
    public PointF ImageToClient(PointF p)
    {
        var r = ImageRect();
        return new PointF(r.X + p.X * r.Width / _image.Width, r.Y + p.Y * r.Height / _image.Height);
    }

    /// <summary>Kontrol koordinatı → resim (piksel) koordinatı. Resmin dışındaysa false.</summary>
    public bool ClientToImage(Point c, out Point p)
    {
        p = Point.Empty;
        if (_image == null) return false;
        var r = ImageRect();
        if (!r.Contains(c)) return false;
        int x = (int)((c.X - r.X) * _image.Width / r.Width);
        int y = (int)((c.Y - r.Y) * _image.Height / r.Height);
        p = new Point(Math.Clamp(x, 0, _image.Width - 1), Math.Clamp(y, 0, _image.Height - 1));
        return true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.Colors.Stage);
        using var border = new Pen(Theme.Colors.Border);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_image == null) return;
        var r = ImageRect();
        e.Graphics.InterpolationMode = r.Width >= _image.Width ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        e.Graphics.DrawImage(_image, r);
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Default;
        PaintOverlay?.Invoke(e.Graphics);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (PixelHover != null && ClientToImage(e.Location, out var p))
            PixelHover(p, _image.GetPixel(p.X, p.Y));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (PixelClick != null && ClientToImage(e.Location, out var p))
            PixelClick(p, e.Button);
    }
}
