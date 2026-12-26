using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace FourOnTheFloor.App;

/// <summary>
/// A knob for one setting. Drag up or down, or use the mouse wheel. Double-click puts it back to its default.
/// </summary>
/// <param name="start">Gets the default, which depends on the pattern.</param>
/// <param name="read">Gets the setting, which can also be changed by MIDI or a key.</param>
internal sealed class Knob(string name, double least, double most, Func<double> start, double notch,
    Func<double> read, Action<double> write, Func<double, string> show) : FrameworkElement
{
    private const double FullDrag = 180; // How far to drag for the whole range.
    private const double FirstAngle = 135, Sweep = 270;

    private static readonly Typeface Face = new("Segoe UI");
    private static readonly Pen Track = Line(Color.FromRgb(0x3A, 0x3D, 0x4C), 6);
    private static readonly Pen Lit = Line(Color.FromRgb(0xFF, 0x7A, 0x45), 6);
    private static readonly Pen Pointer = Line(Color.FromRgb(0xEC, 0xEC, 0xF2), 3);
    private static readonly Brush Body = Solid(Color.FromRgb(0x2B, 0x2E, 0x3A));
    private static readonly Brush Text = Solid(Color.FromRgb(0xEC, 0xEC, 0xF2));
    private static readonly Brush Quiet = Solid(Color.FromRgb(0x9A, 0x9D, 0xAD));

    private double _shown = double.NaN;
    private double _dragFrom;
    private double _dragValue;

    /// <summary>Draws again if the setting has changed.</summary>
    public void Refresh()
    {
        var now = read();
        if (now == _shown) return;
        _shown = now;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size available) => new(96, 122);

    protected override void OnRender(DrawingContext draw)
    {
        var centre = new Point(ActualWidth / 2, 50);
        // Something to click on, all the way to the edges.
        draw.DrawRectangle(Brushes.Transparent, null, new(RenderSize));
        draw.DrawEllipse(Body, null, centre, 27, 27);
        var share = Math.Clamp((read() - least) / (most - least), 0, 1);
        draw.DrawGeometry(null, Track, Arc(centre, 1));
        if (share > 0.001) draw.DrawGeometry(null, Lit, Arc(centre, share));
        draw.DrawLine(Pointer, On(centre, 12, share), On(centre, 23, share));
        Write(draw, show(read()), 15, Text, 80);
        Write(draw, name, 13, Quiet, 100);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) Set(start());
        (_dragFrom, _dragValue) = (e.GetPosition(this).Y, read());
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured) Set(_dragValue + (_dragFrom - e.GetPosition(this).Y) / FullDrag * (most - least));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        Set(read() + Math.Sign(e.Delta) * notch);
        e.Handled = true;
    }

    private void Set(double value)
    {
        write(Math.Clamp(value, least, most));
        Refresh();
    }

    private void Write(DrawingContext draw, string words, double size, Brush brush, double top)
    {
        var text = new FormattedText(words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, size, brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        draw.DrawText(text, new((ActualWidth - text.Width) / 2, top));
    }

    private static Point On(Point centre, double radius, double share)
    {
        var angle = (FirstAngle + Sweep * share) * Math.PI / 180;
        return new(centre.X + radius * Math.Cos(angle), centre.Y + radius * Math.Sin(angle));
    }

    private static StreamGeometry Arc(Point centre, double share)
    {
        var arc = new StreamGeometry();
        using (var pen = arc.Open())
        {
            pen.BeginFigure(On(centre, 37, 0), false, false);
            pen.ArcTo(On(centre, 37, share), new(37, 37), 0, Sweep * share > 180, SweepDirection.Clockwise, true, false);
        }
        return arc;
    }

    private static Brush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen Line(Color color, double width)
    {
        var pen = new Pen(Solid(color), width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }
}
