using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 2 (renkli): R, G, B kanallarının her biri için ayrı histogram ve iki sürgü.
/// Kanal değeri kendi sürgüleri arasındaysa kendi renginde gösterilir, değilse 0 olur.
/// </summary>
public class ColorThresholdForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new();
    private readonly HistogramView[] _hists =
    {
        new() { BarColor = Color.Red }, new() { BarColor = Color.LimeGreen }, new() { BarColor = Color.DodgerBlue },
    };
    private readonly SliderRow[] _lo = new SliderRow[3];
    private readonly SliderRow[] _hi = new SliderRow[3];

    public ColorThresholdForm(RgbImage input) : base("Hafta 2 - Ödev 2: Eşikleme (Renkli)", input)
    {
        string[] names = { "Kırmızı", "Yeşil", "Mavi" };
        var main = Ui.Table("100%", "55%,45%");
        var images = Ui.Table("50%,50%", "auto,100%");
        images.Put(Ui.Caption("Orijinal Resim"), 0, 0);
        images.Put(Ui.Caption("Eşiklenmiş Resim"), 1, 0);
        images.Put(_original, 0, 1);
        images.Put(_result, 1, 1);
        var hists = Ui.Table("33.3%,33.3%,33.4%", "auto,100%,auto,auto");
        for (int i = 0; i < 3; i++)
        {
            _lo[i] = new SliderRow("Alt", 0, 255, 50, 40);
            _hi[i] = new SliderRow("Üst", 0, 255, 200, 40);
            hists.Put(Ui.Caption(names[i] + " kanal histogramı"), i, 0);
            hists.Put(_hists[i], i, 1);
            hists.Put(_lo[i], i, 2);
            hists.Put(_hi[i], i, 3);
            _lo[i].ValueChanged += (_, _) => UpdateResult();
            _hi[i].ValueChanged += (_, _) => UpdateResult();
        }
        main.Put(images, 0, 0);
        main.Put(hists, 0, 1);
        Body.Controls.Add(main);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _hists[0].SetHistogram(Ops.Histogram(Source.R));
        _hists[1].SetHistogram(Ops.Histogram(Source.G));
        _hists[2].SetHistogram(Ops.Histogram(Source.B));
        UpdateResult();
    }

    private void UpdateResult()
    {
        for (int i = 0; i < 3; i++)
            _hists[i].SetMarkers((_lo[i].Value, Color.White), (_hi[i].Value, Color.White));
        ShowResult(_result, Week2Algorithms.ColorThreshold(Source,
            _lo[0].Value, _hi[0].Value, _lo[1].Value, _hi[1].Value, _lo[2].Value, _hi[2].Value));
    }
}
