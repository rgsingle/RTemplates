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

Open `Examples/Output/index.html` directly in a browser. The [example manifest](../Examples/HtmlSite/manifest.json) renders complete HTML templates and a Markdown document, and copies assets:

```json
{
  "files": [
    { "source": "../../HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "../../HtmlKit/site.js", "output": "assets/site.js" }
  ],
  "documents": [
    { "template": "index.html", "data": "data.json", "output": "index.html" },
    { "template": "procedure.html", "data": "data.json", "output": "procedures/inspection.html" },
    { "template": "pages/notes.md", "data": "data.json", "output": "notes.md" }
  ]
}
```

The [HTML Kit](../HtmlKit/README.md) provides reusable assets. The example's templates link the copied CSS and JavaScript and explicitly supply their own document structure and navigation.

Source paths in the manifest are relative to the manifest; output paths are relative to the output directory. The builder writes rendered text unchanged regardless of file extension. It does not convert Markdown, add a shell, or generate navigation or indexes.

The example includes semantic navigation, keyboard focus, a skip link, and print styling. Content and navigation work without JavaScript. The kit makes no network requests; authors are responsible for any links, images, fonts, scripts, or styles they add.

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

Templates, data, HTML fragments, shell and assets are trusted inputs. Ordinary expressions interpolate values without HTML escaping or sanitization. Use `{% EMIT HTML VALUE value %}` for untrusted text or quoted HTML attribute values, as shown in the HTML example; this does not validate URLs or sanitize markup. Authors remain responsible for safe URLs and content.

Template delimiters in source code snippets are parsed as template syntax, including inside HTML code blocks. Store literal delimiters in JSON data and interpolate them instead, as in the [example fragment](../Examples/HtmlSite/pages/intro.html); inserted data is not parsed again as a template.

Output/dependency conflict checks compare normalized paths case-insensitively on every platform. These checks do not resolve symbolic links, junctions, hard links or every filesystem-specific alias; avoid aliases between sources and output. A write failure can leave some output files updated.

## Example sources

- [HTML site example](../Examples/HtmlSite)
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
