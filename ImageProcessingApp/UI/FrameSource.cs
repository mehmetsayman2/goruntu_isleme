using ImageProcessingApp.Core;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace ImageProcessingApp.UI;

/// <summary>
/// Görüntü kaynağı: kamera, klasördeki resimler (video kareleri / foto kapan çekimleri),
/// yapay hareketli sahne veya tek resim. Kareler UI iş parçacığında FrameArrived ile gelir.
/// </summary>
public abstract class FrameSource : IDisposable
{
    public event Action<RgbImage> FrameArrived;
    public abstract string Name { get; }
    public abstract Task StartAsync(Control owner);
    public abstract void Stop();
    public virtual void Dispose() => Stop();
    protected void Raise(RgbImage img) => FrameArrived?.Invoke(img);
}

/// <summary>
/// Bilgisayarın kamerası (Windows MediaCapture). Kareler en fazla 640 piksel genişliğe küçültülür.
/// İşlem sürerken gelen yeni kareler atlanır, böylece görüntü gecikmez (kesikli olabilir).
/// </summary>
public sealed class CameraSource : FrameSource
{
    private MediaCapture _capture;
    private MediaFrameReader _reader;
    private Control _owner;
    private volatile bool _busy;
    private readonly int _maxWidth;

    public CameraSource(int maxWidth = 640) => _maxWidth = maxWidth;

    public override string Name => "Kamera";

    public override async Task StartAsync(Control owner)
    {
        _owner = owner;
        var groups = await MediaFrameSourceGroup.FindAllAsync();
        var group = groups.FirstOrDefault(g => g.SourceInfos.Any(i => i.SourceKind == MediaFrameSourceKind.Color))
            ?? throw new InvalidOperationException("Bilgisayarda kamera bulunamadı.");
        _capture = new MediaCapture();
        await _capture.InitializeAsync(new MediaCaptureInitializationSettings
        {
            SourceGroup = group,
            StreamingCaptureMode = StreamingCaptureMode.Video,
            MemoryPreference = MediaCaptureMemoryPreference.Cpu,
            SharingMode = MediaCaptureSharingMode.SharedReadOnly,
        });
        var src = _capture.FrameSources.Values.First(s => s.Info.SourceKind == MediaFrameSourceKind.Color);
        _reader = await _capture.CreateFrameReaderAsync(src, MediaEncodingSubtypes.Bgra8);
        _reader.FrameArrived += OnFrame;
        await _reader.StartAsync();
    }

    private void OnFrame(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        if (_busy) return;
        using var frame = sender.TryAcquireLatestFrame();
        var sb = frame?.VideoMediaFrame?.SoftwareBitmap;
        if (sb == null) return;
        _busy = true;
        try
        {
            using var bgra = SoftwareBitmap.Convert(sb, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
            int w = bgra.PixelWidth, h = bgra.PixelHeight;
            var buf = new Windows.Storage.Streams.Buffer((uint)(w * h * 4));
            bgra.CopyToBuffer(buf);
            var bytes = new byte[buf.Length];
            using (var dr = DataReader.FromBuffer(buf)) dr.ReadBytes(bytes);
            // Küçültme (her 'step' pikselden biri alınır)
            int step = Math.Max(1, (int)Math.Ceiling((double)w / _maxWidth));
            int ow = w / step, oh = h / step;
            var img = new RgbImage(ow, oh);
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                {
                    int i = ((y * step) * w + x * step) * 4;
                    img.SetPixel(x, y, bytes[i + 2], bytes[i + 1], bytes[i]);
                }
            _owner.BeginInvoke(() =>
            {
                try { Raise(img); }
                finally { _busy = false; }
            });
        }
        catch
        {
            _busy = false;
        }
    }

    public override void Stop()
    {
        try
        {
            if (_reader != null)
            {
                _reader.FrameArrived -= OnFrame;
                _ = _reader.StopAsync();
                _reader.Dispose();
            }
            _capture?.Dispose();
        }
        catch { /* kapanırken oluşan hatalar önemsiz */ }
        _reader = null;
        _capture = null;
    }
}

/// <summary>Zamanlayıcı ile kare üreten kaynakların ortak tabanı.</summary>
public abstract class TimerSource : FrameSource
{
    private System.Windows.Forms.Timer _timer;
    private bool _busy;
    protected int Index;

    protected TimerSource(int intervalMs = 120) => IntervalMs = intervalMs;
    public int IntervalMs { get; }

    public override Task StartAsync(Control owner)
    {
        Stop();
        _timer = new System.Windows.Forms.Timer { Interval = IntervalMs };
        _timer.Tick += (_, _) =>
        {
            if (_busy) return;
            _busy = true;
            try
            {
                var f = NextFrame();
                if (f != null) Raise(f);
            }
            finally { _busy = false; }
        };
        _timer.Start();
        return Task.CompletedTask;
    }

    protected abstract RgbImage NextFrame();

    public override void Stop()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
    }
}

/// <summary>Bir klasördeki resimler sırayla (ada göre) oynatılır ve başa döner. Videodan çıkarılmış kareler veya aralıklarla çekilmiş fotoğraflar için.</summary>
public sealed class FolderSource : TimerSource
{
    private readonly string[] _files;
    private readonly int _maxSide;

    public FolderSource(string folder, int intervalMs = 200, int maxSide = 640) : base(intervalMs)
    {
        string[] ext = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };
        _files = Directory.GetFiles(folder).Where(f => ext.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        if (_files.Length == 0) throw new InvalidOperationException("Klasörde resim dosyası yok.");
        _maxSide = maxSide;
        Folder = folder;
    }

    public string Folder { get; }
    public override string Name => $"Klasör ({_files.Length} resim)";

    protected override RgbImage NextFrame()
    {
        string f = _files[Index++ % _files.Length];
        using var bmp = new Bitmap(f);
        return Ops.LimitSize(RgbImage.FromBitmap(bmp), _maxSide);
    }
}

/// <summary>Kod ile üretilen yapay hareketli sahne (kamera yokken denemek için).</summary>
public sealed class SyntheticSource : TimerSource
{
    private readonly Func<int, RgbImage> _frame;
    private readonly string _name;

    public SyntheticSource(string name, Func<int, RgbImage> frame, int intervalMs = 120) : base(intervalMs)
    {
        _name = name;
        _frame = frame;
    }

    public override string Name => _name;
    protected override RgbImage NextFrame() => _frame(Index++);
}

/// <summary>Tek bir resmi sürekli kare olarak verir (sürgüler değiştikçe sonuç güncellenir).</summary>
public sealed class StillSource : TimerSource
{
    private readonly RgbImage _img;
    public StillSource(RgbImage img) : base(250) => _img = img;
    public override string Name => "Tek resim";
    protected override RgbImage NextFrame() => _img;
}
