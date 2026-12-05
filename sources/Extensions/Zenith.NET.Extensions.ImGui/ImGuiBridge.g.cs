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
            GraphicsApi.Vulkan => LoadShader(6220, 1208, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LegacyFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(6658, 4456, "MainFS", default),
            GraphicsApi.Metal => LoadShader(9186, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(12746, 1528, "MainFS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearVS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(13329, 4744, "MainVS", default),
            GraphicsApi.Metal => LoadShader(16094, 5520, "MainVS", default),
            GraphicsApi.Vulkan => LoadShader(19732, 1584, "MainVS", default),
            _ => default
        };
    }

    public static ShaderDesc LinearFS(GraphicsApi graphicsApi)
    {
        return graphicsApi switch
        {
            GraphicsApi.DirectX12 => LoadShader(20300, 4456, "MainFS", default),
            GraphicsApi.Metal => LoadShader(22828, 5448, "MainFS", default),
            GraphicsApi.Vulkan => LoadShader(26387, 1528, "MainFS", default),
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
