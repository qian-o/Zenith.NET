#:project sources/Zenith.NET.Compiler/Zenith.NET.Compiler.csproj

using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace Zenith.NET;

internal static class CompileShaders
{
    private const uint BlobMagic = 0x4448535Au;
    private const uint BlobVersion = 1u;
    private const string BlobFileName = "shaders.blob";
    private const string EmbeddedResourceInclude = $@"Shaders\{BlobFileName}";

    private static void Main(string[] args)
    {
        string sourcesDirectory = Path.Combine(GetRootDirectory(), "sources");
        foreach (string projectFile in Directory.EnumerateFiles(sourcesDirectory, "*.csproj", SearchOption.AllDirectories).OrderBy(static path => path, StringComparer.Ordinal))
        {
            string projectDirectory = Path.GetDirectoryName(projectFile)!;
            string projectName = Path.GetFileNameWithoutExtension(projectFile);
            string shadersDirectory = Path.Combine(projectDirectory, "Shaders");

            string configPath = Path.Combine(shadersDirectory, "shaders.json");
            if (!File.Exists(configPath))
            {
                continue;
            }

            if (args.Length is not 0 && !MatchesFilter(args, projectName, configPath))
            {
                continue;
            }

            EnsureEmbeddedResource(projectFile, projectName);

            string rootNamespace = GetRootNamespace(projectFile, projectName);
            TargetConfig[] targets = JsonSerializer.Deserialize(File.ReadAllText(configPath), ShaderConfigJsonContext.Default.TargetConfigArray) ?? [];

            ProcessProject(projectName, projectDirectory, shadersDirectory, rootNamespace, targets);
        }
    }

    private static string GetRootDirectory([CallerFilePath] string filePath = "")
    {
        return Path.GetDirectoryName(filePath)!;
    }

