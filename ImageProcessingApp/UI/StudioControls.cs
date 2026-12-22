using System.Drawing.Drawing2D;

namespace ImageProcessingApp.UI;

/// <summary>Yuvarlak köşeli düğme.</summary>
public class StudioButton : Button
{
    private bool _hover, _down;

    /// <summary>Vurgu renginde dolu düğme.</summary>
    public bool Primary { get; set; }

    /// <summary>Doluysa yazının yanında bu renkte küçük bir kutu gösterilir (renk seçme düğmesi).</summary>
    public Color? Swatch { get; set; }

    public StudioButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
    }

    /// <summary>Yazı sığmıyorsa düğmeyi genişletir.</summary>
    public void FitText()
        => Width = Math.Max(Width, TextRenderer.MeasureText(Text, Font).Width + LogicalToDeviceUnits(Swatch == null ? 20 : 42));

    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? c.Bg);
        Color fill = Primary ? (_hover ? c.AccentHover : c.Accent) : _down ? c.Border : _hover ? c.Elevated : c.Surface;
        Color border = Primary ? fill : c.BorderStrong;
        Color text = Primary ? c.AccentText : c.Text;
        if (!Enabled) (fill, border, text) = (c.Surface, c.Border, c.TextMuted);
        if (Focused && ShowFocusCues) border = Primary ? c.Text : c.Accent;
        Theme.FillBox(g, ClientRectangle, LogicalToDeviceUnits(6), fill, border);

        var area = ClientRectangle;
        if (Swatch is Color swatch)
        {
            int s = LogicalToDeviceUnits(14);
            Theme.FillBox(g, new Rectangle(LogicalToDeviceUnits(9), (Height - s) / 2, s, s), LogicalToDeviceUnits(3), swatch, c.BorderStrong);
            area = Rectangle.FromLTRB(LogicalToDeviceUnits(20), 0, Width, Height);
        }
        TextRenderer.DrawText(g, Text, Font, area, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Açılır liste (yalnızca seçim).</summary>
public class StudioComboBox : ComboBox
{
    public StudioComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        e.Graphics.Clear(Parent?.BackColor ?? c.Bg);
        Theme.FillBox(e.Graphics, ClientRectangle, LogicalToDeviceUnits(6), Enabled ? c.Surface : c.Bg, Focused || DroppedDown ? c.Accent : c.BorderStrong);
        int arrow = LogicalToDeviceUnits(26);
        var area = new Rectangle(LogicalToDeviceUnits(8), 0, Width - arrow - LogicalToDeviceUnits(6), Height);
        string text = SelectedIndex >= 0 ? GetItemText(SelectedItem) : "";
        TextRenderer.DrawText(e.Graphics, text, Theme.FontFor(text, Font), area, Enabled ? c.Text : c.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        Theme.DrawChevron(e.Graphics, Width - arrow / 2f, Height / 2f, LogicalToDeviceUnits(8), false, c.TextSecondary);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var c = Theme.Colors;
        using (var back = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? c.Accent : c.Surface))
            e.Graphics.FillRectangle(back, e.Bounds);
        var area = Rectangle.FromLTRB(e.Bounds.X + LogicalToDeviceUnits(8), e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom);
        string text = GetItemText(Items[e.Index]);
        TextRenderer.DrawText(e.Graphics, text, Theme.FontFor(text, Font), area, (e.State & DrawItemState.Selected) != 0 ? c.AccentText : c.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
}

/// <summary>Onay kutusu.</summary>
public class StudioCheckBox : CheckBox
{
    public StudioCheckBox() => SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

    public override Size GetPreferredSize(Size proposedSize) => OptionPainter.Measure(this);

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        var box = OptionPainter.PaintText(this, e.Graphics);
        Theme.FillBox(e.Graphics, box, LogicalToDeviceUnits(4), Checked && Enabled ? c.Accent : c.Surface, Checked && Enabled ? c.Accent : c.BorderStrong);
        if (!Checked) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Enabled ? c.AccentText : c.TextMuted, box.Width / 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        e.Graphics.DrawLines(pen, new[]
        {
            new PointF(box.X + box.Width * 0.27f, box.Y + box.Height * 0.52f),
            new PointF(box.X + box.Width * 0.44f, box.Y + box.Height * 0.69f),
            new PointF(box.X + box.Width * 0.74f, box.Y + box.Height * 0.33f),
        });
    }
}

/// <summary>Seçenek düğmesi. Appearance = Button ise seçiliyken dolu görünen düğme olur.</summary>
public class StudioRadioButton : RadioButton
{
    private bool _hover;

    public StudioRadioButton() => SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (Appearance != Appearance.Button) return OptionPainter.Measure(this);
        return new Size(TextRenderer.MeasureText(Text, Font).Width + LogicalToDeviceUnits(18), LogicalToDeviceUnits(30));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        if (Appearance == Appearance.Button)
        {
            e.Graphics.Clear(Parent?.BackColor ?? c.Bg);
            Theme.FillBox(e.Graphics, ClientRectangle, LogicalToDeviceUnits(6), Checked ? c.Accent : _hover ? c.Elevated : c.Surface, Checked ? c.Accent : c.BorderStrong);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Checked ? c.AccentText : c.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }
        var box = OptionPainter.PaintText(this, e.Graphics);
        Theme.FillBox(e.Graphics, box, box.Width / 2f, Checked ? c.Accent : c.Surface, Checked ? c.Accent : c.BorderStrong);
        if (!Checked) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float d = box.Width * 0.38f;
        using var dot = new SolidBrush(c.AccentText);
        e.Graphics.FillEllipse(dot, box.X + (box.Width - d) / 2, box.Y + (box.Height - d) / 2, d, d);
    }
}

