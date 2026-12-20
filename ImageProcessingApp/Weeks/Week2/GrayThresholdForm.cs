using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 2 (gri): Histogramın altındaki iki sürgü ile eşikleme.
/// Gri değeri iki sürgü arasında olan pikseller gösterilir, diğerleri siyah olur.
/// </summary>
public class GrayThresholdForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new();
    private readonly HistogramView _hist = new();
    private readonly SliderRow _lo = new("Alt sınır", 0, 255, 50);
    private readonly SliderRow _hi = new("Üst sınır", 0, 255, 200);
    private readonly ListBox _counts = new() { Font = new Font("Consolas", 8.5f), IntegralHeight = false };
    private RgbImage _gray;

    public GrayThresholdForm(RgbImage input) : base("Hafta 2 - Ödev 2: Eşikleme (Gri)", input)
    {
        var t = Ui.Table("40%,40%,20%", "auto,55%,45%,auto,auto");
        t.Put(Ui.Caption("Gri Resim"), 0, 0);
        t.Put(Ui.Caption("Eşiklenmiş Resim"), 1, 0);
        t.Put(Ui.Caption("Renk değerleri"), 2, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        t.Put(_hist, 0, 2, 2);
        t.Put(_lo, 0, 3, 2);
        t.Put(_hi, 0, 4, 2);
        t.Put(_counts, 2, 1, 1, 4);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _lo.ValueChanged += (_, _) => UpdateResult();
        _hi.ValueChanged += (_, _) => UpdateResult();
    }

    protected override void OnSourceChanged()
    {
        _gray = Ops.ToGray(Source);
        _original.Image = _gray.ToBitmap();
        var h = Ops.Histogram(_gray.R);
        _hist.SetHistogram(h);

        _counts.BeginUpdate();
        _counts.Items.Clear();
        long total = 0;
        for (int v = 0; v < 256; v++) { _counts.Items.Add($"Renk: {v,3} = {h[v]}"); total += h[v]; }
        _counts.Items.Add($"Hatalı Piksel = {_gray.Width * _gray.Height - total}");
        _counts.EndUpdate();

        UpdateResult();
    }

    private void UpdateResult()
    {
        _hist.SetMarkers((_lo.Value, Color.Red), (_hi.Value, Color.Red));
        ShowResult(_result, Week2Algorithms.GrayThreshold(_gray, _lo.Value, _hi.Value));
    }
}
