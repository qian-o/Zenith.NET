namespace Zenith.NET.Views;

public interface IZenithView
{
    ViewPresentArgs? BeginPresent(GraphicsContext context, bool isVerticalSyncEnabled);

    void EndPresent(ViewPresentArgs args);

    void Release();
}
