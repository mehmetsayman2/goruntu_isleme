using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>Bir sonucu büyük pencerede gösterir ve kaydetmeye izin verir.</summary>
public class ViewerForm : StudioForm
{
    public ViewerForm(ImageResult result)
    {
        Text = result.Title;
        Width = 900;
        Height = 800;

        var info = Ui.StatusLine();
        info.Text = $"{result.Image.Width}x{result.Image.Height}";
        var view = new PixelView { Image = result.Image, Dock = DockStyle.Fill };
        view.PixelHover += (p, c) => info.Text = $"x = {p.X}, y = {p.Y}   R = {c.R}, G = {c.G}, B = {c.B}";
        AddTitleButton("Kaydet", (_, _) => ImageFiles.SaveWithDialog(this, result.Image, result.Title), primary: true);

        Controls.Add(view);
        Controls.Add(info);
    }
}
