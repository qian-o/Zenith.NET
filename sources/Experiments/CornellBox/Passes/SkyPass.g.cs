using System.IO.Compression;
using Zenith.NET;

namespace CornellBox.Passes;

internal partial class SkyPass
{
    private const string ResourceName = "CornellBox.Shaders.shaders.blob";

    public static ShaderDesc BakeSkyMip0CS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(0, 27412, "BakeSkyMip0CS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(18200, 72616, "BakeSkyMip0CS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            _ => default
        };
    }

    public static ShaderDesc PrefilterSkyMipCS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.Metal => LoadShader(34433, 8568, "PrefilterSkyMipCS", new()
            {
                X = 8,
                Y = 8,
                Z = 1
            }),
            GraphicsApi.Vulkan => LoadShader(39746, 4860, "PrefilterSkyMipCS", new()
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
        using Stream stream = typeof(SkyPass).Assembly.GetManifestResourceStream(ResourceName)!;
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
