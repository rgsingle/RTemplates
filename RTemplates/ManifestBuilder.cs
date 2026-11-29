using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RTemplates.Core;

/// <summary>
/// Validates and renders manifest document sets with navigation and reusable definition imports.
/// </summary>
internal static class ManifestBuilder
{
    private const string IndexFileName = "index.md";
    private const string MarkdownPunctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    /// <summary>
    /// Builds every manifest output after all sources parse and render successfully.
    /// </summary>
    public static void Build(string manifestArgument, string outputDirectoryArgument)
    {
        var (manifest, outputContents) = Render(manifestArgument, outputDirectoryArgument);
        foreach (var (path, content) in outputContents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        Console.WriteLine($"Built manifest with {manifest.Documents.Count} documents into {manifest.OutputDirectory}");
    }

    /// <summary>
    /// Validates and renders a manifest without publishing its outputs.
    /// </summary>
    public static void Check(string manifestArgument, string outputDirectoryArgument)
    {
        var (manifest, _) = Render(manifestArgument, outputDirectoryArgument, check: true);
        Console.WriteLine($"Checked manifest with {manifest.Documents.Count} documents for {manifest.OutputDirectory}");
    }

    /// <summary>
    /// Prepares every manifest output in memory before publication.
    /// </summary>
    private static (Manifest Manifest, Dictionary<string, string> OutputContents) Render(
        string manifestArgument, string outputDirectoryArgument, bool check = false)
    {
        var manifestPath = Path.GetFullPath(manifestArgument);
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException($"Manifest file '{manifestArgument}' was not found.", manifestPath);

        var manifest = LoadManifest(manifestPath, outputDirectoryArgument);
        ValidateManifest(manifest);

        var templates = new Dictionary<string, Template>(StringComparer.Ordinal);
        var includedFiles = new HashSet<string>(PathComparer);
        foreach (var document in manifest.Documents)
        {
            Template template;
            try
            {
                template = new Template(
                    document.TemplatePath,
                    manifest.Imports.Concat(document.Imports));
            }
            catch (Exception exception) when (check)
            {
                throw new InvalidOperationException(
                    $"Manifest document at position {document.ManifestPosition} ('{document.TemplatePath}') could not be compiled: {exception.Message}", exception);
            }
            templates.Add(document.OutputPath, template);
            includedFiles.UnionWith(template.IncludedFiles);
        }
        ValidateOutputDependencies(manifest, includedFiles);

        // Defer all filesystem writes until every source has parsed and rendered successfully.
        var renderedDocuments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var document in manifest.Documents)
        {
            try
            {
                var context = JsonContextLoader.Load(
                    document.DataPath,
                    document.HasParameters ? document.Parameters : null);
                renderedDocuments[document.OutputPath] = templates[document.OutputPath].Render(context);
            }
            catch (Exception exception) when (check)
            {
                throw new InvalidOperationException(
                    $"Manifest document at position {document.ManifestPosition} ('{document.TemplatePath}', data '{document.DataPath}') could not be rendered: {exception.Message}", exception);
            }
        }

        var outputContents = new Dictionary<string, string>(PathComparer);
        for (var index = 0; index < manifest.Documents.Count; index++)
        {
            var document = manifest.Documents[index];
            outputContents.Add(
                document.OutputPath,
                AddNavigation(manifest, document, index, renderedDocuments[document.OutputPath]));
        }

        var indexPath = Path.Combine(manifest.OutputDirectory, IndexFileName);
        outputContents.Add(indexPath, RenderIndex(manifest));

        return (manifest, outputContents);
    }

