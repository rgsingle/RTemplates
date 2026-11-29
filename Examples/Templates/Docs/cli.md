{% INCLUDE "partials/page-header.md" %}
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

{% INCLUDE "partials/generation.md" %}
