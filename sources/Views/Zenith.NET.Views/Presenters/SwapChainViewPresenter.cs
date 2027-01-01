namespace Zenith.NET.Views.Presenters;

public class SwapChainViewPresenter(Func<uint, uint, Surface> createSurface) : ViewPresenter
{
    private SwapChain swapChain = null!;

    protected override void Create(GraphicsContext context, uint width, uint height)
    {
        swapChain = context.CreateSwapChain(new()
        {
            Surface = createSurface(width, height),
            Format = ViewHelper.SurfaceFormat,
            IsVerticalSyncEnabled = true
        });
    }

    protected override void Resize(GraphicsContext context, uint width, uint height)
    {
        swapChain.Resize(width, height);
    }

    protected override void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits)
    {
        Bridge.Blit(texture, layout, swapChain.Drawable, TextureLayout.Present, waits);

        swapChain.Present();
    }

    protected override void ReleaseImpl()
    {
        swapChain.Dispose();
        swapChain = null!;
    }
}
