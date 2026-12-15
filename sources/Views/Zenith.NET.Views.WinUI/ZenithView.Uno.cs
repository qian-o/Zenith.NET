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
    private const int BufferCount = 3;

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_CompositionTarget")]
    [return: UnsafeAccessorType("Uno.UI.Composition.ICompositionTarget, Uno.UI.Composition")]
    private static extern object? GetCompositionTarget(Visual visual);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ResolveRenderer")]
    private static extern IDrawingFactory? ResolveRenderer(CompositionTarget target);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Microsoft.UI.Composition.CompositionImageSurface, Uno.UI.Composition")]
    private static extern object CreateImageSurface(ITexture texture);

    private readonly object?[] bitmaps = new object?[BufferCount];
    private readonly CompositionSurfaceBrush brush;

    private void* pixels;
    private int bitmapIndex;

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
        if (GetCompositionTarget(Visual) is not CompositionTarget target || ResolveRenderer(target) is not IDrawingFactory renderer)
        {
            return;
        }

        ITexture texture;
        if (renderer.GetType().Name is "SkiaDrawingFactory")
        {
            ref object? bitmap = ref bitmaps[bitmapIndex];
            bitmapIndex = (bitmapIndex + 1) % BufferCount;

            texture = Skia.FlushAndCreateTexture(this, ref bitmap);
        }
        else
        {
            if (pixels is null)
            {
                pixels = NativeMemory.Alloc((nuint)Width * Height * 4);
            }

            Flush((nint)pixels, Width * 4, bgra: true);

            texture = renderer.CreateTexture((int)Width, (int)Height, new(pixels, (int)(Width * Height * 4)));
        }

        ICompositionSurface surface = (ICompositionSurface)CreateImageSurface(texture);

        IDisposable? previous = (IDisposable?)brush.Surface;
        brush.Surface = surface;
        previous?.Dispose();
    }

    protected override void Destroy()
    {
        ((IDisposable?)brush.Surface)?.Dispose();

        if (pixels is not null)
        {
            NativeMemory.Free(pixels);
            pixels = null;
        }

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

file static unsafe class Skia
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

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_RowBytes")]
    private static extern int GetRowBytes([UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "NotifyPixelsChanged")]
    private static extern void NotifyPixelsChanged([UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "FromBitmap")]
    [return: UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")]
    private static extern object FromBitmap([UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")] object? target, [UnsafeAccessorType("SkiaSharp.SKBitmap, SkiaSharp")] object bitmap);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Uno.UI.Composition.Drawing.SkiaTexture, Uno.UI.Composition.Skia")]
    private static extern object CreateTexture([UnsafeAccessorType("SkiaSharp.SKImage, SkiaSharp")] object image);

    static Skia()
    {
        int a;
        int r;
        int g;
        int b;
        GetBitShift(null, &a, &r, &g, &b);

        IsBgra = b is 0;
    }

    public static bool IsBgra { get; }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ITexture FlushAndCreateTexture(ReadbackSurface surface, ref object? bitmap)
    {
        if (bitmap is null)
        {
            bitmap = CreateBitmap((int)surface.Width, (int)surface.Height, isOpaque: false);
            SetImmutable(bitmap);
        }

        surface.Flush(GetPixels(bitmap), (uint)GetRowBytes(bitmap), IsBgra);
        NotifyPixelsChanged(bitmap);

        return (ITexture)CreateTexture(FromBitmap(null, bitmap));
    }
}
#endif
