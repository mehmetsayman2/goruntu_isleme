namespace ImageProcessingApp.UI;

/// <summary>Kullanıcıdan tek bir tam sayı almak için küçük pencere.</summary>
public class NumberInputDialog : Form
{
    private readonly NumericUpDown _number;

    public int Value => (int)_number.Value;

    public NumberInputDialog(string title, string label, int defaultValue, int min, int max)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(300, 110);

        var lbl = new Label { Text = label, Left = 12, Top = 14, Width = 276 };
        _number = new NumericUpDown
        {
            Left = 12, Top = 38, Width = 276,
            Minimum = min, Maximum = max, Value = Math.Clamp(defaultValue, min, max),
        };
        var ok = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Left = 132, Top = 72, Width = 75 };
        var cancel = new Button { Text = "İptal", DialogResult = DialogResult.Cancel, Left = 213, Top = 72, Width = 75 };

        Controls.AddRange(new Control[] { lbl, _number, ok, cancel });
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
