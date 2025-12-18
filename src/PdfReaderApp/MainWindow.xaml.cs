using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfReaderApp.Models;
using PdfReaderApp.Services;
using PdfReaderApp.Views;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.Annotations;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using PdfiumViewer;
using WinForms = System.Windows.Forms;
using Point = System.Windows.Point;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Cursors = System.Windows.Input.Cursors;

using PdfSharpDocument = PdfSharp.Pdf.PdfDocument;
using PdfiumDocument = PdfiumViewer.PdfDocument;
using WpfMessageBox = System.Windows.MessageBox;
using WpfOpenFileDialog = Microsoft.Win32.OpenFileDialog;
using WpfSaveFileDialog = Microsoft.Win32.SaveFileDialog;
using WpfCursors = System.Windows.Input.Cursors;

namespace PdfReaderApp;

public partial class MainWindow : Window
{
    private const int RenderDpi = 160;

    private PdfiumDocument? _pdfDocument;
    private PdfSharpDocument? _editableDocument;
    private readonly List<PdfPageViewModel> _pages = new();
    private readonly List<PdfPageControl> _pageControls = new();
    private readonly Dictionary<string, PdfAcroField> _fieldLookup = new(StringComparer.Ordinal);
    private SignatureTemplate? _signatureTemplate;
    private bool _isSignaturePlacementActive;
    private System.Windows.Controls.Image? _signaturePreviewImage;
    private double _zoomFactor = 1.0;
    private int _rotationSteps;
    private bool _hasPendingChanges;
    private string? _currentFilePath;

    public MainWindow()
    {
        InitializeComponent();
        
        // Fix for right-aligned menu dropdowns (WPF bug with SystemParameters.MenuDropAlignment)
        SetMenuDropAlignment();
        SystemParameters.StaticPropertyChanged += (s, e) => SetMenuDropAlignment();
        
        // Force menu popups to align left
        this.Loaded += (s, e) => {
            foreach (var item in new[] { "File", "View", "Signature" }) {
                var menuItem = (MenuItem)this.FindName(item + "MenuItem");
                if (menuItem != null) {
                    menuItem.FlowDirection = System.Windows.FlowDirection.LeftToRight;
                }
            }
        };
        
        // Force left-to-right flow direction
        this.FlowDirection = System.Windows.FlowDirection.LeftToRight;
        System.Diagnostics.Debug.WriteLine($"Window FlowDirection: {this.FlowDirection}");
        
        PreviewKeyDown += HandlePreviewKeyDown;
        PreviewMouseWheel += HandleMouseWheel;
        Closing += HandleClosing;
        Loaded += (_, _) => UpdateStatus(_pendingStatusMessage);
    }

