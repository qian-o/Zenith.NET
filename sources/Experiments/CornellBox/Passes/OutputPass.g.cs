using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class OutputPass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc BloomDownsampleCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(910121, 10232, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(916348, 9288, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(922321, 18160, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc BloomUpsampleCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(926332, 4828, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(929242, 7092, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(933837, 4880, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc FullscreenVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(935304, 3100, "FullscreenVS", default),
            GraphicsApi.Metal => LoadShader(937108, 3964, "FullscreenVS", default),
            GraphicsApi.Vulkan => LoadShader(939850, 908, "FullscreenVS", default),
            _ => default
        };
    }

    public static ShaderDesc ToneMappingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(940191, 9184, "ToneMappingFS", default),
            GraphicsApi.Metal => LoadShader(946048, 9852, "ToneMappingFS", default),
            GraphicsApi.Vulkan => LoadShader(952387, 10568, "ToneMappingFS", default),
            _ => default
        };
    }

    public static ShaderDesc AntialiasingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(955317, 7736, "AntialiasingFS", default),
            GraphicsApi.Metal => LoadShader(960349, 8684, "AntialiasingFS", default),
            GraphicsApi.Vulkan => LoadShader(966112, 11172, "AntialiasingFS", default),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(OutputPass).Assembly.GetManifestResourceStream(ResourceName)!;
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
