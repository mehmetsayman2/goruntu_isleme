namespace ImageProcessingApp.Core;

/// <summary>Bir işlemin ürettiği, başlığıyla birlikte gösterilecek tek görüntü.</summary>
public sealed class ImageResult
{
    private Bitmap _image;

    public string Title { get; }

    /// <summary>Kanal matrisi hali (işlem RgbImage ile yapıldıysa dolu).</summary>
    public RgbImage Source { get; }

    /// <summary>Ekranda gösterilecek Bitmap (ilk istendiğinde oluşturulur).</summary>
    public Bitmap Image => _image ??= Source.ToBitmap();

    public ImageResult(string title, Bitmap image)
    {
        Title = title;
        _image = image;
    }

    public ImageResult(string title, RgbImage image)
    {
        Title = title;
        Source = image;
    }
}
