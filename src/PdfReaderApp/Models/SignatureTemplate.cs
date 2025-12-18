namespace PdfReaderApp.Models;

public sealed class SignatureTemplate
{
    public required byte[] ImageBytes { get; init; }
    public required int PixelWidth { get; init; }
    public required int PixelHeight { get; init; }
    public double Dpi { get; init; } = 96.0;

    public double WidthInPoints => PixelWidth / Dpi * 72.0;
    public double HeightInPoints => PixelHeight / Dpi * 72.0;
}
