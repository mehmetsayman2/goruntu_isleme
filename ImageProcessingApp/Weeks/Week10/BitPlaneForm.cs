using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using L = ImageProcessingApp.Weeks.Week10Algorithms;

namespace ImageProcessingApp.Weeks.Week10;

/// <summary>
/// Hafta 10: Bit dilimleme (Uygulama 3), istenen bitleri bırakma (Ödev 3: 0. bit hariç hepsi) ve bit kaydırma (Ödev 4).
/// 8 onay kutusu bırakılacak bitleri seçer; maske ile AND yapılır, sonra ölçeklenir.
/// </summary>
public class BitPlaneForm : ToolForm
{
    private readonly PixelView _orig = new(), _res = new(), _diff = new();
    private readonly StudioCheckBox[] _bits = new StudioCheckBox[8];
    private readonly SliderRow _scale = new("Ölçek", 1, 255, 1, 50) { Width = 280, Dock = DockStyle.None };
    private readonly SliderRow _shift = new("Kaydırma (− sağa, + sola)", -7, 7, 0, 160) { Width = 380, Dock = DockStyle.None };
    private readonly StudioCheckBox _clamp = new() { Text = "Taşanı 255'te kırp", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly StudioCheckBox _rotate = new() { Text = "Dairesel kaydır", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly StudioCheckBox _gray = new() { Text = "Gri resimle çalış", AutoSize = true, Checked = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly Label _mask = new() { AutoSize = true, Margin = new Padding(10, 8, 0, 0), Font = Theme.Mono(10f) };
    private bool _busy;

    public BitPlaneForm(RgbImage input, int preset = 0) : base("Hafta 10: Bit Dilimleme, Bit Seçme ve Kaydırma", input)
    {
        var row1 = Ui.Flow();
        row1.Controls.Add(new Label { Text = "Bırakılacak bitler:", AutoSize = true, Margin = new Padding(6, 8, 4, 0) });
        for (int b = 7; b >= 0; b--)
        {
            _bits[b] = new StudioCheckBox { Text = b.ToString(), AutoSize = true, Checked = true, Margin = new Padding(2, 8, 0, 0) };
            _bits[b].CheckedChanged += (_, _) => { if (!_busy) Recompute(); };
            row1.Controls.Add(_bits[b]);
        }
        row1.Controls.Add(_mask);
        row1.Controls.Add(Ui.Button("Sadece 7. bit (eşik 128)", (_, _) => Preset(1 << 7, 1), 150));
        row1.Controls.Add(Ui.Button("Sadece 0. bit x255", (_, _) => Preset(1, 255), 125));
        row1.Controls.Add(Ui.Button("0. bit hariç hepsi (Ödev 3)", (_, _) => Preset(0xFE, 1), 165));
        row1.Controls.Add(Ui.Button("Hepsi", (_, _) => Preset(0xFF, 1), 70));
        var row2 = Ui.Flow();
        row2.Controls.AddRange(new Control[] { _scale, _shift, _clamp, _rotate, _gray });

        var t = Ui.Table("33%,33%,34%", "auto,auto,auto,100%");
        t.Put(row1, 0, 0, 3);
        t.Put(row2, 0, 1, 3);
        t.Put(Ui.Caption("Orijinal"), 0, 2);
        t.Put(Ui.Caption("Sonuç"), 1, 2);
        t.Put(Ui.Caption("Fark |orijinal − sonuç| (görünür olması için x16)"), 2, 2);
        t.Put(_orig, 0, 3);
        t.Put(_res, 1, 3);
        t.Put(_diff, 2, 3);
        Body.Controls.Add(t);

        foreach (var s in new[] { _scale, _shift }) s.ValueChanged += (_, _) => Recompute();
        foreach (var c in new[] { _clamp, _rotate, _gray }) c.CheckedChanged += (_, _) => Recompute();
        _res.PixelHover += ShowPixelInfo;
        if (preset == 3) Load += (_, _) => Preset(0xFE, 1);
        if (preset == 4) Load += (_, _) => _shift.Value = 1;
    }

    private void Preset(int mask, int scale)
    {
        _busy = true;
        for (int b = 0; b < 8; b++) _bits[b].Checked = (mask >> b & 1) == 1;
        _busy = false;
        _scale.Value = scale;
        Recompute();
    }

    protected override void OnSourceChanged() => Recompute();

    private void Recompute()
    {
        if (Source == null) return;
        var src = _gray.Checked ? Ops.ToGray(Source) : Source;
        var old = _orig.Image; _orig.Image = src.ToBitmap(); old?.Dispose();
        int mask = 0;
        for (int b = 0; b < 8; b++) if (_bits[b].Checked) mask |= 1 << b;
        _mask.Text = $"maske = {Convert.ToString(mask, 2).PadLeft(8, '0')} = {mask}";
        var res = L.KeepBits(src, mask, _scale.Value);
        if (_shift.Value != 0) res = L.Shift(res, _shift.Value, _clamp.Checked, _rotate.Checked);
        var diff = new RgbImage(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                diff.SetPixel(x, y, RgbImage.Clamp(Math.Abs(src.R[y, x] - res.R[y, x]) * 16), RgbImage.Clamp(Math.Abs(src.G[y, x] - res.G[y, x]) * 16), RgbImage.Clamp(Math.Abs(src.B[y, x] - res.B[y, x]) * 16));
        var oldD = _diff.Image; _diff.Image = diff.ToBitmap(); oldD?.Dispose();
        int v = 173;
        int rv = (v & mask) * _scale.Value;
        Info.Text = $"Örnek: {v} = {Convert.ToString(v, 2).PadLeft(8, '0')} → AND {mask} = {v & mask}, x{_scale.Value} = {Math.Min(255, rv)}" +
                    (_shift.Value != 0 ? $", kaydırma {(_shift.Value > 0 ? "<<" : ">>")} {Math.Abs(_shift.Value)}" : "");
        ShowResult(_res, res);
    }
}
