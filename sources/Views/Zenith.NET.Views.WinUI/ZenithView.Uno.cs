#if !WINDOWS
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Uno.UI.Composition.Drawing;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView
{
    private Surface? surface;

    private static TextureLayout PresentLayoutImpl => TextureLayout.CopySrc;

    private Texture? EnsureResources()
    {
        if (GraphicsContext is null || ActualWidth <= 0.0 || ActualHeight <= 0.0)
        {
            return null;
        }

        double scale = XamlRoot?.RasterizationScale ?? 1.0;
        uint width = (uint)Math.Ceiling(ActualWidth * scale);
        uint height = (uint)Math.Ceiling(ActualHeight * scale);

        if (surface is null || surface.Context != GraphicsContext || surface.Width != width || surface.Height != height)
        {
            ReleaseResources();

            surface = new(GraphicsContext, ElementCompositionPreview.GetElementVisual(this).Compositor, width, height);

            ElementCompositionPreview.SetElementChildVisual(this, surface.Visual);
        }

        surface.Visual.Size = new((float)ActualWidth, (float)ActualHeight);

        return surface.Drawable;
    }

    private void PresentImpl()
    {
        surface?.Present();
    }

    private void ReleaseResources()
    {
        if (surface is not null)
        {
            ElementCompositionPreview.SetElementChildVisual(this, null);

            surface.Dispose();
            surface = null;
        }
    }
}

internal unsafe class Surface : ReadbackSurface
{
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_CompositionTarget")]
    [return: UnsafeAccessorType("Uno.UI.Composition.ICompositionTarget, Uno.UI.Composition")]
    private static extern object? GetCompositionTarget(Visual visual);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Renderer")]
    private static extern IDrawingFactory? GetRenderer(CompositionTarget target);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Microsoft.UI.Composition.CompositionImageSurface, Uno.UI.Composition")]
    private static extern object CreateImageSurface(ITexture texture);

    private readonly void* pixels;
    private readonly CompositionSurfaceBrush brush;

    private CompositionObject? imageSurface;

    public Surface(GraphicsContext context, Compositor compositor, uint width, uint height) : base(context, width, height)
    {
        pixels = NativeMemory.Alloc((nuint)width * height * 4);

        brush = compositor.CreateSurfaceBrush();
        brush.Stretch = CompositionStretch.Fill;

        Visual = compositor.CreateSpriteVisual();
        Visual.Brush = brush;
    }

    public SpriteVisual Visual { get; }

    public void Present()
    {
        if (GetCompositionTarget(Visual) is not CompositionTarget target || GetRenderer(target) is not IDrawingFactory renderer)
        {
            return;
        }

        Flush((nint)pixels, Width * 4, bgra: true);

        ITexture texture = renderer.CreateTexture((int)Width, (int)Height, new(pixels, (int)(Width * Height * 4)));
        CompositionObject next = (CompositionObject)CreateImageSurface(texture);

        brush.Surface = (ICompositionSurface)next;

        imageSurface?.Dispose();
        imageSurface = next;
    }

    protected override void Destroy()
    {
        Visual.Dispose();
        brush.Dispose();
        imageSurface?.Dispose();
        NativeMemory.Free(pixels);

        base.Destroy();
    }
}
#endif
