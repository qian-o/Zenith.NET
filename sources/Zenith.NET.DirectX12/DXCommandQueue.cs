using Silk.NET.Core.Native;
using Silk.NET.Direct3D12;

namespace Zenith.NET.DirectX12;

internal unsafe class DXCommandQueue : CommandQueue
{
    public ComPtr<ID3D12CommandQueue> CommandQueue;

    public ComPtr<ID3D12Fence> Fence;

    private ulong nextValue;

    public DXCommandQueue(DXGraphicsContext context, CommandQueueType type) : base(context, type)
    {
        CommandQueueDesc commandQueueDesc = new() { Type = DXFormats.DirectX12(type) };

        context.Device.CreateCommandQueue(&commandQueueDesc, SilkMarshal.GuidPtrOf<ID3D12CommandQueue>(), (void**)CommandQueue.GetAddressOf()).Success();

        context.Device.CreateFence(0, FenceFlags.None, SilkMarshal.GuidPtrOf<ID3D12Fence>(), (void**)Fence.GetAddressOf()).Success();
    }

    public new DXGraphicsContext Context => (DXGraphicsContext)base.Context;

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
        ulong value = ++nextValue;

        CommandQueue.Signal(Fence, value).Success();
        WaitImpl(value);
    }

    protected override double GetTimestampPeriod(out uint validBits)
    {
        validBits = 64;

        ulong frequency = 0;
        CommandQueue.GetTimestampFrequency(&frequency).Success();

        return 1_000_000_000.0 / frequency;
    }

    protected override ulong SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer)
    {
        foreach (Submission wait in waits)
        {
            CommandQueue.Wait(wait.Queue.DirectX12().Fence, wait.Value).Success();
        }

        CommandQueue.ExecuteCommandLists(1, (ID3D12CommandList**)commandBuffer.DirectX12().CommandList.GetAddressOf());

        ulong value = ++nextValue;
        CommandQueue.Signal(Fence, value).Success();

        return value;
    }

    protected override ulong GetCompletedValue()
    {
        return Fence.GetCompletedValue();
    }

    protected override void WaitImpl(ulong value)
    {
        Fence.SetEventOnCompletion(value, default(void*)).Success();
    }

    protected override void SetResourceName(string name)
    {
        CommandQueue.SetName(name).Success();
    }

    protected override void Destroy()
    {
        base.Destroy();

        Fence.Dispose();
        CommandQueue.Dispose();
    }
}
