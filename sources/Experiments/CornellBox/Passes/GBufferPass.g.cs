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
            GraphicsApi.DirectX12 => LoadShader(63331, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65114, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(67859, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68205, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71659, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77045, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(77988, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81312, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86552, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87390, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92118, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98287, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99810, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124942, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147283, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170175, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173981, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179459, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180551, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182620, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185605, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186034, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187793, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190551, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190774, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193822, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198998, 2620, "DynamicMotionDepthFS", default),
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
