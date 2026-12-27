using Microsoft.Maui.Handlers;

namespace Zenith.NET.Views.Maui;

internal class ZenithViewHandler() : ViewHandler<ZenithView, MauiZenithView>(mapper, ViewCommandMapper)
{
    private static readonly PropertyMapper<ZenithView, ZenithViewHandler> mapper = new(ViewMapper)
    {
        [nameof(ZenithView.Background)] = static (_, _) => { }
    };

    protected override MauiZenithView CreatePlatformView()
    {
        return new(this);
    }

    protected override void DisconnectHandler(MauiZenithView platformView)
    {
        platformView.Release();

        base.DisconnectHandler(platformView);
    }
}
