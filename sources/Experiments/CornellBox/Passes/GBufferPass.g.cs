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
            GraphicsApi.DirectX12 => LoadShader(0, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(1783, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(4546, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(4892, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(8346, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(13751, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(14694, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(18018, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(23270, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(24108, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(28836, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(34944, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(36467, 34160, "MainFS", default),
            GraphicsApi.Metal => LoadShader(59164, 33352, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(79655, 103216, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100388, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(104194, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(109695, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(110787, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(112856, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(115841, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(116270, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(118029, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(120786, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(121009, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(124057, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(129227, 2620, "DynamicMotionDepthFS", default),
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