    /// <summary>
    /// Deserializes a manifest and resolves all source, import, parameter, and output fields.
    /// </summary>
    private static Manifest LoadManifest(string manifestPath, string outputDirectoryArgument)
    {
        ManifestDefinition? definition;
        try
        {
            var json = File.ReadAllText(manifestPath);
            using var jsonDocument = JsonDocument.Parse(json);
            RejectDuplicateProperties(jsonDocument.RootElement);
            definition = JsonSerializer.Deserialize<ManifestDefinition>(json);
        }
        catch (JsonException exception)
        {
            throw new JsonException($"Manifest '{manifestPath}' contains invalid JSON or a value with the wrong type: {exception.Message}", exception);
        }

        if (definition == null)
            throw new JsonException("Manifest must contain a top-level object.");
        RejectUnknownProperties(definition);
        if (definition.Documents == null)
            throw new JsonException("Manifest is missing the required 'documents' array.");
        if (definition.Documents.Count == 0)
            throw new JsonException("Manifest property 'documents' must contain at least one document.");

        var manifestDirectory = Path.GetDirectoryName(manifestPath)!;
        var outputDirectory = Path.GetFullPath(outputDirectoryArgument);
        var globalImports = ReadOptionalPaths(
            definition.Imports,
            "imports",
            "manifest",
            path => ResolveSourcePath(manifestDirectory, path));
        var documents = new List<ManifestDocument>();
        for (var position = 0; position < definition.Documents.Count; position++)
        {
            var sourceDocument = definition.Documents[position];
            if (sourceDocument == null)
                throw new JsonException($"Manifest document at position {position} must be an object.");

            var owner = $"document at position {position}";
            var templateArgument = ReadRequiredString(sourceDocument.Template, "template", owner);
            var dataArgument = ReadRequiredString(sourceDocument.Data, "data", owner);
            var outputArgument = ReadRequiredString(sourceDocument.Output, "output", owner);
            var documentImports = ReadOptionalPaths(
                sourceDocument.Imports,
                "imports",
                owner,
                path => ResolveSourcePath(manifestDirectory, path));

            documents.Add(new ManifestDocument(
                ResolveSourcePath(manifestDirectory, templateArgument),
                ResolveSourcePath(manifestDirectory, dataArgument),
                ResolveOutputPath(outputDirectory, outputArgument, position),
                position,
                documentImports,
                sourceDocument.Parameters,
                sourceDocument.Parameters.ValueKind != JsonValueKind.Undefined));
        }

        return new Manifest(outputDirectory, globalImports, documents);
    }

