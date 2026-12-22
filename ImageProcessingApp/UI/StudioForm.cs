using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace ImageProcessingApp.UI;

/// <summary>
/// Windows'un standart başlık çubuğu olmayan pencere. Sadece üst çubuk kaldırılır: gölge, kenardan
/// boyutlandırma, ekrana yaslama ve büyütme Windows'un kendi davranışıyla çalışmaya devam eder.
/// </summary>
public class FramelessForm : Form
{
    private const int WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84;
    private const int HTCLIENT = 1, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;

    private static readonly Icon AppIcon = new(typeof(FramelessForm).Assembly.GetManifestResourceStream("app.ico"));

    public FramelessForm() => Icon = AppIcon;

    /// <summary>Üst kenarda boyutlandırma için ayrılan kalınlık.</summary>
    protected int TopGrip => WindowState == FormWindowState.Maximized ? 0 : LogicalToDeviceUnits(5);

    /// <summary>
    /// WinForms büyütülmüş / küçültülmüş pencereyi geri açarken yüksekliğe standart başlık çubuğunun
    /// payını da ekler. Çubuk olmadığı için pencere her seferinde uzardı; eski yükseklik korunur.
    /// </summary>
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var normal = RestoreBounds.Size;
        var frame = SizeFromClientSize(Size.Empty);
        int caption = frame.Height - frame.Width / 2;
        if (specified == BoundsSpecified.All && width == normal.Width && height == normal.Height + caption) height = normal.Height;
        base.SetBoundsCore(x, y, width, height, specified);
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_NCCALCSIZE:
                // LParam: önce pencerenin, base'den sonra içeriğin dikdörtgeni (sol, üst, sağ, alt)
                var window = ReadRect(m.LParam);
                base.WndProc(ref m);
                int border = ReadRect(m.LParam).Left - window.Left;
                // Büyütülmüş pencerenin kenarları ekranın dışına taşar; üstte de o kadar boşluk bırakılır
                var area = Screen.FromRectangle(window).WorkingArea;
                bool maximized = window.Left < area.Left && window.Top < area.Top && window.Right > area.Right && window.Bottom > area.Bottom;
                Marshal.WriteInt32(m.LParam, 4, window.Top + (maximized ? border : 0));
                return;

            case WM_NCHITTEST:
                base.WndProc(ref m);
                if (m.Result != HTCLIENT) return;
                long xy = m.LParam;
                var p = PointToClient(new Point((short)(xy & 0xFFFF), (short)((xy >> 16) & 0xFFFF)));
                if (p.Y < TopGrip)
                {
                    int corner = LogicalToDeviceUnits(12);
                    m.Result = p.X < corner ? HTTOPLEFT : p.X >= ClientSize.Width - corner ? HTTOPRIGHT : HTTOP;
                }
                else m.Result = HitTestClient(p);
                return;
        }
        base.WndProc(ref m);
    }

    /// <summary>İçerikteki noktanın türü. HTCAPTION (2) dönen yerden pencere sürüklenir.</summary>
    protected virtual int HitTestClient(Point p) => HTCLIENT;

    private static Rectangle ReadRect(IntPtr p)
        => Rectangle.FromLTRB(Marshal.ReadInt32(p), Marshal.ReadInt32(p, 4), Marshal.ReadInt32(p, 8), Marshal.ReadInt32(p, 12));
}

/// <summary>
/// Optik Stüdyo görünümlü pencere: kendi başlık çubuğu, tema renkleri ve yazı tipi.
/// Ödev pencerelerinin hepsi bundan türer.
/// </summary>
public class StudioForm : FramelessForm
{
    private readonly TitleBar _titleBar;

    public StudioForm()
    {
        Font = Theme.Sans(9f);
        StartPosition = FormStartPosition.Manual;
        _titleBar = new TitleBar(this) { Dock = DockStyle.Top };
        Controls.Add(_titleBar);
        ApplyColors();
        Theme.Changed += OnThemeChanged;
    }

    /// <summary>Başlık çubuğunun sağına düğme ekler.</summary>
    protected StudioButton AddTitleButton(string text, EventHandler click, bool primary = false)
    {
        var b = new StudioButton { Text = text, Primary = primary, Height = 28 };
        b.Click += click;
        _titleBar.AddAction(b);
        return b;
    }

