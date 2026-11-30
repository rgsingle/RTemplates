{% CALL "markdown_title" WITH title %}
{% CALL "markdown_document_id" WITH documentId AS document_id %}
{% CALL "markdown_section" WITH section AS title %}
{% CALL "markdown_note" WITH note AS content %}
{% CALL "markdown_caution" WITH caution AS content %}
Reference: {% CALL "markdown_link" WITH linkLabel AS label, linkDestination AS destination %}

{% CALL "markdown_code_block" WITH code %}
