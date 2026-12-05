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
            GraphicsApi.DirectX12 => LoadShader(63551, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65334, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68074, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68423, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71877, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77216, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78159, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81483, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86704, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87542, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92270, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98471, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99969, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(125101, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147580, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170098, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173904, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179383, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180477, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182546, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185524, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185953, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187712, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190471, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190694, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193742, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198899, 2620, "DynamicMotionDepthFS", default),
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
