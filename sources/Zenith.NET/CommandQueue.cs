namespace Zenith.NET;

public abstract class CommandQueue(GraphicsContext context, CommandQueueType type) : GraphicsResource(context)
{
    private readonly Lock @lock = new();
    private readonly Queue<CommandBuffer> idle = [];
    private readonly Queue<PendingCommandBuffer> pending = [];

    private ulong nextValue;

    public CommandQueueType Type { get; } = type;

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
        Wait(Signal());
    }

    internal Submission Submit(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer)
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        commandBuffer.End();

        ulong value = ++nextValue;
        SubmitImpl(waits, commandBuffer, value);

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

        while (pending.TryDequeue(out PendingCommandBuffer pendingCommandBuffer))
        {
            pendingCommandBuffer.CommandBuffer.Dispose();
        }
    }

    protected abstract double GetTimestampPeriod(out uint validBits);

    protected abstract CommandBuffer CreateCommandBuffer();

    protected abstract void SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer? commandBuffer, ulong signalValue);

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
        while (pending.TryPeek(out PendingCommandBuffer pendingCommandBuffer) && pendingCommandBuffer.Value <= completedValue)
        {
            pending.Dequeue();

            pendingCommandBuffer.CommandBuffer.Reset();

            idle.Enqueue(pendingCommandBuffer.CommandBuffer);
        }
    }

    private ulong Signal()
    {
        using Lock.Scope _ = @lock.EnterScope();

        ulong value = ++nextValue;
        SubmitImpl([], null, value);

        return value;
    }

    private readonly struct PendingCommandBuffer(CommandBuffer commandBuffer, ulong value)
    {
        public readonly CommandBuffer CommandBuffer = commandBuffer;

        public readonly ulong Value = value;
    }
}
