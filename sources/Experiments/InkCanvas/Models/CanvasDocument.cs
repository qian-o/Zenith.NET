using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class CanvasDocument : DisposableObject
{
    private readonly List<InkStroke> strokes = [];
    private readonly CanvasHistory history = new();

    private SKRect cachedBounds;
    private bool isBoundsDirty = true;

    public IReadOnlyList<InkStroke> Strokes => strokes;

    public int StrokeCount => strokes.Count;

    public uint Version { get; private set; }

    public BackgroundStyle Background { get; set; } = BackgroundStyle.DarkGrid;

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    public void BeginEdit()
    {
        history.BeginTransaction(strokes);
    }

    public void EndEdit(bool changed)
    {
        if (changed)
        {
            history.CommitTransaction();
        }
        else
        {
            history.CancelTransaction();
        }
    }

    public void AddStroke(InkStroke stroke)
    {
        BeginEdit();

        strokes.Add(stroke);
        MarkModified();

        EndEdit(changed: true);
    }

    public bool Erase(SKPath eraserPath, EraserMode mode)
    {
        SKRect eraserBounds = eraserPath.Bounds;
        bool changed = false;

        for (int i = strokes.Count - 1; i >= 0; i--)
        {
            InkStroke stroke = strokes[i];

            if (mode is EraserMode.Stroke)
            {
                if (stroke.IntersectsPath(eraserPath, eraserBounds))
                {
                    RemoveStrokeAt(i);
                    changed = true;
                }
            }
            else if (stroke.TryErase(eraserPath, eraserBounds, out InkStroke? remaining))
            {
                if (remaining is null)
                {
                    RemoveStrokeAt(i);
                }
                else
                {
                    ReplaceStroke(i, remaining);
                }

                changed = true;
            }
        }

        return changed;
    }

    public bool Clear()
    {
        if (strokes.Count is 0)
        {
            return false;
        }

        BeginEdit();

        foreach (InkStroke stroke in strokes)
        {
            stroke.RemoveReference();
        }
        strokes.Clear();

        MarkModified();

        EndEdit(changed: true);

        return true;
    }

    public bool DeleteStrokes(IReadOnlySet<int> selectedIndices)
    {
        if (selectedIndices.Count is 0)
        {
            return false;
        }

        BeginEdit();

        for (int i = strokes.Count - 1; i >= 0; i--)
        {
            if (selectedIndices.Contains(i))
            {
                RemoveStrokeAt(i);
            }
        }

        EndEdit(changed: true);

        return true;
    }

    public bool TransformStrokes(IReadOnlySet<int> selectedIndices, SKMatrix matrix)
    {
        if (selectedIndices.Count is 0 || matrix.IsIdentity)
        {
            return false;
        }

        BeginEdit();

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count)
            {
                ReplaceStroke(index, strokes[index].CreateTransformed(matrix));
            }
        }

        EndEdit(changed: true);

        return true;
    }

    public bool RecolorStrokes(IReadOnlySet<int> selectedIndices, SKColor color)
    {
        if (selectedIndices.Count is 0)
        {
            return false;
        }

        BeginEdit();

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count)
            {
                ReplaceStroke(index, strokes[index].CreateRecolored(color));
            }
        }

        EndEdit(changed: true);

        return true;
    }

    public bool ResizeStrokes(IReadOnlySet<int> selectedIndices, int sizeIndex)
    {
        if (selectedIndices.Count is 0)
        {
            return false;
        }

        bool anyResizable = false;
        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanResize && strokes[index].SizeIndex != sizeIndex)
            {
                anyResizable = true;

                break;
            }
        }

        if (!anyResizable)
        {
            return false;
        }

        BeginEdit();

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CreateResized(sizeIndex) is InkStroke resized)
            {
                ReplaceStroke(index, resized);
            }
        }

        EndEdit(changed: true);

        return true;
    }

    public bool SetStrokesFilled(IReadOnlySet<int> selectedIndices, bool isFilled)
    {
        if (selectedIndices.Count is 0)
        {
            return false;
        }

        bool anyChange = false;
        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CanFill && strokes[index].IsFilled != isFilled)
            {
                anyChange = true;

                break;
            }
        }

        if (!anyChange)
        {
            return false;
        }

        BeginEdit();

        foreach (int index in selectedIndices)
        {
            if (index >= 0 && index < strokes.Count && strokes[index].CreateFillUpdated(isFilled) is InkStroke updated)
            {
                ReplaceStroke(index, updated);
            }
        }

        EndEdit(changed: true);

        return true;
    }

    public List<int> DuplicateStrokes(IReadOnlySet<int> selectedIndices, SKPoint offset)
    {
        List<int> duplicatedIndices = [];

        if (selectedIndices.Count is 0)
        {
            return duplicatedIndices;
        }

        BeginEdit();

        int originalCount = strokes.Count;
        for (int i = 0; i < originalCount; i++)
        {
            if (selectedIndices.Contains(i))
            {
                InkStroke copy = strokes[i].CreateTranslated(offset);
                strokes.Add(copy);
                duplicatedIndices.Add(strokes.Count - 1);
            }
        }

        if (duplicatedIndices.Count > 0)
        {
            MarkModified();
        }

        EndEdit(changed: duplicatedIndices.Count > 0);

        return duplicatedIndices;
    }

    public bool Undo()
    {
        return history.TryUndo(this);
    }

    public bool Redo()
    {
        return history.TryRedo(this);
    }

    public bool TryGetBounds(out SKRect bounds)
    {
        if (strokes.Count is 0)
        {
            bounds = SKRect.Empty;

            return false;
        }

        if (isBoundsDirty)
        {
            SKRect union = SKRect.Empty;

            foreach (InkStroke stroke in strokes)
            {
                if (!stroke.Bounds.IsEmpty)
                {
                    union = union.IsEmpty ? stroke.Bounds : SKRect.Union(union, stroke.Bounds);
                }
            }

            cachedBounds = union;
            isBoundsDirty = false;
        }

        bounds = cachedBounds;

        return !bounds.IsEmpty;
    }

    public int FindTopmostStrokeAt(SKPoint worldPoint, float tolerance)
    {
        for (int i = strokes.Count - 1; i >= 0; i--)
        {
            if (strokes[i].HitTest(worldPoint, tolerance))
            {
                return i;
            }
        }

        return -1;
    }

    internal void SetStrokes(ReadOnlySpan<InkStroke> sourceStrokes)
    {
        for (int i = 0; i < sourceStrokes.Length; i++)
        {
            sourceStrokes[i].AddReference();
        }

        foreach (InkStroke existing in strokes)
        {
            existing.RemoveReference();
        }
        strokes.Clear();

        for (int i = 0; i < sourceStrokes.Length; i++)
        {
            strokes.Add(sourceStrokes[i]);
        }

        MarkModified();
    }

    protected override void Destroy()
    {
        history?.Dispose();

        if (strokes is not null)
        {
            foreach (InkStroke stroke in strokes)
            {
                stroke.RemoveReference();
            }
            strokes.Clear();
        }
    }

    private void ReplaceStroke(int index, InkStroke stroke)
    {
        InkStroke previous = strokes[index];
        if (ReferenceEquals(previous, stroke))
        {
            return;
        }

        strokes[index] = stroke;
        previous.RemoveReference();
        MarkModified();
    }

    private void RemoveStrokeAt(int index)
    {
        InkStroke removed = strokes[index];

        strokes.RemoveAt(index);
        removed.RemoveReference();
        MarkModified();
    }

    private void MarkModified()
    {
        Version++;
        isBoundsDirty = true;
    }
}
