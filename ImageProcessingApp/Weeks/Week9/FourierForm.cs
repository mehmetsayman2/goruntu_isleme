using System.Numerics;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Araştırma 2: Fourier dönüşümü (FFT ile genlik spektrumu), frekans filtreleri,
/// logaritma operatörü ve histogram eşitleme.
/// </summary>
public class FourierForm : ToolForm
{
    private readonly PixelView _orig = new(), _spec = new(), _res = new();
    private readonly Label _specCaption = Ui.Caption("Genlik spektrumu (log ölçek)");
    private readonly Label _resCaption = Ui.Caption("Sonuç");
    private readonly ComboBox _op = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
    private readonly ComboBox _filter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly SliderRow _cutoff = new("Kesim yarıçapı", 1, 128, 30, 100) { Width = 360, Dock = DockStyle.None };
    private Complex[,] _freq;

    public FourierForm(RgbImage input) : base("Hafta 9 - Araştırma 2: Fourier, Logaritma, Histogram Eşitleme, Frekans Filtresi", input)
    {
        _op.Items.AddRange(new object[] { "Fourier dönüşümü + frekans filtresi", "Logaritma operatörü", "Histogram eşitleme" });
        _op.SelectedIndex = 0;
        _filter.Items.AddRange(new object[] { "İdeal alçak geçiren", "İdeal yüksek geçiren", "Butterworth alçak geçiren", "Butterworth yüksek geçiren", "Gauss alçak geçiren", "Gauss yüksek geçiren" });
        _filter.SelectedIndex = 2;

        var row = Ui.Flow();
        row.Controls.Add(new Label { Text = "İşlem:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row.Controls.Add(_op);
        row.Controls.Add(new Label { Text = "Filtre:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row.Controls.Add(_filter);
        row.Controls.Add(_cutoff);

        var t = Ui.Table("33%,33%,34%", "auto,auto,100%");
        t.Put(row, 0, 0, 3);
        t.Put(Ui.Caption("Orijinal"), 0, 1);
        t.Put(_specCaption, 1, 1);
        t.Put(_resCaption, 2, 1);
        t.Put(_orig, 0, 2);
        t.Put(_spec, 1, 2);
        t.Put(_res, 2, 2);
        Body.Controls.Add(t);

        _op.SelectedIndexChanged += (_, _) => Recompute();
        _filter.SelectedIndexChanged += (_, _) => Recompute();
        _cutoff.ValueChanged += (_, _) => Recompute();
        _orig.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        _freq = null;
        var old = _orig.Image; _orig.Image = Source.ToBitmap(); old?.Dispose();
        Recompute();
    }

    private void Recompute()
    {
        if (Source == null) return;
        Cursor = Cursors.WaitCursor;
        switch (_op.SelectedIndex)
        {
            case 1:
                _specCaption.Text = "Histogram (önce)";
                SetBitmap(_spec, HistogramPainter.ToBitmap(Ops.GrayHistogram(Source), Color.Gray, "Önce"));
                var log = A9.LogOperator(Source);
                _resCaption.Text = "Logaritma: Q = c·log(1 + P)";
                ShowResult(_res, log);
                break;
            case 2:
                var eq = A9.HistogramEqualize(Source);
                _specCaption.Text = "Histogram (sonra)";
                SetBitmap(_spec, HistogramPainter.ToBitmap(Ops.GrayHistogram(eq), Color.Gray, "Eşitlemeden sonra"));
                _resCaption.Text = "Histogram eşitleme (parlaklık kanalı)";
                ShowResult(_res, eq);
                break;
            default:
                _freq ??= A9.ToFrequency(Source, 256);
                var (img, spec) = A9.ApplyFrequencyFilter(_freq, (A9.FreqFilter)_filter.SelectedIndex, _cutoff.Value);
                _specCaption.Text = "Filtrelenmiş spektrum (log ölçek, merkez = 0 frekans)";
                SetBitmap(_spec, spec.ToBitmap());
                _resCaption.Text = "Ters Fourier dönüşümü (256x256 gri)";
                ShowResult(_res, img);
                break;
        }
        Cursor = Cursors.Default;
    }

    private static void SetBitmap(PixelView v, Bitmap bmp)
    {
        var old = v.Image;
        v.Image = bmp;
        old?.Dispose();
    }
}
