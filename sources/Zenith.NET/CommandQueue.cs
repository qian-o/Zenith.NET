namespace Zenith.NET;

public abstract class CommandQueue(GraphicsContext context, CommandQueueType type) : GraphicsResource(context)
{
    private readonly Lock @lock = new();
    private readonly Queue<CommandBuffer> idle = [];
    private readonly Queue<Lease> pending = [];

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
        Submit([], null).Wait();
    }

    internal bool IsCompleted(ulong value)
    {
        return GetCompletedValue() >= value;
    }

    internal Submission Submit(ReadOnlySpan<Submission> waits, CommandBuffer? commandBuffer)
    {
        using Lock.Scope _ = @lock.EnterScope();

        Poll();

        commandBuffer?.End();

        ulong value = ++nextValue;
        SubmitImpl(waits, commandBuffer, value);

        if (commandBuffer is not null)
        {
            pending.Enqueue(new(commandBuffer, value));
        }

        return new(this, value);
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

        while (pending.TryDequeue(out Lease lease))
        {
            lease.CommandBuffer.Dispose();
        }
    }

    protected abstract CommandBuffer CreateCommandBuffer();

    protected abstract ulong GetCompletedValue();

    protected abstract double GetTimestampPeriod(out uint validBits);

    protected abstract void SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer? commandBuffer, ulong signalValue);

    protected abstract void WaitImpl(ulong value);

    private void Poll()
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (pending.Count is 0)
        {
            return;
        }

        ulong completedValue = GetCompletedValue();
        while (pending.TryPeek(out Lease lease) && lease.Value <= completedValue)
        {
            pending.Dequeue();

            lease.CommandBuffer.Reset();

            idle.Enqueue(lease.CommandBuffer);
        }
    }

    private readonly struct Lease(CommandBuffer commandBuffer, ulong value)
    {
        public readonly CommandBuffer CommandBuffer = commandBuffer;

        public readonly ulong Value = value;
    }
}
