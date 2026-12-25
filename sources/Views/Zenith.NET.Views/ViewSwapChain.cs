namespace Zenith.NET.Views;

public class ViewSwapChain : GraphicsResource
{
    private readonly ViewBridge bridge;
    private readonly Buffer constants;

    private Texture? drawable;
    private Buffer? transfer;

    internal ViewSwapChain(ViewBridge bridge, ViewSwapChainDesc desc) : base(bridge.Context)
    {
        this.bridge = bridge;

        constants = bridge.Context.CreateBuffer(BufferDesc.Constant(ViewBridge.ConstantsSizeInBytes));

        Desc = desc;
    }

    public ViewSwapChainDesc Desc { get; private set; }

    public Texture Drawable => drawable ??= Context.CreateTexture(TextureDesc.Texture2D(Desc.Format, Desc.Width, Desc.Height, 1, SampleCount.Count1) with
    {
        Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.ColorAttachment | TextureUsages.TransferSrc | TextureUsages.TransferDst
    });

    public void Present(params ReadOnlySpan<Submission> waits)
    {
        if (drawable is null || Desc.View.BeginPresent(Context) is not ViewPresentArgs args)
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

                    if (transfer is null || transfer.Desc.SizeInBytes < sizeInBytes)
                    {
                        transfer?.Dispose();
                        transfer = Context.CreateBuffer(new()
                        {
                            SizeInBytes = sizeInBytes,
                            StrideInBytes = ViewHelper.PixelSizeInBytes,
                            Usages = BufferUsages.StorageReadWrite | BufferUsages.TransferSrc,
                            Residency = MemoryResidency.GpuOnly
                        });
                    }

                    bridge.Blit(commandBuffer, constants, drawable, transfer, args.Width, args.Height, args.UseRgba);
                    commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.Copy);
                    commandBuffer.CopyBuffer(transfer, 0, dstBuffer, 0, sizeInBytes);
                }
                break;

            case Texture dstTexture:
                commandBuffer.Transition(dstTexture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
                bridge.Blit(commandBuffer, constants, drawable, dstTexture);
                commandBuffer.Transition(dstTexture, default, TextureLayout.ColorAttachment, args.Layout);
                break;
        }

        commandBuffer.Submit(waits).Wait();

        Desc.View.EndPresent(args);
    }

    public void Resize(uint width, uint height)
    {
        Desc = Desc with
        {
            Width = width,
            Height = height
        };

        drawable?.Dispose();
        drawable = null;
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
    }

    protected override void Destroy()
    {
        Desc.View.Release();

        transfer?.Dispose();
        drawable?.Dispose();
        constants.Dispose();
    }
}
