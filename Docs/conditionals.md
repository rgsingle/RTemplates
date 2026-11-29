[index.md](index.md) / conditionals

# Conditionals

Render the first matching IF, ELSEIF, or ELSE branch.

## Syntax

`IF` opens a conditional, followed by zero or more `ELSEIF` branches, an optional `ELSE`, and `ENDIF`. Statement keywords are uppercase and case-sensitive.

## Behavior

Every condition must evaluate to Boolean. Branches are tested in declaration order and only the first matching body is rendered. Blocks can nest with loops, includes, and procedure definitions.

## Scope

A branch renders in the current scope. It does not create or mutate variables.

## Minimal example

```text
{% IF isPublished %}
Published.
{% ELSEIF isPreview %}
Preview.
{% ELSE %}
Draft.
{% ENDIF %}
```

## Example sources

- [Deployment conditional and partial include](../Examples/Templates/chapters/deployment.md)
- [Boolean data used by that example](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/conditionals.md)


[← Previous: comments\-and\-whitespace](comments-and-whitespace.md) · [Back to index.md](index.md) · [Next: for\-loops →](for-loops.md)
