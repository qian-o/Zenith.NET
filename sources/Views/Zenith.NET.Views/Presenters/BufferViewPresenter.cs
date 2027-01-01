namespace Zenith.NET.Views.Presenters;

public class BufferViewPresenter : ViewPresenter
{
    private Buffer gpuBuffer = null!;
    private Buffer cpuBuffer = null!;

    public void CopyTo(nint dst, uint dstRowStrideInBytes)
    {
        nint src = cpuBuffer.Map();
        ViewHelper.Copy(src, ViewHelper.RowStrideInBytes(Width), dst, dstRowStrideInBytes, Height);
        cpuBuffer.Unmap();
    }

    protected override void Create(GraphicsContext context, uint width, uint height)
    {
        CreateBuffers(context, ViewHelper.SizeInBytes(width, height));
    }

    protected override void Resize(GraphicsContext context, uint width, uint height)
    {
        uint sizeInBytes = ViewHelper.SizeInBytes(width, height);
        if (gpuBuffer.Desc.SizeInBytes >= sizeInBytes)
        {
            return;
        }

        DestroyBuffers();
        CreateBuffers(context, sizeInBytes);
    }

    protected override void PresentImpl(Texture texture, TextureLayout layout, ReadOnlySpan<Submission> waits)
    {
        Bridge.Blit(texture, layout, gpuBuffer, cpuBuffer, Width, Height, waits);
    }

    protected override void ReleaseImpl()
    {
        DestroyBuffers();
    }

    private void CreateBuffers(GraphicsContext context, uint sizeInBytes)
    {
        gpuBuffer = context.CreateBuffer(new()
        {
            SizeInBytes = sizeInBytes,
            StrideInBytes = ViewHelper.PixelSizeInBytes,
            Usages = BufferUsages.StorageReadWrite | BufferUsages.TransferSrc,
            Residency = MemoryResidency.GpuOnly
        });

        cpuBuffer = context.CreateBuffer(new()
        {
            SizeInBytes = sizeInBytes,
            StrideInBytes = ViewHelper.PixelSizeInBytes,
            Usages = BufferUsages.TransferDst,
            Residency = MemoryResidency.CpuReadOnly
        });
    }

    private void DestroyBuffers()
    {
        cpuBuffer.Dispose();
        cpuBuffer = null!;

        gpuBuffer.Dispose();
        gpuBuffer = null!;
    }
}
