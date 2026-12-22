namespace Zenith.NET.Views;

public interface IZenithView
{
    GraphicsResource? BeginPresent(GraphicsContext context, out uint width, out uint height, out bool rgba, out TextureLayout finalLayout);

    void EndPresent();
}
