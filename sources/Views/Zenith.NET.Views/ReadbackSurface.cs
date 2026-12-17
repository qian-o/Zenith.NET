using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Zenith.NET.Views;

public unsafe class ReadbackSurface : DisposableObject
{
    private const uint RowPitchAlignment = 256;
    private const uint DepthPitchAlignment = 512;

    private readonly uint rowPitchInBytes;
    private readonly uint alignedRowPitchInBytes;
    private readonly uint alignedDepthPitchInBytes;
    private readonly Buffer buffer;

    public ReadbackSurface(GraphicsContext context, uint width, uint height)
    {
        Context = context;
        Width = width;
        Height = height;

        rowPitchInBytes = ZenithHelper.SizeInBytes(IZenithView.Format) * width;
        alignedRowPitchInBytes = ZenithHelper.Align(rowPitchInBytes, RowPitchAlignment);
        alignedDepthPitchInBytes = ZenithHelper.Align(alignedRowPitchInBytes * height, DepthPitchAlignment);

        buffer = context.CreateBuffer(new()
        {
            SizeInBytes = alignedDepthPitchInBytes,
            Usages = BufferUsages.TransferDst,
            Residency = MemoryResidency.CpuReadOnly
        });

        Drawable = context.CreateTexture(new()
        {
            Type = TextureType.Texture2D,
            Format = IZenithView.Format,
            Width = width,
            Height = height,
            Depth = 1,
            MipLevels = 1,
            ArrayLayers = 1,
            SampleCount = SampleCount.Count1,
            Usages = TextureUsages.ColorAttachment | TextureUsages.TransferSrc | TextureUsages.TransferDst
        });
    }

    public GraphicsContext Context { get; }

    public uint Width { get; }

    public uint Height { get; }

    public Texture Drawable { get; }

    public void Download(nint dst, uint rowStrideInBytes, PixelFormat format)
    {
        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        commandBuffer.CopyTextureToBuffer(Drawable,
                                          default,
                                          default,
                                          new() { Width = Width, Height = Height, Depth = 1 },
                                          buffer,
                                          0,
                                          alignedRowPitchInBytes,
                                          alignedDepthPitchInBytes);

        commandBuffer.Submit().Wait();

        nint src = buffer.Map();

        if (format == IZenithView.Format)
        {
            if (alignedRowPitchInBytes == rowStrideInBytes && rowPitchInBytes == rowStrideInBytes)
            {
                NativeMemory.Copy((void*)src, (void*)dst, (nuint)rowPitchInBytes * Height);
            }
            else
            {
                for (uint i = 0; i < Height; i++)
                {
                    NativeMemory.Copy((void*)(src + (alignedRowPitchInBytes * i)), (void*)(dst + (rowStrideInBytes * i)), rowPitchInBytes);
                }
            }
        }
        else
        {
            Vector128<byte> mask = Vector128.Create((byte)2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15);

            for (uint i = 0; i < Height; i++)
            {
                byte* srcRow = (byte*)(src + (alignedRowPitchInBytes * i));
                byte* dstRow = (byte*)(dst + (rowStrideInBytes * i));

                uint offsetInBytes = 0;
                for (; offsetInBytes + 16 <= rowPitchInBytes; offsetInBytes += 16)
                {
                    Vector128.Shuffle(Vector128.Load(srcRow + offsetInBytes), mask).Store(dstRow + offsetInBytes);
                }

                for (; offsetInBytes < rowPitchInBytes; offsetInBytes += 4)
                {
                    dstRow[offsetInBytes] = srcRow[offsetInBytes + 2];
                    dstRow[offsetInBytes + 1] = srcRow[offsetInBytes + 1];
                    dstRow[offsetInBytes + 2] = srcRow[offsetInBytes];
                    dstRow[offsetInBytes + 3] = srcRow[offsetInBytes + 3];
                }
            }
        }

        buffer.Unmap();
    }

    protected override void Destroy()
    {
        Drawable.Dispose();
        buffer.Dispose();
    }
}
