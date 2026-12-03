using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Passes;

internal class CanvasPass : DisposableObject
{
    private readonly SKPaint fillPaint = new() { IsAntialias = true };
    private readonly SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPathEffect selectionDash = SKPathEffect.CreateDash([6.0f, 5.0f], 0.0f);
    private readonly SKPaint selectionDashPaint;

    private SKPicture? cachedPicture;
    private SKRect cachedBounds;
    private uint cachedVersion = uint.MaxValue;

    public CanvasPass()
    {
        selectionDashPaint = new()
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            PathEffect = selectionDash
        };
    }

    public void Draw(SKCanvas canvas, CanvasWorkspace workspace, InputHandler input, OverlayHandler overlay, in CanvasTheme theme)
    {
        BackgroundHelper.DrawPattern(canvas,
                                     workspace.Document.Background,
                                     workspace.Viewport.Pan,
                                     workspace.Viewport.Zoom,
                                     App.LogicalWidth,
                                     App.LogicalHeight,
                                     fillPaint,
                                     strokePaint);

        DrawDocument(canvas, workspace, in theme);
        DrawSelectionOverlays(canvas, workspace, in theme);
        DrawCanvasCursor(canvas, workspace, input, overlay, in theme);
    }

    protected override void Destroy()
    {
        cachedPicture?.Dispose();
        cachedPicture = null;

        selectionDashPaint?.Dispose();
        selectionDash?.Dispose();
        strokePaint?.Dispose();
        fillPaint?.Dispose();
    }

    private void DrawDocument(SKCanvas canvas, CanvasWorkspace workspace, in CanvasTheme theme)
    {
        CanvasDocument document = workspace.Document;
        SelectionSession selection = workspace.Selection;
        SKRect visibleWorldBounds = workspace.Viewport.GetVisibleWorldBounds();

        canvas.Save();
        canvas.Translate(workspace.Viewport.Pan.X, workspace.Viewport.Pan.Y);
        canvas.Scale(workspace.Viewport.Zoom, workspace.Viewport.Zoom);

        if (selection.IsTransforming)
        {
            DrawTransformedSelection(canvas, document, selection.SelectedIndices, selection.TransformMatrix);
        }
        else
        {
            DrawCachedDocument(canvas, document, visibleWorldBounds);
        }

        int hoveredIndex = selection.HoveredStrokeIndex;
        if (hoveredIndex >= 0 && hoveredIndex < document.StrokeCount && !selection.IsTransforming && !workspace.StrokeBuilder.IsActive)
        {
            bool isStrokeEraser = workspace.ActiveTool is ToolKind.Eraser && workspace.Brush.EraserMode is EraserMode.Stroke;
            SKColor highlightColor = isStrokeEraser ? theme.Danger.WithAlpha(185) : theme.Accent.WithAlpha(165);
            float highlightWidth = 2.4f / MathF.Max(0.2f, workspace.Viewport.Zoom);

            DrawStrokeHighlight(canvas, document.Strokes[hoveredIndex], highlightColor, highlightWidth, strokePaint);
        }

        if (workspace.StrokeBuilder.IsActive)
        {
            (SKPath? previewOutline, SKPath? previewInterior) = workspace.StrokeBuilder.GetPreviewGeometry();

            if (previewInterior?.IsEmpty == false)
            {
                fillPaint.Color = workspace.StrokeBuilder.ActiveColor.WithAlpha(StrokeBuilder.ShapeInteriorAlpha);
                canvas.DrawPath(previewInterior, fillPaint);
            }

            if (previewOutline?.IsEmpty == false)
            {
                fillPaint.Color = workspace.StrokeBuilder.ActiveColor;
                canvas.DrawPath(previewOutline, fillPaint);
            }
        }

        canvas.Restore();
    }

    private void DrawCachedDocument(SKCanvas canvas, CanvasDocument document, SKRect visibleWorldBounds)
    {
        if (document.StrokeCount is 0)
        {
            return;
        }

        if (cachedVersion != document.Version)
        {
            RebuildCache(document);
        }

        if (cachedPicture is null || cachedBounds.IsEmpty || !cachedBounds.IntersectsWith(visibleWorldBounds))
        {
            return;
        }

        canvas.DrawPicture(cachedPicture);
    }

    private void RebuildCache(CanvasDocument document)
    {
        cachedPicture?.Dispose();
        cachedPicture = null;

        if (!document.TryGetBounds(out SKRect union))
        {
            cachedBounds = SKRect.Empty;
            cachedVersion = document.Version;

            return;
        }

        cachedBounds = union;

        using SKPictureRecorder recorder = new();
        SKCanvas recordedCanvas = recorder.BeginRecording(SKRect.Inflate(union, 4.0f, 4.0f));

        IReadOnlyList<InkStroke> strokes = document.Strokes;
        for (int i = 0; i < strokes.Count; i++)
        {
            DrawStroke(recordedCanvas, strokes[i], fillPaint);
        }

        cachedPicture = recorder.EndRecording();
        cachedVersion = document.Version;
    }

    private void DrawTransformedSelection(SKCanvas canvas, CanvasDocument document, IReadOnlySet<int> selectedIndices, SKMatrix transform)
    {
        IReadOnlyList<InkStroke> strokes = document.Strokes;
        for (int i = 0; i < strokes.Count; i++)
        {
            if (selectedIndices.Contains(i))
            {
                canvas.Save();
                canvas.Concat(in transform);
                DrawStroke(canvas, strokes[i], fillPaint);
                canvas.Restore();
            }
            else
            {
                DrawStroke(canvas, strokes[i], fillPaint);
            }
        }
    }

    private void DrawSelectionOverlays(SKCanvas canvas, CanvasWorkspace workspace, in CanvasTheme theme)
    {
        SelectionSession selection = workspace.Selection;

        if (selection.TryGetBounds(workspace.Document.Strokes, out SKRect selectionWorldBounds))
        {
            SKRect screenRect = SKRect.Inflate(workspace.Viewport.WorldToScreen(selectionWorldBounds), SelectionSession.SelectionPaddingPixels, SelectionSession.SelectionPaddingPixels);

            fillPaint.Color = theme.AccentFill;
            canvas.DrawRoundRect(screenRect, 4.0f, 4.0f, fillPaint);

            strokePaint.Color = theme.Accent;
            strokePaint.StrokeWidth = 1.5f;
            canvas.DrawRoundRect(screenRect, 4.0f, 4.0f, strokePaint);

            SelectionHandle highlighted = selection.ActiveHandle is not SelectionHandle.None ? selection.ActiveHandle : selection.HoveredHandle;

            DrawSelectionHandle(canvas, screenRect.Left, screenRect.Top, highlighted is SelectionHandle.TopLeft, in theme);
            DrawSelectionHandle(canvas, screenRect.Right, screenRect.Top, highlighted is SelectionHandle.TopRight, in theme);
            DrawSelectionHandle(canvas, screenRect.Left, screenRect.Bottom, highlighted is SelectionHandle.BottomLeft, in theme);
            DrawSelectionHandle(canvas, screenRect.Right, screenRect.Bottom, highlighted is SelectionHandle.BottomRight, in theme);
        }

        if (selection.IsMarqueeActive)
        {
            SKRect marqueeScreen = workspace.Viewport.WorldToScreen(selection.MarqueeWorldRect);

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

    private void DrawCanvasCursor(SKCanvas canvas, CanvasWorkspace workspace, InputHandler input, OverlayHandler overlay, in CanvasTheme theme)
    {
        if (!input.HasPointer || overlay.IsPointOverUI(input.PointerScreen) || input.IsPanning)
        {
            return;
        }

        SKPoint pointer = input.PointerScreen;
        float zoom = workspace.Viewport.Zoom;

        if (workspace.Eraser.IsRightButton || (!input.IsSpaceHeld && workspace.ActiveTool is ToolKind.Eraser))
        {
            float radius = MathF.Max(5.0f, workspace.Brush.EraserRadius * zoom);
            SKColor ringColor = workspace.Brush.EraserMode is EraserMode.Stroke ? theme.Danger : theme.Accent;

            fillPaint.Color = ringColor.WithAlpha(20);
            canvas.DrawCircle(pointer, radius, fillPaint);

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 160) : new(0, 0, 0, 120);
            strokePaint.StrokeWidth = 2.4f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = ringColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.35f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            return;
        }

        if (input.IsSpaceHeld || workspace.ActiveTool is ToolKind.Hand or ToolKind.Select)
        {
            return;
        }

        if (StrokeBuilder.IsShapeTool(workspace.ActiveTool))
        {
            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 180) : new(0, 0, 0, 120);
            strokePaint.StrokeWidth = 2.4f;
            canvas.DrawLine(pointer.X - 7.5f, pointer.Y, pointer.X + 7.5f, pointer.Y, strokePaint);
            canvas.DrawLine(pointer.X, pointer.Y - 7.5f, pointer.X, pointer.Y + 7.5f, strokePaint);

            strokePaint.Color = theme.Accent;
            strokePaint.StrokeWidth = 1.25f;
            canvas.DrawLine(pointer.X - 7.5f, pointer.Y, pointer.X + 7.5f, pointer.Y, strokePaint);
            canvas.DrawLine(pointer.X, pointer.Y - 7.5f, pointer.X, pointer.Y + 7.5f, strokePaint);

            return;
        }

        if (workspace.ActiveTool is ToolKind.Pen or ToolKind.Marker or ToolKind.Highlighter)
        {
            float radius = MathF.Max(2.5f, workspace.Brush.GetStrokeWidth(workspace.ActiveTool) * 0.5f * zoom);
            SKColor inkColor = ThemeHelper.GetInkColor(workspace.Brush.ColorIndex);

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 180) : new(0, 0, 0, 130);
            strokePaint.StrokeWidth = 2.2f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = inkColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.15f;
            canvas.DrawCircle(pointer, radius, strokePaint);
        }
    }

    public static void DrawStroke(SKCanvas canvas, InkStroke stroke, SKPaint fillPaint)
    {
        if (stroke.InteriorPath?.IsEmpty == false && stroke.InteriorAlpha > 0)
        {
            fillPaint.Color = stroke.Color.WithAlpha(stroke.InteriorAlpha);
            canvas.DrawPath(stroke.InteriorPath, fillPaint);
        }

        if (!stroke.Path.IsEmpty)
        {
            fillPaint.Color = stroke.Color;
            canvas.DrawPath(stroke.Path, fillPaint);
        }
    }

    private static void DrawStrokeHighlight(SKCanvas canvas, InkStroke stroke, SKColor highlightColor, float strokeWidth, SKPaint strokePaint)
    {
        strokePaint.Color = highlightColor;
        strokePaint.StrokeWidth = strokeWidth;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;

        if (!stroke.Path.IsEmpty)
        {
            canvas.DrawPath(stroke.Path, strokePaint);
        }
        else if (stroke.InteriorPath?.IsEmpty == false)
        {
            canvas.DrawPath(stroke.InteriorPath, strokePaint);
        }
    }
}
