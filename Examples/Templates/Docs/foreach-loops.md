{% INCLUDE "partials/page-header.md" %}
## Syntax

Use `FOREACH item IN collection [INDEX indexVariable]` and close it with `ENDFOREACH`. Collection, item, and index names are identifiers.

## Behavior

The collection must be an array. One body is rendered per element; the optional index defaults to `index` and starts at zero. An empty array emits no body content.

## Scope

The current element and index are visible only to the iteration body. Nested loops create isolated child scopes and do not mutate caller data.

## Minimal example

```text
{{ statementOpen }} FOREACH chapter IN chapters INDEX chapterNumber {{ statementEnd }}- {{ expressionOpen }} chapterNumber + 1 {{ expressionEnd }}. {{ expressionOpen }} chapter["title"] {{ expressionEnd }}
{{ statementOpen }} ENDFOREACH {{ statementEnd }}
```

## Example sources

- [Chapter-list FOREACH template](../Examples/Templates/index.md)
- [Procedure-step loop with a custom index](../Examples/Templates/chapters/deployment.md)
- [Array data](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/foreach-loops.md)
