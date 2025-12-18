namespace PdfReaderApp.Models;

public readonly struct PdfBounds
{
    public PdfBounds(double left, double bottom, double right, double top)
    {
        Left = Math.Min(left, right);
        Right = Math.Max(left, right);
        Bottom = Math.Min(bottom, top);
        Top = Math.Max(bottom, top);
    }

    public double Left { get; }
    public double Bottom { get; }
    public double Right { get; }
    public double Top { get; }

    public double Width => Right - Left;
    public double Height => Top - Bottom;
}
