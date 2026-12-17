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

    private nint nativeWindow;
    private SwapChain? swapChain;

    public MauiZenithView(ZenithViewHandler handler) : base(handler.Context)
    {
        this.handler = handler;

        Holder?.AddCallback(this);
    }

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

    private void PresentImpl(GraphicsContext context)
    {
        if (Width <= 0 || Height <= 0 || Holder?.Surface?.IsValid is not true)
        {
            return;
        }

        uint width = (uint)Width;
        uint height = (uint)Height;

        swapChain ??= context.CreateSwapChain(new()
        {
            Surface = Surface.Android(nativeWindow = ANativeWindowFromSurface(JniEnvironment.EnvironmentPointer, Holder.Surface.Handle), width, height),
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

        ANativeWindowRelease(nativeWindow);
        nativeWindow = 0;
    }
}
#endif
