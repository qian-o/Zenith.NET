using System.IO.Compression;

namespace Zenith.NET.Extensions.ImGui;

internal partial class ImGuiBridge
{
    private const string ResourceName = "Zenith.NET.Extensions.ImGui.Shaders.shaders.blob";

    public static ShaderDesc LegacyVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(0, 4652, "MainVS", default),
            GraphicsApi.Metal => LoadShader(2674, 5408, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(6205, 1208, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LegacyFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(6643, 4456, "MainFS", default),
            GraphicsApi.Metal => LoadShader(9171, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(12730, 1528, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(13313, 4744, "MainVS", default),
            GraphicsApi.Metal => LoadShader(16078, 5520, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(19687, 1584, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(20255, 4456, "MainFS", default),
            GraphicsApi.Metal => LoadShader(22783, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(26342, 1528, "MainFS", default),
            _ => default
        };
    }

    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
    {
        using Stream stream = typeof(ImGuiBridge).Assembly.GetManifestResourceStream(ResourceName)!;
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
