using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PdfReaderApp.Models;

using WpfPoint = System.Windows.Point;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace PdfReaderApp.Views;

public partial class PdfPageControl : System.Windows.Controls.UserControl
{
    public PdfPageControl()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page),
        typeof(PdfPageViewModel),
        typeof(PdfPageControl),
        new PropertyMetadata(null, OnPageChanged));

    public PdfPageViewModel? Page
    {
        get => (PdfPageViewModel?)GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    public event EventHandler<PageClickEventArgs>? PageClicked;
    public event EventHandler<PageMouseMoveEventArgs>? PageMouseMove;

    private static void OnPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PdfPageControl control)
        {
            control.DataContext = e.NewValue;
        }
    }

    private void OverlayCanvas_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Page == null || !ReferenceEquals(e.OriginalSource, OverlayCanvas))
        {
            return;
        }

        var point = e.GetPosition(OverlayCanvas);
        PageClicked?.Invoke(this, new PageClickEventArgs(Page, point));
    }

    private void OverlayCanvas_OnMouseMove(object sender, MouseEventArgs e)
    {
        if (Page == null)
        {
            return;
        }

        var point = e.GetPosition(OverlayCanvas);
        PageMouseMove?.Invoke(this, new PageMouseMoveEventArgs(Page, point));
    }
}

public sealed class PageClickEventArgs : EventArgs
{
    public PageClickEventArgs(PdfPageViewModel page, WpfPoint point)
    {
        Page = page;
        CanvasPoint = point;
    }

    public PdfPageViewModel Page { get; }

    public WpfPoint CanvasPoint { get; }
}

public sealed class PageMouseMoveEventArgs : EventArgs
{
    public PageMouseMoveEventArgs(PdfPageViewModel page, WpfPoint point)
    {
        Page = page;
        CanvasPoint = point;
    }

    public PdfPageViewModel Page { get; }

    public WpfPoint CanvasPoint { get; }
}
