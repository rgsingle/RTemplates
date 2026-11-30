{% INCLUDE "partials/page-header.md" %}
## What you will build

Build the [example site](../Examples/HtmlSite) from its HTML templates, YAML data, JSON manifest, and local kit assets. It has an introduction with two requirements, an inspection procedure, and a reference-check procedure. Its engineering values and observations are illustrative training data, not approved criteria or evidence of work.

You need a release executable or a .NET SDK as described in [Getting started](getting-started.md), plus a browser. Commands below run from the repository root. The kit is included in the repository, not the release package.

## 1. Prepare the site and manifest

Start with the complete [example manifest](../Examples/HtmlSite/manifest.json). For your own site, make a directory with an introduction template, a shared procedure template, one YAML data file per page, and a JSON manifest. Each `documents` entry names a template, data, kit import, and output. Manifest source paths are relative to the manifest; output paths are relative to the output directory:

```json
{
  "files": [
    { "source": "../../HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "../../HtmlKit/site.js", "output": "assets/site.js" }
  ],
  "documents": [
    {
      "template": "index.html",
      "data": "data.yaml",
      "imports": ["../../HtmlKit/components.html"],
      "output": "index.html"
    },
    {
      "template": "procedure.html",
      "data": "procedure.yaml",
      "imports": ["../../HtmlKit/components.html"],
      "output": "procedures/inspection.html"
    }
  ]
}
```

Add a second procedure entry using `reference.yaml` and output `procedures/reference.html`, as in the actual manifest. The existing example also publishes `notes.md`; the builder does not convert Markdown to HTML.

## 2. Author the introduction

Write a complete HTML document, including `<!doctype html>`, `<html lang="en">`, `<head>`, `<body>`, and `<main id="main">`. The kit supplies components, not a document shell. In [index.html](../Examples/HtmlSite/index.html), call metadata and asset definitions inside the head and the skip link before main:

```text
{{ statementOpen }} CALL "html_metadata" WITH "Offline documentation" AS title {{ statementEnd }}
{{ statementOpen }} CALL "html_site_assets" WITH "assets/site.css" AS stylesheet, "assets/site.js" AS script {{ statementEnd }}
{{ statementOpen }} CALL "html_skip_link" {{ statementEnd }}
```

Use the [introduction data](../Examples/HtmlSite/data.yaml) for the site index and content. `html_requirement` assigns each requirement a stable heading ID; `html_traceability` links those IDs to the corresponding procedure headings. The verification summary deliberately says **Not performed** and links to procedure references, not execution evidence. Edit titles and statements to suit your project, and ensure IDs are unique. The figure uses an embedded, local data image with alternative text.

## 3. Add two procedure pages

The shared [procedure template](../Examples/HtmlSite/procedure.html) calls the kit with the `procedure` object:

```text
{{ statementOpen }} CALL "html_procedure" WITH procedure {{ statementEnd }}
```

The [inspection data](../Examples/HtmlSite/procedure.yaml) demonstrates text, manual, file-regex, and numeric steps; [reference data](../Examples/HtmlSite/reference.yaml) supplies a second procedure. Each page links back to its requirement, and the introduction links forward to the procedure's `id`. Breadcrumbs, the table of contents, and previous/next links are authored explicitly. Because both outputs are in `procedures`, their asset links use `../assets/`.

Use unique field and radio-group names on each page. The numeric range is inclusive and illustrative. The file criterion checks a local UTF-8 file; consult the [procedure reference](html-kit-procedures.md) for all field shapes, limits, and browser restrictions before adapting it. Finishing a procedure does not imply a pass.

## 4. Build and open the site

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- check manifest Examples/HtmlSite/manifest.json --output Examples/Output
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- build Examples/HtmlSite/manifest.json --output Examples/Output
```

Alternatively use `rtemplates.exe check manifest ...` and `rtemplates.exe build ...`. Open `Examples/Output/index.html` directly from disk, follow both requirement and procedure links, and return using the breadcrumbs or adjacent links. Check keyboard navigation, disable JavaScript to check that all steps remain readable, and use print preview to check all steps are shown. The local CSS and script make no network requests; browser policies may prevent local file-regex workers or clipboard access. See [assets and browser checks](html-kit-assets.md).

Entered data stays in the page unless the user downloads a CSV; file contents and filenames are not included. A CSV can contain sensitive entered data and is not an authorized work record. Use approved instructions and record systems for real work. Authors must trust templates and data and validate URLs, IDs, field names, and destinations; HTML encoding is not URL validation.

## Component inventory

The example exercises every definition in [components.html](../HtmlKit/components.html):

| Purpose | Definitions and example use |
| --- | --- |
| Page shell and navigation | `html_metadata`, `html_site_assets`, `html_skip_link`, `html_document_id`, `html_site_index`, `html_breadcrumbs`, `html_page_navigation`, `html_table_of_contents` |
| Callouts | `html_note`, `html_warning`, `html_caution` call the internal `html_callout` helper |
| Engineering content | `html_data_table`, `html_revision_history`, `html_requirement`, `html_traceability`, `html_verification_summary`, `html_glossary`, `html_figure`, `html_code_block` |
| Procedures | `html_procedure` calls the internal `html_procedure_step` helper for each YAML step |

The helpers are exercised through their public wrappers rather than called independently. See the [component references](html-kit.md) for input contracts and accessibility details.
