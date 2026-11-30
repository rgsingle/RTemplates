{% INCLUDE "partials/page-header.md" %}
The page and navigation definitions are in [the HTML Kit overview](html-kit.md). They render only the markup described below; page structure and navigation data remain explicit template inputs, not manifest-generated content.

Screenshots are captured from the example site with the local stylesheet and JavaScript disabled.

## `html_metadata(title)`

Declares UTF-8 character encoding and viewport settings, and emits an HTML-encoded `<title>`. Call it in the document `<head>`. It does not create the rest of the head or body.
These head elements are not page content and have no meaningful in-page screenshot; the title appears in the browser's tab.

```text
{{ statementOpen }} CALL "html_metadata" WITH pageTitle AS title {{ statementEnd }}
```

## `html_site_assets(stylesheet, script)`

Writes a stylesheet link and a deferred script element using the supplied URLs. Copy the files into the output with the manifest's `files` array and provide URLs relative to the generated page. The values are HTML-encoded, not URL-validated; use trusted local paths when the site must stay offline. See [asset behavior](html-kit-assets.md).
These head elements do not themselves have a visible representation; the screenshots below show the stylesheet applied.

## `html_skip_link()`

Writes a keyboard-accessible “Skip to content” link to `#main`. Include the intended target, such as `<main id="main">`; the component does not add or verify it. The link's off-screen/focus styling is in `site.css`.

![Skip link shown with keyboard focus](images/html-kit/skip-link.png)

## `html_document_id(document_id)`

Writes a visible “Document ID” paragraph using one caller-supplied identifier. It is optional display metadata only: the kit does not generate, validate, version, approve, or store the ID. It is not a controlled-document status or electronic signature.

![Document ID example](images/html-kit/document-id.png)

```text
{{ statementOpen }} CALL "html_document_id" WITH documentId AS document_id {{ statementEnd }}
```

## `html_site_index(pages)`

Writes a labeled navigation list from an array of objects with `href` and `title` strings. It does not discover pages from the manifest or validate that destinations exist.

![Document index example](images/html-kit/site-index.png)

```yaml
documentPages:
  - href: "index.html"
    title: "Overview"
  - href: "procedures/inspection.html"
    title: "Inspection"
```

```text
{{ statementOpen }} CALL "html_site_index" WITH documentPages AS pages {{ statementEnd }}
```

## `html_breadcrumbs(breadcrumbs, current_title)`

Writes an ordered breadcrumb navigation from `breadcrumbs` items with `href` and `title`, followed by the supplied current-page title marked with `aria-current="page"`. Provide the correct relative URLs and current title.

![Breadcrumb navigation example](images/html-kit/breadcrumbs.png)

## `html_page_navigation(links)`

Writes a labeled list of adjacent-document links. Each item supplies `rel`, `href`, and visible `label`; use `prev` or `next` for `rel`. The definition does not calculate the neighboring page or suppress missing links.

![Previous-page navigation example](images/html-kit/page-navigation.png)

## `html_table_of_contents(sections)`

Writes an “On this page” navigation list from `sections` items with `id` and `title`. Each generated link targets `#id`; ensure headings have matching unique IDs and that section order is correct.

![In-page table of contents example](images/html-kit/table-of-contents.png)

## Shared constraints

All emitted values are HTML-encoded, including link attributes, but URL destinations and ID validity are not checked. Navigation is static HTML and works without JavaScript. Keep the page's heading structure and semantic landmarks authored in the template. The [site example](../Examples/HtmlSite/index.html) demonstrates these components together.
