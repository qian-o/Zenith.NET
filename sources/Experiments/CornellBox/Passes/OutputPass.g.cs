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
            GraphicsApi.DirectX12 => LoadShader(908100, 10232, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(914327, 9288, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(920339, 18160, "BloomDownsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(924350, 4828, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(927260, 7092, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(931851, 4880, "BloomUpsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(933318, 3100, "FullscreenVS", default),
            GraphicsApi.Metal => LoadShader(935122, 3964, "FullscreenVS", default),
            GraphicsApi.Vulkan => LoadShader(937885, 908, "FullscreenVS", default),
            _ => default
        };
    }

    public static ShaderDesc ToneMappingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(938229, 9184, "ToneMappingFS", default),
            GraphicsApi.Metal => LoadShader(944086, 9852, "ToneMappingFS", default),
            GraphicsApi.Vulkan => LoadShader(950406, 10568, "ToneMappingFS", default),
            _ => default
        };
    }

    public static ShaderDesc AntialiasingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(953336, 7736, "AntialiasingFS", default),
            GraphicsApi.Metal => LoadShader(958368, 8684, "AntialiasingFS", default),
            GraphicsApi.Vulkan => LoadShader(964126, 11172, "AntialiasingFS", default),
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
