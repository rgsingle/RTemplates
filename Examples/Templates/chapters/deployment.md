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
