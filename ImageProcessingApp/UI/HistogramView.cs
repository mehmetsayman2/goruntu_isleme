namespace ImageProcessingApp.UI;

/// <summary>
/// Histogram grafiği. Siyah zemin üzerine çubuklar, her 50 değerde kırmızı dikey çizgi.
/// Tıklanan x koordinatı 0..255 renk değerine ölçeklenerek bildirilir.
/// </summary>
public class HistogramView : Control
{
    private int[] _hist = new int[256];

    public Color BarColor { get; set; } = Color.Yellow;

    /// <summary>Grafik üzerinde gösterilecek dikey işaret çizgileri (değer, renk).</summary>
    public List<(int Value, Color Color)> Markers { get; } = new();

    /// <summary>Doluysa (x1 → x2) arasında kontrast doğrusu çizer.</summary>
    public (int X1, int X2)? TransferLine { get; set; }

    /// <summary>Grafiğe tıklanınca: renk değeri (0..255) ve basılan tuş.</summary>
    public event Action<int, MouseButtons> ValueClicked;

    public HistogramView()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(13, 17, 15);   // iki temada da koyu: çubuk renkleri koyu zemine göre seçili
        MinimumSize = new Size(100, 60);
    }

    public int[] Histogram => _hist;

    public void SetHistogram(int[] hist)
    {
        _hist = hist ?? new int[256];
        Invalidate();
    }

    public void SetMarkers(params (int, Color)[] markers)
    {
        Markers.Clear();
        Markers.AddRange(markers);
        Invalidate();
    }

    private const int AxisHeight = 14;

    /// <summary>Renk değeri → x koordinatı</summary>
    public float ValueToX(int v) => (v + 0.5f) * Width / 256f;

    /// <summary>
    /// x koordinatı → renk değeri. Grafik genişliği 256'dan farklı olduğu için ölçeklenir
    /// (ör. genişlik 400 ise ölçek = 256 / 400).
    /// </summary>
    public int XToValue(int x) => Math.Clamp(x * 256 / Math.Max(1, Width), 0, 255);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        HistogramPainter.Paint(e.Graphics, new Rectangle(0, 0, Width, Height), _hist, BarColor, Markers, TransferLine, background: BackColor);
        using var border = new Pen(Theme.Colors.Border);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        ValueClicked?.Invoke(XToValue(e.X), e.Button);
    }
}

/// <summary>Histogramı bir Graphics üzerine çizer (ekranda ve kaydedilen resimlerde ortak).</summary>
public static class HistogramPainter
{
    public static void Paint(Graphics g, Rectangle area, int[] hist, Color barColor,
                             IEnumerable<(int Value, Color Color)> markers = null, (int X1, int X2)? transfer = null,
                             string title = null, Color? background = null)
    {
        const int axis = 14;
        using (var back = new SolidBrush(background ?? Color.Black)) g.FillRectangle(back, area);
        int plotH = area.Height - axis - (title != null ? 16 : 0);
        int top = area.Bottom - axis - plotH;
        float colW = area.Width / 256f;

        int max = 1;
        foreach (int c in hist) if (c > max) max = c;

        using (var bar = new SolidBrush(barColor))
            for (int v = 0; v < 256; v++)
            {
                float h = (float)hist[v] * plotH / max;
                g.FillRectangle(bar, area.X + v * colW, top + plotH - h, Math.Max(1f, colW), h);
            }

        using var font = new Font("Segoe UI", 7f);
        using (var grid = new Pen(Color.FromArgb(200, 220, 30, 30)))
            for (int v = 50; v < 256; v += 50)
            {
                float x = area.X + (v + 0.5f) * colW;
                g.DrawLine(grid, x, top, x, top + plotH);
            }
        for (int v = 0; v < 256; v += 50)
            g.DrawString(v.ToString(), font, Brushes.White,
                Math.Min(area.X + v * colW, area.Right - g.MeasureString(v.ToString(), font).Width), area.Bottom - axis);

        if (markers != null)
            foreach (var (value, color) in markers)
            {
                using var pen = new Pen(color, 2);
                float x = area.X + (value + 0.5f) * colW;
                g.DrawLine(pen, x, top, x, top + plotH);
            }

        if (transfer is (int x1, int x2))
        {
            using var pen = new Pen(Color.Red, 2);
            g.DrawLine(pen, area.X + (x1 + 0.5f) * colW, top + plotH, area.X + (x2 + 0.5f) * colW, top);
        }

        if (title != null)
            g.DrawString(title, font, Brushes.White, area.X + 4, area.Y + 2);
    }

    /// <summary>Histogramı kaydedilebilir bir resme çizer.</summary>
    public static Bitmap ToBitmap(int[] hist, Color barColor, string title, int width = 512, int height = 260)
    {
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        Paint(g, new Rectangle(0, 0, width, height), hist, barColor, title: title);
        return bmp;
    }
}
