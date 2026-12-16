namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView
{
    public void Present(GraphicsContext context)
    {
        PresentImpl(context);
    }

    public void ReleaseResources()
    {
        ReleaseResourcesImpl();
    }
}
