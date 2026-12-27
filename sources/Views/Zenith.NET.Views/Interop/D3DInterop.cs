using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Zenith.NET.Views;

[SupportedOSPlatform("windows")]
internal static unsafe partial class D3DInterop
{
    private const uint FormatB8G8R8A8UNorm = 87;
    private const uint UsageRenderTargetOutput = 0x20;
    private const uint SharedResourceReadWrite = 0x80000001;
    private const uint ScalingStretch = 0;
    private const uint SwapEffectFlipSequential = 3;
    private const uint AlphaModeIgnore = 3;

    private const uint D3D11DriverTypeHardware = 1;
    private const uint D3D11CreateDeviceBgraSupport = 0x20;
    private const uint D3D11SdkVersion = 7;
    private const uint D3D11BindRenderTarget = 0x20;
    private const uint D3D11ResourceMiscShared = 0x2;
    private const uint D3D11ResourceMiscSharedNtHandle = 0x800;

    private const uint D3D9SdkVersion = 32;
    private const uint D3D9DevTypeHal = 1;
    private const uint D3D9CreateBehaviorFlags = 0x40 | 0x4 | 0x10 | 0x2;
    private const uint D3D9UsageRenderTarget = 1;
    private const uint D3D9FormatA8R8G8B8 = 21;
    private const uint D3D9FormatX8R8G8B8 = 22;
    private const uint D3D9PoolDefault = 0;
    private const uint D3D9SwapEffectDiscard = 1;

    [LibraryImport("kernel32.dll")]
    private static partial int CloseHandle(nint handle);

    [LibraryImport("dxgi.dll")]
    private static partial int CreateDXGIFactory2(uint flags, Guid* riid, nint* factory);

    [LibraryImport("d3d11.dll")]
    private static partial int D3D11CreateDevice(nint adapter,
                                                 uint driverType,
                                                 nint software,
                                                 uint flags,
                                                 nint featureLevels,
                                                 uint featureLevelCount,
                                                 uint sdkVersion,
                                                 nint* device,
                                                 nint featureLevel,
                                                 nint* immediateContext);

    [LibraryImport("d3d9.dll")]
    private static partial int Direct3DCreate9Ex(uint sdkVersion, nint* d3d9);

    private static readonly Guid Factory2Iid = new("50c83a1c-e072-4c48-87b0-3630fa36a6d0");
    private static readonly Guid Resource1Iid = new("30961379-4609-4a41-998e-54fe567ee0c1");
    private static readonly Guid SwapChain2Iid = new("a8be2ac4-199f-4946-b331-79599fb98de7");
    private static readonly Guid SwapChainPanelNativeIid = new("63aad0b8-7c24-40ff-85a8-640d944cc325");
    private static readonly Guid Texture2DIid = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

    private static nint factory;
    private static nint d3d11Device;
    private static nint d3d11DeviceContext;
    private static nint d3d11Query;
    private static nint d3d9DeviceEx;

