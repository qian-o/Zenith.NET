#if IOS || MACCATALYST
using CoreAnimation;
using CoreGraphics;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace Zenith.NET.Views.Maui;

internal class MauiZenithView : UIView, IZenithView
{
    private readonly SwapChainViewPresenter presenter;

    public MauiZenithView(ZenithViewHandler _)
    {
        presenter = new(CreateSurface);
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        UIWindow? window = Window;
        if (window is null)
        {
            presenter.Present(texture, layout, waits, 0, 0);

            return;
        }

        double scale = window.Screen.NativeScale;
        if (Layer.ContentsScale != scale)
        {
            Layer.ContentsScale = (nfloat)scale;
        }

        CGRect bounds = Bounds;
        presenter.Present(texture, layout, waits, (uint)Math.Ceiling(bounds.Width * scale), (uint)Math.Ceiling(bounds.Height * scale));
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

    private Surface CreateSurface(uint width, uint height)
    {
        return Surface.Apple(Layer.Handle, width, height);
    }

    [Export("layerClass")]
    public static Class LayerClass()
    {
        return new(typeof(CAMetalLayer));
    }
}
#endif
