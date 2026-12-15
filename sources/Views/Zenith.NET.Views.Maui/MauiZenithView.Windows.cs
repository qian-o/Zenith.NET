#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Microsoft.UI.Xaml.Controls;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.DXGI;
using WinRT;

namespace Zenith.NET.Views.Maui;

internal unsafe partial class MauiZenithView(ZenithViewHandler handler) : SwapChainPanel
{
    private Surface? surface;

    private static TextureLayout PresentLayoutImpl => TextureLayout.Common;

    private Texture? EnsureResources()
    {
        GraphicsContext? context = handler.VirtualView.GraphicsContext;
        if (context is null || ActualWidth <= 0.0 || ActualHeight <= 0.0)
        {
            return null;
        }

        float scaleX = CompositionScaleX;
        float scaleY = CompositionScaleY;
        uint width = (uint)Math.Ceiling(ActualWidth * scaleX);
        uint height = (uint)Math.Ceiling(ActualHeight * scaleY);

        if (surface is null || surface.Context != context || surface.Width != width || surface.Height != height)
        {
            ReleaseResourcesImpl();

            surface = new(context, width, height);

            this.As<ISwapChainPanelNative>().SetSwapChain((IDXGISwapChain1*)surface.SwapChain.Handle);
        }

        surface.UpdateScale(scaleX, scaleY);

        return surface.Drawable;
    }

    private void PresentImpl()
    {
        GraphicsContext? context = handler.VirtualView.GraphicsContext;
        if (context is null || surface is null)
        {
            return;
        }

        context.GraphicsQueue.WaitIdle();

        surface.Present();
    }

    private void ReleaseResourcesImpl()
    {
        if (surface is not null)
        {
            this.As<ISwapChainPanelNative>().SetSwapChain(default);

            surface.Dispose();
            surface = null;
        }
    }
}

file static unsafe class D3D
{
    public static ComPtr<IDXGIFactory2> Factory = new();

    public static ComPtr<ID3D11Device> Device = new();

    public static ComPtr<ID3D11DeviceContext> DeviceContext = new();

    static D3D()
    {
        DXGI = DXGI.GetApi(null);
        D3D11 = D3D11.GetApi(null);

        Success(DXGI.CreateDXGIFactory2(0, SilkMarshal.GuidPtrOf<IDXGIFactory2>(), (void**)Factory.GetAddressOf()));

        Success(D3D11.CreateDevice(default,
                                   D3DDriverType.Hardware,
                                   0,
                                   (uint)CreateDeviceFlag.BgraSupport,
                                   default,
                                   0,
                                   D3D11.SdkVersion,
                                   Device.GetAddressOf(),
                                   default,
                                   DeviceContext.GetAddressOf()));
    }

    public static DXGI DXGI { get; }

    public static D3D11 D3D11 { get; }

    public static void Success(int result)
    {
        if (result < 0)
        {
            Debug.WriteLine($"Direct3D operation failed with HRESULT 0x{result:X8}.");
        }
    }
}

internal unsafe partial class Surface : DisposableObject
{
    [LibraryImport("kernel32")]
    private static partial void CloseHandle(nint hObject);

    private readonly nint sharedHandle;

    public ComPtr<ID3D11Query> Query = new();

    public ComPtr<IDXGISwapChain2> SwapChain = new();

    public ComPtr<ID3D11Texture2D> Texture = new();

    private float scaleX;
    private float scaleY;

