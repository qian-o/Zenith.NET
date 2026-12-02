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
            GraphicsApi.Metal => LoadShader(1783, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(4523, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(4872, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(8326, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(13664, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(14607, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(17931, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(23151, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(23989, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(28717, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(34919, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(36417, 34160, "MainFS", default),
            GraphicsApi.Metal => LoadShader(59114, 33368, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(79585, 103216, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(100318, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(104124, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(109588, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(110682, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(112751, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(115731, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(116160, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(117919, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(120679, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(120902, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(123950, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(129107, 2620, "DynamicMotionDepthFS", default),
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
