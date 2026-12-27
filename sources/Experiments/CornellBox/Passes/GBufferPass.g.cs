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
            GraphicsApi.DirectX12 => LoadShader(63655, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65449, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68209, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68555, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72003, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77381, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78324, 5360, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81637, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86891, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87729, 8124, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92463, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98638, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100161, 37828, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124989, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147362, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169880, 6548, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173721, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179237, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180329, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182409, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185370, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185799, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187612, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190366, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190589, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193635, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198838, 2620, "DynamicMotionDepthFS", default),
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
