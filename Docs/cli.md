# Command-line reference

Render a single template or build a manifest-driven document set.

## Single-template rendering

```text
rtemplates <template-file> [--data <json-or-yaml-file>] [--output <output-file>]
```

The template is required and may contain HTML, Markdown, or other text. The data file is optional. Use `.json` for a JSON object or `.yaml`/`.yml` for a YAML mapping; other data-file extensions are rejected. YAML supports indented block mappings and sequences, empty sequences written as `[]`, common string, quoted-string, boolean, null, and numeric scalars, and literal (`|`) and folded (`>`) block scalars. Block scalars support indentation indicators `1`–`9` and strip (`-`), clip (default), or keep (`+`) chomping; line endings normalize to LF. Anchors, aliases, tags, and other flow collections are not supported. This is a YAML subset, not a full YAML parser. If output is omitted, RTemplates writes a `-rendered` filename beside the template. The output cannot be the source template.

## Manifest builds

```text
rtemplates build <manifest.json> --output <output-directory>
```

`--output` can appear before or after the manifest path. Relative command-line paths are resolved from the working directory.

## Check without publishing

```text
rtemplates check template <template-file> [--data <json-or-yaml-file>] [--output <output-file>]
rtemplates check manifest <manifest.json> --output <output-directory>
```

Checks load data, parse templates, resolve dependencies, validate output paths and render in memory without writing output files or creating output directories. A manifest check requires the intended build destination and uses the same path and collision checks as `build`; its `--output` option can precede the manifest path. A template check uses the same default output path and source-overwrite check as single-template rendering.

Checks only exercise paths reached with the supplied data. Rendering evaluates expressions, including methods, getters, indexers and enumeration; these may have side effects, including I/O. Checks are not a sandbox. They cannot guarantee a later write will succeed: permissions, disk space, filesystem state, symlinks or inputs may change. Existing path comparisons are lexical rather than symlink-identity checks. Rendering still consumes time and memory.

API callers can compile and validate a file with `new Template(path)` (or supply definition imports), inspect `IncludedFiles`, and call `Render(context)` for in-memory rendering; the same expression side-effect limitations apply. There is no public manifest check API.

## Options and exit behavior

`-h` and `--help` print usage and exit 0. Successful commands exit 0; invalid options, missing files, malformed JSON or YAML, unsupported data-file extensions, render errors, and output conflicts write an error to standard error and exit 1. Invoking without arguments prints usage and exits 2.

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
