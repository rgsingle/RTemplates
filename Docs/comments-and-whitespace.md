[index.md](index.md) / comments\-and\-whitespace

# Comments and whitespace

Control non-rendered comments while preserving all significant text and line endings.

## Syntax

Comments use `{# content #}`. They may span lines but cannot nest template delimiters.

## Behavior

Comments emit nothing. All other text outside delimiters is copied exactly. RTemplates does not trim indentation or line endings and does not escape Markdown or HTML.

## Scope

Whitespace belongs to the source position where it appears, including branches and repeated bodies. A statement on its own line leaves the newline around it unless the surrounding source is arranged intentionally.

## Minimal example

```text
{# This note is not rendered. #}
Text keeps this
line break.
```

## Example sources

- [A text-and-partial composition](../Examples/Templates/index.md)
- [A mapped partial with literal Markdown](../Examples/Templates/partials/header.md)
- [This page's source template](../Examples/Templates/Docs/comments-and-whitespace.md)


[← Previous: expressions](expressions.md) · [Back to index.md](index.md) · [Next: conditionals →](conditionals.md)
