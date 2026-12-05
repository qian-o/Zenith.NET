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
            GraphicsApi.DirectX12 => LoadShader(63735, 3060, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65510, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68250, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68599, 5696, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(72045, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77381, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78324, 5340, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81627, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86848, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87686, 8128, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92401, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98582, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100080, 37824, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124752, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147278, 113392, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169796, 6540, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173600, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179074, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180168, 3576, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182247, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185227, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185656, 3176, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187398, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190158, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190381, 5240, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193406, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198581, 2620, "DynamicMotionDepthFS", default),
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
