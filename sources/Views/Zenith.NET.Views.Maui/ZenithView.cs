namespace Zenith.NET.Views.Maui;

public partial class ZenithView : View, IZenithView
{
    public static readonly BindableProperty GraphicsContextProperty = BindableProperty.Create(nameof(GraphicsContext), typeof(GraphicsContext), typeof(ZenithView));

    public ZenithView()
    {
        Unloaded += (_, _) =>
        {
            if (Handler is ZenithViewHandler handler)
            {
                handler.PlatformView.ReleaseResources();
            }
        };
    }

    public GraphicsContext? GraphicsContext
    {
        get => (GraphicsContext?)GetValue(GraphicsContextProperty);
        set => SetValue(GraphicsContextProperty, value);
    }

    public Texture? Drawable => Handler is ZenithViewHandler handler ? handler.PlatformView.Drawable : null;

    public TextureLayout PresentLayout => MauiZenithView.PresentLayout;

    public void Present()
    {
        if (Handler is ZenithViewHandler handler)
        {
            handler.PlatformView.Present();
        }
    }
}
