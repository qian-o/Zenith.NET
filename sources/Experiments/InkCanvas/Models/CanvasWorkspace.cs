using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class CanvasWorkspace : DisposableObject
{
    private const int BackgroundStyleCount = 6;

    private BrushSettings brush = BrushSettings.Default();

    public CanvasWorkspace(float viewportWidth, float viewportHeight)
    {
        Document = new();
        Viewport = new(viewportWidth, viewportHeight);
        Selection = new();
        StrokeBuilder = new();
        Eraser = new();
    }

    public CanvasDocument Document { get; }

    public CanvasViewport Viewport { get; }

    public SelectionSession Selection { get; }

    public StrokeBuilder StrokeBuilder { get; }

    public EraserSession Eraser { get; }

    public ToolKind ActiveTool { get; private set; } = ToolKind.Pen;

    public ref readonly BrushSettings Brush => ref brush;

    public float EffectiveEraserWorldRadius => brush.EraserMode is EraserMode.Stroke ? BrushSettings.StrokeEraserScreenRadius / MathF.Max(0.2f, Viewport.Zoom) : brush.EraserRadius;

    public void Update(double deltaSeconds)
    {
        Viewport.Update(deltaSeconds);
    }

    public void SelectTool(ToolKind tool)
    {
        if (ActiveTool == tool)
        {
            return;
        }

        CancelActiveInteractions();
        ActiveTool = tool;
        Selection.ClearHover();

        if (tool is not ToolKind.Select)
        {
            Selection.Clear();
        }
    }

    public void SelectColor(int colorIndex)
    {
        int clamped = Math.Clamp(colorIndex, 0, BrushSettings.PaletteCount - 1);
        brush.ColorIndex = clamped;

        if (ActiveTool is ToolKind.Select && Selection.HasSelection)
        {
            Document.RecolorStrokes(Selection.SelectedIndices, BrushSettings.GetInkColor(clamped));
        }
    }

    public void SelectSizeIndex(int sizeIndex)
    {
        int clamped = Math.Clamp(sizeIndex, 0, BrushSettings.SizePresetCount - 1);

        if (ActiveTool is ToolKind.Select && Selection.HasSelection)
        {
            brush.StrokeSizeIndex = clamped;
            Document.ResizeStrokes(Selection.SelectedIndices, clamped);

            return;
        }

        brush.SetSizeIndex(ActiveTool, clamped);
    }

    public void StepSizeIndex(int delta)
    {
        if (ActiveTool is ToolKind.Select && Selection.HasSelection)
        {
            int nextIndex = Math.Clamp(brush.StrokeSizeIndex + delta, 0, BrushSettings.SizePresetCount - 1);
            brush.StrokeSizeIndex = nextIndex;
            Document.ResizeStrokes(Selection.SelectedIndices, nextIndex);

            return;
        }

        if (ActiveTool is ToolKind.Eraser && brush.EraserMode is EraserMode.Stroke)
        {
            return;
        }

        ToolKind targetTool = StrokeBuilder.IsDrawingTool(ActiveTool) || ActiveTool is ToolKind.Eraser ? ActiveTool : ToolKind.Pen;
        brush.StepSizeIndex(targetTool, delta);
    }

    public void ToggleShapeFilled()
    {
        if (ActiveTool is ToolKind.Select && Selection.HasSelection)
        {
            bool nextFilled = !Selection.AreAllFillableFilled(Document.Strokes);
            brush.IsShapeFilled = nextFilled;
            Document.SetStrokesFilled(Selection.SelectedIndices, nextFilled);

            return;
        }

        brush.IsShapeFilled = !brush.IsShapeFilled;
    }

    public void SetEraserMode(EraserMode mode)
    {
        brush.EraserMode = mode;
    }

    public void SetBackground(BackgroundStyle style)
    {
        if (Document.Background == style)
        {
            return;
        }

        bool previousLight = BrushSettings.IsLightBackground(Document.Background);
        bool nextLight = BrushSettings.IsLightBackground(style);

        Document.Background = style;

        if (nextLight && !previousLight && brush.ColorIndex is 0)
        {
            brush.ColorIndex = 1;
        }
        else if (!nextLight && previousLight && brush.ColorIndex is 1)
        {
            brush.ColorIndex = 0;
        }
    }

    public void CycleBackground()
    {
        int next = ((int)Document.Background + 1) % BackgroundStyleCount;
        SetBackground((BackgroundStyle)next);
    }

    public void Undo()
    {
        CancelActiveInteractions();

        if (Document.Undo())
        {
            Selection.Clear();
        }
    }

    public void Redo()
    {
        CancelActiveInteractions();

        if (Document.Redo())
        {
            Selection.Clear();
        }
    }

    public bool ClearCanvas()
    {
        CancelActiveInteractions();

        if (Document.Clear())
        {
            Selection.Clear();

            return true;
        }

        return false;
    }

    public void DuplicateSelection()
    {
        if (!Selection.HasSelection)
        {
            return;
        }

        float offset = 24.0f / MathF.Max(0.25f, Viewport.Zoom);
        List<int> duplicated = Document.DuplicateStrokes(Selection.SelectedIndices, new(offset, offset));
        if (duplicated.Count > 0)
        {
            Selection.SetSelected(duplicated);
        }
    }

    public void DeleteSelection()
    {
        if (!Selection.HasSelection)
        {
            return;
        }

        if (Document.DeleteStrokes(Selection.SelectedIndices))
        {
            Selection.Clear();
        }
    }

    public void SelectAll()
    {
        CancelActiveInteractions();
        ActiveTool = ToolKind.Select;
        Selection.SelectAll(Document.StrokeCount);
    }

    public void StepZoom(float factor)
    {
        Viewport.StepZoom(factor);
    }

    public void ResetViewport()
    {
        Viewport.Reset();
    }

    public void FitViewport()
    {
        if (Document.TryGetBounds(out SKRect bounds))
        {
            Viewport.FitBounds(bounds);
        }
        else
        {
            Viewport.Reset();
        }
    }

    public void BeginStroke(SKPoint worldPoint)
    {
        SKColor baseColor = BrushSettings.GetInkColor(brush.ColorIndex);
        SKColor inkColor = BrushSettings.ResolveInkColor(ActiveTool, baseColor);
        int sizeIndex = brush.GetSizeIndex(ActiveTool);
        float width = brush.GetStrokeWidth(ActiveTool);

        StrokeBuilder.Begin(ActiveTool, worldPoint, inkColor, width, sizeIndex, Viewport.Zoom, brush.IsShapeFilled);
    }

    public void CompleteStroke()
    {
        InkStroke? completed = StrokeBuilder.Complete();
        if (completed is not null)
        {
            Document.AddStroke(completed);
        }
    }

    public void BeginErase(SKPoint worldPoint)
    {
        Selection.ClearHover();

        if (Eraser.Begin(Document, worldPoint, EffectiveEraserWorldRadius, brush.EraserMode))
        {
            Selection.Clear();
        }
    }

    public void ContinueErase(SKPoint worldPoint)
    {
        if (Eraser.Continue(Document, worldPoint, EffectiveEraserWorldRadius, brush.EraserMode))
        {
            Selection.Clear();
        }
    }

    public void FinishErase()
    {
        Eraser.End(Document);
    }

    public void UpdateHover(SKPoint screenPoint, bool isPointerOverUI)
    {
        if (isPointerOverUI)
        {
            Selection.ClearHover();

            return;
        }

        Selection.UpdateHover(Document, Viewport, screenPoint, ActiveTool, brush.EraserMode);
    }

    public void CancelActiveInteractions()
    {
        Eraser.End(Document);
        StrokeBuilder.Cancel();
        Selection.Cancel();
    }

    protected override void Destroy()
    {
        Eraser?.Dispose();
        StrokeBuilder?.Dispose();
        Document?.Dispose();
    }
}
