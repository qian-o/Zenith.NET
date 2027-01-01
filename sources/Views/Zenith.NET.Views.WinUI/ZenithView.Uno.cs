#if !WINDOWS
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;
using Zenith.NET.Views.Presenters;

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
        if (!IsLoaded)
        {
            presenter.Present(texture, layout, 0, 0, waits);

            return;
        }

        if (!presenter.Present(texture, layout, (uint)Math.Ceiling(ActualWidth * XamlRoot!.RasterizationScale), (uint)Math.Ceiling(ActualHeight * XamlRoot.RasterizationScale), waits))
        {
            return;
        }

        if (data is null || info.Width != (int)presenter.Width || info.Height != (int)presenter.Height)
        {
            data?.Dispose();

            info = new((int)presenter.Width, (int)presenter.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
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
