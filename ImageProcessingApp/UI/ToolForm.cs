using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>
/// Etkileşimli ödev pencerelerinin ortak tabanı: başlık çubuğunda "Resim Aç" ve "Sonucu Kaydet",
/// altta durum satırı, ortada ödevin kendi arayüzü (Body).
/// </summary>
public class ToolForm : StudioForm
{
    /// <summary>Etkileşimli çalışmada resimlerin en uzun kenarı en fazla bu kadar olur.</summary>
    protected const int MaxSide = 1000;

    protected RgbImage Source { get; private set; }
    protected Bitmap ResultBitmap { get; set; }
    protected Panel Body { get; }
    /// <summary>Alttaki durum satırı.</summary>
    protected Label Info { get; }

    public ToolForm(string title, RgbImage initial)
    {
        Text = title;
        Width = 1300;
        Height = 860;
        MinimumSize = new Size(720, 480);

        Body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 10, 8) };
        AddTitleButton("Resim Aç", (_, _) => OpenImage());
        AddTitleButton("Sonucu Kaydet", (_, _) =>
        {
            if (ResultBitmap != null) ImageFiles.SaveWithDialog(this, ResultBitmap, Text);
        }, primary: true);
        Info = Ui.StatusLine();

        Controls.Add(Body);
        Controls.Add(Info);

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
            StudioMessage.Show(this, "Resim açılamadı:\n" + ex.Message, "Hata");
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
