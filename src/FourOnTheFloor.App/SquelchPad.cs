using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.App;

/// <summary>
/// A square to play the filter on: drag right to open it and up to make it whistle. The mouse wheel changes the whistle too.
/// </summary>
internal sealed class SquelchPad : FrameworkElement
{
    private const double Edge = 14; // Keeps the dot whole in the corners.

    private static readonly Typeface Face = new("Segoe UI");
    private static readonly Brush Quiet = Frozen(new SolidColorBrush(Color.FromRgb(0x9A, 0x9D, 0xAD)));
    private static readonly Brush White = Frozen(new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xF2)));
    private static readonly Brush Back = Frozen(new LinearGradientBrush(
        [new(Color.FromRgb(0x24, 0x22, 0x3A), 0), new(Color.FromRgb(0x4A, 0x2A, 0x55), 0.55), new(Color.FromRgb(0xA0, 0x45, 0x35), 1)],
        new Point(0, 1), new Point(1, 0)));
    private static readonly Pen Cross = Frozen(new Pen(new SolidColorBrush(Color.FromArgb(0x50, 0xEC, 0xEC, 0xF2)), 1));
    private static readonly Pen Middle = Frozen(new Pen(new SolidColorBrush(Color.FromArgb(0x30, 0xEC, 0xEC, 0xF2)), 1) { DashStyle = DashStyles.Dash });
    private static readonly Brush Halo = Frozen(new RadialGradientBrush(Color.FromArgb(0xB0, 0xFF, 0xD0, 0xA0), Colors.Transparent));

    private readonly Groovebox _box;
    private (float Open, float Squelch) _shown = (-1, -1);

    public SquelchPad(Groovebox box)
    {
        _box = box;
        ClipToBounds = true;
        Cursor = Cursors.Cross;
    }

    /// <summary>Draws again if anything has changed.</summary>
    public void Refresh()
    {
        var now = (_box.LeaningFilter, _box.LeaningSquelch);
        if (now == _shown) return;
        _shown = now;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext draw)
    {
        var (open, squelch) = _shown;
        draw.DrawRoundedRectangle(Back, null, new(RenderSize), 8, 8);
        // Along here each sound is just as it was made.
        var middle = ActualHeight / 2;
        draw.DrawLine(Middle, new(0, middle), new(ActualWidth, middle));
        Write(draw, "Squelch ↑", 10, 8);
        Write(draw, "Filter →", ActualWidth - 62, ActualHeight - 25);

        var dot = new Point(
            Edge + Math.Clamp(open, 0, 1) * (ActualWidth - 2 * Edge),
            Edge + (1 - Math.Clamp(squelch, 0, 100) / 100.0) * (ActualHeight - 2 * Edge));
        draw.DrawLine(Cross, new(dot.X, 0), new(dot.X, ActualHeight));
        draw.DrawLine(Cross, new(0, dot.Y), new(ActualWidth, dot.Y));
        draw.DrawEllipse(Halo, null, dot, 30, 30);
        draw.DrawEllipse(White, null, dot, 10, 10);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        CaptureMouse();
        MoveTo(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured) MoveTo(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        _box.Squelch += Math.Sign(e.Delta) * 5;
        e.Handled = true;
    }

    private void MoveTo(Point at)
    {
        _box.FilterOpen = (float)Math.Clamp((at.X - Edge) / (ActualWidth - 2 * Edge), 0, 1);
        _box.Squelch = (int)Math.Round(100 * Math.Clamp(1 - (at.Y - Edge) / (ActualHeight - 2 * Edge), 0, 1));
    }

    private void Write(DrawingContext draw, string words, double left, double top) =>
        draw.DrawText(new(words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 13, Quiet, VisualTreeHelper.GetDpi(this).PixelsPerDip), new(left, top));

    private static T Frozen<T>(T made) where T : Freezable
    {
        made.Freeze();
        return made;
    }
}
