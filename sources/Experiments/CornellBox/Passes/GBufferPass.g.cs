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
            GraphicsApi.DirectX12 => LoadShader(63694, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65477, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68237, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68586, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72040, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77418, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78361, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81685, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86939, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87777, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92505, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98680, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100178, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124925, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147298, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169816, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173622, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179138, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180232, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182301, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185262, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185691, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187450, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190204, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190427, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193475, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198678, 2620, "DynamicMotionDepthFS", default),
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
