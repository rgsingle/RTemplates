# Getting started: render a project summary

This example uses the `RTemplates` CLI to render one Markdown template with values from a JSON file.

## Run it

From the repository root:

```sh
dotnet run --project RTemplates -- Examples/Templates/getting-started.md --data Examples/Data/getting-started.json --output Examples/Output/getting-started.md
```

## Before: template source

[`Templates/getting-started.md`](Templates/getting-started.md)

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

Data is loaded from [`Data/getting-started.json`](Data/getting-started.json):

```json
{
  "projectName": "Northstar",
  "owner": "Ada Lovelace",
  "deliverables": ["Template sources", "Rendered Markdown", "Repeatable reports"]
}
```

## After: rendered Markdown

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
