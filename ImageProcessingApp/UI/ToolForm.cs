using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>
/// Etkileşimli ödev pencerelerinin ortak tabanı: üstte "Resim Aç" ve "Sonucu Kaydet",
/// altta durum çubuğu, ortada ödevin kendi arayüzü (Body).
/// </summary>
public class ToolForm : Form
{
    /// <summary>Etkileşimli çalışmada resimlerin en uzun kenarı en fazla bu kadar olur.</summary>
    protected const int MaxSide = 1000;

    protected RgbImage Source { get; private set; }
    protected Bitmap ResultBitmap { get; set; }
    protected Panel Body { get; }
    protected ToolStrip Tools { get; }
    protected ToolStripStatusLabel Info { get; }

    public ToolForm(string title, RgbImage initial)
    {
        Text = title;
        Width = 1300;
        Height = 860;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        Body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        Tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        Tools.Items.Add(new ToolStripButton("Resim Aç...", null, (_, _) => OpenImage()));
        Tools.Items.Add(new ToolStripButton("Sonucu Kaydet...", null, (_, _) =>
        {
            if (ResultBitmap != null) ImageFiles.SaveWithDialog(this, ResultBitmap, Text);
        }));
        var status = new StatusStrip();
        Info = new ToolStripStatusLabel("") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        status.Items.Add(Info);

        Controls.Add(Body);
        Controls.Add(Tools);
        Controls.Add(status);

        SetSource(initial);
        // Türetilmiş sınıfın kurucusu bittikten sonra ilk hesaplama
        Load += (_, _) => OnSourceChanged();
    }

    private void SetSource(RgbImage img)
    {
        Source = Ops.LimitSize(img, MaxSide);
        if (Source != img)
            Info.Text = $"Resim etkileşimli çalışma için {img.Width}x{img.Height} → {Source.Width}x{Source.Height} küçültüldü.";
    }

    private void OpenImage()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var bmp = new Bitmap(dlg.FileName);
            SetSource(RgbImage.FromBitmap(bmp));
            OnSourceChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Resim açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Yeni resim geldiğinde (açılışta ve "Resim Aç" sonrası) çağrılır.</summary>
    protected virtual void OnSourceChanged() { }

    protected void ShowPixelInfo(Point p, Color c)
        => Info.Text = $"x = {p.X}, y = {p.Y}   R = {c.R}, G = {c.G}, B = {c.B}";

    /// <summary>Resmi ekrana koyar ve "Sonucu Kaydet" için saklar.</summary>
    protected void ShowResult(PixelView view, RgbImage img)
    {
        var old = view.Image;
        ResultBitmap = img.ToBitmap();
        view.Image = ResultBitmap;
        if (old != null && !ReferenceEquals(old, ResultBitmap)) old.Dispose();
    }
}
