using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>Sonuç panelinde başlıklı tek bir görüntü kutusu. Çift tıklayınca büyük açılır.</summary>
public class ResultCard : Panel
{
    public ImageResult Result { get; }
    public PixelView View { get; }

    public ResultCard(ImageResult result, int boxSize)
    {
        Result = result;
        Width = boxSize + 12;
        Height = boxSize + 52;
        Margin = new Padding(6);
        BackColor = Color.White;
        BorderStyle = BorderStyle.FixedSingle;

        var title = new Label
        {
            Text = result.Title + $"\n[{result.Image.Width}x{result.Image.Height}]",
            Dock = DockStyle.Top,
            Height = 40,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8.5f),
        };

        View = new PixelView
        {
            Image = result.Image,
            Dock = DockStyle.Fill,
            Cursor = Cursors.Cross,
        };

        Controls.Add(View);
        Controls.Add(title);
        Padding = new Padding(4);
    }
}
