using Microsoft.Maui.Handlers;

namespace Zenith.NET.Views.Maui;

internal class ZenithViewHandler() : ViewHandler<ZenithView, MauiZenithView>(mapper)
{
    private static readonly PropertyMapper<ZenithView, ZenithViewHandler> mapper = new(ViewMapper)
    {
        [nameof(ZenithView.Background)] = MapBackground,
        [nameof(ZenithView.GraphicsContext)] = MapGraphicsContext
    };

    protected override MauiZenithView CreatePlatformView()
    {
        return new(this);
    }

    protected override void DisconnectHandler(MauiZenithView platformView)
    {
        platformView.ReleaseResources();

        base.DisconnectHandler(platformView);
    }

    private static void MapBackground(ZenithViewHandler handler, ZenithView view)
    {
        // ZenithView does not support Background property.
    }

    private static void MapGraphicsContext(ZenithViewHandler handler, ZenithView view)
    {
        handler.PlatformView.ReleaseResources();
    }
}
