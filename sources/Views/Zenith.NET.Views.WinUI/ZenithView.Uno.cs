#if !WINDOWS
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView
{
    private readonly BufferViewPresenter presenter = new();
    private readonly CanvasElement canvas;

    private SKBitmap? bitmap;
    private SKSurface? surface;

    public ZenithView()
    {
        Children.Add(canvas = new(this));

        Unloaded += (_, _) =>
        {
            surface?.Dispose();
            surface = null;

            bitmap?.Dispose();
            bitmap = null;

            presenter.Release();
        };
    }

    public partial void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        double scale = IsLoaded ? XamlRoot?.RasterizationScale ?? 0.0 : 0.0;
        uint width = (uint)Math.Ceiling(ActualWidth * scale);
        uint height = (uint)Math.Ceiling(ActualHeight * scale);
        if (!presenter.Present(texture, layout, waits, width, height))
        {
            return;
        }

        if (bitmap is null || bitmap.Width != (int)width || bitmap.Height != (int)height)
        {
            surface?.Dispose();
            bitmap?.Dispose();

            bitmap = new((int)width, (int)height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            surface = SKSurface.Create(bitmap.Info, bitmap.GetPixels(), bitmap.RowBytes);
        }

        presenter.CopyTo(bitmap.GetPixels(), (uint)bitmap.RowBytes);

        canvas.Invalidate();
    }

    private class CanvasElement(ZenithView view) : SKCanvasElement
    {
        protected override void RenderOverride(SKCanvas canvas, Size area)
        {
            if (view.surface is not null && view.bitmap is not null)
            {
                canvas.Scale((float)(area.Width / view.bitmap.Width), (float)(area.Height / view.bitmap.Height));
                canvas.DrawSurface(view.surface, 0.0f, 0.0f);
            }
        }
    }
}
#endif
