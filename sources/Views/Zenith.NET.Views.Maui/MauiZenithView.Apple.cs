#if IOS || MACCATALYST
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView(ZenithViewHandler handler) : UIView
{
    private SwapChain? swapChain;

    private static TextureLayout PresentLayoutImpl => TextureLayout.Present;

    private Texture? EnsureResources()
    {
        GraphicsContext? context = handler.VirtualView.GraphicsContext;
        if (context is null || Bounds.Width.Value <= 0.0 || Bounds.Height.Value <= 0.0)
        {
            return null;
        }

        double scale = (Window?.WindowScene?.Screen.Scale ?? TraitCollection.DisplayScale).Value;
        if (scale <= 0.0)
        {
            scale = 1.0;
        }

        ContentScaleFactor = (nfloat)scale;

        uint width = (uint)Math.Ceiling(Bounds.Width.Value * scale);
        uint height = (uint)Math.Ceiling(Bounds.Height.Value * scale);

        if (swapChain is null || swapChain.Context != context)
        {
            ReleaseResourcesImpl();

            swapChain = context.CreateSwapChain(new()
            {
                Surface = Surface.Apple(Layer.Handle, width, height),
                Format = IZenithView.Format
            });
        }
        else if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        return swapChain.Drawable;
    }

    private void PresentImpl()
    {
        swapChain?.Present();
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
