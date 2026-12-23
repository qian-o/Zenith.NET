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
            GraphicsApi.DirectX12 => LoadShader(63727, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65510, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68271, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68620, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72074, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77436, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78379, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81703, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86988, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87826, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92554, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98733, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100231, 37832, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124978, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147380, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169898, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173704, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179202, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180296, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182365, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185342, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185771, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187530, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190291, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190514, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193562, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198749, 2620, "DynamicMotionDepthFS", default),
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
