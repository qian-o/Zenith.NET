#if !WINDOWS
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Uno.UI.Composition.Drawing;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView
{
    private Surface? surface;

    private void PresentImpl(GraphicsContext context)
    {
        double scale = XamlRoot?.RasterizationScale ?? 1.0;
        uint width = (uint)Math.Ceiling(ActualWidth * scale);
        uint height = (uint)Math.Ceiling(ActualHeight * scale);

        if (surface is null || surface.Width != width || surface.Height != height)
        {
            ReleaseResources();

            surface = new(context, width, height, new((float)ActualWidth, (float)ActualHeight));

            ElementCompositionPreview.SetElementChildVisual(this, surface.Visual);
        }

        Presenting?.Invoke(this, new(context, surface.Drawable, TextureLayout.CopySrc));

        surface.Present();
    }

    private void ReleaseResources()
    {
        ElementCompositionPreview.SetElementChildVisual(this, null);

        surface?.Dispose();
        surface = null;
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

    private readonly object?[] bitmaps = new object?[3];
    private readonly PixelFormat format;
    private readonly CompositionSurfaceBrush brush;

    private int index;

    public Surface(GraphicsContext context, uint width, uint height, Vector2 size) : base(context, width, height)
    {
        int a, r, g, b;
        GetBitShift(null, &a, &r, &g, &b);
        format = b is 0 ? PixelFormat.B8G8R8A8UNorm : PixelFormat.R8G8B8A8UNorm;

        Compositor compositor = CompositionTarget.GetCompositorForCurrentThread();

        brush = compositor.CreateSurfaceBrush();
        brush.Stretch = CompositionStretch.Fill;

        Visual = compositor.CreateSpriteVisual();
        Visual.Size = size;
        Visual.Brush = brush;
    }

    public SpriteVisual Visual { get; }

    public void Present()
    {
        ((IDisposable?)brush.Surface)?.Dispose();

        ref object? bitmap = ref bitmaps[index];
        if (bitmap is null)
        {
            SetImmutable(bitmap = CreateBitmap((int)Width, (int)Height, false));
        }

        Download(GetPixels(bitmap), ZenithHelper.SizeInBytes(format) * Width, format);
        NotifyPixelsChanged(bitmap);

        brush.Surface = (ICompositionSurface)CreateImageSurface((ITexture)CreateTexture(FromBitmap(null, bitmap)));

        index = (index + 1) % bitmaps.Length;
    }

    protected override void Destroy()
    {
        ((IDisposable?)brush.Surface)?.Dispose();

        foreach (object? bitmap in bitmaps)
        {
            ((IDisposable?)bitmap)?.Dispose();
        }
        Array.Clear(bitmaps);

        Visual.Dispose();
        brush.Dispose();

        base.Destroy();
    }
}
#endif
