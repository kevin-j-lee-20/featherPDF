using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfReaderApp.Models;

public sealed class SignaturePlacementViewModel : ObservableObject
{
    private double _canvasLeft;
    private double _canvasTop;
    private double _canvasWidth;
    private double _canvasHeight;

    public SignaturePlacementViewModel(SignatureTemplate template, PdfBounds bounds)
    {
        Template = template;
        Bounds = bounds;
        Image = LoadImage(template.ImageBytes);
    }

    public SignatureTemplate Template { get; }

    public PdfBounds Bounds { get; private set; }

    public ImageSource Image { get; }

    public double CanvasLeft
    {
        get => _canvasLeft;
        private set => SetProperty(ref _canvasLeft, value);
    }

    public double CanvasTop
    {
        get => _canvasTop;
        private set => SetProperty(ref _canvasTop, value);
    }

    public double CanvasWidth
    {
        get => _canvasWidth;
        private set => SetProperty(ref _canvasWidth, value);
    }

    public double CanvasHeight
    {
        get => _canvasHeight;
        private set => SetProperty(ref _canvasHeight, value);
    }

    public void UpdateLayout(double pdfWidth, double pdfHeight, double scaleX, double scaleY, int rotationSteps)
    {
        var transformed = GeometryHelper.TransformBounds(Bounds, pdfWidth, pdfHeight, rotationSteps);
        var rotatedSize = GeometryHelper.GetRotatedPageSize(pdfWidth, pdfHeight, rotationSteps);
        CanvasLeft = transformed.Left * scaleX;
        CanvasTop = (rotatedSize.Height - transformed.Top) * scaleY;
        CanvasWidth = transformed.Width * scaleX;
        CanvasHeight = transformed.Height * scaleY;
    }

    public void UpdateBounds(PdfBounds newBounds)
    {
        Bounds = newBounds;
    }

    private static ImageSource LoadImage(byte[] bytes)
    {
        using var ms = new MemoryStream(bytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = ms;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
