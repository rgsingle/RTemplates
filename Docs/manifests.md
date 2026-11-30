# Manifests

Build document sets with shared data, imports, and explicit outputs.

## Manifest shape

A manifest contains an ordered `documents` array and optional `imports` and `files` arrays. Each document has a `template`, `data`, and relative `output` path. Document-specific `imports` and `parameters` are optional. Each `files` entry has a `source` path and an `output` path for verbatim file copies.

Manifest files remain JSON. Each document's `data` path can point to a `.json` file or a `.yaml`/`.yml` file; the extension selects the data format. Other extensions are rejected. YAML data must have a top-level mapping and may use indented block mappings and sequences, empty sequences written as `[]`, and common string, quoted-string, boolean, null, and numeric scalars. Anchors, aliases, tags, other flow collections, and multiline block scalars are not supported.

## Behavior

Source paths are relative to the manifest. Document and copied-file output paths are constrained to the selected output directory. Parameters shallowly replace top-level data properties; nested values and arrays are replaced rather than merged. Copied files are binary-safe and are not rendered as templates.

The builder parses, validates, and renders every document before writing. It rejects duplicate outputs, path overlaps, source overwrite attempts, unknown fields, and duplicate JSON properties. Existing output files may be overwritten unless they are source dependencies. Copied-file outputs participate in the same collision and dependency checks as rendered documents. Comparisons are case-insensitive on every platform; symbolic links, junctions, hard links and other filesystem aliases are not resolved.

Each rendered template is written unchanged as UTF-8 text. File extensions do not select a format, and the builder does not convert Markdown, escape content, wrap pages, or generate indexes or navigation. Provide any desired HTML structure and links in templates. See [HTML sites](html-sites.md) for an example and its trust boundary.

Use `rtemplates check manifest <manifest.json> --output <output-directory>` to perform the same validation and rendering without publishing. Specify the intended destination so conflicts are checked against the actual output paths. Check does not guarantee that later filesystem writes will succeed.

## Scope and layout

Use one entry template and one data file per final page. Keep shared fragments in partials and path-specific includes relative to each template. Publication is not an atomic filesystem transaction: a write failure can leave some files updated.

## Minimal example

```json
{
  "documents": [
    {
      "template": "Templates/chapter.md",
      "data": "Data/docs.json",
      "output": "chapters/chapter.md"
    }
  ],
  "files": [
    {
      "source": "Assets/logo.png",
      "output": "assets/logo.png"
    }
  ]
}
```

For example, a document may reference a YAML data file with this shape:

```yaml
person:
  name: Grace
tasks:
  - draft
  - publish
active: true
```

`files` is optional and may contain any number of entries. The source must exist; the destination is relative to `--output` and cannot escape it. A manifest check validates copied-file entries without creating output files or directories.

## Example sources

- [Working multi-page manifest](../Examples/manifest.json)
- [HTML Kit files copied by a manifest](../Examples/HtmlSite/manifest.json)
- [Documentation templates](../Examples/Templates/index.md)
- [Documentation JSON](../Examples/Data/documentation.json)
- [This documentation manifest](../Examples/Templates/Docs/manifest.json)
- [This page's source template](../Examples/Templates/Docs/manifests.md)
