namespace Zenith.NET.Views;

public interface IZenithView
{
    static PixelFormat Format { get; } = OperatingSystem.IsAndroid() ? PixelFormat.R8G8B8A8UNorm : PixelFormat.B8G8R8A8UNorm;

    GraphicsContext? GraphicsContext { get; set; }

    Texture? Drawable { get; }

    TextureLayout PresentLayout { get; }

    void Present();
}
