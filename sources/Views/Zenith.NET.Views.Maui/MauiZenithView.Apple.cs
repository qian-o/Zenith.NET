#if IOS || MACCATALYST
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;
using Zenith.NET.Views.Presenters;

namespace Zenith.NET.Views.Maui;

internal class MauiZenithView : UIView, IZenithView
{
    private readonly SwapChainViewPresenter presenter;

    public MauiZenithView(ZenithViewHandler _)
    {
        presenter = new((width, height) => Surface.Apple(Layer.Handle, width, height));
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (Window is null)
        {
            presenter.Present(texture, layout, 0, 0, waits);

            return;
        }

        Layer.ContentsScale = Window.Screen.NativeScale;
        presenter.Present(texture, layout, (uint)Math.Ceiling(Bounds.Width * Layer.ContentsScale), (uint)Math.Ceiling(Bounds.Height * Layer.ContentsScale), waits);
    }

    public override void MovedToWindow()
    {
        if (Window is null)
        {
            presenter.Release();
        }

        base.MovedToWindow();
    }

    [Export("layerClass")]
    public static Class LayerClass()
    {
        return new(typeof(CAMetalLayer));
    }
}
#endif
