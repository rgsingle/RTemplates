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

Open `Examples/Output/index.html` directly in a browser. The [example manifest](../Examples/HtmlSite/manifest.json) mixes HTML fragments, Markdown converted to HTML, and Markdown output, and includes every project documentation page:

```json
{
  "files": [
    { "source": "../../HtmlKit/shell.html", "output": "HtmlKit/shell.html" },
    { "source": "../../HtmlKit/site.css", "output": "HtmlKit/site.css" },
    { "source": "../../HtmlKit/site.js", "output": "HtmlKit/site.js" },
    { "source": "../../HtmlKit/partials/head.html", "output": "HtmlKit/partials/head.html" },
    { "source": "../../HtmlKit/partials/body.html", "output": "HtmlKit/partials/body.html" }
  ],
  "documents": [
    { "template": "pages/intro.html", "data": "data.json", "output": "intro.html", "format": "html" },
    { "template": "pages/guide.md", "data": "data.json", "output": "guide.html", "format": "markdown-to-html" },
    { "template": "pages/notes.md", "data": "data.json", "output": "notes.md", "format": "markdown" }
  ]
}
```

The top-level [HTML Kit](../HtmlKit/README.md) is a reusable subproject. Its `files` entries copy the kit byte-for-byte into the output and supply the shell, CSS, and JavaScript embedded in each generated HTML page. HTML manifests use the reserved destinations `HtmlKit/shell.html`, `HtmlKit/site.css`, and `HtmlKit/site.js`; `files` accepts any other existing source file as well. Copy the shell's partials to preserve the complete reusable kit. Manifests previously using an `htmlKit` object must move those sources into `files` entries at the reserved destinations.

Source paths in the manifest are relative to the manifest; output paths are relative to the output directory. The `html` template renders a body fragment, not a complete document. The `markdown-to-html` template is rendered first and then converted, with raw HTML disabled. An omitted format retains legacy Markdown navigation, even for an output with another extension. A specified `markdown` format requires `.md`; the HTML formats require `.html`.

The kit compiles its [shell](../HtmlKit/shell.html) with the built-in `INCLUDE` and `DEFINE`/`CALL` statements, then embeds the [CSS](../HtmlKit/site.css) and [JavaScript](../HtmlKit/site.js) directly in every HTML file, including the HTML index. The shell receives `title`, `style`, `script`, `top`, `toc`, `content`, and `bottom` values from the builder. Included shell files are template dependencies and are protected from output collisions. CSS and JavaScript are read as text; closing `style` and `script` tags are rejected.

The HTML table of contents lists nonempty headings in source order as a flat list. Valid unique heading IDs are retained except `main`, which is reserved for the shell; missing, invalid or duplicate IDs receive deterministic unique IDs. Empty headings are omitted from the table. Give explicitly linked headings unique IDs: links to duplicate IDs cannot unambiguously identify a target. Both indexes and previous/next links include all documents in manifest order; browsers may display linked Markdown as plain text. Links are relative to each output file.

The shell and styles include semantic navigation, keyboard focus, a skip link, and print styling. Content and navigation work without JavaScript. The kit makes no network requests; authors are responsible for any links, images, fonts, scripts, or styles they add.

## Sequential procedures

Use a `<section data-procedure>` containing an ordered list of `<li data-procedure-step>` items. Give each step a heading with `tabindex="-1"` so the kit can move keyboard focus to it as the user advances. Add a checkbox with `data-step-confirm` when the user must confirm a result before proceeding:

```html
<section class="procedure" data-procedure aria-labelledby="procedure-title">
  <h2 id="procedure-title">Inspection</h2>
  <ol>
    <li data-procedure-step>
      <h3 tabindex="-1">Step 1: Check the setup</h3>
      <p>Verify the setup against the approved work instructions.</p>
      <label><input type="checkbox" data-step-confirm> I confirmed the expected result.</label>
    </li>
    <li data-procedure-step>
      <h3 tabindex="-1">Step 2: Record the result</h3>
      <label>Observed reading <input type="text" inputmode="decimal"></label>
    </li>
  </ol>
</section>
```

The kit adds a progress announcement and a **Next step** button, disables it until the current step's confirmation is checked, and moves focus to each new step. The final control becomes **Finish procedure**. Without JavaScript, the complete ordered procedure remains visible. Print styling reveals every step and hides the interactive controls. Input values stay in the current page; the kit does not submit or persist procedure records. See the [complete engineering inspection example](../Examples/HtmlSite/pages/procedure.html).

## Trust and template delimiters

Templates, data, HTML fragments, shell and assets are trusted inputs. Ordinary expressions interpolate values without HTML escaping or sanitization. Use `{% EMIT HTML VALUE value %}` for untrusted text or quoted HTML attribute values, as shown in the HTML example; this does not validate URLs or sanitize markup. Do not treat disabling Markdown raw HTML as a general sanitizer. Authors remain responsible for safe URLs and content.

Template delimiters in source code snippets are parsed as template syntax, including inside HTML code blocks. Store literal delimiters in JSON data and interpolate them instead, as in the [example fragment](../Examples/HtmlSite/pages/intro.html); inserted data is not parsed again as a template.

For manifests producing HTML, output/dependency conflict checks compare normalized paths case-insensitively on every platform. This conservatively rejects case-only differences even on case-sensitive filesystems. Legacy Markdown-only manifests retain their existing platform case rules. These checks do not resolve symbolic links, junctions, hard links or every filesystem-specific alias; avoid aliases between sources and output. A write failure can leave some output files updated.

## Example sources

- [Complete HTML site and documentation example](../Examples/HtmlSite)
- [Standalone HTML Kit](../HtmlKit/README.md)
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
