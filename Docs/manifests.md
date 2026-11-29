[index.md](index.md) / manifests

# Manifests

Build ordered document sets with shared data, imports, and format-aware navigation.

## Manifest shape

A manifest contains an ordered `documents` array and optional `imports`. Each document has a `template`, `data`, and relative `output` path. Document-specific `imports` and `parameters` are optional.

## Behavior

Source paths are relative to the manifest. Output paths are constrained to the selected output directory. Parameters shallowly replace top-level data properties; nested values and arrays are replaced rather than merged.

The builder parses, validates, and renders every document before writing. It rejects duplicate outputs, path overlaps, source overwrite attempts, unknown fields, and duplicate JSON properties. It generates an index for each output format and previous/next navigation in manifest order. Existing output files may be overwritten unless they are source dependencies.

An optional document `format` is `markdown`, `html`, or `markdown-to-html`. If omitted, the legacy Markdown behavior is retained for any output extension. Explicit `markdown` requires `.md`; the HTML formats require `.html`. HTML formats also require an `htmlKit` object containing `shell`, `style`, and `script` paths relative to the manifest. See [HTML sites](html-sites.md) for an example and its trust boundary.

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
  ]
}
```

## Example sources

- [Working multi-page manifest](../Examples/manifest.json)
- [Documentation templates](../Examples/Templates/index.md)
- [Documentation JSON](../Examples/Data/documentation.json)
- [This documentation manifest](../Examples/Templates/Docs/manifest.json)
- [This page's source template](../Examples/Templates/Docs/manifests.md)


[← Previous: reusable\-procedures](reusable-procedures.md) · [Back to index.md](index.md) · [Next: cli →](cli.md)
