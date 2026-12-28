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
            GraphicsApi.DirectX12 => LoadShader(63653, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65447, 3940, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(68206, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68555, 5708, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71989, 9032, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77376, 2832, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78309, 5356, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81619, 8796, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86865, 2436, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87695, 8220, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92352, 10488, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98477, 4772, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99995, 37820, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124817, 36292, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147260, 113388, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(169787, 6620, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(173637, 9124, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179076, 3156, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180131, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182211, 4436, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185185, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(185614, 3184, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187427, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190184, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190407, 5252, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193441, 8984, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(198659, 2616, "DynamicMotionDepthFS", default),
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
