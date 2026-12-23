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
            GraphicsApi.DirectX12 => LoadShader(63675, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65458, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68203, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68549, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72003, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77369, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78312, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81636, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86888, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87726, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92454, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98618, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100141, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124888, 36280, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147410, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169928, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173734, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179251, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180343, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182412, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185390, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185819, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187578, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190332, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190555, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193603, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198825, 2620, "DynamicMotionDepthFS", default),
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
