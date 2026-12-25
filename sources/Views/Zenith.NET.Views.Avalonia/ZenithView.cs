using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using AvaPixelFormat = Avalonia.Platform.PixelFormat;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    private readonly ViewBitmaps<WriteableBitmap> bitmaps = new(static args => new(new((int)args.Width, (int)args.Height), new(96.0, 96.0), args.UseRgba ? AvaPixelFormat.Rgba8888 : AvaPixelFormat.Bgra8888, AlphaFormat.Opaque));

    private Buffer? buffer;

    public override void Render(DrawingContext context)
    {
        if (bitmaps.Read() is WriteableBitmap bitmap)
        {
            context.DrawImage(bitmap, new(Bounds.Size));
        }
    }

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        uint width = (uint)Bounds.Width;
        uint height = (uint)Bounds.Height;

        if (width is 0 || height is 0 || TopLevel.GetTopLevel(this) is not TopLevel topLevel)
        {
            return null;
        }

        width = (uint)Math.Ceiling(width * topLevel.RenderScaling);
        height = (uint)Math.Ceiling(height * topLevel.RenderScaling);

        uint sizeInBytes = ViewHelper.SizeInBytes(width, height);

        if (buffer is null || buffer.Context != context || buffer.Desc.SizeInBytes < sizeInBytes)
        {
            buffer?.Dispose();
            buffer = context.CreateBuffer(new()
            {
                SizeInBytes = sizeInBytes,
                StrideInBytes = ViewHelper.PixelSizeInBytes,
                Usages = BufferUsages.TransferDst,
                Residency = MemoryResidency.CpuReadOnly
            });
        }

        return new()
        {
            Resource = buffer,
            Width = width,
            Height = height,
            UseRgba = !OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()
        };
    }

    void IZenithView.EndPresent(ViewPresentArgs args)
    {
        using ILockedFramebuffer framebuffer = bitmaps.BeginWrite(args).Lock();
        ViewHelper.Copy(args, framebuffer.Address, (uint)framebuffer.RowBytes);
        bitmaps.EndWrite();

        Dispatcher.UIThread.Post(InvalidateVisual);
    }

    void IZenithView.Release()
    {
        buffer?.Dispose();
        buffer = null;

        bitmaps.Release();
    }
}
