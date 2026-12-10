using Silk.NET.Core.Native;
using Silk.NET.Direct3D12;

namespace Zenith.NET.DirectX12;

internal unsafe class DXCommandQueue : CommandQueue
{
    public ComPtr<ID3D12CommandQueue> CommandQueue;

    public DXCommandQueue(DXGraphicsContext context, CommandQueueType type) : base(context, type)
    {
        CommandQueueDesc commandQueueDesc = new() { Type = DXFormats.DirectX12(type) };

        context.Device.CreateCommandQueue(&commandQueueDesc, SilkMarshal.GuidPtrOf<ID3D12CommandQueue>(), (void**)CommandQueue.GetAddressOf()).Success();

        Fence = new(context);
    }

    public new DXGraphicsContext Context => (DXGraphicsContext)base.Context;

    protected override DXQueueFence Fence { get; }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return type switch
        {
            NativeObjectType.D3D12CommandQueue => (nint)CommandQueue.Handle,
            _ => default
        };
    }

    protected override CommandBuffer CreateCommandBuffer()
    {
        return new DXCommandBuffer(Context, this);
    }

    protected override void WaitIdleImpl()
    {
        Fence.WaitIdle(CommandQueue);
    }

    protected override double GetTimestampPeriod(out uint validBits)
    {
        validBits = 64;

        ulong frequency = 0;
        CommandQueue.GetTimestampFrequency(&frequency).Success();

        return 1_000_000_000.0 / frequency;
    }

    protected override void SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer, ulong signalValue)
    {
        foreach (Submission wait in waits)
        {
            CommandQueue.Wait(wait.Queue.DirectX12().Fence.Fence, wait.Value).Success();
        }

        CommandQueue.ExecuteCommandLists(1, (ID3D12CommandList**)commandBuffer.DirectX12().CommandList.GetAddressOf());
        CommandQueue.Signal(Fence.Fence, signalValue).Success();
    }

    protected override void SetResourceName(string name)
    {
        CommandQueue.SetName(name).Success();
    }

    protected override void Destroy()
    {
        base.Destroy();

        CommandQueue.Dispose();
    }
}