    private static bool MatchesFilter(string[] filters, string projectName, string configPath)
    {
        foreach (string filter in filters)
        {
            if (projectName.Contains(filter, StringComparison.OrdinalIgnoreCase) || configPath.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureEmbeddedResource(string projectFile, string projectName)
    {
        XDocument document = XDocument.Load(projectFile);
        foreach (XElement element in document.Root?.Elements("ItemGroup").Elements("EmbeddedResource") ?? [])
        {
            if (string.Equals(element.Attribute("Include")?.Value.Replace('/', '\\'), EmbeddedResourceInclude, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        string content = File.ReadAllText(projectFile).ReplaceLineEndings("\n");
        int index = content.IndexOf("    <Import ", StringComparison.Ordinal);
        if (index < 0)
        {
            index = content.LastIndexOf("</Project>", StringComparison.Ordinal);
        }

        string itemGroup =
            $"""
                <ItemGroup>
                    <EmbeddedResource Include="{EmbeddedResourceInclude}" />
                </ItemGroup>


            """.ReplaceLineEndings("\n");

        File.WriteAllText(projectFile, content.Insert(index, itemGroup), new UTF8Encoding(true));

        Console.WriteLine($"[{projectName}] updated {Path.GetFileName(projectFile)}");
    }

    private static string GetRootNamespace(string projectFile, string projectName)
    {
        XDocument document = XDocument.Load(projectFile);
        string? rootNamespace = document.Root?.Elements("PropertyGroup").Elements("RootNamespace").FirstOrDefault()?.Value.Trim();

        return string.IsNullOrEmpty(rootNamespace) ? projectName : rootNamespace;
    }

    private static void ProcessProject(string projectName, string projectDirectory, string shadersDirectory, string rootNamespace, TargetConfig[] configs)
    {
        string blobPath = Path.Combine(shadersDirectory, BlobFileName);
        string resourceName = $"{rootNamespace}.Shaders.{BlobFileName}";

        TargetEntry[] targets = new TargetEntry[configs.Length];
        for (int i = 0; i < configs.Length; i++)
        {
            targets[i] = ResolveTarget(projectDirectory, shadersDirectory, rootNamespace, configs[i]);
        }

        Dictionary<string, ShaderBlob> existing = ReadBlob(blobPath);
        Dictionary<string, ShaderBlob> compiled = new(StringComparer.Ordinal);

        foreach (TargetEntry target in targets)
        {
            foreach (ShaderEntry shader in target.Shaders)
            {
                foreach (GraphicsApi graphicsApi in shader.Apis)
                {
                    string key = GetKey(target.Namespace, target.ClassName, graphicsApi, shader.Name);

                    try
                    {
                        ShaderDesc desc = ZenithCompiler.CompileFromFile(graphicsApi, shader.FilePath, shader.EntryPoint, shader.PreprocessorMacros, [shadersDirectory]);
                        compiled[key] = new(desc.EntryPoint, desc.ThreadGroup, desc.Bytecode.Length, Compress(desc.Bytecode));

                        Console.WriteLine($"[{projectName}] compiled {graphicsApi} {shader.Name}");
                    }
                    catch (Exception)
                    {
                        if (existing.TryGetValue(key, out ShaderBlob preserved))
                        {
                            compiled[key] = preserved;

                            Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (preserved)");
                        }
                        else
                        {
                            compiled[key] = new(shader.EntryPoint, default, 0, []);

                            Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (empty)");
                        }
                    }
                }
            }
        }

        Dictionary<string, int> offsets = WriteBlob(blobPath, compiled);

        Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, blobPath).Replace('\\', '/')}");

        foreach (TargetEntry target in targets)
        {
            string generated = GenerateCode(resourceName, target, compiled, offsets);

            Directory.CreateDirectory(Path.GetDirectoryName(target.OutputPath)!);
            File.WriteAllText(target.OutputPath, generated, new UTF8Encoding(true));

            Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, target.OutputPath).Replace('\\', '/')}");
        }
    }

    private static TargetEntry ResolveTarget(string projectDirectory, string shadersDirectory, string rootNamespace, TargetConfig config)
    {
        string outputPath = Path.GetFullPath(Path.Combine(projectDirectory, config.Output));
        string className = string.IsNullOrWhiteSpace(config.ClassName) ? InferClassName(outputPath) : config.ClassName;
        string @namespace = string.IsNullOrWhiteSpace(config.Namespace) ? InferNamespace(projectDirectory, outputPath, rootNamespace) : config.Namespace;
        string accessibility = string.IsNullOrWhiteSpace(config.Accessibility) ? "internal" : config.Accessibility;
        GraphicsApi[] defaultApis = config.Apis is not null && config.Apis.Length is not 0 ? config.Apis : Enum.GetValues<GraphicsApi>();

        ShaderEntry[] shaders = new ShaderEntry[config.Shaders.Length];
        for (int i = 0; i < shaders.Length; i++)
        {
            ShaderConfig shader = config.Shaders[i];
            string name = string.IsNullOrWhiteSpace(shader.Name) ? shader.EntryPoint : shader.Name;
            string filePath = Path.GetFullPath(Path.Combine(shadersDirectory, shader.File ?? config.File ?? string.Empty));
            GraphicsApi[] apis = [.. (shader.Apis ?? defaultApis).Distinct()];
            Dictionary<string, string>? preprocessorMacros = MergePreprocessorMacros(config.PreprocessorMacros, shader.PreprocessorMacros);

            shaders[i] = new(name, filePath, shader.EntryPoint, apis, preprocessorMacros);
        }

        return new(outputPath, className, @namespace, accessibility, shaders);
    }

    private static string InferClassName(string outputPath)
    {
        string fileName = Path.GetFileName(outputPath);
        int dotIndex = fileName.IndexOf('.', StringComparison.Ordinal);

        return dotIndex > 0 ? fileName[..dotIndex] : Path.GetFileNameWithoutExtension(outputPath);
    }

    private static string InferNamespace(string projectDirectory, string outputPath, string rootNamespace)
    {
        string relativeDirectory = Path.GetRelativePath(projectDirectory, Path.GetDirectoryName(outputPath)!);
        if (relativeDirectory is "." || relativeDirectory.StartsWith("..", StringComparison.Ordinal))
        {
            return rootNamespace;
        }

        string[] segments = relativeDirectory.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);

        return segments.Length is 0 ? rootNamespace : $"{rootNamespace}.{string.Join('.', segments)}";
    }

    private static Dictionary<string, string>? MergePreprocessorMacros(Dictionary<string, string>? baseMacros, Dictionary<string, string>? overrideMacros)
    {
        if (baseMacros is null && overrideMacros is null)
        {
            return null;
        }

        Dictionary<string, string> merged = new(StringComparer.Ordinal);

        if (baseMacros is not null)
        {
            foreach ((string key, string value) in baseMacros)
            {
                merged[key] = value;
            }
        }

        if (overrideMacros is not null)
        {
            foreach ((string key, string value) in overrideMacros)
            {
                merged[key] = value;
            }
        }

        return merged.Count is 0 ? null : merged;
    }

    private static string GetKey(string @namespace, string className, GraphicsApi graphicsApi, string shaderName)
    {
        return $"{@namespace}.{className}:{graphicsApi}:{shaderName}";
    }

    private static byte[] Compress(byte[] bytecode)
    {
        if (bytecode.Length is 0)
        {
            return [];
        }

        byte[] buffer = new byte[BrotliEncoder.GetMaxCompressedLength(bytecode.Length)];
        BrotliEncoder.TryCompress(bytecode, buffer, out int bytesWritten, 11, 24);

        return buffer[..bytesWritten];
    }

    private static Dictionary<string, ShaderBlob> ReadBlob(string blobPath)
    {
        if (!File.Exists(blobPath))
        {
            return [];
        }

        using FileStream stream = File.OpenRead(blobPath);
        if (stream.Length < (sizeof(uint) * 2) + sizeof(int))
        {
            return [];
        }

        using BinaryReader reader = new(stream, Encoding.UTF8, false);
        if (reader.ReadUInt32() != BlobMagic || reader.ReadUInt32() != BlobVersion)
        {
            return [];
        }

        int count = reader.ReadInt32();
        Dictionary<string, ShaderBlob> result = new(count, StringComparer.Ordinal);

        for (int i = 0; i < count; i++)
        {
            string key = reader.ReadString();
            string entryPoint = reader.ReadString();
            ThreadGroup threadGroup = new()
            {
                X = reader.ReadUInt32(),
                Y = reader.ReadUInt32(),
                Z = reader.ReadUInt32()
            };
            int uncompressedSizeInBytes = reader.ReadInt32();
            int compressedSizeInBytes = reader.ReadInt32();
            byte[] compressedBytecode = reader.ReadBytes(compressedSizeInBytes);

            result[key] = new(entryPoint, threadGroup, uncompressedSizeInBytes, compressedBytecode);
        }

        return result;
    }

    private static Dictionary<string, int> WriteBlob(string blobPath, Dictionary<string, ShaderBlob> shaders)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(blobPath)!);

