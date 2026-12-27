using Microsoft.Maui.Handlers;

namespace Zenith.NET.Views.Maui;

internal class ZenithViewHandler() : ViewHandler<ZenithView, MauiZenithView>(ViewMapper, ViewCommandMapper)
{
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
