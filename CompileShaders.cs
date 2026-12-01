#:project sources/Zenith.NET.Compiler/Zenith.NET.Compiler.csproj

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Zenith.NET;

internal static partial class CompileShaders
{
    private const int BytesPerLine = 16;

    [GeneratedRegex(@"private static readonly ShaderDesc (?<field>\w+) = new\(\)\s*\{\s*Bytecode =(?<bytes>.*?),\s*EntryPoint = ""(?<entryPoint>[^""]*)""(?:\s*,\s*ThreadGroup = new\(\)\s*\{\s*X = (?<x>\d+),\s*Y = (?<y>\d+),\s*Z = (?<z>\d+)\s*\})?\s*\};", RegexOptions.Singleline)]
    private static partial Regex FieldRegex();

    [GeneratedRegex(@"0x([0-9A-Fa-f]{2})")]
    private static partial Regex HexByteRegex();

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
            TargetConfig[] targets = JsonSerializer.Deserialize(File.ReadAllText(configPath), ShaderConfigJsonContext.Default.TargetConfigArray) ?? [];
            foreach (TargetConfig target in targets)
            {
                ProcessTarget(projectName, projectDirectory, shadersDirectory, rootNamespace, target);
            }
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

    private static void ProcessTarget(string projectName, string projectDirectory, string shadersDirectory, string rootNamespace, TargetConfig target)
    {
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

        Dictionary<string, ShaderDesc> existing = ParseExistingShaders(outputPath);
        Dictionary<string, ShaderDesc> compiled = new(StringComparer.Ordinal);

        foreach (ShaderEntry shader in shaders)
        {
            foreach (GraphicsApi graphicsApi in shader.Apis)
            {
                string fieldName = $"{graphicsApi}{shader.Name}";

                try
                {
                    compiled[fieldName] = ZenithCompiler.CompileFromFile(graphicsApi, shader.FilePath, shader.EntryPoint, shader.PreprocessorMacros, [shadersDirectory]);

                    Console.WriteLine($"[{projectName}] compiled {graphicsApi} {shader.Name}");
                }
                catch (Exception)
                {
                    if (existing.TryGetValue(fieldName, out ShaderDesc preserved))
                    {
                        compiled[fieldName] = preserved;

                        Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (preserved)");
                    }
                    else
                    {
                        compiled[fieldName] = new()
                        {
                            Bytecode = [],
                            EntryPoint = shader.EntryPoint
                        };

                        Console.WriteLine($"[{projectName}] skipped {graphicsApi} {shader.Name} (empty)");
                    }
                }
            }
        }

        string generated = GenerateCode(@namespace, className, accessibility, shaders, compiled);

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

    private static Dictionary<string, ShaderDesc> ParseExistingShaders(string outputPath)
    {
        if (!File.Exists(outputPath))
        {
            return [];
        }

        Dictionary<string, ShaderDesc> result = new(StringComparer.Ordinal);

        string text = File.ReadAllText(outputPath).ReplaceLineEndings("\n");
        foreach (Match match in FieldRegex().Matches(text))
        {
            string field = match.Groups["field"].Value;
            string entryPoint = match.Groups["entryPoint"].Value;
            string bytesSection = match.Groups["bytes"].Value;
            uint x = match.Groups["x"].Success ? uint.Parse(match.Groups["x"].Value, CultureInfo.InvariantCulture) : 0u;
            uint y = match.Groups["y"].Success ? uint.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture) : 0u;
            uint z = match.Groups["z"].Success ? uint.Parse(match.Groups["z"].Value, CultureInfo.InvariantCulture) : 0u;

            List<byte> bytes = [];
            foreach (Match hexMatch in HexByteRegex().Matches(bytesSection))
            {
                bytes.Add(byte.Parse(hexMatch.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
            }

            result[field] = new()
            {
                Bytecode = [.. bytes],
                EntryPoint = entryPoint,
                ThreadGroup = new()
                {
                    X = x,
                    Y = y,
                    Z = z
                }
            };
        }

        return result;
    }

    private static string GenerateCode(string @namespace, string className, string accessibility, ShaderEntry[] shaders, Dictionary<string, ShaderDesc> compiled)
    {
        StringBuilder builder = new();

        if (!@namespace.StartsWith("Zenith.NET", StringComparison.Ordinal))
        {
            builder.AppendLine("using Zenith.NET;");
            builder.AppendLine();
        }

        builder.AppendLine($"namespace {@namespace};");
        builder.AppendLine();
        builder.AppendLine($"{accessibility} partial class {className}");
        builder.AppendLine("{");

        bool hasMember = false;

        foreach (GraphicsApi graphicsApi in Enum.GetValues<GraphicsApi>())
        {
            foreach (ShaderEntry shader in shaders)
            {
                if (!shader.Apis.Contains(graphicsApi))
                {
                    continue;
                }

                if (hasMember)
                {
                    builder.AppendLine();
                }

                string fieldName = $"{graphicsApi}{shader.Name}";
                AppendShaderDesc(builder, fieldName, compiled[fieldName]);
                hasMember = true;
            }
        }

        foreach (ShaderEntry shader in shaders)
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
                builder.AppendLine($"            GraphicsApi.{graphicsApi} => {graphicsApi}{shader.Name},");
            }

            builder.AppendLine("            _ => default");
            builder.AppendLine("        };");
            builder.AppendLine("    }");

            hasMember = true;
        }

        builder.AppendLine("}");

        return builder.ToString().ReplaceLineEndings("\n");
    }

    private static void AppendShaderDesc(StringBuilder builder, string fieldName, ShaderDesc shaderDesc)
    {
        bool hasThreadGroup = shaderDesc.ThreadGroup.X is not 0 || shaderDesc.ThreadGroup.Y is not 0 || shaderDesc.ThreadGroup.Z is not 0;

        builder.AppendLine($"    private static readonly ShaderDesc {fieldName} = new()");
        builder.AppendLine("    {");

        AppendBytecode(builder, shaderDesc.Bytecode);

        if (hasThreadGroup)
        {
            builder.AppendLine($"        EntryPoint = \"{shaderDesc.EntryPoint}\",");
            builder.AppendLine("        ThreadGroup = new()");
            builder.AppendLine("        {");
            builder.AppendLine($"            X = {shaderDesc.ThreadGroup.X},");
            builder.AppendLine($"            Y = {shaderDesc.ThreadGroup.Y},");
            builder.AppendLine($"            Z = {shaderDesc.ThreadGroup.Z}");
            builder.AppendLine("        }");
        }
        else
        {
            builder.AppendLine($"        EntryPoint = \"{shaderDesc.EntryPoint}\"");
        }

        builder.AppendLine("    };");
    }

    private static void AppendBytecode(StringBuilder builder, byte[] bytecode)
    {
        if (bytecode.Length is 0)
        {
            builder.AppendLine("        Bytecode = [],");

            return;
        }

        builder.AppendLine("        Bytecode =");
        builder.AppendLine("        [");

        for (int i = 0; i < bytecode.Length; i += BytesPerLine)
        {
            int count = Math.Min(BytesPerLine, bytecode.Length - i);

            builder.Append("            ");

            for (int j = 0; j < count; j++)
            {
                if (j > 0)
                {
                    builder.Append(", ");
                }

                builder.Append("0x");
                builder.Append(bytecode[i + j].ToString("X2", CultureInfo.InvariantCulture));
            }

            if (i + count < bytecode.Length)
            {
                builder.Append(',');
            }

            builder.AppendLine();
        }

        builder.AppendLine("        ],");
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
