using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Zenith.NET.Views.Presenters;
using AvaloniaPixelFormat = Avalonia.Platform.PixelFormat;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    private readonly BufferViewPresenter presenter = new();

    private WriteableBitmap? bitmap;

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (TopLevel.GetTopLevel(this) is not TopLevel topLevel)
        {
            presenter.Present(texture, layout, 0, 0, waits);

            return;
        }

        if (!presenter.Present(texture, layout, (uint)Math.Ceiling(Bounds.Width * topLevel.RenderScaling), (uint)Math.Ceiling(Bounds.Height * topLevel.RenderScaling), waits))
        {
            return;
        }

        if (bitmap is null || bitmap.PixelSize.Width != (int)presenter.Width || bitmap.PixelSize.Height != (int)presenter.Height)
        {
            bitmap?.Dispose();
            bitmap = new(new((int)presenter.Width, (int)presenter.Height), new(96.0, 96.0), AvaloniaPixelFormat.Bgra8888, AlphaFormat.Opaque);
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
