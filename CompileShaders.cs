#:project sources/Zenith.NET.Compiler/Zenith.NET.Compiler.csproj

using System.Globalization;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Zenith.NET;

internal static partial class CompileShaders
{
    [GeneratedRegex(@"public static ShaderDesc (?<name>\w+)\(GraphicsApi graphicsApi\)\s*\{\s*return graphicsApi switch\s*\{(?<body>.*?)\s*_ => default\s*\};\s*\}", RegexOptions.Singleline)]
    private static partial Regex MethodRegex();

    [GeneratedRegex(@"GraphicsApi\.(?<api>\w+) => LoadShader\((?<offset>\d+), (?<size>\d+), ""[^""]*"", (?:default|new\(\)\s*\{\s*X = (?<x>\d+),\s*Y = (?<y>\d+),\s*Z = (?<z>\d+)\s*\})\),", RegexOptions.Singleline)]
    private static partial Regex CaseRegex();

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

            string rootNamespace = GetRootNamespace(projectFile, projectName);
            string blobPath = Path.Combine(shadersDirectory, "shaders.blob");
            byte[] existingBlob = File.Exists(blobPath) ? File.ReadAllBytes(blobPath) : [];
            TargetConfig[] targets = JsonSerializer.Deserialize(File.ReadAllText(configPath), ShaderConfigJsonContext.Default.TargetConfigArray) ?? [];

