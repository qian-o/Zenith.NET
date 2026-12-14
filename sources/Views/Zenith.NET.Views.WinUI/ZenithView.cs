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

    public Texture? Drawable => EnsureResources();

    public TextureLayout PresentLayout => PresentLayoutImpl;

    public void Present()
    {
        PresentImpl();
    }

    private static void OnGraphicsContextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ZenithView)d).ReleaseResources();
    }
}
