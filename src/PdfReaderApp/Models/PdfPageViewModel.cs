using System.Collections.ObjectModel;
using System.Windows.Media;

namespace PdfReaderApp.Models;

public sealed class PdfPageViewModel : ObservableObject
{
    private ImageSource? _image;
    private double _renderWidth;
    private double _renderHeight;
    private double _scaleX = 1.0;
    private double _scaleY = 1.0;
    private int _rotationSteps;

    public PdfPageViewModel(int pageNumber, double pdfWidth, double pdfHeight)
    {
        PageNumber = pageNumber;
        PdfWidth = pdfWidth;
        PdfHeight = pdfHeight;
        Fields = new ObservableCollection<PdfFormFieldViewModel>();
        Signatures = new ObservableCollection<SignaturePlacementViewModel>();
    }

    public int PageNumber { get; }
    public double PdfWidth { get; }
    public double PdfHeight { get; }

    public ObservableCollection<PdfFormFieldViewModel> Fields { get; }

    public ObservableCollection<SignaturePlacementViewModel> Signatures { get; }

    public ImageSource? Image
    {
        get => _image;
        set => SetProperty(ref _image, value);
    }

    public double RenderWidth
    {
        get => _renderWidth;
        set => SetProperty(ref _renderWidth, value);
    }

    public double RenderHeight
    {
        get => _renderHeight;
        set => SetProperty(ref _renderHeight, value);
    }

    public double ScaleX
    {
        get => _scaleX;
        private set => SetProperty(ref _scaleX, value);
    }

    public double ScaleY
    {
        get => _scaleY;
        private set => SetProperty(ref _scaleY, value);
    }

    public int RotationSteps
    {
        get => _rotationSteps;
        set => SetProperty(ref _rotationSteps, ((value % 4) + 4) % 4);
    }

    public void UpdateScaling(double renderWidth, double renderHeight)
    {
        RenderWidth = renderWidth;
        RenderHeight = renderHeight;
        var rotatedSize = GeometryHelper.GetRotatedPageSize(PdfWidth, PdfHeight, RotationSteps);
        ScaleX = renderWidth / rotatedSize.Width;
        ScaleY = renderHeight / rotatedSize.Height;
    }

    public void RefreshFieldLayouts()
    {
        foreach (var field in Fields)
        {
            field.UpdateLayout(PdfWidth, PdfHeight, ScaleX, ScaleY, RotationSteps);
        }

        foreach (var signature in Signatures)
        {
            signature.UpdateLayout(PdfWidth, PdfHeight, ScaleX, ScaleY, RotationSteps);
        }
    }
}
