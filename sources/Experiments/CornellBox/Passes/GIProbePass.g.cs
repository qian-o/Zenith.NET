using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class GIProbePass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc UpdateProbesCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(200049, 46056, "UpdateProbesCS", new()
            {
                X = 32,
                Y = 1,
                Z = 1
            }),
            GraphicsApi.Metal => LoadShader(231587, 66320, "UpdateProbesCS", new()
            {
                X = 32,
                Y = 1,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(270242, 110524, "UpdateProbesCS", new()
            {
                X = 32,
                Y = 1,
                Z = 1
            }),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(GIProbePass).Assembly.GetManifestResourceStream(ResourceName)!;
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
