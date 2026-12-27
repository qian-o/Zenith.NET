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
            GraphicsApi.DirectX12 => LoadShader(68539, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71987, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77347, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78280, 5360, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81593, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86838, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87668, 8124, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92402, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98596, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100114, 37828, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124942, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147384, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169911, 6548, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173752, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179197, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180252, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182332, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185313, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185742, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187555, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190313, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190536, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193582, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198824, 2616, "DynamicMotionDepthFS", default),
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
