[index.md](index.md) / foreach\-loops

# FOREACH loops

Render one body iteration for every element in an array.

## Syntax

Use `FOREACH item IN collection [INDEX indexVariable]` and close it with `ENDFOREACH`. Collection, item, and index names are identifiers.

## Behavior

The collection must be an array. One body is rendered per element; the optional index defaults to `index` and starts at zero. An empty array emits no body content.

## Scope

The current element and index are visible only to the iteration body. Nested loops create isolated child scopes and do not mutate caller data.

## Minimal example

```text
{% FOREACH chapter IN chapters INDEX chapterNumber %}- {{ chapterNumber + 1 }}. {{ chapter["title"] }}
{% ENDFOREACH %}
```

## Example sources

- [Chapter-list FOREACH template](../Examples/Templates/index.md)
- [Procedure-step loop with a custom index](../Examples/Templates/chapters/deployment.md)
- [Array data](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/foreach-loops.md)


[← Previous: for\-loops](for-loops.md) · [Back to index.md](index.md) · [Next: includes →](includes.md)
