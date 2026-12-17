#if IOS || MACCATALYST
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView(ZenithViewHandler handler) : UIView
{
    private SwapChain? swapChain;

    private void PresentImpl(GraphicsContext context)
    {
        if (Bounds.Width.Value <= 0.0 || Bounds.Height.Value <= 0.0)
        {
            return;
        }

        ContentScaleFactor = (nfloat)(TraitCollection.DisplayScale.Value > 0.0 ? TraitCollection.DisplayScale.Value : 1.0);

        uint width = (uint)Math.Ceiling(Bounds.Width.Value * ContentScaleFactor);
        uint height = (uint)Math.Ceiling(Bounds.Height.Value * ContentScaleFactor);

        swapChain ??= context.CreateSwapChain(new()
        {
            Surface = Surface.Apple(Layer.Handle, width, height),
            Format = IZenithView.Format
        });

        if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        handler.VirtualView.OnPresenting(new(context, swapChain.Drawable, TextureLayout.Present));

        swapChain.Present();
    }

    private void ReleaseResourcesImpl()
    {
        swapChain?.Dispose();
        swapChain = null;
    }

    [Export("layerClass")]
    public static Class LayerClass()
    {
        return new(typeof(CAMetalLayer));
    }
}
#endif
