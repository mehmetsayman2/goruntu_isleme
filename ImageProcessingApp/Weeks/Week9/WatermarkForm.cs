using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 8: Resim üzerine ayarlanabilir, çapraz ve saydam yazı.
/// Yazı önce siyah zemine beyaz olarak (döndürülmüş) çizilip 0..1 maske yapılır, sonra harmanlama ile eklenir:
/// sonuç = (1 − α·maske)·resim + α·maske·renk.
/// </summary>
public class WatermarkForm : ToolForm
{
    private readonly PixelView _view = new();
    private readonly TextBox _text = new() { Text = "GÖRÜNTÜ İŞLEME", Width = 220, Margin = new Padding(0, 5, 8, 0) };
    private readonly SliderRow _size = new("Yazı boyutu", 8, 160, 48, 80) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _opacity = new("Saydamlık %", 0, 100, 35, 85) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _angle = new("Açı (°)", -90, 90, -30, 60) { Width = 280, Dock = DockStyle.None };
    private readonly StudioCheckBox _diagonal = new() { Text = "Köşegen açısı (otomatik)", AutoSize = true, Checked = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly StudioCheckBox _tile = new() { Text = "Döşe (tekrarla)", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private Color _color = Color.White;
    private readonly StudioButton _colorButton;

    public WatermarkForm(RgbImage input) : base("Hafta 9 - Ödev 8: Çapraz ve Saydam Yazı", input)
    {
        _colorButton = Ui.Button("Renk...", (_, _) => PickColor(), 80);
        _colorButton.Swatch = _color;
        var row = Ui.Flow();
        row.Controls.Add(new Label { Text = "Yazı:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row.Controls.Add(_text);
        row.Controls.AddRange(new Control[] { _size, _opacity, _angle, _diagonal, _tile, _colorButton });
        var t = Ui.Table("100%", "auto,100%");
        t.Put(row, 0, 0);
        t.Put(_view, 0, 1);
        Body.Controls.Add(t);

        _text.TextChanged += (_, _) => Recompute();
        foreach (var s in new[] { _size, _opacity, _angle }) s.ValueChanged += (_, _) => Recompute();
        _angle.ValueChanged += (_, _) => { if (_angle.ContainsFocus) _diagonal.Checked = false; };
        _diagonal.CheckedChanged += (_, _) => Recompute();
        _tile.CheckedChanged += (_, _) => Recompute();
        _view.PixelHover += ShowPixelInfo;
    }

    private void PickColor()
    {
        using var dlg = new ColorDialog { Color = _color };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _color = dlg.Color;
        _colorButton.Swatch = _color;
        _colorButton.Invalidate();
        Recompute();
    }

    protected override void OnSourceChanged() => Recompute();

    private void Recompute()
    {
        if (Source == null || string.IsNullOrEmpty(_text.Text)) { if (Source != null) ShowResult(_view, Source); return; }
        float angle = _diagonal.Checked
            ? (float)(-Math.Atan2(Source.Height, Source.Width) * 180 / Math.PI)   // sol alttan sağ üste köşegen
            : _angle.Value;
        if (_diagonal.Checked && _angle.Value != (int)Math.Round(angle)) { _angle.Value = (int)Math.Round(angle); }
        var mask = Week9Draw.TextMask(Source.Width, Source.Height, _text.Text, _size.Value, angle, _tile.Checked);
        ShowResult(_view, A9.BlendMask(Source, mask, (_color.R, _color.G, _color.B), _opacity.Value / 100.0));
    }
}
