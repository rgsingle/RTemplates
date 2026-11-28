# Reusable sections: included Markdown templates

This document demonstrates including a partial from a subfolder. The parent maps each loop's current `member` value to the partial's `displayName` variable and also passes the shared `role` value.

## {{ reportTitle }}

{% FOREACH member IN team %}{% INCLUDE "partials/contributor.md" WITH member AS displayName, role %}{% ENDFOREACH %}
The partial owns the formatting for each contributor; this file owns the page structure and data flow.
