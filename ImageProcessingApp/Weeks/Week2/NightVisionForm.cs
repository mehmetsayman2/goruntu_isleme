using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 9: Gece görüş algoritması.
///  1) Kontrast sınırları sürüklenerek ayarlanır (alt / üst).
///  2) Histogramın ortasından bir nokta kaydırılır: koyu renkler açılır, açıklar birbirine yaklaşır.
///  3) Resme tıklanan bölgede ışık artırılır.
///  4) "Otomatik" düğmesi tüm ayarları resmin histogramından hesaplar.
/// </summary>
public class NightVisionForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new() { Cursor = Cursors.Cross };
    private readonly HistogramView _histOriginal = new();
    private readonly HistogramView _histResult = new() { BarColor = Color.LimeGreen };
    private readonly SliderRow _lo = new("Alt sınır", 0, 255, 0);
    private readonly SliderRow _hi = new("Üst sınır", 0, 255, 255);
    private readonly SliderRow _midIn = new("Orta nokta (giriş)", 1, 254, 128, 130);
    private readonly SliderRow _midOut = new("Orta nokta (çıkış)", 1, 254, 128, 130);
    private readonly SliderRow _radius = new("Işık yarıçapı", 10, 600, 150, 130);
    private readonly SliderRow _amount = new("Işık artışı %", 0, 300, 0, 130);
    private readonly StudioCheckBox _green = new() { Text = "Yeşil gece görüş tonu", AutoSize = true, Margin = new Padding(6, 8, 12, 0) };
    private Point? _lightCenter;
    private bool _suspend;

    public NightVisionForm(RgbImage input) : base("Hafta 2 - Ödev 9: Gece Görüş", input)
    {
        var t = Ui.Table("50%,50%", "auto,55%,45%,auto,auto,auto,auto");
        t.Put(Ui.Caption("Karanlık (orijinal) resim"), 0, 0);
        t.Put(Ui.Caption("Gece görüş sonucu (ışık için tıklayın)"), 1, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        t.Put(_histOriginal, 0, 2);
        t.Put(_histResult, 1, 2);
        t.Put(_lo, 0, 3);
        t.Put(_hi, 0, 4);
        t.Put(_midIn, 1, 3);
        t.Put(_midOut, 1, 4);
        t.Put(_radius, 0, 5);
        t.Put(_amount, 1, 5);
        var flow = Ui.Flow();
        flow.Controls.Add(Ui.Button("Otomatik", (_, _) => Auto()));
        flow.Controls.Add(Ui.Button("Sıfırla", (_, _) => ResetAll()));
        flow.Controls.Add(_green);
        t.Put(flow, 0, 6, 2);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _result.PixelClick += (p, b) =>
        {
            if (b != MouseButtons.Left) return;
            _lightCenter = p;
            if (_amount.Value == 0) _amount.Value = 80;
            UpdateResult();
        };
        foreach (var s in new[] { _lo, _hi, _midIn, _midOut, _radius, _amount }) s.ValueChanged += (_, _) => UpdateResult();
        _green.CheckedChanged += (_, _) => UpdateResult();
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _histOriginal.SetHistogram(Ops.GrayHistogram(Source));
        _lightCenter = null;
        Auto();
    }

    private void ResetAll()
    {
        _suspend = true;
        _lo.Value = 0; _hi.Value = 255; _midIn.Value = 128; _midOut.Value = 128; _amount.Value = 0;
        _lightCenter = null;
        _suspend = false;
        UpdateResult();
    }

    /// <summary>
    /// Otomatik ayar: histogramın %0.5'lik uçları kontrast sınırı olur. Germeden sonra
    /// piksellerin ortanca (medyan) değeri 128'e taşınır; böylece karanlık resim ortalama
    /// parlaklığa gelir ve renkler birbirinden uzaklaşır.
    /// </summary>
    private void Auto()
    {
        var hist = _histOriginal.Histogram;
        var (lo, hi) = Week2Algorithms.PercentileRange(hist, 0.005);

        long total = 0; foreach (int c in hist) total += c;
        long sum = 0; int median = 0;
        for (int v = 0; v < 256; v++) { sum += hist[v]; if (sum >= total / 2) { median = v; break; } }
        int medianAfter = Week2Algorithms.StretchLut(lo, hi)[median];

        _suspend = true;
        _lo.Value = lo; _hi.Value = hi;
        _midIn.Value = Math.Clamp(medianAfter, 1, 254);
        _midOut.Value = 128;
        _suspend = false;
        UpdateResult();
    }

    private void UpdateResult()
    {
        if (_suspend) return;
        var lut = Week2Algorithms.NightLut(_lo.Value, _hi.Value, _midIn.Value, _midOut.Value);
        var img = Week2Algorithms.NightVision(Source, lut, _lightCenter, _radius.Value, _amount.Value, _green.Checked);
        ShowResult(_result, img);
        _histResult.SetHistogram(Ops.GrayHistogram(img));
        _histOriginal.SetMarkers((_lo.Value, Color.Cyan), (_hi.Value, Color.Cyan));
        _histResult.SetMarkers((_midOut.Value, Color.DeepSkyBlue));
    }
}
