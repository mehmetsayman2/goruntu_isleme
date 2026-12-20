using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>
/// Hafta 9 - Ödev 2, Ödev 9 ve Araştırma 1: Gölgeli kağıttaki yazıyı okunaklı yapma.
/// Notlardaki yöntem: |yazılı resim − boş sayfa| → negatif → eşik (170, sürgü).
/// Gelişmiş yöntem (Ödev 9): yazılı / boş sayfa bölmesi (gölge oranı yok olur) → uyarlamalı (yerel) eşik.
/// Boş sayfa resmi yoksa zemin, en büyük filtre + ortalama ile yazılı resimden tahmin edilir.
/// Araştırma 1: gama düzeltmesi ara sonuca uygulanabilir.
/// </summary>
public class TextReadForm : ToolForm
{
    private readonly PixelView _page = new();
    private readonly PixelView _bgView = new();
    private readonly PixelView _mid = new();
    private readonly PixelView _result = new();
    private readonly Label _midCaption = Ui.Caption("Ara sonuç");
    private readonly ComboBox _method = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
    private readonly CheckBox _estimate = new() { Text = "Zemini yazılı resimden tahmin et", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly SliderRow _thr = new("Eşik", 0, 255, 170, 70) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _gamma = new("Gama x100", 20, 300, 100, 70) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _window = new("Pencere", 3, 60, 15, 70) { Width = 300, Dock = DockStyle.None };
    private readonly SliderRow _k = new("Oran %", 50, 100, 85, 70) { Width = 300, Dock = DockStyle.None };
    private RgbImage _pageImg, _bgImg;

    public TextReadForm(RgbImage input) : base("Hafta 9 - Ödev 2 / 9: Gölgeli Yazıyı Okunaklı Yapma", input)
    {
        _method.Items.AddRange(new object[]
        {
            "Notlardaki yöntem: fark → negatif → eşik",
            "Gelişmiş: bölme (gölge düzeltme) → uyarlamalı eşik",
            "Gelişmiş: bölme → sabit eşik",
            "Eşikleme (yöntemsiz, karşılaştırma için)",
        });
        _method.SelectedIndex = 0;

        var row1 = Ui.Flow();
        row1.Controls.Add(Ui.Button("Boş sayfa resmini aç...", (_, _) => OpenBackground(), 160));
        row1.Controls.Add(Ui.Button("Örnek (gölgeli sayfa)", (_, _) => LoadSample(), 150));
        row1.Controls.Add(new Label { Text = "Yöntem:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
        row1.Controls.Add(_method);
        row1.Controls.Add(_estimate);
        var row2 = Ui.Flow();
        row2.Controls.AddRange(new Control[] { _thr, _gamma, _window, _k });

        var t = Ui.Table("25%,25%,25%,25%", "auto,auto,auto,100%");
        t.Put(row1, 0, 0, 4);
        t.Put(row2, 0, 1, 4);
        t.Put(Ui.Caption("Yazılı (gölgeli) resim"), 0, 2);
        t.Put(Ui.Caption("Boş sayfa (zemin)"), 1, 2);
        t.Put(_midCaption, 2, 2);
        t.Put(Ui.Caption("Sonuç"), 3, 2);
        t.Put(_page, 0, 3);
        t.Put(_bgView, 1, 3);
        t.Put(_mid, 2, 3);
        t.Put(_result, 3, 3);
        Body.Controls.Add(t);

        _method.SelectedIndexChanged += (_, _) =>
        {
            // Yöntemlerin önerilen eşikleri
            _thr.Value = _method.SelectedIndex switch { 0 => 170, 2 => 200, 3 => 100, _ => _thr.Value };
            Recompute();
        };
        _estimate.CheckedChanged += (_, _) => Recompute();
        foreach (var s in new[] { _thr, _gamma, _window, _k }) s.ValueChanged += (_, _) => Recompute();
        _page.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        _pageImg = Source;
        _bgImg = null;
        _estimate.Checked = true;
        Recompute();
    }

    private void OpenBackground()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFiles.OpenFilter, Title = "Aynı ışıkta çekilmiş boş sayfa resmi" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var bmp = new Bitmap(dlg.FileName);
        _bgImg = A9.Match(RgbImage.FromBitmap(bmp), _pageImg);
        _estimate.Checked = false;
        Recompute();
    }

    private void LoadSample()
    {
        _pageImg = Week9Draw.ShadedPage(out _bgImg);
        _estimate.Checked = false;
        Recompute();
    }

    private void Recompute()
    {
        if (_pageImg == null) return;
        var old = _page.Image; _page.Image = _pageImg.ToBitmap(); old?.Dispose();
        var g = A9.Gray(_pageImg);
        double[,] bg = _estimate.Checked || _bgImg == null ? A9.EstimateBackground(g, 12) : A9.Gray(_bgImg);
        var oldBg = _bgView.Image; _bgView.Image = A9.FromGray(bg).ToBitmap(); oldBg?.Dispose();

        double gamma = _gamma.Value / 100.0;
        RgbImage mid, res;
        switch (_method.SelectedIndex)
        {
            case 0:
                // |P1 − P2| → negatif → (gama) → eşik
                var diff = A9.FromGray(A9.AbsDiff(g, bg));
                mid = A9.Gamma(A9.Negative(diff), gamma);
                res = A9.Threshold(mid, _thr.Value);
                _midCaption.Text = "Farkın negatifi";
                break;
            case 1:
                var flat = A9.DivideBackground(g, bg);
                mid = A9.Gamma(A9.FromGray(flat), gamma);
                res = A9.AdaptiveThreshold(A9.Gray(mid), _window.Value, _k.Value / 100.0);
                _midCaption.Text = "Bölme: yazılı / zemin · 255";
                break;
            case 2:
                mid = A9.Gamma(A9.FromGray(A9.DivideBackground(g, bg)), gamma);
                res = A9.Threshold(mid, _thr.Value);
                _midCaption.Text = "Bölme: yazılı / zemin · 255";
                break;
            default:
                mid = A9.Gamma(_pageImg, gamma);
                res = A9.Threshold(mid, _thr.Value);
                _midCaption.Text = "Orijinal (gama)";
                break;
        }
        var oldMid = _mid.Image; _mid.Image = mid.ToBitmap(); oldMid?.Dispose();
        ShowResult(_result, res);
    }
}
