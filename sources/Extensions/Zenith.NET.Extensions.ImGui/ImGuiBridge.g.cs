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
            GraphicsApi.Vulkan => LoadShader(6236, 1208, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LegacyFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(6674, 4468, "MainFS", default),
            GraphicsApi.Metal => LoadShader(9204, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(12765, 1528, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(13348, 4756, "MainVS", default),
            GraphicsApi.Metal => LoadShader(16115, 5520, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(19760, 1584, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(20328, 4468, "MainFS", default),
            GraphicsApi.Metal => LoadShader(22858, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(26418, 1528, "MainFS", default),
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
