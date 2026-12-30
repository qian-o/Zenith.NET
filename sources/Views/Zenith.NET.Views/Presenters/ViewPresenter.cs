namespace Zenith.NET.Views;

public closed class ViewPresenter
{
    private ViewBridge? bridge;

    public uint Width { get; private set; }

    public uint Height { get; private set; }

    internal ViewBridge Bridge => bridge!;

    public bool Present(Texture texture, TextureLayout layout, uint width, uint height, ReadOnlySpan<Submission> waits)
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
            Release();

            bridge = Extensions.GetBridge(texture.Context);
            bridge.Register(this);

            CreateImpl(texture.Context, width, height);

            Width = width;
            Height = height;
        }
        else if (Width != width || Height != height)
        {
            ResizeImpl(texture.Context, width, height);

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

        ReleaseImpl();

        Width = 0;
        Height = 0;

        bridge.Unregister(this);
        bridge = null;
    }

    protected abstract void CreateImpl(GraphicsContext context, uint width, uint height);

    protected abstract void ResizeImpl(GraphicsContext context, uint width, uint height);

    protected abstract void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits);

    protected abstract void ReleaseImpl();
}
