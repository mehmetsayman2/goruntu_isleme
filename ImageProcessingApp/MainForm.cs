using System.Drawing.Imaging;
using System.Text.Json;
using ImageProcessingApp.Core;
using ImageProcessingApp.Studio;
using ImageProcessingApp.UI;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ImageProcessingApp;

/// <summary>
/// Ana pencere. Arayüz (Optik Stüdyo, React) WebView2 içinde çalışır; bu sınıf onu açar,
/// gelen JSON mesajlarını StudioService'e iletir ve dosya pencerelerini gösterir.
/// Görüntü işlemenin tamamı C# tarafında yapılır.
/// </summary>
public class MainForm : FramelessForm
{
    // ".example" gerçek bir adres olamaz; istekler internete çıkmadan burada karşılanır.
    private const string Origin = "https://optik-studyo.example";

    private static readonly string DataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptikStudyo");
    private static readonly string ThemeFile = Path.Combine(DataFolder, "tema.txt");

    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly StudioService _studio = new();

    public MainForm()
    {
        Text = "Optik Stüdyo - Görüntü İşleme Ödevleri";
        Width = 1440;
        Height = 900;
        MinimumSize = LogicalToDeviceUnits(new Size(1100, 680));
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        // Son kullanılan tema: arayüz yüklenene kadar pencere doğru renkte beklesin
        Theme.Set(File.Exists(ThemeFile) && File.ReadAllText(ThemeFile) == "dark");
        ApplyTheme();
        Theme.Changed += ApplyTheme;
        Controls.Add(_web);
        Load += async (_, _) => await StartUiAsync();
        Activated += (_, _) => PostWindowState();
        Deactivate += (_, _) => PostWindowState();
    }

    private void ApplyTheme() => BackColor = _web.DefaultBackgroundColor = Theme.Colors.Bg;

