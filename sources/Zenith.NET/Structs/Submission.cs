namespace Zenith.NET;

public readonly struct Submission(CommandQueue queue, ulong value)
{
    public readonly CommandQueue Queue = queue;

    public readonly ulong Value = value;

    public bool IsCompleted => Queue.IsCompleted(Value);

    public void Wait()
    {
        Queue.Wait(Value);
    }
}