    private void OpenFile(object sender, RoutedEventArgs e)
    {
        var dialog = new WpfOpenFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == true)
        {
            LoadDocument(dialog.FileName);
        }
    }

    private void LoadDocument(string filePath)
    {
        try
        {
            Cursor = WpfCursors.Wait;
            DisposeDocuments();
            _pdfDocument = PdfiumDocument.Load(filePath);
            _editableDocument = PdfReader.Open(filePath, PdfDocumentOpenMode.Modify);
            _currentFilePath = filePath;
            FileLabel.Text = System.IO.Path.GetFileName(filePath);
            Title = $"{System.IO.Path.GetFileName(filePath)} - Feather PDF";

            CacheFieldLookup();
            var descriptors = PdfFormService.ExtractFields(_editableDocument);
            BuildPages(descriptors);
            RenderAllPages();
            DisplayPages();
            _hasPendingChanges = false;
            UpdateStatus($"Loaded {System.IO.Path.GetFileName(filePath)}");
        }
        catch (Exception ex)
        {
            var errorMsg = $"Failed to open PDF: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}";
            WpfMessageBox.Show(this, errorMsg, "PDF", MessageBoxButton.OK, MessageBoxImage.Error);
            DisposeDocuments();
        }
        finally
        {
            Cursor = WpfCursors.Arrow;
        }
    }

    private void CacheFieldLookup()
    {
        _fieldLookup.Clear();
        if (_editableDocument?.AcroForm == null)
        {
            return;
        }

        foreach (var item in _editableDocument.AcroForm.Fields)
        {
            if (item is PdfAcroField field)
            {
                IndexField(field);
            }
            else if (item is PdfReference reference && reference.Value is PdfAcroField refField)
            {
                IndexField(refField);
            }
        }
    }

    private void IndexField(PdfAcroField field)
    {
        if (!string.IsNullOrWhiteSpace(field.Name))
        {
            _fieldLookup[field.Name] = field;
        }

        foreach (PdfAcroField child in field.Fields)
        {
            IndexField(child);
        }
    }

    private void BuildPages(IReadOnlyList<PdfFormField> descriptors)
    {
        _pages.Clear();
        var grouped = descriptors.GroupBy(f => f.PageIndex).ToDictionary(g => g.Key, g => g.ToList());
        if (_editableDocument == null)
        {
            return;
        }

        for (var i = 0; i < _editableDocument.Pages.Count; i++)
        {
            var pdfPage = _editableDocument.Pages[i];
            var viewModel = new PdfPageViewModel(i + 1, pdfPage.Width.Point, pdfPage.Height.Point)
            {
                RotationSteps = _rotationSteps
            };

            if (grouped.TryGetValue(i, out var fields))
            {
                foreach (var field in fields)
                {
                    var fieldVm = CreateFieldViewModel(field);
                    fieldVm.PropertyChanged += HandleFieldPropertyChanged;
                    viewModel.Fields.Add(fieldVm);
                }
            }

            _pages.Add(viewModel);
        }
    }

    private static PdfFormFieldViewModel CreateFieldViewModel(PdfFormField descriptor) => descriptor.FieldType switch
    {
        FormFieldType.Checkbox => new CheckboxFormFieldViewModel(descriptor),
        FormFieldType.ComboBox or FormFieldType.ListBox => new ChoiceFormFieldViewModel(descriptor),
        _ => new TextFormFieldViewModel(descriptor)
    };

    private void RenderAllPages()
    {
        if (_pdfDocument == null)
        {
            return;
        }

        foreach (var page in _pages)
        {
            RenderPage(page);
        }
    }

    private void RenderPage(PdfPageViewModel page)
    {
        if (_pdfDocument == null)
        {
            return;
        }

        var pageIndex = page.PageNumber - 1;
        var widthPixels = Math.Max(1, (int)Math.Round(page.PdfWidth / 72.0 * RenderDpi));
        var heightPixels = Math.Max(1, (int)Math.Round(page.PdfHeight / 72.0 * RenderDpi));
        using var renderedImage = _pdfDocument.Render(pageIndex, widthPixels, heightPixels, RenderDpi, RenderDpi, true);
        using var bitmap = new Bitmap(renderedImage);
        if (_rotationSteps != 0)
        {
            var rotate = (_rotationSteps % 4) switch
            {
                1 => RotateFlipType.Rotate90FlipNone,
                2 => RotateFlipType.Rotate180FlipNone,
                3 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone
            };

            bitmap.RotateFlip(rotate);
        }

        page.RotationSteps = _rotationSteps;
        page.UpdateScaling(bitmap.Width, bitmap.Height);
        page.Image = ConvertBitmap(bitmap);
        page.RefreshFieldLayouts();
    }

    private static ImageSource ConvertBitmap(Bitmap bitmap)
    {
        var handle = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(handle);
        }
    }

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private void DisplayPages()
    {
        PagesHost.Children.Clear();
        _pageControls.Clear();
        foreach (var page in _pages)
        {
            foreach (var field in page.Fields)
            {
                field.PropertyChanged -= HandleFieldPropertyChanged;
            }
        }
        foreach (var page in _pages)
        {
            var control = new PdfPageControl
            {
                Page = page
            };
            control.PageClicked += HandlePageClicked;
            control.LayoutTransform = new ScaleTransform(_zoomFactor, _zoomFactor);
            PagesHost.Children.Add(control);
            _pageControls.Add(control);
        }
    }

    private void ZoomChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _zoomFactor = e.NewValue;
        ApplyZoom();
    }

    private void SetZoom(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.Tag is string tagStr && double.TryParse(tagStr, out var zoom))
        {
            ZoomSlider.Value = zoom;
        }
    }

    private void ApplyZoom()
    {
        foreach (var control in _pageControls)
        {
            control.LayoutTransform = new ScaleTransform(_zoomFactor, _zoomFactor);
        }

        UpdateStatus($"Zoom {(_zoomFactor * 100):F0}%");
    }

    private void RotateLeft(object sender, RoutedEventArgs e)
    {
        if (!EnsureDocumentLoaded())
        {
            return;
        }

        _rotationSteps = (_rotationSteps + 3) % 4;
        UpdateRotation();
    }

    private void RotateRight(object sender, RoutedEventArgs e)
    {
        if (!EnsureDocumentLoaded())
        {
            return;
        }

        _rotationSteps = (_rotationSteps + 1) % 4;
        UpdateRotation();
    }

    private void UpdateRotation()
    {
        foreach (var page in _pages)
        {
            page.RotationSteps = _rotationSteps;
        }

        RenderAllPages();
        DisplayPages();
        MarkDirty();
    }

    private void SaveFile(object sender, RoutedEventArgs e)
    {
        if (!EnsureDocumentLoaded())
        {
            return;
        }

        if (string.IsNullOrEmpty(_currentFilePath))
        {
            SaveFileAs(sender, e);
            return;
        }

        PersistDocument(_currentFilePath);
    }

    private void SaveFileAs(object sender, RoutedEventArgs e)
    {
        if (!EnsureDocumentLoaded())
        {
            return;
        }

        var dialog = new WpfSaveFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            FileName = string.IsNullOrEmpty(_currentFilePath) ? "document.pdf" : System.IO.Path.GetFileName(_currentFilePath)
        };

        if (dialog.ShowDialog(this) == true)
        {
            PersistDocument(dialog.FileName);
        }
    }

    private void PersistDocument(string path)
    {
        if (_editableDocument == null)
        {
            return;
        }

        PushFieldValues();
        ApplyFieldsToPdf();
        ApplyRotationToPages();
        ApplySignatures();
        
        // Save to temp file first if overwriting current file
        var isSameFile = string.Equals(path, _currentFilePath, StringComparison.OrdinalIgnoreCase);
        var tempPath = isSameFile ? Path.GetTempFileName() : path;
        
        _editableDocument.Save(tempPath);
        
        // Close documents to release file locks
        DisposeDocuments();
        
        // If saving to same file, replace it with temp file
        if (isSameFile)
        {
            File.Delete(path);
            File.Move(tempPath, path);
        }
        
        // Reload the document
        _pdfDocument = PdfiumDocument.Load(path);
        _editableDocument = PdfReader.Open(path, PdfDocumentOpenMode.Modify);
        _currentFilePath = path;
        _hasPendingChanges = false;
        Title = $"{System.IO.Path.GetFileName(path)} - Feather PDF";
        FileLabel.Text = System.IO.Path.GetFileName(path);
        
        // Rebuild the view
        CacheFieldLookup();
        var descriptors = PdfFormService.ExtractFields(_editableDocument);
        BuildPages(descriptors);
        RenderAllPages();
        DisplayPages();
        
        UpdateStatus($"Saved {System.IO.Path.GetFileName(path)}");
    }

    private void PushFieldValues()
    {
        foreach (var page in _pages)
        {
            foreach (var field in page.Fields)
            {
                field.PushValueToDescriptor();
            }
        }
    }

    private void ApplyFieldsToPdf()
    {
        if (_editableDocument == null)
        {
            return;
        }

        // Write values directly to page annotations
        for (var pageIndex = 0; pageIndex < _editableDocument.Pages.Count && pageIndex < _pages.Count; pageIndex++)
        {
            var page = _editableDocument.Pages[pageIndex];
            var pageViewModel = _pages[pageIndex];
            
            if (page.Annotations == null)
            {
                continue;
            }

            foreach (var fieldViewModel in pageViewModel.Fields)
            {
                var fieldName = fieldViewModel.Name;
                if (string.IsNullOrWhiteSpace(fieldName))
                {
                    continue;
                }

                // Find matching annotation by name
                foreach (PdfAnnotation annotation in page.Annotations)
                {
                    var annotName = annotation.Elements.GetString("/T");
                    if (annotName == fieldName)
                    {
                        ApplyFieldValueToAnnotation(annotation, fieldViewModel.Field);
                        break;
                    }
                }

                fieldViewModel.ClearDirty();
            }
        }

        if (_editableDocument.AcroForm != null)
        {
            _editableDocument.AcroForm.Elements.SetBoolean("/NeedAppearances", true);
        }
    }

    private static void ApplyFieldValueToAnnotation(PdfAnnotation annotation, PdfFormField descriptor)
    {
        switch (descriptor.FieldType)
        {
            case FormFieldType.Checkbox:
                var name = descriptor.BoolValue ? new PdfName("/Yes") : new PdfName("/Off");
                annotation.Elements["/V"] = name;
                annotation.Elements["/AS"] = name;
                break;
                
            case FormFieldType.ComboBox:
            case FormFieldType.ListBox:
            case FormFieldType.Text:
                var textValue = descriptor.TextValue ?? string.Empty;
                annotation.Elements["/V"] = new PdfString(textValue);
                break;
        }
    }

    private void ApplyRotationToPages()
    {
        if (_editableDocument == null)
        {
            return;
        }

        var rotation = (_rotationSteps * 90) % 360;
        foreach (PdfPage page in _editableDocument.Pages)
        {
            page.Rotate = rotation;
        }
    }

    private void ApplySignatures()
    {
        if (_editableDocument == null)
        {
            return;
        }

        for (var i = 0; i < _pages.Count; i++)
        {
            var viewModel = _pages[i];
            if (viewModel.Signatures.Count == 0)
            {
                continue;
            }

            var pdfPage = _editableDocument.Pages[i];
            using var gfx = XGraphics.FromPdfPage(pdfPage, XGraphicsPdfPageOptions.Append);
            foreach (var signature in viewModel.Signatures)
            {
                var bounds = signature.Bounds;
                using var ms = new MemoryStream(signature.Template.ImageBytes);
                using var image = XImage.FromStream(ms);
                var yTop = pdfPage.Height.Point - bounds.Top;
                gfx.DrawImage(image, bounds.Left, yTop, bounds.Width, bounds.Height);
            }
        }
    }

    private void PrintFile(object sender, RoutedEventArgs e)
    {
        if (_pdfDocument == null)
        {
            WpfMessageBox.Show(this, "Open a PDF before printing.", "Print", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        using var dialog = new WinForms.PrintDialog
        {
            AllowSomePages = false,
            AllowCurrentPage = false,
            UseEXDialog = true
        };

        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
        {
            using var printDocument = _pdfDocument.CreatePrintDocument();
            printDocument.PrinterSettings = dialog.PrinterSettings;
            printDocument.Print();
        }
    }

    private void CreateSignature(object sender, RoutedEventArgs e)
    {
        var dialog = new SignatureDialog
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && dialog.Template != null)
        {
            _signatureTemplate = dialog.Template;
            StartSignaturePlacement();
        }
    }

    private void BeginSignaturePlacement(object sender, RoutedEventArgs e)
    {
        if (_signatureTemplate == null)
        {
            CreateSignature(sender, e);
            return;
        }

        StartSignaturePlacement();
    }

    private void StartSignaturePlacement()
    {
        _isSignaturePlacementActive = true;
        Mouse.OverrideCursor = Cursors.Cross;
        CreateSignaturePreview();
        UpdateStatus("Click to place signature, Esc to cancel");
    }

    private void CreateSignaturePreview()
    {
        if (_signatureTemplate == null) return;

        // Create preview image
        using var ms = new MemoryStream(_signatureTemplate.ImageBytes);
        var bitmapImage = new BitmapImage();
        bitmapImage.BeginInit();
        bitmapImage.StreamSource = ms;
        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
        bitmapImage.EndInit();
        bitmapImage.Freeze();

        _signaturePreviewImage = new System.Windows.Controls.Image
        {
            Source = bitmapImage,
            Opacity = 0.6,
            IsHitTestVisible = false
        };

        // Add to PagesHost as overlay
        PagesHost.Children.Add(_signaturePreviewImage);
        Canvas.SetZIndex(_signaturePreviewImage, 1000);
        
        // Subscribe to mouse move
        PagesHost.MouseMove += PagesHost_MouseMove;
    }

    private void PagesHost_MouseMove(object sender, MouseEventArgs e)
    {
        if (_signaturePreviewImage == null || _signatureTemplate == null) return;

        var position = e.GetPosition(PagesHost);
        var scale = SignatureSizeSlider.Value * _zoomFactor;
        var width = _signatureTemplate.WidthInPoints * scale;
        var height = _signatureTemplate.HeightInPoints * scale;

        _signaturePreviewImage.Width = width;
        _signaturePreviewImage.Height = height;
        Canvas.SetLeft(_signaturePreviewImage, position.X - width / 2);
        Canvas.SetTop(_signaturePreviewImage, position.Y - height / 2);
    }

    private void RemoveSignaturePreview()
    {
        if (_signaturePreviewImage != null)
        {
            PagesHost.Children.Remove(_signaturePreviewImage);
            PagesHost.MouseMove -= PagesHost_MouseMove;
            _signaturePreviewImage = null;
        }
        Mouse.OverrideCursor = null;
    }

    private void ClearSignatures(object sender, RoutedEventArgs e)
    {
        if (!EnsureDocumentLoaded())
        {
            return;
        }

        foreach (var page in _pages)
        {
            page.Signatures.Clear();
            page.RefreshFieldLayouts();
        }

        MarkDirty();
    }

    private void HandleFieldPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is TextFormFieldViewModel && e.PropertyName == nameof(TextFormFieldViewModel.Text))
        {
            MarkDirty();
            return;
        }

        if (sender is CheckboxFormFieldViewModel && e.PropertyName == nameof(CheckboxFormFieldViewModel.IsChecked))
        {
            MarkDirty();
            return;
        }

        if (sender is ChoiceFormFieldViewModel && e.PropertyName == nameof(ChoiceFormFieldViewModel.SelectedOption))
        {
            MarkDirty();
        }
    }

    private void HandlePageClicked(object? sender, PageClickEventArgs e)
    {
        if (!_isSignaturePlacementActive || _signatureTemplate == null)
        {
            return;
        }

        var pdfPoint = ConvertCanvasToPdf(e.CanvasPoint, e.Page);
        var bounds = CreateSignatureBounds(pdfPoint, e.Page);
        var placement = new SignaturePlacementViewModel(_signatureTemplate, bounds);
        e.Page.Signatures.Add(placement);
        placement.UpdateLayout(e.Page.PdfWidth, e.Page.PdfHeight, e.Page.ScaleX, e.Page.ScaleY, e.Page.RotationSteps);
        e.Page.RefreshFieldLayouts();
        MarkDirty();
        
        // Keep placement mode active for multiple signatures
        UpdateStatus("Signature placed. Click to place another, Esc to exit");
    }

    private static Point ConvertCanvasToPdf(Point canvasPoint, PdfPageViewModel page)
    {
        var rotatedSize = GeometryHelper.GetRotatedPageSize(page.PdfWidth, page.PdfHeight, page.RotationSteps);
        var xRotated = canvasPoint.X / page.ScaleX;
        var yRotated = rotatedSize.Height - (canvasPoint.Y / page.ScaleY);
        return GeometryHelper.ReverseRotatePoint(new Point(xRotated, yRotated), page.PdfWidth, page.PdfHeight, page.RotationSteps);
    }

    private PdfBounds CreateSignatureBounds(Point pdfPoint, PdfPageViewModel page)
    {
        var template = _signatureTemplate ?? throw new InvalidOperationException("Missing signature template");
        var scale = SignatureSizeSlider.Value;
        var width = template.WidthInPoints * scale;
        var height = template.HeightInPoints * scale;
        var left = Math.Clamp(pdfPoint.X - width / 2, 0, Math.Max(0, page.PdfWidth - width));
        var bottom = Math.Clamp(pdfPoint.Y - height / 2, 0, Math.Max(0, page.PdfHeight - height));
        return new PdfBounds(left, bottom, left + width, bottom + height);
    }

    private void HandlePreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _isSignaturePlacementActive)
        {
            _isSignaturePlacementActive = false;
            RemoveSignaturePreview();
            UpdateStatus("Signature placement cancelled.");
        }
    }

    private void HandleMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            var delta = e.Delta > 0 ? 0.1 : -0.1;
            ZoomSlider.Value = Math.Clamp(ZoomSlider.Value + delta, ZoomSlider.Minimum, ZoomSlider.Maximum);
        }
    }

    private void HandleClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_hasPendingChanges)
        {
            var result = WpfMessageBox.Show(this, "You have unsaved changes. Exit anyway?", "PDF Reader",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
        }
    }

    private bool EnsureDocumentLoaded()
    {
        if (_pdfDocument != null && _editableDocument != null)
        {
            return true;
        }

        WpfMessageBox.Show(this, "Open a PDF first.", "PDF", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private void PrintStatus(string message)
    {
        StatusText.Text = message;
    }

    private string _pendingStatusMessage = "Ready";

    private void UpdateStatus(string message)
    {
        _pendingStatusMessage = message;
        if (StatusText != null)
        {
            StatusText.Text = message;
        }
    }

    private void MarkDirty()
    {
        _hasPendingChanges = true;
        UpdateStatus("Unsaved edits");
    }

    private void DisposeDocuments()
    {
        foreach (var control in _pageControls)
        {
            control.PageClicked -= HandlePageClicked;
        }

        _pageControls.Clear();
        PagesHost.Children.Clear();
        _pages.Clear();
        _fieldLookup.Clear();
        _pdfDocument?.Dispose();
        _pdfDocument = null;
        _editableDocument?.Close();
        _editableDocument = null;
        _hasPendingChanges = false;
        _rotationSteps = 0;
        _signatureTemplate = null;
        _isSignaturePlacementActive = false;
        FileLabel.Text = "No file";
        UpdateStatus("Ready");
    }
    private static void SetMenuDropAlignment()
    {
        var field = typeof(SystemParameters).GetField(
            "_menuDropAlignment",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (field != null && SystemParameters.MenuDropAlignment)
        {
            field.SetValue(null, false);
        }
    }

}
