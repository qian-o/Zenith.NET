#:project sources/Zenith.NET.Compiler/Zenith.NET.Compiler.csproj

using System.Buffers;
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
    private const string ConfigFileName = "shaders.json";
    private const string BlobFileName = "shaders.blob";
    private const string EmbeddedResourceInclude = $@"Shaders\{BlobFileName}";
    private const int BrotliQuality = 11;
    private const int BrotliWindow = 24;

    private static readonly GraphicsApi[] AllApis = Enum.GetValues<GraphicsApi>();
    private static readonly UTF8Encoding Utf8Bom = new(true);

    private static void Main(string[] args)
    {
        string sourcesDirectory = Path.Combine(GetRootDirectory(), "sources");
        foreach (string projectFile in Directory.EnumerateFiles(sourcesDirectory, "*.csproj", SearchOption.AllDirectories).OrderBy(static path => path, StringComparer.Ordinal))
        {
            string projectDirectory = Path.GetDirectoryName(projectFile)!;
            string projectName = Path.GetFileNameWithoutExtension(projectFile);
            string shadersDirectory = Path.Combine(projectDirectory, "Shaders");

            string configPath = Path.Combine(shadersDirectory, ConfigFileName);
            if (!File.Exists(configPath))
            {
                continue;
            }

            if (args.Length is not 0 && !MatchesFilter(args, projectName, configPath))
            {
                continue;
            }

            string rootNamespace = PrepareProject(projectFile, projectName);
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

    private static string PrepareProject(string projectFile, string projectName)
    {
        XDocument document = XDocument.Load(projectFile);
        string? configuredNamespace = document.Root?.Elements("PropertyGroup").Elements("RootNamespace").FirstOrDefault()?.Value.Trim();
        string rootNamespace = string.IsNullOrEmpty(configuredNamespace) ? projectName : configuredNamespace;

        foreach (XElement element in document.Root?.Elements("ItemGroup").Elements("EmbeddedResource") ?? [])
        {
            if (element.Attribute("Include")?.Value.Replace('/', '\\') is string include && include.Equals(EmbeddedResourceInclude, StringComparison.OrdinalIgnoreCase))
            {
                return rootNamespace;
            }
        }

        string content = File.ReadAllText(projectFile).ReplaceLineEndings("\n");
        int insertIndex = content.IndexOf("    <Import ", StringComparison.Ordinal);
        if (insertIndex < 0)
        {
            insertIndex = content.LastIndexOf("</Project>", StringComparison.Ordinal);
        }

        string prefix = insertIndex > 0 && content[insertIndex - 1] == '\n' && (insertIndex < 2 || content[insertIndex - 2] != '\n') ? "\n" : string.Empty;
        string itemGroup = $"{prefix}    <ItemGroup>\n        <EmbeddedResource Include=\"{EmbeddedResourceInclude}\" />\n    </ItemGroup>\n\n";

        File.WriteAllText(projectFile, content.Insert(insertIndex, itemGroup), Utf8Bom);

        Console.WriteLine($"[{projectName}] updated {Path.GetFileName(projectFile)}");

        return rootNamespace;
    }

    private static void ProcessProject(string projectName, string projectDirectory, string shadersDirectory, string rootNamespace, TargetConfig[] targets)
    {
        string blobPath = Path.Combine(shadersDirectory, BlobFileName);
        string resourceName = $"{rootNamespace}.Shaders.{BlobFileName}";
        Dictionary<string, CompiledShader> existing = ReadExistingShaders(blobPath);

        TargetEntry[] resolvedTargets = new TargetEntry[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            resolvedTargets[i] = ResolveTarget(projectDirectory, shadersDirectory, rootNamespace, targets[i]);
        }

        List<CompiledShader> entriesList = [];
        List<byte[]?> rawBytecodes = [];

        foreach (TargetEntry target in resolvedTargets)
        {
            foreach (GraphicsApi graphicsApi in AllApis)
            {
                foreach (ShaderEntry shader in target.Shaders)
                {
                    if (!shader.Apis.Contains(graphicsApi))
                    {
                        continue;
                    }

                    string key = GetEntryKey(target.Namespace, target.ClassName, graphicsApi, shader.Name);

                    try
                    {
                        ShaderDesc desc = ZenithCompiler.CompileFromFile(graphicsApi, shader.FilePath, shader.EntryPoint, shader.PreprocessorMacros, [shadersDirectory]);

                        entriesList.Add(new(key, desc.EntryPoint, desc.ThreadGroup, 0, [], desc.Bytecode.Length));
                        rawBytecodes.Add(desc.Bytecode);

                        Console.WriteLine($"[{projectName}] compiled {graphicsApi} {shader.Name}");
                    }
                    catch (Exception)
                    {
                        if (existing.TryGetValue(key, out CompiledShader preserved))
                        {
                            entriesList.Add(preserved);
                            rawBytecodes.Add(null);

                            Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (preserved)");
                        }
                        else
                        {
                            entriesList.Add(new(key, shader.EntryPoint, default, 0, [], 0));
                            rawBytecodes.Add(null);

                            Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (empty)");
                        }
                    }
                }
            }
        }

        CompiledShader[] entries = [.. entriesList];
        Parallel.For(0, entries.Length, index =>
        {
            if (rawBytecodes[index] is byte[] bytecode)
            {
                entries[index].CompressedBytecode = CompressBytecode(bytecode);
            }
        });

        WriteShadersBlob(blobPath, entries);

        Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, blobPath).Replace('\\', '/')}");

        Dictionary<string, CompiledShader> compiled = new(entries.Length, StringComparer.Ordinal);
        foreach (CompiledShader entry in entries)
        {
            compiled[entry.Key] = entry;
        }

        foreach (TargetEntry target in resolvedTargets)
        {
            string generated = GenerateCode(resourceName, target, compiled);

            Directory.CreateDirectory(Path.GetDirectoryName(target.OutputPath)!);
            File.WriteAllText(target.OutputPath, generated, Utf8Bom);

            Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, target.OutputPath).Replace('\\', '/')}");
        }
    }

    private static TargetEntry ResolveTarget(string projectDirectory, string shadersDirectory, string rootNamespace, TargetConfig target)
    {
        string outputPath = Path.GetFullPath(Path.Combine(projectDirectory, target.Output));
        string className = string.IsNullOrWhiteSpace(target.ClassName) ? InferClassName(outputPath) : target.ClassName;
        string @namespace = string.IsNullOrWhiteSpace(target.Namespace) ? InferNamespace(projectDirectory, outputPath, rootNamespace) : target.Namespace;
        string accessibility = string.IsNullOrWhiteSpace(target.Accessibility) ? "internal" : target.Accessibility;
        GraphicsApi[] defaultApis = target.Apis is not null && target.Apis.Length is not 0 ? target.Apis : AllApis;

        ShaderEntry[] shaders = new ShaderEntry[target.Shaders.Length];
        for (int i = 0; i < shaders.Length; i++)
        {
            ShaderConfig shader = target.Shaders[i];
            string name = string.IsNullOrWhiteSpace(shader.Name) ? shader.EntryPoint : shader.Name;
            string filePath = Path.GetFullPath(Path.Combine(shadersDirectory, shader.File ?? target.File ?? string.Empty));
            GraphicsApi[] apis = [.. (shader.Apis ?? defaultApis).Distinct()];
            Dictionary<string, string>? preprocessorMacros = MergePreprocessorMacros(target.PreprocessorMacros, shader.PreprocessorMacros);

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

    private static string GetEntryKey(string @namespace, string className, GraphicsApi graphicsApi, string shaderName)
    {
        return $"{@namespace}.{className}:{graphicsApi}:{shaderName}";
    }

    private static Dictionary<string, CompiledShader> ReadExistingShaders(string blobPath)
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

        int entryCount = reader.ReadInt32();
        CompiledShader[] entries = new CompiledShader[entryCount];
        for (int i = 0; i < entryCount; i++)
        {
            string key = reader.ReadString();
            string entryPoint = reader.ReadString();
            ThreadGroup threadGroup = new()
            {
                X = reader.ReadUInt32(),
                Y = reader.ReadUInt32(),
                Z = reader.ReadUInt32()
            };
            int offsetInBytes = reader.ReadInt32();
            int compressedSizeInBytes = reader.ReadInt32();
            int uncompressedSizeInBytes = reader.ReadInt32();

            entries[i] = new(key, entryPoint, threadGroup, offsetInBytes, new byte[compressedSizeInBytes], uncompressedSizeInBytes);
        }

        Dictionary<string, CompiledShader> result = new(entryCount, StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++)
        {
            ref CompiledShader entry = ref entries[i];

            if (entry.CompressedBytecode.Length > 0)
            {
                stream.Position = entry.OffsetInBytes;
                stream.ReadExactly(entry.CompressedBytecode);
            }

            entry.OffsetInBytes = 0;
            result[entry.Key] = entry;
        }

        return result;
    }

    private static byte[] CompressBytecode(byte[] bytecode)
    {
        if (bytecode.Length is 0)
        {
            return [];
        }

        byte[] buffer = ArrayPool<byte>.Shared.Rent(BrotliEncoder.GetMaxCompressedLength(bytecode.Length));
        try
        {
            BrotliEncoder.TryCompress(bytecode, buffer, out int bytesWritten, BrotliQuality, BrotliWindow);

            return buffer.AsSpan(0, bytesWritten).ToArray();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static void WriteShadersBlob(string blobPath, Span<CompiledShader> entries)
    {
        int currentOffset = MeasureHeaderAndIndexSize(entries);
        for (int i = 0; i < entries.Length; i++)
        {
            ref CompiledShader entry = ref entries[i];

            if (entry.CompressedBytecode.Length is 0)
            {
                entry.OffsetInBytes = 0;
            }
            else
            {
                entry.OffsetInBytes = currentOffset;
                currentOffset += entry.CompressedBytecode.Length;
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(blobPath)!);

        using FileStream stream = File.Create(blobPath);
        using BinaryWriter writer = new(stream, Encoding.UTF8, false);

        WriteHeaderAndIndex(writer, entries);

        foreach (CompiledShader entry in entries)
        {
            if (entry.CompressedBytecode.Length > 0)
            {
                writer.Write(entry.CompressedBytecode);
            }
        }
    }

    private static int MeasureHeaderAndIndexSize(ReadOnlySpan<CompiledShader> entries)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream, Encoding.UTF8, true);

        WriteHeaderAndIndex(writer, entries);
        writer.Flush();

        return (int)stream.Length;
    }

    private static void WriteHeaderAndIndex(BinaryWriter writer, ReadOnlySpan<CompiledShader> entries)
    {
        writer.Write(BlobMagic);
        writer.Write(BlobVersion);
        writer.Write(entries.Length);

        foreach (CompiledShader entry in entries)
        {
            writer.Write(entry.Key);
            writer.Write(entry.EntryPoint);
            writer.Write(entry.ThreadGroup.X);
            writer.Write(entry.ThreadGroup.Y);
            writer.Write(entry.ThreadGroup.Z);
            writer.Write(entry.OffsetInBytes);
            writer.Write(entry.CompressedBytecode.Length);
            writer.Write(entry.UncompressedSizeInBytes);
        }
    }

    private static bool HasLoadedShader(TargetEntry target, Dictionary<string, CompiledShader> compiled)
    {
        foreach (ShaderEntry shader in target.Shaders)
        {
            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                if (compiled[GetEntryKey(target.Namespace, target.ClassName, graphicsApi, shader.Name)].UncompressedSizeInBytes > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string GenerateCode(string resourceName, TargetEntry target, Dictionary<string, CompiledShader> compiled)
    {
        StringBuilder builder = new();
        bool hasLoadedShader = HasLoadedShader(target, compiled);
        bool needsZenithUsing = target.Shaders.Length > 0 && !target.Namespace.StartsWith("Zenith.NET", StringComparison.Ordinal);

        builder.AppendLine("// <auto-generated/>");
        builder.AppendLine();

        if (hasLoadedShader || needsZenithUsing)
        {
            if (hasLoadedShader)
            {
                builder.AppendLine("using System.IO.Compression;");
            }

            if (needsZenithUsing)
            {
                builder.AppendLine("using Zenith.NET;");
            }

            builder.AppendLine();
        }

        builder.AppendLine($"namespace {target.Namespace};");
        builder.AppendLine();
        builder.AppendLine($"{target.Accessibility} partial class {target.ClassName}");
        builder.AppendLine("{");

        bool hasMember = false;

        if (hasLoadedShader)
        {
            builder.AppendLine($"    private const string ResourceName = \"{resourceName}\";");
            hasMember = true;
        }

        foreach (ShaderEntry shader in target.Shaders)
        {
            if (hasMember)
            {
                builder.AppendLine();
            }

            builder.AppendLine($"    public static ShaderDesc {shader.Name}(GraphicsApi graphicsApi)");
            builder.AppendLine("    {");
            builder.AppendLine("        return graphicsApi switch");
            builder.AppendLine("        {");

            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                CompiledShader entry = compiled[GetEntryKey(target.Namespace, target.ClassName, graphicsApi, shader.Name)];
                if (entry.UncompressedSizeInBytes is 0)
                {
                    continue;
                }

                bool hasThreadGroup = entry.ThreadGroup.X is not 0 || entry.ThreadGroup.Y is not 0 || entry.ThreadGroup.Z is not 0;

                if (hasThreadGroup)
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({entry.OffsetInBytes}, {entry.UncompressedSizeInBytes}, \"{entry.EntryPoint}\", new()");
                    builder.AppendLine("            {");
                    builder.AppendLine($"                X = {entry.ThreadGroup.X},");
                    builder.AppendLine($"                Y = {entry.ThreadGroup.Y},");
                    builder.AppendLine($"                Z = {entry.ThreadGroup.Z}");
                    builder.AppendLine("            }),");
                }
                else
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({entry.OffsetInBytes}, {entry.UncompressedSizeInBytes}, \"{entry.EntryPoint}\", default),");
                }
            }

            builder.AppendLine("            _ => default");
            builder.AppendLine("        };");
            builder.AppendLine("    }");

            hasMember = true;
        }

        if (hasLoadedShader)
        {
            builder.AppendLine();

            AppendLoadShaderMethod(builder, target.ClassName);
        }

        builder.AppendLine("}");

        return builder.ToString().ReplaceLineEndings("\n");
    }

    private static void AppendLoadShaderMethod(StringBuilder builder, string className)
    {
        builder.AppendLine("    private static ShaderDesc LoadShader(int offsetInBytes, int sizeInBytes, string entryPoint, ThreadGroup threadGroup)");
        builder.AppendLine("    {");
        builder.AppendLine($"        using Stream stream = typeof({className}).Assembly.GetManifestResourceStream(ResourceName)!;");
        builder.AppendLine("        stream.Position = offsetInBytes;");
        builder.AppendLine();
        builder.AppendLine("        using BrotliStream decompressor = new(stream, CompressionMode.Decompress);");
        builder.AppendLine();
        builder.AppendLine("        byte[] bytecode = new byte[sizeInBytes];");
        builder.AppendLine("        decompressor.ReadExactly(bytecode);");
        builder.AppendLine();
        builder.AppendLine("        return new()");
        builder.AppendLine("        {");
        builder.AppendLine("            Bytecode = bytecode,");
        builder.AppendLine("            EntryPoint = entryPoint,");
        builder.AppendLine("            ThreadGroup = threadGroup");
        builder.AppendLine("        };");
        builder.AppendLine("    }");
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

    private struct CompiledShader(string key, string entryPoint, ThreadGroup threadGroup, int offsetInBytes, byte[] compressedBytecode, int uncompressedSizeInBytes)
    {
        public readonly string Key = key;

        public readonly string EntryPoint = entryPoint;

        public readonly ThreadGroup ThreadGroup = threadGroup;

        public int OffsetInBytes = offsetInBytes;

        public byte[] CompressedBytecode = compressedBytecode;

        public readonly int UncompressedSizeInBytes = uncompressedSizeInBytes;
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
