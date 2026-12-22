using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using ImageProcessingApp.Studio;

namespace ImageProcessingApp.UI;

/// <summary>Bir temanın renkleri. Değerler arayüzdekilerle (ui/src/styles/main.css) aynıdır.</summary>
public sealed record Palette(
    Color Bg, Color Surface, Color Elevated, Color Stage,
    Color Text, Color TextSecondary, Color TextMuted,
    Color Border, Color BorderStrong,
    Color Accent, Color AccentHover, Color AccentSoft, Color AccentText);

/// <summary>Pencerelerin ortak renkleri ve yazı tipleri. Tema arayüzden değiştirilir.</summary>
public static class Theme
{
    private static readonly Palette Light = new(
        Bg: Hex(0xF3F6F4), Surface: Hex(0xEDF2EF), Elevated: Hex(0xE1E9E4), Stage: Hex(0xE5ECE8),
        Text: Hex(0x111614), TextSecondary: Hex(0x48544E), TextMuted: Hex(0x64716A),
        Border: Hex(0xDADDDB), BorderStrong: Hex(0xC1C5C3),
        Accent: Hex(0x3D5740), AccentHover: Hex(0x304633), AccentSoft: Hex(0xDFE5E0), AccentText: Hex(0xF3F6F4));

    private static readonly Palette Dark = new(
        Bg: Hex(0x0C100E), Surface: Hex(0x131916), Elevated: Hex(0x1B231F), Stage: Hex(0x0F1412),
        Text: Hex(0xEFF3F1), TextSecondary: Hex(0xA2AEA8), TextMuted: Hex(0x7A8780),
        Border: Hex(0x252927), BorderStrong: Hex(0x3E4240),
        Accent: Hex(0x4F6F53), AccentHover: Hex(0x5D8161), AccentSoft: Hex(0x1B251D), AccentText: Hex(0xF4F6F5));

    private static readonly PrivateFontCollection Fonts = LoadFonts();

    public static Palette Colors { get; private set; } = Light;

    /// <summary>Tema değişince açık pencereler kendini yeniler.</summary>
    public static event Action Changed;

    public static void Set(bool dark)
    {
        var next = dark ? Dark : Light;
        if (ReferenceEquals(next, Colors)) return;
        Colors = next;
        Changed?.Invoke();
    }

    private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));

    // ------------------------------------------------------------ Yazı tipleri
    public static Font Sans(float size, FontStyle style = FontStyle.Regular) => Create("DM Sans", "Segoe UI", size, style);
    public static Font Medium(float size) => Create("DM Sans Medium", "Segoe UI", size, FontStyle.Regular);
    public static Font Mono(float size) => Create("DM Mono", "Consolas", size, FontStyle.Regular);

    private static Font Create(string name, string fallback, float size, FontStyle style)
    {
        var family = Fonts.Families.FirstOrDefault(f => f.Name == name);
        return family != null ? new Font(family, size, style) : new Font(fallback, size, style);
    }

    /// <summary>DM Sans ve DM Mono'da olmayan işaretler (→ θ ρ ...) varsa Windows'un kendi yazı tipi kullanılır.</summary>
    public static Font FontFor(string text, Font font)
        => text.IndexOfAny(MissingGlyphs) < 0 ? font
         : new Font(font.Name == "DM Mono" ? "Consolas" : "Segoe UI", font.Size, font.Style);

    private static readonly char[] MissingGlyphs = "→θρσΔ".ToCharArray();

    /// <summary>Yazı tipleri exe'nin içindeki arayüz dosyalarından yüklenir, bilgisayara kurulmaz.</summary>
    private static PrivateFontCollection LoadFonts()
    {
        var fonts = new PrivateFontCollection();
        foreach (var file in new[] { "DMSans-Regular", "DMSans-Medium", "DMSans-Bold", "DMMono-Regular" })
        {
            using var stream = UiAssets.Open($"assets/fonts/{file}.ttf");
            if (stream == null) continue;
            var data = new byte[stream.Length];
            stream.ReadExactly(data);
            // Yazı tipi kullanıldığı sürece bellekte kalmalı, bu yüzden serbest bırakılmaz
            var memory = Marshal.AllocCoTaskMem(data.Length);
            Marshal.Copy(data, 0, memory, data.Length);
            fonts.AddMemoryFont(memory, data.Length);
        }
        return fonts;
    }

    // ------------------------------------------------------------ Çizim yardımcıları
    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillBox(Graphics g, RectangleF r, float radius, Color fill, Color border)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), radius))
        {
            using var brush = new SolidBrush(fill);
            using var pen = new Pen(border);
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        g.SmoothingMode = old;
    }

    /// <summary>Aşağı veya yukarı bakan küçük ok (açılır liste, sayı kutusu).</summary>
    public static void DrawChevron(Graphics g, float cx, float cy, float size, bool up, Color color)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float dy = up ? size / 4 : -size / 4;
        using (var pen = new Pen(color, size / 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            g.DrawLines(pen, new[] { new PointF(cx - size / 2, cy + dy), new PointF(cx, cy - dy), new PointF(cx + size / 2, cy + dy) });
        g.SmoothingMode = old;
    }
}

/// <summary>Menülerin temaya uygun çizimi.</summary>
public sealed class ThemeMenuRenderer : ToolStripProfessionalRenderer
{
    public ThemeMenuRenderer() : base(new MenuColors()) => RoundedEdges = false;

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = Theme.Colors.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripDropDown) base.OnRenderToolStripBorder(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Colors.Text, Math.Max(1.5f, r.Width / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        e.Graphics.DrawLines(pen, new[]
        {
            new PointF(r.X + r.Width * 0.22f, r.Y + r.Height * 0.52f),
            new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f),
            new PointF(r.X + r.Width * 0.78f, r.Y + r.Height * 0.3f),
        });
    }

    private sealed class MenuColors : ProfessionalColorTable
    {
        private static Palette C => Theme.Colors;
        public override Color MenuStripGradientBegin => C.Bg;
        public override Color MenuStripGradientEnd => C.Bg;
        public override Color ToolStripDropDownBackground => C.Surface;
        public override Color ImageMarginGradientBegin => C.Surface;
        public override Color ImageMarginGradientMiddle => C.Surface;
        public override Color ImageMarginGradientEnd => C.Surface;
        public override Color MenuBorder => C.BorderStrong;
        public override Color MenuItemBorder => C.Border;
        public override Color MenuItemSelected => C.Elevated;
        public override Color MenuItemSelectedGradientBegin => C.Elevated;
        public override Color MenuItemSelectedGradientEnd => C.Elevated;
        public override Color MenuItemPressedGradientBegin => C.Surface;
        public override Color MenuItemPressedGradientMiddle => C.Surface;
        public override Color MenuItemPressedGradientEnd => C.Surface;
        public override Color SeparatorDark => C.Border;
        public override Color SeparatorLight => C.Surface;
    }
}
