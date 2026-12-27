#if WINDOWS
using WinRT;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView
{
    private readonly D3D11SwapChainViewPresenter presenter;

    public ZenithView()
    {
        presenter = new(((IWinRTObject)this).NativeObject.ThisPtr);

        Unloaded += (_, _) => presenter.Release();
    }

    public partial void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (!IsLoaded)
        {
            presenter.Present(texture, layout, waits, 0, 0);

            return;
        }

        float scaleX = CompositionScaleX;
        float scaleY = CompositionScaleY;

        presenter.SetScale(scaleX, scaleY);
        presenter.Present(texture, layout, waits, (uint)Math.Ceiling(ActualWidth * scaleX), (uint)Math.Ceiling(ActualHeight * scaleY));
    }
}
#endif
