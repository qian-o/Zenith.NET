namespace Zenith.NET.Views;

public closed class ViewPresenter
{
    private ViewBridge? bridge;

    public uint Width { get; private set; }

    public uint Height { get; private set; }

    internal ViewBridge Bridge => bridge!;

    public bool Present(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits, uint width, uint height)
    {
        if (width is 0 || height is 0)
        {
            foreach (Submission wait in waits)
            {
                wait.Wait();
            }

            return false;
        }

        if (bridge is null || bridge.Context != texture.Context)
        {
            ViewBridge currentBridge = Extensions.GetBridge(texture.Context);

            Release();

            CreateImpl(currentBridge.Context, width, height);

            bridge = currentBridge;
            bridge.Register(this);

            Width = width;
            Height = height;
        }
        else if (Width != width || Height != height)
        {
            ResizeImpl(bridge.Context, width, height);

            Width = width;
            Height = height;
        }

        PresentImpl(texture, layout, waits);

        return true;
    }

    public void Release()
    {
        if (bridge is null)
        {
            return;
        }

        bridge.Unregister(this);
        bridge = null;

        Width = 0;
        Height = 0;

        ReleaseImpl();
    }

    protected abstract void CreateImpl(GraphicsContext context, uint width, uint height);

    protected abstract void ResizeImpl(GraphicsContext context, uint width, uint height);

    protected abstract void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits);

    protected abstract void ReleaseImpl();
}
