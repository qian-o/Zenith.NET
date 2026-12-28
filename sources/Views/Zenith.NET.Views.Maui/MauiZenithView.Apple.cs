#if IOS || MACCATALYST
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;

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
            presenter.Present(texture, layout, waits, 0, 0);

            return;
        }

        Layer.ContentsScale = Window.Screen.NativeScale;
        presenter.Present(texture, layout, waits, (uint)Math.Ceiling(Bounds.Width * Layer.ContentsScale), (uint)Math.Ceiling(Bounds.Height * Layer.ContentsScale));
    }

    public void Release()
    {
        presenter.Release();
    }

    public override void MovedToWindow()
    {
        if (Window is null)
        {
            Release();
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
