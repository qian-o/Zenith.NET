using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class LightingPass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc LightingCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(554083, 71072, "LightingCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(603149, 69676, "LightingCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(643308, 181072, "LightingCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc GlassCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(683716, 99360, "GlassCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(749618, 86520, "GlassCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(799695, 230480, "GlassCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc SkyCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(850451, 27556, "SkyCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(870083, 34040, "SkyCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(891163, 75860, "SkyCS", new()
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
        using Stream stream = typeof(LightingPass).Assembly.GetManifestResourceStream(ResourceName)!;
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
