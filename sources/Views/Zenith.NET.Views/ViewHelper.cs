using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

public static class ViewHelper
{
    public const uint PixelSizeInBytes = 4;

    public static uint RowStrideInBytes(uint width)
    {
        return PixelSizeInBytes * width;
    }

    public static uint SizeInBytes(uint width, uint height)
    {
        return RowStrideInBytes(width) * height;
    }

    public static unsafe void Copy(ViewPresentArgs args, nint dst, uint dstRowStrideInBytes)
    {
        if (args.Resource is not Buffer src)
        {
            return;
        }

        uint rowStrideInBytes = RowStrideInBytes(args.Width);

        nint mapped = src.Map();

        if (dstRowStrideInBytes == rowStrideInBytes)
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
