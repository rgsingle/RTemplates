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

## CLI examples

These Markdown walkthroughs document direct calls to the `RTemplates` CLI. Each shows the command, template source and data, then the rendered result:

- [Getting started](Examples/getting-started.md) — expressions and `FOREACH`.
- [Control flow](Examples/control-flow.md) — `IF`, `FOR`, and `FOREACH`.
- [Reusable sections](Examples/includes.md) — a relative include with loop-variable mapping.

The command inputs and JSON data are also available under [`Examples/Templates`](Examples/Templates/) and [`Examples/Data`](Examples/Data/).

## Render a template file with the CLI

`RTemplates` renders one specified template file. Includes continue to resolve relative to the source template, and only the selected entry-point file is written as output.

```sh
dotnet run --project RTemplates -- path/to/templates/summary.md \
  --data path/to/project.json \
  --output path/to/rendered/summary.md
```

The optional `--data` file must contain one JSON object. Its properties become top-level template variables; JSON arrays are available to `FOREACH`, and nested objects and scalar values are converted to corresponding .NET values. `--data` may be specified at most once. Without `--output`, the rendered file is written beside the template as `<name>-rendered<extension>`. The output file must not overwrite the source template. Include files are loaded relative to the source template and are not independently rendered unless selected as the input file.

Example `project.json`:

```json
{
  "projectName": "Northstar",
  "releaseReady": true,
  "team": ["Ada Lovelace", "Grace Hopper"]
}
```

Example template `templates/summary.md` (render it by passing this file path):

```markdown
# {{ projectName }}

{% IF releaseReady %}Ready to ship.{% ELSE %}Still in progress.{% ENDIF %}

{% FOREACH member IN team %}- {{ member }}
{% ENDFOREACH %}
```

Use `--help` to display CLI options. Failures are reported to standard error and return a nonzero exit code.

## Build and test

```sh
dotnet build RTemplates.slnx
dotnet build RTemplates/RTemplates.csproj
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
- `Examples` — Markdown CLI walkthroughs with template and JSON input files.
- `RTemplates` — command-line renderer for an individual template file with optional JSON data.