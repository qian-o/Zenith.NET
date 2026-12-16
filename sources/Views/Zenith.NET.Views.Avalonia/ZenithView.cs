using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using AvaloniaPixelFormat = Avalonia.Platform.PixelFormat;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : TemplatedControl, IZenithView
{
    public static readonly StyledProperty<GraphicsContext?> GraphicsContextProperty = AvaloniaProperty.Register<ZenithView, GraphicsContext?>(nameof(GraphicsContext));

    private ReadbackSurface? surface;
    private WriteableBitmap? bitmap;

    public ZenithView()
    {
        Unloaded += (_, _) => ReleaseResources();
    }

    public GraphicsContext? GraphicsContext
    {
        get => GetValue(GraphicsContextProperty);
        set => SetValue(GraphicsContextProperty, value);
    }

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        uint width = (uint)Math.Ceiling(Bounds.Width * scale);
        uint height = (uint)Math.Ceiling(Bounds.Height * scale);

        if (surface is null || surface.Width != width || surface.Height != height)
        {
            ReleaseResources();

            surface = new(GraphicsContext, width, height);
            bitmap = new(new((int)width, (int)height), new(96.0, 96.0), IZenithView.Format is PixelFormat.R8G8B8A8UNorm ? AvaloniaPixelFormat.Rgba8888 : AvaloniaPixelFormat.Bgra8888, AlphaFormat.Premul);
        }

        Presenting?.Invoke(this, new(GraphicsContext, surface.Drawable, TextureLayout.CopySrc));

        if (surface is not null && bitmap is not null)
        {
            using ILockedFramebuffer framebuffer = bitmap.Lock();
            surface.Download(framebuffer.Address, (uint)framebuffer.RowBytes, IZenithView.Format);

            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        if (bitmap is not null)
        {
            context.DrawImage(bitmap, new(0.0, 0.0, Bounds.Width, Bounds.Height));
        }

        if (Design.IsDesignMode && Bounds.Width > 1.0 && Bounds.Height > 1.0)
        {
            context.FillRectangle(new SolidColorBrush(Color.FromRgb(0x11, 0x13, 0x18)), new(0.0, 0.0, Bounds.Width, Bounds.Height));
            context.DrawRectangle(new Pen(new SolidColorBrush(Color.FromRgb(0x26, 0x2B, 0x36)), 1.0), new(0.5, 0.5, Bounds.Width - 1.0, Bounds.Height - 1.0));

            double iconSize = Math.Min(Math.Min(Bounds.Width, Bounds.Height) * 0.4, 128.0);
            double scale = iconSize / 512.0;
            double offsetX = (Bounds.Width - iconSize) / 2.0;
            double offsetY = (Bounds.Height - iconSize) / 2.0;

            Pen bracketPen = new(new SolidColorBrush(Color.FromRgb(0x2A, 0xB4, 0xF7)), 40.0)
            {
                LineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };

            Pen markPen = new(new SolidColorBrush(Color.FromRgb(0x0B, 0x79, 0xF7)), 40.0)
            {
                LineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };

            using DrawingContext.PushedState _ = context.PushTransform(new(scale, 0.0, 0.0, scale, offsetX, offsetY));

            context.DrawGeometry(null, bracketPen, new PolylineGeometry([new(156.0, 82.8), new(56.0, 256.0), new(156.0, 429.2)], isFilled: false));
            context.DrawGeometry(null, bracketPen, new PolylineGeometry([new(356.0, 82.8), new(456.0, 256.0), new(356.0, 429.2)], isFilled: false));
            context.DrawGeometry(null, markPen, new PolylineGeometry([new(156.0, 82.8), new(356.0, 82.8), new(156.0, 429.2), new(356.0, 429.2)], isFilled: false));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == GraphicsContextProperty)
        {
            ReleaseResources();
            InvalidateVisual();
        }
    }

    private void ReleaseResources()
    {
        bitmap?.Dispose();
        bitmap = null;

        surface?.Dispose();
        surface = null;
    }
}
