using InkCanvas.Helpers;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class CanvasWorkspace : DisposableObject
{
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

    public bool IsMsaaEnabled { get; private set; } = true;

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
        int clamped = Math.Clamp(colorIndex, 0, ThemeHelper.InkColors.Length - 1);
        brush.ColorIndex = clamped;

        if (ActiveTool is ToolKind.Select && Selection.HasSelection)
        {
            Document.RecolorStrokes(Selection.SelectedIndices, ThemeHelper.GetInkColor(clamped));
        }
    }

    public void SelectSizeIndex(int sizeIndex)
    {
        brush.SetSizeIndex(ActiveTool, sizeIndex);
    }

    public void StepSizeIndex(int delta)
    {
        ToolKind targetTool = StrokeBuilder.IsDrawingTool(ActiveTool) || ActiveTool is ToolKind.Eraser ? ActiveTool : ToolKind.Pen;
        brush.StepSizeIndex(targetTool, delta);
    }

    public void ToggleShapeFilled()
    {
        brush.IsShapeFilled = !brush.IsShapeFilled;
    }

    public void SetEraserMode(EraserMode mode)
    {
        brush.EraserMode = mode;
    }

    public void ToggleMsaa()
    {
        IsMsaaEnabled = !IsMsaaEnabled;
    }

    public void SetBackground(BackgroundStyle style)
    {
        if (Document.Background == style)
        {
            return;
        }

        (_, _, _, _, bool previousLight) = ThemeHelper.GetBackgroundColors(Document.Background);
        (_, _, _, _, bool nextLight) = ThemeHelper.GetBackgroundColors(style);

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
        int next = ((int)Document.Background + 1) % 6;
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

    public void ClearCanvas()
    {
        CancelActiveInteractions();

        if (Document.Clear())
        {
            Selection.Clear();
        }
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

    public void BeginStroke(SKPoint worldPoint, double timeSeconds)
    {
        SKColor baseColor = ThemeHelper.GetInkColor(brush.ColorIndex);
        SKColor inkColor = BrushSettings.ResolveInkColor(ActiveTool, baseColor);
        float width = brush.GetStrokeWidth(ActiveTool);

        StrokeBuilder.Begin(ActiveTool, worldPoint, timeSeconds, inkColor, width, Viewport.Zoom, brush.IsShapeFilled);
    }

    public void CompleteStroke()
    {
        InkStroke? completed = StrokeBuilder.Complete();
        if (completed is not null)
        {
            Document.AddStroke(completed);
        }
    }

    public void BeginErase(SKPoint worldPoint, bool isRightButton)
    {
        Selection.ClearHover();

        if (Eraser.Begin(Document, worldPoint, brush.EraserRadius, brush.EraserMode, isRightButton))
        {
            Selection.Clear();
        }
    }

    public void ContinueErase(SKPoint worldPoint)
    {
        if (Eraser.Continue(Document, worldPoint, brush.EraserRadius, brush.EraserMode))
        {
            Selection.Clear();
        }
    }

    public void FinishErase()
    {
        Eraser.End(Document);
    }

    public void UpdateHover(SKPoint screenPoint, bool isPointerOverUi)
    {
        if (isPointerOverUi)
        {
            Selection.ClearHover();

            return;
        }

        Selection.UpdateHover(Document, Viewport, screenPoint, ActiveTool, brush.EraserMode, brush.EraserRadius);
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
