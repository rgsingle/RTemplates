# Example: compose a page from a reusable partial

The CLI renders the parent file. Its `INCLUDE` loads a partial relative to the parent template and maps each loop's current item to the variable name expected by that partial.

## Command

Run from the repository root:

```sh
dotnet run --project RTemplates -- Examples/Templates/includes.md --data Examples/Data/includes.json --output Examples/Output/includes.md
```

## Before: parent template

Source file: [`Templates/includes.md`](Templates/includes.md)

```markdown
# Reusable sections: included Markdown templates

This document demonstrates including a partial from a subfolder. The parent maps each loop's current `member` value to the partial's `displayName` variable and also passes the shared `role` value.

## {{ reportTitle }}

{% FOREACH member IN team %}{% INCLUDE "partials/contributor.md" WITH member AS displayName, role %}{% ENDFOREACH %}
The partial owns the formatting for each contributor; this file owns the page structure and data flow.
```

Included partial: [`Templates/partials/contributor.md`](Templates/partials/contributor.md)

```markdown
- **{{ displayName }}** — {{ role }}
```

Input data: [`Data/includes.json`](Data/includes.json)

```json
{
  "team": ["Ada Lovelace", "Grace Hopper", "Katherine Johnson"],
  "role": "Contributor",
  "reportTitle": "Project contributors"
}
```

## After: rendered page

```markdown
# Reusable sections: included Markdown templates

This document demonstrates including a partial from a subfolder. The parent maps each loop's current `member` value to the partial's `displayName` variable and also passes the shared `role` value.

## Project contributors

- **Ada Lovelace** — Contributor
- **Grace Hopper** — Contributor
- **Katherine Johnson** — Contributor

The partial owns the formatting for each contributor; this file owns the page structure and data flow.
```
