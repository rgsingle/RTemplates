# Example: a data-driven project summary

This example renders a single Markdown page with the CLI. The template source and JSON data are reusable inputs; the `After` section shows the exact resulting page.

## Command

Run from the repository root:

```sh
dotnet run --project RTemplates -- Examples/Templates/getting-started.md --data Examples/Data/getting-started.json --output Examples/Output/getting-started.md
```

## Before: template

Source file: [`Templates/getting-started.md`](Templates/getting-started.md)

```markdown
# Getting started: a rendered project summary

This document is a Markdown template rendered by RTemplates. It demonstrates inserting values from a render context and iterating over an array.

## Project

- **Name:** {{ projectName }}
- **Owner:** {{ owner }}

## Deliverables

{% FOREACH deliverable IN deliverables %}- {{ deliverable }}
{% ENDFOREACH %}
The template keeps the document structure readable while the values come from the application context.
```

Input data: [`Data/getting-started.json`](Data/getting-started.json)

```json
{
  "projectName": "Northstar",
  "owner": "Ada Lovelace",
  "deliverables": ["Template sources", "Rendered Markdown", "Repeatable reports"]
}
```

## After: rendered page

```markdown
# Getting started: a rendered project summary

This document is a Markdown template rendered by RTemplates. It demonstrates inserting values from a render context and iterating over an array.

## Project

- **Name:** Northstar
- **Owner:** Ada Lovelace

## Deliverables

- Template sources
- Rendered Markdown
- Repeatable reports

The template keeps the document structure readable while the values come from the application context.
```
