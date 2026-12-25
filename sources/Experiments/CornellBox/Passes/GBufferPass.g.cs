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
            GraphicsApi.DirectX12 => LoadShader(63678, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65461, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68205, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68551, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72005, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77373, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78316, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81640, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86894, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87732, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92460, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98633, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100156, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124903, 36280, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147362, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169880, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173686, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179174, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180266, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182335, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185315, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185744, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187503, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190259, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190482, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193530, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198712, 2620, "DynamicMotionDepthFS", default),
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
