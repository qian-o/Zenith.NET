using System.Runtime.Versioning;

namespace Zenith.NET.Views.Presenters;

[SupportedOSPlatform("windows")]
public class D3D11SwapChainViewPresenter(nint panel) : ViewPresenter
{
    private nint swapChain;
    private nint sharedTexture;
    private Texture drawable = null!;
    private float scaleX = 1.0f;
    private float scaleY = 1.0f;

    public void Scale(float scaleX, float scaleY)
    {
        this.scaleX = scaleX;
        this.scaleY = scaleY;
    }

    protected override void Create(GraphicsContext context, uint width, uint height)
    {
        swapChain = D3DInterop.CreateSwapChain(width, height);
        D3DInterop.SetPanelSwapChain(panel, swapChain);
        D3DInterop.CreateSharedTexture(context, width, height, out sharedTexture, out drawable);
    }

    protected override void Resize(GraphicsContext context, uint width, uint height)
    {
        D3DInterop.DestroySharedTexture(ref sharedTexture, ref drawable);
        D3DInterop.ResizeSwapChain(swapChain, width, height);
        D3DInterop.CreateSharedTexture(context, width, height, out sharedTexture, out drawable);
    }

    protected override void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits)
    {
        Bridge.Blit(texture, layout, drawable, TextureLayout.Common, waits);

        D3DInterop.SetSwapChainScale(swapChain, scaleX, scaleY);
        D3DInterop.PresentSwapChain(swapChain, sharedTexture);
    }

    protected override void ReleaseImpl()
    {
        D3DInterop.DestroySharedTexture(ref sharedTexture, ref drawable);
        D3DInterop.SetPanelSwapChain(panel, 0);
        D3DInterop.Release(ref swapChain);
    }
}
