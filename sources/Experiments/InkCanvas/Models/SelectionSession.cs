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
                SKRect strokeBounds = strokes[index].Bounds;
                if (!strokeBounds.IsEmpty)
                {
                    union = union.IsEmpty ? strokeBounds : SKRect.Union(union, strokeBounds);
                }
            }
        }

        if (!union.IsEmpty && IsTransforming)
        {
            union = selectionTransform.MapRect(union);
        }

        bounds = union;

        return !union.IsEmpty;
    }

    public void UpdateHover(CanvasDocument document,
                            CanvasViewport viewport,
                            SKPoint screenPoint,
                            ToolKind activeTool,
                            EraserMode eraserMode,
                            float eraserRadius)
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
            hoveredStrokeIndex = document.FindTopmostStrokeAt(worldPoint, eraserRadius);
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

        selectionTransform = ComputeScaleMatrix(activeHandle, transformStartBounds, worldPoint, lockAspect);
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
