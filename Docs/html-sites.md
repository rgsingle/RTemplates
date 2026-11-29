[index.md](index.md) / html\-sites

# HTML sites

Render HTML templates and build standalone offline documentation sites.

## Render a complete HTML template

The normal single-template command preserves HTML as text and resolves includes relative to the file containing each include:

```powershell
rtemplates Examples/HtmlSite/single.html --data Examples/HtmlSite/data.json --output Examples/Output/single.html
```

The [complete page](../Examples/HtmlSite/single.html) includes a [partial](../Examples/HtmlSite/partials/welcome.html). It is self-contained and can be opened from disk. This command does not apply the documentation kit or convert Markdown.

## Build a standalone documentation site

```powershell
rtemplates build Examples/HtmlSite/manifest.json --output Examples/Output
```

Open `Examples/Output/index.html` directly in a browser. The [example manifest](../Examples/HtmlSite/manifest.json) mixes HTML fragments, Markdown converted to HTML, and Markdown output:

```json
{
  "htmlKit": {
    "shell": "kit/shell.html",
    "style": "kit/site.css",
    "script": "kit/site.js"
  },
  "documents": [
    { "template": "pages/intro.html", "data": "data.json", "output": "intro.html", "format": "html" },
    { "template": "pages/guide.md", "data": "data.json", "output": "guide.html", "format": "markdown-to-html" },
    { "template": "pages/notes.md", "data": "data.json", "output": "notes.md", "format": "markdown" }
  ]
}
```

Paths in the manifest, including kit paths, are relative to the manifest; output paths are relative to the output directory. The `html` template renders a body fragment, not a complete document. The `markdown-to-html` template is rendered first and then converted, with raw HTML disabled. An omitted format retains legacy Markdown navigation, even for an output with another extension. A specified `markdown` format requires `.md`; the HTML formats require `.html`.

The kit wraps HTML fragments in its [shell](../Examples/HtmlSite/kit/shell.html) and embeds the [CSS](../Examples/HtmlSite/kit/site.css) and [JavaScript](../Examples/HtmlSite/kit/site.js) directly in every HTML file, including the HTML index. The shell must contain each of the `TITLE`, `STYLE`, `SCRIPT`, `TOP`, `TOC`, `CONTENT`, and `BOTTOM` markers exactly once in the `<!-- RTEMPLATES:NAME -->` form. CSS containing a closing `style` tag and JavaScript containing a closing `script` tag are rejected. Assets are read as plain text, not template sources.

The HTML table of contents lists nonempty headings in source order as a flat list. Valid unique heading IDs are retained except `main`, which is reserved for the shell; missing, invalid or duplicate IDs receive deterministic unique IDs. Empty headings are omitted from the table. Give explicitly linked headings unique IDs: links to duplicate IDs cannot unambiguously identify a target. Both indexes and previous/next links include all documents in manifest order; browsers may display linked Markdown as plain text. Links are relative to each output file.

The shell and styles include semantic navigation, keyboard focus, a skip link, and print styling. Content and navigation work without JavaScript. The kit makes no network requests; authors are responsible for any links, images, fonts, scripts, or styles they add.

## Trust and template delimiters

Templates, data, HTML fragments, shell and assets are trusted inputs. Ordinary expressions interpolate values without HTML escaping or sanitization. Use `{% EMIT HTML VALUE value %}` for untrusted text or quoted HTML attribute values, as shown in the HTML example; this does not validate URLs or sanitize markup. Do not treat disabling Markdown raw HTML as a general sanitizer. Authors remain responsible for safe URLs and content.

Template delimiters in source code snippets are parsed as template syntax, including inside HTML code blocks. Store literal delimiters in JSON data and interpolate them instead, as in the [example fragment](../Examples/HtmlSite/pages/intro.html); inserted data is not parsed again as a template.

For manifests producing HTML, output/dependency conflict checks compare normalized paths case-insensitively on every platform. This conservatively rejects case-only differences even on case-sensitive filesystems. Legacy Markdown-only manifests retain their existing platform case rules. These checks do not resolve symbolic links, junctions, hard links or every filesystem-specific alias; avoid aliases between sources and output. A write failure can leave some output files updated.

## Example sources

- [HTML site and kit](../Examples/HtmlSite)
- [Manifest reference](manifests.md)
- [This page's source template](../Examples/Templates/Docs/html-sites.md)

## Regenerate this documentation

Run from the repository root:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `--framework net6.0` with the .NET 6 SDK or `--framework net8.0` with the .NET 8 SDK. Each framework produces the same generated documentation.

The checked-in files under `Docs` are generated output. Edit sources under `Examples/Templates/Docs` and regenerate rather than editing generated pages directly.



[← Previous: errors](errors.md) · [Back to index.md](index.md)
