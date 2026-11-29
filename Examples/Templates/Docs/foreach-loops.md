{% INCLUDE "partials/page-header.md" %}
## Syntax

Use `FOREACH item IN collectionExpression [INDEX indexVariable]` and close it with `ENDFOREACH`. Item and index names are identifiers. The collection can be a named variable or an expression, including nested array and dictionary indexing. An uppercase `INDEX` clause is recognized only at the top level, after a complete expression.

## Behavior

The collection expression is evaluated once when the loop is entered, in the incoming scope, and must produce an array. One body is rendered per element; the optional index defaults to `index` and starts at zero. An empty array emits no body content. Invalid expressions and indexing errors are reported; null or non-array results are rejected.

For bare `true`, `false`, or `null` sources, a context variable with that name takes precedence; otherwise the literal is evaluated and rejected as a non-array.

## Scope

The current element and index are visible only to the iteration body. Nested loops create isolated child scopes and do not mutate caller data.

## Minimal example

```text
{{ statementOpen }} FOREACH chapter IN chapters INDEX chapterNumber {{ statementEnd }}- {{ expressionOpen }} chapterNumber + 1 {{ expressionEnd }}. {{ expressionOpen }} chapter["title"] {{ expressionEnd }}
{{ statementOpen }} ENDFOREACH {{ statementEnd }}
```

For nested JSON, use an expression such as:

```text
{{ statementOpen }} FOREACH step IN procedure["details"]["steps"] INDEX stepNumber {{ statementEnd }}
{{ statementOpen }} ENDFOREACH {{ statementEnd }}
```

## Example sources

- [Chapter-list FOREACH template](../Examples/Templates/index.md)
- [Procedure-step loop with a custom index](../Examples/Templates/chapters/deployment.md)
- [Array data](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/foreach-loops.md)
