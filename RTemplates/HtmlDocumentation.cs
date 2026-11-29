using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Markdig;

/// <summary>
/// Assembles standalone HTML pages from trusted kit assets and rendered fragments.
/// </summary>
internal sealed class HtmlDocumentation
{
    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder().DisableHtml().Build();
    private static readonly string[] Markers = { "TITLE", "STYLE", "SCRIPT", "TOP", "TOC", "CONTENT", "BOTTOM" };
    private readonly string _shell;
    private readonly string _style;
    private readonly string _script;

    /// <summary>
    /// Loads and validates the shell and embedded assets before any output is written.
    /// </summary>
    public HtmlDocumentation(string shellPath, string stylePath, string scriptPath)
    {
        _shell = File.ReadAllText(shellPath);
        _style = File.ReadAllText(stylePath);
        _script = File.ReadAllText(scriptPath);
        foreach (var marker in Markers)
        {
            var token = Token(marker);
            var first = _shell.IndexOf(token, StringComparison.Ordinal);
            if (first < 0 || _shell.IndexOf(token, first + token.Length, StringComparison.Ordinal) >= 0)
                throw new ArgumentException($"HTML shell must contain exactly one {token} marker.");
        }
        if (_style.Contains("</style", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("HTML kit CSS must not contain a closing style tag.");
        if (_script.Contains("</script", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("HTML kit JavaScript must not contain a closing script tag.");
    }

    /// <summary>
    /// Converts the fragment if needed, builds a static table of contents, and fills the shell.
    /// </summary>
    public string Render(
        string title,
        string content,
        bool markdown,
        string top,
        string bottom,
        string outputPath,
        IReadOnlyDictionary<string, string> markdownPages)
    {
        if (markdown)
            content = Markdown.ToHtml(content, MarkdownPipeline);

        var parser = new HtmlParser();
        var document = parser.ParseDocument("<!doctype html><html><body></body></html>");
        var body = document.Body!;
        body.InnerHtml = content;
        if (markdown)
        {
            foreach (var link in body.QuerySelectorAll("a[href]"))
            {
                var href = link.GetAttribute("href")!;
                var rewritten = RewriteMarkdownLink(href, outputPath, markdownPages);
                if (rewritten != null)
                    link.SetAttribute("href", rewritten);
            }
        }
        var headings = body.QuerySelectorAll("h1, h2, h3, h4, h5, h6");
        var headingSet = headings.ToHashSet();
        var reserved = new HashSet<string>(StringComparer.Ordinal) { "main" };
        foreach (var element in body.QuerySelectorAll("[id]"))
        {
            var id = element.GetAttribute("id");
            if (!string.IsNullOrWhiteSpace(id))
                reserved.Add(id);
        }
        var occupied = new HashSet<string>(StringComparer.Ordinal) { "main" };
        foreach (var element in body.QuerySelectorAll("[id]"))
        {
            if (!headingSet.Contains(element))
            {
                var id = element.GetAttribute("id");
                if (!string.IsNullOrWhiteSpace(id))
                    occupied.Add(id);
            }
        }

        var toc = new StringBuilder("<nav aria-label=\"On this page\"><p>On this page</p><ul>");
        var headingCount = 0;
        foreach (var heading in headings)
        {
            var text = string.Join(" ", heading.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (text.Length == 0)
                continue;
            var existing = heading.GetAttribute("id");
            string id;
            if (!string.IsNullOrWhiteSpace(existing) && !existing.Any(char.IsWhiteSpace) && occupied.Add(existing))
                id = existing;
            else
            {
                var basis = Slug(text);
                id = basis;
                var suffix = 2;
                while (reserved.Contains(id) || occupied.Contains(id))
                    id = basis + "-" + suffix++;
                heading.SetAttribute("id", id);
                reserved.Add(id);
                occupied.Add(id);
            }
            toc.Append("<li><a href=\"#").Append(WebUtility.HtmlEncode(Uri.EscapeDataString(id)))
                .Append("\">").Append(WebUtility.HtmlEncode(text)).Append("</a></li>");
            headingCount++;
        }
        toc.Append("</ul></nav>");
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["TITLE"] = WebUtility.HtmlEncode(title),
            ["STYLE"] = _style,
            ["SCRIPT"] = _script,
            ["TOP"] = top,
            ["TOC"] = headingCount == 0 ? "" : toc.ToString(),
            ["CONTENT"] = body.InnerHtml,
            ["BOTTOM"] = bottom
        };
        return Regex.Replace(_shell, "<!-- RTEMPLATES:(TITLE|STYLE|SCRIPT|TOP|TOC|CONTENT|BOTTOM) -->",
            match => replacements[match.Groups[1].Value]);
    }

    /// <summary>
    /// Creates a readable deterministic base for a generated heading identifier.
    /// </summary>
    private static string Slug(string text)
    {
        var result = new StringBuilder();
        var pendingDash = false;
        foreach (var character in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingDash && result.Length > 0)
                    result.Append('-');
                result.Append(character);
                pendingDash = false;
            }
            else if (char.IsWhiteSpace(character) || character == '-')
                pendingDash = true;
        }
        return result.Length == 0 ? "section" : result.ToString();
    }

    /// <summary>
    /// Rewrites local Markdown links only when the manifest publishes a matching HTML page.
    /// </summary>
    private static string? RewriteMarkdownLink(
        string href, string outputPath, IReadOnlyDictionary<string, string> markdownPages)
    {
        if (href.StartsWith("/", StringComparison.Ordinal) ||
            href.StartsWith("\\", StringComparison.Ordinal) ||
            Uri.TryCreate(href, UriKind.Absolute, out _))
            return null;

        var suffixPosition = href.IndexOfAny(new[] { '?', '#' });
        var pathPart = suffixPosition < 0 ? href : href[..suffixPosition];
        if (pathPart.Length == 0 ||
            !string.Equals(Path.GetExtension(pathPart), ".md", StringComparison.OrdinalIgnoreCase))
            return null;

        var target = Path.GetFullPath(
            Uri.UnescapeDataString(pathPart),
            Path.GetDirectoryName(outputPath)!);
        if (!markdownPages.TryGetValue(target, out var htmlPath))
            return null;

        var relativePath = Path.GetRelativePath(Path.GetDirectoryName(outputPath)!, htmlPath).Replace('\\', '/');
        var escapedPath = string.Join("/", relativePath.Split('/').Select(segment =>
            segment is "." or ".." ? segment : Uri.EscapeDataString(segment)));
        return escapedPath + (suffixPosition < 0 ? "" : href[suffixPosition..]);
    }

    /// <summary>Forms one shell replacement marker.</summary>
    private static string Token(string name) => $"<!-- RTEMPLATES:{name} -->";
}
