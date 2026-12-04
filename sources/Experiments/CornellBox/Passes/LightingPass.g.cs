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
            GraphicsApi.DirectX12 => LoadShader(554913, 71340, "LightingCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(604483, 69740, "LightingCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(644608, 180224, "LightingCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(684951, 99876, "GlassCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(751783, 86648, "GlassCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(801904, 231984, "GlassCS", new()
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
            GraphicsApi.DirectX12 => LoadShader(852729, 27576, "SkyCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(872308, 34136, "SkyCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(893294, 75368, "SkyCS", new()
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
