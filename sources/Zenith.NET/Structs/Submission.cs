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

    public bool IsCompleted => Queue.Fence.IsCompleted(Value);

    public void Wait()
    {
        Queue.Fence.Wait(Value);
        Queue.Poll();
    }
}
