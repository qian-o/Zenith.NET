using System.Numerics;
using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using Silk.NET.GLFW;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Extensions.Skia;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

namespace InkCanvas;

internal static class App
{
    public const PixelFormat ColorFormat = PixelFormat.B8G8R8A8UNorm;

    private static readonly IWindow window;
    private static readonly IInputContext input;
    private static readonly SwapChain swapChain;
    private static readonly CanvasWorkspace workspace;
    private static readonly Renderer renderer;
    private static readonly OverlayHandler overlay;
    private static readonly InputHandler inputHandler;

    private static double smoothedFps;

    static App()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("This application only supports Windows, macOS, and Linux.");
        }

        if (OperatingSystem.IsWindows())
        {
            Context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        }
        else if (OperatingSystem.IsMacOS())
        {
            Context = GraphicsContext.CreateMetal(useValidationLayer: true);
        }
        else
        {
            Context = GraphicsContext.CreateVulkan(useValidationLayer: true);
        }

        Context.ValidationMessage += static (_, args) =>
        {
            // These validation messages are caused by known issues in Skia's D3D12 backend.
            if (args.Message.StartsWith("ID3D12DescriptorHeap::GetGPUDescriptorHandleForHeapStart:", StringComparison.Ordinal)
                || args.Message.StartsWith("ID3D12Device::CreateSampler2:", StringComparison.Ordinal)
                || args.Message.StartsWith("ID3D12CommandList::ClearRenderTargetView:", StringComparison.Ordinal))
            {
                return;
            }

            Console.WriteLine($"[{args.Severity}] {args.Message}");
        };

        Context.InitializeSkia();

        window = Window.Create(WindowOptions.Default with
        {
            Size = new(1280, 720),
            API = GraphicsAPI.None,
            Title = "Ink Canvas - Zenith.NET"
        });
        window.Initialize();
        window.Center();

        input = window.CreateInput();

        swapChain = Context.CreateSwapChain(new()
        {
            Surface = CreateSurface(),
            Format = ColorFormat,
            IsVerticalSyncEnabled = true
        });

        workspace = new(LogicalWidth, LogicalHeight);
        renderer = new(workspace);
        overlay = new(renderer.TelemetryStatsWidth);
        inputHandler = new(input, workspace, overlay);
    }

    public static GraphicsContext Context { get; }

    public static uint PhysicalWidth => (uint)window.FramebufferSize.X;

    public static uint PhysicalHeight => (uint)window.FramebufferSize.Y;

    public static uint LogicalWidth => (uint)MathF.Round(PhysicalWidth / DpiScale.X);

    public static uint LogicalHeight => (uint)MathF.Round(PhysicalHeight / DpiScale.Y);

    public static unsafe Vector2 DpiScale
    {
        get
        {
            GlfwProvider.GLFW.Value.GetMonitorContentScale(GlfwProvider.GLFW.Value.GetMonitors(out _)[window.Monitor!.Index], out float scaleX, out float scaleY);

            return new(scaleX, scaleY);
        }
    }

    public static void Run()
    {
        window.Update += OnUpdate;
        window.Render += OnRender;
        window.FramebufferResize += OnFramebufferResize;

        window.Run();

        window.FramebufferResize -= OnFramebufferResize;
        window.Render -= OnRender;
        window.Update -= OnUpdate;

        Context.GraphicsQueue.Timeline.Signal().Wait();

        inputHandler.Dispose();
        renderer.Dispose();
        workspace.Dispose();
        swapChain.Dispose();
        input.Dispose();
        window.Dispose();

        Context.Dispose();
    }

    public static Vector2 ToLogicalPosition(Vector2 position)
    {
        if (window.Size.X is 0 || window.Size.Y is 0)
        {
            return Vector2.Zero;
        }

        return position * (Vector2)window.FramebufferSize / ((Vector2)window.Size * DpiScale);
    }

    private static void OnUpdate(double deltaSeconds)
    {
        if (PhysicalWidth is 0 || PhysicalHeight is 0)
        {
            return;
        }

        if (deltaSeconds > 0.0001)
        {
            double instantFps = 1.0 / deltaSeconds;
            smoothedFps = smoothedFps is 0.0 ? instantFps : (smoothedFps * 0.9) + (instantFps * 0.1);
        }

        workspace.Viewport.SetViewportSize(LogicalWidth, LogicalHeight);
        workspace.Update(deltaSeconds);
        overlay.Update(workspace, LogicalWidth, LogicalHeight, deltaSeconds);
    }

    private static void OnRender(double deltaSeconds)
    {
        if (PhysicalWidth is 0 || PhysicalHeight is 0)
        {
            return;
        }

        renderer.Render(swapChain, inputHandler, overlay, smoothedFps);
    }

    private static void OnFramebufferResize(Vector2D<int> size)
    {
        if (PhysicalWidth is 0 || PhysicalHeight is 0)
        {
            return;
        }

        Context.GraphicsQueue.Timeline.Signal().Wait();

        swapChain.Resize(PhysicalWidth, PhysicalHeight);
        workspace.Viewport.SetViewportSize(LogicalWidth, LogicalHeight);
        renderer.Resize();
    }

    private static Surface CreateSurface()
    {
        if (OperatingSystem.IsWindows())
        {
            return Surface.Win32(window.Native!.Win32!.Value.Hwnd, PhysicalWidth, PhysicalHeight);
        }

        if (OperatingSystem.IsMacOS())
        {
            return Surface.Apple(CocoaHelper.CreateLayer(window.Native!.Cocoa!.Value), PhysicalWidth, PhysicalHeight);
        }

        if (window.Native!.Wayland.HasValue)
        {
            return Surface.Wayland(window.Native.Wayland.Value.Display, window.Native.Wayland.Value.Surface, PhysicalWidth, PhysicalHeight);
        }

        return Surface.Xlib(window.Native.X11!.Value.Display, (nint)window.Native.X11.Value.Window, PhysicalWidth, PhysicalHeight);
    }
}
