#if !WINDOWS
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView
{
    private readonly BufferViewPresenter presenter = new();
    private readonly CanvasElement canvas;

    private SKImageInfo info;
    private SKData? data;

    public ZenithView()
    {
        Children.Add(canvas = new(this));

        Unloaded += (_, _) =>
        {
            data?.Dispose();
            data = null;

            presenter.Release();
        };
    }

    public partial void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        double scale = IsLoaded ? XamlRoot?.RasterizationScale ?? 0.0 : 0.0;
        uint width = (uint)Math.Ceiling(ActualWidth * scale);
        uint height = (uint)Math.Ceiling(ActualHeight * scale);
        if (!presenter.Present(texture, layout, waits, width, height))
        {
            return;
        }

        if (data is null || info.Width != (int)width || info.Height != (int)height)
        {
            data?.Dispose();

            info = new((int)width, (int)height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            data = SKData.Create(info.BytesSize);
        }

        presenter.CopyTo(data.Data, (uint)info.RowBytes);

        canvas.Invalidate();
    }

    private class CanvasElement(ZenithView view) : SKCanvasElement
    {
        protected override void RenderOverride(SKCanvas canvas, Size area)
        {
            if (view.data is not null)
            {
                using SKImage image = SKImage.FromPixels(view.info, view.data, view.info.RowBytes);

                canvas.Scale((float)(area.Width / view.info.Width), (float)(area.Height / view.info.Height));
                canvas.DrawImage(image, 0.0f, 0.0f, SKSamplingOptions.Default);
            }
        }
    }
}
#endif
