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
}