    /// <summary>
    /// Rejects duplicate JSON member names at any nesting level.
    /// </summary>
    private static void RejectDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var propertyNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!propertyNames.Add(property.Name))
                    throw new JsonException($"Duplicate property '{property.Name}' is not allowed.");

                RejectDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
                RejectDuplicateProperties(child);
        }
    }

    /// <summary>
    /// Rejects manifest fields outside the supported root and document schemas.
    /// </summary>
    private static void RejectUnknownProperties(ManifestDefinition definition)
    {
        var unknownRootProperty = definition.UnknownProperties?.Keys.FirstOrDefault();
        if (unknownRootProperty != null)
            throw new JsonException($"Unrecognized manifest property '{unknownRootProperty}'.");

        foreach (var document in definition.Documents ?? Enumerable.Empty<ManifestDocumentDefinition?>())
        {
            var unknownDocumentProperty = document?.UnknownProperties?.Keys.FirstOrDefault();
            if (unknownDocumentProperty != null)
                throw new JsonException($"Unrecognized manifest document property '{unknownDocumentProperty}'.");
        }
    }

    /// <summary>
    /// Validates source availability, output uniqueness, and source/output path separation.
    /// </summary>
    private static void ValidateManifest(Manifest manifest)
    {
        foreach (var import in manifest.Imports.Concat(manifest.Documents.SelectMany(document => document.Imports)))
        {
            if (!File.Exists(import))
                throw new FileNotFoundException($"Manifest definition import was not found: '{import}'.");
        }

        foreach (var document in manifest.Documents)
        {
            if (!File.Exists(document.TemplatePath))
                throw new FileNotFoundException($"Template for manifest document at position {document.ManifestPosition} was not found: '{document.TemplatePath}'.");
            if (!File.Exists(document.DataPath))
                throw new FileNotFoundException($"Data file for manifest document at position {document.ManifestPosition} was not found: '{document.DataPath}'.");
        }

        var outputPaths = new HashSet<string>(PathComparer);
        var indexPath = Path.Combine(manifest.OutputDirectory, IndexFileName);
        outputPaths.Add(indexPath);
        foreach (var document in manifest.Documents)
        {
            if (!outputPaths.Add(document.OutputPath))
                throw new ArgumentException($"Duplicate output path '{document.OutputPath}'. Each document and the manifest index need unique output paths.");
        }
        var sourcePaths = manifest.Documents
            .SelectMany(document => new[] { document.TemplatePath, document.DataPath })
            .Concat(manifest.Imports)
            .Concat(manifest.Documents.SelectMany(document => document.Imports))
            .ToArray();

        ValidateNoOverlappingPaths(outputPaths, sourcePaths, "manifest source files");
    }

    /// <summary>
    /// Prevents outputs from overwriting include or definition dependencies discovered while parsing.
    /// </summary>
    private static void ValidateOutputDependencies(Manifest manifest, HashSet<string> includedFiles)
    {
        var outputPaths = manifest.Documents
            .Select(document => document.OutputPath)
            .Append(Path.Combine(manifest.OutputDirectory, IndexFileName))
            .ToArray();
        ValidateNoOverlappingPaths(outputPaths, includedFiles, "template dependencies");
    }

    /// <summary>
    /// Rejects output/output and output/dependency path overlaps, including file-directory conflicts.
    /// </summary>
    private static void ValidateNoOverlappingPaths(
        IReadOnlyCollection<string> outputPaths,
        IEnumerable<string> dependencyPaths,
        string conflictDescription)
    {
        var outputs = outputPaths.ToArray();
        for (var index = 0; index < outputs.Length; index++)
        {
            for (var otherIndex = index + 1; otherIndex < outputs.Length; otherIndex++)
            {
                if (PathsOverlap(outputs[index], outputs[otherIndex]))
                    throw new ArgumentException($"Conflicting output paths '{outputs[index]}' and '{outputs[otherIndex]}' overlap as files and directories.");
            }
        }

        foreach (var dependencyPath in dependencyPaths)
        {
            foreach (var outputPath in outputs)
            {
                if (PathsOverlap(outputPath, dependencyPath))
                    throw new ArgumentException($"Output path '{outputPath}' conflicts with {conflictDescription} at '{dependencyPath}'.");
            }
        }
    }

    /// <summary>
    /// Determines whether two paths identify the same location or an ancestor/descendant pair.
    /// </summary>
    private static bool PathsOverlap(string firstPath, string secondPath)
    {
        if (PathComparer.Equals(firstPath, secondPath))
            return true;

        return IsAncestorPath(firstPath, secondPath) || IsAncestorPath(secondPath, firstPath);
    }

    /// <summary>
    /// Checks whether one normalized path is an ancestor of another using platform casing rules.
    /// </summary>
    private static bool IsAncestorPath(string possibleAncestor, string path)
    {
        var prefix = Path.EndsInDirectorySeparator(possibleAncestor)
            ? possibleAncestor
            : possibleAncestor + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal);
    }

    /// <summary>
    /// Renders the generated document index in manifest array order.
    /// </summary>
    private static string RenderIndex(Manifest manifest)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Documents");
        builder.AppendLine();

        foreach (var document in manifest.Documents)
        {
            builder.Append("- [")
                .Append(EscapeMarkdownText(document.Label))
                .Append("](")
                .Append(GetRelativeLink(Path.Combine(manifest.OutputDirectory, IndexFileName), document.OutputPath))
                .AppendLine(")");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Adds breadcrumb and previous/next links around rendered document content.
    /// </summary>
    private static string AddNavigation(
        Manifest manifest,
        ManifestDocument document,
        int documentIndex,
        string content)
    {
        var builder = new StringBuilder();
        builder.Append('[')
            .Append(IndexFileName)
            .Append("](")
            .Append(GetRelativeLink(document.OutputPath, Path.Combine(manifest.OutputDirectory, IndexFileName)))
            .Append(") / ")
            .AppendLine(EscapeMarkdownText(document.Label));
        builder.AppendLine();
        builder.AppendLine(content);
        builder.AppendLine();

        var navigation = new List<string>();
        if (documentIndex > 0)
        {
            var previous = manifest.Documents[documentIndex - 1];
            navigation.Add($"[← Previous: {EscapeMarkdownText(previous.Label)}]({GetRelativeLink(document.OutputPath, previous.OutputPath)})");
        }
        navigation.Add($"[Back to {IndexFileName}]({GetRelativeLink(document.OutputPath, Path.Combine(manifest.OutputDirectory, IndexFileName))})");
        if (documentIndex + 1 < manifest.Documents.Count)
        {
            var next = manifest.Documents[documentIndex + 1];
            navigation.Add($"[Next: {EscapeMarkdownText(next.Label)} →]({GetRelativeLink(document.OutputPath, next.OutputPath)})");
        }
        builder.AppendLine(string.Join(" · ", navigation));
        return builder.ToString();
    }

    /// <summary>
    /// Builds a relative, URL-escaped link between two output files.
    /// </summary>
    private static string GetRelativeLink(string fromFile, string toFile)
    {
        var relativePath = Path.GetRelativePath(Path.GetDirectoryName(fromFile)!, toFile).Replace('\\', '/');
        return string.Join("/", relativePath.Split('/').Select(segment =>
            segment is "." or ".." ? segment : Uri.EscapeDataString(segment)));
    }

    /// <summary>
    /// Escapes generated labels so filenames remain safe Markdown link text.
    /// </summary>
    private static string EscapeMarkdownText(string value)
    {
        var normalized = string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var escaped = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (MarkdownPunctuation.Contains(character))
                escaped.Append('\\');
            escaped.Append(character);
        }
        return escaped.ToString();
    }

    /// <summary>
    /// Resolves a manifest source path relative to the manifest directory.
    /// </summary>
    private static string ResolveSourcePath(string manifestDirectory, string path) =>
        Path.GetFullPath(path, manifestDirectory);

    /// <summary>
    /// Resolves and constrains a relative output path to the selected publication directory.
    /// </summary>
    private static string ResolveOutputPath(string outputDirectory, string path, int documentPosition)
    {
        if (Path.IsPathRooted(path))
            throw new ArgumentException($"Output path for manifest document at position {documentPosition} must be relative to the output directory.");

        var fullPath = Path.GetFullPath(path, outputDirectory);
        var relativePath = Path.GetRelativePath(outputDirectory, fullPath);
        if (relativePath == "." ||
            relativePath == ".." ||
            relativePath.StartsWith(".." + Path.DirectorySeparatorChar, OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal) ||
            Path.IsPathRooted(relativePath))
            throw new ArgumentException($"Output path for manifest document at position {documentPosition} must stay inside the output directory.");
        return fullPath;
    }

    /// <summary>
    /// Requires a field to contain a non-empty path or identifier string.
    /// </summary>
    private static string ReadRequiredString(string? value, string propertyName, string owner)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new JsonException($"{owner} property '{propertyName}' must be a non-empty string.");
        return value;
    }

    /// <summary>
    /// Reads and resolves an optional manifest import array without accepting malformed elements.
    /// </summary>
    private static IReadOnlyList<string> ReadOptionalPaths(
        JsonElement values,
        string propertyName,
        string owner,
        Func<string, string> resolve)
    {
        if (values.ValueKind == JsonValueKind.Undefined)
            return Array.Empty<string>();
        if (values.ValueKind != JsonValueKind.Array)
            throw new JsonException($"{owner} property '{propertyName}' must be an array of non-empty strings.");

        var paths = new List<string>(values.GetArrayLength());
        var position = 0;
        foreach (var valueElement in values.EnumerateArray())
        {
            if (valueElement.ValueKind != JsonValueKind.String)
                throw new JsonException(
                    $"{owner} property '{propertyName}' at position {position} must be a non-empty string.");

            var value = ReadRequiredString(
                valueElement.GetString(),
                propertyName,
                $"{owner} import at position {position}");
            paths.Add(resolve(value));
            position++;
        }

        return paths;
    }

    /// <summary>
    /// Selects the platform-appropriate case sensitivity for filesystem comparisons.
    /// </summary>
    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    /// Represents a validated manifest and its resolved build inputs.
    /// </summary>
    private sealed record Manifest(
        string OutputDirectory,
        IReadOnlyList<string> Imports,
        List<ManifestDocument> Documents);

    /// <summary>
    /// Defines the strict JSON shape for a manifest root.
    /// </summary>
    private sealed class ManifestDefinition
    {
        /// <summary>
        /// Gets globally imported definition-library paths.
        /// </summary>
        [JsonPropertyName("imports")]
        public JsonElement Imports { get; init; }

        /// <summary>
        /// Gets the ordered document definitions.
        /// </summary>
        [JsonPropertyName("documents")]
        public List<ManifestDocumentDefinition?>? Documents { get; init; }

        /// <summary>
        /// Captures unsupported root fields for explicit rejection.
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? UnknownProperties { get; init; }
    }

    /// <summary>
    /// Defines the strict JSON shape for one manifest document.
    /// </summary>
    private sealed class ManifestDocumentDefinition
    {
        /// <summary>
        /// Gets the entry template path.
        /// </summary>
        [JsonPropertyName("template")]
        public string? Template { get; init; }

        /// <summary>
        /// Gets the JSON data source path.
        /// </summary>
        [JsonPropertyName("data")]
        public string? Data { get; init; }

        /// <summary>
        /// Gets the output path relative to the publication directory.
        /// </summary>
        [JsonPropertyName("output")]
        public string? Output { get; init; }

        /// <summary>
        /// Gets definition libraries imported only for this document.
        /// </summary>
        [JsonPropertyName("imports")]
        public JsonElement Imports { get; init; }

        /// <summary>
        /// Gets optional top-level context values that replace data-file values.
        /// </summary>
        [JsonPropertyName("parameters")]
        public JsonElement Parameters { get; init; }

        /// <summary>
        /// Captures unsupported document fields for explicit rejection.
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? UnknownProperties { get; init; }
    }

    /// <summary>
    /// Stores resolved paths and specialization values for one manifest document.
    /// </summary>
    private sealed record ManifestDocument(
        string TemplatePath,
        string DataPath,
        string OutputPath,
        int ManifestPosition,
        IReadOnlyList<string> Imports,
        JsonElement Parameters,
        bool HasParameters)
    {
        /// <summary>
        /// Gets the generated navigation label derived from the output filename.
        /// </summary>
        public string Label => Path.GetFileNameWithoutExtension(OutputPath);
    }
}
