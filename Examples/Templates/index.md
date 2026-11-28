# {{ projectName }} Documentation

{% INCLUDE "partials/header.md" WITH projectName, version %}
{{ description }}

## Contents

{% FOREACH chapter IN chapters %}- [{{ chapter["title"] }}](chapters/{{ chapter["file"] }}) — {{ chapter["summary"] }}
{% ENDFOREACH %}
