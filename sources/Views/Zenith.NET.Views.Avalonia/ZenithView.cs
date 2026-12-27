using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using AvaloniaPixelFormat = Avalonia.Platform.PixelFormat;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    private readonly BufferViewPresenter presenter = new();

    private WriteableBitmap? bitmap;

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 0.0;
        uint width = (uint)Math.Ceiling(Bounds.Width * scale);
        uint height = (uint)Math.Ceiling(Bounds.Height * scale);
        if (!presenter.Present(texture, layout, waits, width, height))
        {
            return;
        }

        if (bitmap is null || bitmap.PixelSize.Width != (int)width || bitmap.PixelSize.Height != (int)height)
        {
            bitmap?.Dispose();
            bitmap = new(new((int)width, (int)height), new(96.0, 96.0), AvaloniaPixelFormat.Bgra8888, AlphaFormat.Opaque);
        }

        using ILockedFramebuffer framebuffer = bitmap.Lock();
        presenter.CopyTo(framebuffer.Address, (uint)framebuffer.RowBytes);

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (bitmap is not null)
        {
            context.DrawImage(bitmap, new(Bounds.Size));
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        bitmap?.Dispose();
        bitmap = null;

        presenter.Release();

        base.OnDetachedFromVisualTree(e);
    }
}
