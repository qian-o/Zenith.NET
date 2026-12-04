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
            GraphicsApi.DirectX12 => LoadShader(63321, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65104, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(67858, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68204, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71658, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77051, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(77994, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81318, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86555, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87393, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92121, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98299, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99822, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124954, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147344, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170236, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(174042, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179536, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180628, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182697, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185672, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186101, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187860, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190622, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190845, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193893, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(199103, 2620, "DynamicMotionDepthFS", default),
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
