[index.md](index.md) / expressions

# Expressions

Insert values into text and evaluate the supported expression language.

## Syntax

Expressions are delimited as `{{ expression }}`. A result is converted with its ordinary string representation and inserted into the output.

## Behavior

Expressions support context variables, `true`, `false`, `null`, numeric and character literals, quoted strings, parentheses, arithmetic, comparison, logical, bitwise, and shift operators. Variables can access public members, call applicable methods, and index arrays, indexers, or JSON objects. Null output is an error.

## Scope

Each expression reads the variables currently visible to its enclosing body. Loops add their item/index variables to a child scope, includes either inherit or project variables, and procedure calls receive only mapped parameters and evaluated defaults.

## Minimal example

```text
Hello, {{ person["name"].ToUpper() }}!
Count: {{ count + 1 }}
```

## Example sources

- [Nested JSON and member access template](../Examples/Templates/chapters/introduction.md)
- [JSON data consumed by that template](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/expressions.md)


[← Previous: getting\-started](getting-started.md) · [Back to index.md](index.md) · [Next: comments\-and\-whitespace →](comments-and-whitespace.md)
