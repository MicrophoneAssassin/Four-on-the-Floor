using System.Windows;
using System.Windows.Media;
using QRCoder;

namespace FourOnTheFloor.App;

/// <summary>Draws a QR code as shapes, so it stays sharp at any window size.</summary>
public static class QrCode
{
    public static ImageSource Draw(string text)
    {
        using var generator = new QRCodeGenerator();
        using var code = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        // Includes the empty border that phones need around the code.
        var rows = code.ModuleMatrix;

        var dark = new GeometryGroup { FillRule = FillRule.Nonzero };
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows.Count; x++)
                if (rows[y][x]) dark.Children.Add(new RectangleGeometry(new Rect(x, y, 1, 1)));

        // Always dark on white: many phones can't read a light code on a dark window.
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, rows.Count, rows.Count))));
        drawing.Children.Add(new GeometryDrawing(Brushes.Black, null, dark));
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }
}
