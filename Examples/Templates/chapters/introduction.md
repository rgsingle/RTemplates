{% INCLUDE "../partials/header.md" WITH projectName, version %}
# {{ introduction["title"] }}

{{ introduction["summary"] }}

## Who this guide is for

{{ introduction["audience"] }}

## What you will learn

{% FOREACH topic IN introductionTopics %}- {{ topic }}
{% ENDFOREACH %}
