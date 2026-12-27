namespace Zenith.NET.Views;

public interface IZenithView
{
    void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits);
}
