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
            GraphicsApi.DirectX12 => LoadShader(63686, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65469, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68213, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68559, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72013, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77375, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78318, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81642, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86886, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87724, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92452, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98604, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100127, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124874, 36280, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147343, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169861, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173667, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179160, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180252, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182321, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185304, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185733, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187492, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190250, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190473, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193521, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198685, 2620, "DynamicMotionDepthFS", default),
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
