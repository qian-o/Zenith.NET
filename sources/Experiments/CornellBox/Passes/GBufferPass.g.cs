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
            GraphicsApi.DirectX12 => LoadShader(63661, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65455, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68216, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68562, 5708, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71996, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77349, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78282, 5356, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81592, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86827, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87657, 8220, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92314, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98444, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99958, 37820, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124780, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147210, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169737, 6620, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173587, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179033, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180108, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182188, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185170, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185599, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187412, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190163, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190386, 5252, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193420, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198609, 2616, "DynamicMotionDepthFS", default),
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
