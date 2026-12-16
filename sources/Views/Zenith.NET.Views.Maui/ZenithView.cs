namespace Zenith.NET.Views.Maui;

public partial class ZenithView : View, IZenithView
{
    public static readonly BindableProperty GraphicsContextProperty = BindableProperty.Create(nameof(GraphicsContext), typeof(GraphicsContext), typeof(ZenithView), propertyChanging: OnGraphicsContextChanging);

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

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || Handler is not ZenithViewHandler handler)
        {
            return;
        }

        handler.PlatformView.Present(GraphicsContext);
    }

    internal void OnPresenting(PresentingEventArgs args)
    {
        Presenting?.Invoke(this, args);
    }

    private static void OnGraphicsContextChanging(BindableObject bindable, object oldValue, object newValue)
    {
        if (((ZenithView)bindable).Handler is ZenithViewHandler handler)
        {
            handler.PlatformView.ReleaseResources();
        }
    }
}
