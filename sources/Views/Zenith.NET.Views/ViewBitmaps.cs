using System.Diagnostics.CodeAnalysis;

namespace Zenith.NET.Views;

public class ViewBitmaps<T>(Func<ViewPresentArgs, T> factory) where T : class, IDisposable
{
    private readonly Lock @lock = new();
    private readonly List<T> retired = [];

    private Entry? back;
    private Entry? ready;
    private Entry? spare;
    private Entry? front;
    private bool writing;

    public T BeginWrite(ViewPresentArgs args)
    {
        if (TryBeginWrite(args, out T? value))
        {
            return value;
        }

        Entry created = new(factory(args), args);

        using Lock.Scope _ = @lock.EnterScope();

        back = created;
        writing = true;

        return created.Value;
    }

    public void EndWrite()
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (!writing || back is null)
        {
            return;
        }

        (ready, back) = (back, ready);

        if (back is null)
        {
            back = spare;
            spare = null;
        }

        writing = false;
    }

    public T? Read()
    {
        using Lock.Scope _ = @lock.EnterScope();

        foreach (T item in retired)
        {
            item.Dispose();
        }
        retired.Clear();

        if (ready is not null)
        {
            if (front is not null)
            {
                if (front.Matches(ready))
                {
                    spare = front;
                }
                else
                {
                    front.Value.Dispose();
                }
            }

            front = ready;
            ready = null;
        }

        return front?.Value;
    }

    public void Release()
    {
        using Lock.Scope _ = @lock.EnterScope();

        front?.Value.Dispose();
        front = null;

        spare?.Value.Dispose();
        spare = null;

        ready?.Value.Dispose();
        ready = null;

        if (!writing)
        {
            back?.Value.Dispose();
            back = null;
        }

        foreach (T item in retired)
        {
            item.Dispose();
        }
        retired.Clear();
    }

    private bool TryBeginWrite(ViewPresentArgs args, [NotNullWhen(true)] out T? value)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (back?.Matches(args) is false)
        {
            retired.Add(back.Value);
            back = null;
        }

        if (back is null && spare is not null)
        {
            if (spare.Matches(args))
            {
                back = spare;
            }
            else
            {
                retired.Add(spare.Value);
            }

            spare = null;
        }

        if (back is not null)
        {
            writing = true;
            value = back.Value;

            return true;
        }

        value = null;

        return false;
    }

    private class Entry(T value, ViewPresentArgs args)
    {
        public readonly T Value = value;

        public readonly uint Width = args.Width;

        public readonly uint Height = args.Height;

        public readonly bool UseRgba = args.UseRgba;

        public bool Matches(ViewPresentArgs args)
        {
            return Width == args.Width && Height == args.Height && UseRgba == args.UseRgba;
        }

        public bool Matches(Entry other)
        {
            return Width == other.Width && Height == other.Height && UseRgba == other.UseRgba;
        }
    }
}
