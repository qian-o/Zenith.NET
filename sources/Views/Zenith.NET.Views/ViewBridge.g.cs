using System.IO.Compression;

namespace Zenith.NET.Views;

internal partial class ViewBridge
{
    private const string ResourceName = "Zenith.NET.Views.Shaders.shaders.blob";

    public static ShaderDesc BlitBufferCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(0, 6368, "BlitBufferCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(4126, 3516, "BlitBufferCS", new()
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
            GraphicsApi.Metal => LoadShader(5296, 3964, "BlitTextureVS", default),
            GraphicsApi.Vulkan => LoadShader(8050, 912, "BlitTextureVS", default),
            _ => default
        };
    }

    public static ShaderDesc BlitTextureFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(8400, 5864, "BlitTextureFS", default),
            GraphicsApi.Vulkan => LoadShader(12154, 1588, "BlitTextureFS", default),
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