/// <summary>Onay kutusu ve seçenek düğmesinin ortak ölçüsü ve yazısı.</summary>
internal static class OptionPainter
{
    private const int Box = 16, Gap = 7;

    public static Size Measure(ButtonBase b)
        => new(b.LogicalToDeviceUnits(Box + Gap + 2) + TextRenderer.MeasureText(b.Text, Theme.FontFor(b.Text, b.Font), Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width,
               Math.Max(b.LogicalToDeviceUnits(22), b.Font.Height + 2));

    /// <summary>Zemini ve yazıyı çizer, kutunun yerini döndürür.</summary>
    public static Rectangle PaintText(ButtonBase b, Graphics g)
    {
        var c = Theme.Colors;
        g.Clear(b.Parent?.BackColor ?? c.Bg);
        int s = b.LogicalToDeviceUnits(Box), x = s + b.LogicalToDeviceUnits(Gap);
        TextRenderer.DrawText(g, b.Text, Theme.FontFor(b.Text, b.Font), new Rectangle(x, 0, b.Width - x, b.Height), !b.Enabled ? c.TextMuted : b.Focused ? c.Text : c.TextSecondary,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        return new Rectangle(0, (b.Height - s) / 2, s, s);
    }
}

/// <summary>Sürgü. Aralık sıfırı içeriyorsa dolu kısım sıfırdan başlar (ör. -255..255).</summary>
public class StudioSlider : Control
{
    private int _value;

    public int Minimum { get; }
    public int Maximum { get; }

    public event EventHandler ValueChanged;

    public StudioSlider(int min, int max, int value)
    {
        Minimum = min;
        Maximum = Math.Max(min + 1, max);
        _value = Math.Clamp(value, Minimum, Maximum);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        AccessibleRole = AccessibleRole.Slider;
    }

    public int Value
    {
        get => _value;
        set
        {
            value = Math.Clamp(value, Minimum, Maximum);
            if (value == _value) return;
            _value = value;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private int Thumb => LogicalToDeviceUnits(14);
    private float ToX(int v) => Thumb / 2f + (float)(v - Minimum) / (Maximum - Minimum) * (Width - Thumb - 1);

    private void SetFromMouse(int x)
        => Value = Minimum + (int)Math.Round((x - Thumb / 2.0) / Math.Max(1, Width - Thumb - 1) * (Maximum - Minimum));

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value += Math.Sign(e.Delta);
        if (e is HandledMouseEventArgs h) h.Handled = true;
    }

    protected override bool IsInputKey(Keys keyData)
        => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int page = Math.Max(1, (Maximum - Minimum) / 20);
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Down: Value--; break;
            case Keys.Right or Keys.Up: Value++; break;
            case Keys.PageDown: Value -= page; break;
            case Keys.PageUp: Value += page; break;
            case Keys.Home: Value = Minimum; break;
            case Keys.End: Value = Maximum; break;
        }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? c.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cy = Height / 2f, track = LogicalToDeviceUnits(4);
        using (var back = new SolidBrush(c.BorderStrong))
        using (var path = Theme.RoundRect(new RectangleF(Thumb / 2f, cy - track / 2, Width - Thumb, track), track / 2))
            g.FillPath(back, path);

        Color accent = Enabled ? c.Accent : c.TextMuted;
        float from = ToX(Math.Clamp(0, Minimum, Maximum)), to = ToX(_value);
        using var fill = new SolidBrush(accent);
        if (Math.Abs(to - from) > 0.5f)
            g.FillRectangle(fill, Math.Min(from, to), cy - track / 2, Math.Abs(to - from), track);
        using var ring = new SolidBrush(Focused ? c.Text : c.Bg);
        g.FillEllipse(ring, to - Thumb / 2f, cy - Thumb / 2f, Thumb, Thumb);
        float d = Thumb - LogicalToDeviceUnits(3);
        g.FillEllipse(fill, to - d / 2, cy - d / 2, d, d);
    }
}

/// <summary>Satır listesi, temaya uygun kendi kaydırma çubuğuyla.</summary>
public class StudioList : Control
{
    private readonly List<string> _items = new();
    private int _top, _selected = -1, _grab = -1;

