using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class GBufferPass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc SkyVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(63638, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65432, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68190, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68536, 5708, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71970, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77330, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78263, 5356, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81573, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86818, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87648, 8220, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92305, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98499, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100013, 37820, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124835, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147277, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169804, 6620, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173654, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179099, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180174, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182254, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185235, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185664, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187477, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190235, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190458, 5252, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193492, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198734, 2616, "DynamicMotionDepthFS", default),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(GBufferPass).Assembly.GetManifestResourceStream(ResourceName)!;
        stream.Position = offsetInBytes;

        using BrotliStream decompressor = new(stream, CompressionMode.Decompress);

        byte[] bytecode = new byte[sizeInBytes];
        decompressor.ReadExactly(bytecode);

        return new()
        {
            Bytecode = bytecode,
            EntryPoint = entryPoint,
            ThreadGroup = threadGroup
        };
    }
}
