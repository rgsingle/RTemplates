# Documentation

Start with [Getting started](getting-started.md), then choose a reference below.

## Template language

- [Expressions](expressions.md)
- [Comments and whitespace](comments-and-whitespace.md)
- [Conditionals](conditionals.md)
- [Integer FOR loops](for-loops.md)
- [FOREACH loops](foreach-loops.md)
- [Includes](includes.md)
- [Reusable procedures](reusable-procedures.md)

## Building and troubleshooting

- [Manifests](manifests.md)
- [Command-line reference](cli.md)
- [Errors and troubleshooting](errors.md)

## HTML and Markdown

- [HTML sites](html-sites.md)
- [HTML Kit site tutorial](html-site-tutorial.md)
- [HTML Kit overview](html-kit.md)
- HTML Kit components: [page and navigation](html-kit-pages.md), [engineering content](html-kit-content.md), [procedures](html-kit-procedures.md), and [assets](html-kit-assets.md)
- [Markdown Kit](markdown-kit.md)

## Editing and regeneration

Edit the templates, data, partials, and manifest in [Examples/Templates/Docs](../Examples/Templates/Docs), not the generated pages in `Docs`. From the repository root, regenerate with:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `net6.0` or `net8.0` with the corresponding SDK; each target produces the same output. The test suite checks generated files for freshness.

The manifest copies the Markdown Kit screenshots. HTML Kit screenshots are separately maintained under `Docs/images/html-kit`; retain them when regenerating, and copy that directory alongside the generated pages when building documentation to another location.
