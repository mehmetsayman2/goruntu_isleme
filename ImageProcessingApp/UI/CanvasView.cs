namespace ImageProcessingApp.UI;

/// <summary>
/// Resmi ölçeklemeden (1 piksel = 1 ekran pikseli) sol üst köşeden çizen tuval.
/// Fare koordinatları doğrudan tuval piksel koordinatıdır.
/// </summary>
public class CanvasView : Control
{
    private Bitmap _image;

    public event Action<Graphics> PaintOverlay;

    public CanvasView()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
    }

    public Bitmap Image
    {
        get => _image;
        set { var old = _image; _image = value; if (old != null && old != value) old.Dispose(); Invalidate(); }
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Theme.Colors.Stage);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_image != null) e.Graphics.DrawImageUnscaled(_image, 0, 0);
        PaintOverlay?.Invoke(e.Graphics);
    }
}
