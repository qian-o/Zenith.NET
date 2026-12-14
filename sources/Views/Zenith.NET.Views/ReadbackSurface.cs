using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Zenith.NET.Views;

public unsafe class ReadbackSurface : DisposableObject
{
    private const uint RowPitchAlignment = 256;
    private const uint DepthPitchAlignment = 512;

    private readonly uint rowSizeInBytes;
    private readonly uint alignedRowPitchInBytes;
    private readonly uint alignedDepthPitchInBytes;
    private readonly Buffer buffer;

    public ReadbackSurface(GraphicsContext context, uint width, uint height)
    {
        Context = context;
        Width = width;
        Height = height;

        rowSizeInBytes = width * 4;
        alignedRowPitchInBytes = ZenithHelper.Align(rowSizeInBytes, RowPitchAlignment);
        alignedDepthPitchInBytes = ZenithHelper.Align(alignedRowPitchInBytes * height, DepthPitchAlignment);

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

        buffer = context.CreateBuffer(new()
        {
            SizeInBytes = alignedDepthPitchInBytes,
            Usages = BufferUsages.TransferDst,
            Residency = MemoryResidency.CpuReadOnly
        });
    }

    public GraphicsContext Context { get; }

    public uint Width { get; }

    public uint Height { get; }

    public Texture Drawable { get; }

    public void Flush(nint pointer, uint rowStrideInBytes, bool bgra)
    {
        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        Extent3D extent = new()
        {
            Width = Width,
            Height = Height,
            Depth = 1
        };

        commandBuffer.CopyTextureToBuffer(Drawable, default, default, extent, buffer, 0, alignedRowPitchInBytes, alignedDepthPitchInBytes);

        commandBuffer.Submit().Wait();

        bool swizzle = (IZenithView.Format is PixelFormat.R8G8B8A8UNorm) == bgra;

        nint src = buffer.Map();

        if (!swizzle && alignedRowPitchInBytes == rowStrideInBytes && rowSizeInBytes == rowStrideInBytes)
        {
            NativeMemory.Copy((void*)src, (void*)pointer, (nuint)rowSizeInBytes * Height);
        }
        else
        {
            for (uint row = 0; row < Height; row++)
            {
                CopyRow((byte*)(src + (nint)(alignedRowPitchInBytes * row)), (byte*)(pointer + (nint)(rowStrideInBytes * row)), rowSizeInBytes, swizzle);
            }
        }

        buffer.Unmap();
    }

    protected override void Destroy()
    {
        buffer.Dispose();
        Drawable.Dispose();
    }

    private static void CopyRow(byte* src, byte* dst, uint sizeInBytes, bool swizzle)
    {
        if (!swizzle)
        {
            NativeMemory.Copy(src, dst, sizeInBytes);

            return;
        }

        Vector128<byte> mask = Vector128.Create((byte)2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15);

        uint offsetInBytes = 0;
        for (; offsetInBytes + 16 <= sizeInBytes; offsetInBytes += 16)
        {
            Vector128.Shuffle(Vector128.Load(src + offsetInBytes), mask).Store(dst + offsetInBytes);
        }

        for (; offsetInBytes < sizeInBytes; offsetInBytes += 4)
        {
            dst[offsetInBytes] = src[offsetInBytes + 2];
            dst[offsetInBytes + 1] = src[offsetInBytes + 1];
            dst[offsetInBytes + 2] = src[offsetInBytes];
            dst[offsetInBytes + 3] = src[offsetInBytes + 3];
        }
    }
}
