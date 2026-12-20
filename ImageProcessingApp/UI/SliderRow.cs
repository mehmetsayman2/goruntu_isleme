namespace ImageProcessingApp.UI;

/// <summary>Başlık + sürgü (TrackBar) + değer etiketi.</summary>
public class SliderRow : UserControl
{
    private readonly TrackBar _bar;
    private readonly Label _value;

    public event EventHandler ValueChanged;

    public SliderRow(string caption, int min, int max, int value, int captionWidth = 110)
    {
        Height = 34;
        Dock = DockStyle.Fill;
        Margin = new Padding(2);

        var cap = new Label { Text = caption, Dock = DockStyle.Left, Width = captionWidth, TextAlign = ContentAlignment.MiddleLeft };
        _value = new Label { Dock = DockStyle.Right, Width = 44, TextAlign = ContentAlignment.MiddleRight };
        _bar = new TrackBar
        {
            Dock = DockStyle.Fill,
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            TickStyle = TickStyle.None,
            AutoSize = false,
            Height = 30,
            SmallChange = 1,
            LargeChange = Math.Max(1, (max - min) / 20),
        };
        _value.Text = _bar.Value.ToString();
        _bar.ValueChanged += (_, _) =>
        {
            _value.Text = _bar.Value.ToString();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };

        Controls.Add(_bar);
        Controls.Add(_value);
        Controls.Add(cap);
    }

    public int Value
    {
        get => _bar.Value;
        set => _bar.Value = Math.Clamp(value, _bar.Minimum, _bar.Maximum);
    }

    public int Minimum => _bar.Minimum;
    public int Maximum => _bar.Maximum;
}
