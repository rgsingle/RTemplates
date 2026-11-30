# HTML Kit content components

Render engineering callouts, reference tables, revision history, and code blocks.

The content definitions provide escaped text for common engineering-documentation blocks. Import them from `HtmlKit/components.html` and call them where the authored page needs them. For the shared arguments and asset behavior, see the [HTML Kit overview](html-kit.md) and [asset reference](html-kit-assets.md).

## `html_callout(kind, label, title, content)`

Renders a text-only `<aside role="note">` with an accessible label. `kind` selects the `callout-{kind}` CSS class; the stylesheet defines visual treatments for `note`, `warning`, and `caution`. Prefer the named wrappers below for those standard kinds. Content is encoded as text, not interpreted as trusted HTML.

## `html_note(title, content)`

Calls `html_callout` with kind and label `note`/`Note`. Use for supplemental information that should not be mistaken for a warning or required action.

## `html_warning(title, content)`

Calls `html_callout` with kind and label `warning`/`Warning`. The warning remains a note landmark; it does not create an alert or enforce a workflow gate.

## `html_caution(title, content)`

Calls `html_callout` with kind and label `caution`/`Caution`. As with other callouts, authors choose the wording and decide where it appears.

## `html_data_table(caption, headers, rows)`

Renders a captioned reference table inside a horizontally scrollable, keyboard-focusable region. `headers` is an array of column-label strings; `rows` is an array of arrays in the same column order. The first cell in each row is rendered as a row heading (`<th scope="row">`); remaining cells are data cells. All cell text is encoded. The component does not validate row lengths or infer units, status, or requirement meaning, so state these clearly in captions and headers.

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

## `html_code_block(language, code, copy_label)`

Renders escaped code in `<pre><code>` plus a copy button and live status element. `language` becomes a CSS class name; this kit does not include syntax highlighting. The button stays hidden unless `site.js` finds the Clipboard API. Without that API or JavaScript, code remains readable and selectable for manual copying; see [JavaScript asset behavior](html-kit-assets.md).