    // Başlık çubuğu arayüzün içindedir (App.tsx). Pencerenin üstündeki ince şerit boyutlandırma içindir.
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Padding = new Padding(0, TopGrip, 0, 0);
        PostWindowState();
    }

    private void PostWindowState()
    {
        if (_web?.CoreWebView2 != null)
            Post("WINDOW_STATE", new { maximized = WindowState == FormWindowState.Maximized, active = ActiveForm == this });
    }

    private async Task StartUiAsync()
    {
        try
        {
            await _web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, DataFolder));

            var core = _web.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;     // F5, Ctrl+P gibi tarayıcı kısayolları
            core.Settings.IsNonClientRegionSupportEnabled = true;       // CSS app-region: drag → pencere sürükleme
            core.AddWebResourceRequestedFilter(Origin + "/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnResourceRequested;
            core.WebMessageReceived += OnMessage;
            core.Navigate(Origin + "/index.html");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowError("Bu program Microsoft Edge WebView2 bileşenini kullanır ve bilgisayarda bulunamadı.\n\n" +
                      "Şu adresten ücretsiz kurup programı yeniden açın:\nhttps://go.microsoft.com/fwlink/p/?LinkId=2124703");
            Close();
        }
        catch (Exception ex)
        {
            ShowError("Arayüz açılamadı:\n" + ex.Message);
            Close();
        }
    }

    // ------------------------------------------------------------ Dosya istekleri (arayüz ve sonuç resimleri)
    private async void OnResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();      // resim arka planda hazırlanırken istek bekletilir
        try
        {
            var uri = new Uri(e.Request.Uri);
            Stream body;
            string type = UiAssets.ContentType(uri.AbsolutePath);
            if (uri.AbsolutePath.StartsWith("/img/"))
            {
                int thumb = uri.Query.StartsWith("?w=") && int.TryParse(uri.Query[3..], out int w) ? w : 0;
                var image = await Task.Run(() => _studio.GetImage(uri.AbsolutePath, thumb));
                if (thumb > 0) type = "image/png";
                body = image == null ? null : new MemoryStream(image);
            }
            else body = UiAssets.Open(uri.AbsolutePath);

            e.Response = body == null
                ? _web.CoreWebView2.Environment.CreateWebResourceResponse(null, 404, "Not Found", "")
                : _web.CoreWebView2.Environment.CreateWebResourceResponse(body, 200, "OK",
                    $"Content-Type: {type}\r\nCache-Control: no-store");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                e.Response = _web.CoreWebView2.Environment.CreateWebResourceResponse(null, 500, "Error", "");
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally { deferral.Complete(); }
    }

    // ------------------------------------------------------------ Mesajlar
    private void Post(string type, object payload)
    {
        if (!IsDisposed)
            _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type, payload }, StudioService.Json));
    }

    private async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            // WebView2 olayının içinden çık: açılan dosya pencereleri arayüzü kilitlemesin
            await Task.Yield();
            var payload = doc.RootElement.GetProperty("payload").Clone();
            switch (doc.RootElement.GetProperty("type").GetString())
            {
                case "UI_READY":
                    _studio.Restart();
                    PostWindowState();
                    Post("CATALOG", StudioService.Catalog());
                    Post("IMAGE_FROM_CSHARP", _studio.UseSampleImage());
                    break;

                case "THEME":
                    bool dark = GetText(payload, "theme") == "dark";
                    Theme.Set(dark);
                    File.WriteAllText(ThemeFile, dark ? "dark" : "light");
                    break;

                case "WINDOW":
                    WindowCommand(GetText(payload, "action"));
                    break;

                case "SAMPLE_SELECTED":
                    Post("IMAGE_FROM_CSHARP", OpenSample(GetText(payload, "sampleId"), GetText(payload, "name")));
                    break;

                case "OPEN_NATIVE_FILE":
                    OpenFromDialog();
                    break;

                case "DROP_FILE":
                    Post("IMAGE_FROM_CSHARP", _studio.LoadDataUrl(GetText(payload, "dataUrl"), GetText(payload, "fileName")));
                    break;

                case "APPLY_PIPELINE":
                    var result = await _studio.RunAsync(payload.Deserialize<RunRequest>(StudioService.Json));
                    if (result != null) Post("PIPELINE_RESULT", result);
                    break;

                case "OPEN_TOOL":
                    var request = payload.Deserialize<RunRequest>(StudioService.Json);
                    var host = new ToolHost(_studio.Source);
                    StudioService.Find(request.AssignmentId).OpenForm(host).Show(this);
                    break;

                case "EXPORT_IMAGE":
                    ExportOne(payload.GetProperty("index").GetInt32());
                    break;

                case "EXPORT_ALL":
                    ExportAll();
                    break;
            }
        }
        catch (Exception ex)
        {
            Post("HOST_ERROR", new { message = ex.Message });
        }
    }

    private void WindowCommand(string action)
    {
        switch (action)
        {
            case "minimize": WindowState = FormWindowState.Minimized; break;
            case "maximize": WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; break;
            case "close": Close(); break;
        }
    }

    private static string GetText(JsonElement payload, string name) => payload.GetProperty(name).GetString() ?? "";

    /// <summary>Etkileşimli ödev pencerelerine açık resmi veren host.</summary>
    private sealed class ToolHost : IAppHost
    {
        public ToolHost(RgbImage input) => InputImage = input;
        public RgbImage InputImage { get; }
        public int? AskNumber(string title, string label, int defaultValue, int min, int max) => defaultValue;
    }

    // ------------------------------------------------------------ Açma ve kaydetme
    private SourcePayload OpenSample(string id, string name)
    {
        if (id == "default") return _studio.UseSampleImage();
        using var stream = UiAssets.Open($"samples/{id}.jpg") ?? throw new FileNotFoundException("Örnek resim bulunamadı: " + id);
        return _studio.Load(stream, name, id);
    }

    private void OpenFromDialog()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var fs = File.OpenRead(dlg.FileName);
        Post("IMAGE_FROM_CSHARP", _studio.Load(fs, Path.GetFileName(dlg.FileName)));
    }

    private void ExportOne(int index)
    {
        var (name, results) = _studio.LastRun();
        if (index < 0 || index >= results.Count) return;
        var r = results[index];
        lock (r) ImageFiles.SaveWithDialog(this, r.Image, ShortName(name) + "_" + r.Title);
    }

    private void ExportAll()
    {
        var (name, results) = _studio.LastRun();
        if (results.Count == 0) return;
        using var dlg = new FolderBrowserDialog { Description = "Sonuçların kaydedileceği klasör" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        for (int i = 0; i < results.Count; i++)
            lock (results[i])
                results[i].Image.Save(Path.Combine(dlg.SelectedPath,
                    $"{ImageFiles.SafeName(ShortName(name))}_{i + 1:00}_{ImageFiles.SafeName(results[i].Title)}.png"), ImageFormat.Png);
        Post("EXPORT_DONE", new { message = $"{results.Count} resim kaydedildi: {dlg.SelectedPath}" });
    }

    private static string ShortName(string name) => name.Split(" - ")[0];

    private void ShowError(string text)
        => MessageBox.Show(this, text, "Optik Stüdyo", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
