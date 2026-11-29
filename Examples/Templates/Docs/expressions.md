{% INCLUDE "partials/page-header.md" %}
## Syntax

Expressions are delimited as `{{ expressionOpen }} expression {{ expressionEnd }}`. A result is converted with its ordinary string representation and inserted into the output.

For opt-in escaping and invariant formatting, use an `EMIT` statement:

```text
{{ statementOpen }} EMIT HTML VALUE person["name"] {{ statementEnd }}
{{ statementOpen }} EMIT MARKDOWN VALUE person["name"] {{ statementEnd }}
{{ statementOpen }} EMIT FORMAT "N2" VALUE price {{ statementEnd }}
{{ statementOpen }} EMIT HTML FORMAT "N2" VALUE price {{ statementEnd }}
{{ statementOpen }} EMIT MARKDOWN FORMAT "N2" VALUE price {{ statementEnd }}
```

`HTML` or `MARKDOWN` may precede `FORMAT`; at least one is required. `VALUE` introduces an ordinary expression. Format strings are double-quoted literals using expression string escapes. The expression is evaluated once, formatted first if requested, and then escaped. Null results remain errors. Without `FORMAT`, `EMIT` uses the ordinary, potentially culture-sensitive string representation.

## Formatting

`FORMAT` uses the .NET standard or custom format string with invariant culture. It accepts integral types, `float`, `double`, `decimal`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, and `TimeSpan`; unsupported values and invalid formats are errors. For example, `"N2"` formats a number with two decimal places and `"O"` gives a round-trip date/time representation. Choose the desired precision and timezone explicitly: `DateTime` retains its existing kind and no timezone conversion is performed. Invariant formatting does not change culture-sensitive operations inside the expression or guarantee identical output across .NET versions.

JSON numbers are loaded as `int`, `long`, `decimal`, or `double`. JSON date strings remain strings and cannot be passed directly to `FORMAT`; library callers may supply date/time values in the context. Formatting does not implicitly parse strings.

## Escaping and trust

`HTML` encodes `&`, `<`, `>`, double quotes, and single quotes, including characters in already-encoded input. Use it for HTML text and quoted non-URL attribute values only, not URLs, unquoted attributes, JavaScript, CSS, or event handlers.

`MARKDOWN` escapes ASCII CommonMark punctuation and encodes `&`, `<`, and `>` for insertion into ordinary inline text. It rejects control characters, line breaks, and Unicode line/paragraph separators. It is not a general Markdown sanitizer and is not safe for arbitrary structural positions, line starts, URLs, code spans, link destinations, HTML, or every Markdown extension. Surrounding template whitespace and structure still matter.

Existing expressions are never escaped automatically. Templates, includes, executable expressions and host-provided objects must be trusted; these output encoders are not an expression sandbox or URL validator. An offline HTML documentation kit can use `HTML` at suitable insertion sites, but does not require this feature.

## Behavior

Expressions support context variables, `true`, `false`, `null`, numeric and character literals, quoted strings, parentheses, arithmetic, comparison, logical, bitwise, and shift operators. Variables can access public members, call applicable methods, and index arrays, indexers, or JSON objects. Null output is an error.

## Scope

Each expression reads the variables currently visible to its enclosing body. Loops add their item/index variables to a child scope, includes either inherit or project variables, and procedure calls receive only mapped parameters and evaluated defaults.

## Minimal example

```text
Hello, {{ expressionOpen }} person["name"].ToUpper() {{ expressionEnd }}!
Count: {{ expressionOpen }} count + 1 {{ expressionEnd }}
```

## Example sources

- [Nested JSON and member access template](../Examples/Templates/chapters/introduction.md)
- [JSON data consumed by that template](../Examples/Data/documentation.json)
- [This page's source template](../Examples/Templates/Docs/expressions.md)
