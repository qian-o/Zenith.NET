namespace Zenith.NET.Views;

public class PresentingEventArgs(GraphicsContext context, Texture drawable, TextureLayout presentLayout) : EventArgs
{
    public GraphicsContext Context { get; } = context;

    public Texture Drawable { get; } = drawable;

    public TextureLayout PresentLayout { get; } = presentLayout;
}
