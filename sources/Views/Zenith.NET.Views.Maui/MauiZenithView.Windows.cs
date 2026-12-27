#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using WinRT;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView : SwapChainPanel, IZenithView
{
    private readonly D3D11SwapChainViewPresenter presenter;

    public MauiZenithView(ZenithViewHandler _)
    {
        presenter = new(((IWinRTObject)this).NativeObject.ThisPtr);

        Unloaded += (_, _) => Release();
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (!IsLoaded)
        {
            presenter.Present(texture, layout, waits, 0, 0);

            return;
        }

        presenter.SetScale(CompositionScaleX, CompositionScaleY);
        presenter.Present(texture, layout, waits, (uint)Math.Ceiling(ActualWidth * CompositionScaleX), (uint)Math.Ceiling(ActualHeight * CompositionScaleY));
    }

    public void Release()
    {
        presenter.Release();
    }
}
#endif
