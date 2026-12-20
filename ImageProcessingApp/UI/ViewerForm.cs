using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>Bir sonucu büyük pencerede gösterir ve kaydetmeye izin verir.</summary>
public class ViewerForm : Form
{
    public ViewerForm(ImageResult result)
    {
        Text = result.Title;
        Width = 900;
        Height = 800;
        StartPosition = FormStartPosition.CenterParent;

        var status = new StatusStrip();
        var info = new ToolStripStatusLabel($"{result.Image.Width}x{result.Image.Height}");
        status.Items.Add(info);

        var view = new PixelView { Image = result.Image, Dock = DockStyle.Fill };
        view.PixelHover += (p, c) => info.Text = $"x = {p.X}, y = {p.Y}   R = {c.R}, G = {c.G}, B = {c.B}";

        var save = new Button { Text = "Kaydet...", Dock = DockStyle.Top, Height = 32 };
        save.Click += (_, _) => ImageFiles.SaveWithDialog(this, result.Image, result.Title);

        Controls.Add(view);
        Controls.Add(save);
        Controls.Add(status);
    }
}
