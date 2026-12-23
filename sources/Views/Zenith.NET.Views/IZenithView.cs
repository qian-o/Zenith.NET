using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

public interface IZenithView
{
    const uint PixelSizeInBytes = 4;

    ViewPresentArgs? BeginPresent(GraphicsContext context);

    void EndPresent(ViewPresentArgs args);

    void Destroy();

    static uint RowStrideInBytes(uint width)
    {
        return PixelSizeInBytes * width;
    }

    static uint SizeInBytes(uint width, uint height)
    {
        return RowStrideInBytes(width) * height;
    }

    static unsafe void Copy(ViewPresentArgs args, nint dst, uint dstRowStrideInBytes)
    {
        if (args.Resource is not Buffer src)
        {
            return;
        }

        nint mapped = src.Map();

        uint rowStrideInBytes = RowStrideInBytes(args.Width);

        if (dstRowStrideInBytes is 0 || dstRowStrideInBytes == rowStrideInBytes)
        {
            NativeMemory.Copy((void*)mapped, (void*)dst, (nuint)rowStrideInBytes * args.Height);
        }
        else
        {
            for (uint i = 0; i < args.Height; i++)
            {
                NativeMemory.Copy((byte*)mapped + ((nuint)rowStrideInBytes * i), (byte*)dst + ((nuint)dstRowStrideInBytes * i), rowStrideInBytes);
            }
        }

        src.Unmap();
    }
}
