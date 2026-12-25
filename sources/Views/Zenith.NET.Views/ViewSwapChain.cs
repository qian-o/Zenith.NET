namespace Zenith.NET.Views;

public class ViewSwapChain : GraphicsResource
{
    private readonly ViewBridge bridge;
    private readonly Buffer constants;

    private ViewSwapChainDesc desc;
    private Texture drawable;
    private Buffer? buffer;

    internal ViewSwapChain(ViewBridge bridge, ViewSwapChainDesc desc) : base(bridge.Context)
    {
        this.bridge = bridge;
        this.desc = desc;

        constants = bridge.Context.CreateBuffer(BufferDesc.Constant(ViewBridge.ConstantsSizeInBytes));
        drawable = CreateDrawable();
    }

    public ref readonly ViewSwapChainDesc Desc => ref desc;

    public Texture Drawable => drawable;

    public void Present(params ReadOnlySpan<Submission> waits)
    {
        if (desc.View.BeginPresent(Context) is not ViewPresentArgs args)
        {
            foreach (Submission wait in waits)
            {
                wait.Wait();
            }

            return;
        }

        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        switch (args.Resource)
        {
            case Buffer dstBuffer:
                {
                    uint sizeInBytes = ViewHelper.SizeInBytes(args.Width, args.Height);

                    if (buffer is null || buffer.Desc.SizeInBytes < sizeInBytes)
                    {
                        buffer?.Dispose();
                        buffer = Context.CreateBuffer(new()
                        {
                            SizeInBytes = sizeInBytes,
                            StrideInBytes = ViewHelper.PixelSizeInBytes,
                            Usages = BufferUsages.StorageReadWrite | BufferUsages.TransferSrc,
                            Residency = MemoryResidency.GpuOnly
                        });
                    }

                    bridge.Blit(commandBuffer, constants, drawable, buffer, args.Width, args.Height, args.Rgba);
                    commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.Copy);
                    commandBuffer.CopyBuffer(buffer, 0, dstBuffer, 0, sizeInBytes);
                }
                break;

            case Texture dstTexture:
                commandBuffer.Transition(dstTexture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
                bridge.Blit(commandBuffer, constants, drawable, dstTexture);
                commandBuffer.Transition(dstTexture, default, TextureLayout.ColorAttachment, args.Layout);
                break;
        }

        commandBuffer.Submit(waits).Wait();

        desc.View.EndPresent(args);
    }

    public void Resize(uint width, uint height)
    {
        Context.WaitIdle();

        desc.Width = width;
        desc.Height = height;

        drawable.Dispose();
        drawable = CreateDrawable();

        SetResourceName(Name);
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
        drawable.Name = name;
    }

    protected override void Destroy()
    {
        desc.View.Release();

        buffer?.Dispose();
        drawable.Dispose();
        constants.Dispose();
    }

    private Texture CreateDrawable()
    {
        return Context.CreateTexture(TextureDesc.Texture2D(desc.Format, desc.Width, desc.Height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.ColorAttachment | TextureUsages.TransferSrc | TextureUsages.TransferDst
        });
    }
}
