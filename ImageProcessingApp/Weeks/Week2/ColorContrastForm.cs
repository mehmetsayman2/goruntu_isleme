using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 5: Renkli resimde kontrast.
///  a) Her kanalın histogramından (sol tık alt, sağ tık üst) 6 sınır değeri seçilip kanal kanal germe.
///  b) Ders notundaki hazır formül: F = 259(C+255) / (255(259-C)), yeni = F(eski-128)+128.
/// İki sonuç orijinal ile yan yana karşılaştırılır.
/// </summary>
public class ColorContrastForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _own = new();
    private readonly PixelView _formula = new();
    private readonly HistogramView[] _hists =
    {
        new() { BarColor = Color.Red }, new() { BarColor = Color.LimeGreen }, new() { BarColor = Color.DodgerBlue },
    };
    private readonly TextBox[] _lo = new TextBox[3];
    private readonly TextBox[] _hi = new TextBox[3];
    private readonly SliderRow _c = new("Formül C değeri", -255, 255, 60, 120);
    private RgbImage _formulaImg;

    public ColorContrastForm(RgbImage input) : base("Hafta 2 - Ödev 5: Renkli Resimde Kontrast", input)
    {
        string[] names = { "R", "G", "B" };
        var t = Ui.Table("33.3%,33.3%,33.4%", "auto,55%,auto,45%,auto,auto");
        t.Put(Ui.Caption("Orijinal"), 0, 0);
        t.Put(Ui.Caption("a) Kanal kanal histogram germe"), 1, 0);
        t.Put(Ui.Caption("b) Hazır formül"), 2, 0);
        t.Put(_original, 0, 1);
        t.Put(_own, 1, 1);
        t.Put(_formula, 2, 1);

        var flow = Ui.Flow();
        for (int i = 0; i < 3; i++)
        {
            int ch = i;
            t.Put(Ui.Caption($"{names[i]} histogramı (sol tık: alt, sağ tık: üst)"), i, 2);
            t.Put(_hists[i], i, 3);
            _lo[i] = Ui.LabeledBox(flow, names[i] + "1:", 40);
            _hi[i] = Ui.LabeledBox(flow, names[i] + "2:", 40);
            _lo[i].Text = "0"; _hi[i].Text = "255";
            _hists[i].ValueClicked += (v, button) =>
            {
                if (button == MouseButtons.Left) _lo[ch].Text = v.ToString();
                else if (button == MouseButtons.Right) _hi[ch].Text = v.ToString();
                UpdateMarkers();
            };
        }
        flow.Controls.Add(Ui.Button("Kontrast Uygula", (_, _) => ApplyOwn()));
        flow.Controls.Add(Ui.Button("Otomatik Sınır (%1)", (_, _) => AutoLimits()));
        t.Put(flow, 0, 4, 3);
        t.Put(_c, 0, 5, 3);
        Body.Controls.Add(t);

        foreach (var v in new[] { _original, _own, _formula }) v.PixelHover += ShowPixelInfo;
        _c.ValueChanged += (_, _) => ApplyFormula();
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _hists[0].SetHistogram(Ops.Histogram(Source.R));
        _hists[1].SetHistogram(Ops.Histogram(Source.G));
        _hists[2].SetHistogram(Ops.Histogram(Source.B));
        AutoLimits();
        ApplyFormula();
    }

    private void AutoLimits()
    {
        for (int i = 0; i < 3; i++)
        {
            var (lo, hi) = Week2Algorithms.PercentileRange(_hists[i].Histogram, 0.01);
            _lo[i].Text = lo.ToString();
            _hi[i].Text = hi.ToString();
        }
        UpdateMarkers();
        ApplyOwn();
    }

    private void UpdateMarkers()
    {
        for (int i = 0; i < 3; i++)
        {
            int lo = Ui.ParseInt(_lo[i], 0), hi = Ui.ParseInt(_hi[i], 255);
            _hists[i].TransferLine = (lo, hi);
            _hists[i].SetMarkers((lo, Color.White), (hi, Color.White));
        }
    }

    private void ApplyOwn()
    {
        var luts = new byte[3][];
        for (int i = 0; i < 3; i++)
        {
            int lo = Ui.ParseInt(_lo[i], 0), hi = Ui.ParseInt(_hi[i], 255);
            if (lo == hi) hi = Math.Min(255, lo + 1);
            luts[i] = Week2Algorithms.StretchLut(lo, hi);   // her kanal kendi sınırlarıyla
        }
        var img = Ops.ApplyLut(Source, luts[0], luts[1], luts[2]);
        var bmp = img.ToBitmap();
        _own.Image?.Dispose();
        _own.Image = bmp;
        ResultBitmap = bmp;
    }

    private void ApplyFormula()
    {
        var lut = Week2Algorithms.ContrastFormulaLut(_c.Value);
        _formulaImg = Ops.ApplyLut(Source, lut);
        var bmp = _formulaImg.ToBitmap();
        _formula.Image?.Dispose();
        _formula.Image = bmp;
    }
}
