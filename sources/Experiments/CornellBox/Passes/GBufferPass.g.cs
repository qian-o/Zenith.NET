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
            GraphicsApi.DirectX12 => LoadShader(63661, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65455, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68216, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68565, 5708, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71999, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77352, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78285, 5356, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81595, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86830, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87660, 8220, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92317, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98447, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99965, 37820, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124787, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147217, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169744, 6620, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173594, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179040, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180095, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182175, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185157, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185586, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187399, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190150, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190373, 5252, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193407, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198596, 2616, "DynamicMotionDepthFS", default),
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
