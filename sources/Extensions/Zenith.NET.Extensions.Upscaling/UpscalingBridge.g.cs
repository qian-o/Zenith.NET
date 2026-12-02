using System.IO.Compression;

namespace Zenith.NET.Extensions.Upscaling;

internal partial class UpscalingBridge
{
    private const string ResourceName = "Zenith.NET.Extensions.Upscaling.Shaders.shaders.blob";

    public static ShaderDesc RayReconstructionPrepareCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(0, 7940, "PrepareCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(5084, 13456, "PrepareCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(13064, 12712, "PrepareCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc RayReconstructionComposeCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(16396, 5804, "ComposeCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(19898, 7996, "ComposeCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(24923, 5476, "ComposeCS", new()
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
        using Stream stream = typeof(UpscalingBridge).Assembly.GetManifestResourceStream(ResourceName)!;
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
