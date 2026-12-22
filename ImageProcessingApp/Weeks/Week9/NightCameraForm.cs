using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 1: Gece görüş kamerası.
/// a) Her pikselin R, G, B değerine sürgü ile ayarlanan sabit bir sayı eklenir (toplama operatörü).
/// b) En küçük renk değeri sürgüdeki değere (varsayılan 100), en büyüğü 255'e gelecek şekilde normalize edilir.
/// </summary>
public class NightCameraForm : CameraToolForm
{
    private readonly PixelView _orig = new();
    private readonly PixelView _result = new();
    private readonly StudioRadioButton _add = new() { Text = "a) Sabit ekle", AutoSize = true, Checked = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioRadioButton _norm = new() { Text = "b) Normalize (en küçük → alt sınır, en büyük → 255)", AutoSize = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioCheckBox _clip = new() { Text = "Uç değerlerin %1'ini yok say", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
    private readonly SliderRow _constant = new("Eklenen sabit", 0, 200, 90, 100) { Width = 380, Dock = DockStyle.None };
    private readonly SliderRow _low = new("Alt sınır", 0, 250, 100, 100) { Width = 380, Dock = DockStyle.None };

    public NightCameraForm(RgbImage input) : base("Hafta 9 - Ödev 1: Gece Görüş Kamerası", input)
    {
        Options.Controls.AddRange(new Control[] { _add, _constant, _norm, _low, _clip });
        _add.CheckedChanged += (_, _) => Reprocess();
        _clip.CheckedChanged += (_, _) => Reprocess();
        _constant.ValueChanged += (_, _) => Reprocess();
        _low.ValueChanged += (_, _) => Reprocess();

        var t = Ui.Table("50%,50%", "auto,100%");
        t.Put(Ui.Caption("Kamera görüntüsü"), 0, 0);
        t.Put(Ui.Caption("Gece görüşü"), 1, 0);
        t.Put(_orig, 0, 1);
        t.Put(_result, 1, 1);
        Views.Controls.Add(t);
        _orig.PixelHover += ShowPixelInfo;
    }

    protected override string SyntheticName => "karanlık sokak";
    protected override RgbImage SyntheticFrame(int t) => Week9Samples.Night(t);

    protected override void ProcessFrame(RgbImage frame)
    {
        var old = _orig.Image;
        _orig.Image = frame.ToBitmap();
        old?.Dispose();
        var res = _add.Checked
            ? A9.AddConstant(frame, _constant.Value).ToImage(Overflow.Clamp)
            : A9.NormalizeRange(frame, _low.Value, 255, _clip.Checked ? 1 : 0);
        ShowResult(_result, res);
        if (!Running)
            Info.Text = $"Ortalama parlaklık: önce {A9.Mean(frame):0}, sonra {A9.Mean(res):0}";
    }
}