    public StudioList()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        MinimumSize = new Size(40, 40);
    }

    /// <summary>Seçili satır, yoksa -1.</summary>
    public int SelectedIndex => _selected;

    public void SetItems(IEnumerable<string> items)
    {
        _items.Clear();
        _items.AddRange(items);
        _selected = -1;
        ScrollTo(_top);
        Invalidate();
    }

    private int Pad => LogicalToDeviceUnits(6);
    private int RowHeight => Font.Height + LogicalToDeviceUnits(4);
    private int VisibleRows => Math.Max(1, (Height - 2 * Pad) / RowHeight);
    private int MaxTop => Math.Max(0, _items.Count - VisibleRows);

    private void ScrollTo(int top)
    {
        top = Math.Clamp(top, 0, MaxTop);
        if (top == _top) return;
        _top = top;
        Invalidate();
    }

    private void Select(int index)
    {
        if (_items.Count == 0) return;
        _selected = Math.Clamp(index, 0, _items.Count - 1);
        if (_selected < _top) ScrollTo(_selected);
        else if (_selected >= _top + VisibleRows) ScrollTo(_selected - VisibleRows + 1);
        Invalidate();
    }

    private Rectangle ScrollThumb()
    {
        int track = Height - 2 * Pad, h = Math.Max(LogicalToDeviceUnits(24), track * VisibleRows / Math.Max(1, _items.Count));
        int w = LogicalToDeviceUnits(6);
        return new Rectangle(Width - w - LogicalToDeviceUnits(4), Pad + (MaxTop == 0 ? 0 : (track - h) * _top / MaxTop), w, h);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); ScrollTo(_top); }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); ScrollTo(_top - 3 * Math.Sign(e.Delta)); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (MaxTop > 0 && e.X > Width - LogicalToDeviceUnits(16))
        {
            var thumb = ScrollThumb();
            _grab = e.Y >= thumb.Top && e.Y < thumb.Bottom ? e.Y - thumb.Top : thumb.Height / 2;
            DragThumb(e.Y);
            return;
        }
        int i = _top + (e.Y - Pad) / RowHeight;
        if (e.Y >= Pad && i < _items.Count) Select(i);
    }

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_grab >= 0) DragThumb(e.Y); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _grab = -1; }

    private void DragThumb(int y)
    {
        int free = Height - 2 * Pad - ScrollThumb().Height;
        if (free > 0) ScrollTo((int)Math.Round((double)(y - _grab - Pad) * MaxTop / free));
    }

    protected override bool IsInputKey(Keys keyData)
        => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int step = e.KeyCode switch { Keys.Up => -1, Keys.Down => 1, Keys.PageUp => -VisibleRows, Keys.PageDown => VisibleRows, _ => 0 };
        if (step != 0) Select(_selected + step);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = Theme.Colors;
        e.Graphics.Clear(Parent?.BackColor ?? c.Bg);
        Theme.FillBox(e.Graphics, ClientRectangle, LogicalToDeviceUnits(6), c.Surface, c.Border);
        int bar = MaxTop > 0 ? LogicalToDeviceUnits(14) : Pad;
        for (int i = _top; i < Math.Min(_items.Count, _top + VisibleRows); i++)
        {
            var row = new Rectangle(Pad, Pad + (i - _top) * RowHeight, Width - Pad - bar, RowHeight);
            if (i == _selected) Theme.FillBox(e.Graphics, row, LogicalToDeviceUnits(4), c.Accent, c.Accent);
            row.Inflate(-LogicalToDeviceUnits(4), 0);
            TextRenderer.DrawText(e.Graphics, _items[i], Theme.FontFor(_items[i], Font), row, i == _selected ? c.AccentText : c.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
        if (MaxTop > 0)
        {
            var thumb = ScrollThumb();
            Theme.FillBox(e.Graphics, thumb, thumb.Width / 2f, _grab >= 0 ? c.TextMuted : c.BorderStrong, _grab >= 0 ? c.TextMuted : c.BorderStrong);
        }
    }
}

