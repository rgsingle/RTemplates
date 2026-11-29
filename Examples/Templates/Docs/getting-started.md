{% INCLUDE "partials/page-header.md" %}
## Requirements

- Use a self-contained Windows x64 release to run `rtemplates.exe` without the .NET SDK.
- Use the .NET 10 SDK to build and test from source.

## Render one file

Put variables in one JSON object, write a template, and select an output file:

```powershell
rtemplates.exe Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
```

Without `--output`, RTemplates writes `<name>-rendered<extension>` beside the source. Include paths remain relative to the template containing each include.

## Build a documentation set

```powershell
rtemplates build Examples/manifest.json --output Examples/Output
```

The manifest validates and renders all documents before writing output. It creates the document files plus a generated `index.md`.

## Example sources

- [Documentation entry template](../Examples/Templates/index.md)
- [Shared header partial](../Examples/Templates/partials/header.md)
- [Documentation data](../Examples/Data/documentation.json)
- [Working manifest](../Examples/manifest.json)
- [This page's source template](../Examples/Templates/Docs/getting-started.md)

{% INCLUDE "partials/generation.md" %}
