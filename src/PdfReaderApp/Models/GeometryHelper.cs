using System.Windows;

namespace PdfReaderApp.Models;

public static class GeometryHelper
{
    public static (double Width, double Height) GetRotatedPageSize(double width, double height, int rotationSteps)
    {
        rotationSteps = NormalizeRotation(rotationSteps);
        return rotationSteps % 2 == 0 ? (width, height) : (height, width);
    }

    public static PdfBounds TransformBounds(PdfBounds bounds, double width, double height, int rotationSteps)
    {
        rotationSteps = NormalizeRotation(rotationSteps);
        var points = new[]
        {
            new System.Windows.Point(bounds.Left, bounds.Bottom),
            new System.Windows.Point(bounds.Right, bounds.Bottom),
            new System.Windows.Point(bounds.Left, bounds.Top),
            new System.Windows.Point(bounds.Right, bounds.Top)
        };

        var transformed = points.Select(p => RotatePoint(p, width, height, rotationSteps)).ToList();
        var minX = transformed.Min(p => p.X);
        var maxX = transformed.Max(p => p.X);
        var minY = transformed.Min(p => p.Y);
        var maxY = transformed.Max(p => p.Y);
        return new PdfBounds(minX, minY, maxX, maxY);
    }

    public static System.Windows.Point RotatePoint(System.Windows.Point point, double width, double height, int rotationSteps)
    {
        rotationSteps = NormalizeRotation(rotationSteps);
        return rotationSteps switch
        {
            0 => point,
            1 => new System.Windows.Point(point.Y, width - point.X),
            2 => new System.Windows.Point(width - point.X, height - point.Y),
            3 => new System.Windows.Point(height - point.Y, point.X),
            _ => point
        };
    }

    public static System.Windows.Point ReverseRotatePoint(System.Windows.Point point, double width, double height, int rotationSteps)
    {
        rotationSteps = NormalizeRotation(rotationSteps);
        return rotationSteps switch
        {
            0 => point,
            1 => new System.Windows.Point(width - point.Y, point.X),
            2 => new System.Windows.Point(width - point.X, height - point.Y),
            3 => new System.Windows.Point(point.Y, height - point.X),
            _ => point
        };
    }

    private static int NormalizeRotation(int rotationSteps) => ((rotationSteps % 4) + 4) % 4;
}
