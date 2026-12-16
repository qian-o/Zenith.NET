using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;
using Silk.NET.Direct3D9;
using Silk.NET.DXGI;
using D3D9Format = Silk.NET.Direct3D9.Format;
using DXGIFormat = Silk.NET.DXGI.Format;
using PresentParameters = Silk.NET.Direct3D9.PresentParameters;

namespace Zenith.NET.Views.WPF;

public class ZenithView : Control, IZenithView
{
    public static readonly DependencyProperty GraphicsContextProperty = DependencyProperty.Register(nameof(GraphicsContext), typeof(GraphicsContext), typeof(ZenithView), new(null, OnGraphicsContextChanged));

    private readonly D3DImage image = new();

    private Surface? surface;

    public ZenithView()
    {
        Unloaded += (_, _) => ReleaseResources();
    }

    public GraphicsContext? GraphicsContext
    {
        get => (GraphicsContext?)GetValue(GraphicsContextProperty);
        set => SetValue(GraphicsContextProperty, value);
    }

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || ActualWidth <= 0.0 || ActualHeight <= 0.0 || !image.IsFrontBufferAvailable)
        {
            return;
        }

        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        uint width = (uint)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
        uint height = (uint)Math.Ceiling(ActualHeight * dpi.DpiScaleY);

        if (surface is null || surface.Width != width || surface.Height != height)
        {
            ReleaseResources();

            surface = new(GraphicsContext, width, height);
        }

        Presenting?.Invoke(this, new(GraphicsContext, surface.Drawable, TextureLayout.Common));

        if (surface is not null && image.IsFrontBufferAvailable)
        {
            surface.Present(image);

            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (surface is not null && image.IsFrontBufferAvailable)
        {
            drawingContext.DrawImage(image, new(0.0, 0.0, ActualWidth, ActualHeight));
        }

        if (DesignerProperties.GetIsInDesignMode(this) && ActualWidth > 1.0 && ActualHeight > 1.0)
        {
            drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x11, 0x13, 0x18)), null, new(0.0, 0.0, ActualWidth, ActualHeight));
            drawingContext.DrawRectangle(null, new(new SolidColorBrush(Color.FromRgb(0x26, 0x2B, 0x36)), 1.0), new(0.5, 0.5, ActualWidth - 1.0, ActualHeight - 1.0));

            double iconSize = Math.Min(Math.Min(ActualWidth, ActualHeight) * 0.4, 128.0);
            double scale = iconSize / 512.0;
            double offsetX = (ActualWidth - iconSize) / 2.0;
            double offsetY = (ActualHeight - iconSize) / 2.0;

            Pen bracketPen = new(new SolidColorBrush(Color.FromRgb(0x2A, 0xB4, 0xF7)), 40.0)
            {
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round
            };

            Pen markPen = new(new SolidColorBrush(Color.FromRgb(0x0B, 0x79, 0xF7)), 40.0)
            {
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round
            };

            StreamGeometry brackets = new();
            using (StreamGeometryContext geometryContext = brackets.Open())
            {
                geometryContext.BeginFigure(new(156.0, 82.8), isFilled: false, isClosed: false);
                geometryContext.PolyLineTo([new(56.0, 256.0), new(156.0, 429.2)], isStroked: true, isSmoothJoin: true);

                geometryContext.BeginFigure(new(356.0, 82.8), isFilled: false, isClosed: false);
                geometryContext.PolyLineTo([new(456.0, 256.0), new(356.0, 429.2)], isStroked: true, isSmoothJoin: true);
            }

            StreamGeometry mark = new();
            using (StreamGeometryContext geometryContext = mark.Open())
            {
                geometryContext.BeginFigure(new(156.0, 82.8), isFilled: false, isClosed: false);
                geometryContext.PolyLineTo([new(356.0, 82.8), new(156.0, 429.2), new(356.0, 429.2)], isStroked: true, isSmoothJoin: true);
            }

            drawingContext.PushTransform(new MatrixTransform(scale, 0.0, 0.0, scale, offsetX, offsetY));
            drawingContext.DrawGeometry(null, bracketPen, brackets);
            drawingContext.DrawGeometry(null, markPen, mark);
            drawingContext.Pop();
        }
    }

    private void ReleaseResources()
    {
        if (surface is not null)
        {
            if (image.IsFrontBufferAvailable)
            {
                image.Lock();
                image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, 0);
                image.Unlock();
            }

            surface.Dispose();
            surface = null;
        }
    }

    private static void OnGraphicsContextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ZenithView view = (ZenithView)d;
        view.ReleaseResources();
        view.InvalidateVisual();
    }
}

