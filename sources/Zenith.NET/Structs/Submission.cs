namespace Zenith.NET;

public readonly struct Submission
{
    public readonly CommandQueue Queue;

    public readonly ulong Value;

    internal Submission(CommandQueue queue, ulong value)
    {
        Queue = queue;
        Value = value;
    }

    public bool IsCompleted => Queue?.IsCompleted(Value) ?? true;

    public void Wait()
    {
        Queue?.Wait(Value);
    }
}