        using FileStream stream = File.Create(blobPath);
        using BinaryWriter writer = new(stream, Encoding.UTF8, false);

        writer.Write(BlobMagic);
        writer.Write(BlobVersion);
        writer.Write(shaders.Count);

        Dictionary<string, int> offsets = new(shaders.Count, StringComparer.Ordinal);

        foreach ((string key, ShaderBlob blob) in shaders)
        {
            writer.Write(key);
            writer.Write(blob.EntryPoint);
            writer.Write(blob.ThreadGroup.X);
            writer.Write(blob.ThreadGroup.Y);
            writer.Write(blob.ThreadGroup.Z);
            writer.Write(blob.UncompressedSizeInBytes);
            writer.Write(blob.CompressedBytecode.Length);
            writer.Flush();

            offsets[key] = blob.CompressedBytecode.Length > 0 ? (int)stream.Position : 0;
            writer.Write(blob.CompressedBytecode);
        }

        return offsets;
    }

    private static string GenerateCode(string resourceName, TargetEntry target, Dictionary<string, ShaderBlob> compiled, Dictionary<string, int> offsets)
    {
        StringBuilder builder = new();

        builder.AppendLine("// <auto-generated/>");
        builder.AppendLine();
        builder.AppendLine("using System.IO.Compression;");

        if (!target.Namespace.StartsWith("Zenith.NET", StringComparison.Ordinal))
        {
            builder.AppendLine("using Zenith.NET;");
        }

        builder.AppendLine();
        builder.AppendLine($"namespace {target.Namespace};");
        builder.AppendLine();
        builder.AppendLine($"{target.Accessibility} partial class {target.ClassName}");
        builder.AppendLine("{");
        builder.AppendLine($"    private const string ResourceName = \"{resourceName}\";");

        foreach (ShaderEntry shader in target.Shaders)
        {
            builder.AppendLine();
            builder.AppendLine($"    public static ShaderDesc {shader.Name}(GraphicsApi graphicsApi)");
            builder.AppendLine("    {");
            builder.AppendLine("        return graphicsApi switch");
            builder.AppendLine("        {");

            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                string key = GetKey(target.Namespace, target.ClassName, graphicsApi, shader.Name);
                ShaderBlob blob = compiled[key];
                if (blob.UncompressedSizeInBytes is 0)
                {
                    continue;
                }

                bool hasThreadGroup = blob.ThreadGroup.X is not 0 || blob.ThreadGroup.Y is not 0 || blob.ThreadGroup.Z is not 0;

                if (hasThreadGroup)
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({offsets[key]}, {blob.UncompressedSizeInBytes}, \"{blob.EntryPoint}\", new()");
                    builder.AppendLine("            {");
                    builder.AppendLine($"                X = {blob.ThreadGroup.X},");
                    builder.AppendLine($"                Y = {blob.ThreadGroup.Y},");
                    builder.AppendLine($"                Z = {blob.ThreadGroup.Z}");
                    builder.AppendLine("            }),");
                }
                else
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({offsets[key]}, {blob.UncompressedSizeInBytes}, \"{blob.EntryPoint}\", default),");
                }
            }

            builder.AppendLine("            _ => default");
            builder.AppendLine("        };");
            builder.AppendLine("    }");
        }

        builder.AppendLine();
        builder.AppendLine(
            $$"""
                private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)
                {
                    using Stream stream = typeof({{target.ClassName}}).Assembly.GetManifestResourceStream(ResourceName)!;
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
            """);
        builder.AppendLine("}");

        return builder.ToString().ReplaceLineEndings("\n");
    }

    private readonly struct TargetEntry(string outputPath, string className, string @namespace, string accessibility, ShaderEntry[] shaders)
    {
        public readonly string OutputPath = outputPath;

        public readonly string ClassName = className;

        public readonly string Namespace = @namespace;

        public readonly string Accessibility = accessibility;

        public readonly ShaderEntry[] Shaders = shaders;
    }

    private readonly struct ShaderEntry(string name, string filePath, string entryPoint, GraphicsApi[] apis, Dictionary<string, string>? preprocessorMacros)
    {
        public readonly string Name = name;

        public readonly string FilePath = filePath;

        public readonly string EntryPoint = entryPoint;

        public readonly GraphicsApi[] Apis = apis;

        public readonly Dictionary<string, string>? PreprocessorMacros = preprocessorMacros;
    }

    private readonly struct ShaderBlob(string entryPoint, ThreadGroup threadGroup, int uncompressedSizeInBytes, byte[] compressedBytecode)
    {
        public readonly string EntryPoint = entryPoint;

        public readonly ThreadGroup ThreadGroup = threadGroup;

        public readonly int UncompressedSizeInBytes = uncompressedSizeInBytes;

        public readonly byte[] CompressedBytecode = compressedBytecode;
    }
}

internal struct TargetConfig
{
    public string? Namespace;

    public string? ClassName;

    public string? Accessibility;

    public string Output;

    public string? File;

    public GraphicsApi[]? Apis;

    public Dictionary<string, string>? PreprocessorMacros;

    public ShaderConfig[] Shaders;
}

internal struct ShaderConfig
{
    public string? Name;

    public string? File;

    public string EntryPoint;

    public GraphicsApi[]? Apis;

    public Dictionary<string, string>? PreprocessorMacros;
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, UseStringEnumConverter = true, IncludeFields = true)]
[JsonSerializable(typeof(TargetConfig[]))]
internal partial class ShaderConfigJsonContext : JsonSerializerContext;
