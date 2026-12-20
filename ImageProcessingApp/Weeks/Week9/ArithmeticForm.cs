using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 notlarındaki "Uygulama": aritmetik operatörlerin hepsi (toplama, çıkarma, çarpma, bölme,
/// sabit ile işlemler, harmanlama) ve sınırı aşan değerler için seçenekler (kırp, başa sar, mutlak değer, normalize).
/// </summary>
public class ArithmeticForm : ToolForm
{
    private readonly PixelView _v1 = new(), _v2 = new(), _res = new();
    private readonly ComboBox _op = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly ComboBox _overflow = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly SliderRow _c = new("Sabit / oran x100", 0, 500, 150, 120) { Width = 450, Dock = DockStyle.None };
    private readonly Label _range = new() { AutoSize = true, Margin = new Padding(8, 8, 0, 0), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
    private RgbImage _img1, _img2;

    public ArithmeticForm(RgbImage input) : base("Hafta 9: Aritmetik Operatörler", input)
    {
        _op.Items.AddRange(new object[]
        {
            "Toplama: P1 + P2", "Çıkarma: P1 − P2", "Çarpma: P1 × P2", "Bölme: P1 / P2",
            "Sabit ekleme: P1 + C", "Sabit çıkarma: P1 − C", "Ölçekleme: P1 × C", "Sabite bölme: P1 / C",
            "Harmanlama: X·P1 + (1−X)·P2",
        });
        _op.SelectedIndex = 1;
        _overflow.Items.AddRange(new object[] { "Kırp (0 ve 255'te sabitle)", "Başa sar (−30 → 225, 280 → 25)", "Mutlak değer", "Normalize (en küçük → 0, en büyük → 255)" });
        _overflow.SelectedIndex = 2;

        var row = Ui.Flow();
        row.Controls.Add(Ui.Button("1. resmi aç...", (_, _) => Open(1), 110));
        row.Controls.Add(Ui.Button("2. resmi aç...", (_, _) => Open(2), 110));
        row.Controls.Add(new Label { Text = "İşlem:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row.Controls.Add(_op);
        row.Controls.Add(new Label { Text = "Sınır aşımı:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row.Controls.Add(_overflow);
        row.Controls.Add(_c);
        row.Controls.Add(_range);

        var t = Ui.Table("33%,33%,34%", "auto,auto,100%");
        t.Put(row, 0, 0, 3);
        t.Put(Ui.Caption("1. resim (P1)"), 0, 1);
        t.Put(Ui.Caption("2. resim (P2)"), 1, 1);
        t.Put(Ui.Caption("Sonuç (Q)"), 2, 1);
        t.Put(_v1, 0, 2);
        t.Put(_v2, 1, 2);
        t.Put(_res, 2, 2);
        Body.Controls.Add(t);

        _op.SelectedIndexChanged += (_, _) => Recompute();
        _overflow.SelectedIndexChanged += (_, _) => Recompute();
        _c.ValueChanged += (_, _) => Recompute();
        _res.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        _img1 = Source;
        // İkinci resim açılmadıysa örnek manzara kullanılır
        _img2 ??= Week8Samples.Landscape();
        _img2 = A9.Match(_img2, _img1);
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
        Set(_v1, _img1); Set(_v2, _img2);
        double c = _c.Value / 100.0;
        double constant = _c.Value / 2.0;   // sabit ekleme / çıkarma için 0..250
        var p = _op.SelectedIndex switch
        {
            0 => A9.Add(_img1, _img2),
            1 => A9.Subtract(_img1, _img2),
            2 => A9.Multiply(_img1, _img2),
            3 => A9.Divide(_img1, _img2),
            4 => A9.AddConstant(_img1, constant),
            5 => A9.AddConstant(_img1, -constant),
            6 => A9.Scale(_img1, c),
            7 => A9.DivideConstant(_img1, Math.Max(0.01, c)),
            _ => A9.Blend(_img1, _img2, Math.Min(1, c / 5 * 1.0)),
        };
        var (min, max) = p.Range();
        string param = _op.SelectedIndex switch
        {
            4 or 5 => $"C = {constant:0}",
            6 or 7 => $"C = {c:0.00}",
            8 => $"X = {Math.Min(1, c / 5):0.00}",
            _ => "",
        };
        _range.Text = $"{param}   Ham sonuç aralığı: {min:0} … {max:0}";
        ShowResult(_res, p.ToImage((Overflow)_overflow.SelectedIndex));
    }

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
