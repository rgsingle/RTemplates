# RTemplates

RTemplates is a .NET command-line template renderer for generating Markdown and other text files from file-based templates and JSON data. Use it to build repeatable documentation pages with shared partials, data-driven sections, and predictable output paths.

## On this page

- [Quick start](#quick-start-render-one-file)
- [Template syntax](#template-syntax)
- [Reusable procedures](#reusable-procedures)
- [CLI reference](#cli-reference)
- [Large documentation projects](#organize-a-larger-markdown-documentation-project)
- [Examples](#examples)
- [Build and test](#build-and-test)
- [Errors and troubleshooting](#errors-and-troubleshooting)
- [Project layout](#project-layout)

## Requirements

- To run the prebuilt Windows x64 CLI: download and extract the [latest release](https://github.com/rgsingle/RTemplates/releases). The package is self-contained and does not require the .NET runtime or SDK.
- To build or test from source: .NET 10 SDK.

## Quick start: render one file

Download and extract the Windows x64 release, then add the folder containing `rtemplates.exe` to `PATH`. From the repository root, run the executable with a template file, one JSON data file, and an output path:

```powershell
rtemplates.exe Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
```

Use `rtemplates.exe --help` for usage.

The CLI renders the specified file only. It creates the output directory if needed. If `--output` is omitted, output is written beside the source as `<name>-rendered<extension>`.

A template is parsed from disk and rendered with the JSON data as its variable context. Markdown and text outside template tags are copied literally. Treat template sources as the layout for the final document; RTemplates does not apply Markdown formatting or escaping for you.

## Template syntax

Template syntax is case-sensitive for statement names and uses these delimiters:

| Form | Meaning |
| --- | --- |
| `{{ expression }}` | Evaluate an expression and insert its string representation. |
| `{% statement %}` | Execute a statement. |
| `{# comment #}` | Ignore the comment; it emits no output. |

All text outside delimiters is copied unchanged. RTemplates does not automatically trim whitespace or escape Markdown/HTML: line endings and indentation in the source are part of the output. A `null` expression result is an error rather than an empty string.

### Expressions

Expressions can use context variables; `true`, `false`, and `null`; integer, real, character, and quoted string literals; and parentheses. A single-quoted character literal must contain exactly one character. Supported operators include:

| Category | Operators | Example |
| --- | --- | --- |
| Unary | `!`, `-` | `!isDraft`, `-balance` |
| Arithmetic | `+`, `-`, `*`, `/`, `%` | `subtotal + tax` |
| Comparison | `==`, `=`, `!=`, `<>`, `<`, `<=`, `>`, `>=` | `count >= 3` |
| Boolean | `&&`, <code>&#124;&#124;</code> | `isReady && hasContent` |
| Bitwise and shift | `&`, <code>&#124;</code>, `<<`, `>>` | `flags & 1` |

A variable can access public members, call applicable methods, and index supported arrays or indexers, for example `{{ name.ToUpper() }}`, `{{ items.Length }}`, or `{{ items[0] }}`. JSON objects can be indexed by key, for example `{{ chapter["title"] }}` when `chapter` is an object in a JSON array. Use `+` to concatenate strings. Expressions are evaluated against the current context; a referenced variable must be supplied by the JSON data or the current loop/include context. For predictable variable names, use `[A-Za-z_][A-Za-z0-9_]*`; loop variables and include mapping names require this form. Expressions are not a full C# language: use only syntax supported by the expression parser.

Operators follow the parser's precedence from highest to lowest: unary `!` and `-`; multiplication/division/modulo; addition/subtraction; shifts; comparisons; bitwise `&` and `|`; `&&`; then `||`. Use parentheses when an expression should group differently.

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

Conditions must evaluate to `bool`. `ELSEIF` and `ELSE` are optional; only the first matching branch is rendered. Statement keywords are uppercase and case-sensitive. Blocks can be nested, but each opening `IF`, `FOR`, or `FOREACH` must have its matching closing statement.

### Integer loops

```text
{% FOR index IN pageCount %}- Page {{ index + 1 }}
{% ENDFOR %}
```

`FOR` evaluates its upper-bound expression as an integer and renders the body for indices from `0` up to, but not including, that value. Zero or negative values render no iterations. The loop variable is available inside the body, and the rest of the context is retained.

### Array iteration

```text
{% FOREACH product IN products %}- {{ product }}
{% ENDFOREACH %}
```

`FOREACH` takes the name of a context variable containing an array (JSON arrays work directly). It renders once per element and exposes that element under the loop variable. The zero-based current iteration is available as `index` by default; add `INDEX name` to choose another variable name. Use the index plus one for human-facing numbering. An empty array renders no body content. The collection, iteration, and optional index variable names are identifiers, not arbitrary expressions.

### Includes

An include path must be double-quoted and is resolved relative to the file containing that include:

```text
{% INCLUDE "partials/footer.md" %}
```

Without `WITH`, the included template receives the current context. To pass a smaller context, list variables and optionally rename them:

```text
{% INCLUDE "partials/profile.md" WITH user AS person, heading %}
```

This passes `user` as `person` and `heading` unchanged. With `WITH`, only listed variables are passed. Names are variable identifiers, not expressions; a missing source variable is an error. Includes work inside `IF`, `FOR`, and `FOREACH`. This lets a loop pass its current item to a reusable partial. Includes can nest; each include path is relative to the template that contains it.

### Reusable procedures

Use named definitions when a procedure or subprocedure needs declared parameters, defaults, and composition rather than simple partial expansion. Definition libraries contain definitions, imports, comments, and whitespace; they do not emit document content:

```text
{% DEFINE "setup" WITH equipment %}
## Setup
Connect {{ equipment }}.
{% ENDDEFINE %}

{% DEFINE "test_procedure" WITH equipment, limit, mode = "standard" %}
{% CALL "setup" WITH equipment %}
## Verification
Confirm the result is within {{ limit }} in {{ mode }} mode.
{% ENDDEFINE %}
```

Import a library relative to the template that contains the `IMPORT`, then call one or more definitions:

```text
{% IMPORT "../procedures/common.md" %}
{% CALL "test_procedure" WITH selectedEquipment AS equipment, tolerance AS limit %}
```

`DEFINE` names and parameter names use `[A-Za-z_][A-Za-z0-9_]*`. Parameters with defaults must follow required parameters. A `CALL` can pass an expression with `AS parameter`; an unaliased argument must be a variable with the same name as the target parameter. Missing or unknown parameters are errors.

A call receives an isolated context containing its supplied parameters and evaluated defaults. The caller's other variables are not implicitly copied, and calls do not mutate the caller. This makes reusable setup, safety, execution, verification, and teardown blocks explicit. Definitions and calls can use conditions, loops, includes, and other definitions. Names are static and resolved before rendering; circular imports and recursive definition calls are rejected. Imported libraries may not contain ordinary rendered content.

`INCLUDE` remains appropriate for ordinary text partials and inherits the full caller context when no `WITH` list is provided. `DEFINE`/`CALL` is appropriate for reusable procedures with a declared interface.

### Comments

```text
{# This note is removed from the rendered result. #}
```

Comments are not emitted. Template delimiters cannot be nested inside an expression or comment.

## CLI reference

```text
rtemplates.exe <template-file> [--data <json-file>] [--output <output-file>]
```

| Argument | Description |
| --- | --- |
| `template-file` | Required path to the single template to render. Relative paths are resolved from the current working directory. |
| `--data <json-file>` | Optional path to one JSON file containing a top-level object. Each property becomes a template variable. JSON arrays become arrays usable by `FOREACH`. |
| `--output <output-file>` | Optional destination file. Parent directories are created when needed. It must not be the same file as the source template. |
| `-h`, `--help` | Display CLI help. |

Without `--output`, the CLI writes `<name>-rendered<extension>` beside the input template. For example, `docs/index.md` becomes `docs/index-rendered.md`. Include files are read relative to their including template; the CLI writes only the selected entry-point output. Errors are written to standard error and return a nonzero exit code.

### Build from a manifest

The original single-template command remains available. To render related pages and generate navigation, use the opt-in manifest command:

```powershell
rtemplates.exe build Examples/manifest.json --output Examples/Output
```

The manifest contains a `documents` array. Each document needs only its `template` and `data` source paths and an `output` path. Source paths are resolved relative to the manifest; output paths are relative to the required `--output` directory and must stay inside it. The output directory is resolved from the current working directory. The generated index and previous/next links follow the array order. Link labels are derived from each output filename, so no IDs, titles, parent references, or ordering fields are required. The included [`Examples/manifest.json`](Examples/manifest.json) demonstrates nested output paths and writes to `Examples/Output/`.

For reusable procedures, an optional top-level `imports` array loads definition libraries for every document. A document can add its own `imports`. A document's optional `parameters` object shallow-overlays the JSON data object: each supplied top-level key replaces the same key from the data file, while arrays and nested objects are replaced rather than deep-merged.

```json
{
  "imports": ["Templates/procedures/common.md"],
  "documents": [
    {
      "template": "Templates/procedures/run.md",
      "data": "Data/procedures.json",
      "parameters": {
        "equipment": "oscilloscope",
        "limit": 0.25
      },
      "output": "procedures/oscilloscope.md"
    }
  ]
}
```

Template-level `IMPORT` is also available for a single-file render or local composition. Manifest imports and nested template imports are part of the same duplicate/cycle validation and output-overwrite checks.

The `--output` option can appear before or after the manifest path. Paths passed to `--output` are resolved from the current working directory. The build rejects duplicate or overlapping output paths, including file-vs-directory conflicts, and prevents outputs from overwriting entry templates, JSON data, or nested `INCLUDE` dependencies. Output file stems are used as generated link labels; choose descriptive output names such as `chapters/deployment.md`.

The build validates the complete manifest and renders every document before writing outputs. Unknown manifest fields and duplicate JSON properties are rejected. A generated `index.md` contains one link per document with links relative to the index; each rendered document receives a link back to the index and previous/next links. `index.md` is reserved for the generated manifest index. Rendering and validation happen before writes, but filesystem write failures during publication can leave some output files updated and others unchanged; publication is not an atomic transaction.

The JSON file must have a top-level object. Its properties are the context variables and names are case-sensitive. JSON strings, booleans, and `null` become corresponding values; numbers are read as `int`, `long`, `decimal`, or `double` as needed. Arrays become arrays usable by `FOREACH`; nested objects become dictionaries that can be read by key in an expression, such as `chapter["title"]`. Supply all data needed by one rendered page in this single file; the CLI does not merge multiple data files.

### Download a Windows release

Windows x64 releases are published as self-contained packages named `rtemplates-win-x64.zip` on the [GitHub Releases](https://github.com/rgsingle/RTemplates/releases) page. Download and extract the package to use `rtemplates.exe` without installing the .NET runtime. To publish a release, push a version tag matching `v*`, for example `v1.0.0`; the GitHub Actions workflow runs the test suite, publishes the Windows executable, and attaches the package to a GitHub Release.

## Organize a larger Markdown documentation project

Treat every final Markdown page as an entry-point template. Keep reusable fragments in partials and keep page data in a JSON object. One practical layout is:

```text
Examples/
  Templates/
    index.md
    chapters/
      introduction.md
      deployment.md
    partials/
      header.md
      warning.md
  Data/
    documentation.json
  Output/
    index.md
    chapters/
      introduction.md
      deployment.md
```

Each entry-point file produces one output file. The index links to separately rendered chapters rather than including their entire contents; partials provide shared headers, notices, and repeated callouts. Include paths are relative to the template that contains the `INCLUDE`, so a chapter template in `Templates/chapters/` refers to the shared header as `../partials/header.md`.

The working example keeps shared project metadata, navigation, and chapter content in [`Examples/Data/documentation.json`](Examples/Data/documentation.json). Its structure is:

```json
{
  "projectName": "Northstar",
  "version": "1.4",
  "description": "A practical guide to building, reviewing, and publishing the Northstar service.",
  "chapters": [
    {
      "title": "Introduction",
      "file": "introduction.md",
      "summary": "Purpose, audience, and the structure of this guide."
    },
    {
      "title": "Deployment",
      "file": "deployment.md",
      "summary": "Prerequisites and the release procedure."
    }
  ],
  "introduction": {
    "title": "Introduction",
    "summary": "This guide explains how to build, review, and deploy the Northstar service.",
    "audience": "Engineers and operators responsible for maintaining Northstar."
  },
  "introductionTopics": [
    "How the service is organized",
    "How to prepare a change",
    "How to release and verify a deployment"
  ],
  "deployment": {
    "title": "Deployment",
    "summary": "Use this procedure to release a verified Northstar build."
  },
  "approvalRequired": true,
  "deploymentWarning": "Obtain release-manager approval before deploying to production.",
  "deploymentPrerequisites": [
    "A passing CI build for the release commit",
    "Access to the Northstar production environment",
    "An approved change record"
  ],
  "deploymentSteps": [
    "Confirm the release commit and change record.",
    "Deploy the build to the production environment.",
    "Run the post-deployment health checks.",
    "Record the deployment result and notify the team."
  ]
}
```

`Examples/Templates/index.md` renders the navigation and reuses a header partial:

```markdown
# {{ projectName }} Documentation

{% INCLUDE "partials/header.md" WITH projectName, version %}
{{ description }}

## Contents

{% FOREACH chapter IN chapters %}- [{{ chapter["title"] }}](chapters/{{ chapter["file"] }}) — {{ chapter["summary"] }}
{% ENDFOREACH %}
```

The partial `Examples/Templates/partials/header.md` receives only the explicitly mapped variables:

```markdown
**{{ projectName }}** · Version {{ version }}
```

A chapter template uses its named data object and a root-level array, for example `Examples/Templates/chapters/introduction.md`:

```markdown
{% INCLUDE "../partials/header.md" WITH projectName, version %}
# {{ introduction["title"] }}

{{ introduction["summary"] }}

## Who this guide is for

{{ introduction["audience"] }}

## What you will learn

{% FOREACH topic IN introductionTopics %}- {{ topic }}
{% ENDFOREACH %}
```

The deployment chapter combines a nested object, a condition, a mapped partial include, and root-level arrays:

```markdown
{% INCLUDE "../partials/header.md" WITH projectName, version %}
# {{ deployment["title"] }}

{{ deployment["summary"] }}

{% IF approvalRequired %}{% INCLUDE "../partials/warning.md" WITH deploymentWarning AS message %}{% ENDIF %}
## Prerequisites

{% FOREACH prerequisite IN deploymentPrerequisites %}- {{ prerequisite }}
{% ENDFOREACH %}
## Procedure

{% FOREACH step IN deploymentSteps INDEX stepNumber %}{{ stepNumber + 1 }}. {{ step }}
{% ENDFOREACH %}
```

The single-template command remains useful when rendering one page. For a repeatable multi-page build, use the manifest shown above. The equivalent individual commands use output paths that preserve the published link layout:

```powershell
rtemplates.exe Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
rtemplates.exe Examples/Templates/chapters/introduction.md --data Examples/Data/documentation.json --output Examples/Output/chapters/introduction.md
rtemplates.exe Examples/Templates/chapters/deployment.md --data Examples/Data/documentation.json --output Examples/Output/chapters/deployment.md
```

The output directories are created automatically. Includes are expanded into their parent's output; the partial itself is not written unless selected as the input file. Link and asset paths in template content are your responsibility, so preserve the expected relative layout. The manifest builder additionally generates an index and cross-document navigation.

### Plan the content and data

1. List the final Markdown pages and decide which are entry points.
2. Identify repeated content that belongs in partials; use relative includes and pass only the variables each partial needs.
3. Define the data required by those pages in one JSON object. Arrays drive `FOREACH`; scalar values drive expressions and conditions.
4. Render each entry point to its final output path, keeping links and assets relative to the published output layout.
5. Review the rendered Markdown, especially heading levels, blank lines, links, and empty or missing data.

### Markdown formatting and whitespace

RTemplates is a text renderer, not a Markdown formatter. It does not escape Markdown, validate links, or automatically remove whitespace around statements. All text outside tags is copied literally. Newlines adjacent to statements are therefore significant. Put a loop's list-item markup directly after the opening statement and put its newline inside the loop body when you want adjacent list rows:

```text
{% FOREACH chapter IN chapters %}- [{{ chapter["title"] }}](chapters/{{ chapter["file"] }})
{% ENDFOREACH %}
```

A blank line or indentation in the source is preserved in the output. Inspect the rendered file as Markdown rather than assuming template tags control formatting beyond the text they replace.

## Examples

The walkthroughs show the command, source template, data, and rendered result:

- [Index page](Examples/index.md) — shared header, JSON data, and chapter navigation.
- [Introduction chapter](Examples/introduction.md) — nested JSON object access and an array loop.
- [Deployment chapter](Examples/deployment.md) — conditional warning, partial mapping, and repeated procedure steps.
- [Reusable test procedures](Examples/reusable-procedures.md) — composed procedure definitions, shared blocks, and manifest parameter specialization.

The matching inputs live in [`Examples/Templates`](Examples/Templates/) and [`Examples/Data/documentation.json`](Examples/Data/documentation.json).

## Build and test

```sh
dotnet build RTemplates.slnx
dotnet build RTemplates/RTemplates.csproj
dotnet test RTemplates.Tests/RTemplates.Tests.csproj
```

## Errors and troubleshooting

- A missing template or included file is reported as a file-loading error.
- A missing `--data` file, malformed JSON, or a JSON root that is not an object causes an error before rendering.
- Invalid template delimiters, statements, or block endings produce `TemplateParseException`; `Position` gives the character index in the template.
- Invalid expressions and unknown variable names produce `ExpressionParseException`, which also reports a character position.
- A missing `FOREACH` collection or mapped `INCLUDE` source variable produces `KeyNotFoundException`.
- `FOREACH` requires an array; `FOR` requires an integer upper bound; an invalid value is an error.
- An expression that evaluates to `null` cannot be inserted as text; provide a non-null value for every expression rendered into output.
- The CLI prints failures to standard error and exits nonzero. Check paths relative to the directory from which you ran the command, and check include paths relative to their containing template.

## Project layout

- `RTemplates` — command-line renderer for one template file or a manifest-driven set of documents.
- `RTemplates.Core` — file loading, template parsing, and rendering.
- `RTemplates.Dynamic` — expression parsing and evaluation support used by the core engine.
- `RTemplates.Tests` — unit tests and file-based template fixtures.
- `Examples` — the Northstar documentation project, source templates, shared partials, JSON data, and rendered-page walkthroughs.