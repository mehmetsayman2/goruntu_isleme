namespace ImageProcessingApp.Studio;

/// <summary>Derlenmiş arayüz dosyaları (ui/dist). Exe'nin içine gömülüdür, yanında klasör gerekmez.</summary>
public static class UiAssets
{
    public static Stream Open(string path)
        => typeof(UiAssets).Assembly.GetManifestResourceStream("ui/" + path.TrimStart('/').Replace('\\', '/'));

    public static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".bmp" => "image/bmp",
        ".jpg" => "image/jpeg",
        ".ttf" => "font/ttf",
        _ => "application/octet-stream",
    };
}
