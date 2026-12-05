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
            GraphicsApi.DirectX12 => LoadShader(63584, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65367, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68113, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68462, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71916, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77272, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78215, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81539, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86761, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87599, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92327, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98532, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100030, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(125162, 36312, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147493, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170385, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(174191, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179650, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180744, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182813, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185798, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186227, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187986, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190748, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190971, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(194019, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(199186, 2620, "DynamicMotionDepthFS", default),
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