            using FileStream blobStream = File.Create(blobPath);
            foreach (TargetConfig target in targets)
            {
                ProcessTarget(projectName, projectDirectory, rootNamespace, existingBlob, blobStream, target);
            }

            Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, blobPath).Replace('\\', '/')}");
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

    private static string GetRootNamespace(string projectFile, string projectName)
    {
        XDocument document = XDocument.Load(projectFile);
        string? rootNamespace = document.Root?.Elements("PropertyGroup").Elements("RootNamespace").FirstOrDefault()?.Value.Trim();

        return string.IsNullOrEmpty(rootNamespace) ? projectName : rootNamespace;
    }

    private static void ProcessTarget(string projectName, string projectDirectory, string rootNamespace, byte[] existingBlob, FileStream blobStream, TargetConfig target)
    {
        string shadersDirectory = Path.Combine(projectDirectory, "Shaders");
        string resourceName = $"{rootNamespace}.Shaders.shaders.blob";
        string outputPath = Path.GetFullPath(Path.Combine(projectDirectory, target.Output));
        string className = string.IsNullOrWhiteSpace(target.ClassName) ? InferClassName(outputPath) : target.ClassName;
        string @namespace = string.IsNullOrWhiteSpace(target.Namespace) ? InferNamespace(projectDirectory, outputPath, rootNamespace) : target.Namespace;
        string accessibility = string.IsNullOrWhiteSpace(target.Accessibility) ? "internal" : target.Accessibility;
        GraphicsApi[] defaultApis = target.Apis is not null && target.Apis.Length is not 0 ? target.Apis : Enum.GetValues<GraphicsApi>();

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

        Dictionary<(GraphicsApi, string), (int SizeInBytes, ThreadGroup ThreadGroup, byte[] CompressedBytecode)> existing = ParseExistingShaders(outputPath, existingBlob);
        Dictionary<(GraphicsApi, string), (int OffsetInBytes, int SizeInBytes, ThreadGroup ThreadGroup)> compiled = [];

        foreach (ShaderEntry shader in shaders)
        {
            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                (GraphicsApi, string) key = (graphicsApi, shader.Name);

                try
                {
                    ShaderDesc desc = ZenithCompiler.CompileFromFile(graphicsApi, shader.FilePath, shader.EntryPoint, shader.PreprocessorMacros, [shadersDirectory]);
                    int offsetInBytes = (int)blobStream.Position;

                    blobStream.Write(Compress(desc.Bytecode));
                    compiled[key] = (offsetInBytes, desc.Bytecode.Length, desc.ThreadGroup);

                    Console.WriteLine($"[{projectName}] compiled {graphicsApi} {shader.Name}");
                }
                catch (Exception)
                {
                    if (existing.TryGetValue(key, out (int SizeInBytes, ThreadGroup ThreadGroup, byte[] CompressedBytecode) preserved))
                    {
                        int offsetInBytes = (int)blobStream.Position;

                        blobStream.Write(preserved.CompressedBytecode);
                        compiled[key] = (offsetInBytes, preserved.SizeInBytes, preserved.ThreadGroup);

                        Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (preserved)");
                    }
                    else
                    {
                        Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (empty)");
                    }
                }
            }
        }

        string generated = GenerateCode(resourceName, @namespace, className, accessibility, shaders, compiled);

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, generated, new UTF8Encoding(true));

        Console.WriteLine($"[{projectName}] wrote {Path.GetRelativePath(projectDirectory, outputPath).Replace('\\', '/')}");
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

    private static Dictionary<(GraphicsApi, string), (int SizeInBytes, ThreadGroup ThreadGroup, byte[] CompressedBytecode)> ParseExistingShaders(string outputPath, byte[] existingBlob)
    {
        if (!File.Exists(outputPath) || existingBlob.Length is 0)
        {
            return [];
        }

        Dictionary<(GraphicsApi, string), (int SizeInBytes, ThreadGroup ThreadGroup, byte[] CompressedBytecode)> result = [];
        string text = File.ReadAllText(outputPath).ReplaceLineEndings("\n");

        foreach (Match methodMatch in MethodRegex().Matches(text))
        {
            string shaderName = methodMatch.Groups["name"].Value;

            foreach (Match caseMatch in CaseRegex().Matches(methodMatch.Groups["body"].Value))
            {
                GraphicsApi graphicsApi = Enum.Parse<GraphicsApi>(caseMatch.Groups["api"].Value);
                int offsetInBytes = int.Parse(caseMatch.Groups["offset"].Value, CultureInfo.InvariantCulture);
                int sizeInBytes = int.Parse(caseMatch.Groups["size"].Value, CultureInfo.InvariantCulture);
                ThreadGroup threadGroup = new()
                {
                    X = caseMatch.Groups["x"].Success ? uint.Parse(caseMatch.Groups["x"].Value, CultureInfo.InvariantCulture) : 0u,
                    Y = caseMatch.Groups["y"].Success ? uint.Parse(caseMatch.Groups["y"].Value, CultureInfo.InvariantCulture) : 0u,
                    Z = caseMatch.Groups["z"].Success ? uint.Parse(caseMatch.Groups["z"].Value, CultureInfo.InvariantCulture) : 0u
                };

                using BrotliDecoder decoder = default;
                decoder.Decompress(existingBlob.AsSpan(offsetInBytes), new byte[sizeInBytes], out int compressedSizeInBytes, out _);

                result[(graphicsApi, shaderName)] = (sizeInBytes, threadGroup, existingBlob[offsetInBytes..(offsetInBytes + compressedSizeInBytes)]);
            }
        }

        return result;
    }

    private static byte[] Compress(byte[] bytecode)
    {
        byte[] buffer = new byte[BrotliEncoder.GetMaxCompressedLength(bytecode.Length)];
        BrotliEncoder.TryCompress(bytecode, buffer, out int bytesWritten, 11, 24);

        return buffer[..bytesWritten];
    }

    private static string GenerateCode(string resourceName, string @namespace, string className, string accessibility, ShaderEntry[] shaders, Dictionary<(GraphicsApi, string), (int OffsetInBytes, int SizeInBytes, ThreadGroup ThreadGroup)> compiled)
    {
        StringBuilder builder = new();

        builder.AppendLine("using System.IO.Compression;");

        if (!@namespace.StartsWith("Zenith.NET", StringComparison.Ordinal))
        {
            builder.AppendLine("using Zenith.NET;");
        }

        builder.AppendLine();
        builder.AppendLine($"namespace {@namespace};");
        builder.AppendLine();
        builder.AppendLine($"{accessibility} partial class {className}");
        builder.AppendLine("{");
        builder.AppendLine($"    private const string ResourceName = \"{resourceName}\";");

        foreach (ShaderEntry shader in shaders)
        {
            builder.AppendLine();
            builder.AppendLine($"    public static ShaderDesc {shader.Name}(GraphicsApi graphicsApi)");
            builder.AppendLine("    {");
            builder.AppendLine("        return graphicsApi switch");
            builder.AppendLine("        {");

            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                if (!compiled.TryGetValue((graphicsApi, shader.Name), out (int OffsetInBytes, int SizeInBytes, ThreadGroup ThreadGroup) entry))
                {
                    continue;
                }

                bool hasThreadGroup = entry.ThreadGroup.X is not 0 || entry.ThreadGroup.Y is not 0 || entry.ThreadGroup.Z is not 0;
                if (hasThreadGroup)
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({entry.OffsetInBytes}, {entry.SizeInBytes}, \"{shader.EntryPoint}\", new()");
                    builder.AppendLine("            {");
                    builder.AppendLine($"                X = {entry.ThreadGroup.X},");
                    builder.AppendLine($"                Y = {entry.ThreadGroup.Y},");
                    builder.AppendLine($"                Z = {entry.ThreadGroup.Z}");
                    builder.AppendLine("            }),");
                }
                else
                {
                    builder.AppendLine($"            GraphicsApi.{graphicsApi} => LoadShader({entry.OffsetInBytes}, {entry.SizeInBytes}, \"{shader.EntryPoint}\", default),");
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
                    using Stream stream = typeof({{className}}).Assembly.GetManifestResourceStream(ResourceName)!;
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

    private readonly struct ShaderEntry(string name, string filePath, string entryPoint, GraphicsApi[] apis, Dictionary<string, string>? preprocessorMacros)
    {
        public readonly string Name = name;

        public readonly string FilePath = filePath;

        public readonly string EntryPoint = entryPoint;

        public readonly GraphicsApi[] Apis = apis;

        public readonly Dictionary<string, string>? PreprocessorMacros = preprocessorMacros;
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
