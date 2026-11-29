using System.Text;
using System.Text.Json;
using RTemplates.Core;

internal static class SuiteBuilder
{
    private const string IndexFileName = "index.md";
    private const string MarkdownPunctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    public static void Build(string manifestArgument)
    {
        var manifestPath = Path.GetFullPath(manifestArgument);
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException($"Suite manifest '{manifestArgument}' was not found.", manifestPath);

        var suite = LoadSuite(manifestPath);
        ValidateSuite(suite);

        // Defer all filesystem writes until every source has parsed and rendered successfully.
        var renderedDocuments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var document in suite.Documents)
        {
            var context = JsonContextLoader.Load(document.DataPath);
            renderedDocuments[document.Id] = new Template(document.TemplatePath).Render(context);
        }

        var childrenByParent = GroupDocumentsByParent(suite.Documents);
        // Order is local to siblings; preorder keeps each parent before its descendants.
        var orderedDocuments = FlattenHierarchy(childrenByParent);
        var outputContents = new Dictionary<string, string>(PathComparer);
        for (var index = 0; index < orderedDocuments.Length; index++)
        {
            var document = orderedDocuments[index];
            outputContents.Add(
                document.OutputPath,
                AddNavigation(suite, document, orderedDocuments, index, renderedDocuments[document.Id]));
        }

        var indexPath = Path.Combine(suite.OutputDirectory, IndexFileName);
        outputContents.Add(indexPath, RenderIndex(suite, childrenByParent));

        foreach (var (path, content) in outputContents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        Console.WriteLine($"Built suite '{suite.Title}' with {suite.Documents.Count} documents into {suite.OutputDirectory}");
    }

    private static Suite LoadSuite(string manifestPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Suite manifest must contain a top-level object.");

        var title = ReadRequiredString(root, "title", "suite");
        var outputDirectoryArgument = ReadRequiredString(root, "outputDirectory", "suite");
        var documentsElement = GetRequiredProperty(root, "documents", "suite");
        if (documentsElement.ValueKind != JsonValueKind.Array)
            throw new JsonException("Suite property 'documents' must be an array.");

        var manifestDirectory = Path.GetDirectoryName(manifestPath)!;
        var outputDirectory = Path.GetFullPath(outputDirectoryArgument, manifestDirectory);
        var documents = new List<SuiteDocument>();
        var position = 0;
        foreach (var element in documentsElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
                throw new JsonException($"Suite document at position {position} must be an object.");

            var id = ReadRequiredString(element, "id", $"document at position {position}");
            var docTitle = ReadRequiredString(element, "title", $"document '{id}'");
            var templateArgument = ReadRequiredString(element, "template", $"document '{id}'");
            var dataArgument = ReadRequiredString(element, "data", $"document '{id}'");
            var outputArgument = ReadRequiredString(element, "output", $"document '{id}'");
            var orderElement = GetRequiredProperty(element, "order", $"document '{id}'");
            if (orderElement.ValueKind != JsonValueKind.Number || !orderElement.TryGetInt32(out var order))
                throw new JsonException($"Document '{id}' property 'order' must be a 32-bit integer.");

            string? parentId = null;
            if (element.TryGetProperty("parentId", out var parentElement) &&
                parentElement.ValueKind != JsonValueKind.Null)
            {
                if (parentElement.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(parentElement.GetString()))
                    throw new JsonException($"Document '{id}' property 'parentId' must be a non-empty string or null.");
                parentId = parentElement.GetString();
            }

            documents.Add(new SuiteDocument(
                id,
                docTitle,
                ResolveSourcePath(manifestDirectory, templateArgument),
                ResolveSourcePath(manifestDirectory, dataArgument),
                ResolveOutputPath(outputDirectory, outputArgument, id),
                parentId,
                order,
                position++));
        }

        if (documents.Count == 0)
            throw new JsonException("Suite property 'documents' must contain at least one document.");

        return new Suite(title, outputDirectory, documents);
    }

