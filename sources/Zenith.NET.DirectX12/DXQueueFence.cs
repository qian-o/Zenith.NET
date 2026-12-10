using Silk.NET.Core.Native;
using Silk.NET.Direct3D12;

namespace Zenith.NET.DirectX12;

internal unsafe class DXQueueFence : QueueFence
{
    public ComPtr<ID3D12Fence> Fence;

    public DXQueueFence(DXGraphicsContext context) : base(context)
    {
        context.Device.CreateFence(0, FenceFlags.None, SilkMarshal.GuidPtrOf<ID3D12Fence>(), (void**)Fence.GetAddressOf()).Success();
    }

    public void WaitIdle(ComPtr<ID3D12CommandQueue> commandQueue)
    {
        ulong value = NextValue();
        commandQueue.Signal(Fence, value).Success();

        Wait(value);
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override ulong GetCompletedValue()
    {
        return Fence.GetCompletedValue();
    }

    protected override void WaitImpl(ulong value)
    {
        Fence.SetEventOnCompletion(value, default).Success();
    }

    protected override void SetResourceName(string name)
    {
        Fence.SetName(name).Success();
    }

    protected override void Destroy()
    {
        Fence.Dispose();
    }
}
