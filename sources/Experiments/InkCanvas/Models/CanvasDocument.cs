using InkCanvas.Helpers;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class CanvasDocument : DisposableObject
{
    private readonly List<InkStroke> strokes = [];
    private readonly CanvasHistory history = new();

    private SKPicture? cachedPicture;
    private SKRect cachedBounds;
    private bool isDirty = true;

    public IReadOnlyList<InkStroke> Strokes => strokes;

    public int StrokeCount => strokes.Count;

    public BackgroundStyle Background { get; set; } = BackgroundStyle.DarkGrid;

    public bool IsMsaaEnabled { get; set; } = true;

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
        isDirty = true;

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

        isDirty = true;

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
            isDirty = true;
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

        if (isDirty)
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
        }

        bounds = cachedBounds;

        return !bounds.IsEmpty;
    }

    public void Draw(SKCanvas canvas, SKRect visibleWorldBounds, SKPaint fillPaint)
    {
        if (strokes.Count is 0)
        {
            return;
        }

        if (isDirty)
        {
            RebuildCache(fillPaint);
        }

        if (cachedPicture is null || cachedBounds.IsEmpty || !cachedBounds.IntersectsWith(visibleWorldBounds))
        {
            return;
        }

        canvas.DrawPicture(cachedPicture);
    }

    public string ExportPng(SKPoint pan, float zoom)
    {
        int width = Math.Max(1, (int)App.PhysicalWidth);
        int height = Math.Max(1, (int)App.PhysicalHeight);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        SKCanvas canvas = surface.Canvas;

        using SKPaint fillPaint = new() { IsAntialias = true };
        using SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };

        canvas.Save();
        canvas.Scale(App.DpiScale.X, App.DpiScale.Y);

        BackgroundHelper.Draw(canvas, Background, pan, zoom, App.LogicalWidth, App.LogicalHeight, fillPaint, strokePaint);

        SKRect visibleWorldBounds = new(-pan.X / zoom, -pan.Y / zoom, (App.LogicalWidth - pan.X) / zoom, (App.LogicalHeight - pan.Y) / zoom);

        canvas.Save();
        canvas.Translate(pan.X, pan.Y);
        canvas.Scale(zoom, zoom);
        Draw(canvas, visibleWorldBounds, fillPaint);
        canvas.Restore();
        canvas.Restore();

        string exportDirectory = Path.Combine(AppContext.BaseDirectory, "Exports");
        Directory.CreateDirectory(exportDirectory);

        string fileName = $"InkCanvas-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
        string fullPath = Path.Combine(exportDirectory, fileName);

        using SKImage image = surface.Snapshot();
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream stream = File.Create(fullPath);

        data.SaveTo(stream);

        return fileName;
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

        isDirty = true;
    }

    protected override void Destroy()
    {
        cachedPicture?.Dispose();
        cachedPicture = null;

        if (strokes is not null)
        {
            foreach (InkStroke stroke in strokes)
            {
                stroke.RemoveReference();
            }
            strokes.Clear();
        }

        history?.Dispose();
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
        isDirty = true;
    }

    private void RemoveStrokeAt(int index)
    {
        InkStroke removed = strokes[index];

        strokes.RemoveAt(index);

        removed.RemoveReference();
        isDirty = true;
    }

    private void RebuildCache(SKPaint fillPaint)
    {
        cachedPicture?.Dispose();
        cachedPicture = null;

        SKRect union = SKRect.Empty;

        foreach (InkStroke stroke in strokes)
        {
            if (!stroke.Bounds.IsEmpty)
            {
                union = union.IsEmpty ? stroke.Bounds : SKRect.Union(union, stroke.Bounds);
            }
        }

        cachedBounds = union;

        if (union.IsEmpty)
        {
            isDirty = false;

            return;
        }

        using SKPictureRecorder recorder = new();
        SKCanvas recordedCanvas = recorder.BeginRecording(SKRect.Inflate(union, 4.0f, 4.0f));

        foreach (InkStroke stroke in strokes)
        {
            stroke.Draw(recordedCanvas, fillPaint);
        }

        cachedPicture = recorder.EndRecording();
        isDirty = false;
    }
}
