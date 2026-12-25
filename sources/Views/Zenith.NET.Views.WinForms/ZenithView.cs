namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private SwapChain? swapChain;

    protected override void OnHandleDestroyed(EventArgs e)
    {
        ((IZenithView)this).Release();

        base.OnHandleDestroyed(e);
    }

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        if (!IsHandleCreated)
        {
            return null;
        }

        uint width = (uint)ClientSize.Width;
        uint height = (uint)ClientSize.Height;

        if (width is 0 || height is 0)
        {
            return null;
        }

        if (swapChain is null || swapChain.Context != context)
        {
            nint hwnd = Invoke(() =>
            {
                RecreateHandle();

                return Handle;
            });

            swapChain = context.CreateSwapChain(new()
            {
                Surface = Surface.Win32(hwnd, width, height),
                Format = PixelFormat.B8G8R8A8UNorm,
                IsVerticalSyncEnabled = true
            });
        }
        else if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        return new()
        {
            Resource = swapChain.Drawable,
            Layout = TextureLayout.Present
        };
    }

    void IZenithView.EndPresent(ViewPresentArgs args)
    {
        swapChain?.Present();
    }

    void IZenithView.Release()
    {
        swapChain?.Dispose();
        swapChain = null;
    }
}
