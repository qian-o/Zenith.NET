#if ANDROID
using System.Runtime.InteropServices;
using Android.Graphics;
using Android.Views;
using Java.Interop;
using Zenith.NET.Views.Presenters;

namespace Zenith.NET.Views.Maui;

internal partial class MauiZenithView : SurfaceView, ISurfaceHolderCallback, IZenithView
{
    [LibraryImport("android", EntryPoint = "ANativeWindow_fromSurface")]
    private static partial nint ANativeWindowFromSurface(nint env, nint surface);

    [LibraryImport("android", EntryPoint = "ANativeWindow_release")]
    private static partial void ANativeWindowRelease(nint window);

    private readonly SwapChainViewPresenter presenter;

    private nint window;
    private uint surfaceWidth;
    private uint surfaceHeight;

    public MauiZenithView(ZenithViewHandler handler) : base(handler.Context)
    {
        Holder!.AddCallback(this);

        presenter = new((width, height) => Surface.Android(window, width, height));
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        presenter.Present(texture, layout, surfaceWidth, surfaceHeight, waits);
    }

    void ISurfaceHolderCallback.SurfaceCreated(ISurfaceHolder holder)
    {
        window = ANativeWindowFromSurface(JniEnvironment.EnvironmentPointer, holder.Surface!.Handle);
    }

    void ISurfaceHolderCallback.SurfaceChanged(ISurfaceHolder holder, Format format, int width, int height)
    {
        surfaceWidth = (uint)width;
        surfaceHeight = (uint)height;
    }

    void ISurfaceHolderCallback.SurfaceDestroyed(ISurfaceHolder holder)
    {
        surfaceWidth = 0;
        surfaceHeight = 0;

        presenter.Release();

        ANativeWindowRelease(window);
        window = 0;
    }
}
#endif
