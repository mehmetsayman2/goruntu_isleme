using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week3;

/// <summary>
/// Hafta 3 - Ödev 11: Açı kullanmadan, kaydırma yöntemiyle döndürme.
/// Köşeler 50 piksel kaydırılarak (üç kaydırma) saat yönünde veya tersine döndürülür.
/// </summary>
public class ShearRotateForm : ToolForm
{
    private readonly PixelView _view = new();
    private readonly TextBox _shift = new() { Width = 50, Text = "50" };
    private MaskedImage _current;
    private int _steps;

    public ShearRotateForm(RgbImage input) : base("Hafta 3 - Ödev 11: Kaydırma ile Döndürme", input)
    {
        var t = Ui.Table("100%", "auto,100%");
        var flow = Ui.Flow();
        flow.Controls.Add(new Label { Text = "Köşe kaydırma (piksel):", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        flow.Controls.Add(_shift);
        flow.Controls.Add(Ui.Button("↻ Saat yönünde", (_, _) => Step(+1), 140));
        flow.Controls.Add(Ui.Button("↺ Saat yönü tersine", (_, _) => Step(-1), 140));
        flow.Controls.Add(Ui.Button("Sıfırla", (_, _) => OnSourceChanged(), 80));
        t.Put(flow, 0, 0);
        t.Put(_view, 0, 1);
        Body.Controls.Add(t);
        _view.PixelHover += ShowPixelInfo;
    }

    protected override void OnSourceChanged()
    {
        _current = MaskedImage.Full(Source);
        _steps = 0;
        ShowResult(_view, _current.WithChecker());
        Info.Text = "Orijinal";
    }

    private void Step(int dir)
    {
        if (!int.TryParse(_shift.Text, out int px) || px <= 0) { MessageBox.Show(this, "Kaydırma pozitif tam sayı olmalı."); return; }
        // a: köşenin yüksekliğe göre kayma oranı. Açı hesaplanmaz, sadece piksel kaydırma yapılır.
        double a = dir * (double)px / Source.Height;
        var steps = Week3Algorithms.RotateByShears(_current, a);
        _current = steps[2];
        _steps += dir;
        ShowResult(_view, _current.WithChecker());
        double eq = 2 * Math.Atan(Math.Abs(a)) * 180 / Math.PI;   // sadece bilgi için
        Info.Text = $"Adım: {_steps}   (her adım yaklaşık {eq:0.0}° dönmeye eşit)   Boyut: {_current.Image.Width}x{_current.Image.Height}";
    }
}
