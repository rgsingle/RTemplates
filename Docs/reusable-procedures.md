[index.md](index.md) / reusable\-procedures

# Reusable procedures

Declare parameterized definition bodies, import libraries, and invoke them with CALL.

## Syntax

`DEFINE "name" [WITH parameter [, parameter = default]]` declares a body through `ENDDEFINE`. `CALL "name" [WITH expression [AS parameter]]` invokes it. `IMPORT "library.md"` loads a definition-only library.

## Behavior

Required parameters must precede optional defaults. Unaliased CALL arguments must be identifiers; aliased sources can be expressions. Missing, unknown, or duplicated targets are rejected before rendering. Duplicate definitions, circular imports, and recursive calls are also rejected.

## Scope

A call receives an isolated context containing only evaluated arguments and defaults. Defaults can reference earlier parameters, and calls do not mutate the caller. Definition libraries may contain definitions, imports, comments, and whitespace, but no rendered content.

## Minimal example

```text
{% DEFINE "greet" WITH name, punctuation = "!" %}
Hello {{ name }}{{ punctuation }}
{% ENDDEFINE %}
{% CALL "greet" WITH user["name"] AS name %}
```

## Example sources

- [Reusable procedure entry template](../Examples/Templates/run-procedure.md)
- [Shared procedure definitions](../Examples/Templates/procedures/common.md)
- [Procedure data](../Examples/Data/procedures.json)
- [Manifest imports and specializations](../Examples/manifest.json)
- [This page's source template](../Examples/Templates/Docs/reusable-procedures.md)


[← Previous: includes](includes.md) · [Back to index.md](index.md) · [Next: manifests →](manifests.md)
