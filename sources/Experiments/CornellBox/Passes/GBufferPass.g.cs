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
            GraphicsApi.DirectX12 => LoadShader(63327, 3068, "SkyVS", default),
            GraphicsApi.Metal => LoadShader(65110, 3924, "SkyVS", default),
            GraphicsApi.Vulkan => LoadShader(67874, 872, "SkyVS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(68220, 5712, "SkyMotionFS", default),
            GraphicsApi.Metal => LoadShader(71674, 9036, "SkyMotionFS", default),
            GraphicsApi.Vulkan => LoadShader(77063, 2836, "SkyMotionFS", default),
            _ => default
        };
    }

    public static ShaderDesc SkyMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(78006, 5352, "SkyMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(81330, 8816, "SkyMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(86582, 2440, "SkyMotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc MainVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(87420, 8140, "MainVS", default),
            GraphicsApi.Metal => LoadShader(92148, 10476, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(98294, 4832, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc MainFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(99817, 38204, "MainFS", default),
            GraphicsApi.Metal => LoadShader(124949, 36296, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(147325, 115572, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(170217, 6556, "MotionDepthVS", default),
            GraphicsApi.Metal => LoadShader(174023, 9112, "MotionDepthVS", default),
            GraphicsApi.Vulkan => LoadShader(179515, 3232, "MotionDepthVS", default),
            _ => default
        };
    }

    public static ShaderDesc MotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(180607, 3588, "MotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(182676, 4452, "MotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(185655, 1164, "MotionDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc StaticDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(186084, 3188, "StaticDepthFS", default),
            GraphicsApi.Metal => LoadShader(187843, 4080, "StaticDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(190597, 480, "StaticDepthFS", default),
            _ => default
        };
    }

    public static ShaderDesc DynamicMotionDepthFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(190820, 5256, "DynamicMotionDepthFS", default),
            GraphicsApi.Metal => LoadShader(193868, 8972, "DynamicMotionDepthFS", default),
            GraphicsApi.Vulkan => LoadShader(199067, 2620, "DynamicMotionDepthFS", default),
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