    protected override void OnLoad(EventArgs e)
    {
        SuspendLayout();
        _titleBar.SendToBack();      // en son yerleşen kontrol en üste oturur
        float scale = DeviceDpi / 96f;
        if (scale != 1f)
        {
            foreach (Control c in Controls) c.Scale(new SizeF(scale, scale));
            Size = new Size((int)(Width * scale), (int)(Height * scale));
        }
        ControlStyler.Prepare(this);

        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        Size = new Size(Math.Min(Width, area.Width - area.Width / 40), Math.Min(Height, area.Height - area.Height / 40));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        ResumeLayout(true);
        base.OnLoad(e);
    }

    protected override int HitTestClient(Point p)
        => _titleBar.Bounds.Contains(p) ? 2 /* HTCAPTION */ : base.HitTestClient(p);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _titleBar?.Invalidate(true);      // büyüt / geri al simgesi
    }

    private void OnThemeChanged()
    {
        ApplyColors();
        ControlStyler.Colorize(this);
        Invalidate(true);
    }

    private void ApplyColors()
    {
        BackColor = Theme.Colors.Bg;
        ForeColor = Theme.Colors.Text;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Theme.Changed -= OnThemeChanged;
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------ Başlık çubuğu
    private sealed class TitleBar : Control
    {
        private readonly StudioForm _form;
        private readonly CaptionButton _min, _max, _close;
        private readonly List<StudioButton> _actions = new();

        public TitleBar(StudioForm form)
        {
            _form = form;
            Height = 44;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _min = new CaptionButton(CaptionKind.Minimize, () => form.WindowState = FormWindowState.Minimized);
            _max = new CaptionButton(CaptionKind.Maximize, () => form.WindowState =
                form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized);
            _close = new CaptionButton(CaptionKind.Close, form.Close);
            Controls.AddRange(new Control[] { _min, _max, _close });
            form.TextChanged += (_, _) => Invalidate();
            form.Activated += (_, _) => Invalidate();
            form.Deactivate += (_, _) => Invalidate();
        }

        public void AddAction(StudioButton b)
        {
            _actions.Add(b);
            Controls.Add(b);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_close == null) return;
            _min.Visible = _form.MinimizeBox;
            _max.Visible = _form.MaximizeBox;
            int x = Width, w = LogicalToDeviceUnits(46);
            foreach (var b in new[] { _close, _max, _min })
            {
                if (b != _close && !(b == _max ? _form.MaximizeBox : _form.MinimizeBox)) continue;
                b.SetBounds(x -= w, 0, w, Height - 1);
            }
            x -= LogicalToDeviceUnits(10);
            for (int i = _actions.Count - 1; i >= 0; i--)
            {
                x -= _actions[i].Width;
                _actions[i].Location = new Point(x, (Height - _actions[i].Height) / 2);
                x -= LogicalToDeviceUnits(8);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            var g = e.Graphics;
            g.Clear(c.Bg);
            using (var line = new Pen(c.Border)) g.DrawLine(line, 0, Height - 1, Width, Height - 1);

            int S(int v) => LogicalToDeviceUnits(v);
            float k = S(20) / 24f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(S(16), (Height - S(20)) / 2f);
            using (var pen = new Pen(c.Accent, 1.9f * k))
            using (var box = Theme.RoundRect(new RectangleF(2.5f * k, 2.5f * k, 19 * k, 19 * k), 4.5f * k))
            {
                g.DrawPath(pen, box);
                g.DrawEllipse(pen, 7.5f * k, 7.5f * k, 9 * k, 9 * k);
                g.DrawLine(pen, 12 * k, 2.5f * k, 12 * k, 7.5f * k);
            }
            g.ResetTransform();

            // "Hafta 2 - Ödev 1: Parlaklık" → kalın "Parlaklık", yanında soluk "Hafta 2 · Ödev 1"
            string text = _form.Text, sub = "";
            int cut = text.IndexOf(": ", StringComparison.Ordinal), skip = 2;
            if (cut < 0) (cut, skip) = (text.IndexOf(" - ", StringComparison.Ordinal), 3);
            if (cut > 0 && text.StartsWith("Hafta ")) (text, sub) = (text[(cut + skip)..], text[..cut].Replace(" - ", " · "));

            int left = S(46), right = Controls.Cast<Control>().Where(b => b.Visible).Select(b => b.Left).DefaultIfEmpty(Width).Min() - S(12);
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            using var bold = Theme.Sans(10.5f, FontStyle.Bold);
            var color = ActiveForm == _form ? c.Text : c.TextSecondary;
            int width = Math.Min(TextRenderer.MeasureText(g, text, bold, Size.Empty, flags & ~TextFormatFlags.EndEllipsis).Width + 1, right - left);
            TextRenderer.DrawText(g, text, bold, new Rectangle(left, 0, width, Height), color, flags);
            left += width + S(12);
            if (sub != "" && right - left > S(40))
                TextRenderer.DrawText(g, sub, Font, new Rectangle(left, 0, right - left, Height), c.TextMuted, flags);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // Düğme olmayan yerler pencereye bırakılır: oradan sürüklenir, çift tıkla büyür
            if (m.Msg == 0x84 /* WM_NCHITTEST */ && m.Result == 1) m.Result = -1 /* HTTRANSPARENT */;
        }
    }

    private enum CaptionKind { Minimize, Maximize, Close }

    private sealed class CaptionButton : Control
    {
        private readonly CaptionKind _kind;
        private bool _hover, _down;

        public CaptionButton(CaptionKind kind, Action click)
        {
            _kind = kind;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            Click += (_, _) => click();
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = kind switch { CaptionKind.Minimize => "Simge durumuna küçült", CaptionKind.Maximize => "Büyüt", _ => "Kapat" };
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _down = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var c = Theme.Colors;
            bool close = _kind == CaptionKind.Close;
            var g = e.Graphics;
            g.Clear(!_hover ? c.Bg : close ? Color.FromArgb(_down ? 0xC5 : 0xD9, 0x3A, 0x3A) : _down ? c.Border : c.Elevated);

            int s = LogicalToDeviceUnits(10), x = (Width - s) / 2, y = (Height - s) / 2;
            using var pen = new Pen(_hover && close ? Color.White : c.TextSecondary, Math.Max(1f, DeviceDpi / 96f));
            switch (_kind)
            {
                case CaptionKind.Minimize:
                    g.DrawLine(pen, x, y + s / 2, x + s, y + s / 2);
                    break;
                case CaptionKind.Maximize when FindForm()?.WindowState == FormWindowState.Maximized:
                    int o = LogicalToDeviceUnits(3);
                    g.DrawRectangle(pen, x, y + o, s - o, s - o);
                    g.DrawLines(pen, new[] { new Point(x + o, y + o), new Point(x + o, y), new Point(x + s, y), new Point(x + s, y + s - o), new Point(x + s - o, y + s - o) });
                    break;
                case CaptionKind.Maximize:
                    g.DrawRectangle(pen, x, y, s, s);
                    break;
                default:
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawLine(pen, x, y, x + s, y + s);
                    g.DrawLine(pen, x + s, y, x, y + s);
                    break;
            }
        }
    }
}

