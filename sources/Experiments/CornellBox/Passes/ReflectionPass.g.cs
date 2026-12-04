using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class ReflectionPass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc TraceReflectionCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(364165, 89844, "TraceReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(425303, 93088, "TraceReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(479254, 211660, "TraceReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc FilterReflectionCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(527325, 13800, "FilterReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(537255, 21216, "FilterReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(549180, 23472, "FilterReflectionCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(ReflectionPass).Assembly.GetManifestResourceStream(ResourceName)!;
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
