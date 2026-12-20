using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using L = ImageProcessingApp.Weeks.Week10Algorithms;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week10;

/// <summary>
/// Hafta 10: iki resim arasında veya resim ile sabit sayı arasında AND, OR, XOR, NAND, NOR, XNOR, NOT.
/// Gri değerlerle (8 bit) veya siyah-beyaza çevrilmiş resimlerle çalışır.
/// Uygulama 1 (kesişim / hareket eden cisim), Uygulama 3 (OR ile grafik ekleme, XOR karşılaştırması) ve Uygulama 4 (sabit ile AND).
/// </summary>
public class LogicForm : ToolForm
{
    private readonly PixelView _v1 = new(), _v2 = new(), _res = new();
    private readonly ComboBox _op = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly ComboBox _with = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly CheckBox _bw = new() { Text = "Siyah-beyaza çevir", AutoSize = true, Margin = new Padding(10, 8, 0, 0) };
    private readonly CheckBox _invert = new() { Text = "Önce tersini al (NOT)", AutoSize = true, Margin = new Padding(10, 8, 0, 0) };
    private readonly SliderRow _thr = new("Eşik", 0, 255, 150, 50) { Width = 250, Dock = DockStyle.None };
    private readonly SliderRow _const = new("Sabit sayı", 0, 255, 15, 80) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _scale = new("Ölçek", 1, 255, 10, 60) { Width = 280, Dock = DockStyle.None };
    private readonly Label _example = new() { AutoSize = true, Margin = new Padding(10, 8, 0, 0), Font = new Font("Consolas", 9.5f) };
    private RgbImage _img1, _img2;
    private bool _loaded;

    public LogicForm(RgbImage input, int preset = 0) : base("Hafta 10: Mantıksal Operatörler", input)
    {
        _op.Items.AddRange(new object[] { "AND", "OR", "XOR", "NAND", "NOR", "XNOR", "NOT (1. resim)" });
        _with.Items.AddRange(new object[] { "İkinci resim ile", "Sabit sayı ile" });
        _op.SelectedIndex = 0;
        _with.SelectedIndex = 0;

        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("1. resmi aç...", (_, _) => Open(1), 110));
        row1.Controls.Add(Ui.Button("2. resmi aç...", (_, _) => Open(2), 110));
        row1.Controls.Add(Ui.Button("Örnek: duran + hareket eden cisim", (_, _) => { _img1 = Week10Samples.TwoObjects(false); _img2 = Week10Samples.TwoObjects(true); Recompute(); }, 230));
        row1.Controls.Add(Ui.Button("Örnek: resim + grafik", (_, _) => { _img1 = Source; _img2 = Week10Samples.Graph(Source.Width, Source.Height); Recompute(); }, 150));
        row1.Controls.Add(new Label { Text = "İşlem:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row1.Controls.Add(_op);
        row1.Controls.Add(_with);
        var row2 = Ui.Flow();
        row2.Controls.AddRange(new Control[] { _bw, _thr, _invert, _const, _scale, _example });

        var t = Ui.Table("33%,33%,34%", "auto,auto,auto,100%");
        t.Put(row1, 0, 0, 3);
        t.Put(row2, 0, 1, 3);
        t.Put(Ui.Caption("1. resim (işlenmiş giriş)"), 0, 2);
        t.Put(Ui.Caption("2. resim (işlenmiş giriş)"), 1, 2);
        t.Put(Ui.Caption("Sonuç"), 2, 2);
        t.Put(_v1, 0, 3);
        t.Put(_v2, 1, 3);
        t.Put(_res, 2, 3);
        Body.Controls.Add(t);

        _op.SelectedIndexChanged += (_, _) => Recompute();
        _with.SelectedIndexChanged += (_, _) => Recompute();
        _bw.CheckedChanged += (_, _) => Recompute();
        _invert.CheckedChanged += (_, _) => Recompute();
        foreach (var s in new[] { _thr, _const, _scale }) s.ValueChanged += (_, _) => Recompute();
        _res.PixelHover += ShowPixelInfo;
        _v1.PixelHover += ShowPixelInfo;

        // Hazır ayarlar: 1 = Uygulama 1 (kesişim), 2 = Uygulama 4 (sabit ile AND)
        if (preset == 1)
        {
            _img1 = Week10Samples.TwoObjects(false); _img2 = Week10Samples.TwoObjects(true);
            _bw.Checked = true; _invert.Checked = true; _thr.Value = 150;
        }
        else if (preset == 2) { _with.SelectedIndex = 1; }
    }

    protected override void OnSourceChanged()
    {
        // İlk açılışta hazır örnek varsa korunur; sonra "Resim Aç" her zaman 1. resmi değiştirir
        if (_img1 == null || _loaded) _img1 = Source;
        _loaded = true;
        _img2 ??= Week10Samples.Graph(_img1.Width, _img1.Height);
        Recompute();
    }

    private void Open(int which)
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var bmp = new Bitmap(dlg.FileName);
        var img = Ops.LimitSize(RgbImage.FromBitmap(bmp), MaxSide);
        if (which == 1) _img1 = img; else _img2 = img;
        Recompute();
    }

    private RgbImage Prepare(RgbImage img)
    {
        if (_bw.Checked) img = L.BlackWhite(img, _thr.Value);
        if (_invert.Checked) img = L.Not(img);
        return img;
    }

    private void Recompute()
    {
        if (_img1 == null) return;
        var a = Prepare(_img1);
        Set(_v1, a);
        RgbImage res;
        bool constant = _with.SelectedIndex == 1;
        _const.Enabled = _scale.Enabled = constant;
        if (_op.SelectedIndex == 6)
        {
            res = L.Not(a);
            _example.Text = "NOT 100 = 155 (0110 0100 → 1001 1011)";
            Set(_v2, new RgbImage(8, 8));
        }
        else if (constant)
        {
            var op = (LogicOp)_op.SelectedIndex;
            res = L.WithConstant(a, op, _const.Value, _scale.Value);
            int sample = 173;
            _example.Text = $"ör: {sample} {L.Name(op)} {_const.Value} = {L.Apply(op, sample, _const.Value)}  ({Bin(sample)} {L.Name(op)} {Bin(_const.Value)} = {Bin(L.Apply(op, sample, _const.Value))}), x{_scale.Value}";
            Set(_v2, new RgbImage(8, 8));
        }
        else
        {
            if (_img2 == null) return;
            var b = Prepare(A9.Match(_img2, _img1));
            Set(_v2, b);
            var op = (LogicOp)_op.SelectedIndex;
            res = L.Combine(a, b, op);
            _example.Text = $"127 {L.Name(op)} 128 = {L.Apply(op, 127, 128)},  127 {L.Name(op)} 126 = {L.Apply(op, 127, 126)}";
        }
        ShowResult(_res, res);
    }

    private static string Bin(int v) => Convert.ToString(v, 2).PadLeft(8, '0');

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
