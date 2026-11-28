# Reusable sections: render a template with an include

The CLI renders the selected parent template. RTemplates resolves its include relative to the parent file and passes the current loop value to the partial under a renamed variable.

## Run it

From the repository root:

```sh
dotnet run --project RTemplates -- Examples/Templates/includes.md --data Examples/Data/includes.json --output Examples/Output/includes.md
```

## Before: parent template

[`Templates/includes.md`](Templates/includes.md)

```markdown
# Reusable sections: included Markdown templates

This document demonstrates including a partial from a subfolder. The parent maps each loop's current `member` value to the partial's `displayName` variable and also passes the shared `role` value.

## {{ reportTitle }}

{% FOREACH member IN team %}{% INCLUDE "partials/contributor.md" WITH member AS displayName, role %}{% ENDFOREACH %}
The partial owns the formatting for each contributor; this file owns the page structure and data flow.
```

The included partial is [`Templates/partials/contributor.md`](Templates/partials/contributor.md):

```markdown
- **{{ displayName }}** — {{ role }}
```

Context comes from [`Data/includes.json`](Data/includes.json):

```json
{
  "team": ["Ada Lovelace", "Grace Hopper", "Katherine Johnson"],
  "role": "Contributor",
  "reportTitle": "Project contributors"
}
```

## After: rendered Markdown

```markdown
# Reusable sections: included Markdown templates

This document demonstrates including a partial from a subfolder. The parent maps each loop's current `member` value to the partial's `displayName` variable and also passes the shared `role` value.

## Project contributors

- **Ada Lovelace** — Contributor
- **Grace Hopper** — Contributor
- **Katherine Johnson** — Contributor

The partial owns the formatting for each contributor; this file owns the page structure and data flow.
```
