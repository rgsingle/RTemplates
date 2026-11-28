# RTemplates

RTemplates is a small .NET template engine for rendering text and Markdown from file-based templates. Templates support expressions, conditional and loop statements, comments, and relative file includes. It is intended for generating readable, repeatable documents from application data.

## Features

- Load a template from a file and render it with a `Dictionary<string, object>` context.
- Embed values and supported C#-style expressions in `{{ ... }}`.
- Use `IF` / `ELSEIF` / `ELSE`, integer `FOR`, and array-based `FOREACH` blocks.
- Include other template files, forward the whole context, or select and rename variables.
- Resolve includes relative to the file containing the include, including nested includes.
- Write any text format; the checked-in examples render complete Markdown documents.

## Requirements

- .NET 10 SDK (the projects target `net10.0`).

## Quick start

Add a project reference to `RTemplates.Core`, create a template file, and render it with a context:

```csharp
using RTemplates.Core;

var template = new Template("Templates/greeting.md");
var context = new Dictionary<string, object>
{
    ["name"] = "Ada",
    ["city"] = "London"
};

var markdown = template.Render(context);
Console.WriteLine(markdown);
```

`Templates/greeting.md`:

```markdown
# Hello, {{ name }}

Welcome to {{ city }}.
```

`Template` accepts a file path, resolves it to a full path, checks that the file exists, and records the containing directory as `BaseDirectory`. Includes use that directory as their base. The template's text is read and parsed when the `Template` is constructed; render it again with another context to reuse the parsed template.

## Template syntax

Template syntax is case-sensitive for statement names and uses these delimiters:

| Form | Meaning |
| --- | --- |
| `{{ expression }}` | Evaluate an expression and insert its string representation. |
| `{% statement %}` | Execute a statement. |
| `{# comment #}` | Ignore the comment; it emits no output. |

All text outside delimiters is copied unchanged. RTemplates does not automatically trim whitespace or escape Markdown/HTML: line endings and indentation in the source are part of the output. A `null` expression result is an error rather than an empty string.

### Expressions

Expressions can use context variables, `true`, `false`, and `null`; integer, real, character, and quoted string literals; parentheses; arithmetic (`+`, `-`, `*`, `/`, `%`); comparisons (`==`, `=`, `!=`, `<>`, `<`, `<=`, `>`, `>=`); boolean operators (`!`, `&&`, `||`); and bitwise/shift operators supported by the parser (`&`, `|`, `<<`, `>>`). Numeric and string operations follow the operand types and conversions supported by the expression parser.

A variable can access public members, call applicable methods, and index supported arrays/indexers, for example `{{ name.ToUpper() }}`, `{{ items.Length }}`, or `{{ items[0] }}`. Expressions are evaluated against the current context. A referenced name must exist in the context unless it is a supported literal/keyword or type name.

### Conditional blocks

```text
{% IF isPublished %}
This page is published.
{% ELSEIF isPreview %}
This page is a preview.
{% ELSE %}
This page is a draft.
{% ENDIF %}
```

Conditions must evaluate to `bool`. `ELSEIF` and `ELSE` are optional; only the first matching branch is rendered.

### Integer loops

```text
{% FOR index IN pageCount %}
- Page {{ index + 1 }}
{% ENDFOR %}
```

`FOR` evaluates its upper bound as an integer and renders the body for indices from `0` up to (but not including) that value. A zero or negative upper bound renders no iterations. The loop variable is available inside the body; the surrounding context is retained.

### Array iteration

```text
{% FOREACH product IN products %}
- {{ product }}
{% ENDFOREACH %}
```

`FOREACH` requires the named context value to be a CLR `Array` (for example, `string[]` or `int[]`). It renders once per element and exposes that element under the loop variable. An empty array renders no body content.

### Includes

An include path is quoted and relative to the including template's directory:

```text
{% INCLUDE "partials/footer.md" %}
```

Without a `WITH` clause, the included template receives the current context. To pass only selected values, optionally rename them for the child template:

```text
{% INCLUDE "partials/profile.md" WITH user AS person, heading %}
```

This passes the current `user` value as `person` and the current `heading` value without renaming it. With a mapping, only listed variables are available to the child. Missing source variables cause a `KeyNotFoundException`. Includes can be placed inside conditional and loop bodies; a loop's current iteration value can be mapped to a child variable. Nested includes resolve from the included file's own directory.

### Comments

```text
{# This note is removed from the rendered result. #}
```

Comments are not emitted. Template delimiters cannot be nested inside an expression or comment.

## Render the examples

The examples are self-describing Markdown templates. Each source explains what it demonstrates, and the runner renders each template to a formatted Markdown document. The generated examples are checked in under [`RenderedExamples`](RenderedExamples/) so they can be read without running the project.

Regenerate them from the repository root:

```sh
dotnet run --project RTemplates.Examples -- RenderedExamples
```

The command writes `getting-started.md`, `control-flow.md`, and `includes.md` to the chosen output directory (default: `RenderedExamples`). The templates and included partials are copied alongside the runner at build time. You can provide another output directory as the sole argument.

## Build and test

```sh
dotnet build RTemplates.slnx
dotnet build RTemplates.Examples/RTemplates.Examples.csproj
dotnet test RTemplates.Tests/RTemplates.Tests.csproj
```

## Error behavior

- A missing template file throws `FileNotFoundException` during construction.
- Invalid or unclosed template syntax throws `TemplateParseException`, with the source position available through `Position`.
- Unknown context variables and missing include mappings throw `KeyNotFoundException`.
- Invalid loop values and expressions that cannot be evaluated produce exceptions; they are not silently replaced with empty output.

## Project layout

- `RTemplates.Core` — file loading, template parsing, and rendering.
- `RTemplates.Dynamic` — expression parsing and evaluation support used by the core engine.
- `RTemplates.Tests` — unit tests and file-based template fixtures.
- `RTemplates.Examples` — runnable Markdown template examples and their generator.
- `RenderedExamples` — generated Markdown output from the examples.