    public static nint CreateSwapChain(uint width, uint height)
    {
        EnsureD3D11();

        SwapChainDesc1 desc = new()
        {
            Width = width,
            Height = height,
            Format = FormatB8G8R8A8UNorm,
            SampleDesc = new() { Count = 1 },
            BufferUsage = UsageRenderTargetOutput,
            BufferCount = 3,
            Scaling = ScalingStretch,
            SwapEffect = SwapEffectFlipSequential,
            AlphaMode = AlphaModeIgnore
        };

        nint swapChain1 = 0;
        ((delegate* unmanaged[Stdcall]<nint, nint, SwapChainDesc1*, nint, nint*, int>)VTable(factory, 24))(factory, d3d11Device, &desc, 0, &swapChain1).Success();

        Guid iid = SwapChain2Iid;
        nint swapChain2 = 0;
        ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)VTable(swapChain1, 0))(swapChain1, &iid, &swapChain2).Success();
        Release(ref swapChain1);

        return swapChain2;
    }

    public static void SetPanelSwapChain(nint panel, nint swapChain)
    {
        Guid iid = SwapChainPanelNativeIid;
        nint nativePanel = 0;
        ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)VTable(panel, 0))(panel, &iid, &nativePanel).Success();

        ((delegate* unmanaged[Stdcall]<nint, nint, int>)VTable(nativePanel, 3))(nativePanel, swapChain).Success();
        Release(ref nativePanel);
    }

    public static void SetSwapChainScale(nint swapChain, float scaleX, float scaleY)
    {
        Matrix3x2F matrix = new()
        {
            M11 = 1.0f / scaleX,
            M22 = 1.0f / scaleY
        };

        ((delegate* unmanaged[Stdcall]<nint, Matrix3x2F*, int>)VTable(swapChain, 34))(swapChain, &matrix).Success();
    }

    public static void ResizeSwapChain(nint swapChain, uint width, uint height)
    {
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, uint, uint, uint, int>)VTable(swapChain, 13))(swapChain, 3, width, height, FormatB8G8R8A8UNorm, 0).Success();
    }

    public static void PresentSwapChain(nint swapChain, nint sharedTexture)
    {
        Guid iid = Texture2DIid;
        nint backBuffer = 0;
        ((delegate* unmanaged[Stdcall]<nint, uint, Guid*, nint*, int>)VTable(swapChain, 9))(swapChain, 0, &iid, &backBuffer).Success();

        CopyTexture(sharedTexture, backBuffer);
        Release(ref backBuffer);

        ((delegate* unmanaged[Stdcall]<nint, uint, uint, int>)VTable(swapChain, 8))(swapChain, 1, 0).Success();
    }

    public static void CreateD3D9Surface(uint width, uint height, out nint renderTarget, out nint renderSurface, out nint sharedTexture)
    {
        EnsureD3D11();
        EnsureD3D9();

        nint d3d9Handle = 0;
        nint createdTarget = 0;
        delegate* unmanaged[Stdcall]<nint, uint, uint, uint, uint, uint, uint, nint*, nint*, int> createTexture = (delegate* unmanaged[Stdcall]<nint, uint, uint, uint, uint, uint, uint, nint*, nint*, int>)VTable(d3d9DeviceEx, 23);

        createTexture(d3d9DeviceEx,
                      width,
                      height,
                      1,
                      D3D9UsageRenderTarget,
                      D3D9FormatA8R8G8B8,
                      D3D9PoolDefault,
                      &createdTarget,
                      &d3d9Handle).Success();

        nint createdSurface = 0;
        ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)VTable(createdTarget, 18))(createdTarget, 0, &createdSurface).Success();

        Guid iid = Texture2DIid;
        nint openedTexture = 0;
        ((delegate* unmanaged[Stdcall]<nint, nint, Guid*, nint*, int>)VTable(d3d11Device, 28))(d3d11Device, d3d9Handle, &iid, &openedTexture).Success();

        renderTarget = createdTarget;
        renderSurface = createdSurface;
        sharedTexture = openedTexture;
    }

    public static void CreateSharedTexture(GraphicsContext context, uint width, uint height, out nint sharedTexture, out Texture drawable)
    {
        EnsureD3D11();

        Texture2DDesc desc = new()
        {
            Width = width,
            Height = height,
            MipLevels = 1,
            ArraySize = 1,
            Format = FormatB8G8R8A8UNorm,
            SampleDesc = new() { Count = 1 },
            BindFlags = D3D11BindRenderTarget,
            MiscFlags = D3D11ResourceMiscShared | D3D11ResourceMiscSharedNtHandle
        };

        nint createdTexture = 0;
        ((delegate* unmanaged[Stdcall]<nint, Texture2DDesc*, nint, nint*, int>)VTable(d3d11Device, 5))(d3d11Device, &desc, 0, &createdTexture).Success();

        Guid resourceIid = Resource1Iid;
        nint resource = 0;
        ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)VTable(createdTexture, 0))(createdTexture, &resourceIid, &resource).Success();

        nint sharedHandle = 0;
        ((delegate* unmanaged[Stdcall]<nint, nint, uint, nint, nint*, int>)VTable(resource, 13))(resource, 0, SharedResourceReadWrite, 0, &sharedHandle).Success();
        Release(ref resource);

        Texture createdDrawable = context.CreateTexture(new()
        {
            Type = TextureType.Texture2D,
            Format = ViewHelper.SurfaceFormat,
            Width = width,
            Height = height,
            Depth = 1,
            MipLevels = 1,
            ArrayLayers = 1,
            SampleCount = SampleCount.Count1,
            Usages = TextureUsages.ColorAttachment | TextureUsages.TransferDst
        }, NativeTextureType.D3D11TextureNtHandle, sharedHandle);

        _ = CloseHandle(sharedHandle);

        sharedTexture = createdTexture;
        drawable = createdDrawable;
    }

    public static void DestroySharedTexture(ref nint sharedTexture, ref Texture drawable)
    {
        drawable.Dispose();
        drawable = null!;

        Release(ref sharedTexture);
    }

    public static void CopyTexture(nint src, nint dst)
    {
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, void>)VTable(d3d11DeviceContext, 47))(d3d11DeviceContext, dst, src);
        ((delegate* unmanaged[Stdcall]<nint, nint, void>)VTable(d3d11DeviceContext, 28))(d3d11DeviceContext, d3d11Query);

        while (((delegate* unmanaged[Stdcall]<nint, nint, nint, uint, uint, int>)VTable(d3d11DeviceContext, 29))(d3d11DeviceContext, d3d11Query, 0, 0, 0) is 1)
        {
            Thread.Yield();
        }
    }

    public static void Release(ref nint instance)
    {
        if (instance is not 0)
        {
            ((delegate* unmanaged[Stdcall]<nint, uint>)VTable(instance, 2))(instance);
            instance = 0;
        }
    }

    private static void* VTable(nint instance, int index)
    {
        return (*(void***)instance)[index];
    }

    private static void EnsureD3D11()
    {
        if (d3d11Device is not 0)
        {
            return;
        }

        Guid factoryIid = Factory2Iid;
        nint createdFactory = 0;
        CreateDXGIFactory2(0, &factoryIid, &createdFactory).Success();

        nint createdDevice = 0;
        nint createdDeviceContext = 0;
        D3D11CreateDevice(0,
                          D3D11DriverTypeHardware,
                          0,
                          D3D11CreateDeviceBgraSupport,
                          0,
                          0,
                          D3D11SdkVersion,
                          &createdDevice,
                          0,
                          &createdDeviceContext).Success();

        QueryDesc queryDesc = new();
        nint createdQuery = 0;
        ((delegate* unmanaged[Stdcall]<nint, QueryDesc*, nint*, int>)VTable(createdDevice, 24))(createdDevice, &queryDesc, &createdQuery).Success();

        factory = createdFactory;
        d3d11Device = createdDevice;
        d3d11DeviceContext = createdDeviceContext;
        d3d11Query = createdQuery;
    }

    private static void EnsureD3D9()
    {
        if (d3d9DeviceEx is not 0)
        {
            return;
        }

        nint createdD3D9Ex = 0;
        Direct3DCreate9Ex(D3D9SdkVersion, &createdD3D9Ex).Success();

        PresentParameters present = new()
        {
            BackBufferWidth = 1,
            BackBufferHeight = 1,
            BackBufferFormat = D3D9FormatX8R8G8B8,
            BackBufferCount = 1,
            SwapEffect = D3D9SwapEffectDiscard,
            Windowed = 1
        };

        nint createdDeviceEx = 0;
        delegate* unmanaged[Stdcall]<nint, uint, uint, nint, uint, PresentParameters*, nint, nint*, int> createDeviceEx = (delegate* unmanaged[Stdcall]<nint, uint, uint, nint, uint, PresentParameters*, nint, nint*, int>)VTable(createdD3D9Ex, 20);

        createDeviceEx(createdD3D9Ex,
                       0,
                       D3D9DevTypeHal,
                       0,
                       D3D9CreateBehaviorFlags,
                       &present,
                       0,
                       &createdDeviceEx).Success();

        Release(ref createdD3D9Ex);

        d3d9DeviceEx = createdDeviceEx;
    }
}

