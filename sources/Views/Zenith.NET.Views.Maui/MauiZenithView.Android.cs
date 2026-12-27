#if ANDROID
using System.Runtime.InteropServices;
using Android.Graphics;
using Android.Views;
using Java.Interop;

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

        presenter = new(CreateSurface);
    }

    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        presenter.Present(texture, layout, waits, surfaceWidth, surfaceHeight);
    }

    public void Release()
    {
        Holder!.RemoveCallback(this);

        ReleaseSurface();
    }

    public void SurfaceCreated(ISurfaceHolder holder)
    {
        ReleaseSurface();

        window = ANativeWindowFromSurface(JniEnvironment.EnvironmentPointer, holder.Surface!.Handle);
    }

    public void SurfaceChanged(ISurfaceHolder holder, Format format, int width, int height)
    {
        if (window is not 0)
        {
            surfaceWidth = (uint)width;
            surfaceHeight = (uint)height;
        }
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        ReleaseSurface();
    }

    private Surface CreateSurface(uint width, uint height)
    {
        return Surface.Android(window, width, height);
    }

    private void ReleaseSurface()
    {
        surfaceWidth = 0;
        surfaceHeight = 0;

        presenter.Release();

        if (window is not 0)
        {
            ANativeWindowRelease(window);
            window = 0;
        }
    }
}
#endif
