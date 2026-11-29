[index.md](index.md) / cli

# Command-line reference

Render a single template or build a manifest-driven document set.

## Single-template rendering

```text
rtemplates <template-file> [--data <json-file>] [--output <output-file>]
```

The template is required and may contain HTML, Markdown, or other text. The data file is optional and must contain a top-level JSON object. If output is omitted, RTemplates writes a `-rendered` filename beside the template. The output cannot be the source template.

## Manifest builds

```text
rtemplates build <manifest.json> --output <output-directory>
```

`--output` can appear before or after the manifest path. Relative command-line paths are resolved from the working directory.

## Options and exit behavior

`-h` and `--help` print usage. Invalid options, missing files, malformed JSON, render errors, and output conflicts write an error to standard error and return a nonzero exit code.

## Example sources

- [Repository manifest command](../Examples/manifest.json)
- [HTML site examples](../Examples/HtmlSite)
- [Documentation source templates](../Examples/Templates/Docs)
- [This page's source template](../Examples/Templates/Docs/cli.md)

## Regenerate this documentation

Run from the repository root:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `--framework net6.0` with the .NET 6 SDK or `--framework net8.0` with the .NET 8 SDK. Each framework produces the same generated documentation.

The checked-in files under `Docs` are generated output. Edit sources under `Examples/Templates/Docs` and regenerate rather than editing generated pages directly.



[← Previous: manifests](manifests.md) · [Back to index.md](index.md) · [Next: errors →](errors.md)
