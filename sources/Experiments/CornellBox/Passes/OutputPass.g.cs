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
            GraphicsApi.DirectX12 => LoadShader(907893, 10216, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(914123, 9288, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(920085, 18160, "BloomDownsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(924096, 4816, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(927009, 7092, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(931602, 4880, "BloomUpsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(933069, 3100, "FullscreenVS", default),
            GraphicsApi.Metal => LoadShader(934873, 3964, "FullscreenVS", default),
            GraphicsApi.Vulkan => LoadShader(937624, 908, "FullscreenVS", default),
            _ => default
        };
    }

    public static ShaderDesc ToneMappingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(937965, 9188, "ToneMappingFS", default),
            GraphicsApi.Metal => LoadShader(943851, 9852, "ToneMappingFS", default),
            GraphicsApi.Vulkan => LoadShader(950194, 10568, "ToneMappingFS", default),
            _ => default
        };
    }

    public static ShaderDesc AntialiasingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(953124, 7736, "AntialiasingFS", default),
            GraphicsApi.Metal => LoadShader(958172, 8684, "AntialiasingFS", default),
            GraphicsApi.Vulkan => LoadShader(963919, 11172, "AntialiasingFS", default),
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
