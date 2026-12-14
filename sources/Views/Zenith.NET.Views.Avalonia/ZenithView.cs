using System.Globalization;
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

    public Texture? Drawable => EnsureResources();

    public TextureLayout PresentLayout => TextureLayout.CopySrc;

    public void Present()
    {
        if (surface is null || bitmap is null)
        {
            return;
        }

        using ILockedFramebuffer framebuffer = bitmap.Lock();
        surface.Flush(framebuffer.Address, (uint)framebuffer.RowBytes, IZenithView.Format is PixelFormat.B8G8R8A8UNorm);

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (bitmap is not null && Bounds.Width > 0.0 && Bounds.Height > 0.0)
        {
            context.DrawImage(bitmap, new(0.0, 0.0, Bounds.Width, Bounds.Height));
        }

        if (Design.IsDesignMode)
        {
            LinearGradientBrush brush = new()
            {
                StartPoint = new(0.0, 0.0, RelativeUnit.Relative),
                EndPoint = new(1.0, 1.0, RelativeUnit.Relative),
                SpreadMethod = GradientSpreadMethod.Reflect,
                GradientStops = [new(Color.FromRgb(0x51, 0x2B, 0xD4), 0.0), new(Color.FromRgb(0x8A, 0x58, 0xFF), 0.45), new(Color.FromRgb(0x00, 0xA4, 0xEF), 1.0)]
            };

            context.DrawRectangle(brush, null, new(0.0, 0.0, Bounds.Width, Bounds.Height));

            Typeface typeface = new(FontFamily, FontStyle, FontWeight, FontStretch);
            double fontSize = Math.Clamp(Bounds.Height / 15.0, 14.0, 48.0);
            double dpi = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;

            FormattedText shadowText = new("ZenithView",
                                           CultureInfo.CurrentCulture,
                                           FlowDirection.LeftToRight,
                                           typeface,
                                           fontSize * dpi,
                                           new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0)));

            FormattedText mainText = new("ZenithView",
                                         CultureInfo.CurrentCulture,
                                         FlowDirection.LeftToRight,
                                         typeface,
                                         fontSize * dpi,
                                         new SolidColorBrush(Colors.White) { Opacity = 0.98 });

            double x = (Bounds.Width - mainText.Width) / 2.0;
            double y = (Bounds.Height - mainText.Height) / 2.0;

            context.DrawText(shadowText, new(x + 1.0, y + 1.0));
            context.DrawText(mainText, new(x, y));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == GraphicsContextProperty)
        {
            ReleaseResources();
        }
    }

    private Texture? EnsureResources()
    {
        if (GraphicsContext is null || Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return null;
        }

        double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        uint width = (uint)Math.Ceiling(Bounds.Width * scale);
        uint height = (uint)Math.Ceiling(Bounds.Height * scale);

        if (surface is null || surface.Context != GraphicsContext || surface.Width != width || surface.Height != height)
        {
            ReleaseResources();

            AvaloniaPixelFormat format = IZenithView.Format is PixelFormat.R8G8B8A8UNorm ? AvaloniaPixelFormat.Rgba8888 : AvaloniaPixelFormat.Bgra8888;

            surface = new(GraphicsContext, width, height);
            bitmap = new(new((int)width, (int)height), new(96.0, 96.0), format, AlphaFormat.Premul);
        }

        return surface.Drawable;
    }

    private void ReleaseResources()
    {
        bitmap?.Dispose();
        bitmap = null;

        surface?.Dispose();
        surface = null;
    }
}
