using System.Numerics;
using InkCanvas.Helpers;
using InkCanvas.Models;
using Silk.NET.Input;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Handlers;

internal class WorkspaceHandler : DisposableObject
{
    private const float DragDeadzonePixels = 3.5f;
    private const float HandleHitRadiusPixels = 9.5f;
    private const float SelectionPaddingPixels = 6.0f;

    private readonly IMouse? mouse;
    private readonly IKeyboard? keyboard;
    private readonly HashSet<Key> pressedKeys = [];
    private readonly HashSet<int> selectedIndices = [];
    private readonly SKPathBuilder eraserBuilder = new();
    private readonly SKPaint eraserGeometryPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private BrushSettings brush = BrushSettings.Default();
    private ToolKind activeTool = ToolKind.Pen;
    private StandardCursor appliedCursor = StandardCursor.Default;
    private double elapsedSeconds;
    private SKPoint pointerScreen;
    private bool hasPointer;
    private bool isUiCaptured;
    private bool isPanning;
    private SKPoint panLastScreen;
    private bool isErasing;
    private bool isRightErasing;
    private bool hasErasedAny;
    private SelectionHandle activeHandle;
    private SelectionHandle hoveredHandle;
    private int hoveredStrokeIndex = -1;
    private bool isPendingMove;
    private SKPoint dragStartScreen;
    private SKPoint dragStartWorld;
    private SKRect transformStartBounds;
    private SKMatrix selectionTransform = SKMatrix.Identity;
    private bool isMarqueeSelecting;
    private SKPoint marqueeStartWorld;
    private SKRect marqueeWorldRect;

    public WorkspaceHandler(IInputContext input)
    {
        Document = new();
        Viewport = new();
        StrokeBuilder = new();
        Overlay = new();

        if (input.Mice.Count > 0)
        {
            mouse = input.Mice[0];
            mouse.MouseDown += OnMouseDown;
            mouse.MouseUp += OnMouseUp;
            mouse.MouseMove += OnMouseMove;
            mouse.Scroll += OnMouseScroll;
        }

        if (input.Keyboards.Count > 0)
        {
            keyboard = input.Keyboards[0];
            keyboard.KeyDown += OnKeyDown;
            keyboard.KeyUp += OnKeyUp;
        }
    }

    public CanvasDocument Document { get; }

    public ViewportHandler Viewport { get; }

    public StrokeBuilder StrokeBuilder { get; }

    public OverlayHandler Overlay { get; }

    public ToolKind ActiveTool => activeTool;

    public ref readonly BrushSettings Brush => ref brush;

    public IReadOnlySet<int> SelectedIndices => selectedIndices;

    public bool IsTransformingSelection => activeHandle is not SelectionHandle.None && !isPendingMove;

    public SKMatrix SelectionTransform => IsTransformingSelection ? selectionTransform : SKMatrix.Identity;

    public SelectionHandle ActiveHandle => activeHandle;

    public SelectionHandle HoveredHandle => hoveredHandle;

    public int HoveredStrokeIndex => hoveredStrokeIndex;

    public bool IsMarqueeActive => isMarqueeSelecting;

    public SKRect MarqueeWorldRect => marqueeWorldRect;

    public bool IsRightErasing => isRightErasing;

    public bool IsPanning => isPanning;

    public bool IsSpaceHeld => pressedKeys.Contains(Key.Space);

    public SKPoint PointerScreen => pointerScreen;

    public bool HasPointer => hasPointer;

    public double FramesPerSecond { get; set; }

    private bool IsShiftHeld => pressedKeys.Contains(Key.ShiftLeft) || pressedKeys.Contains(Key.ShiftRight);

    private bool IsPrimaryModifierHeld
    {
        get
        {
            bool hasControl = pressedKeys.Contains(Key.ControlLeft) || pressedKeys.Contains(Key.ControlRight);

            if (OperatingSystem.IsMacOS())
            {
                return hasControl || pressedKeys.Contains(Key.SuperLeft) || pressedKeys.Contains(Key.SuperRight);
            }

            return hasControl;
        }
    }

    public void Update(double deltaSeconds)
    {
        elapsedSeconds += deltaSeconds;
        Viewport.Update(deltaSeconds);
        Overlay.Update(this, deltaSeconds);
    }

