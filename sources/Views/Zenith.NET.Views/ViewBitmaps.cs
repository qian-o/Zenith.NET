namespace Zenith.NET.Views;

public class ViewBitmaps<T>(Func<ViewPresentArgs, T> factory) where T : class, IDisposable
{
    private readonly Lock @lock = new();
    private readonly List<T> retired = [];

    private Entry? front;
    private Entry? ready;
    private Entry? spare;
    private Entry? back;

    public T GetForWrite(ViewPresentArgs args)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (back is null)
        {
            back = spare;
            spare = null;
        }

        if (back?.Matches(args) == false)
        {
            retired.Add(back.Value);
            back = null;
        }

        back ??= new(factory(args), args);

        return back.Value;
    }

    public T? GetForDisplay()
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
                    spare?.Value.Dispose();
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

    public void Publish()
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (back is null)
        {
            return;
        }

        if (ready is not null)
        {
            if (spare is not null)
            {
                retired.Add(spare.Value);
            }

            spare = ready;
        }

        ready = back;
        back = null;
    }

    public void Release()
    {
        using Lock.Scope _ = @lock.EnterScope();

        spare?.Value.Dispose();
        spare = null;

        ready?.Value.Dispose();
        ready = null;

        front?.Value.Dispose();
        front = null;

        foreach (T item in retired)
        {
            item.Dispose();
        }
        retired.Clear();
    }

    private class Entry(T value, ViewPresentArgs args)
    {
        public T Value { get; } = value;

        public uint Width { get; } = args.Width;

        public uint Height { get; } = args.Height;

        public bool Rgba { get; } = args.Rgba;

        public bool Matches(ViewPresentArgs args)
        {
            return Width == args.Width && Height == args.Height && Rgba == args.Rgba;
        }

        public bool Matches(Entry other)
        {
            return Width == other.Width && Height == other.Height && Rgba == other.Rgba;
        }
    }
}
