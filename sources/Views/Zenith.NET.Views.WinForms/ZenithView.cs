namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private readonly SwapChainViewPresenter presenter;

    private nint surfaceHandle;

    public ZenithView()
    {
        SetStyle(ControlStyles.Opaque, true);

        presenter = new((width, height) =>
        {
            if (surfaceHandle == Handle)
            {
                surfaceHandle = 0;

                RecreateHandle();
            }

            return Surface.Win32(surfaceHandle = Handle, width, height);
        });
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (!IsHandleCreated)
        {
            presenter.Present(texture, layout, 0, 0, waits);

            return;
        }

        presenter.Present(texture, layout, (uint)ClientSize.Width, (uint)ClientSize.Height, waits);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (surfaceHandle is not 0)
        {
            surfaceHandle = 0;

            presenter.Release();
        }

        base.OnHandleDestroyed(e);
    }
}
