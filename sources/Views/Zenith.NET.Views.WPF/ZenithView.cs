using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Zenith.NET.Views.WPF;

public class ZenithView : Control, IZenithView
{
    private readonly D3D9SurfaceViewPresenter presenter = new();
    private readonly D3DImage image = new();

    public ZenithView()
    {
        Unloaded += (_, _) =>
        {
            image.Lock();
            image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, 0);
            image.Unlock();

            presenter.Release();
        };
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        DpiScale dpi = IsLoaded && image.IsFrontBufferAvailable ? VisualTreeHelper.GetDpi(this) : default;
        uint width = (uint)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
        uint height = (uint)Math.Ceiling(ActualHeight * dpi.DpiScaleY);

        image.Lock();

        if (presenter.Present(texture, layout, waits, width, height))
        {
            image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, presenter.Surface);
            image.AddDirtyRect(new(0, 0, (int)width, (int)height));

            InvalidateVisual();
        }

        image.Unlock();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (image.IsFrontBufferAvailable)
        {
            drawingContext.DrawImage(image, new(0.0, 0.0, ActualWidth, ActualHeight));
        }
    }
}
