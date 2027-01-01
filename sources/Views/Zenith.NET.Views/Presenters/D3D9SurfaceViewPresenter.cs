using System.Runtime.Versioning;

namespace Zenith.NET.Views.Presenters;

[SupportedOSPlatform("windows")]
public class D3D9SurfaceViewPresenter : ViewPresenter
{
    private nint d3d9RenderTarget;
    private nint d3d9RenderSurface;
    private nint d3d9SharedTexture;
    private nint d3d11RenderTarget;
    private Texture drawable = null!;

    public nint Surface => d3d9RenderSurface;

    protected override void Create(GraphicsContext context, uint width, uint height)
    {
        CreateResources(context, width, height);
    }

    protected override void Resize(GraphicsContext context, uint width, uint height)
    {
        DestroyResources();
        CreateResources(context, width, height);
    }

    protected override void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits)
    {
        Bridge.Blit(texture, layout, drawable, TextureLayout.Common, waits);

        D3DInterop.CopyTexture(d3d11RenderTarget, d3d9SharedTexture);
    }

    protected override void ReleaseImpl()
    {
        DestroyResources();
    }

    private void CreateResources(GraphicsContext context, uint width, uint height)
    {
        D3DInterop.CreateD3D9Surface(width, height, out d3d9RenderTarget, out d3d9RenderSurface, out d3d9SharedTexture);
        D3DInterop.CreateSharedTexture(context, width, height, out d3d11RenderTarget, out drawable);
    }

    private void DestroyResources()
    {
        D3DInterop.DestroySharedTexture(ref d3d11RenderTarget, ref drawable);
        D3DInterop.Release(ref d3d9SharedTexture);
        D3DInterop.Release(ref d3d9RenderSurface);
        D3DInterop.Release(ref d3d9RenderTarget);
    }
}
