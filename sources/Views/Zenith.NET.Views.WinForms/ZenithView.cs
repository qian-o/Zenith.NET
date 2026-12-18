using System.ComponentModel;

namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private SwapChain? swapChain;

    public ZenithView()
    {
        HandleDestroyed += (_, _) => ReleaseResources();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GraphicsContext? GraphicsContext
    {
        get;
        set
        {
            ReleaseResources();

            field = value;

            Invalidate();
        }
    }

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || ClientSize.Width <= 0 || ClientSize.Height <= 0 || !IsHandleCreated)
        {
            return;
        }

        uint width = (uint)ClientSize.Width;
        uint height = (uint)ClientSize.Height;

        swapChain ??= GraphicsContext.CreateSwapChain(new()
        {
            Surface = Surface.Win32(Handle, width, height),
            Format = IZenithView.Format
        });

        if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        Presenting?.Invoke(this, new(GraphicsContext, swapChain.Drawable, TextureLayout.Present));

        swapChain.Present();
    }

    private void ReleaseResources()
    {
        swapChain?.Dispose();
        swapChain = null;

        RecreateHandle();
    }
}
