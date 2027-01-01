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
            GraphicsApi.DirectX12 => LoadShader(63664, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65458, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68218, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68567, 5708, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72001, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77360, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78293, 5356, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81603, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86852, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87682, 8220, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92339, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98507, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100025, 37820, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124847, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147385, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169912, 6620, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173762, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179216, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180271, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182351, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185311, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185740, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187553, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190308, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190531, 5252, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193565, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198777, 2616, "DynamicMotionDepthFS", default),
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
