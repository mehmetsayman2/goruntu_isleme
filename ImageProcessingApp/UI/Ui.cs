namespace ImageProcessingApp.UI;

/// <summary>Pencereleri kodla kurarken kullanılan küçük yardımcılar.</summary>
public static class Ui
{
    /// <summary>
    /// TableLayoutPanel oluşturur. Boyutlar: "50%" yüzde, "auto" otomatik, "120" piksel.
    /// Örnek: Table("50%,50%", "auto,100%")
    /// </summary>
    public static TableLayoutPanel Table(string columns, string rows)
    {
        var cols = columns.Split(',');
        var rws = rows.Split(',');
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = cols.Length, RowCount = rws.Length, Margin = new Padding(0) };
        foreach (var c in cols) t.ColumnStyles.Add(ParseColumn(c.Trim()));
        foreach (var r in rws) t.RowStyles.Add(ParseRow(r.Trim()));
        return t;
    }

    private static ColumnStyle ParseColumn(string s) =>
        s == "auto" ? new ColumnStyle(SizeType.AutoSize)
        : s.EndsWith("%") ? new ColumnStyle(SizeType.Percent, float.Parse(s.TrimEnd('%')))
        : new ColumnStyle(SizeType.Absolute, float.Parse(s));

    private static RowStyle ParseRow(string s) =>
        s == "auto" ? new RowStyle(SizeType.AutoSize)
        : s.EndsWith("%") ? new RowStyle(SizeType.Percent, float.Parse(s.TrimEnd('%')))
        : new RowStyle(SizeType.Absolute, float.Parse(s));

    /// <summary>Tabloya kontrol ekler (Dock = Fill).</summary>
    public static T Put<T>(this TableLayoutPanel t, T c, int col, int row, int colSpan = 1, int rowSpan = 1) where T : Control
    {
        if (c.Dock == DockStyle.None) c.Dock = DockStyle.Fill;
        t.Controls.Add(c, col, row);
        if (colSpan > 1) t.SetColumnSpan(c, colSpan);
        if (rowSpan > 1) t.SetRowSpan(c, rowSpan);
        return c;
    }

    public static Label Caption(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Height = 24,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        Font = Theme.Sans(9f, FontStyle.Bold),
    };

    /// <summary>Pencerenin altındaki durum satırı.</summary>
    public static Label StatusLine()
    {
        var label = new Label { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(12, 0, 12, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        label.Paint += (_, e) =>
        {
            using var line = new Pen(Theme.Colors.Border);
            e.Graphics.DrawLine(line, 0, 0, label.Width, 0);
        };
        return label;
    }

    public static StudioButton Button(string text, EventHandler click, int width = 150)
    {
        var b = new StudioButton { Text = text, Width = width, Height = 30, Margin = new Padding(4) };
        b.Click += click;
        return b;
    }

    /// <summary>Etiketli küçük metin kutusu (ör. "X1: [   ]").</summary>
    public static TextBox LabeledBox(FlowLayoutPanel parent, string label, int width = 50, bool readOnly = false)
    {
        parent.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(6, 9, 2, 0) });
        var tb = new TextBox { Width = width, ReadOnly = readOnly, Margin = new Padding(0, 5, 6, 0) };
        parent.Controls.Add(tb);
        return tb;
    }

    public static FlowLayoutPanel Flow() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        Padding = new Padding(2),
    };

    public static int ParseInt(TextBox tb, int fallback)
        => int.TryParse(tb.Text.Trim(), out int v) ? Math.Clamp(v, 0, 255) : fallback;
}
