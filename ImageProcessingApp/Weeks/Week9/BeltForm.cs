using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;
using M8 = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 4 ve Ödev 7: Işığı değişen bant üzerinde ürünü zeminden ayırma (siyah-beyaz çıktı).
/// Basit yöntem: |kare − arka plan| &gt; eşik.
/// Işığa dayanıklı yöntem: genel ışık oranı (kazanç) bulunur, arka plan bu oranla ölçeklenir, bağıl fark eşiklenir;
/// yavaş değişen gölgeler için arka plan, ürün olmayan piksellerde sürekli güncellenir.
/// Tek resimle çalışmak için (Ödev 4: mum ışığında kağıt fotoğrafı) "Arka plan resmi aç" kullanılır.
/// </summary>
public class BeltForm : CameraToolForm
{
    private readonly PixelView _frameView = new(), _bgView = new(), _maskView = new();
    private readonly StudioRadioButton _simple = new() { Text = "Basit: fark + sabit eşik", AutoSize = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly StudioRadioButton _robust = new() { Text = "Işığa dayanıklı: oran + bağıl fark + güncelleme", AutoSize = true, Checked = true, Margin = new Padding(6, 8, 0, 0) };
    private readonly SliderRow _thr = new("Eşik", 1, 150, 40, 60) { Width = 260, Dock = DockStyle.None };
    private readonly SliderRow _ratio = new("Bağıl fark %", 3, 60, 15, 90) { Width = 280, Dock = DockStyle.None };
    private readonly SliderRow _alpha = new("Güncelleme %", 0, 50, 15, 90) { Width = 280, Dock = DockStyle.None };
    private double[,] _bg;
    private bool _bgFromFile;

    public BeltForm(RgbImage input) : base("Hafta 9 - Ödev 4 / 7: Değişen Işıkta Ürünü Zeminden Ayırma", input)
    {
        Options.Controls.Add(Ui.Button("Arka planı yakala (boş bant)", (_, _) => { if (CurrentFrame != null) { _bg = A9.Gray(CurrentFrame); _bgFromFile = false; Reprocess(); } }, 190));
        Options.Controls.Add(Ui.Button("Arka plan resmi aç...", (_, _) => OpenBackground(), 150));
        Options.Controls.AddRange(new Control[] { _simple, _thr, _robust, _ratio, _alpha });
        _simple.CheckedChanged += (_, _) => Reprocess();
        foreach (var s in new[] { _thr, _ratio, _alpha }) s.ValueChanged += (_, _) => Reprocess();

        var t = Ui.Table("33%,33%,34%", "auto,100%");
        t.Put(Ui.Caption("Kamera / resim"), 0, 0);
        t.Put(Ui.Caption("Arka plan (güncellenen)"), 1, 0);
        t.Put(Ui.Caption("Siyah-beyaz çıktı (YSA girişi)"), 2, 0);
        t.Put(_frameView, 0, 1);
        t.Put(_bgView, 1, 1);
        t.Put(_maskView, 2, 1);
        Views.Controls.Add(t);
        _frameView.PixelHover += ShowPixelInfo;
    }

    protected override string SyntheticName => "ışığı değişen bant";
    protected override RgbImage SyntheticFrame(int t) => Week9Samples.Belt(t);

    protected override void OnSourceRestarted()
    {
        if (!_bgFromFile) _bg = null;
    }

    private void OpenBackground()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter, Title = "Boş zemin (arka plan) resmi" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var bmp = new Bitmap(dlg.FileName);
        var img = Ops.LimitSize(RgbImage.FromBitmap(bmp), MaxSide);
        if (CurrentFrame != null) img = A9.Match(img, CurrentFrame);
        _bg = A9.Gray(img);
        _bgFromFile = true;
        Reprocess();
    }

    protected override void ProcessFrame(RgbImage frame)
    {
        var g = A9.Gray(frame);
        if (_bg == null || _bg.GetLength(0) != g.GetLength(0) || _bg.GetLength(1) != g.GetLength(1))
            _bg = (double[,])g.Clone();   // ilk kare arka plan kabul edilir (bant boşken başlatın)
        bool[,] mask;
        string info;
        if (_simple.Checked)
        {
            mask = A9.Clean(A9.DiffMask(g, _bg, _thr.Value), 1);
            info = "Basit fark";
        }
        else
        {
            mask = A9.RobustMask(g, _bg, _ratio.Value / 100.0, out double gain);
            // Arka plan, ışık oranına bölünmüş kareyle güncellenir (ürün pikselleri hariç)
            if (Running && _alpha.Value > 0)
            {
                var norm = new double[g.GetLength(0), g.GetLength(1)];
                for (int y = 0; y < norm.GetLength(0); y++) for (int x = 0; x < norm.GetLength(1); x++) norm[y, x] = g[y, x] / Math.Max(0.05, gain);
                A9.UpdateBackground(_bg, norm, M8.Dilate(mask, StructElem.Square9), _alpha.Value / 100.0);
            }
            info = $"Genel ışık oranı (kazanç): {gain:0.00}";
        }
        Set(_frameView, frame);
        Set(_bgView, A9.FromGray(_bg));
        int count = mask.Cast<bool>().Count(v => v);
        ShowResult(_maskView, M8.MaskImage(mask));
        Info.Text = $"{info}   Ürün pikselleri: {count}";
    }

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
