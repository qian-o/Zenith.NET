namespace Zenith.NET.Views;

public class ViewChannel
{
    internal ViewChannel(GraphicsContext context, PixelFormat format, Action<Buffer>? onPresentToBuffer, Action<Texture, TextureLayout>? onPresentToTexture, Action<uint, uint> onResize)
    {
        Context = context;
        Format = format;
        OnPresentToBuffer = onPresentToBuffer;
        OnPresentToTexture = onPresentToTexture;
        OnResize = onResize;
    }

    public GraphicsContext Context { get; }

    public PixelFormat Format { get; }

    public Action<Buffer>? OnPresentToBuffer { get; }

    public Action<Texture, TextureLayout>? OnPresentToTexture { get; }

    public Action<uint, uint> OnResize { get; }
}
