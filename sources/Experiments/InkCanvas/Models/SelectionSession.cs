using SkiaSharp;

namespace InkCanvas.Models;

internal class SelectionSession
{
    public const float SelectionPaddingPixels = 6.0f;

    private const float DragDeadzonePixels = 3.5f;
    private const float HandleHitRadiusPixels = 9.5f;

    private readonly HashSet<int> selectedIndices = [];

    private SelectionHandle activeHandle;
    private SelectionHandle hoveredHandle;
    private int hoveredStrokeIndex = -1;
    private bool isPendingMove;
    private SKPoint dragStartScreen;
    private SKPoint dragStartWorld;
    private SKRect transformStartBounds;
    private SKRect transformStartCoreBounds;
    private SKMatrix selectionTransform = SKMatrix.Identity;
    private bool isMarqueeSelecting;
    private SKPoint marqueeStartWorld;
    private SKRect marqueeWorldRect;

    public IReadOnlySet<int> SelectedIndices => selectedIndices;

    public bool HasSelection => selectedIndices.Count > 0;

    public bool IsTransforming => activeHandle is not SelectionHandle.None && !isPendingMove;

    public SKMatrix TransformMatrix => IsTransforming ? selectionTransform : SKMatrix.Identity;

    public SelectionHandle ActiveHandle => activeHandle;

    public SelectionHandle HoveredHandle => hoveredHandle;

    public int HoveredStrokeIndex => hoveredStrokeIndex;

    public bool IsMarqueeActive => isMarqueeSelecting;

    public SKRect MarqueeWorldRect => marqueeWorldRect;

    public void Clear()
    {
        selectedIndices.Clear();
        ClearHover();
    }

    public void ClearHover()
    {
        hoveredStrokeIndex = -1;
        hoveredHandle = SelectionHandle.None;
    }

    public void SelectAll(int strokeCount)
    {
        selectedIndices.Clear();

        for (int i = 0; i < strokeCount; i++)
        {
            selectedIndices.Add(i);
        }
    }

    public void SetSelected(IReadOnlyList<int> indices)
    {
        selectedIndices.Clear();

        for (int i = 0; i < indices.Count; i++)
        {
            selectedIndices.Add(indices[i]);
        }
    }

