# Getting started: a rendered project summary

This document is a Markdown template rendered by RTemplates. It demonstrates inserting values from a render context and iterating over an array.

## Project

- **Name:** {{ projectName }}
- **Owner:** {{ owner }}

## Deliverables

{% FOREACH deliverable IN deliverables %}- {{ deliverable }}
{% ENDFOREACH %}
The template keeps the document structure readable while the values come from the application context.
