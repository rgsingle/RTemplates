# Documentation project: deployment chapter

The deployment page combines nested JSON data, a condition, array iteration, and two relative partial includes. The selected chapter is written beneath `Examples/Output/chapters/`; the included partials are expanded into the page, not emitted as separate files.

## Render it

From the repository root, with the folder containing `rtemplates.exe` on `PATH`:

```powershell
rtemplates.exe Examples/Templates/chapters/deployment.md --data Examples/Data/documentation.json --output Examples/Output/chapters/deployment.md
```

## Before: `Templates/chapters/deployment.md`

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

The shared header is [`Templates/partials/header.md`](Templates/partials/header.md). The conditional warning is [`Templates/partials/warning.md`](Templates/partials/warning.md), which receives `deploymentWarning` under the name `message`.

## After: `chapters/deployment.md`

```markdown
**Northstar** · Version 1.4

# Deployment

Use this procedure to release a verified Northstar build.

> **Approval required:** Obtain release-manager approval before deploying to production.

## Prerequisites

- A passing CI build for the release commit
- Access to the Northstar production environment
- An approved change record

## Procedure

1. Confirm the release commit and change record.
2. Deploy the build to the production environment.
3. Run the post-deployment health checks.
4. Record the deployment result and notify the team.
```
