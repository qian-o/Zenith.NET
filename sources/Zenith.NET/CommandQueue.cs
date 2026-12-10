namespace Zenith.NET;

public abstract class CommandQueue(GraphicsContext context, CommandQueueType type) : GraphicsResource(context)
{
    private readonly Lock @lock = new();
    private readonly Queue<CommandBuffer> idle = [];
    private readonly Queue<Entry> pending = [];

    public CommandQueueType Type { get; } = type;

    public CommandBuffer CommandBuffer()
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        CommandBuffer commandBuffer = idle.Count is 0 ? CreateCommandBuffer() : idle.Dequeue();

        commandBuffer.Begin();

        return commandBuffer;
    }

    public void WaitIdle()
    {
        using Lock.Scope _ = @lock.EnterScope();

        WaitIdleImpl();

        Poll();
    }

    public double GetElapsedNanoseconds(ulong startTimestamp, ulong endTimestamp)
    {
        double timestampPeriod = GetTimestampPeriod(out uint validBits);

        ulong elapsedTicks = unchecked(endTimestamp - startTimestamp);

        if (validBits < 64)
        {
            elapsedTicks &= (1UL << (int)validBits) - 1;
        }

        return elapsedTicks * timestampPeriod;
    }

    internal Submission Submit(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer)
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        commandBuffer.End();

        ulong value = SubmitImpl(waits, commandBuffer);

        pending.Enqueue(new(commandBuffer, value));

        return new(this, value);
    }

    internal bool IsCompleted(ulong value)
    {
        return GetCompletedValue() >= value;
    }

    internal void Wait(ulong value)
    {
        if (!IsCompleted(value))
        {
            WaitImpl(value);
        }

        Poll();
    }

    internal void Poll()
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (pending.Count is 0)
        {
            return;
        }

        ulong completedValue = GetCompletedValue();

        while (pending.TryPeek(out Entry entry) && entry.Value <= completedValue)
        {
            pending.Dequeue();

            entry.CommandBuffer.Reset();

            idle.Enqueue(entry.CommandBuffer);
        }
    }

    protected override void Destroy()
    {
        while (idle.TryDequeue(out CommandBuffer? commandBuffer))
        {
            commandBuffer.Dispose();
        }

        while (pending.TryDequeue(out Entry entry))
        {
            entry.CommandBuffer.Dispose();
        }
    }

    protected abstract CommandBuffer CreateCommandBuffer();

    protected abstract void WaitIdleImpl();

    protected abstract double GetTimestampPeriod(out uint validBits);

    protected abstract ulong SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer);

    protected abstract ulong GetCompletedValue();

    protected abstract void WaitImpl(ulong value);

    private readonly struct Entry(CommandBuffer commandBuffer, ulong value)
    {
        public readonly CommandBuffer CommandBuffer = commandBuffer;

        public readonly ulong Value = value;
    }
}