[StructLayout(LayoutKind.Sequential)]
file struct SampleDesc
{
    public uint Count;

    public uint Quality;
}

[StructLayout(LayoutKind.Sequential)]
file struct SwapChainDesc1
{
    public uint Width;

    public uint Height;

    public uint Format;

    public int Stereo;

    public SampleDesc SampleDesc;

    public uint BufferUsage;

    public uint BufferCount;

    public uint Scaling;

    public uint SwapEffect;

    public uint AlphaMode;

    public uint Flags;
}

[StructLayout(LayoutKind.Sequential)]
file struct Texture2DDesc
{
    public uint Width;

    public uint Height;

    public uint MipLevels;

    public uint ArraySize;

    public uint Format;

    public SampleDesc SampleDesc;

    public uint Usage;

    public uint BindFlags;

    public uint CPUAccessFlags;

    public uint MiscFlags;
}

[StructLayout(LayoutKind.Sequential)]
file struct QueryDesc
{
    public uint Query;

    public uint MiscFlags;
}

[StructLayout(LayoutKind.Sequential)]
file struct PresentParameters
{
    public uint BackBufferWidth;

    public uint BackBufferHeight;

    public uint BackBufferFormat;

    public uint BackBufferCount;

    public uint MultiSampleType;

    public uint MultiSampleQuality;

    public uint SwapEffect;

    public nint HDeviceWindow;

    public int Windowed;

    public int EnableAutoDepthStencil;

    public uint AutoDepthStencilFormat;

    public uint Flags;

    public uint FullScreenRefreshRateInHz;

    public uint PresentationInterval;
}

[StructLayout(LayoutKind.Sequential)]
file struct Matrix3x2F
{
    public float M11;

    public float M12;

    public float M21;

    public float M22;

    public float M31;

    public float M32;
}
