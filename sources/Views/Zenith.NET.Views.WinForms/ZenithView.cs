namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private readonly SwapChainViewPresenter presenter;

    private nint surfaceHandle;

    public ZenithView()
    {
        SetStyle(ControlStyles.Opaque, true);

        presenter = new(CreateSurface);
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        Size size = IsHandleCreated ? ClientSize : default;
        presenter.Present(texture, layout, waits, (uint)size.Width, (uint)size.Height);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        surfaceHandle = 0;

        presenter.Release();

        base.OnHandleDestroyed(e);
    }

    private Surface CreateSurface(uint width, uint height)
    {
        if (surfaceHandle == Handle)
        {
            RecreateHandle();
        }

        return Surface.Win32(surfaceHandle = Handle, width, height);
    }
}
