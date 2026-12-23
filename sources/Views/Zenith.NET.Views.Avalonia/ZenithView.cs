using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using AvaPixelFormat = Avalonia.Platform.PixelFormat;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    private readonly Lock @lock = new();

    private Buffer? buffer;
    private WriteableBitmap? bitmap;

    public override void Render(DrawingContext context)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (bitmap is not null)
        {
            context.DrawImage(bitmap, new(Bounds.Size));
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        bitmap?.Dispose();
        bitmap = null;

        buffer?.Context.Disposing -= OnContextDisposing;
        buffer?.Dispose();
        buffer = null;

        base.OnDetachedFromVisualTree(e);
    }

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        if (TopLevel.GetTopLevel(this) is not TopLevel topLevel || Bounds.Width is 0 || Bounds.Height is 0)
        {
            return null;
        }

        uint width = (uint)Math.Ceiling(Bounds.Width * topLevel.RenderScaling);
        uint height = (uint)Math.Ceiling(Bounds.Height * topLevel.RenderScaling);
        uint sizeInBytes = IZenithView.SizeInBytes(width, height);

        if (buffer is null || buffer.Context != context || buffer.Desc.SizeInBytes != sizeInBytes)
        {
            buffer?.Context.Disposing -= OnContextDisposing;
            context.Disposing += OnContextDisposing;

            buffer?.Dispose();
            buffer = context.CreateBuffer(new()
            {
                SizeInBytes = sizeInBytes,
                StrideInBytes = IZenithView.PixelSizeInBytes,
                Usages = BufferUsages.TransferDst,
                Residency = MemoryResidency.CpuReadOnly
            });
        }

        return new()
        {
            Resource = buffer,
            Width = width,
            Height = height,
            DpiScaleX = topLevel.RenderScaling,
            DpiScaleY = topLevel.RenderScaling,
            Layout = TextureLayout.Undefined,
            Rgba = !OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()
        };
    }

    void IZenithView.EndPresent(ViewPresentArgs args)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (bitmap is null || bitmap.PixelSize.Width != args.Width || bitmap.PixelSize.Height != args.Height)
        {
            bitmap?.Dispose();
            bitmap = new(new((int)args.Width, (int)args.Height), new(96.0 * args.DpiScaleX, 96.0 * args.DpiScaleY), args.Rgba ? AvaPixelFormat.Rgba8888 : AvaPixelFormat.Bgra8888);
        }

        using (ILockedFramebuffer framebuffer = bitmap.Lock())
        {
            IZenithView.Copy(args, framebuffer.Address, (uint)framebuffer.RowBytes);
        }

        Dispatcher.UIThread.Post(InvalidateVisual);
    }

    private void OnContextDisposing(object? sender, EventArgs e)
    {
        buffer?.Dispose();
        buffer = null;
    }
}
