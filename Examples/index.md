# Documentation project: index page

The index is one entry point in a small documentation site. It uses shared project data, includes a common header, and builds links to separately rendered chapters.

## Render it

From the repository root, with the folder containing `rtemplates.exe` on `PATH`:

```powershell
rtemplates.exe Examples/Templates/index.md --data Examples/Data/documentation.json --output Examples/Output/index.md
```

## Before: `Templates/index.md`

```markdown
# {{ projectName }} Documentation

{% INCLUDE "partials/header.md" WITH projectName, version %}
{{ description }}

## Contents

{% FOREACH chapter IN chapters %}- [{{ chapter["title"] }}](chapters/{{ chapter["file"] }}) — {{ chapter["summary"] }}
{% ENDFOREACH %}
```

The shared data is in [`Data/documentation.json`](Data/documentation.json). See [the full template tree](Templates/) for the chapter sources and partials.

## After: `index.md`

```markdown
# Northstar Documentation

**Northstar** · Version 1.4

A practical guide to building, reviewing, and publishing the Northstar service.

## Contents

- [Introduction](chapters/introduction.md) — Purpose, audience, and the structure of this guide.
- [Deployment](chapters/deployment.md) — Prerequisites and the release procedure.
```
