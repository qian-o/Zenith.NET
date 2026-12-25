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
            GraphicsApi.DirectX12 => LoadShader(63589, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65372, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68132, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68481, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71935, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77313, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78256, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81580, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86806, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87644, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92372, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98553, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100051, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124798, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147246, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169764, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173570, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179053, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180147, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182216, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185197, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185626, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187385, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190144, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190367, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193415, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198650, 2620, "DynamicMotionDepthFS", default),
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
