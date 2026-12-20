using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week2;

/// <summary>
/// Hafta 2 - Ödev 8: Eski siyah beyaz resmi, kullanıcının rengini verdiği 10 noktadan yola çıkarak
/// renklendirme. Resme tıklayın, açılan pencereden o noktanın rengini seçin.
/// </summary>
public class ColorizeForm : ToolForm
{
    private const int TargetSeeds = 10;
    private readonly PixelView _gray = new() { Cursor = Cursors.Hand };
    private readonly PixelView _result = new();
    private readonly ListBox _list = new() { IntegralHeight = false };
    private readonly SliderRow _grayWeight = new("Gri benzerlik", 0, 100, 20);
    private readonly SliderRow _power = new("Uzaklık üssü", 1, 8, 3);
    private readonly Label _count = new() { Dock = DockStyle.Fill, Height = 40 };
    private readonly List<ColorSeed> _seeds = new();
    private RgbImage _grayImg;

    public ColorizeForm(RgbImage input) : base("Hafta 2 - Ödev 8: Siyah Beyaz Resmi Renklendirme", input)
    {
        var t = Ui.Table("40%,40%,20%", "auto,100%");
        t.Put(Ui.Caption("Siyah beyaz resim (renk vermek için tıklayın)"), 0, 0);
        t.Put(Ui.Caption("Renklendirilmiş resim"), 1, 0);
        t.Put(Ui.Caption("Noktalar"), 2, 0);
        t.Put(_gray, 0, 1);
        t.Put(_result, 1, 1);

        var side = Ui.Table("100%", "auto,100%,auto,auto,auto");
        side.Put(_count, 0, 0);
        side.Put(_list, 0, 1);
        var buttons = Ui.Flow();
        buttons.Controls.Add(Ui.Button("Seçileni Sil", (_, _) => RemoveSelected(), 110));
        buttons.Controls.Add(Ui.Button("Hepsini Temizle", (_, _) => { _seeds.Clear(); RefreshSeeds(); }, 110));
        buttons.Controls.Add(Ui.Button("Renklendir", (_, _) => Colorize(), 110));
        side.Put(buttons, 0, 2);
        side.Put(_grayWeight, 0, 3);
        side.Put(_power, 0, 4);
        t.Put(side, 2, 1);
        Body.Controls.Add(t);

        _gray.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _gray.PixelClick += AddSeed;
        _gray.PaintOverlay += DrawSeeds;
        _grayWeight.ValueChanged += (_, _) => Colorize();
        _power.ValueChanged += (_, _) => Colorize();
    }

    protected override void OnSourceChanged()
    {
        _grayImg = Ops.ToGray(Source);   // renkli resim açılsa da önce siyah beyaza çevrilir
        _gray.Image = _grayImg.ToBitmap();
        _seeds.Clear();
        RefreshSeeds();
    }

    private void AddSeed(Point p, MouseButtons button)
    {
        if (button != MouseButtons.Left) return;
        using var dlg = new ColorDialog { FullOpen = true, Color = Color.FromArgb(200, 150, 110) };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var c = dlg.Color;
        _seeds.Add(new ColorSeed(p.X, p.Y, c.R, c.G, c.B));
        RefreshSeeds();
    }

    private void RemoveSelected()
    {
        if (_list.SelectedIndex < 0) return;
        _seeds.RemoveAt(_list.SelectedIndex);
        RefreshSeeds();
    }

    private void RefreshSeeds()
    {
        _list.Items.Clear();
        for (int i = 0; i < _seeds.Count; i++)
        {
            var s = _seeds[i];
            _list.Items.Add($"{i + 1}: ({s.X}, {s.Y}) gri={_grayImg.R[s.Y, s.X]} → R{s.R} G{s.G} B{s.B}");
        }
        _count.Text = $"Nokta: {_seeds.Count} / {TargetSeeds}\nGri resme tıklayıp renk seçin.";
        _gray.Invalidate();
        Colorize();
    }

    private void Colorize()
    {
        if (_grayImg == null) return;
        if (_seeds.Count == 0) { ShowResult(_result, _grayImg); return; }
        Cursor = Cursors.WaitCursor;
        var img = Week2Algorithms.Colorize(_grayImg, _seeds, _grayWeight.Value, _power.Value);
        ShowResult(_result, img);
        Cursor = Cursors.Default;
    }

    private void DrawSeeds(Graphics g)
    {
        using var font = new Font("Segoe UI", 8f, FontStyle.Bold);
        for (int i = 0; i < _seeds.Count; i++)
        {
            var s = _seeds[i];
            var c = _gray.ImageToClient(new PointF(s.X + 0.5f, s.Y + 0.5f));
            using var b = new SolidBrush(Color.FromArgb(s.R, s.G, s.B));
            g.FillEllipse(b, c.X - 6, c.Y - 6, 12, 12);
            g.DrawEllipse(Pens.White, c.X - 6, c.Y - 6, 12, 12);
            g.DrawString((i + 1).ToString(), font, Brushes.White, c.X + 7, c.Y - 7);
        }
    }
}
