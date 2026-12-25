using System.IO.Compression;

namespace Zenith.NET.Extensions.ImGui;

internal partial class ImGuiBridge
{
    private const string ResourceName = "Zenith.NET.Extensions.ImGui.Shaders.shaders.blob";

    public static ShaderDesc LegacyVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(0, 4664, "MainVS", default),
            GraphicsApi.Metal => LoadShader(2695, 5408, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(6221, 1208, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LegacyFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(6659, 4468, "MainFS", default),
            GraphicsApi.Metal => LoadShader(9189, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(12746, 1528, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(13329, 4756, "MainVS", default),
            GraphicsApi.Metal => LoadShader(16096, 5520, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(19753, 1584, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(20321, 4468, "MainFS", default),
            GraphicsApi.Metal => LoadShader(22851, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(26408, 1528, "MainFS", default),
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
