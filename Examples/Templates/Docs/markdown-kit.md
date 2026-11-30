{% INCLUDE "partials/page-header.md" %}
## Overview

The definition-only [Markdown Kit](../MarkdownKit/components.md) provides reusable title, document ID, section, note, caution, link, and fenced-code components. Authors choose their order and write the surrounding document. It generates Markdown text; RTemplates does not convert Markdown to HTML or sanitize documents.

The components target CommonMark and GitHub Flavored Markdown (GFM). Notes and cautions are ordinary blockquotes rather than renderer-specific alert extensions. Heading levels are fixed: `markdown_title` is level one and `markdown_section` is level two.

## Rendered example

These screenshots show the YAML example rendered with cmark-gfm 2025.10.22 and displayed in Microsoft Edge with a simple documentation stylesheet. Other renderers and styles may produce a different appearance.

The title, document ID, and section components:

![Rendered title, document ID, and section heading](images/markdown-kit-headings.png)

The note, caution, link, and fenced-code components:

![Rendered note, caution, reference link, and code block](images/markdown-kit-content.png)

## Use

Import `MarkdownKit/components.md` with `IMPORT` or a document's manifest `imports` array. The [example manifest](../Examples/MarkdownKit/manifest.json) loads [YAML data](../Examples/MarkdownKit/procedure.yaml) and renders the [procedure template](../Examples/MarkdownKit/procedure.md):

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- build Examples/MarkdownKit/manifest.json --output Examples/Output
```

```text
{{ statementOpen }} CALL "markdown_title" WITH title {{ statementEnd }}
{{ statementOpen }} CALL "markdown_document_id" WITH documentId AS document_id {{ statementEnd }}
{{ statementOpen }} CALL "markdown_section" WITH section AS title {{ statementEnd }}
{{ statementOpen }} CALL "markdown_note" WITH note AS content {{ statementEnd }}
{{ statementOpen }} CALL "markdown_caution" WITH caution AS content {{ statementEnd }}
Reference: {{ statementOpen }} CALL "markdown_link" WITH label, destination {{ statementEnd }}
{{ statementOpen }} CALL "markdown_code_block" WITH code {{ statementEnd }}
```

All arguments are required. Title, ID, section, note, caution, label and destination values must be single-line: `EMIT MARKDOWN` rejects control characters and Unicode line/paragraph separators, and nulls are errors. Fixed structural prefixes keep text away from Markdown line-start syntax. The link's angle-bracket destination uses Markdown punctuation escaping and entity encoding; it is not URL validation. The caller must choose safe schemes and valid, intended destinations; renderers may reject or rewrite URLs.

Place the inline link in ordinary inline text, not at a structural line start, in another link, HTML, or another Markdown extension. The other components are complete blocks: call them at the start of a line, outside lists, blockquotes, tables, code, and HTML blocks. Text-only components do not accept authored Markdown. Empty values are permitted, but may be rendered differently by individual viewers.

The code component takes a string and emits an unlabelled backtick fence longer than the entire string, so embedded fence runs cannot close it. This uses output space proportional to the code length. It preserves the input as literal output and adds a line ending if a nonempty string needs one before the closing fence. CommonMark renderers normalize line endings and replace NUL; they also treat a final line ending as part of a fenced code block. For very large samples, author a suitable fence directly rather than using this component.

Templates, expressions, and data must be trusted. These context-specific encodings are not a general Markdown or HTML sanitizer; existing raw template content and expressions remain verbatim.
