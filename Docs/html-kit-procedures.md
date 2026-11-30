# HTML Kit procedure components

Use data-driven procedure and step definitions with local progressive enhancement.

The procedure definitions render a data-driven ordered checklist. `html_procedure` is the author-facing entry point; `html_procedure_step` is an internal helper called once for each step. For the complete schema, state transitions, file-verification behavior, CSV limitations, and browser checklist, see [Sequential procedures](html-sites.md#sequential-procedures).

Screenshots are captured from the example site with the local stylesheet and JavaScript disabled.

## `html_procedure(procedure)`

Renders a section with a heading, instructions, and ordered step list.

![Complete example procedure with all steps visible without JavaScript](images/html-kit/procedure.png)

The `procedure` object requires:

- `id`: page-unique heading ID.
- `title` and `instructions`: visible procedure text.
- `steps`: an array. Every step has `kind`, `title`, `description`, `details` (an array of strings, possibly empty), and `confirmation`.

Supported `kind` values are:

- `text`: adds a labeled text field using `fieldLabel` and `fieldName`.
- `manual`: adds expected-result text and pass/fail/not-applicable radio choices using `expected`, `resultLabel`, and `resultName`.
- `numeric`: adds a reading and not-applicable control using `min` and `max` as finite decimal strings, `readingLabel` (including units), `readingName`, `notApplicableName`, and `notApplicableLabel`.
- `file-regex`: adds a UTF-8 text-file selector using `fileLabel` and `fileName`, and the author-supplied `pattern`, `flags`, and optional `timeoutSeconds`. Supported flags are `i`, `m`, `s`, and `u`. Lookarounds, named/special groups other than `(?:...)`, backreferences, and repeated groups containing nested groups, alternation, or repetition are rejected to reduce common catastrophic-regex cases.

Keep IDs and result-field names unique on the page. Numeric units and inclusive limits must also be stated in the visible description. Procedure text, data, and regex criteria are trusted author inputs; emitted values are HTML-encoded but not semantically validated by the template definition.

```text
{% CALL "html_procedure" WITH procedure %}
```

The optional behavior in `site.js` provides step gating, result checks, focus/status updates, and explicit CSV download. Without JavaScript, the authored list remains visible, but results are not calculated and the CSV control is unavailable. A generated CSV is a convenience export, not an authorized work record or signature.

## `html_procedure_step(step, position, kind, details)` — internal

This helper renders one `<li data-procedure-step>` from the parent procedure's step data. The parent supplies the current zero-based `position`, `kind`, and `details` along with the step object; the rendered heading displays a one-based step number and the component emits the kind-specific controls. Page authors should call `html_procedure`, not this helper directly. Its signature is an implementation detail and may change with the parent definition.

![Text step rendered by the internal procedure-step helper](images/html-kit/procedure-step.png)

## Detailed procedure behavior

The component's data contract and behavior are documented in [HTML sites: Sequential procedures](html-sites.md#sequential-procedures), including confirmation rules, file input limitations, CSV privacy boundaries, and keyboard/manual verification steps.
