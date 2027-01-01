using Zenith.NET.Views.Presenters;

namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private readonly SwapChainViewPresenter presenter;

    private nint handle;

    public ZenithView()
    {
        SetStyle(ControlStyles.Opaque, true);

        presenter = new((width, height) =>
        {
            if (handle == Handle)
            {
                handle = 0;

                RecreateHandle();
            }

            return Surface.Win32(handle = Handle, width, height);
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
        if (handle is not 0)
        {
            handle = 0;

            presenter.Release();
        }

        base.OnHandleDestroyed(e);
    }
}
