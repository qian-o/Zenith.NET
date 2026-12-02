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
            GraphicsApi.DirectX12 => LoadShader(0, 3060, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(1775, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(4556, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(4905, 5696, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(8351, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(13679, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(14622, 5340, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(17925, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(23161, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(23999, 8128, "MainVS", default),
            GraphicsApi.Metal => LoadShader(28714, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(34893, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(36391, 33512, "MainFS", default),
            GraphicsApi.Metal => LoadShader(58540, 33368, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(79079, 103216, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99812, 6540, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(103616, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(109097, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(110191, 3576, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(112270, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(115253, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(115682, 3176, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(117424, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(120185, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(120408, 5240, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(123433, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(128603, 2620, "DynamicMotionDepthFS", default),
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
