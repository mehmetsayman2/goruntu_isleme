using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using L = ImageProcessingApp.Weeks.Week10Algorithms;
using M8 = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week10;

/// <summary>
/// Hafta 10 - Uygulama 2 (maskeleme) ve slayt 26'daki ödev.
/// Hedef bölge fare ile siyaha boyanır (notlarda Paint ile yapılan işlem). Boyalı kopya ile orijinal karşılaştırılarak
/// maske (hedef = 255, dışı = 0) bulunur; resim AND maske ile sadece hedef kalır.
/// Ödev: aynı uygulama dışı bulanıklaştırarak veya hedefi büyüterek.
/// </summary>
public class MaskForm : ToolForm
{
    private readonly PixelView _paint = new() { Cursor = Cursors.Cross };
    private readonly PixelView _maskView = new(), _res = new();
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly SliderRow _brush = new("Fırça", 3, 80, 25, 50) { Width = 260, Dock = DockStyle.None };
    private readonly SliderRow _amount = new("Bulanıklık / büyütme", 1, 10, 4, 130) { Width = 330, Dock = DockStyle.None };
    private RgbImage _painted;
    private bool _drawing;

    public MaskForm(RgbImage input) : base("Hafta 10 - Uygulama 2: Maskeleme (AND), Dışı Bulanık, Hedef Büyük", input)
    {
        _mode.Items.AddRange(new object[]
        {
            "AND ile maskeleme (sadece hedef görünür)",
            "Hedefi vurgula (dışı 2 bit sağa kaydırılıp karartılır)",
            "Ödev: dış kısım bulanık",
            "Ödev: hedef bölgesi büyütülmüş",
        });
        _mode.SelectedIndex = 0;
        var row = Ui.Flow();
        row.Controls.Add(new Label { Text = "Gösterim:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row.Controls.Add(_mode);
        row.Controls.Add(_brush);
        row.Controls.Add(_amount);
        row.Controls.Add(Ui.Button("Boyamayı temizle", (_, _) => { _painted = Source.Clone(); Recompute(); }, 130));

        var t = Ui.Table("34%,33%,33%", "auto,auto,100%");
        t.Put(row, 0, 0, 3);
        t.Put(Ui.Caption("Hedefi fare ile siyaha boyayın"), 0, 1);
        t.Put(Ui.Caption("Maske (boyalı − orijinal farkı)"), 1, 1);
        t.Put(Ui.Caption("Sonuç"), 2, 1);
        t.Put(_paint, 0, 2);
        t.Put(_maskView, 1, 2);
        t.Put(_res, 2, 2);
        Body.Controls.Add(t);

        _mode.SelectedIndexChanged += (_, _) => Recompute();
        _amount.ValueChanged += (_, _) => Recompute();
        _paint.MouseDown += (_, e) => { _drawing = true; PaintAt(e.Location); };
        _paint.MouseMove += (_, e) => { if (_drawing) PaintAt(e.Location); };
        _paint.MouseUp += (_, _) => { _drawing = false; Recompute(); };
    }

    protected override void OnSourceChanged()
    {
        _painted = Source.Clone();
        // Başlangıç için ortada bir hedef boyanır
        PaintCircle(Source.Width * 2 / 3, Source.Height * 2 / 3, Math.Min(Source.Width, Source.Height) / 8);
        Recompute();
    }

    private void PaintAt(Point client)
    {
        if (!_paint.ClientToImage(client, out var p)) return;
        PaintCircle(p.X, p.Y, _brush.Value / 2);
        var old = _paint.Image; _paint.Image = _painted.ToBitmap(); old?.Dispose();
    }

    private void PaintCircle(int cx, int cy, int r)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (x >= 0 && y >= 0 && x < _painted.Width && y < _painted.Height && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    _painted.SetPixel(x, y, 0, 0, 0);
    }

    private void Recompute()
    {
        if (_painted == null) return;
        var old = _paint.Image; _paint.Image = _painted.ToBitmap(); old?.Dispose();
        var mask = L.PaintedMask(Source, _painted);
        // Orijinali zaten siyah olan pikseller boyanınca fark çıkmaz; kapama ile maske delikleri kapanır
        mask = M8.FillHoles(M8.Close(mask, StructElem.Square9, 2));
        var maskImg = L.MaskImage(mask);
        var oldM = _maskView.Image; _maskView.Image = maskImg.ToBitmap(); oldM?.Dispose();
        bool any = mask.Cast<bool>().Any(v => v);
        RgbImage res;
        switch (_mode.SelectedIndex)
        {
            case 1:
                res = L.Compose(Source, L.Shift(Source, -2, false), mask);
                break;
            case 2:
                int n = 3 + 2 * _amount.Value;
                res = L.Compose(Source, Filters.Apply(FilterKind.Gauss, Source, n), mask);
                break;
            case 3:
                res = any ? Zoom(mask, 1 + _amount.Value / 4.0) : Source;
                break;
            default:
                res = L.Combine(Source, maskImg, LogicOp.And);
                break;
        }
        ShowResult(_res, res);
        Info.Text = any ? "" : "Önce hedef bölgeyi boyayın.";
    }

    /// <summary>Hedefin çevreleyen dikdörtgeni büyütülüp hedefin merkezine yerleştirilir (dışı hafif karartılır).</summary>
    private RgbImage Zoom(bool[,] mask, double factor)
    {
        M8.Label(mask, out var blobs);
        var b = blobs.OrderByDescending(x => x.Area).First();
        var crop = Filters.Crop(Source, new Rectangle(b.MinX, b.MinY, b.Width, b.Height));
        int w = (int)(b.Width * factor), h = (int)(b.Height * factor);
        var big = M8.ResizeBilinear(crop, w, h);
        var res = L.Shift(Source, -1, false);
        int ox = (int)b.Cx - w / 2, oy = (int)b.Cy - h / 2;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int tx = ox + x, ty = oy + y;
                if (tx < 0 || ty < 0 || tx >= res.Width || ty >= res.Height) continue;
                bool border = x < 2 || y < 2 || x >= w - 2 || y >= h - 2;
                if (border) res.SetPixel(tx, ty, 255, 255, 0);
                else res.SetPixel(tx, ty, big.R[y, x], big.G[y, x], big.B[y, x]);
            }
        return res;
    }
}
