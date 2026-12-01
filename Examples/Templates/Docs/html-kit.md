{% INCLUDE "partials/page-header.md" %}
## Overview

The HTML Kit is a reusable set of definition-only templates and local assets. It supplies components for page metadata, navigation, engineering content, and interactive procedure enhancement; it does not create a page shell, build navigation from a manifest, convert Markdown, or require a web server.

Browse the component references:

- [Page and navigation components](html-kit-pages.md)
- [Engineering content components](html-kit-content.md)
- [Procedure components](html-kit-procedures.md)
- [CSS and JavaScript assets](html-kit-assets.md)

For screenshots and the generated-documentation workflow, see [editing and regeneration](index.md#editing-and-regeneration).

For the site-building workflow, example manifest, trust boundaries, and browser checks, see [HTML sites](html-sites.md).
For a step-by-step example using every definition, see the [HTML Kit site tutorial](html-site-tutorial.md).

## Import definitions and copy assets

Import `HtmlKit/components.html` from a document's `imports` array or from a template `IMPORT`. Manifest source paths are relative to the manifest. Copy the assets with the manifest's `files` array and link them from the authored page; asset URLs are relative to each generated page.

Example entries for a manifest at the repository root, with `index.html` and `data.yaml` beside it:

```json
{
  "files": [
    { "source": "HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "HtmlKit/site.js", "output": "assets/site.js" }
  ],
  "documents": [
    {
      "template": "index.html",
      "data": "data.yaml",
      "imports": ["HtmlKit/components.html"],
      "output": "index.html"
    }
  ]
}
```

In a complete HTML template, call only the definitions the page needs and author the surrounding document structure:

```text
{{ statementOpen }} CALL "html_metadata" WITH "Engineering handbook" AS title {{ statementEnd }}
{{ statementOpen }} CALL "html_site_assets" WITH "assets/site.css" AS stylesheet, "assets/site.js" AS script {{ statementEnd }}
{{ statementOpen }} CALL "html_skip_link" {{ statementEnd }}
```

The components HTML-encode emitted text and quoted attribute values, but do not validate URL schemes, link destinations, IDs, field names, or the trustworthiness of templates and data. Authors remain responsible for safe destinations and for making every referenced target exist. The kit assets make no network requests; remote resources added by a page author are outside that guarantee.

## Source files

- [Definition library](../HtmlKit/components.html)
- [Stylesheet](../HtmlKit/site.css)
- [Enhancement script](../HtmlKit/site.js)
- [Example site manifest](../Examples/HtmlSite/manifest.json)
- [Example procedure data](../Examples/HtmlSite/procedure.yaml)
