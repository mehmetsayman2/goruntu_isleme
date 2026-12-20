using System.Drawing.Imaging;

namespace ImageProcessingApp.UI;

public static class ImageFiles
{
    public const string OpenFilter = "Resim dosyaları|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tüm dosyalar|*.*";

    public static string SafeName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    public static void SaveWithDialog(IWin32Window owner, Bitmap image, string name)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp",
            FileName = SafeName(name) + ".png",
        };
        if (dlg.ShowDialog(owner) != DialogResult.OK) return;
        var format = Path.GetExtension(dlg.FileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            _ => ImageFormat.Png,
        };
        image.Save(dlg.FileName, format);
    }
}
