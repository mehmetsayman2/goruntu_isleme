using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using ImageProcessingApp.Weeks;
using System.Drawing.Imaging;

namespace ImageProcessingApp;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // Komut satırı modu: tüm ödevleri varsayılan değerlerle çalıştırıp sonuçları kaydeder.
        //   GoruntuIsleme.exe --hepsini-kaydet <çıktı klasörü> [resim dosyası]
        if (args.Length >= 2 && args[0] == "--hepsini-kaydet")
        {
            ExportAll(args[1], args.Length >= 3 ? args[2] : null);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ToolStripManager.Renderer = new ThemeMenuRenderer();
        Application.Run(new MainForm());
    }

    private static void ExportAll(string outDir, string imagePath)
    {
        RgbImage input;
        if (imagePath != null)
        {
            using var bmp = new Bitmap(imagePath);
            input = RgbImage.FromBitmap(bmp);
        }
        else input = SampleImage.Create();

        var host = new DefaultsHost(input);
        foreach (var week in WeekCatalog.Weeks)
        {
            string weekDir = Path.Combine(outDir, ImageFiles.SafeName(week.Title));
            Directory.CreateDirectory(weekDir);
            foreach (var a in week.Assignments)
            {
                if (a.Run == null) continue;   // etkileşimli ödevler atlanır
                var results = a.Run(host);
                string prefix = ImageFiles.SafeName(a.Name.Split(" - ")[0]);
                for (int i = 0; i < results.Count; i++)
                    results[i].Image.Save(Path.Combine(weekDir,
                        $"{prefix}_{i + 1:00}_{ImageFiles.SafeName(results[i].Title)}.png"), ImageFormat.Png);
            }
        }
    }

    /// <summary>Soru sorulduğunda hep varsayılan değeri veren host.</summary>
    private sealed class DefaultsHost : IAppHost
    {
        public DefaultsHost(RgbImage input) => InputImage = input;
        public RgbImage InputImage { get; }
        public int? AskNumber(string title, string label, int defaultValue, int min, int max) => defaultValue;
    }
}
