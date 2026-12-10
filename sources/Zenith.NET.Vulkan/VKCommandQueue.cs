using Silk.NET.Vulkan;

namespace Zenith.NET.Vulkan;

internal unsafe class VKCommandQueue : CommandQueue
{
    public Queue Queue;

    public uint QueueFamilyIndex;

    public VKCommandQueue(VKGraphicsContext context, CommandQueueType type, uint queueFamilyIndex, uint queueIndex) : base(context, type)
    {
        context.Vk.GetDeviceQueue(context.Device, queueFamilyIndex, queueIndex, out Queue);
        QueueFamilyIndex = queueFamilyIndex;

        Semaphore = new(context);
    }

    public new VKGraphicsContext Context => (VKGraphicsContext)base.Context;

    public VKSemaphore Semaphore { get; }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return type switch
        {
            NativeObjectType.VulkanQueue => Queue.Handle,
            NativeObjectType.VulkanQueueFamilyIndex => (nint)QueueFamilyIndex,
            _ => default
        };
    }

    protected override CommandBuffer CreateCommandBuffer()
    {
        return new VKCommandBuffer(Context, this);
    }

    protected override ulong GetCompletedValue()
    {
        return Semaphore.GetCompletedValue();
    }

    protected override double GetTimestampPeriod(out uint validBits)
    {
        PhysicalDeviceProperties properties;
        Context.Vk.GetPhysicalDeviceProperties(Context.PhysicalDevice, &properties);

        uint queueFamilyCount = 0;
        Context.Vk.GetPhysicalDeviceQueueFamilyProperties(Context.PhysicalDevice, &queueFamilyCount, default);

        QueueFamilyProperties* queueFamilies = stackalloc QueueFamilyProperties[(int)queueFamilyCount];
        Context.Vk.GetPhysicalDeviceQueueFamilyProperties(Context.PhysicalDevice, &queueFamilyCount, queueFamilies);

        validBits = queueFamilies[(int)QueueFamilyIndex].TimestampValidBits;

        return properties.Limits.TimestampPeriod;
    }

    protected override void SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer? commandBuffer, ulong signalValue)
    {
        SemaphoreSubmitInfo* waitSemaphoreInfos = stackalloc SemaphoreSubmitInfo[waits.Length];
        for (int i = 0; i < waits.Length; i++)
        {
            Submission wait = waits[i];

            waitSemaphoreInfos[i] = new()
            {
                SType = StructureType.SemaphoreSubmitInfo,
                Semaphore = wait.Queue.Vulkan().Semaphore.Semaphore,
                Value = wait.Value,
                StageMask = PipelineStageFlags2.AllCommandsBit
            };
        }

        CommandBufferSubmitInfo commandBufferInfo = new()
        {
            SType = StructureType.CommandBufferSubmitInfo,
            CommandBuffer = commandBuffer?.Vulkan().CommandBuffer ?? default
        };

        SemaphoreSubmitInfo signalSemaphoreInfo = new()
        {
            SType = StructureType.SemaphoreSubmitInfo,
            Semaphore = Semaphore.Semaphore,
            Value = signalValue,
            StageMask = PipelineStageFlags2.AllCommandsBit
        };

        SubmitInfo2 submitInfo = new()
        {
            SType = StructureType.SubmitInfo2,
            WaitSemaphoreInfoCount = (uint)waits.Length,
            PWaitSemaphoreInfos = waitSemaphoreInfos,
            CommandBufferInfoCount = commandBuffer is not null ? 1u : 0u,
            PCommandBufferInfos = commandBuffer is not null ? &commandBufferInfo : null,
            SignalSemaphoreInfoCount = 1,
            PSignalSemaphoreInfos = &signalSemaphoreInfo
        };

        Context.Vk.QueueSubmit2(Queue, 1, &submitInfo, default).Success();
    }

    protected override void WaitImpl(ulong value)
    {
        Semaphore.Wait(value);
    }

    protected override void SetResourceName(string name)
    {
        using ZenithMarshal.Scope scope = new();

        DebugUtilsObjectNameInfoEXT nameInfo = new()
        {
            SType = StructureType.DebugUtilsObjectNameInfoExt,
            ObjectType = ObjectType.Queue,
            ObjectHandle = (ulong)Queue.Handle,
            PObjectName = (byte*)ZenithMarshal.StringToPointer(scope, name, StringEncoding.UTF8)
        };

        Context.DebugUtils?.SetDebugUtilsObjectName(Context.Device, &nameInfo).Success();
    }

    protected override void Destroy()
    {
        base.Destroy();

        Semaphore.Dispose();
    }
}
