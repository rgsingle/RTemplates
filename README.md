# RTemplates

RTemplates is a .NET command-line template renderer for generating HTML, Markdown, and other text from file-based templates and JSON or YAML data. It preserves literal output, supports nested control flow, and composes relative partials and reusable procedures.

## Requirements

- **Release:** a self-contained Windows x64 package from [GitHub Releases](https://github.com/rgsingle/RTemplates/releases).
- **Source:** the .NET 6, .NET 8, or .NET 10 SDK for the matching target framework. Projects target `net6.0`, `net8.0`, and `net10.0`.

> **.NET 6 caveat:** `net6.0` remains buildable for existing consumers, but .NET 6 is out of support. Prefer .NET 8 or .NET 10 for new deployments.

## Quick start

Render one template with YAML data:

```powershell
rtemplates.exe Examples/HtmlSite/single.html --data Examples/HtmlSite/data.yaml --output Examples/Output/single.html
```

Build an offline HTML site from explicitly authored templates:

```powershell
rtemplates.exe build Examples/HtmlSite/manifest.json --output Examples/Output
```

Open `Examples/Output/index.html` locally. The manifest copies the linked CSS and JavaScript assets; no server is required. The reusable kit lives in [`HtmlKit`](Docs/html-kit.md) and is not part of release packaging. For a Markdown manifest, see [`Examples/manifest.json`](Examples/manifest.json).

Check a template or manifest without publishing output:

```powershell
rtemplates.exe check template Examples/Templates/index.md --data Examples/Data/documentation.json
rtemplates.exe check manifest Examples/manifest.json --output Examples/Output
```

Checks render using the supplied data, so expressions can have side effects; they are not a sandbox and cannot guarantee a later write will succeed.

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
- [HTML sites](Docs/html-sites.md)
- [HTML Kit](Docs/html-kit.md)
- [Markdown Kit](Docs/markdown-kit.md)
- [CLI reference](Docs/cli.md)
- [Errors and troubleshooting](Docs/errors.md)

Documentation is generated from the templates, data, partials, and manifest in [`Examples/Templates/Docs`](Examples/Templates/Docs):

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `--framework net6.0` with the .NET 6 SDK or `--framework net8.0` with the .NET 8 SDK to generate the same output from those targets.

## Examples

The [`Examples`](Examples) directory contains entry templates, partials, definition libraries, JSON and YAML data, working manifests, and rendered walkthroughs:

- [Documentation index](Examples/index.md)
- [Introduction chapter](Examples/introduction.md)
- [Deployment chapter](Examples/deployment.md)
- [Reusable procedures](Examples/reusable-procedures.md)
- [HTML site example](Examples/HtmlSite)
- [Standalone HTML Kit](HtmlKit)
- [Markdown Kit example](Examples/MarkdownKit)

## Build and test

Use the classic solution for SDK compatibility:

```powershell
dotnet build RTemplates.sln --framework net6.0
dotnet test RTemplates.Tests/RTemplates.Tests.csproj --framework net6.0
```

Replace `net6.0` with `net8.0` when using the .NET 8 SDK. With the .NET 10 SDK and all required runtimes installed, omit `--framework` to build and test all three target frameworks:

```powershell
dotnet build RTemplates.sln
dotnet test RTemplates.Tests/RTemplates.Tests.csproj
```

`RTemplates.sln` and `RTemplates.slnx` contain the same projects. The classic `.sln` works with older SDKs; `.slnx` remains available for newer tooling that supports it.

The test suite runs against the CLI target matching each test framework and includes a freshness check that regenerates `Docs` and compares it with the checked-in output.

## Project layout

- `RTemplates` — command-line entry point and manifest builder.
- `RTemplates.Core` — lexer, typed syntax parser, compilation graph, and renderer.
- `RTemplates.Dynamic` — expression parsing and evaluation.
- `RTemplates.Tests` — unit, characterization, CLI, and manifest tests.
- `Examples` — working templates and documentation-generation sources.
- `HtmlKit` — reusable HTML components and offline assets.
- `MarkdownKit` — reusable Markdown component definitions.
- `Docs` — generated reference documentation.
