#if !WINDOWS
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Zenith.NET.Views.WinUI;

public unsafe partial class ZenithView
{
    private ReadbackSurface? surface;
    private WriteableBitmap? bitmap;
    private byte[]? pixels;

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
            bitmap = new((int)width, (int)height);
            pixels = new byte[width * height * 4];

            Background = new ImageBrush() { ImageSource = bitmap };
        }

        return surface.Drawable;
    }

    private void PresentImpl()
    {
        if (surface is null || bitmap is null || pixels is null)
        {
            return;
        }

        fixed (byte* pointer = pixels)
        {
            surface.Flush((nint)pointer, surface.Width * 4, bgra: true);
        }

        pixels.CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
    }

    private void ReleaseResources()
    {
        Background = null;

        pixels = null;

        bitmap?.Dispose();
        bitmap = null;

        surface?.Dispose();
        surface = null;
    }
}
#endif
