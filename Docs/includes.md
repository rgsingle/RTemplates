[index.md](index.md) / includes

# Includes

Compose file-based partials with inherited or explicitly mapped render context.

## Syntax

`INCLUDE` requires a double-quoted path and optionally accepts `WITH source [AS target]` mappings separated by commas. The path is relative to the template containing the statement.

## Behavior

Without `WITH`, the included template sees the complete current context. With `WITH`, it sees only the listed variables. A missing mapped source is an error. Includes can be nested and used inside conditions and loops.

## Scope

Mapped values are placed in a child dictionary under the source name or its alias. Other variables are not inherited in that mode, and included rendering never mutates its caller.

## Minimal example

```text
{% INCLUDE "partials/profile.md" WITH user AS person, heading %}
```

## Example sources

- [Index-page include](../Examples/Templates/index.md)
- [Shared header partial](../Examples/Templates/partials/header.md)
- [Conditional warning include](../Examples/Templates/chapters/deployment.md)
- [Warning partial](../Examples/Templates/partials/warning.md)
- [This page's source template](../Examples/Templates/Docs/includes.md)


[← Previous: foreach\-loops](foreach-loops.md) · [Back to index.md](index.md) · [Next: reusable\-procedures →](reusable-procedures.md)
