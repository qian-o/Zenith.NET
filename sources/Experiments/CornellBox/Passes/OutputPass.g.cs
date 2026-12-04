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
            GraphicsApi.DirectX12 => LoadShader(910073, 10232, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(916300, 9288, "BloomDownsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(922270, 18160, "BloomDownsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(926281, 4828, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(929191, 7092, "BloomUpsampleCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(933787, 4880, "BloomUpsampleCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(935254, 3100, "FullscreenVS", default),
            GraphicsApi.Metal => LoadShader(937058, 3964, "FullscreenVS", default),
            GraphicsApi.Vulkan => LoadShader(939809, 908, "FullscreenVS", default),
            _ => default
        };
    }

    public static ShaderDesc ToneMappingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(940150, 9184, "ToneMappingFS", default),
            GraphicsApi.Metal => LoadShader(946007, 9852, "ToneMappingFS", default),
            GraphicsApi.Vulkan => LoadShader(952323, 10568, "ToneMappingFS", default),
            _ => default
        };
    }

    public static ShaderDesc AntialiasingFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(955253, 7736, "AntialiasingFS", default),
            GraphicsApi.Metal => LoadShader(960285, 8684, "AntialiasingFS", default),
            GraphicsApi.Vulkan => LoadShader(966044, 11172, "AntialiasingFS", default),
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
