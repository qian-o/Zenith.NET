using System.Numerics;
using CornellBox.Handlers;
using CornellBox.Helpers;
using CornellBox.Models;
using Hexa.NET.ImGui;
using Silk.NET.GLFW;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Extensions.ImGui;
using Zenith.NET.Extensions.Upscaling;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

namespace CornellBox;

internal static class App
{
    public const PixelFormat ColorFormat = PixelFormat.B8G8R8A8UNorm;

    private static readonly IWindow window;
    private static readonly IInputContext input;
    private static readonly ImGuiHandler imGui;
    private static readonly FrameGenerationSwapChain swapChain;
    private static readonly CameraHandler camera;
    private static readonly Renderer renderer;

    private static bool isFrameGenerationEnabled;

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
            // These validation messages are caused by known issues in Vulkan drivers when FSR is enabled.
            if (args.Message.Contains("vkCmdDispatch(): the storage image descriptor", StringComparison.Ordinal))
            {
                return;
            }

            Console.WriteLine($"[{args.Severity}] {args.Message}");
        };

        Context.InitializeUpscaling();

        window = Window.Create(WindowOptions.Default with
        {
            Size = new(1280, 720),
            API = GraphicsAPI.None,
            Title = "Cornell Box - Zenith.NET"
        });
        window.Initialize();
        window.Center();

        input = window.CreateInput();
        imGui = new(input);

        Context.InitializeImGui(imGui, new()
        {
            ColorFormats = [ColorFormat],
            SampleCount = SampleCount.Count1
        }, ImGuiColorSpace.Legacy);

        isFrameGenerationEnabled = Context.Capabilities.FrameGenerationSupported;

        swapChain = Context.CreateFrameGenerationSwapChain(new()
        {
            Surface = CreateSurface(),
            Format = ColorFormat,
            IsVerticalSyncEnabled = true
        });

        camera = new(input, new(0.0f, 212.0f, -950.0f), new(0.0f, 168.0f, 250.0f))
        {
            NearPlane = 18.0f,
            FarPlane = 16000.0f,
            Speed = 280.0f
        };

        renderer = new(isFrameGenerationEnabled);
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

        renderer.Dispose();
        camera.Dispose();
        swapChain.Dispose();
        imGui.Dispose();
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

        camera.Update(deltaSeconds);
        renderer.Update(deltaSeconds);

        Context.BeginImGuiFrame(deltaSeconds, LogicalWidth, LogicalHeight, DpiScale);

        ImGuiHelper.Overlay(DrawOverlay);
        ImGuiHelper.Settings(DrawSettings);

        ImGui.GetBackgroundDrawList().AddImage(renderer.Color.ImGuiBinding, Vector2.Zero, new(LogicalWidth, LogicalHeight));
    }

    private static void OnRender(double deltaSeconds)
    {
        if (PhysicalWidth is 0 || PhysicalHeight is 0)
        {
            return;
        }

        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        FrameGenerationSwapChainArgs args = renderer.Render(commandBuffer, camera, deltaSeconds);

        Texture drawable = swapChain.Drawable;
        commandBuffer.Transition(drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        Context.EndImGuiFrame(commandBuffer, ColorAttachment.Clear(drawable, default));
        commandBuffer.Transition(drawable, default, TextureLayout.ColorAttachment, TextureLayout.Sampled);

        commandBuffer.Submit();

        if (isFrameGenerationEnabled)
        {
            swapChain.Present(args);
        }
        else
        {
            swapChain.Present();
        }
    }

    private static void OnFramebufferResize(Vector2D<int> size)
    {
        if (PhysicalWidth is 0 || PhysicalHeight is 0)
        {
            return;
        }

        Context.GraphicsQueue.Timeline.Signal().Wait();

        swapChain.Resize(PhysicalWidth, PhysicalHeight);
        renderer.Resize(isFrameGenerationEnabled);
    }

    private static void DrawOverlay()
    {
        float framerate = ImGui.GetIO().Framerate * (isFrameGenerationEnabled ? 2.0f : 1.0f);

        ImGui.Text(Context.Capabilities.DeviceName);
        ImGui.Text($"GraphicsApi: {Context.GraphicsApi}");
        ImGui.Text($"FPS: {framerate:F1}");
    }

    private static void DrawSettings()
    {
        bool isPaused = renderer.IsPaused;
        if (ImGui.Checkbox("Pause", ref isPaused))
        {
            renderer.IsPaused = isPaused;
        }

        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize("Reset").X - (ImGui.GetStyle().FramePadding.X * 2.0f));

        if (ImGui.Button("Reset"))
        {
            camera.Reset();
            renderer.Reset();
        }

        ImGui.Separator();

        int presetIndex = (int)renderer.Preset;
        if (ImGui.Combo("Atmosphere", ref presetIndex, "Day\0Sunset\0Night\0"))
        {
            renderer.Preset = (AtmospherePreset)presetIndex;
        }

        ImGui.Separator();

        bool hasRenderChanged = false;

        ImGui.BeginDisabled(!Context.Capabilities.SuperResolutionSupported);

        int qualityIndex = renderer.Quality is UpscalingQuality quality ? (int)quality + 1 : 0;
        if (ImGui.Combo("Upscaling Quality", ref qualityIndex, "Off\0Native\0Quality\0Balanced\0Performance\0Ultra Performance\0"))
        {
            UpscalingQuality? selectedQuality = qualityIndex is 0 ? null : (UpscalingQuality)(qualityIndex - 1);
            if (renderer.Quality != selectedQuality)
            {
                renderer.Quality = selectedQuality;
                hasRenderChanged = true;
            }
        }

        ImGui.EndDisabled();

        ImGui.BeginDisabled(!Context.Capabilities.FrameGenerationSupported);

        if (ImGui.Checkbox("Frame Generation", ref isFrameGenerationEnabled))
        {
            hasRenderChanged = true;
        }

        ImGui.EndDisabled();

        if (hasRenderChanged)
        {
            Context.GraphicsQueue.Timeline.Signal().Wait();

            renderer.Resize(isFrameGenerationEnabled);
        }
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
