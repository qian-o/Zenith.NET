#if ANDROID
using System.Runtime.InteropServices;
using Android.Graphics;
using Android.Views;
using Java.Interop;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView : SurfaceView, ISurfaceHolderCallback
{
    [LibraryImport("android", EntryPoint = "ANativeWindow_fromSurface")]
    private static partial nint ANativeWindowFromSurface(nint env, nint surface);

    [LibraryImport("android", EntryPoint = "ANativeWindow_release")]
    private static partial void ANativeWindowRelease(nint window);

    private readonly ZenithViewHandler handler;

    private SwapChain? swapChain;
    private nint nativeWindow;

    public MauiZenithView(ZenithViewHandler handler) : base(handler.Context)
    {
        this.handler = handler;

        Holder?.AddCallback(this);
    }

    private static TextureLayout PresentLayoutImpl => TextureLayout.Present;

    void ISurfaceHolderCallback.SurfaceCreated(ISurfaceHolder holder)
    {
    }

    void ISurfaceHolderCallback.SurfaceChanged(ISurfaceHolder holder, Format format, int width, int height)
    {
    }

    void ISurfaceHolderCallback.SurfaceDestroyed(ISurfaceHolder holder)
    {
        ReleaseResourcesImpl();
    }

    private Texture? EnsureResources()
    {
        GraphicsContext? context = handler.VirtualView.GraphicsContext;
        if (context is null || Width <= 0 || Height <= 0 || Holder?.Surface?.IsValid is not true)
        {
            return null;
        }

        uint width = (uint)Width;
        uint height = (uint)Height;

        if (swapChain is null || swapChain.Context != context)
        {
            ReleaseResourcesImpl();

            nativeWindow = ANativeWindowFromSurface(JniEnvironment.EnvironmentPointer, Holder!.Surface!.Handle);

            swapChain = context.CreateSwapChain(new()
            {
                Surface = Surface.Android(nativeWindow, width, height),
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

        if (nativeWindow is not 0)
        {
            ANativeWindowRelease(nativeWindow);
            nativeWindow = 0;
        }
    }
}
#endif
