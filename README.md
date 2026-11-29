# RTemplates

RTemplates is a .NET command-line template renderer for generating Markdown and other text from file-based templates and JSON data. It preserves literal output, supports nested control flow, and composes relative partials and reusable procedures.

## Requirements

- **Release:** a self-contained Windows x64 package from [GitHub Releases](https://github.com/rgsingle/RTemplates/releases).
- **Source:** the .NET 10 SDK.

## Quick start

Render one template with JSON data:

```powershell
rtemplates.exe Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
```

Build a related document set:

```powershell
rtemplates.exe build Examples/manifest.json --output Examples/Output
```

Use `rtemplates.exe --help` for the complete command summary. Without an output option, a single-template render writes `<name>-rendered<extension>` beside its source.

## Documentation

- [Documentation index](Docs/index.md)
- [Getting started](Docs/getting-started.md)
- [Expressions](Docs/expressions.md)
- [Comments and whitespace](Docs/comments-and-whitespace.md)
- [Conditionals](Docs/conditionals.md)
- [Integer FOR loops](Docs/for-loops.md)
- [FOREACH loops](Docs/foreach-loops.md)
- [Includes](Docs/includes.md)
- [Reusable procedures](Docs/reusable-procedures.md)
- [Manifests](Docs/manifests.md)
- [CLI reference](Docs/cli.md)
- [Errors and troubleshooting](Docs/errors.md)

Documentation is generated from the templates, data, partials, and manifest in [`Examples/Templates/Docs`](Examples/Templates/Docs):

```powershell
rtemplates build Examples/Templates/Docs/manifest.json --output Docs
```

## Examples

The [`Examples`](Examples) directory contains entry templates, partials, definition libraries, JSON data, a working manifest, and rendered walkthroughs:

- [Documentation index](Examples/index.md)
- [Introduction chapter](Examples/introduction.md)
- [Deployment chapter](Examples/deployment.md)
- [Reusable procedures](Examples/reusable-procedures.md)

## Build and test

```powershell
dotnet build RTemplates.slnx
dotnet test RTemplates.Tests/RTemplates.Tests.csproj
```

The test suite includes a freshness check that regenerates `Docs` and compares it with the checked-in output.

## Project layout

- `RTemplates` — command-line entry point and manifest builder.
- `RTemplates.Core` — lexer, typed syntax parser, compilation graph, and renderer.
- `RTemplates.Dynamic` — expression parsing and evaluation.
- `RTemplates.Tests` — unit, characterization, CLI, and manifest tests.
- `Examples` — working templates and documentation-generation sources.
- `Docs` — generated reference documentation.
