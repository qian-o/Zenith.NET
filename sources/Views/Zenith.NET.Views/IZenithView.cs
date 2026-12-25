namespace Zenith.NET.Views;

public interface IZenithView
{
    ViewPresentArgs? BeginPresent(GraphicsContext context);

    void EndPresent(ViewPresentArgs args);

    void Release();
}