    public bool TryGetBounds(IReadOnlyList<InkStroke> strokes, out SKRect bounds)
    {
        if (selectedIndices.Count is 0)
        {
            bounds = SKRect.Empty;

            return false;
        }

        SKRect union = SKRect.Empty;

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count)
            {
                SKRect strokeBounds = IsTransforming ? strokes[index].GetTransformedBounds(selectionTransform) : strokes[index].Bounds;
                if (!strokeBounds.IsEmpty)
                {
                    union = union.IsEmpty ? strokeBounds : SKRect.Union(union, strokeBounds);
                }
            }
        }

        bounds = union;

        return !union.IsEmpty;
    }

    public bool HasFillableSelection(IReadOnlyList<InkStroke> strokes)
    {
        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanFill)
            {
                return true;
            }
        }

        return false;
    }

    public bool AreAllFillableFilled(IReadOnlyList<InkStroke> strokes)
    {
        bool foundFillable = false;

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanFill)
            {
                foundFillable = true;

                if (!strokes[index].IsFilled)
                {
                    return false;
                }
            }
        }

        return foundFillable;
    }

    public bool HasResizableSelection(IReadOnlyList<InkStroke> strokes)
    {
        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanResize)
            {
                return true;
            }
        }

        return false;
    }

    public int GetUniformSizeIndex(IReadOnlyList<InkStroke> strokes)
    {
        int uniform = -1;

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanResize)
            {
                int sizeIndex = strokes[index].SizeIndex;

                if (uniform < 0)
                {
                    uniform = sizeIndex;
                }
                else if (uniform != sizeIndex)
                {
                    return -1;
                }
            }
        }

        return uniform;
    }

    public int GetUniformColorIndex(IReadOnlyList<InkStroke> strokes, ReadOnlySpan<SKColor> palette)
    {
        int uniform = -1;

        foreach (int index in selectedIndices)
        {
            if (index < 0 || index >= strokes.Count)
            {
                continue;
            }

            SKColor opaqueColor = strokes[index].Color.WithAlpha(255);
            int matched = -1;

            for (int i = 0; i < palette.Length; i++)
            {
                if (palette[i] == opaqueColor)
                {
                    matched = i;

                    break;
                }
            }

            if (matched < 0)
            {
                return -1;
            }

            if (uniform < 0)
            {
                uniform = matched;
            }
            else if (uniform != matched)
            {
                return -1;
            }
        }

        return uniform;
    }

    public void UpdateHover(CanvasDocument document, CanvasViewport viewport, SKPoint screenPoint, ToolKind activeTool, EraserMode eraserMode)
    {
        ClearHover();

        SKPoint worldPoint = viewport.ScreenToWorld(screenPoint);

        if (activeTool is ToolKind.Select)
        {
            if (selectedIndices.Count > 0 && TryGetBounds(document.Strokes, out SKRect selectionBounds))
            {
                hoveredHandle = HitTestHandle(viewport, screenPoint, selectionBounds);
                if (hoveredHandle is not SelectionHandle.None)
                {
                    return;
                }
            }

            float tolerance = 6.5f / MathF.Max(0.2f, viewport.Zoom);
            int candidate = document.FindTopmostStrokeAt(worldPoint, tolerance);
            if (candidate >= 0 && !selectedIndices.Contains(candidate))
            {
                hoveredStrokeIndex = candidate;
            }

            return;
        }

        if (activeTool is ToolKind.Eraser && eraserMode is EraserMode.Stroke)
        {
            float hitRadius = BrushSettings.StrokeEraserScreenRadius / MathF.Max(0.2f, viewport.Zoom);
            hoveredStrokeIndex = document.FindTopmostStrokeAt(worldPoint, hitRadius);
        }
    }

    public void BeginPointer(CanvasDocument document, CanvasViewport viewport, SKPoint screenPoint, SKPoint worldPoint, bool isAdditive)
    {
        if (!isAdditive && selectedIndices.Count > 0 && TryGetBounds(document.Strokes, out SKRect selectionBounds))
        {
            SelectionHandle handle = HitTestHandle(viewport, screenPoint, selectionBounds);
            if (handle is not SelectionHandle.None)
            {
                activeHandle = handle;
                isPendingMove = handle is SelectionHandle.Move;
                dragStartScreen = screenPoint;
                dragStartWorld = worldPoint;
                transformStartBounds = selectionBounds;
                transformStartCoreBounds = TryGetCoreBounds(document.Strokes, out SKRect coreBounds) ? coreBounds : selectionBounds;
                selectionTransform = SKMatrix.Identity;
                hoveredStrokeIndex = -1;

                return;
            }
        }

        float tolerance = 6.5f / MathF.Max(0.2f, viewport.Zoom);
        int hitIndex = document.FindTopmostStrokeAt(worldPoint, tolerance);
        if (hitIndex >= 0)
        {
            if (isAdditive)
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

                if (TryGetBounds(document.Strokes, out SKRect bounds))
                {
                    activeHandle = SelectionHandle.Move;
                    isPendingMove = true;
                    dragStartScreen = screenPoint;
                    dragStartWorld = worldPoint;
                    transformStartBounds = bounds;
                    transformStartCoreBounds = TryGetCoreBounds(document.Strokes, out SKRect coreBounds) ? coreBounds : bounds;
                    selectionTransform = SKMatrix.Identity;
                }
            }

            return;
        }

        if (!isAdditive)
        {
            selectedIndices.Clear();
        }

        isMarqueeSelecting = true;
        marqueeStartWorld = worldPoint;
        marqueeWorldRect = new(worldPoint.X, worldPoint.Y, worldPoint.X, worldPoint.Y);
    }

    public void UpdatePointer(SKPoint screenPoint, SKPoint worldPoint, bool lockAspect)
    {
        if (activeHandle is not SelectionHandle.None)
        {
            UpdateTransform(screenPoint, worldPoint, lockAspect);

            return;
        }

        if (isMarqueeSelecting)
        {
            marqueeWorldRect = new(MathF.Min(marqueeStartWorld.X, worldPoint.X), MathF.Min(marqueeStartWorld.Y, worldPoint.Y), MathF.Max(marqueeStartWorld.X, worldPoint.X), MathF.Max(marqueeStartWorld.Y, worldPoint.Y));
        }
    }

    public void EndPointer(CanvasDocument document)
    {
        if (activeHandle is not SelectionHandle.None)
        {
            CommitTransform(document);

            return;
        }

        if (isMarqueeSelecting)
        {
            FinishMarquee(document);
        }
    }

    public void Cancel()
    {
        activeHandle = SelectionHandle.None;
        isPendingMove = false;
        selectionTransform = SKMatrix.Identity;
        isMarqueeSelecting = false;
        marqueeWorldRect = SKRect.Empty;
    }

    private void UpdateTransform(SKPoint screenPoint, SKPoint worldPoint, bool lockAspect)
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

        selectionTransform = ComputeScaleMatrix(activeHandle, transformStartBounds, transformStartCoreBounds, worldPoint, lockAspect);
    }

    private bool TryGetCoreBounds(IReadOnlyList<InkStroke> strokes, out SKRect bounds)
    {
        bool hasBounds = false;
        SKRect union = SKRect.Empty;

        foreach (int index in selectedIndices)
        {
            if (index < 0 || index >= strokes.Count || strokes[index].IsEmpty)
            {
                continue;
            }

            SKRect core = strokes[index].CoreBounds;

            if (!hasBounds)
            {
                union = core;
                hasBounds = true;
            }
            else
            {
                union = new(MathF.Min(union.Left, core.Left), MathF.Min(union.Top, core.Top), MathF.Max(union.Right, core.Right), MathF.Max(union.Bottom, core.Bottom));
            }
        }

        bounds = union;

        return hasBounds;
    }

    private void CommitTransform(CanvasDocument document)
    {
        bool shouldCommit = !isPendingMove && !selectionTransform.IsIdentity;
        SKMatrix committedMatrix = selectionTransform;

        activeHandle = SelectionHandle.None;
        isPendingMove = false;
        selectionTransform = SKMatrix.Identity;

        if (shouldCommit)
        {
            document.TransformStrokes(selectedIndices, committedMatrix);
        }
    }

    private void FinishMarquee(CanvasDocument document)
    {
        isMarqueeSelecting = false;

        if (marqueeWorldRect.Width < 1.0f && marqueeWorldRect.Height < 1.0f)
        {
            marqueeWorldRect = SKRect.Empty;

            return;
        }

        IReadOnlyList<InkStroke> strokes = document.Strokes;
        for (int i = 0; i < strokes.Count; i++)
        {
            if (strokes[i].IntersectsRect(marqueeWorldRect))
            {
                selectedIndices.Add(i);
            }
        }

        marqueeWorldRect = SKRect.Empty;
    }

    private static SelectionHandle HitTestHandle(CanvasViewport viewport, SKPoint screenPoint, SKRect selectionWorldBounds)
    {
        SKRect screenRect = SKRect.Inflate(viewport.WorldToScreen(selectionWorldBounds), SelectionPaddingPixels, SelectionPaddingPixels);
        const float RadiusSquared = HandleHitRadiusPixels * HandleHitRadiusPixels;
        if (DistanceSquared(screenPoint, new(screenRect.Left, screenRect.Top)) <= RadiusSquared)
        {
            return SelectionHandle.TopLeft;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Right, screenRect.Top)) <= RadiusSquared)
        {
            return SelectionHandle.TopRight;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Left, screenRect.Bottom)) <= RadiusSquared)
        {
            return SelectionHandle.BottomLeft;
        }

        if (DistanceSquared(screenPoint, new(screenRect.Right, screenRect.Bottom)) <= RadiusSquared)
        {
            return SelectionHandle.BottomRight;
        }

        if (screenRect.Contains(screenPoint.X, screenPoint.Y))
        {
            return SelectionHandle.Move;
        }

        return SelectionHandle.None;
    }

    private static SKMatrix ComputeScaleMatrix(SelectionHandle handle, SKRect startOuterBounds, SKRect startCoreBounds, SKPoint currentWorld, bool lockAspect)
    {
        bool dragLeft = handle is SelectionHandle.TopLeft or SelectionHandle.BottomLeft;
        bool dragTop = handle is SelectionHandle.TopLeft or SelectionHandle.TopRight;

        float anchorOuterX = dragLeft ? startOuterBounds.Right : startOuterBounds.Left;
        float anchorOuterY = dragTop ? startOuterBounds.Bottom : startOuterBounds.Top;
        float anchorCoreX = dragLeft ? startCoreBounds.Right : startCoreBounds.Left;
        float anchorCoreY = dragTop ? startCoreBounds.Bottom : startCoreBounds.Top;

        float marginX = MathF.Max(0.0f, startOuterBounds.Width - startCoreBounds.Width);
        float marginY = MathF.Max(0.0f, startOuterBounds.Height - startCoreBounds.Height);

        bool canScaleX = startCoreBounds.Width >= 0.5f;
        bool canScaleY = startCoreBounds.Height >= 0.5f;

        float scaleX = 1.0f;
        if (canScaleX)
        {
            float rawOuterWidth = dragLeft ? anchorOuterX - currentWorld.X : currentWorld.X - anchorOuterX;
            float minCoreWidth = MathF.Max(2.0f, startCoreBounds.Width * 0.08f);
            float targetCoreWidth = MathF.Max(rawOuterWidth - marginX, minCoreWidth);
            scaleX = targetCoreWidth / startCoreBounds.Width;
        }

        float scaleY = 1.0f;
        if (canScaleY)
        {
            float rawOuterHeight = dragTop ? anchorOuterY - currentWorld.Y : currentWorld.Y - anchorOuterY;
            float minCoreHeight = MathF.Max(2.0f, startCoreBounds.Height * 0.08f);
            float targetCoreHeight = MathF.Max(rawOuterHeight - marginY, minCoreHeight);
            scaleY = targetCoreHeight / startCoreBounds.Height;
        }

        if (lockAspect && canScaleX && canScaleY)
        {
            float uniform = MathF.Max(scaleX, scaleY);
            scaleX = uniform;
            scaleY = uniform;
        }

        float translateX = canScaleX ? anchorCoreX - (anchorCoreX * scaleX) : 0.0f;
        float translateY = canScaleY ? anchorCoreY - (anchorCoreY * scaleY) : 0.0f;

        return SKMatrix.CreateScaleTranslation(scaleX, scaleY, translateX, translateY);
    }

    private static float DistanceSquared(SKPoint first, SKPoint second)
    {
        float dx = first.X - second.X;
        float dy = first.Y - second.Y;

        return (dx * dx) + (dy * dy);
    }
}
