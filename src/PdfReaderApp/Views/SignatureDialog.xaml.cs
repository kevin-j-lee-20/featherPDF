using System.IO;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfReaderApp.Models;

using WpfMessageBox = System.Windows.MessageBox;

namespace PdfReaderApp.Views;

public partial class SignatureDialog : Window
{
    public SignatureDialog()
    {
        InitializeComponent();
    }

    public new SignatureTemplate? Template { get; private set; }

    private void ClearCanvas(object sender, RoutedEventArgs e)
    {
        SignatureCanvas.Strokes.Clear();
    }

    private void Cancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Accept(object sender, RoutedEventArgs e)
    {
        if (SignatureCanvas.Strokes.Count == 0)
        {
            WpfMessageBox.Show(this, "Please draw a signature before continuing.", "Signature", MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var width = Math.Max(1, (int)Math.Ceiling(SignatureCanvas.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(SignatureCanvas.ActualHeight));
        var render = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        render.Render(SignatureCanvas);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(render));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        Template = new SignatureTemplate
        {
            ImageBytes = ms.ToArray(),
            PixelWidth = width,
            PixelHeight = height,
            Dpi = 96
        };

        DialogResult = true;
        Close();
    }
}
