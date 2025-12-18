using System.Text;
using System.Windows;

namespace PdfReaderApp;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Register encoding provider for PDFsharp (requires Windows-1252)
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        base.OnStartup(e);
    }
}
