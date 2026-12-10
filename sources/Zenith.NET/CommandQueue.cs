namespace Zenith.NET;

public abstract class CommandQueue(GraphicsContext context, CommandQueueType type) : GraphicsResource(context)
{
    private readonly Lock @lock = new();
    private readonly Queue<CommandBuffer> idle = [];
    private readonly Queue<Entry> pending = [];

    private ulong nextValue;

    public CommandQueueType Type { get; } = type;

    public CommandBuffer CommandBuffer()
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        CommandBuffer commandBuffer = idle.Count is 0 ? CreateCommandBuffer() : idle.Dequeue();

        commandBuffer.Begin();

        return commandBuffer;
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

    public void WaitIdle()
    {
        Wait(Signal());
    }

    internal Submission Submit(CommandBuffer commandBuffer, ReadOnlySpan<Submission> waits)
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        commandBuffer.End();

        ulong value = ++nextValue;
        SubmitImpl(commandBuffer, waits, value);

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

    protected abstract double GetTimestampPeriod(out uint validBits);

    protected abstract void SubmitImpl(CommandBuffer? commandBuffer, ReadOnlySpan<Submission> waits, ulong signalValue);

    protected abstract ulong GetCompletedValue();

    protected abstract void WaitImpl(ulong value);

    private void Poll()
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

    private ulong Signal()
    {
        using Lock.Scope _ = @lock.EnterScope();

        ulong value = ++nextValue;
        SubmitImpl(null, [], value);

        return value;
    }

    private readonly struct Entry(CommandBuffer commandBuffer, ulong value)
    {
        public readonly CommandBuffer CommandBuffer = commandBuffer;

        public readonly ulong Value = value;
    }
}
