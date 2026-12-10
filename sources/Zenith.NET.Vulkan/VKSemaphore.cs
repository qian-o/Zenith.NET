using Silk.NET.Vulkan;

namespace Zenith.NET.Vulkan;

internal unsafe class VKSemaphore : DisposableObject
{
    public VkSemaphore Semaphore;

    public VKSemaphore(VKGraphicsContext context)
    {
        SemaphoreCreateInfo createInfo = new() { SType = StructureType.SemaphoreCreateInfo };
        createInfo.AddNext(out SemaphoreTypeCreateInfo typeCreateInfo);
        typeCreateInfo.SemaphoreType = SemaphoreType.Timeline;

        context.Vk.CreateSemaphore(context.Device, &createInfo, default, out Semaphore).Success();

        Context = context;
    }

    public VKGraphicsContext Context { get; }

    public ulong GetCompletedValue()
    {
        Context.Vk.GetSemaphoreCounterValue(Context.Device, Semaphore, out ulong value).Success();

        return value;
    }

    public void Wait(ulong value)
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

    protected override void Destroy()
    {
        Context.Vk.DestroySemaphore(Context.Device, Semaphore, default);
    }
}
