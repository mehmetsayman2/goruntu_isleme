using System.Diagnostics;
using System.Drawing.Imaging;
using System.Text.Json;
using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks;

namespace ImageProcessingApp.Studio;

/// <summary>
/// Arayüz ile haftaların algoritmaları arasındaki köprü. Pencere bilmez: açık resmi tutar,
/// istenen ödevi çalıştırır ve sonuç resimlerini verir.
/// </summary>
public sealed class StudioService
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const int KeptRuns = 3;      // önceki sonuçlar, arayüz hâlâ yüklüyorsa kaybolmasın

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<long, Run> _runs = new();
    private long _runCounter;
    private long _latestRequest;

    public RgbImage Source { get; private set; } = SampleImage.Create();

    private sealed record Run(RgbImage Original, List<ImageResult> Results, string Name);

    // ------------------------------------------------------------ Katalog
    public static CatalogPayload Catalog() => new(
        WeekCatalog.Weeks.Select((w, wi) => new WeekInfo(wi + 1, w.Title,
            w.Assignments.Select((a, ai) => new AssignmentInfo($"{wi + 1}-{ai}", a.Name, a.Description, a.Run == null)).ToList()
        )).ToList());

    public static Assignment Find(string id)
    {
        var parts = (id ?? "").Split('-');
        if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int a)
            && w >= 1 && w <= WeekCatalog.Weeks.Length && a >= 0 && a < WeekCatalog.Weeks[w - 1].Assignments.Count)
            return WeekCatalog.Weeks[w - 1].Assignments[a];
        throw new ArgumentException($"Bilinmeyen ödev: {id}");
    }

    // ------------------------------------------------------------ Resim açma
    public SourcePayload UseSampleImage()
    {
        Source = SampleImage.Create();
        return new SourcePayload("Örnek resim", Source.Width, Source.Height, "default");
    }

    public SourcePayload Load(Stream stream, string name, string sampleId = null)
    {
        try
        {
            using var bmp = new Bitmap(stream);
            Source = RgbImage.FromBitmap(bmp);
        }
        catch (ArgumentException)
        {
            throw new InvalidDataException($"{name} açılamadı. PNG, JPG, BMP, GIF veya TIF seçin.");
        }
        return new SourcePayload(name, Source.Width, Source.Height, sampleId);
    }

    /// <summary>Pencereye bırakılan dosya: "data:image/png;base64,...."</summary>
    public SourcePayload LoadDataUrl(string dataUrl, string name)
    {
        int comma = dataUrl.IndexOf(',');
        using var ms = new MemoryStream(Convert.FromBase64String(dataUrl[(comma + 1)..]));
        return Load(ms, name);
    }

    // ------------------------------------------------------------ Çalıştırma
    /// <summary>Arayüz yeniden yüklendiğinde istek numaraları baştan başlar.</summary>
    public void Restart() => _latestRequest = 0;

    /// <summary>
    /// İsteği arka planda çalıştırır. İstekler sırayla işlenir; sırada beklerken daha yenisi
    /// geldiyse eskisi atlanır ve null döner (sürgü hızlı oynatılınca hepsi çalışmasın).
    /// </summary>
    public async Task<RunPayload> RunAsync(RunRequest request)
    {
        _latestRequest = Math.Max(_latestRequest, request.RequestId);
        var source = Source;
        await _gate.WaitAsync();
        try
        {
            if (request.RequestId < _latestRequest) return null;
            return await Task.Run(() => Execute(request, source));
        }
        finally { _gate.Release(); }
    }

    private RunPayload Execute(RunRequest request, RgbImage source)
    {
        RunHost host = null;
        try
        {
            host = new RunHost(source, request.Values);
            string name = "Giriş resmi";
            List<ImageResult> results;

            var sw = Stopwatch.StartNew();
            if (!string.IsNullOrEmpty(request.AssignmentId) && Find(request.AssignmentId) is { Run: not null } assignment)
            {
                name = $"Hafta {request.AssignmentId.Split('-')[0]} {assignment.Name}";
                results = assignment.Run(host);
            }
            else results = new() { new(name, host.InputImage) };
            double ms = Math.Round(sw.Elapsed.TotalMilliseconds, 1);

            long id;
            lock (_runs)
            {
                id = ++_runCounter;
                _runs[id] = new Run(source, results, name);
                _runs.Remove(id - KeptRuns);
            }
            return new RunPayload(true, request.RequestId, request.AssignmentId, ms, host.InputUsed,
                $"/img/{id}/input.bmp", host.Parameters,
                results.Select((r, i) => new ResultInfo(r.Title, r.Source?.Width ?? r.Image.Width,
                    r.Source?.Height ?? r.Image.Height, $"/img/{id}/{i}.bmp")).ToList());
        }
        catch (Exception ex)
        {
            return new RunPayload(false, request.RequestId, request.AssignmentId, 0, true, null,
                host?.Parameters ?? new(), new(), ex.Message);
        }
    }

    /// <summary>Ödevin sorduğu sayıları arayüzdeki sürgülerden cevaplar ve hangi sürgülerin gerektiğini öğrenir.</summary>
    private sealed class RunHost : IAppHost
    {
        private readonly RgbImage _input;
        private readonly int[] _values;

        public RunHost(RgbImage input, int[] values)
        {
            _input = input;
            _values = values ?? Array.Empty<int>();
        }

        public bool InputUsed { get; private set; }
        public List<ParameterInfo> Parameters { get; } = new();

        public RgbImage InputImage { get { InputUsed = true; return _input; } }

        public int? AskNumber(string title, string label, int defaultValue, int min, int max)
        {
            int i = Parameters.Count;
            int value = Math.Clamp(i < _values.Length ? _values[i] : defaultValue, min, max);
            Parameters.Add(new ParameterInfo(label.TrimEnd(':', ' '), value, defaultValue, min, max));
            return value;
        }
    }

    // ------------------------------------------------------------ Sonuç resimleri
    /// <summary>"/img/12/3.bmp" veya "/img/12/input.bmp"; thumbWidth verilirse küçük PNG. Bulunamazsa null.</summary>
    public byte[] GetImage(string path, int thumbWidth = 0)
    {
        var parts = path.Trim('/').Split('/');
        if (parts.Length != 3 || !long.TryParse(parts[1], out long id)) return null;
        Run run;
        lock (_runs) if (!_runs.TryGetValue(id, out run)) return null;

        string key = Path.GetFileNameWithoutExtension(parts[2]);
        if (key == "input")
        {
            using var bmp = run.Original.ToBitmap();
            return Encode(bmp, thumbWidth);
        }
        if (!int.TryParse(key, out int i) || i < 0 || i >= run.Results.Count) return null;
        var result = run.Results[i];
        lock (result) return Encode(result.Image, thumbWidth);     // Bitmap aynı anda tek iş parçacığında kullanılabilir
    }

    private static byte[] Encode(Bitmap bmp, int thumbWidth)
    {
        using var ms = new MemoryStream();
        if (thumbWidth > 0 && bmp.Width > thumbWidth)
        {
            using var small = new Bitmap(bmp, thumbWidth, Math.Max(1, bmp.Height * thumbWidth / bmp.Width));
            small.Save(ms, ImageFormat.Png);
        }
        else bmp.Save(ms, ImageFormat.Bmp);     // BMP sıkıştırılmaz: büyük resimler ekrana beklemeden gelir
        return ms.ToArray();
    }

    /// <summary>Kaydetmek için son çalıştırmanın sonuçları ve adı.</summary>
    public (string Name, List<ImageResult> Results) LastRun()
    {
        lock (_runs) return _runs.TryGetValue(_runCounter, out var run) ? (run.Name, run.Results) : ("", new());
    }
}
