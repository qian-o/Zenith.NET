namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private nint handle;
    private SwapChain? swapChain;

    protected override void OnHandleCreated(EventArgs e)
    {
        handle = Handle;

        base.OnHandleCreated(e);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        handle = 0;

        swapChain?.Context.Disposing -= OnContextDisposing;
        swapChain?.Dispose();
        swapChain = null;

        base.OnHandleDestroyed(e);
    }

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        if (handle is 0 || ClientSize.Width is 0 || ClientSize.Height is 0)
        {
            return null;
        }

        uint width = (uint)ClientSize.Width;
        uint height = (uint)ClientSize.Height;

        if (swapChain is null || swapChain.Context != context)
        {
            swapChain?.Context.Disposing -= OnContextDisposing;
            context.Disposing += OnContextDisposing;

            swapChain?.Dispose();
            swapChain = context.CreateSwapChain(new()
            {
                Surface = Surface.Win32(handle, width, height),
                Format = PixelFormat.B8G8R8A8UNorm
            });
        }
        else if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        return new()
        {
            Resource = swapChain.Drawable,
            Width = width,
            Height = height,
            DpiScaleX = DeviceDpi / 96.0,
            DpiScaleY = DeviceDpi / 96.0,
            Layout = TextureLayout.Present,
            Rgba = false
        };
    }

    void IZenithView.EndPresent(ViewPresentArgs args)
    {
        swapChain?.Present();
    }

    private void OnContextDisposing(object? sender, EventArgs e)
    {
        swapChain?.Dispose();
        swapChain = null;
    }
}
