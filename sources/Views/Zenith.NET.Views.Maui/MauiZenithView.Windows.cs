#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using WinRT;

namespace Zenith.NET.Views.Maui;

internal class MauiZenithView : SwapChainPanel, IZenithView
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

        float scaleX = CompositionScaleX;
        float scaleY = CompositionScaleY;

        presenter.SetScale(scaleX, scaleY);
        presenter.Present(texture, layout, waits, (uint)Math.Ceiling(ActualWidth * scaleX), (uint)Math.Ceiling(ActualHeight * scaleY));
    }

    public void Release()
    {
        presenter.Release();
    }
}
#endif