    private static void ValidateSuite(Suite suite)
    {
        var documentsById = new Dictionary<string, SuiteDocument>(StringComparer.Ordinal);
        foreach (var document in suite.Documents)
        {
            if (!documentsById.TryAdd(document.Id, document))
                throw new ArgumentException($"Duplicate document id '{document.Id}'. IDs must be unique.");
            if (!File.Exists(document.TemplatePath))
                throw new FileNotFoundException($"Template for document '{document.Id}' was not found: '{document.TemplatePath}'.");
            if (!File.Exists(document.DataPath))
                throw new FileNotFoundException($"Data file for document '{document.Id}' was not found: '{document.DataPath}'.");
        }

        var outputPaths = new HashSet<string>(PathComparer);
        var indexPath = Path.Combine(suite.OutputDirectory, IndexFileName);
        outputPaths.Add(indexPath);
        foreach (var document in suite.Documents)
        {
            if (!outputPaths.Add(document.OutputPath))
                throw new ArgumentException($"Duplicate output path '{document.OutputPath}'. Each document and the suite index need unique output paths.");
        }
        var sourcePaths = suite.Documents
            .SelectMany(document => new[] { document.TemplatePath, document.DataPath })
            .ToHashSet(PathComparer);
        foreach (var outputPath in outputPaths)
        {
            if (sourcePaths.Contains(outputPath))
                throw new ArgumentException($"Output path '{outputPath}' must not overwrite a suite template or data file.");
        }

        foreach (var document in suite.Documents)
        {
            if (document.ParentId != null && !documentsById.ContainsKey(document.ParentId))
                throw new ArgumentException($"Document '{document.Id}' references unknown parent id '{document.ParentId}'.");
        }

        var visited = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        foreach (var document in suite.Documents)
            VisitParentChain(document, documentsById, visited, active);
    }

    private static void VisitParentChain(
        SuiteDocument document,
        IReadOnlyDictionary<string, SuiteDocument> documentsById,
        HashSet<string> visited,
        HashSet<string> active)
    {
        if (visited.Contains(document.Id))
            return;
        if (!active.Add(document.Id))
            throw new ArgumentException($"Parent cycle detected involving document '{document.Id}'.");

        if (document.ParentId != null)
            VisitParentChain(documentsById[document.ParentId], documentsById, visited, active);

        active.Remove(document.Id);
        visited.Add(document.Id);
    }

    private static Dictionary<string, SuiteDocument[]> GroupDocumentsByParent(IEnumerable<SuiteDocument> documents)
    {
        return documents
            .GroupBy(document => document.ParentId ?? string.Empty, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(document => document.Order)
                    .ThenBy(document => document.ManifestPosition)
                    .ToArray(),
                StringComparer.Ordinal);
    }

    private static SuiteDocument[] FlattenHierarchy(
        IReadOnlyDictionary<string, SuiteDocument[]> childrenByParent)
    {
        var orderedDocuments = new List<SuiteDocument>();
        AppendOrderedChildren(childrenByParent, string.Empty, orderedDocuments);
        return orderedDocuments.ToArray();
    }

    private static void AppendOrderedChildren(
        IReadOnlyDictionary<string, SuiteDocument[]> childrenByParent,
        string parentId,
        ICollection<SuiteDocument> orderedDocuments)
    {
        if (!childrenByParent.TryGetValue(parentId, out var children))
            return;

        foreach (var child in children)
        {
            orderedDocuments.Add(child);
            AppendOrderedChildren(childrenByParent, child.Id, orderedDocuments);
        }
    }

    private static string RenderIndex(
        Suite suite,
        IReadOnlyDictionary<string, SuiteDocument[]> childrenByParent)
    {
        var builder = new StringBuilder();
        builder.Append("# ").AppendLine(EscapeMarkdownText(suite.Title));
        builder.AppendLine();

        if (childrenByParent.TryGetValue(string.Empty, out var roots))
        {
            foreach (var root in roots)
                AppendIndexEntry(builder, suite, root, childrenByParent, 0);
        }

        return builder.ToString();
    }

