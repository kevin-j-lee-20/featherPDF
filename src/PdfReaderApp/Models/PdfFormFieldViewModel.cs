using System.Windows;

namespace PdfReaderApp.Models;

public abstract class PdfFormFieldViewModel : ObservableObject
{
    private double _canvasLeft;
    private double _canvasTop;
    private double _canvasWidth;
    private double _canvasHeight;
    private bool _isDirty;

    protected PdfFormFieldViewModel(PdfFormField field)
    {
        Field = field;
    }

    public PdfFormField Field { get; }

    public string Name => Field.Name;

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

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public abstract FormFieldType FieldType { get; }

    public void UpdateLayout(double pdfWidth, double pdfHeight, double scaleX, double scaleY, int rotationSteps)
    {
        var transformed = GeometryHelper.TransformBounds(Field.Bounds, pdfWidth, pdfHeight, rotationSteps);
        var rotatedSize = GeometryHelper.GetRotatedPageSize(pdfWidth, pdfHeight, rotationSteps);
        CanvasLeft = transformed.Left * scaleX;
        CanvasTop = (rotatedSize.Height - transformed.Top) * scaleY;
        CanvasWidth = transformed.Width * scaleX;
        CanvasHeight = transformed.Height * scaleY;
    }

    protected void MarkDirty()
    {
        if (!IsDirty)
        {
            IsDirty = true;
        }
    }

    public void ClearDirty() => IsDirty = false;

    public abstract void LoadFromDescriptor();

    public abstract void PushValueToDescriptor();
}
