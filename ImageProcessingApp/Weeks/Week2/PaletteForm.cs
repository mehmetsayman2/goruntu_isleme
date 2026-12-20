using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 10: Kişiye özel renk paleti.
/// Ortadaki alanda yatayda ton (H), dikeyde doygunluk (S) değişir. Yandaki şerit seçilen rengin
/// açıktan koyuya tonlarını (L) gösterir. H, S ve L birlikte 16 milyon rengin hepsine ulaşır.
/// "Bu rengi kaydet" seçilen rengi soldaki kutulara ekler.
/// </summary>
public class PaletteForm : Form
{
    private const int FieldW = 360, FieldH = 300, StripW = 28;
    private readonly PictureBox _field = new() { Width = FieldW, Height = FieldH, Cursor = Cursors.Cross, Margin = new Padding(8) };
    private readonly PictureBox _strip = new() { Width = StripW, Height = FieldH, Cursor = Cursors.Hand, Margin = new Padding(8) };
    private readonly Panel _preview = new() { Width = 90, Height = 60, BorderStyle = BorderStyle.FixedSingle };
    private readonly TextBox _r, _g, _b, _h, _s, _l;
    private readonly Panel[] _slots = new Panel[48];
    private double _hue = 120, _sat = 0.6, _light = 0.5;
    private int _nextSlot;

    public PaletteForm()
    {
        Text = "Hafta 2 - Ödev 10: Kişiye Özel Renk Paleti";
        Width = 900;
        Height = 520;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        // Sol: özel renk kutuları (6 x 8)
        var custom = new TableLayoutPanel { ColumnCount = 6, RowCount = 8, Width = 6 * 30, Height = 8 * 30, Margin = new Padding(8) };
        for (int i = 0; i < _slots.Length; i++)
        {
            var p = new Panel { Width = 24, Height = 24, Margin = new Padding(3), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand };
            p.Click += (_, _) => { if (p.Tag is Color c) SelectColor(c); };
            _slots[i] = p;
            custom.Controls.Add(p, i % 6, i / 6);
        }
        var left = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Dock = DockStyle.Left };
        left.Controls.Add(new Label { Text = "Özel renkler:", AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
        left.Controls.Add(custom);
        left.Controls.Add(Ui.Button("16 milyon rengin hepsi...", (_, _) => ShowAllColors(), 180));

        // Orta: ton/doygunluk alanı ve açıklık şeridi
        _field.Image = Week2Algorithms.HueSaturationField(FieldW, FieldH).ToBitmap();
        _field.MouseDown += FieldMouse;
        _field.MouseMove += FieldMouse;
        _field.Paint += (_, e) =>
        {
            int x = (int)(_hue / 360 * FieldW), y = (int)((1 - _sat) * (FieldH - 1));
            e.Graphics.DrawLine(Pens.Black, x - 8, y, x - 3, y); e.Graphics.DrawLine(Pens.Black, x + 3, y, x + 8, y);
            e.Graphics.DrawLine(Pens.Black, x, y - 8, x, y - 3); e.Graphics.DrawLine(Pens.Black, x, y + 3, x, y + 8);
        };
        _strip.MouseDown += StripMouse;
        _strip.MouseMove += StripMouse;
        _strip.Paint += (_, e) =>
        {
            int y = (int)((1 - _light) * (FieldH - 1));
            e.Graphics.FillPolygon(Brushes.Black, new[] { new Point(StripW - 1, y), new Point(StripW - 8, y - 5), new Point(StripW - 8, y + 5) });
            e.Graphics.FillPolygon(Brushes.White, new[] { new Point(0, y), new Point(7, y - 5), new Point(7, y + 5) });
        };

        var center = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Dock = DockStyle.Fill };
        center.Controls.Add(_field);
        center.Controls.Add(_strip);

        // Alt: önizleme ve değerler
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 80, Padding = new Padding(8) };
        bottom.Controls.Add(_preview);
        _r = Ui.LabeledBox(bottom, "Kırmızı:", 40, true);
        _g = Ui.LabeledBox(bottom, "Yeşil:", 40, true);
        _b = Ui.LabeledBox(bottom, "Mavi:", 40, true);
        _h = Ui.LabeledBox(bottom, "Ton:", 40, true);
        _s = Ui.LabeledBox(bottom, "Doy.:", 40, true);
        _l = Ui.LabeledBox(bottom, "Açıklık:", 40, true);
        bottom.Controls.Add(Ui.Button("Bu rengi kaydet", (_, _) => SaveColor(), 140));

        Controls.Add(center);
        Controls.Add(left);
        Controls.Add(bottom);

        UpdateColor();
    }

    private void FieldMouse(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _hue = Math.Clamp(e.X, 0, FieldW - 1) * 360.0 / FieldW;
        _sat = 1 - Math.Clamp(e.Y, 0, FieldH - 1) / (double)(FieldH - 1);
        if (_light <= 0.02 || _light >= 0.98) _light = 0.5;   // tamamen siyah/beyazda ton görünmez
        UpdateColor();
    }

    private void StripMouse(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _light = 1 - Math.Clamp(e.Y, 0, FieldH - 1) / (double)(FieldH - 1);
        UpdateColor();
    }

    private Color Current
    {
        get
        {
            var (r, g, b) = ColorSpace.HslToRgb(_hue, _sat, _light);
            return Color.FromArgb(r, g, b);
        }
    }

    private void UpdateColor()
    {
        var old = _strip.Image;
        _strip.Image = Week2Algorithms.LightnessStrip(_hue, _sat, StripW, FieldH).ToBitmap();
        old?.Dispose();
        var c = Current;
        _preview.BackColor = c;
        _r.Text = c.R.ToString(); _g.Text = c.G.ToString(); _b.Text = c.B.ToString();
        _h.Text = ((int)_hue).ToString(); _s.Text = ((int)(_sat * 240)).ToString(); _l.Text = ((int)(_light * 240)).ToString();
        _field.Invalidate();
        _strip.Invalidate();
    }

    private void SelectColor(Color c)
    {
        (_hue, _sat, _light) = ColorSpace.RgbToHsl(c.R, c.G, c.B);
        UpdateColor();
    }

    private void SaveColor()
    {
        var c = Current;
        var slot = _slots[_nextSlot];
        slot.BackColor = c;
        slot.Tag = c;
        _nextSlot = (_nextSlot + 1) % _slots.Length;
    }

    private void ShowAllColors()
    {
        Cursor = Cursors.WaitCursor;
        var img = Week2Algorithms.AllColors();
        Cursor = Cursors.Default;
        new ViewerForm(new ImageResult("16.777.216 rengin hepsi (4096x4096)", img)).Show(this);
    }
}