file static unsafe class D3D
{
    public static ComPtr<IDirect3D9Ex> D3D9Ex = new();

    public static ComPtr<IDirect3DDevice9Ex> D3D9DeviceEx = new();

    public static ComPtr<ID3D11Device> D3D11Device = new();

    public static ComPtr<ID3D11DeviceContext> D3D11DeviceContext = new();

    static D3D()
    {
        D3D9 = D3D9.GetApi(null);
        D3D11 = D3D11.GetApi(null);

        Success(D3D9.Direct3DCreate9Ex(D3D9.SdkVersion, D3D9Ex.GetAddressOf()));

        PresentParameters present = new()
        {
            BackBufferWidth = 1,
            BackBufferHeight = 1,
            BackBufferFormat = D3D9Format.X8R8G8B8,
            BackBufferCount = 1,
            SwapEffect = Swapeffect.Discard,
            Windowed = 1
        };

        Success(D3D9Ex.CreateDeviceEx(0,
                                      Devtype.Hal,
                                      0,
                                      D3D9.CreateHardwareVertexprocessing | D3D9.CreateMultithreaded | D3D9.CreatePuredevice | D3D9.CreateFpuPreserve,
                                      &present,
                                      default(Displaymodeex*),
                                      D3D9DeviceEx.GetAddressOf()));

        Success(D3D11.CreateDevice(default,
                                   D3DDriverType.Hardware,
                                   0,
                                   (uint)CreateDeviceFlag.BgraSupport,
                                   default,
                                   0,
                                   D3D11.SdkVersion,
                                   D3D11Device.GetAddressOf(),
                                   default,
                                   D3D11DeviceContext.GetAddressOf()));
    }

    public static D3D9 D3D9 { get; }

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

    public ComPtr<IDirect3DTexture9> D3D9RenderTarget = new();

    public ComPtr<IDirect3DSurface9> D3D9RenderSurface = new();

    public ComPtr<ID3D11Texture2D> D3D9SharedTexture = new();

    public ComPtr<ID3D11Texture2D> D3D11RenderTarget = new();

    public Surface(GraphicsContext context, uint width, uint height)
    {
        Context = context;
        Width = width;
        Height = height;

        QueryDesc queryDesc = new();
        D3D.Success(D3D.D3D11Device.CreateQuery(&queryDesc, Query.GetAddressOf()));

        void* d3d9Handle = null;
        D3D.Success(D3D.D3D9DeviceEx.CreateTexture(width, height, 1, D3D9.UsageRendertarget, D3D9Format.A8R8G8B8, Pool.Default, D3D9RenderTarget.GetAddressOf(), &d3d9Handle));
        D3D.Success(D3D9RenderTarget.GetSurfaceLevel(0, D3D9RenderSurface.GetAddressOf()));
        D3D.Success(D3D.D3D11Device.OpenSharedResource(d3d9Handle, SilkMarshal.GuidPtrOf<ID3D11Texture2D>(), (void**)D3D9SharedTexture.GetAddressOf()));

        Texture2DDesc desc = new()
        {
            Width = width,
            Height = height,
            MipLevels = 1,
            ArraySize = 1,
            Format = IZenithView.Format is PixelFormat.R8G8B8A8UNorm ? DXGIFormat.FormatR8G8B8A8Unorm : DXGIFormat.FormatB8G8R8A8Unorm,
            SampleDesc = new() { Count = 1 },
            BindFlags = (uint)BindFlag.RenderTarget,
            MiscFlags = (uint)(ResourceMiscFlag.Shared | ResourceMiscFlag.SharedNthandle)
        };

        D3D.Success(D3D.D3D11Device.CreateTexture2D(&desc, default(SubresourceData*), D3D11RenderTarget.GetAddressOf()));

        using ComPtr<IDXGIResource1> resource = new();
        D3D.Success(D3D11RenderTarget.QueryInterface(SilkMarshal.GuidPtrOf<IDXGIResource1>(), (void**)resource.GetAddressOf()));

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

    public void Present(D3DImage image)
    {
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, (nint)D3D9RenderSurface.Handle);

        D3D.D3D11DeviceContext.CopyResource((ID3D11Resource*)D3D9SharedTexture.Handle, (ID3D11Resource*)D3D11RenderTarget.Handle);
        D3D.D3D11DeviceContext.End(Query);

        while (D3D.D3D11DeviceContext.GetData(Query, default, 0, 0) is 1)
        {
            Thread.Yield();
        }

        image.AddDirtyRect(new(0, 0, (int)Width, (int)Height));
        image.Unlock();
    }

    protected override void Destroy()
    {
        Drawable.Dispose();
        CloseHandle(sharedHandle);
        D3D11RenderTarget.Dispose();
        D3D9SharedTexture.Dispose();
        D3D9RenderSurface.Dispose();
        D3D9RenderTarget.Dispose();
        Query.Dispose();
    }
}
