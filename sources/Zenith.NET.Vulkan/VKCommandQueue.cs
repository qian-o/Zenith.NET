using Silk.NET.Vulkan;

namespace Zenith.NET.Vulkan;

internal unsafe class VKCommandQueue : CommandQueue
{
    public Queue Queue;

    public uint QueueFamilyIndex;

    public VkSemaphore Semaphore;

    private ulong nextValue;

    public VKCommandQueue(VKGraphicsContext context, CommandQueueType type, uint queueFamilyIndex, uint queueIndex) : base(context, type)
    {
        context.Vk.GetDeviceQueue(context.Device, queueFamilyIndex, queueIndex, out Queue);
        QueueFamilyIndex = queueFamilyIndex;

        SemaphoreCreateInfo createInfo = new() { SType = StructureType.SemaphoreCreateInfo };
        createInfo.AddNext(out SemaphoreTypeCreateInfo typeCreateInfo);
        typeCreateInfo.SemaphoreType = SemaphoreType.Timeline;

        context.Vk.CreateSemaphore(context.Device, &createInfo, default, out Semaphore).Success();
    }

    public new VKGraphicsContext Context => (VKGraphicsContext)base.Context;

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

    protected override void WaitIdleImpl()
    {
        Context.Vk.QueueWaitIdle(Queue).Success();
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

    protected override ulong SubmitImpl(ReadOnlySpan<Submission> waits, CommandBuffer commandBuffer)
    {
        SemaphoreSubmitInfo* waitSemaphoreInfos = stackalloc SemaphoreSubmitInfo[waits.Length];
        for (int i = 0; i < waits.Length; i++)
        {
            Submission wait = waits[i];

            waitSemaphoreInfos[i] = new()
            {
                SType = StructureType.SemaphoreSubmitInfo,
                Semaphore = wait.Queue.Vulkan().Semaphore,
                Value = wait.Value,
                StageMask = PipelineStageFlags2.AllCommandsBit
            };
        }

        CommandBufferSubmitInfo commandBufferInfo = new()
        {
            SType = StructureType.CommandBufferSubmitInfo,
            CommandBuffer = commandBuffer.Vulkan().CommandBuffer
        };

        ulong value = ++nextValue;

        SemaphoreSubmitInfo signalSemaphoreInfo = new()
        {
            SType = StructureType.SemaphoreSubmitInfo,
            Semaphore = Semaphore,
            Value = value,
            StageMask = PipelineStageFlags2.AllCommandsBit
        };

        SubmitInfo2 submitInfo = new()
        {
            SType = StructureType.SubmitInfo2,
            WaitSemaphoreInfoCount = (uint)waits.Length,
            PWaitSemaphoreInfos = waitSemaphoreInfos,
            CommandBufferInfoCount = 1,
            PCommandBufferInfos = &commandBufferInfo,
            SignalSemaphoreInfoCount = 1,
            PSignalSemaphoreInfos = &signalSemaphoreInfo
        };

        Context.Vk.QueueSubmit2(Queue, 1, &submitInfo, default).Success();

        return value;
    }

    protected override ulong GetCompletedValue()
    {
        Context.Vk.GetSemaphoreCounterValue(Context.Device, Semaphore, out ulong value).Success();

        return value;
    }

    protected override void WaitImpl(ulong value)
    {
        fixed (VkSemaphore* pSemaphores = &Semaphore)
        {
            SemaphoreWaitInfo waitInfo = new()
            {
                SType = StructureType.SemaphoreWaitInfo,
                SemaphoreCount = 1,
                PSemaphores = pSemaphores,
                PValues = &value
            };

            Context.Vk.WaitSemaphores(Context.Device, &waitInfo, ulong.MaxValue).Success();
        }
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

        Context.Vk.DestroySemaphore(Context.Device, Semaphore, default);
    }
}
