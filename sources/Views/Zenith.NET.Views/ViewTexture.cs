namespace Zenith.NET.Views;

public class ViewTexture : GraphicsResource
{
    private readonly ViewBridge bridge;
    private readonly Texture texture;

    private Buffer? buffer;

    internal ViewTexture(ViewBridge bridge, ViewTextureDesc desc) : base(bridge.Context)
    {
        this.bridge = bridge;

        texture = bridge.Context.CreateTexture(TextureDesc.Texture2D(desc.Format, desc.Width, desc.Height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.ColorAttachment | TextureUsages.TransferSrc | TextureUsages.TransferDst
        });

        Desc = desc;
    }

    public ViewTextureDesc Desc { get; }

    public void Present(params ReadOnlySpan<Submission> waits)
    {
        if (Desc.View.BeginPresent(Context) is not ViewPresentArgs args)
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

                    bridge.Blit(commandBuffer, texture, buffer, args.Width, args.Height, args.Rgba);
                    commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.Copy);
                    commandBuffer.CopyBuffer(buffer, 0, dstBuffer, 0, sizeInBytes);
                }
                break;

            case Texture dstTexture:
                commandBuffer.Transition(dstTexture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
                bridge.Blit(commandBuffer, texture, dstTexture);
                commandBuffer.Transition(dstTexture, default, TextureLayout.ColorAttachment, args.Layout);
                break;
        }

        commandBuffer.Submit(waits).Wait();

        Desc.View.EndPresent(args);
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
        texture.Name = name;
    }

    protected override void Destroy()
    {
        buffer?.Dispose();
        texture.Dispose();
    }

    public static implicit operator Texture(ViewTexture texture)
    {
        return texture.texture;
    }
}
