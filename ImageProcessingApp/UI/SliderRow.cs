namespace ImageProcessingApp.UI;

/// <summary>Başlık + sürgü + değer.</summary>
public class SliderRow : UserControl
{
    private readonly StudioSlider _bar;
    private readonly string _caption;
    private readonly Font _valueFont = Theme.Mono(9f);
    private int _captionWidth;

    public event EventHandler ValueChanged;

    public SliderRow(string caption, int min, int max, int value, int captionWidth = 110)
    {
        _caption = caption;
        _captionWidth = captionWidth;
        Height = 32;
        Dock = DockStyle.Fill;
        Margin = new Padding(4, 2, 4, 2);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _bar = new StudioSlider(min, max, value) { AccessibleName = caption };
        _bar.ValueChanged += (_, _) =>
        {
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };
        Controls.Add(_bar);
    }

    public int Value
    {
        get => _bar.Value;
        set => _bar.Value = value;
    }

    public int Minimum => _bar.Minimum;
    public int Maximum => _bar.Maximum;

    /// <summary>Verilen başlık genişliğini ekran ölçeğine çevirir; yazı sığmıyorsa genişletir.</summary>
    public void FitText()
    {
        _captionWidth = Math.Max(LogicalToDeviceUnits(_captionWidth),
            TextRenderer.MeasureText(_caption, Theme.FontFor(_caption, Font)).Width + LogicalToDeviceUnits(6));
        PerformLayout();
    }

    private int ValueWidth => LogicalToDeviceUnits(50);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        _bar?.SetBounds(_captionWidth, 0, Math.Max(20, Width - _captionWidth - ValueWidth), Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var color = Enabled ? Theme.Colors.Text : Theme.Colors.TextMuted;
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(e.Graphics, _caption, Theme.FontFor(_caption, Font), new Rectangle(0, 0, _captionWidth, Height), color, flags | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, _bar.Value.ToString(), _valueFont, new Rectangle(Width - ValueWidth, 0, ValueWidth, Height), color, flags | TextFormatFlags.Right);
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
}
