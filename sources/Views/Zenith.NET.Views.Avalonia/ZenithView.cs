using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    private Buffer? buffer;
    private WriteableBitmap? bitmap;

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        if (Bounds.Width is 0 || Bounds.Height is 0)
        {
            return null;
        }

        double dpiScale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;

        ViewPresentArgs args = new()
        {
            Width = (uint)Math.Ceiling(Bounds.Width * dpiScale),
            Height = (uint)Math.Ceiling(Bounds.Height * dpiScale),
            DpiScaleX = dpiScale,
            DpiScaleY = dpiScale
        };

        uint sizeInBytes = IZenithView.SizeInBytes(args.Width, args.Height);
        if (buffer is null || buffer.Context != context || buffer.Desc.SizeInBytes != sizeInBytes)
        {
            buffer?.Dispose();
            args.Resource = buffer = context.CreateBuffer(new()
            {
                SizeInBytes = sizeInBytes,
                StrideInBytes = IZenithView.PixelSizeInBytes,
                Usages = BufferUsages.TransferDst,
                Residency = MemoryResidency.CpuReadOnly
            });
        }

        if (bitmap is null || bitmap.PixelSize.Width != args.Width || bitmap.PixelSize.Height != args.Height)
        {
            bitmap?.Dispose();
            bitmap = new(new((int)args.Width, (int)args.Height), new(96.0 * args.DpiScaleX, 96.0 * args.DpiScaleY));

            args.Rgba = bitmap.Format == PixelFormats.Rgba8888;
        }

        return args;
    }

    void IZenithView.EndPresent(ViewPresentArgs args)
    {
        if (buffer is null || bitmap is null)
        {
            return;
        }

        using ILockedFramebuffer framebuffer = bitmap.Lock();
        IZenithView.Copy(args, framebuffer.Address, (uint)framebuffer.RowBytes);

        Dispatcher.UIThread.Post(InvalidateVisual);
    }

    void IZenithView.Destroy()
    {
        bitmap?.Dispose();
        bitmap = null;

        buffer?.Dispose();
        buffer = null;
    }

    public override void Render(DrawingContext context)
    {
        if (bitmap is not null)
        {
            context.DrawImage(bitmap, new(Bounds.Size));
        }
    }
}
