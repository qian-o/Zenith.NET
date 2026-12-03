using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using InkCanvas.Passes;
using SkiaSharp;
using Zenith.NET;
using Zenith.NET.Extensions.Skia;

namespace InkCanvas;

internal class Renderer : DisposableObject
{
    private readonly CanvasWorkspace workspace;
    private readonly CanvasPass canvasPass;
    private readonly OverlayPass overlayPass;
    private readonly Action<SKCanvas> drawFrame;

    private SkiaTexture? texture;
    private InputHandler? currentInput;
    private OverlayHandler? currentOverlay;
    private double currentFramesPerSecond;

    public Renderer(CanvasWorkspace workspace)
    {
        this.workspace = workspace;

        canvasPass = new();
        overlayPass = new();
        drawFrame = DrawFrame;
    }

    public float TelemetryStatsWidth => overlayPass.TelemetryStatsWidth;

    public void Render(SwapChain swapChain, InputHandler input, OverlayHandler overlay, double framesPerSecond)
    {
        EnsureTexture(workspace.IsMsaaEnabled);

        currentInput = input;
        currentOverlay = overlay;
        currentFramesPerSecond = framesPerSecond;

        texture!.Render(drawFrame);

        currentInput = null;
        currentOverlay = null;

        CommandBuffer commandBuffer = swapChain.Queue.CommandBuffer();
        Texture drawable = swapChain.Drawable;

        commandBuffer.Transition(texture, default, texture.RequiredLayout, TextureLayout.CopySrc);
        commandBuffer.Transition(drawable, default, TextureLayout.Undefined, TextureLayout.CopyDst);

        commandBuffer.CopyTexture(texture, default, default, drawable, default, default, new()
        {
            Width = App.PhysicalWidth,
            Height = App.PhysicalHeight,
            Depth = 1
        });

        commandBuffer.Transition(drawable, default, TextureLayout.CopyDst, TextureLayout.Present);
        commandBuffer.Transition(texture, default, TextureLayout.CopySrc, texture.RequiredLayout);
        commandBuffer.Submit().Wait();

        swapChain.Present();
    }

    public void Resize()
    {
        DestroyTexture();
    }

    protected override void Destroy()
    {
        DestroyTexture();

        overlayPass?.Dispose();
        canvasPass?.Dispose();
    }

    private void EnsureTexture(bool isMsaaEnabled)
    {
        if (texture is not null
            && texture.Desc.Format == App.ColorFormat
            && texture.Desc.Width == App.PhysicalWidth
            && texture.Desc.Height == App.PhysicalHeight
            && texture.Desc.IsMultisamplingEnabled == isMsaaEnabled)
        {
            return;
        }

        DestroyTexture();
        CreateTexture(isMsaaEnabled);
    }

    private void CreateTexture(bool isMsaaEnabled)
    {
        texture = App.Context.CreateSkiaTexture(new()
        {
            Format = App.ColorFormat,
            Width = App.PhysicalWidth,
            Height = App.PhysicalHeight,
            IsMultisamplingEnabled = isMsaaEnabled
        });
    }

    private void DestroyTexture()
    {
        texture?.Dispose();
        texture = null;
    }

    private void DrawFrame(SKCanvas canvas)
    {
        ref readonly CanvasTheme theme = ref ThemeHelper.GetTheme(workspace.Document.Background);

        BackgroundHelper.ClearSurface(canvas, workspace.Document.Background);

        canvas.Save();
        canvas.Scale(App.DpiScale.X, App.DpiScale.Y);

        canvasPass.Draw(canvas, workspace, currentInput!, currentOverlay!, in theme);
        overlayPass.Draw(canvas, workspace, currentOverlay!, currentFramesPerSecond, in theme);

        canvas.Restore();
    }
}
