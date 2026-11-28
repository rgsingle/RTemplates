# Documentation project: introduction chapter

Chapter templates are independent entry points, so they can be rendered to the same output tree as the index. This chapter reuses the site's header and reads its content from the shared data object.

## Render it

From the repository root, with the folder containing `rtemplates.exe` on `PATH`:

```powershell
rtemplates.exe Examples/Templates/chapters/introduction.md --data Examples/Data/documentation.json --output Examples/Output/chapters/introduction.md
```

## Before: `Templates/chapters/introduction.md`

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

## After: `chapters/introduction.md`

```markdown
**Northstar** · Version 1.4

# Introduction

This guide explains how to build, review, and deploy the Northstar service.

## Who this guide is for

Engineers and operators responsible for maintaining Northstar.

## What you will learn

- How the service is organized
- How to prepare a change
- How to release and verify a deployment
```
