#if !WINDOWS
using System.Runtime.CompilerServices;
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

            surface = new(GraphicsContext, width, height);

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
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "sk_color_get_bit_shift")]
    private static extern void GetBitShift([UnsafeAccessorType("SkiaSharp.SkiaApi, SkiaSharp")] object? target, int* a, int* r, int* g, int* b);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")]
    private static extern object CreateBitmap(int width, int height, bool isOpaque);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetImmutable")]
    private static extern void SetImmutable([UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "GetPixels")]
    private static extern nint GetPixels([UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "NotifyPixelsChanged")]
    private static extern void NotifyPixelsChanged([UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "FromBitmap")]
    [return: UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")]
    private static extern object FromBitmap([UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")] object? target, [UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Uno.UI.Composition.Drawing.SkiaTexture, Uno.UI.Composition.Skia")]
    private static extern object CreateTexture([UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")] object image);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Microsoft.UI.Composition.CompositionImageSurface, Uno.UI.Composition")]
    private static extern object CreateImageSurface(ITexture texture);

    private static readonly bool IsBgra = GetIsBgra();

    private readonly object?[] bitmaps = new object?[3];
    private readonly CompositionSurfaceBrush brush;

    private int index;

    public Surface(GraphicsContext context, uint width, uint height) : base(context, width, height)
    {
        Compositor compositor = CompositionTarget.GetCompositorForCurrentThread();

        brush = compositor.CreateSurfaceBrush();
        brush.Stretch = CompositionStretch.Fill;

        Visual = compositor.CreateSpriteVisual();
        Visual.Brush = brush;
    }

    public SpriteVisual Visual { get; }

    public void Present()
    {
        ref object? bitmap = ref bitmaps[index];
        if (bitmap is null)
        {
            bitmap = CreateBitmap((int)Width, (int)Height, isOpaque: false);
            SetImmutable(bitmap);
        }

        index = (index + 1) % bitmaps.Length;

        Flush(GetPixels(bitmap), Width * 4, IsBgra);
        NotifyPixelsChanged(bitmap);

        ITexture texture = (ITexture)CreateTexture(FromBitmap(null, bitmap));
        ICompositionSurface surface = (ICompositionSurface)CreateImageSurface(texture);

        IDisposable? previous = (IDisposable?)brush.Surface;
        brush.Surface = surface;
        previous?.Dispose();
    }

    protected override void Destroy()
    {
        ((IDisposable?)brush.Surface)?.Dispose();
        Visual.Dispose();
        brush.Dispose();

        foreach (object? bitmap in bitmaps)
        {
            ((IDisposable?)bitmap)?.Dispose();
        }
        Array.Clear(bitmaps);

        base.Destroy();
    }

    private static bool GetIsBgra()
    {
        int a;
        int r;
        int g;
        int b;
        GetBitShift(null, &a, &r, &g, &b);

        return b is 0;
    }
}
#endif
