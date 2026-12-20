using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>Hafta 2 - Ödev 1: Sürgü ile dinamik parlaklık.</summary>
public class BrightnessForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new();
    private readonly HistogramView _histOriginal = new() { BarColor = Color.Silver };
    private readonly HistogramView _histResult = new();
    private readonly SliderRow _brightness = new("Parlaklık", -255, 255, 0);

    public BrightnessForm(RgbImage input) : base("Hafta 2 - Ödev 1: Parlaklık", input)
    {
        var t = Ui.Table("50%,50%", "auto,70%,30%,auto");
        t.Put(Ui.Caption("Orijinal Resim"), 0, 0);
        t.Put(Ui.Caption("Yeni Resim"), 1, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        t.Put(_histOriginal, 0, 2);
        t.Put(_histResult, 1, 2);
        t.Put(_brightness, 0, 3, 2);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _brightness.ValueChanged += (_, _) => UpdateResult();   // sürgü hareket ettikçe
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _histOriginal.SetHistogram(Ops.GrayHistogram(Source));
        UpdateResult();
    }

    private void UpdateResult()
    {
        var img = Week2Algorithms.Brightness(Source, _brightness.Value);
        ShowResult(_result, img);
        _histResult.SetHistogram(Ops.GrayHistogram(img));
    }
}
