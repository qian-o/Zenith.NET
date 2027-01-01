using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

internal static unsafe class ViewHelper
{
    public const uint PixelSizeInBytes = 4;

    public static readonly PixelFormat SurfaceFormat = OperatingSystem.IsAndroid() ? PixelFormat.R8G8B8A8UNorm : PixelFormat.B8G8R8A8UNorm;

    public static uint RowStrideInBytes(uint width)
    {
        return PixelSizeInBytes * width;
    }

    public static uint SizeInBytes(uint width, uint height)
    {
        return RowStrideInBytes(width) * height;
    }

    public static void Copy(nint src, uint srcRowStrideInBytes, nint dst, uint dstRowStrideInBytes, uint height)
    {
        if (srcRowStrideInBytes == dstRowStrideInBytes)
        {
            NativeMemory.Copy((void*)src, (void*)dst, (nuint)srcRowStrideInBytes * height);
        }
        else
        {
            for (uint i = 0; i < height; i++)
            {
                NativeMemory.Copy((byte*)src + ((nuint)srcRowStrideInBytes * i), (byte*)dst + ((nuint)dstRowStrideInBytes * i), srcRowStrideInBytes);
            }
        }
    }
}
