namespace Zenith.NET.Views;

internal partial class ViewBridge : DisposableObject
{
    public ViewBridge(GraphicsContext context)
    {
        Context = context;
    }

    public GraphicsContext Context { get; }

    protected override void Destroy()
    {
    }

    public void Blit(CommandBuffer commandBuffer, Texture src, Buffer dst, uint width, uint height, bool rgba)
    {
        throw new NotImplementedException();
    }

    public void Blit(CommandBuffer commandBuffer, Texture src, Texture dst)
    {
        throw new NotImplementedException();
    }
}
