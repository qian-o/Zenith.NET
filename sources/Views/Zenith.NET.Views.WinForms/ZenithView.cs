namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private SwapChain? swapChain;

    protected override void DestroyHandle()
    {
        swapChain?.Context.Disposing -= OnContextDisposing;
        swapChain?.Dispose();
        swapChain = null;

        base.DestroyHandle();
    }

    ViewPresentArgs? IZenithView.BeginPresent(GraphicsContext context)
    {
        if (!IsHandleCreated || ClientSize.Width is 0 || ClientSize.Height is 0)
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
                Surface = Surface.Win32(Handle, width, height),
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
            DpiScaleX = 1.0,
            DpiScaleY = 1.0,
            Layout = TextureLayout.Present,
            Rgba = true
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
