#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using WinRT;
using Zenith.NET.Views.Presenters;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView : SwapChainPanel, IZenithView
{
    private readonly D3D11SwapChainViewPresenter presenter;

    public MauiZenithView(ZenithViewHandler _)
    {
        presenter = new(((IWinRTObject)this).NativeObject.ThisPtr);

        Unloaded += (_, _) => presenter.Release();
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (!IsLoaded)
        {
            presenter.Present(texture, layout, 0, 0, waits);

            return;
        }

        presenter.Scale(CompositionScaleX, CompositionScaleY);
        presenter.Present(texture, layout, (uint)Math.Ceiling(ActualWidth * CompositionScaleX), (uint)Math.Ceiling(ActualHeight * CompositionScaleY), waits);
    }
}
#endif
