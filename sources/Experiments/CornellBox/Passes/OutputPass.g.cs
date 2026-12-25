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
            GraphicsApi.DirectX12 => LoadShader(908003, 10232, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(914230, 9288, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(920230, 18160, "BloomDownsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(924241, 4828, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(927151, 7092, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(931744, 4880, "BloomUpsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(933211, 3100, "FullscreenVS", default),
            GraphicsApi.Metal => LoadShader(935015, 3964, "FullscreenVS", default),
            GraphicsApi.Vulkan => LoadShader(937767, 908, "FullscreenVS", default),
            _ => default
        };
    }

    public static ShaderDesc ToneMappingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(938108, 9184, "ToneMappingFS", default),
            GraphicsApi.Metal => LoadShader(943965, 9852, "ToneMappingFS", default),
            GraphicsApi.Vulkan => LoadShader(950278, 10568, "ToneMappingFS", default),
            _ => default
        };
    }

    public static ShaderDesc AntialiasingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(953208, 7736, "AntialiasingFS", default),
            GraphicsApi.Metal => LoadShader(958240, 8684, "AntialiasingFS", default),
            GraphicsApi.Vulkan => LoadShader(963990, 11172, "AntialiasingFS", default),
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