/// <summary>Kısa bilgi ve hata mesajları için temaya uygun küçük pencere.</summary>
public sealed class StudioMessage : StudioForm
{
    private StudioMessage(string message, string title)
    {
        Text = title;
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        ShowInTaskbar = false;

        var label = new Label { Text = message, AutoSize = true, MaximumSize = new Size(420, 0), Location = new Point(22, 64) };
        var ok = new StudioButton { Text = "Tamam", Primary = true, Size = new Size(96, 32), DialogResult = DialogResult.OK };
        Controls.Add(label);
        Controls.Add(ok);
        AcceptButton = CancelButton = ok;

        // Yazı ekran pikseliyle ölçülür, pencere ölçeksiz birimle kurulur (OnLoad ölçekler)
        float scale = DeviceDpi / 96f;
        var text = TextRenderer.MeasureText(message, label.Font, new Size((int)(420 * scale), 0), TextFormatFlags.WordBreak);
        int w = (int)Math.Ceiling(text.Width / scale), h = (int)Math.Ceiling(text.Height / scale);
        Width = Math.Max(340, w + 64);
        Height = h + 146;
        ok.Location = new Point(Width - 96 - 36, h + 84);
    }

    public static void Show(IWin32Window owner, string message, string title = "Bilgi")
    {
        using var dlg = new StudioMessage(message, title);
        dlg.ShowDialog(owner);
    }
}
