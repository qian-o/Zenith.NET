namespace Zenith.NET;

public abstract class QueueFence(GraphicsContext context) : GraphicsResource(context)
{
    private ulong currentValue;

    internal ulong CompletedValue => GetCompletedValue();

    internal bool IsCompleted(ulong value)
    {
        return CompletedValue >= value;
    }

    protected internal ulong NextValue()
    {
        return ++currentValue;
    }

    protected internal void Wait(ulong value)
    {
        if (!IsCompleted(value))
        {
            WaitImpl(value);
        }
    }

    protected abstract ulong GetCompletedValue();

    protected abstract void WaitImpl(ulong value);
}
