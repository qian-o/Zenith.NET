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
            GraphicsApi.DirectX12 => LoadShader(63377, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65160, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(67903, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68252, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71706, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77077, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78020, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81344, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86590, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87428, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92156, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98336, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99834, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124966, 36312, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147383, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170275, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(174081, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179547, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180641, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182710, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185689, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186118, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187877, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190639, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190862, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193910, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(199111, 2620, "DynamicMotionDepthFS", default),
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
