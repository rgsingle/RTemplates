[index.md](index.md) / for\-loops

# Integer FOR loops

Repeat a body for a zero-based range determined by an integer bound.

## Syntax

Use `FOR variable IN upperBound` and close it with `ENDFOR`. The variable must be an identifier and the upper bound is an expression.

## Behavior

The bound is evaluated once and must be an integer. The body runs with indices from zero up to, but not including, that value. Zero or negative bounds render no iterations.

## Scope

The index is added only inside the loop body. Other caller variables remain visible, and the caller's dictionary is not modified.

## Minimal example

```text
{% FOR step IN stepCount %}- Step {{ step + 1 }}
{% ENDFOR %}
```

## Example sources

- [This page's generated example source](../Examples/Templates/Docs/for-loops.md)
- [Looped and indexed array example](../Examples/Templates/chapters/deployment.md)
- [Shared documentation data](../Examples/Data/documentation.json)


[← Previous: conditionals](conditionals.md) · [Back to index.md](index.md) · [Next: foreach\-loops →](foreach-loops.md)
