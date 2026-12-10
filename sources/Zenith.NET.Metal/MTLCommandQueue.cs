using Metal.NET;

namespace Zenith.NET.Metal;

internal class MTLCommandQueue : CommandQueue
{
    public MTL4CommandQueue CommandQueue;

    public MTLSharedEvent Event;

    private ulong nextValue;

    public MTLCommandQueue(MTLGraphicsContext context, CommandQueueType type) : base(context, type)
    {
        CommandQueue = context.Device.MakeMTL4CommandQueue();
        CommandQueue.AddResidencySet(context.ResidencySet);

        Event = context.Device.MakeSharedEvent();
    }

    public new MTLGraphicsContext Context => (MTLGraphicsContext)base.Context;

    public override nint GetNativeObject(NativeObjectType type)
    {
        return type switch
        {
            NativeObjectType.MTL4CommandQueue => CommandQueue.NativePtr,
            _ => default
        };
    }

    protected override CommandBuffer CreateCommandBuffer()
    {
        return new MTLCommandBuffer(Context, this);
    }

    protected override void WaitIdleImpl()
    {
        ulong value = ++nextValue;

        CommandQueue.SignalEvent(Event, value);
        WaitImpl(value);
    }

    protected override double GetTimestampPeriod(out uint validBits)
    {
        validBits = 64;

        return 1_000_000_000.0 / Context.Device.QueryTimestampFrequency();
    }

    protected override ulong SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer)
    {
        foreach (Submission wait in waits)
        {
            CommandQueue.WaitForEvent(wait.Queue.Metal().Event, wait.Value);
        }

        CommandQueue.Commit([commandBuffer.Metal().CommandBuffer]);

        ulong value = ++nextValue;
        CommandQueue.SignalEvent(Event, value);

        return value;
    }

    protected override ulong GetCompletedValue()
    {
        return Event.SignaledValue;
    }

    protected override void WaitImpl(ulong value)
    {
        Event.Wait(value, ulong.MaxValue);
    }

    protected override void SetResourceName(string name)
    {
    }

    protected override void Destroy()
    {
        base.Destroy();

        Event.Dispose();

        CommandQueue.RemoveResidencySet(Context.ResidencySet);
        CommandQueue.Dispose();
    }
}
