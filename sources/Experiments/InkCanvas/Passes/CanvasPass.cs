using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Passes;

internal class CanvasPass : DisposableObject
{
    private readonly SKPaint fillPaint = new() { IsAntialias = true };
    private readonly SKPathEffect selectionDash = SKPathEffect.CreateDash([6.0f, 5.0f], 0.0f);
    private readonly SKPathBuilder geometryBuilder = new();
    private readonly SKPaint selectionDashPaint;
    private readonly SKPaint strokePaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke
    };

    private SKPicture? cachedHighlighterPicture;
    private SKPicture? cachedInkPicture;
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
        DisposeCache();

        selectionDashPaint?.Dispose();
        strokePaint?.Dispose();
        geometryBuilder?.Dispose();
        selectionDash?.Dispose();
        fillPaint?.Dispose();
    }

    private void DrawDocument(SKCanvas canvas, CanvasWorkspace workspace, in CanvasTheme theme)
    {
        CanvasDocument document = workspace.Document;
        SelectionSession selection = workspace.Selection;
        SKRect visibleWorldBounds = workspace.Viewport.GetVisibleWorldBounds();

        bool hasPreview = workspace.StrokeBuilder.IsActive;
        SKPath? previewPath = null;
        float previewWidth = 0.0f;
        bool previewFilled = false;
        bool previewHighlighter = false;
        bool previewArrow = false;

        if (hasPreview)
        {
            (previewPath, previewWidth, previewFilled, previewHighlighter, previewArrow) = workspace.StrokeBuilder.GetPreviewData();
        }

        canvas.Save();
        canvas.Translate(workspace.Viewport.Pan.X, workspace.Viewport.Pan.Y);
        canvas.Scale(workspace.Viewport.Zoom, workspace.Viewport.Zoom);

        if (selection.IsTransforming)
        {
            DrawTransformedSelection(canvas, document, selection.SelectedIndices, selection.TransformMatrix);
        }
        else if (workspace.Eraser.IsActive)
        {
            DrawLayer(canvas, document.Strokes, visibleWorldBounds, drawHighlighters: true);

            if (hasPreview && previewHighlighter)
            {
                RenderHelper.DrawGeometry(canvas, previewPath, null, workspace.StrokeBuilder.ActiveColor, previewWidth, previewFilled, previewArrow, fillPaint, strokePaint, geometryBuilder);
            }

            DrawLayer(canvas, document.Strokes, visibleWorldBounds, drawHighlighters: false);
        }
        else
        {
            EnsureCache(document);

            bool drawCached = document.StrokeCount > 0 && !cachedBounds.IsEmpty && cachedBounds.IntersectsWith(visibleWorldBounds);

            if (drawCached && cachedHighlighterPicture is not null)
            {
                canvas.DrawPicture(cachedHighlighterPicture);
            }

            if (hasPreview && previewHighlighter)
            {
                RenderHelper.DrawGeometry(canvas, previewPath, null, workspace.StrokeBuilder.ActiveColor, previewWidth, previewFilled, previewArrow, fillPaint, strokePaint, geometryBuilder);
            }

            if (drawCached && cachedInkPicture is not null)
            {
                canvas.DrawPicture(cachedInkPicture);
            }
        }

        int hoveredIndex = selection.HoveredStrokeIndex;
        if (hoveredIndex >= 0 && hoveredIndex < document.StrokeCount && !selection.IsTransforming && !hasPreview)
        {
            bool isStrokeEraser = workspace.ActiveTool is ToolKind.Eraser && workspace.Brush.EraserMode is EraserMode.Stroke;
            SKColor highlightColor = isStrokeEraser ? theme.Danger.WithAlpha(185) : theme.Accent.WithAlpha(165);
            float highlightWidth = 2.4f / MathF.Max(0.2f, workspace.Viewport.Zoom);

            RenderHelper.DrawStrokeHighlight(canvas, document.Strokes[hoveredIndex], highlightColor, highlightWidth, strokePaint, geometryBuilder);
        }

        if (hasPreview && !previewHighlighter)
        {
            RenderHelper.DrawGeometry(canvas, previewPath, null, workspace.StrokeBuilder.ActiveColor, previewWidth, previewFilled, previewArrow, fillPaint, strokePaint, geometryBuilder);
        }

        canvas.Restore();
    }

    private void EnsureCache(CanvasDocument document)
    {
        if (cachedVersion == document.Version)
        {
            return;
        }

        DisposeCache();

        if (!document.TryGetBounds(out SKRect union))
        {
            cachedBounds = SKRect.Empty;
            cachedVersion = document.Version;

            return;
        }

        cachedBounds = union;

        SKRect recordRect = SKRect.Inflate(union, 4.0f, 4.0f);
        IReadOnlyList<InkStroke> strokes = document.Strokes;
        bool hasHighlighters = false;
        bool hasInk = false;

        for (int i = 0; i < strokes.Count; i++)
        {
            if (strokes[i].IsHighlighter)
            {
                hasHighlighters = true;
            }
            else
            {
                hasInk = true;
            }
        }

        if (hasHighlighters)
        {
            using SKPictureRecorder recorder = new();
            SKCanvas recordedCanvas = recorder.BeginRecording(recordRect);

            DrawLayer(recordedCanvas, strokes, recordRect, drawHighlighters: true);

            cachedHighlighterPicture = recorder.EndRecording();
        }

        if (hasInk)
        {
            using SKPictureRecorder recorder = new();
            SKCanvas recordedCanvas = recorder.BeginRecording(recordRect);

            DrawLayer(recordedCanvas, strokes, recordRect, drawHighlighters: false);

            cachedInkPicture = recorder.EndRecording();
        }

        cachedVersion = document.Version;
    }

    private void DisposeCache()
    {
        cachedInkPicture?.Dispose();
        cachedInkPicture = null;
        cachedHighlighterPicture?.Dispose();
        cachedHighlighterPicture = null;
    }

    private void DrawLayer(SKCanvas canvas, IReadOnlyList<InkStroke> strokes, SKRect clipBounds, bool drawHighlighters)
    {
        for (int i = 0; i < strokes.Count; i++)
        {
            InkStroke stroke = strokes[i];
            if (stroke.IsHighlighter == drawHighlighters && !stroke.Bounds.IsEmpty && stroke.Bounds.IntersectsWith(clipBounds))
            {
                RenderHelper.DrawGeometry(canvas, stroke.Path, stroke.AuxPath, stroke.Color, stroke.StrokeWidth, stroke.IsFilled, stroke.IsArrow, fillPaint, strokePaint, geometryBuilder);
            }
        }
    }

    private void DrawTransformedSelection(SKCanvas canvas, CanvasDocument document, IReadOnlySet<int> selectedIndices, SKMatrix transform)
    {
        IReadOnlyList<InkStroke> strokes = document.Strokes;
        for (int layer = 0; layer < 2; layer++)
        {
            bool drawHighlighters = layer is 0;

            for (int i = 0; i < strokes.Count; i++)
            {
                InkStroke stroke = strokes[i];
                if (stroke.IsHighlighter != drawHighlighters)
                {
                    continue;
                }

                if (!selectedIndices.Contains(i))
                {
                    RenderHelper.DrawGeometry(canvas, stroke.Path, stroke.AuxPath, stroke.Color, stroke.StrokeWidth, stroke.IsFilled, stroke.IsArrow, fillPaint, strokePaint, geometryBuilder);

                    continue;
                }

                if (stroke.StrokeWidth <= 0.0f)
                {
                    canvas.Save();
                    canvas.Concat(in transform);
                    RenderHelper.DrawGeometry(canvas, stroke.Path, stroke.AuxPath, stroke.Color, stroke.StrokeWidth, stroke.IsFilled, stroke.IsArrow, fillPaint, strokePaint, geometryBuilder);
                    canvas.Restore();

                    continue;
                }

                if (stroke.IsArrow)
                {
                    SKPoint start = transform.MapPoint(stroke.Path.GetPoint(0));
                    SKPoint end = transform.MapPoint(stroke.Path.GetPoint(1));

                    RenderHelper.DrawArrow(canvas, start, end, stroke.Color, stroke.StrokeWidth, fillPaint, strokePaint, geometryBuilder);

                    continue;
                }

                geometryBuilder.Reset();
                geometryBuilder.FillType = stroke.Path.FillType;
                geometryBuilder.AddPath(stroke.Path, in transform, SKPathAddMode.Append);

                using SKPath transformedPath = geometryBuilder.Detach();

                RenderHelper.DrawGeometry(canvas, transformedPath, null, stroke.Color, stroke.StrokeWidth, stroke.IsFilled, isArrow: false, fillPaint, strokePaint, geometryBuilder);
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

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 175) : new(15, 23, 42, 175);
            strokePaint.StrokeWidth = 3.0f;
            canvas.DrawRoundRect(screenRect, 4.0f, 4.0f, strokePaint);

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
        float half = isHighlighted ? 4.8f : 4.0f;
        SKRect handle = new(x - half, y - half, x + half, y + half);

        strokePaint.Color = theme.IsLight ? new(255, 255, 255, 190) : new(15, 23, 42, 190);
        strokePaint.StrokeWidth = 3.2f;
        canvas.DrawRoundRect(handle, 2.2f, 2.2f, strokePaint);

        fillPaint.Color = isHighlighted ? theme.ActivePill : theme.OnActivePill;
        canvas.DrawRoundRect(handle, 2.2f, 2.2f, fillPaint);

        strokePaint.Color = theme.ActivePill;
        strokePaint.StrokeWidth = 1.5f;
        canvas.DrawRoundRect(handle, 2.2f, 2.2f, strokePaint);
    }

    private void DrawCanvasCursor(SKCanvas canvas, CanvasWorkspace workspace, InputHandler input, OverlayHandler overlay, in CanvasTheme theme)
    {
        if (!input.HasPointer || overlay.IsPointOverUI(input.PointerScreen) || input.IsPanning)
        {
            return;
        }

        SKPoint pointer = input.PointerScreen;
        float zoom = workspace.Viewport.Zoom;

        if (!input.IsSpaceHeld && workspace.ActiveTool is ToolKind.Eraser)
        {
            bool isStrokeMode = workspace.Brush.EraserMode is EraserMode.Stroke;
            float radius = isStrokeMode ? BrushSettings.StrokeEraserScreenRadius : MathF.Max(5.0f, workspace.Brush.EraserRadius * zoom);
            SKColor ringColor = isStrokeMode ? theme.Danger : theme.Accent;

            fillPaint.Color = ringColor.WithAlpha(20);
            canvas.DrawCircle(pointer, radius, fillPaint);

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 160) : new(0, 0, 0, 120);
            strokePaint.StrokeWidth = 2.4f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = ringColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.35f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            if (isStrokeMode)
            {
                const float CrossHalf = 3.2f;
                canvas.DrawLine(pointer.X - CrossHalf, pointer.Y - CrossHalf, pointer.X + CrossHalf, pointer.Y + CrossHalf, strokePaint);
                canvas.DrawLine(pointer.X + CrossHalf, pointer.Y - CrossHalf, pointer.X - CrossHalf, pointer.Y + CrossHalf, strokePaint);
            }

            return;
        }

        if (input.IsSpaceHeld || workspace.ActiveTool is ToolKind.Select)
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

        if (workspace.ActiveTool is ToolKind.Pen or ToolKind.Highlighter)
        {
            float radius = MathF.Max(2.5f, workspace.Brush.GetStrokeWidth(workspace.ActiveTool) * 0.5f * zoom);
            SKColor inkColor = BrushSettings.GetInkColor(workspace.Brush.ColorIndex);
            SKColor haloColor = theme.IsLight ? new(255, 255, 255, 180) : new(0, 0, 0, 130);

            strokePaint.Color = haloColor;
            strokePaint.StrokeWidth = 2.2f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = inkColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.15f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            if (radius > 9.0f)
            {
                fillPaint.Color = haloColor;
                canvas.DrawCircle(pointer, 2.1f, fillPaint);

                fillPaint.Color = inkColor.WithAlpha(220);
                canvas.DrawCircle(pointer, 1.25f, fillPaint);
            }
        }
    }
}
