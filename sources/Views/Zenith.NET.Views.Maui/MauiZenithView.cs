namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView
{
    public static TextureLayout PresentLayout => PresentLayoutImpl;

    public Texture? Drawable => EnsureResources();

    public void Present()
    {
        PresentImpl();
    }

    public void ReleaseResources()
    {
        ReleaseResourcesImpl();
    }
}
