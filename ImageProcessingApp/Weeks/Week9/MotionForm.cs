using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;
using M8 = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

public enum MotionMode
{
    /// <summary>Ödev 5: hedefin merkezi ve kamera / silah ekseni dönüş açıları.</summary>
    Aim,
    /// <summary>Ödev 6: ağaç ile insanı ayırma, insanı takip eden + işareti.</summary>
    TreeHuman,
    /// <summary>Ödev 10: foto kapan, + işareti, çerçeve ve otomatik yakınlaştırma.</summary>
    PhotoTrap,
    /// <summary>Ödev 12: sadece büyük nesneler (yaprak, sinek, gölge elenir).</summary>
    LargeOnly,
}

/// <summary>
/// Hafta 9 hareket algılama pencereleri (Ödev 5, 6, 10, 12).
/// Ortak adımlar: arka plan (boş sahne) ile kare arasındaki fark siyah-beyaz yapılır (fark &gt; eşik → 255),
/// açma / kapama ile temizlenir, bölgeler etiketlenir, küçük bölgeler atılır, bölgeler kareler arasında takip edilir.
/// </summary>
public class MotionForm : CameraToolForm
{
    private readonly MotionMode _mode;
    private readonly PixelView _frameView = new(), _maskView = new(), _thirdView = new();
    private readonly Label _thirdCaption;
    private readonly SliderRow _thr = new("Fark eşiği", 5, 120, 30, 80) { Width = 260, Dock = DockStyle.None };
    private readonly SliderRow _minArea = new("En küçük alan", 0, 3000, 150, 90) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _fov = new("Görüş açısı (°)", 20, 120, 60, 100) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _minAge = new("En az kare", 1, 10, 3, 80) { Width = 260, Dock = DockStyle.None };
    private readonly StudioCheckBox _update = new() { Text = "Arka planı yavaşça güncelle", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly StudioCheckBox _save = new() { Text = "Hareket olunca kareyi kaydet", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly A9.Tracker _tracker = new();
    private double[,] _bg;
    private string _saveFolder;
    private DateTime _lastSave = DateTime.MinValue;
    private int _saved;

    public MotionForm(MotionMode mode, RgbImage input) : base(Title(mode), input)
    {
        _mode = mode;
        Options.Controls.Add(Ui.Button("Arka planı yakala (boş sahne)", (_, _) => CaptureBackground(), 200));
        Options.Controls.AddRange(new Control[] { _thr, _minArea });
        if (mode == MotionMode.Aim) Options.Controls.Add(_fov);
        if (mode == MotionMode.LargeOnly) { Options.Controls.Add(_minAge); _minArea.Value = 400; }
        if (mode == MotionMode.PhotoTrap) { Options.Controls.Add(_save); _minArea.Value = 60; }
        Options.Controls.Add(_update);
        _update.Checked = mode == MotionMode.TreeHuman;
        _save.CheckedChanged += (_, _) => ChooseFolder();
        foreach (var s in new[] { _thr, _minArea, _fov, _minAge }) s.ValueChanged += (_, _) => Reprocess();

        _thirdCaption = Ui.Caption(mode == MotionMode.PhotoTrap ? "Hareket eden nesne (otomatik yakınlaştırma)" : "Hareketli bölgeler (etiketli)");
        var t = Ui.Table("40%,30%,30%", "auto,100%");
        t.Put(Ui.Caption("Sahne"), 0, 0);
        t.Put(Ui.Caption("Siyah-beyaz fark (hareket)"), 1, 0);
        t.Put(_thirdCaption, 2, 0);
        t.Put(_frameView, 0, 1);
        t.Put(_maskView, 1, 1);
        t.Put(_thirdView, 2, 1);
        Views.Controls.Add(t);
        _frameView.PixelHover += ShowPixelInfo;
    }

    private static string Title(MotionMode m) => m switch
    {
        MotionMode.Aim => "Hafta 9 - Ödev 5: Hedef Merkezi ve Kamera / Silah Ekseni Açısı",
        MotionMode.TreeHuman => "Hafta 9 - Ödev 6: Ağaç ile İnsanı Ayırma ve Takip",
        MotionMode.PhotoTrap => "Hafta 9 - Ödev 10: Foto Kapan (Hedef, Çerçeve, Yakınlaştırma)",
        _ => "Hafta 9 - Ödev 12: Sadece Büyük Hareketleri Algılama",
    };

    protected override string SyntheticName => _mode switch
    {
        MotionMode.Aim => "yürüyen insan",
        MotionMode.TreeHuman => "ağaç ve insan",
        _ => "sokak: insan, araba, ağaç, sinek",
    };

    protected override RgbImage SyntheticFrame(int t) => _mode switch
    {
        MotionMode.Aim => Week9Samples.Street(t, car: false, tree: false, fly: false),
        MotionMode.TreeHuman => Week9Samples.Street(t, car: false, fly: false),
        _ => Week9Samples.Street(t),
    };

    protected override void OnSourceRestarted()
    {
        _bg = null;
        _tracker.Tracks.Clear();
    }

    private void CaptureBackground()
    {
        if (CurrentFrame == null) return;
        _bg = A9.Gray(CurrentFrame);
        _tracker.Tracks.Clear();
        Reprocess();
    }

    private void ChooseFolder()
    {
        if (!_save.Checked) return;
        using var dlg = new FolderBrowserDialog { Description = "Foto kapan çekimlerinin kaydedileceği klasör" };
        if (dlg.ShowDialog(this) == DialogResult.OK) _saveFolder = dlg.SelectedPath;
        else _save.Checked = false;
    }

    protected override void ProcessFrame(RgbImage frame)
    {
        var g = A9.Gray(frame);
        if (_bg == null || _bg.GetLength(0) != g.GetLength(0) || _bg.GetLength(1) != g.GetLength(1)) _bg = (double[,])g.Clone();
        var motion = A9.DiffMask(g, _bg, _thr.Value);
        var blobs = A9.MovingObjects(motion, _minArea.Value);
        if (Running) _tracker.Update(blobs);
        if (_update.Checked && Running) A9.UpdateBackground(_bg, g, M8.Dilate(motion, StructElem.Square9), 0.05);

        // Gösterilecek nesneler
        List<A9.Track> shown = _tracker.Tracks.Where(t => t.Missing == 0).ToList();
        if (_mode == MotionMode.LargeOnly)
            shown = shown.Where(t => t.Age >= _minAge.Value && t.Class != "Ağaç").ToList();   // yerinde sallanan (yaprak) ve kısa süreli (sinek) elenir
        if (!Running) shown = blobs.Select(b => new A9.Track { Id = b.Id, Last = b }).ToList();

        var info = new List<string>();
        var bmp = Week9Draw.Annotated(frame, gr =>
        {
            foreach (var t in shown)
            {
                var b = t.Last;
                Color c = _mode == MotionMode.TreeHuman ? (t.Class == "İnsan" ? Color.Red : t.Class == "Ağaç" ? Color.LimeGreen : Color.Gray) : Color.Red;
                using var pen = new Pen(c, 2);
                gr.DrawRectangle(pen, b.MinX, b.MinY, b.Width, b.Height);
                if (_mode != MotionMode.TreeHuman || t.Class == "İnsan") Week9Draw.Cross(gr, (float)b.Cx, (float)b.Cy, 10, Color.Yellow);
                if (_mode == MotionMode.TreeHuman)
                {
                    using var font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    using var br = new SolidBrush(c);
                    gr.DrawString(t.Class, font, br, b.MinX, Math.Max(0, b.MinY - 16));
                    // İnsanın izlediği yol
                    if (t.Class == "İnsan" && t.Path.Count > 1)
                        gr.DrawLines(new Pen(Color.Yellow, 1), t.Path.Select(p => new PointF((float)p.X, (float)p.Y)).ToArray());
                }
            }
            if (_mode == MotionMode.Aim || _mode == MotionMode.PhotoTrap)
            {
                // Tüm hareketli piksellerin ağırlık merkezi (notlardaki yöntem)
                var cen = A9.Centroid(Filtered(motion, shown));
                using var axis = new Pen(Color.FromArgb(150, Color.White), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
                gr.DrawLine(axis, frame.Width / 2f, 0, frame.Width / 2f, frame.Height);
                gr.DrawLine(axis, 0, frame.Height / 2f, frame.Width, frame.Height / 2f);
                if (cen is { } p)
                {
                    Week9Draw.Cross(gr, (float)p.X, (float)p.Y, 16, Color.Cyan, 3);
                    if (_mode == MotionMode.Aim)
                    {
                        var (pan, tilt) = A9.AimAngles(p.X, p.Y, frame.Width, frame.Height, _fov.Value);
                        info.Add($"Hedef ({p.X:0}, {p.Y:0})  →  yatay dönüş {pan:+0.0;-0.0;0}° ({(pan >= 0 ? "sağa" : "sola")}), dikey dönüş {tilt:+0.0;-0.0;0}° ({(tilt >= 0 ? "yukarı" : "aşağı")})");
                        gr.DrawLine(new Pen(Color.Cyan, 2), frame.Width / 2f, frame.Height / 2f, (float)p.X, (float)p.Y);
                    }
                }
            }
        });
        var old = _frameView.Image; _frameView.Image = bmp; old?.Dispose();
        ResultBitmap = bmp;
        Set(_maskView, M8.MaskImage(motion));

        if (_mode == MotionMode.PhotoTrap)
        {
            var target = shown.OrderByDescending(t => t.Last.Area).FirstOrDefault();
            if (target != null)
            {
                var b = target.Last;
                int pad = Math.Max(10, Math.Max(b.Width, b.Height) / 3);
                int x0 = Math.Max(0, b.MinX - pad), y0 = Math.Max(0, b.MinY - pad);
                int x1 = Math.Min(frame.Width - 1, b.MaxX + pad), y1 = Math.Min(frame.Height - 1, b.MaxY + pad);
                var crop = Week3Algorithms.Crop(frame, new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
                Set(_thirdView, crop);
                info.Add($"Hareket var: {shown.Count} nesne, en büyüğü {b.Width}x{b.Height}");
                SaveIfNeeded(frame);
            }
            else
            {
                Set(_thirdView, new RgbImage(8, 8));
                info.Add("Hareket yok");
            }
            if (_saved > 0) info.Add($"Kaydedilen kare: {_saved}");
        }
        else
        {
            var lab = M8.Label(M8.Close(M8.Open(motion, StructElem.Square9, 1), StructElem.Square9, 3), out var all, _minArea.Value);
            Set(_thirdView, M8.ColorLabels(lab, all.Count));
            if (_mode == MotionMode.TreeHuman)
                info.Add($"İnsan: {shown.Count(t => t.Class == "İnsan")}, Ağaç: {shown.Count(t => t.Class == "Ağaç")} (son 15 karede yer değiştiren = insan, yerinde sallanan = ağaç)");
            if (_mode == MotionMode.LargeOnly)
                info.Add($"Hareket eden bölge: {blobs.Count}, büyük ve sürekli hareket eden nesne: {shown.Count}");
        }
        Info.Text = string.Join("   |   ", info);
    }

    /// <summary>Sadece gösterilen nesnelerin içindeki hareketli pikseller (küçük gürültüler ağırlık merkezini kaydırmasın).</summary>
    private static bool[,] Filtered(bool[,] motion, List<A9.Track> shown)
    {
        int h = motion.GetLength(0), w = motion.GetLength(1);
        var m = new bool[h, w];
        foreach (var t in shown)
            for (int y = t.Last.MinY; y <= t.Last.MaxY; y++)
                for (int x = t.Last.MinX; x <= t.Last.MaxX; x++) m[y, x] |= motion[y, x];
        return m;
    }

    private void SaveIfNeeded(RgbImage frame)
    {
        if (!_save.Checked || _saveFolder == null || !Running) return;
        if ((DateTime.Now - _lastSave).TotalSeconds < 1) return;
        _lastSave = DateTime.Now;
        using var bmp = frame.ToBitmap();
        bmp.Save(Path.Combine(_saveFolder, $"fotokapan_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png"));
        _saved++;
    }

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}
