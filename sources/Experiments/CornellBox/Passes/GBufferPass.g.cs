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
            GraphicsApi.Metal => LoadShader(41382, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(44122, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(44471, 9052, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(49871, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(50814, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(56112, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(56950, 10492, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(63101, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(64599, 36312, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(86978, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(109870, 9128, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(115378, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(116472, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(119453, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(119882, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(122645, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(122868, 8988, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(128028, 2620, "DynamicMotionDepthFS", default),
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
