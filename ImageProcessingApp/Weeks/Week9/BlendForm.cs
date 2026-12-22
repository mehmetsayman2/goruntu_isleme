using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 3: İki resmi farklı ölçeklerle toplama.
/// a) Ölçekler sürgü ile elle, b) ortalamalardan otomatik (k = 130 / ortalama), c) ham toplam + normalizasyon.
/// Her yöntemde 255'e ulaşan (beyazlamış) piksel oranı gösterilir.
/// </summary>
public class BlendForm : ToolForm
{
    private readonly PixelView _v1 = new(), _v2 = new(), _res = new();
    private readonly StudioRadioButton _manual = new() { Text = "a) Elle ölçek", AutoSize = true, Checked = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioRadioButton _auto = new() { Text = "b) Otomatik ölçek", AutoSize = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioRadioButton _norm = new() { Text = "c) Ham toplam + normalizasyon", AutoSize = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioRadioButton _clamp = new() { Text = "Ham toplam (255'te kırp)", AutoSize = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly SliderRow _k1 = new("1. resim ölçeği x100", 0, 300, 180, 140) { Width = 420, Dock = DockStyle.None };
    private readonly SliderRow _k2 = new("2. resim ölçeği x100", 0, 300, 60, 140) { Width = 420, Dock = DockStyle.None };
    private readonly Label _stats = new() { AutoSize = true, Margin = new Padding(8, 8, 0, 0), Font = Theme.Sans(9.5f, FontStyle.Bold) };
    private RgbImage _img1, _img2;

    public BlendForm(RgbImage input) : base("Hafta 9 - Ödev 3: İki Resmi Ölçekli Toplama", input)
    {
        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("1. resmi aç...", (_, _) => Open(1), 110));
        row1.Controls.Add(Ui.Button("2. resmi aç...", (_, _) => Open(2), 110));
        row1.Controls.Add(Ui.Button("Örnek: koyu + açık resim", (_, _) => Sample(), 170));
        row1.Controls.AddRange(new Control[] { _manual, _auto, _norm, _clamp });
        var row2 = Ui.Flow();
        row2.Controls.AddRange(new Control[] { _k1, _k2, _stats });

        var t = Ui.Table("33%,33%,34%", "auto,auto,auto,100%");
        t.Put(row1, 0, 0, 3);
        t.Put(row2, 0, 1, 3);
        t.Put(Ui.Caption("1. resim"), 0, 2);
        t.Put(Ui.Caption("2. resim"), 1, 2);
        t.Put(Ui.Caption("Toplam"), 2, 2);
        t.Put(_v1, 0, 3);
        t.Put(_v2, 1, 3);
        t.Put(_res, 2, 3);
        Body.Controls.Add(t);

        foreach (var r in new[] { _manual, _auto, _norm, _clamp }) r.CheckedChanged += (_, _) => { if (r.Checked) Recompute(); };
        _k1.ValueChanged += (_, _) => { if (_manual.Checked) Recompute(); };
        _k2.ValueChanged += (_, _) => { if (_manual.Checked) Recompute(); };
        _v1.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        if (_img1 == null) { Sample(); return; }
        _img1 = Source;
        _img2 = A9.Match(_img2, _img1);
        Recompute();
    }

    private void Sample()
    {
        // Koyu resim: açık resmin 0.35 katı; açık resim: manzara
        _img1 = A9.Scale(Source, 0.35).ToImage();
        _img2 = A9.Match(Week8Samples.Landscape(), _img1);
        Recompute();
    }

    private void Open(int which)
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var bmp = new Bitmap(dlg.FileName);
        var img = Ops.LimitSize(RgbImage.FromBitmap(bmp), MaxSide);
        if (which == 1) { _img1 = img; _img2 = A9.Match(_img2, _img1); }
        else _img2 = A9.Match(img, _img1);
        Recompute();
    }

    private void Recompute()
    {
        if (_img1 == null || _img2 == null) return;
        Swap(_v1, _img1); Swap(_v2, _img2);
        double m1 = A9.Mean(_img1), m2 = A9.Mean(_img2);
        RgbImage res;
        string how;
        if (_auto.Checked)
        {
            var (k1, k2) = A9.AutoScales(_img1, _img2);
            res = A9.AddScaled(_img1, k1, _img2, k2).ToImage();
            how = $"otomatik k1 = 130/{m1:0} = {k1:0.00}, k2 = 130/{m2:0} = {k2:0.00}";
        }
        else if (_norm.Checked)
        {
            var sum = A9.Add(_img1, _img2);
            var (min, max) = sum.Range();
            res = sum.ToImage(Overflow.Normalize);
            how = $"ham toplam aralığı {min:0}…{max:0} → 0…255";
        }
        else if (_clamp.Checked)
        {
            res = A9.Add(_img1, _img2).ToImage(Overflow.Clamp);
            how = "ham toplam, 255 üstü 255";
        }
        else
        {
            double k1 = _k1.Value / 100.0, k2 = _k2.Value / 100.0;
            res = A9.AddScaled(_img1, k1, _img2, k2).ToImage();
            how = $"k1 = {k1:0.00}, k2 = {k2:0.00}";
        }
        double white = Saturated(res);
        _stats.Text = $"Ortalamalar: {m1:0} ve {m2:0}   |   {how}   |   sonuç ort. {A9.Mean(res):0}, beyazlamış piksel %{white:0.0}";
        ShowResult(_res, res);
    }

    private static double Saturated(RgbImage img)
    {
        int n = 0;
        for (int y = 0; y < img.Height; y++) for (int x = 0; x < img.Width; x++) if (img.R[y, x] == 255 || img.G[y, x] == 255 || img.B[y, x] == 255) n++;
        return 100.0 * n / (img.Width * img.Height);
    }

    private static void Swap(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
