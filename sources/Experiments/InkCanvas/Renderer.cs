using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;
using Zenith.NET;
using Zenith.NET.Extensions.Skia;

namespace InkCanvas;

internal class Renderer : DisposableObject
{
    private readonly WorkspaceHandler workspace;
    private readonly Action<SKCanvas> drawFrame;
    private readonly SKPaint fillPaint = new() { IsAntialias = true };
    private readonly SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPathEffect selectionDash = SKPathEffect.CreateDash([6.0f, 5.0f], 0.0f);
    private readonly SKPaint selectionDashPaint;

    private SkiaTexture? texture;

    public Renderer(WorkspaceHandler workspace)
    {
        this.workspace = workspace;
        drawFrame = DrawFrame;

        selectionDashPaint = new()
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            PathEffect = selectionDash
        };
    }

    public void Render(SwapChain swapChain)
    {
        EnsureTexture(workspace.Document.IsMsaaEnabled);

        texture!.Render(drawFrame);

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

        selectionDashPaint?.Dispose();
        selectionDash?.Dispose();
        strokePaint?.Dispose();
        fillPaint?.Dispose();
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

        canvas.Save();
        canvas.Scale(App.DpiScale.X, App.DpiScale.Y);

        BackgroundHelper.Draw(canvas,
                              workspace.Document.Background,
                              workspace.Viewport.Pan,
                              workspace.Viewport.Zoom,
                              App.LogicalWidth,
                              App.LogicalHeight,
                              fillPaint,
                              strokePaint);

        DrawDocument(canvas, in theme);
        DrawSelectionOverlays(canvas, in theme);

        workspace.Overlay.Draw(canvas, workspace);

        canvas.Restore();
    }

    private void DrawDocument(SKCanvas canvas, in CanvasTheme theme)
    {
        SKRect visibleWorldBounds = workspace.Viewport.GetVisibleWorldBounds();
        CanvasDocument document = workspace.Document;

        canvas.Save();
        canvas.Translate(workspace.Viewport.Pan.X, workspace.Viewport.Pan.Y);
        canvas.Scale(workspace.Viewport.Zoom, workspace.Viewport.Zoom);

        if (workspace.IsTransformingSelection)
        {
            DrawTransformedSelection(canvas, document, workspace.SelectedIndices, workspace.SelectionTransform);
        }
        else
        {
            document.Draw(canvas, visibleWorldBounds, fillPaint);
        }

        int hoveredIndex = workspace.HoveredStrokeIndex;
        if (hoveredIndex >= 0 && hoveredIndex < document.StrokeCount && !workspace.IsTransformingSelection && !workspace.StrokeBuilder.IsActive)
        {
            bool isStrokeEraser = workspace.ActiveTool is ToolKind.Eraser && workspace.Brush.EraserMode is EraserMode.Stroke;
            SKColor highlightColor = isStrokeEraser ? theme.Danger.WithAlpha(185) : theme.Accent.WithAlpha(165);
            float highlightWidth = 2.4f / MathF.Max(0.2f, workspace.Viewport.Zoom);

            document.Strokes[hoveredIndex].DrawHighlight(canvas, highlightColor, highlightWidth, strokePaint);
        }

        if (workspace.StrokeBuilder.IsActive)
        {
            workspace.StrokeBuilder.DrawPreview(canvas, fillPaint);
        }

        canvas.Restore();
    }

    private void DrawTransformedSelection(SKCanvas canvas, CanvasDocument document, IReadOnlySet<int> selectedIndices, SKMatrix transform)
    {
        for (int i = 0; i < document.StrokeCount; i++)
        {
            if (selectedIndices.Contains(i))
            {
                canvas.Save();
                canvas.Concat(in transform);
                document.Strokes[i].Draw(canvas, fillPaint);
                canvas.Restore();
            }
            else
            {
                document.Strokes[i].Draw(canvas, fillPaint);
            }
        }
    }

    private void DrawSelectionOverlays(SKCanvas canvas, in CanvasTheme theme)
    {
        if (workspace.TryGetSelectionBounds(out SKRect selectionWorldBounds))
        {
            SKRect screenRect = SKRect.Inflate(workspace.Viewport.WorldToScreen(selectionWorldBounds), 6.0f, 6.0f);

            fillPaint.Color = theme.AccentFill;
            canvas.DrawRoundRect(screenRect, 4.0f, 4.0f, fillPaint);

            strokePaint.Color = theme.Accent;
            strokePaint.StrokeWidth = 1.5f;
            canvas.DrawRoundRect(screenRect, 4.0f, 4.0f, strokePaint);

            SelectionHandle highlighted = workspace.ActiveHandle is not SelectionHandle.None ? workspace.ActiveHandle : workspace.HoveredHandle;

            DrawSelectionHandle(canvas, screenRect.Left, screenRect.Top, highlighted is SelectionHandle.TopLeft, in theme);
            DrawSelectionHandle(canvas, screenRect.Right, screenRect.Top, highlighted is SelectionHandle.TopRight, in theme);
            DrawSelectionHandle(canvas, screenRect.Left, screenRect.Bottom, highlighted is SelectionHandle.BottomLeft, in theme);
            DrawSelectionHandle(canvas, screenRect.Right, screenRect.Bottom, highlighted is SelectionHandle.BottomRight, in theme);
        }

        if (workspace.IsMarqueeActive)
        {
            SKRect marqueeScreen = workspace.Viewport.WorldToScreen(workspace.MarqueeWorldRect);

            fillPaint.Color = theme.AccentFill;
            canvas.DrawRect(marqueeScreen, fillPaint);

            selectionDashPaint.Color = theme.Accent;
            canvas.DrawRect(marqueeScreen, selectionDashPaint);
        }
    }

    private void DrawSelectionHandle(SKCanvas canvas, float x, float y, bool isHighlighted, in CanvasTheme theme)
    {
        float half = isHighlighted ? 4.5f : 3.6f;
        SKRect handle = new(x - half, y - half, x + half, y + half);

        fillPaint.Color = isHighlighted ? theme.ActivePill : theme.OnActivePill;
        canvas.DrawRoundRect(handle, 2.0f, 2.0f, fillPaint);

        strokePaint.Color = theme.ActivePill;
        strokePaint.StrokeWidth = 1.5f;
        canvas.DrawRoundRect(handle, 2.0f, 2.0f, strokePaint);
    }
}
