using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView : SwapChainPanel, IZenithView
{
    public static readonly DependencyProperty GraphicsContextProperty = DependencyProperty.Register(nameof(GraphicsContext), typeof(GraphicsContext), typeof(ZenithView), new(null, OnGraphicsContextChanged));

    public ZenithView()
    {
        Unloaded += (_, _) => ReleaseResources();
    }

    public GraphicsContext? GraphicsContext
    {
        get => (GraphicsContext?)GetValue(GraphicsContextProperty);
        set => SetValue(GraphicsContextProperty, value);
    }

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || ActualWidth <= 0.0 || ActualHeight <= 0.0)
        {
            return;
        }

        PresentImpl(GraphicsContext);
    }

    private static void OnGraphicsContextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((ZenithView)sender).ReleaseResources();
    }
}
