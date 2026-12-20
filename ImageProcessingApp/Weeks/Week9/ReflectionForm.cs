using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;
using M8 = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 11: Camdaki yansımayı kaldırma.
/// 1. resim: oda ışığı kapalı (camdan dışarısı net, oda karanlık). 2. resim: ışık açık (oda aydınlık, camda yansıma).
/// Işık açıkken cam = dışarısı + yansıma olduğu için yansıma = 2. resim − 1. resim.
/// Pencere bölgesi 1. resimde parlak kalan yerlerden bulunur (veya fare ile dikdörtgen çizilir);
/// pencere içinde 1. resim, dışında 2. resim alınarak birleştirilir.
/// </summary>
public class ReflectionForm : ToolForm
{
    private readonly PixelView _off = new(), _on = new() { Cursor = Cursors.Cross }, _refl = new(), _res = new();
    private readonly SliderRow _thr = new("Pencere eşiği", 1, 200, 20, 90) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _gain = new("Dışarı parlaklığı x100", 50, 300, 100, 130) { Width = 340, Dock = DockStyle.None };
    private readonly SliderRow _feather = new("Kenar yumuşatma", 0, 10, 2, 110) { Width = 300, Dock = DockStyle.None };
    private readonly Label _state = new() { AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private RgbImage _imgOff, _imgOn;
    private Rectangle? _manual;
    private Point _dragStart;
    private bool _dragging;

    public ReflectionForm(RgbImage input) : base("Hafta 9 - Ödev 11: Camdaki Yansımayı Kaldırma", input)
    {
        var row = Ui.Flow();
        row.Controls.Add(Ui.Button("Işık kapalı resmi aç...", (_, _) => Open(false), 150));
        row.Controls.Add(Ui.Button("Işık açık resmi aç...", (_, _) => Open(true), 150));
        row.Controls.Add(Ui.Button("Örnek oda", (_, _) => { _imgOff = Week9Samples.Room(false); _imgOn = Week9Samples.Room(true); _manual = null; Recompute(); }, 90));
        row.Controls.Add(Ui.Button("Otomatik pencere", (_, _) => { _manual = null; Recompute(); }, 120));
        row.Controls.AddRange(new Control[] { _thr, _gain, _feather, _state });

        var t = Ui.Table("25%,25%,25%,25%", "auto,auto,100%");
        t.Put(row, 0, 0, 4);
        t.Put(Ui.Caption("1) Işık kapalı"), 0, 1);
        t.Put(Ui.Caption("2) Işık açık (sürükleyerek pencere seçilebilir)"), 1, 1);
        t.Put(Ui.Caption("Yansıma = 2 − 1 (pencere sınırı kırmızı)"), 2, 1);
        t.Put(Ui.Caption("Sonuç: aydınlık oda, yansımasız cam"), 3, 1);
        t.Put(_off, 0, 2);
        t.Put(_on, 1, 2);
        t.Put(_refl, 2, 2);
        t.Put(_res, 3, 2);
        Body.Controls.Add(t);

        foreach (var s in new[] { _thr, _gain, _feather }) s.ValueChanged += (_, _) => Recompute();
        _on.MouseDown += (_, e) => { if (_on.ClientToImage(e.Location, out var p)) { _dragStart = p; _dragging = true; } };
        _on.MouseUp += (_, e) =>
        {
            if (!_dragging) return;
            _dragging = false;
            if (!_on.ClientToImage(e.Location, out var p)) return;
            var r = Rectangle.FromLTRB(Math.Min(p.X, _dragStart.X), Math.Min(p.Y, _dragStart.Y), Math.Max(p.X, _dragStart.X), Math.Max(p.Y, _dragStart.Y));
            if (r.Width > 4 && r.Height > 4) { _manual = r; Recompute(); }
        };
        _on.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        if (_imgOff == null) { _imgOff = Week9Samples.Room(false); _imgOn = Week9Samples.Room(true); }
        Recompute();
    }

    private void Open(bool on)
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter, Title = on ? "Oda ışığı açıkken çekilen resim" : "Oda ışığı kapalıyken çekilen resim" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var bmp = new Bitmap(dlg.FileName);
        var img = Ops.LimitSize(RgbImage.FromBitmap(bmp), MaxSide);
        if (on) _imgOn = _imgOff != null ? A9.Match(img, _imgOff) : img;
        else { _imgOff = img; if (_imgOn != null) _imgOn = A9.Match(_imgOn, _imgOff); }
        _manual = null;
        Recompute();
    }

    private void Recompute()
    {
        if (_imgOff == null || _imgOn == null) return;
        bool[,] window;
        if (_manual is Rectangle r)
        {
            window = new bool[_imgOff.Height, _imgOff.Width];
            for (int y = r.Top; y <= r.Bottom && y < _imgOff.Height; y++) for (int x = r.Left; x <= r.Right && x < _imgOff.Width; x++) window[y, x] = true;
            _state.Text = "Pencere: elle seçildi";
        }
        else
        {
            window = A9.WindowMask(_imgOff, _thr.Value);
            _state.Text = "Pencere: ışık kapalı resimde parlak kalan bölge";
        }
        Set(_off, _imgOff);
        Set(_on, _imgOn);
        // Yansıma resmi ve pencere sınırı
        var refl = A9.Subtract(_imgOn, _imgOff).ToImage(Overflow.Clamp);
        var edge = M8.Dilate(window, StructElem.Square9);
        for (int y = 0; y < refl.Height; y++) for (int x = 0; x < refl.Width; x++) if (edge[y, x] && !window[y, x]) refl.SetPixel(x, y, 255, 0, 0);
        Set(_refl, refl);
        ShowResult(_res, A9.RemoveReflection(_imgOff, _imgOn, M8.Feather(window, _feather.Value), _gain.Value / 100.0));
    }

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
