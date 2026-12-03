using Zenith.NET;

namespace InkCanvas.Models;

internal class CanvasHistory : DisposableObject
{
    private const int MaxUndoSteps = 64;

    private readonly LinkedList<Snapshot> undoSnapshots = new();
    private readonly Stack<Snapshot> redoSnapshots = [];

    private Snapshot? pendingSnapshot;

    public bool CanUndo => undoSnapshots.Count > 0;

    public bool CanRedo => redoSnapshots.Count > 0;

    public void BeginTransaction(IReadOnlyList<InkStroke> strokes)
    {
        pendingSnapshot?.Dispose();
        pendingSnapshot = Snapshot.Capture(strokes);
    }

    public void CommitTransaction()
    {
        if (pendingSnapshot is null)
        {
            return;
        }

        PushUndo(pendingSnapshot);
        pendingSnapshot = null;

        ClearRedo();
    }

    public void CancelTransaction()
    {
        pendingSnapshot?.Dispose();
        pendingSnapshot = null;
    }

    public bool TryUndo(CanvasDocument document)
    {
        if (undoSnapshots.Last is null)
        {
            return false;
        }

        Snapshot target = undoSnapshots.Last.Value;
        undoSnapshots.RemoveLast();

        redoSnapshots.Push(Snapshot.Capture(document.Strokes));
        target.Restore(document);
        target.Dispose();

        return true;
    }

    public bool TryRedo(CanvasDocument document)
    {
        if (redoSnapshots.Count is 0)
        {
            return false;
        }

        Snapshot target = redoSnapshots.Pop();

        PushUndo(Snapshot.Capture(document.Strokes));
        target.Restore(document);
        target.Dispose();

        return true;
    }

    public void Clear()
    {
        pendingSnapshot?.Dispose();
        pendingSnapshot = null;

        foreach (Snapshot snapshot in undoSnapshots)
        {
            snapshot.Dispose();
        }
        undoSnapshots.Clear();

        ClearRedo();
    }

    protected override void Destroy()
    {
        Clear();
    }

    private void PushUndo(Snapshot snapshot)
    {
        undoSnapshots.AddLast(snapshot);

        while (undoSnapshots.Count > MaxUndoSteps && undoSnapshots.First is not null)
        {
            Snapshot evicted = undoSnapshots.First.Value;
            undoSnapshots.RemoveFirst();
            evicted.Dispose();
        }
    }

    private void ClearRedo()
    {
        while (redoSnapshots.Count > 0)
        {
            redoSnapshots.Pop().Dispose();
        }
    }

    private class Snapshot(InkStroke[] strokes) : DisposableObject
    {
        public void Restore(CanvasDocument document)
        {
            document.SetStrokes(strokes);
        }

        protected override void Destroy()
        {
            if (strokes is null)
            {
                return;
            }

            foreach (InkStroke stroke in strokes)
            {
                stroke.RemoveReference();
            }
        }

        public static Snapshot Capture(IReadOnlyList<InkStroke> strokes)
        {
            InkStroke[] captured = new InkStroke[strokes.Count];

            for (int i = 0; i < strokes.Count; i++)
            {
                InkStroke stroke = strokes[i];
                stroke.AddReference();
                captured[i] = stroke;
            }

            return new(captured);
        }
    }
}