/// <summary>
/// Pencere açılırken tüm kontrolleri dolaşır: satırları hizalar, sığmayan düğmeleri genişletir,
/// Windows'un kendi çizdiği yazı ve sayı kutularını temaya uydurur.
/// </summary>
internal static class ControlStyler
{
    public static void Prepare(Control root)
    {
        foreach (Control c in root.Controls)
        {
            switch (c)
            {
                case StudioButton b: b.FitText(); break;
                case SliderRow s: s.FitText(); break;
                case StudioComboBox cb: cb.ItemHeight = cb.LogicalToDeviceUnits(24); break;
                case Label l: UseFallbackFont(l); break;
                case MenuStrip m: m.Font = root.Font; break;
                case TextBox t: FrameInput(t); break;
                case NumericUpDown n: FrameInput(n); n.Controls[0].Paint += PaintArrows; break;
            }
            if (root is FlowLayoutPanel { FlowDirection: FlowDirection.LeftToRight }) AlignInRow(c);
            if (c is not (NumericUpDown or SliderRow)) Prepare(c);
        }
        Colorize(root);
    }

    /// <summary>Tema değişince yazı ve sayı kutularının renklerini yeniler.</summary>
    public static void Colorize(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is TextBox or NumericUpDown)
            {
                c.BackColor = Theme.Colors.Surface;
                c.ForeColor = Theme.Colors.Text;
            }
            else Colorize(c);
        }
    }

    /// <summary>Yazı değiştikçe, yazı tipinde olmayan işaret varsa Windows'unkine geçer.</summary>
    private static void UseFallbackFont(Label l)
    {
        var font = l.Font;
        void Update()
        {
            var next = Theme.FontFor(l.Text, font);
            if (!next.Equals(l.Font)) l.Font = next;
        }
        Update();
        l.TextChanged += (_, _) => Update();
    }

    /// <summary>Soldan sağa akan satırda kontroller dikeyde ortalanır.</summary>
    private static void AlignInRow(Control c)
    {
        int gap = c.LogicalToDeviceUnits(c is TextBox or NumericUpDown ? 8 : 4);
        c.Anchor = AnchorStyles.Left;
        int right = c is SliderRow or StudioCheckBox or StudioRadioButton { Appearance: Appearance.Normal } ? c.LogicalToDeviceUnits(10) : c.Margin.Right;
        c.Margin = new Padding(c.Margin.Left, gap, right, gap);
    }

    /// <summary>Kutunun kendi kenarlığı kaldırılır, çerçevesi arkasındaki panele çizilir.</summary>
    private static void FrameInput(Control c)
    {
        if (c is TextBox t)
        {
            t.BorderStyle = BorderStyle.None;
            t.AutoSize = false;
            t.Height = t.Font.Height;
        }
        else if (c is NumericUpDown n) n.BorderStyle = BorderStyle.None;
        int side = c.LogicalToDeviceUnits(9);
        c.Margin = new Padding(c.Margin.Left + side, c.Margin.Top, c.Margin.Right + side, c.Margin.Bottom);
        c.Parent.Paint += (_, e) =>
        {
            if (!c.Visible) return;
            var r = new Rectangle(c.Left, c.Top, c.Width, c.Font.Height);
            r.Inflate(c.LogicalToDeviceUnits(7), c.LogicalToDeviceUnits(5));
            Theme.FillBox(e.Graphics, r, c.LogicalToDeviceUnits(6), Theme.Colors.Surface, c.ContainsFocus ? Theme.Colors.Accent : Theme.Colors.BorderStrong);
        };
        c.Enter += (_, _) => c.Parent?.Invalidate();
        c.Leave += (_, _) => c.Parent?.Invalidate();
    }

    private static void PaintArrows(object sender, PaintEventArgs e)
    {
        var c = (Control)sender;
        e.Graphics.Clear(Theme.Colors.Surface);
        float size = c.LogicalToDeviceUnits(7);
        Theme.DrawChevron(e.Graphics, c.Width / 2f, c.Height * 0.27f, size, true, Theme.Colors.TextSecondary);
        Theme.DrawChevron(e.Graphics, c.Width / 2f, c.Height * 0.73f, size, false, Theme.Colors.TextSecondary);
    }
}
