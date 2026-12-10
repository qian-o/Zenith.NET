using Metal.NET;

namespace Zenith.NET.Metal;

internal class MTLCommandQueue : CommandQueue
{
    public MTL4CommandQueue CommandQueue;

    public MTLCommandQueue(MTLGraphicsContext context, CommandQueueType type) : base(context, type)
    {
        CommandQueue = context.Device.MakeMTL4CommandQueue();
        CommandQueue.AddResidencySet(context.ResidencySet);

        Fence = new(context);
    }

    public new MTLGraphicsContext Context => (MTLGraphicsContext)base.Context;

    protected override MTLQueueFence Fence { get; }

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
        Fence.WaitIdle(CommandQueue);
    }

    protected override double GetTimestampPeriod(out uint validBits)
    {
        validBits = 64;

        return 1_000_000_000.0 / Context.Device.QueryTimestampFrequency();
    }

    protected override void SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer, ulong signalValue)
    {
        foreach (Submission wait in waits)
        {
            CommandQueue.WaitForEvent(wait.Queue.Metal().Fence.Event, wait.Value);
        }

        CommandQueue.Commit([commandBuffer.Metal().CommandBuffer]);
        CommandQueue.SignalEvent(Fence.Event, signalValue);
    }

    protected override void SetResourceName(string name)
    {
    }

    protected override void Destroy()
    {
        base.Destroy();

        CommandQueue.RemoveResidencySet(Context.ResidencySet);
        CommandQueue.Dispose();
    }
}
