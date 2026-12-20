using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>
/// Kamera / video ile çalışan ödev pencerelerinin tabanı. Üstte kaynak seçimi (kamera, yapay sahne,
/// klasördeki resimler, açık resim) ve Başlat / Durdur vardır. Her yeni kare ProcessFrame'e gelir.
/// Durdurulmuşken ayar değişirse son kare Reprocess ile yeniden işlenir.
/// </summary>
public abstract class CameraToolForm : ToolForm
{
    private readonly ComboBox _sourceBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly Button _startStop;
    private readonly Label _fps = new() { AutoSize = true, Margin = new Padding(10, 8, 0, 0), ForeColor = Color.DimGray };
    private FrameSource _source;
    private DateTime _fpsStart = DateTime.Now;
    private int _fpsCount;
    private bool _started;

    /// <summary>Ödeve özel kontrollerin ekleneceği satır.</summary>
    protected FlowLayoutPanel Options { get; } = Ui.Flow();
    /// <summary>Görüntülerin yerleştirileceği alan.</summary>
    protected Panel Views { get; } = new() { Dock = DockStyle.Fill };
    protected RgbImage CurrentFrame { get; private set; }
    protected bool Running => _source != null;

    protected CameraToolForm(string title, RgbImage input) : base(title, input)
    {
        _sourceBox.Items.AddRange(new object[] { "Yapay sahne (" + SyntheticName + ")", "Kamera", "Klasördeki resimler...", "Açık resim (tek kare)" });
        _sourceBox.SelectedIndex = 0;
        _startStop = Ui.Button("Başlat", (_, _) => ToggleAsync(), 90);

        var row = Ui.Flow();
        row.Controls.Add(new Label { Text = "Görüntü kaynağı:", AutoSize = true, Margin = new Padding(4, 8, 2, 0) });
        row.Controls.Add(_sourceBox);
        row.Controls.Add(_startStop);
        row.Controls.Add(_fps);

        var t = Ui.Table("100%", "auto,auto,100%");
        t.Put(row, 0, 0);
        t.Put(Options, 0, 1);
        t.Put(Views, 0, 2);
        Body.Controls.Add(t);

        _sourceBox.SelectedIndexChanged += async (_, _) => { if (_started) { StopSource(); await StartSourceAsync(); } };
        FormClosing += (_, _) => StopSource();
        Shown += async (_, _) => { _started = true; await StartSourceAsync(); };
    }

    /// <summary>Yapay sahnenin adı (kaynak listesinde görünür).</summary>
    protected virtual string SyntheticName => "hareketli sahne";

    /// <summary>Yapay sahnenin t. karesi.</summary>
    protected abstract RgbImage SyntheticFrame(int t);

    /// <summary>Her yeni kare için çağrılır.</summary>
    protected abstract void ProcessFrame(RgbImage frame);

    /// <summary>Kaynak değiştiğinde (ör. arka planı sıfırlamak için) çağrılır.</summary>
    protected virtual void OnSourceRestarted() { }

    protected void Reprocess()
    {
        if (CurrentFrame != null && !Running) ProcessFrame(CurrentFrame);
    }

    protected override void OnSourceChanged()
    {
        // "Resim Aç" ile açılan resim tek kare olarak işlenir
        if (!_started) return;
        StopSource();
        _sourceBox.SelectedIndex = 3;
    }

    private async void ToggleAsync()
    {
        if (Running) StopSource();
        else await StartSourceAsync();
    }

    private async Task StartSourceAsync()
    {
        StopSource();
        try
        {
            switch (_sourceBox.SelectedIndex)
            {
                case 1:
                    _source = new CameraSource();
                    break;
                case 2:
                    using (var dlg = new FolderBrowserDialog { Description = "Sırayla oynatılacak resimlerin klasörünü seçin (ör. videodan çıkarılmış kareler)" })
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        _source = new FolderSource(dlg.SelectedPath);
                    }
                    break;
                case 3:
                    OnSourceRestarted();
                    OnFrame(Source);
                    return;
                default:
                    _source = new SyntheticSource(SyntheticName, SyntheticFrame);
                    break;
            }
            _source.FrameArrived += OnFrame;
            OnSourceRestarted();
            _fpsStart = DateTime.Now; _fpsCount = 0;
            await _source.StartAsync(this);
            _startStop.Text = "Durdur";
            Info.Text = _source.Name + " çalışıyor.";
        }
        catch (Exception ex)
        {
            StopSource();
            string hint = ex is UnauthorizedAccessException
                ? "\n\nWindows Ayarlar → Gizlilik → Kamera bölümünden masaüstü uygulamalarının kameraya erişimine izin verin."
                : "";
            MessageBox.Show(this, "Görüntü kaynağı başlatılamadı:\n" + ex.Message + hint, "Kaynak", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected void StopSource()
    {
        if (_source == null) return;
        _source.FrameArrived -= OnFrame;
        _source.Dispose();
        _source = null;
        _startStop.Text = "Başlat";
        _fps.Text = "";
    }

    private void OnFrame(RgbImage frame)
    {
        CurrentFrame = frame;
        try { ProcessFrame(frame); }
        catch (Exception ex) { Info.Text = "Hata: " + ex.Message; }
        if (++_fpsCount % 10 == 0)
        {
            double s = (DateTime.Now - _fpsStart).TotalSeconds;
            _fps.Text = $"{_fpsCount / Math.Max(0.001, s):0.0} kare/sn";
        }
    }
}
