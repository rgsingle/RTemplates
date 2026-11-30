{# A document title with a fixed level-one heading. #}
{% DEFINE "markdown_title" WITH title %}# {% EMIT MARKDOWN VALUE title %}

{% ENDDEFINE %}
{# An explicitly labeled project document identifier. #}
{% DEFINE "markdown_document_id" WITH document_id %}**Document ID:** {% EMIT MARKDOWN VALUE document_id %}

{% ENDDEFINE %}
{# A section heading; the caller supplies the section content. #}
{% DEFINE "markdown_section" WITH title %}## {% EMIT MARKDOWN VALUE title %}

{% ENDDEFINE %}
{# A plain CommonMark blockquote, usable without an alert extension. #}
{% DEFINE "markdown_note" WITH content %}> **Note:** {% EMIT MARKDOWN VALUE content %}

{% ENDDEFINE %}
{# A plain CommonMark caution, usable without an alert extension. #}
{% DEFINE "markdown_caution" WITH content %}> **Caution:** {% EMIT MARKDOWN VALUE content %}

{% ENDDEFINE %}
{# An inline link with an angle-bracketed destination. #}
{% DEFINE "markdown_link" WITH label, destination %}[{% EMIT MARKDOWN VALUE label %}](<{% EMIT MARKDOWN VALUE destination %}>){% ENDDEFINE %}
{# A fence longer than the entire code string cannot close within the code. #}
{% DEFINE "markdown_code_block" WITH code %}{{ "".PadRight(code.Length + 3, '`') }}
{{ code }}{% IF code.Length > 0 && !code.EndsWith("\n") && !code.EndsWith("\r") %}
{% ENDIF %}{{ "".PadRight(code.Length + 3, '`') }}

{% ENDDEFINE %}
