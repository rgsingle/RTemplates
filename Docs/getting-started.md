[index.md](index.md) / getting\-started

# Getting started

Install or build RTemplates, render one template, and generate a documentation set.

## Requirements

- Use a self-contained Windows x64 release to run `rtemplates.exe` without the .NET SDK.
- Use the .NET 6, .NET 8, or .NET 10 SDK to build and run the matching source target.
- Use the classic `RTemplates.sln` with SDK 6 or SDK 8. `RTemplates.slnx` is synchronized for newer tooling.

.NET 6 is out of support, but the `net6.0` target is retained for existing consumers and validation. Prefer .NET 8 or .NET 10 for new deployments.

## Render one file

Put variables in one JSON object, write a template, and select an output file:

```powershell
rtemplates.exe Examples/HtmlSite/single.html --data Examples/HtmlSite/data.json --output Examples/Output/single.html
```

The same command renders Markdown and other text: the template engine does not require a particular format. Without `--output`, RTemplates writes `<name>-rendered<extension>` beside the source. Include paths remain relative to the template containing each include.

## Build a documentation set

```powershell
rtemplates build Examples/manifest.json --output Examples/Output
```

The manifest validates and renders all documents before writing output. The example creates Markdown documents plus a generated `index.md`. See [HTML sites](html-sites.md) for standalone HTML and mixed-format builds.

## Run from source

Select the framework that matches the SDK used for the run:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net6.0 -- --help
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- --help
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- --help
```

For a specific render, pass the normal CLI arguments after `--`, for example:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
```

Build and test the matching SDK target with the classic solution:

```powershell
dotnet build RTemplates.sln --framework net6.0
dotnet test RTemplates.Tests/RTemplates.Tests.csproj --framework net6.0
```

Use `net8.0` for SDK 8. With SDK 10 and all required runtimes installed, omit `--framework` to build and test all targets.

## Example sources

- [Documentation entry template](../Examples/Templates/index.md)
- [Shared header partial](../Examples/Templates/partials/header.md)
- [Documentation data](../Examples/Data/documentation.json)
- [Working manifest](../Examples/manifest.json)
- [HTML site examples](../Examples/HtmlSite)
- [This page's source template](../Examples/Templates/Docs/getting-started.md)

## Regenerate this documentation

Run from the repository root:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `--framework net6.0` with the .NET 6 SDK or `--framework net8.0` with the .NET 8 SDK. Each framework produces the same generated documentation.

The checked-in files under `Docs` are generated output. Edit sources under `Examples/Templates/Docs` and regenerate rather than editing generated pages directly.



[Back to index.md](index.md) · [Next: expressions →](expressions.md)
