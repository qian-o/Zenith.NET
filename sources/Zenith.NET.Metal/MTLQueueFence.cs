using Metal.NET;

namespace Zenith.NET.Metal;

internal class MTLQueueFence(MTLGraphicsContext context) : QueueFence(context)
{
    public MTLSharedEvent Event = context.Device.MakeSharedEvent();

    public void WaitIdle(MTL4CommandQueue commandQueue)
    {
        ulong value = NextValue();
        commandQueue.SignalEvent(Event, value);

        Wait(value);
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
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
        using NSString @string = new(name);

        Event.Label = @string;
    }

    protected override void Destroy()
    {
        Event.Dispose();
    }
}
