namespace Zenith.NET.Views;

public class ViewTexture : GraphicsResource
{
    private readonly ViewBridge bridge;
    private readonly Texture texture;

    private Buffer? buffer;

    internal ViewTexture(ViewBridge bridge, ViewTextureDesc desc) : base(bridge.Context)
    {
        this.bridge = bridge;

        texture = bridge.Context.CreateTexture(new()
        {
            Type = TextureType.Texture2D,
            Format = desc.Format,
            Width = desc.Width,
            Height = desc.Height,
            Depth = 1,
            MipLevels = 1,
            ArrayLayers = 1,
            SampleCount = SampleCount.Count1,
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.ColorAttachment | TextureUsages.TransferDst
        });

        Desc = desc;
    }

    public ViewTextureDesc Desc { get; }

    public void Present(params ReadOnlySpan<Submission> waits)
    {
        if (Desc.View.BeginPresent(Context, out uint width, out uint height, out bool rgba, out TextureLayout finalLayout) is not GraphicsResource resource)
        {
            return;
        }

        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        switch (resource)
        {
            case Buffer dstBuffer:
                {
                    uint sizeInBytes = width * height * 4;
                    if (buffer is null || buffer.Desc.SizeInBytes < sizeInBytes)
                    {
                        buffer?.Dispose();
                        buffer = Context.CreateBuffer(new()
                        {
                            SizeInBytes = sizeInBytes,
                            StrideInBytes = 4,
                            Usages = BufferUsages.StorageReadWrite | BufferUsages.TransferSrc,
                            Residency = MemoryResidency.GpuOnly
                        });
                    }

                    bridge.Blit(commandBuffer, texture, buffer, width, height, rgba);
                    commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.Copy);
                    commandBuffer.CopyBuffer(buffer, 0, dstBuffer, 0, sizeInBytes);
                }
                break;

            case Texture dstTexture:
                commandBuffer.Transition(dstTexture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
                bridge.Blit(commandBuffer, texture, dstTexture);
                commandBuffer.Transition(dstTexture, default, TextureLayout.ColorAttachment, finalLayout);
                break;
        }

        commandBuffer.Submit(waits).Wait();

        Desc.View.EndPresent();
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