    public Surface(GraphicsContext context, uint width, uint height)
    {
        Context = context;
        Width = width;
        Height = height;

        QueryDesc queryDesc = new();
        D3D.Success(D3D.Device.CreateQuery(&queryDesc, Query.GetAddressOf()));

        SwapChainDesc1 swapChainDesc = new()
        {
            Width = width,
            Height = height,
            Format = DrawableFormat(),
            SampleDesc = new() { Count = 1 },
            BufferUsage = DXGI.UsageRenderTargetOutput,
            BufferCount = 3,
            Scaling = Scaling.Stretch,
            SwapEffect = SwapEffect.FlipSequential
        };

        using ComPtr<IDXGISwapChain1> swapChain = new();
        D3D.Success(D3D.Factory.CreateSwapChainForComposition((IUnknown*)D3D.Device.Handle, &swapChainDesc, default(IDXGIOutput*), swapChain.GetAddressOf()));
        D3D.Success(swapChain.QueryInterface(SilkMarshal.GuidPtrOf<IDXGISwapChain2>(), (void**)SwapChain.GetAddressOf()));

        Texture2DDesc texture2DDesc = new()
        {
            Width = width,
            Height = height,
            MipLevels = 1,
            ArraySize = 1,
            Format = DrawableFormat(),
            SampleDesc = new() { Count = 1 },
            BindFlags = (uint)BindFlag.RenderTarget,
            MiscFlags = (uint)(ResourceMiscFlag.Shared | ResourceMiscFlag.SharedNthandle)
        };

        D3D.Success(D3D.Device.CreateTexture2D(&texture2DDesc, default(SubresourceData*), Texture.GetAddressOf()));

        using ComPtr<IDXGIResource1> resource = new();
        D3D.Success(Texture.QueryInterface(SilkMarshal.GuidPtrOf<IDXGIResource1>(), (void**)resource.GetAddressOf()));

        void* handle = null;
        D3D.Success(resource.CreateSharedHandle(default(SecurityAttributes*), DXGI.SharedResourceRead | DXGI.SharedResourceWrite, default(char*), &handle));

        sharedHandle = (nint)handle;

        Drawable = context.CreateTexture(new()
        {
            Type = TextureType.Texture2D,
            Format = IZenithView.Format,
            Width = width,
            Height = height,
            Depth = 1,
            MipLevels = 1,
            ArrayLayers = 1,
            SampleCount = SampleCount.Count1,
            Usages = TextureUsages.ColorAttachment | TextureUsages.TransferDst
        }, NativeTextureType.D3D11TextureNtHandle, sharedHandle);
    }

    public GraphicsContext Context { get; }

    public uint Width { get; }

    public uint Height { get; }

    public Texture Drawable { get; }

    public void UpdateScale(float newScaleX, float newScaleY)
    {
        if (scaleX == newScaleX && scaleY == newScaleY)
        {
            return;
        }

        scaleX = newScaleX;
        scaleY = newScaleY;

        Matrix3X2F matrix = new()
        {
            DXGI11 = 1.0f / scaleX,
            DXGI22 = 1.0f / scaleY
        };

        D3D.Success(SwapChain.SetMatrixTransform(&matrix));
    }

    public void Present()
    {
        using ComPtr<ID3D11Texture2D> backBuffer = new();
        D3D.Success(SwapChain.GetBuffer(0, SilkMarshal.GuidPtrOf<ID3D11Texture2D>(), (void**)backBuffer.GetAddressOf()));

        D3D.DeviceContext.CopyResource((ID3D11Resource*)backBuffer.Handle, (ID3D11Resource*)Texture.Handle);
        D3D.DeviceContext.End(Query);

        while (D3D.DeviceContext.GetData(Query, default, 0, 0) is 1)
        {
            Thread.Yield();
        }

        D3D.Success(SwapChain.Present(1, 0));
    }

    protected override void Destroy()
    {
        Drawable.Dispose();
        CloseHandle(sharedHandle);
        Texture.Dispose();
        SwapChain.Dispose();
        Query.Dispose();
    }

    private static Format DrawableFormat()
    {
        return IZenithView.Format switch
        {
            PixelFormat.R8G8B8A8UNorm => Format.FormatR8G8B8A8Unorm,
            PixelFormat.B8G8R8A8UNorm => Format.FormatB8G8R8A8Unorm,
            _ => default
        };
    }
}

[GeneratedComInterface]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("63aad0b8-7c24-40ff-85a8-640d944cc325")]
internal unsafe partial interface ISwapChainPanelNative
{
    void SetSwapChain(IDXGISwapChain1* swapChain);
}
#endif
