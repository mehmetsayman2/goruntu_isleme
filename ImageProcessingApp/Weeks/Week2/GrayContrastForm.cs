using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 4: Gri resimde histogram üzerinden kontrast artırma.
/// Histograma sol tıklama → X1, sağ tıklama → X2. "Kontrast Uygula" ile [X1, X2] → [0, 255].
/// Tıklanan x koordinatı grafik genişliğine göre 0..255'e ölçeklenir (HistogramView.XToValue).
/// </summary>
public class GrayContrastForm : ToolForm
{
    private readonly PixelView _original = new();
    private readonly PixelView _result = new();
    private readonly HistogramView _histOriginal = new();
    private readonly HistogramView _histResult = new();
    private readonly TextBox _x1, _x2, _y1, _y2;
    private RgbImage _gray;

    public GrayContrastForm(RgbImage input) : base("Hafta 2 - Ödev 4: Gri Resimde Kontrast Artırma", input)
    {
        var t = Ui.Table("50%,50%", "auto,55%,auto,45%,auto");
        t.Put(Ui.Caption("Orijinal Resim"), 0, 0);
        t.Put(Ui.Caption("Kontrast Uygulanmış Resim"), 1, 0);
        t.Put(_original, 0, 1);
        t.Put(_result, 1, 1);
        t.Put(Ui.Caption("Histogram (Sol tık: X1, Sağ tık: X2)"), 0, 2);
        t.Put(Ui.Caption("Yeni Histogram"), 1, 2);
        t.Put(_histOriginal, 0, 3);
        t.Put(_histResult, 1, 3);

        var flow = Ui.Flow();
        _x1 = Ui.LabeledBox(flow, "X1:");
        _x2 = Ui.LabeledBox(flow, "X2:");
        _y1 = Ui.LabeledBox(flow, "Y1:");
        _y2 = Ui.LabeledBox(flow, "Y2:");
        _x1.Text = "0"; _x2.Text = "255"; _y1.Text = "0"; _y2.Text = "255";
        flow.Controls.Add(Ui.Button("Kontrast Uygula", (_, _) => Apply()));
        flow.Controls.Add(Ui.Button("Otomatik Sınır (%1)", (_, _) =>
        {
            var (lo, hi) = Week2Algorithms.PercentileRange(_histOriginal.Histogram, 0.01);
            _x1.Text = lo.ToString(); _x2.Text = hi.ToString();
            UpdateMarkers();
        }));
        t.Put(flow, 0, 4, 2);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _histOriginal.ValueClicked += (v, button) =>
        {
            if (button == MouseButtons.Left) _x1.Text = v.ToString();
            else if (button == MouseButtons.Right) _x2.Text = v.ToString();
            UpdateMarkers();
        };
    }

    protected override void OnSourceChanged()
    {
        _gray = Ops.ToGray(Source);
        _original.Image = _gray.ToBitmap();
        _histOriginal.SetHistogram(Ops.Histogram(_gray.R));
        UpdateMarkers();
        Apply();
    }

    private void UpdateMarkers()
    {
        int x1 = Ui.ParseInt(_x1, 0), x2 = Ui.ParseInt(_x2, 255);
        _histOriginal.TransferLine = (x1, x2);
        _histOriginal.SetMarkers((x1, Color.Cyan), (x2, Color.Cyan));
    }

    private void Apply()
    {
        int x1 = Ui.ParseInt(_x1, 0), x2 = Ui.ParseInt(_x2, 255);
        int y1 = Ui.ParseInt(_y1, 0), y2 = Ui.ParseInt(_y2, 255);
        if (x1 == x2) { StudioMessage.Show(this, "X1 ve X2 farklı olmalı."); return; }
        var img = Ops.ApplyLut(_gray, Week2Algorithms.StretchLut(x1, x2, y1, y2));
        ShowResult(_result, img);
        _histResult.SetHistogram(Ops.Histogram(img.R));
        Info.Text = $"Kontrast: [{Math.Min(x1, x2)}, {Math.Max(x1, x2)}] → [{y1}, {y2}]";
    }
}
