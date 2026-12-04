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
            GraphicsApi.DirectX12 => LoadShader(63385, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65168, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(67908, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68257, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71711, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77041, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(77984, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81308, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86514, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87352, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92080, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98260, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99758, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124890, 36312, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147272, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170164, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173970, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179480, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180574, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182643, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185625, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186054, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187813, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190572, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190795, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193843, 8988, "DynamicMotionDepthFS", default),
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
