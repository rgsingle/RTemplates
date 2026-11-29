using System.Text;
using System.Text.Json;
using RTemplates.Core;

internal static class ManifestBuilder
{
    private const string IndexFileName = "index.md";
    private const string MarkdownPunctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    public static void Build(string manifestArgument)
    {
        var manifestPath = Path.GetFullPath(manifestArgument);
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException($"Manifest file '{manifestArgument}' was not found.", manifestPath);

        var manifest = LoadManifest(manifestPath);
        ValidateManifest(manifest);

        // Defer all filesystem writes until every source has parsed and rendered successfully.
        var renderedDocuments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var document in manifest.Documents)
        {
            var context = JsonContextLoader.Load(document.DataPath);
            renderedDocuments[document.OutputPath] = new Template(document.TemplatePath).Render(context);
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

        foreach (var (path, content) in outputContents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        Console.WriteLine($"Built manifest with {manifest.Documents.Count} documents into {manifest.OutputDirectory}");
    }

    private static Manifest LoadManifest(string manifestPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Manifest must contain a top-level object.");

        var outputDirectoryArgument = ReadRequiredString(root, "outputDirectory", "manifest");
        var documentsElement = GetRequiredProperty(root, "documents", "manifest");
        if (documentsElement.ValueKind != JsonValueKind.Array)
            throw new JsonException("Manifest property 'documents' must be an array.");

        var manifestDirectory = Path.GetDirectoryName(manifestPath)!;
        var outputDirectory = Path.GetFullPath(outputDirectoryArgument, manifestDirectory);
        var documents = new List<ManifestDocument>();
        var position = 0;
        foreach (var element in documentsElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
                throw new JsonException($"Manifest document at position {position} must be an object.");

            var owner = $"document at position {position}";
            var templateArgument = ReadRequiredString(element, "template", owner);
            var dataArgument = ReadRequiredString(element, "data", owner);
            var outputArgument = ReadRequiredString(element, "output", owner);

            documents.Add(new ManifestDocument(
                ResolveSourcePath(manifestDirectory, templateArgument),
                ResolveSourcePath(manifestDirectory, dataArgument),
                ResolveOutputPath(outputDirectory, outputArgument, position),
                position++));
        }

        if (documents.Count == 0)
            throw new JsonException("Manifest property 'documents' must contain at least one document.");

        return new Manifest(outputDirectory, documents);
    }

    private static void ValidateManifest(Manifest manifest)
    {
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
            .ToHashSet(PathComparer);
        foreach (var outputPath in outputPaths)
        {
            if (sourcePaths.Contains(outputPath))
                throw new ArgumentException($"Output path '{outputPath}' must not overwrite a manifest template or data file.");
        }
    }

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

    private static string GetRelativeLink(string fromFile, string toFile)
    {
        var relativePath = Path.GetRelativePath(Path.GetDirectoryName(fromFile)!, toFile).Replace('\\', '/');
        return string.Join("/", relativePath.Split('/').Select(segment =>
            segment is "." or ".." ? segment : Uri.EscapeDataString(segment)));
    }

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

    private static string ResolveSourcePath(string manifestDirectory, string path) =>
        Path.GetFullPath(path, manifestDirectory);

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

    private static string ReadRequiredString(JsonElement element, string propertyName, string owner)
    {
        var property = GetRequiredProperty(element, propertyName, owner);
        if (property.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(property.GetString()))
            throw new JsonException($"{owner} property '{propertyName}' must be a non-empty string.");
        return property.GetString()!;
    }

    private static JsonElement GetRequiredProperty(JsonElement element, string propertyName, string owner)
    {
        if (!element.TryGetProperty(propertyName, out var property))
            throw new JsonException($"{owner} is missing required property '{propertyName}'.");
        return property;
    }

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private sealed record Manifest(string OutputDirectory, List<ManifestDocument> Documents);

    private sealed record ManifestDocument(
        string TemplatePath,
        string DataPath,
        string OutputPath,
        int ManifestPosition)
    {
        public string Label => Path.GetFileNameWithoutExtension(OutputPath);
    }
}
