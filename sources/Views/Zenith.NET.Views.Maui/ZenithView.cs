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
        set
        {
            if (Handler is ZenithViewHandler handler)
            {
                handler.PlatformView.ReleaseResources();
            }

            SetValue(GraphicsContextProperty, value);
        }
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
}
