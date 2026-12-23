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
    private readonly ViewBitmaps<WriteableBitmap> bitmaps = new(static args => new(new((int)args.Width, (int)args.Height), new(96.0, 96.0), args.Rgba ? AvaPixelFormat.Rgba8888 : AvaPixelFormat.Bgra8888));

    private Buffer? buffer;

    public override void Render(DrawingContext context)
    {
        if (bitmaps.GetForDisplay() is WriteableBitmap bitmap)
        {
            context.DrawImage(bitmap, new(Bounds.Size));
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        buffer?.Context.Disposing -= OnContextDisposing;
        buffer?.Dispose();
        buffer = null;

        bitmaps.Release();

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
        using (ILockedFramebuffer framebuffer = bitmaps.GetForWrite(args).Lock())
        {
            IZenithView.Copy(args, framebuffer.Address, (uint)framebuffer.RowBytes);
        }

        bitmaps.Publish();

        Dispatcher.UIThread.Post(InvalidateVisual);
    }

    private void OnContextDisposing(object? sender, EventArgs e)
    {
        buffer?.Dispose();
        buffer = null;
    }
}
