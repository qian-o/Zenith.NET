using System.IO.Compression;

namespace Zenith.NET.Views;

internal partial class ViewBridge
{
    private const string ResourceName = "Zenith.NET.Views.Shaders.shaders.blob";

    public static ShaderDesc BlitBufferCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(0, 4172, "BlitBufferCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(2442, 6368, "BlitBufferCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(6591, 3516, "BlitBufferCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc BlitTextureVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(7761, 3100, "BlitTextureVS", default),
            GraphicsApi.Metal => LoadShader(9572, 3964, "BlitTextureVS", default),
            GraphicsApi.Vulkan => LoadShader(12325, 912, "BlitTextureVS", default),
            _ => default
        };
    }

    public static ShaderDesc BlitTextureFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(12675, 4332, "BlitTextureFS", default),
            GraphicsApi.Metal => LoadShader(15189, 5864, "BlitTextureFS", default),
            GraphicsApi.Vulkan => LoadShader(18957, 1588, "BlitTextureFS", default),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(ViewBridge).Assembly.GetManifestResourceStream(ResourceName)!;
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