    private static void AppendIndexEntry(
        StringBuilder builder,
        Suite suite,
        SuiteDocument document,
        IReadOnlyDictionary<string, SuiteDocument[]> childrenByParent,
        int depth)
    {
        builder.Append(' ', depth * 2)
            .Append("- [")
            .Append(EscapeMarkdownText(document.Title))
            .Append("](")
            .Append(GetRelativeLink(Path.Combine(suite.OutputDirectory, IndexFileName), document.OutputPath))
            .AppendLine(")");

        if (!childrenByParent.TryGetValue(document.Id, out var children))
            return;
        foreach (var child in children)
            AppendIndexEntry(builder, suite, child, childrenByParent, depth + 1);
    }

    private static string AddNavigation(
        Suite suite,
        SuiteDocument document,
        IReadOnlyList<SuiteDocument> orderedDocuments,
        int documentIndex,
        string content)
    {
        var builder = new StringBuilder();
        var breadcrumb = new List<SuiteDocument>();
        var current = document;
        while (current.ParentId != null)
        {
            current = suite.Documents.Single(candidate => candidate.Id == current.ParentId);
            breadcrumb.Add(current);
        }
        breadcrumb.Reverse();

        builder.Append('[')
            .Append(EscapeMarkdownText(suite.Title))
            .Append("](")
            .Append(GetRelativeLink(document.OutputPath, Path.Combine(suite.OutputDirectory, IndexFileName)))
            .Append(')');
        foreach (var ancestor in breadcrumb)
        {
            builder.Append(" / [")
                .Append(EscapeMarkdownText(ancestor.Title))
                .Append("](")
                .Append(GetRelativeLink(document.OutputPath, ancestor.OutputPath))
                .Append(')');
        }
        builder.Append(" / ").AppendLine(EscapeMarkdownText(document.Title));
        builder.AppendLine();
        builder.AppendLine(content);
        builder.AppendLine();

        var navigation = new List<string>();
        if (documentIndex > 0)
        {
            var previous = orderedDocuments[documentIndex - 1];
            navigation.Add($"[← Previous: {EscapeMarkdownText(previous.Title)}]({GetRelativeLink(document.OutputPath, previous.OutputPath)})");
        }
        navigation.Add($"[Back to {EscapeMarkdownText(suite.Title)}]({GetRelativeLink(document.OutputPath, Path.Combine(suite.OutputDirectory, IndexFileName))})");
        if (documentIndex + 1 < orderedDocuments.Count)
        {
            var next = orderedDocuments[documentIndex + 1];
            navigation.Add($"[Next: {EscapeMarkdownText(next.Title)} →]({GetRelativeLink(document.OutputPath, next.OutputPath)})");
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

    private static string ResolveOutputPath(string outputDirectory, string path, string documentId)
    {
        if (Path.IsPathRooted(path))
            throw new ArgumentException($"Output path for document '{documentId}' must be relative to the suite output directory.");

        var fullPath = Path.GetFullPath(path, outputDirectory);
        var relativePath = Path.GetRelativePath(outputDirectory, fullPath);
        if (relativePath == "." ||
            relativePath == ".." ||
            relativePath.StartsWith(".." + Path.DirectorySeparatorChar, OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal) ||
            Path.IsPathRooted(relativePath))
            throw new ArgumentException($"Output path for document '{documentId}' must stay inside the suite output directory.");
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

    private sealed record Suite(string Title, string OutputDirectory, List<SuiteDocument> Documents);

    private sealed record SuiteDocument(
        string Id,
        string Title,
        string TemplatePath,
        string DataPath,
        string OutputPath,
        string? ParentId,
        int Order,
        int ManifestPosition);
}