    public bool TryGetSelectionBounds(out SKRect bounds)
    {
        if (selectedIndices.Count is 0)
        {
            bounds = SKRect.Empty;

            return false;
        }

        IReadOnlyList<InkStroke> strokes = Document.Strokes;
        SKRect union = SKRect.Empty;

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count)
            {
                SKRect strokeBounds = strokes[index].Bounds;
                if (!strokeBounds.IsEmpty)
                {
                    union = union.IsEmpty ? strokeBounds : SKRect.Union(union, strokeBounds);
                }
            }
        }

        if (!union.IsEmpty && IsTransformingSelection)
        {
            union = selectionTransform.MapRect(union);
        }

        bounds = union;

        return !union.IsEmpty;
    }

    public void SelectTool(ToolKind tool)
    {
        if (activeTool == tool)
        {
            return;
        }

        CancelActiveInteractions();
        activeTool = tool;
        hoveredStrokeIndex = -1;
        hoveredHandle = SelectionHandle.None;

        if (tool is not ToolKind.Select)
        {
            selectedIndices.Clear();
        }

        if (hasPointer)
        {
            UpdateHoverState(pointerScreen);
            SyncCursor(pointerScreen);
        }
    }

    public void SelectColor(int colorIndex)
    {
        int clamped = Math.Clamp(colorIndex, 0, ThemeHelper.InkColors.Length - 1);
        brush.ColorIndex = clamped;

        if (activeTool is ToolKind.Select && selectedIndices.Count > 0)
        {
            Document.RecolorStrokes(selectedIndices, ThemeHelper.GetInkColor(clamped));
        }
    }

    public void SelectSizeIndex(int sizeIndex)
    {
        brush.SetSizeIndex(activeTool, sizeIndex);
    }

    public void StepSizeIndex(int delta)
    {
        ToolKind targetTool = StrokeBuilder.IsDrawingTool(activeTool) || activeTool is ToolKind.Eraser ? activeTool : ToolKind.Pen;
        brush.StepSizeIndex(targetTool, delta);
    }

    public void ToggleShapeFilled()
    {
        brush.IsShapeFilled = !brush.IsShapeFilled;
    }

    public void SetEraserMode(EraserMode mode)
    {
        brush.EraserMode = mode;

        if (hasPointer)
        {
            UpdateHoverState(pointerScreen);
        }
    }

    public void ToggleMsaa()
    {
        Document.IsMsaaEnabled = !Document.IsMsaaEnabled;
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
            selectedIndices.Clear();
            hoveredStrokeIndex = -1;
        }
    }

    public void Redo()
    {
        CancelActiveInteractions();

        if (Document.Redo())
        {
            selectedIndices.Clear();
            hoveredStrokeIndex = -1;
        }
    }

    public void ClearCanvas()
    {
        CancelActiveInteractions();

        if (Document.Clear())
        {
            selectedIndices.Clear();
            hoveredStrokeIndex = -1;
        }
    }

    public void ExportPng()
    {
        string fileName = Document.ExportPng(Viewport.Pan, Viewport.Zoom);
        Overlay.ShowToast($"Saved Exports/{fileName}", 2.6);
    }

    public void DuplicateSelection()
    {
        if (selectedIndices.Count is 0)
        {
            return;
        }

        float offset = 24.0f / MathF.Max(0.25f, Viewport.Zoom);
        List<int> duplicated = Document.DuplicateStrokes(selectedIndices, new(offset, offset));

        if (duplicated.Count > 0)
        {
            selectedIndices.Clear();

            foreach (int index in duplicated)
            {
                selectedIndices.Add(index);
            }
        }
    }

    public void DeleteSelection()
    {
        if (selectedIndices.Count is 0)
        {
            return;
        }

        if (Document.DeleteStrokes(selectedIndices))
        {
            selectedIndices.Clear();
            hoveredStrokeIndex = -1;
            hoveredHandle = SelectionHandle.None;
        }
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

    protected override void Destroy()
    {
        if (keyboard is not null)
        {
            keyboard.KeyUp -= OnKeyUp;
            keyboard.KeyDown -= OnKeyDown;
        }

        if (mouse is not null)
        {
            mouse.Scroll -= OnMouseScroll;
            mouse.MouseMove -= OnMouseMove;
            mouse.MouseUp -= OnMouseUp;
            mouse.MouseDown -= OnMouseDown;
        }

        eraserGeometryPaint?.Dispose();
        eraserBuilder?.Dispose();
        Overlay?.Dispose();
        StrokeBuilder?.Dispose();
        Document?.Dispose();
    }

    private void OnMouseDown(IMouse sender, MouseButton button)
    {
        SKPoint screen = new(sender.Position.X, sender.Position.Y);
        pointerScreen = screen;
        hasPointer = true;

        if (button is MouseButton.Left && Overlay.TryPointerDown(this, screen))
        {
            isUiCaptured = true;
            SyncCursor(screen);

            return;
        }

        if (button is MouseButton.Middle || (button is MouseButton.Left && (IsSpaceHeld || activeTool is ToolKind.Hand)))
        {
            isPanning = true;
            panLastScreen = screen;
            hoveredStrokeIndex = -1;
            SyncCursor(screen);

            return;
        }

        if (button is MouseButton.Right)
        {
            if (!Overlay.IsPointOverUI(screen))
            {
                BeginErase(Viewport.ScreenToWorld(screen), isRightButton: true);
            }

            return;
        }

        if (button is not MouseButton.Left)
        {
            return;
        }

        SKPoint world = Viewport.ScreenToWorld(screen);

        if (activeTool is ToolKind.Eraser)
        {
            BeginErase(world, isRightButton: false);

            return;
        }

        if (activeTool is ToolKind.Select)
        {
            BeginSelect(screen, world);
            SyncCursor(screen);

            return;
        }

        if (StrokeBuilder.IsDrawingTool(activeTool))
        {
            SKColor baseColor = ThemeHelper.GetInkColor(brush.ColorIndex);
            SKColor inkColor = brush.ResolveInkColor(activeTool, baseColor);
            float width = brush.GetStrokeWidth(activeTool);

            StrokeBuilder.Begin(activeTool, world, elapsedSeconds, inkColor, width, Viewport.Zoom, brush.IsShapeFilled);
        }
    }

    private void OnMouseMove(IMouse sender, Vector2 position)
    {
        SKPoint screen = new(position.X, position.Y);
        pointerScreen = screen;
        hasPointer = true;

        Overlay.PointerMove(screen);

        if (isUiCaptured)
        {
            SyncCursor(screen);

            return;
        }

        if (isPanning)
        {
            Viewport.PanBy(new(screen.X - panLastScreen.X, screen.Y - panLastScreen.Y));
            panLastScreen = screen;
            SyncCursor(screen);

            return;
        }

        SKPoint world = Viewport.ScreenToWorld(screen);

        if (isErasing)
        {
            eraserBuilder.LineTo(world);
            ApplyEraserStep(world);

            return;
        }

        if (activeHandle is not SelectionHandle.None)
        {
            UpdateSelectionTransform(screen, world);
            SyncCursor(screen);

            return;
        }

        if (isMarqueeSelecting)
        {
            marqueeWorldRect = new(MathF.Min(marqueeStartWorld.X, world.X), MathF.Min(marqueeStartWorld.Y, world.Y), MathF.Max(marqueeStartWorld.X, world.X), MathF.Max(marqueeStartWorld.Y, world.Y));

            return;
        }

        if (StrokeBuilder.IsActive)
        {
            StrokeBuilder.Update(world, elapsedSeconds, Viewport.Zoom, IsShiftHeld);

            return;
        }

        UpdateHoverState(screen);
        SyncCursor(screen);
    }

    private void OnMouseUp(IMouse sender, MouseButton button)
    {
        if (button is MouseButton.Left && isUiCaptured)
        {
            isUiCaptured = false;
            SyncCursor(pointerScreen);

            return;
        }

        if (isPanning && button is MouseButton.Middle or MouseButton.Left)
        {
            isPanning = false;
            SyncCursor(pointerScreen);

            return;
        }

        if (isErasing && ((isRightErasing && button is MouseButton.Right) || (!isRightErasing && button is MouseButton.Left)))
        {
            FinishErase();

            return;
        }

        if (button is not MouseButton.Left)
        {
            return;
        }

        if (activeHandle is not SelectionHandle.None)
        {
            CommitSelectionTransform();
            UpdateHoverState(pointerScreen);
            SyncCursor(pointerScreen);

            return;
        }

        if (isMarqueeSelecting)
        {
            FinishMarqueeSelect();
            UpdateHoverState(pointerScreen);
            SyncCursor(pointerScreen);

            return;
        }

        if (StrokeBuilder.IsActive)
        {
            InkStroke? completed = StrokeBuilder.Complete();
            if (completed is not null)
            {
                Document.AddStroke(completed);
            }
        }
    }

    private void OnMouseScroll(IMouse sender, ScrollWheel wheel)
    {
        SKPoint pivot = hasPointer ? pointerScreen : new(App.LogicalWidth * 0.5f, App.LogicalHeight * 0.5f);

        if (Overlay.IsPointOverStyleBar(pivot) && MathF.Abs(wheel.Y) > 0.001f)
        {
            StepSizeIndex(wheel.Y > 0.0f ? 1 : -1);

            return;
        }

        if (Overlay.IsPointOverUI(pivot))
        {
            return;
        }

        if (IsShiftHeld && MathF.Abs(wheel.Y) > 0.001f)
        {
            Viewport.PanBy(new(wheel.Y * 48.0f, 0.0f));

            return;
        }

        if (MathF.Abs(wheel.X) > 0.001f)
        {
            Viewport.PanBy(new(wheel.X * 42.0f, 0.0f));
        }

        if (MathF.Abs(wheel.Y) > 0.001f)
        {
            Viewport.ZoomAt(pivot, MathF.Pow(1.13f, wheel.Y));
        }
    }

    private void OnKeyDown(IKeyboard sender, Key key, int scanCode)
    {
        pressedKeys.Add(key);

        if (key is Key.Space && hasPointer)
        {
            SyncCursor(pointerScreen);
        }

        if (IsPrimaryModifierHeld)
        {
            HandleModifierShortcut(key);

            return;
        }

        switch (key)
        {
            case Key.V:
                SelectTool(ToolKind.Select);
                break;

            case Key.H:
                SelectTool(ToolKind.Hand);
                break;

            case Key.P:
                SelectTool(ToolKind.Pen);
                break;

            case Key.M:
                SelectTool(ToolKind.Marker);
                break;

            case Key.I:
                SelectTool(ToolKind.Highlighter);
                break;

            case Key.L:
                SelectTool(ToolKind.Line);
                break;

            case Key.A:
                SelectTool(ToolKind.Arrow);
                break;

            case Key.R:
                SelectTool(ToolKind.Rectangle);
                break;

            case Key.O:
                SelectTool(ToolKind.Ellipse);
                break;

            case Key.E:
                SelectTool(ToolKind.Eraser);
                break;

            case Key.B:
                CycleBackground();
                break;

            case Key.LeftBracket:
                StepSizeIndex(-1);
                break;

            case Key.RightBracket:
                StepSizeIndex(1);
                break;

            case Key.Delete:
            case Key.Backspace:
                if (selectedIndices.Count > 0)
                {
                    DeleteSelection();
                }
                else if (IsShiftHeld)
                {
                    ClearCanvas();
                }
                break;

            case Key.Escape:
                CancelActiveInteractions();
                selectedIndices.Clear();
                hoveredHandle = SelectionHandle.None;
                break;
        }
    }

    private void OnKeyUp(IKeyboard sender, Key key, int scanCode)
    {
        pressedKeys.Remove(key);

        if (key is Key.Space && hasPointer)
        {
            SyncCursor(pointerScreen);
        }
    }

    private void HandleModifierShortcut(Key key)
    {
        switch (key)
        {
            case Key.Z:
                if (IsShiftHeld)
                {
                    Redo();
                }
                else
                {
                    Undo();
                }
                break;

            case Key.Y:
                Redo();
                break;

            case Key.S:
                ExportPng();
                break;

            case Key.D:
                DuplicateSelection();
                break;

            case Key.A:
                SelectAll();
                break;

            case Key.Number0:
                ResetViewport();
                break;

            case Key.Equal:
                StepZoom(1.25f);
                break;

            case Key.Minus:
                StepZoom(1.0f / 1.25f);
                break;
        }
    }

    private void SelectAll()
    {
        activeTool = ToolKind.Select;
        selectedIndices.Clear();

        for (int i = 0; i < Document.StrokeCount; i++)
        {
            selectedIndices.Add(i);
        }
    }

    private void BeginSelect(SKPoint screenPoint, SKPoint worldPoint)
    {
        if (!IsShiftHeld && selectedIndices.Count > 0 && TryGetSelectionBounds(out SKRect selectionBounds))
        {
            SelectionHandle handle = HitTestSelectionHandle(screenPoint, selectionBounds);

            if (handle is not SelectionHandle.None)
            {
                activeHandle = handle;
                isPendingMove = handle is SelectionHandle.Move;
                dragStartScreen = screenPoint;
                dragStartWorld = worldPoint;
                transformStartBounds = selectionBounds;
                selectionTransform = SKMatrix.Identity;
                hoveredStrokeIndex = -1;

                return;
            }
        }

        float tolerance = 6.5f / MathF.Max(0.2f, Viewport.Zoom);
        int hitIndex = FindTopmostStrokeAt(worldPoint, tolerance);

        if (hitIndex >= 0)
        {
            if (IsShiftHeld)
            {
                if (!selectedIndices.Add(hitIndex))
                {
                    selectedIndices.Remove(hitIndex);
                }
            }
            else
            {
                if (!selectedIndices.Contains(hitIndex))
                {
                    selectedIndices.Clear();
                    selectedIndices.Add(hitIndex);
                }

                if (TryGetSelectionBounds(out SKRect bounds))
                {
                    activeHandle = SelectionHandle.Move;
                    isPendingMove = true;
                    dragStartScreen = screenPoint;
                    dragStartWorld = worldPoint;
                    transformStartBounds = bounds;
                    selectionTransform = SKMatrix.Identity;
                }
            }

            return;
        }

        if (!IsShiftHeld)
        {
            selectedIndices.Clear();
        }

        isMarqueeSelecting = true;
        marqueeStartWorld = worldPoint;
        marqueeWorldRect = new(worldPoint.X, worldPoint.Y, worldPoint.X, worldPoint.Y);
    }

    private void UpdateSelectionTransform(SKPoint screenPoint, SKPoint worldPoint)
    {
        if (isPendingMove)
        {
            float dxScreen = screenPoint.X - dragStartScreen.X;
            float dyScreen = screenPoint.Y - dragStartScreen.Y;

            if (((dxScreen * dxScreen) + (dyScreen * dyScreen)) < (DragDeadzonePixels * DragDeadzonePixels))
            {
                return;
            }

            isPendingMove = false;
        }

        if (activeHandle is SelectionHandle.Move)
        {
            selectionTransform = SKMatrix.CreateTranslation(worldPoint.X - dragStartWorld.X, worldPoint.Y - dragStartWorld.Y);

            return;
        }

        selectionTransform = ComputeScaleMatrix(activeHandle, transformStartBounds, worldPoint, IsShiftHeld);
    }

    private void CommitSelectionTransform()
    {
        bool shouldCommit = !isPendingMove && !selectionTransform.IsIdentity;
        SKMatrix committedMatrix = selectionTransform;

        activeHandle = SelectionHandle.None;
        isPendingMove = false;
        selectionTransform = SKMatrix.Identity;

        if (shouldCommit)
        {
            Document.TransformStrokes(selectedIndices, committedMatrix);
        }
    }

    private void FinishMarqueeSelect()
    {
        isMarqueeSelecting = false;

        if (marqueeWorldRect.Width < 1.0f && marqueeWorldRect.Height < 1.0f)
        {
            marqueeWorldRect = SKRect.Empty;

            return;
        }

        IReadOnlyList<InkStroke> strokes = Document.Strokes;

        for (int i = 0; i < strokes.Count; i++)
        {
            if (strokes[i].IntersectsRect(marqueeWorldRect))
            {
                selectedIndices.Add(i);
            }
        }

        marqueeWorldRect = SKRect.Empty;
    }

    private void UpdateHoverState(SKPoint screenPoint)
    {
        hoveredHandle = SelectionHandle.None;
        hoveredStrokeIndex = -1;

        if (Overlay.IsPointOverUI(screenPoint))
        {
            return;
        }

        SKPoint worldPoint = Viewport.ScreenToWorld(screenPoint);

        if (activeTool is ToolKind.Select)
        {
            if (selectedIndices.Count > 0 && TryGetSelectionBounds(out SKRect selectionBounds))
            {
                hoveredHandle = HitTestSelectionHandle(screenPoint, selectionBounds);

                if (hoveredHandle is not SelectionHandle.None)
                {
                    return;
                }
            }

            float tolerance = 6.5f / MathF.Max(0.2f, Viewport.Zoom);
            int candidate = FindTopmostStrokeAt(worldPoint, tolerance);

            if (candidate >= 0 && !selectedIndices.Contains(candidate))
            {
                hoveredStrokeIndex = candidate;
            }

            return;
        }

        if (activeTool is ToolKind.Eraser && brush.EraserMode is EraserMode.Stroke)
        {
            hoveredStrokeIndex = FindTopmostStrokeAt(worldPoint, brush.EraserRadius);
        }
    }

    private SelectionHandle HitTestSelectionHandle(SKPoint screenPoint, SKRect selectionWorldBounds)
    {
        SKRect screenRect = SKRect.Inflate(Viewport.WorldToScreen(selectionWorldBounds), SelectionPaddingPixels, SelectionPaddingPixels);
        float radiusSquared = HandleHitRadiusPixels * HandleHitRadiusPixels;

        if (DistanceSquared(screenPoint, new(screenRect.Left, screenRect.Top)) <= radiusSquared)
        {
            return SelectionHandle.TopLeft;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Right, screenRect.Top)) <= radiusSquared)
        {
            return SelectionHandle.TopRight;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Left, screenRect.Bottom)) <= radiusSquared)
        {
            return SelectionHandle.BottomLeft;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Right, screenRect.Bottom)) <= radiusSquared)
        {
            return SelectionHandle.BottomRight;
        }

        if (screenRect.Contains(screenPoint.X, screenPoint.Y))
        {
            return SelectionHandle.Move;
        }

        return SelectionHandle.None;
    }

    private int FindTopmostStrokeAt(SKPoint worldPoint, float tolerance)
    {
        IReadOnlyList<InkStroke> strokes = Document.Strokes;

        for (int i = strokes.Count - 1; i >= 0; i--)
        {
            if (strokes[i].HitTest(worldPoint, tolerance))
            {
                return i;
            }
        }

        return -1;
    }

    private void SyncCursor(SKPoint screenPoint)
    {
        if (mouse is null)
        {
            return;
        }

        StandardCursor desired;

        if (isUiCaptured || Overlay.IsPointOverInteractiveControl(screenPoint) || isPanning || IsSpaceHeld || activeTool is ToolKind.Hand)
        {
            desired = StandardCursor.Hand;
        }
        else if (activeHandle is SelectionHandle.TopLeft or SelectionHandle.BottomRight || hoveredHandle is SelectionHandle.TopLeft or SelectionHandle.BottomRight)
        {
            desired = StandardCursor.NwseResize;
        }
        else if (activeHandle is SelectionHandle.TopRight or SelectionHandle.BottomLeft || hoveredHandle is SelectionHandle.TopRight or SelectionHandle.BottomLeft)
        {
            desired = StandardCursor.NeswResize;
        }
        else if (activeHandle is SelectionHandle.Move || hoveredHandle is SelectionHandle.Move || (activeTool is ToolKind.Select && hoveredStrokeIndex >= 0))
        {
            desired = StandardCursor.ResizeAll;
        }
        else
        {
            desired = StandardCursor.Default;
        }

        if (desired == appliedCursor)
        {
            return;
        }

        try
        {
            mouse.Cursor.StandardCursor = desired;
            appliedCursor = desired;
        }
        catch (PlatformNotSupportedException)
        {
            // Custom standard cursor shapes may not be supported on all windowing backends.
        }
    }

    private void BeginErase(SKPoint worldPoint, bool isRightButton)
    {
        Document.BeginEdit();

        isErasing = true;
        isRightErasing = isRightButton;
        hasErasedAny = false;
        hoveredStrokeIndex = -1;

        eraserBuilder.Reset();
        eraserBuilder.MoveTo(worldPoint);
        eraserBuilder.LineTo(worldPoint);

        ApplyEraserStep(worldPoint);
    }

    private void ApplyEraserStep(SKPoint currentWorld)
    {
        using SKPath centerline = eraserBuilder.Detach();

        if (isErasing)
        {
            eraserBuilder.MoveTo(currentWorld);
        }

        eraserGeometryPaint.StrokeWidth = brush.EraserRadius * 2.0f;

        using SKPath? eraserPath = eraserGeometryPaint.GetFillPath(centerline);

        if (eraserPath is null || eraserPath.IsEmpty)
        {
            return;
        }

        SKRect eraserBounds = eraserPath.Bounds;

        for (int i = Document.StrokeCount - 1; i >= 0; i--)
        {
            InkStroke stroke = Document.Strokes[i];

            if (brush.EraserMode is EraserMode.Stroke)
            {
                if (stroke.IntersectsPath(eraserPath, eraserBounds))
                {
                    Document.RemoveStrokeAt(i);
                    selectedIndices.Clear();
                    hasErasedAny = true;
                }
            }
            else if (stroke.TryErase(eraserPath, eraserBounds, out InkStroke? remaining))
            {
                if (remaining is null)
                {
                    Document.RemoveStrokeAt(i);
                }
                else
                {
                    Document.ReplaceStroke(i, remaining);
                }

                selectedIndices.Clear();
                hasErasedAny = true;
            }
        }
    }

    private void FinishErase()
    {
        isErasing = false;
        isRightErasing = false;
        eraserBuilder.Reset();

        Document.EndEdit(hasErasedAny);
        hasErasedAny = false;
    }

    private void CancelActiveInteractions()
    {
        if (isErasing)
        {
            FinishErase();
        }

        StrokeBuilder.Cancel();
        activeHandle = SelectionHandle.None;
        isPendingMove = false;
        selectionTransform = SKMatrix.Identity;
        isMarqueeSelecting = false;
        marqueeWorldRect = SKRect.Empty;
        isPanning = false;
    }

    private static SKMatrix ComputeScaleMatrix(SelectionHandle handle, SKRect startBounds, SKPoint currentWorld, bool lockAspect)
    {
        float anchorX = handle is SelectionHandle.TopLeft or SelectionHandle.BottomLeft ? startBounds.Right : startBounds.Left;
        float anchorY = handle is SelectionHandle.TopLeft or SelectionHandle.TopRight ? startBounds.Bottom : startBounds.Top;

        float originalWidth = MathF.Max(1.0f, startBounds.Width);
        float originalHeight = MathF.Max(1.0f, startBounds.Height);

        float rawWidth = handle is SelectionHandle.TopLeft or SelectionHandle.BottomLeft ? anchorX - currentWorld.X : currentWorld.X - anchorX;
        float rawHeight = handle is SelectionHandle.TopLeft or SelectionHandle.TopRight ? anchorY - currentWorld.Y : currentWorld.Y - anchorY;

        float minWidth = MathF.Max(4.0f, originalWidth * 0.08f);
        float minHeight = MathF.Max(4.0f, originalHeight * 0.08f);

        float scaleX = MathF.Max(rawWidth, minWidth) / originalWidth;
        float scaleY = MathF.Max(rawHeight, minHeight) / originalHeight;

        if (lockAspect)
        {
            float uniform = MathF.Max(scaleX, scaleY);
            scaleX = uniform;
            scaleY = uniform;
        }

        return SKMatrix.CreateScaleTranslation(scaleX, scaleY, anchorX - (anchorX * scaleX), anchorY - (anchorY * scaleY));
    }

    private static float DistanceSquared(SKPoint first, SKPoint second)
    {
        float dx = first.X - second.X;
        float dy = first.Y - second.Y;

        return (dx * dx) + (dy * dy);
    }
}
