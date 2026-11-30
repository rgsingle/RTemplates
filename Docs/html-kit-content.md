# HTML Kit content components

Render engineering callouts, reference tables, revision history, and code blocks.

The content definitions provide escaped text for common engineering-documentation blocks. Import them from `HtmlKit/components.html` and call them where the authored page needs them. For the shared arguments and asset behavior, see the [HTML Kit overview](html-kit.md) and [asset reference](html-kit-assets.md).

Screenshots are captured from the example site with the local stylesheet and JavaScript disabled.

## `html_callout(kind, label, title, content)`

Renders a text-only `<aside role="note">` with an accessible label. `kind` selects the `callout-{kind}` CSS class; the stylesheet defines visual treatments for `note`, `warning`, and `caution`. Prefer the named wrappers below for those standard kinds. Content is encoded as text, not interpreted as trusted HTML.

The note example below shows this generic component with `kind` set to `note`.

![Generic note-style callout example](images/html-kit/note.png)

## `html_note(title, content)`

Calls `html_callout` with kind and label `note`/`Note`. Use for supplemental information that should not be mistaken for a warning or required action.

![Note callout example](images/html-kit/note.png)

## `html_warning(title, content)`

Calls `html_callout` with kind and label `warning`/`Warning`. The warning remains a note landmark; it does not create an alert or enforce a workflow gate.

![Warning callout example](images/html-kit/warning.png)

## `html_caution(title, content)`

Calls `html_callout` with kind and label `caution`/`Caution`. As with other callouts, authors choose the wording and decide where it appears.

![Caution callout example](images/html-kit/caution.png)

## `html_data_table(caption, headers, rows)`

Renders a captioned reference table inside a horizontally scrollable, keyboard-focusable region. `headers` is an array of column-label strings; `rows` is an array of arrays in the same column order. The first cell in each row is rendered as a row heading (`<th scope="row">`); remaining cells are data cells. All cell text is encoded. The component does not validate row lengths or infer units, status, or requirement meaning, so state these clearly in captions and headers.

![Requirements reference table example](images/html-kit/data-table.png)

```yaml
referenceHeaders:
  - "Requirement"
  - "Acceptance criteria"
referenceRows:
  -
    - "REQ-001"
    - "Pages open from disk without a server."
```

```text
{% CALL "html_data_table" WITH "Requirements" AS caption, referenceHeaders AS headers, referenceRows AS rows %}
```

## `html_revision_history(revisions)`

Renders a table with fixed `Revision`, `Date`, and `Change` columns. `revisions` is an array of objects containing `revision`, `date`, and `change` strings. Each revision is a row heading; the definition does not validate dates, determine the current revision, or imply approval.

![Revision history example](images/html-kit/revision-history.png)

## Engineering records and references

These independent components accept explicit caller-supplied values. They do not infer relationships or navigation, validate targets, calculate results, imply approval, or provide a controlled-record system. Authors choose appropriate terminology, criteria, evidence, and links. They work offline without JavaScript when their resources are local; print styling exposes link destinations and avoids splitting requirements and figures where possible.

### `html_requirement(requirement)`

Renders an `<article>` labeled by its `<h3>`. Supply an object with `id`, `identifier`, `title`, and `statement` strings. `id` must be a valid page-unique HTML ID; choose a heading level appropriate to the surrounding page (the provided component uses h3). The identifier is visible text, not an automatically generated ID.

![Requirement example](images/html-kit/requirement.png)

### `html_traceability(caption, links)`

Renders a captioned table with requirement and test/procedure links. Each object in `links` has `requirementHref`, `requirementLabel`, `testHref`, and `testLabel` strings. Supply each relationship explicitly, including repeated requirements when needed. An empty array renders a table with no rows.

![Requirement-to-procedure traceability example](images/html-kit/traceability.png)

### `html_verification_summary(caption, results)`

Renders a captioned table. Each object in `results` has `item`, `result`, `evidenceHref`, and `evidenceLabel` strings. Results are authored text, not calculated or interpreted as a pass, approval, or current state. An empty array renders a table with no rows.

![Illustrative verification summary showing work not performed](images/html-kit/verification-summary.png)

### `html_glossary(entries)`

Renders a description list in caller order. Each object has `term` and `definition` strings; abbreviations may be used as terms. An empty array renders an empty list. Provide a suitable heading in the page.

![Glossary abbreviation example](images/html-kit/glossary.png)

### `html_figure(figure)`

Renders an image and `<figcaption>` in a `<figure>` with a caller-supplied `id`, `src`, `alt`, and `caption`. The ID must be valid and unique on the page. Write meaningful alternative text, or an empty `alt` only for a decorative image. Caption numbering is authored, not generated. Use a local image URL, or a self-contained data URL, for offline use; arrange for local files to be published separately.

![Illustrative figure with caption](images/html-kit/figure.png)

All values are HTML-encoded in text and quoted attributes, not rendered as markup. Encoding does not make URLs safe: authors must choose trusted URL schemes, ensure destinations and fragments exist, and avoid untrusted active image content. Links are relative to the generated page. Tables have scoped headers and keyboard-focusable scrolling regions. No component creates headings except `html_requirement`.

The [example site data](../Examples/HtmlSite/data.yaml) and [page](../Examples/HtmlSite/index.html) show a requirement linked to the authored inspection procedure and an in-page, self-contained figure. Its verification status and acceptance values are illustrative, not evidence of completed or approved work.

## `html_code_block(language, code, copy_label)`

Renders escaped code in `<pre><code>` plus a copy button and live status element. `language` becomes a CSS class name; this kit does not include syntax highlighting. The button stays hidden unless `site.js` finds the Clipboard API. Without that API or JavaScript, code remains readable and selectable for manual copying; see [JavaScript asset behavior](html-kit-assets.md).

![Code block without JavaScript enhancement](images/html-kit/code-block.png)
