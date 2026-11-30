# HTML sites

Render HTML templates and build standalone offline documentation sites.

## Render a complete HTML template

The normal single-template command preserves HTML as text and resolves includes relative to the file containing each include:

```powershell
rtemplates Examples/HtmlSite/single.html --data Examples/HtmlSite/data.yaml --output Examples/Output/single.html
```

The [complete page](../Examples/HtmlSite/single.html) imports the kit definitions and includes a [partial](../Examples/HtmlSite/partials/welcome.html). Its output uses inline styling and can be opened from disk without assets. This command does not convert Markdown.

The sample's introduction retains its original wording about JSON so the rendered output stays unchanged; its data source is now YAML.

## Build a standalone documentation site

```powershell
rtemplates build Examples/HtmlSite/manifest.json --output Examples/Output
```

Open `Examples/Output/index.html` directly in a browser. The [example manifest](../Examples/HtmlSite/manifest.json) renders complete HTML templates and a Markdown document, imports kit definitions, loads procedure data from YAML, and copies assets. For example, these entries publish the index and assets:

```json
{
  "files": [
    { "source": "../../HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "../../HtmlKit/site.js", "output": "assets/site.js" }
  ],
  "documents": [
    { "template": "index.html", "data": "data.yaml", "imports": ["../../HtmlKit/components.html"], "output": "index.html" }
  ]
}
```

The [HTML Kit](../HtmlKit/README.md) provides reusable definitions and assets. Each example page calls its chosen components in its own order and supplies its document structure and navigation. Its document ID, index, breadcrumbs, adjacent-page links, and table of contents consume explicitly authored template data; they are not generated from the manifest. Asset paths are relative to each generated page.

Source paths in the manifest are relative to the manifest; output paths are relative to the output directory. The builder writes rendered text unchanged regardless of file extension. It does not convert Markdown or add a shell.

The example includes semantic navigation, keyboard focus, a skip link, and print styling. Content and navigation work without JavaScript. The kit makes no network requests; authors are responsible for any links, images, fonts, scripts, or styles they add.

## Document identity, navigation, and reference content

The optional `html_document_id` definition displays one user-provided document identifier. It is not a revision-control or approval field. Navigation definitions accept explicit data: site-index items have `href` and `title`; breadcrumb items have `href` and `title`, with the current page title supplied separately; adjacent-page items have `rel`, `href`, and visible `label`; and table-of-contents items have an `id` and `title` matching authored heading IDs. Links and IDs remain the page author's responsibility, and URL values are not validated.

The library also provides `html_note`, `html_warning`, and `html_caution` callouts; `html_data_table` for captioned tables whose first column is a row heading; `html_revision_history` for `revision`, `date`, and `change` rows; and `html_code_block` for escaped code text. The table container is horizontally scrollable and keyboard-focusable. Copy controls are progressive enhancement: the button is available only when the Clipboard API is available, failures are announced, and code stays selectable without JavaScript. All prose/data values are HTML-encoded; callout content and code are text, not trusted HTML fragments.

## Sequential procedures

The [kit definition library](../HtmlKit/components.html) is reusable across pages and projects. In a manifest document, add `"imports": ["../../HtmlKit/components.html"]` (relative to that manifest), and supply a `procedure` object in its data file, as in the [example procedure data](../Examples/HtmlSite/procedure.yaml). JSON manifest parameters can also provide the object. The page template calls the definition:

```text
{% CALL "html_procedure" WITH procedure %}
```

The object requires `id` (a page-unique heading ID), `title`, `instructions`, and a `steps` array. Every step requires `kind`, `title`, `description`, `details` (an array of strings, possibly empty), and `confirmation`. Choose a `kind` and add its fields:

- `text`: `fieldLabel` and `fieldName` for a text record field.
- `manual`: `expected`, `resultLabel`, and a page-unique `resultName` for the pass/fail/not-applicable radio group.
- `numeric`: `min` and `max` as finite decimal strings, `readingLabel` (including units), `readingName`, `notApplicableName`, and `notApplicableLabel`. State the inclusive limits and units in the visible description.
- `file-regex`: `fileLabel`, `fileName`, `pattern`, and `flags`. The procedure author supplies a trusted regular expression; the operator selects a UTF-8 text file. Supported flags are `i`, `m`, `s`, and `u`. Lookarounds, named/special groups other than `(?:...)`, backreferences, and repeated groups containing nested groups, alternation, or repetition are rejected to reduce common catastrophic-regex cases.

Field names identify exported values and radio groups must be unique on the page. The library HTML-encodes data in text and quoted attributes, but authors must still choose valid, unique IDs and field names and trusted procedure instructions. All steps rendered by this library include a confirmation; the kind-specific controls and number of steps come from the procedure data. The example's two numeric limits are illustrative, not approved equipment criteria.

Authors can also supply their own markup: use a `<section data-procedure>` containing an ordered list of `<li data-procedure-step>` items. Give each step a heading with `tabindex="-1"` so the kit can move keyboard focus to it as the user advances. Add a checkbox with `data-step-confirm` when the user must confirm a result before proceeding:

```html
<section class="procedure" data-procedure aria-labelledby="procedure-title">
  <h2 id="procedure-title">Inspection</h2>
  <ol>
    <li data-procedure-step>
      <h3 tabindex="-1">Step 1: Check the setup</h3>
      <p>Verify the setup against the approved work instructions.</p>
      <label><input type="checkbox" data-step-confirm> I confirmed the expected result.</label>
    </li>
    <li data-procedure-step>
      <h3 tabindex="-1">Step 2: Record the result</h3>
      <label>Observed reading <input type="text" inputmode="decimal"></label>
    </li>
  </ol>
</section>
```

For procedures with at least one step, the kit adds a progress announcement and a **Next step** button, disables it until the current step's confirmation is checked, and moves focus to each new step. The final control becomes **Finish procedure**. Multi-step procedures also have a **Previous step** button to revisit earlier steps; moving back without editing does not undo completion. A finished procedure is not an overall pass; failed and not-applicable results can be confirmed and advanced. Changing a result clears that step's confirmation. Editing an entered field after finishing requires finishing again and, if the edited step has a confirmation, reconfirming it. Later steps retain their values and confirmations, but each step must satisfy its gate when moving forward.

Result recording is optional per step:

- For a manual result, set `data-step-result="manual"` on the step and use a labeled radio group whose three inputs have `data-result-choice` and values `pass`, `fail`, and `not-applicable`. All three must share a nonempty `name` unique to that group on the page.
- For a numeric result, set `data-step-result="numeric"` and finite decimal `data-result-min` and `data-result-max` attributes on the step. Supply a labeled input with `data-result-reading` and a labeled checkbox with `data-result-not-applicable`. State the units and inclusive limits visibly in the procedure. Values on either boundary pass; a valid reading outside the range fails. A missing or invalid reading cannot advance unless not applicable is explicitly checked. Do not set input `min` or `max` if a failed reading should remain recordable.
- For a file-regex result, set `data-step-result="file-regex"`, `data-result-pattern`, and `data-result-flags` on the step. Supply a labeled `<input type="file" data-result-file>`. A valid UTF-8 file with a match passes; a valid file without a match fails. Missing files, invalid UTF-8, and invalid criteria cannot advance. Selecting a different file clears confirmation and reruns the check. The complete file is read into browser memory and checked locally; there is no size cap, so large files may slow the browser or exhaust memory. The authored pattern runs synchronously; avoid ambiguous or nested repetition. File contents and filename are not persisted, transmitted, or included in CSV; only the pass/fail result is exported.
- Include `data-step-confirm` to require explicit confirmation in addition to the result. Add meaningful labels and `name` attributes to fields that should appear in the record. Invalid result configuration displays an error and leaves all steps visible rather than enabling a misleading procedure.

**Download CSV record** is available throughout an enhanced procedure, including before completion. The CSV has `step`, `heading`, `kind`, `field`, and `value` columns, with a row for each step and rows for its result, confirmation, and named fields. Unselected radio groups and empty fields are included; checkboxes are `yes` or `no`. Disabled controls and file inputs are excluded, and a multi-select uses one row per selected value. Text starting with a spreadsheet formula character or tab/newline is prefixed with an apostrophe to reduce formula execution risk; this changes the exported cell text. Treat the file as sensitive if the entered values are sensitive and store it appropriately. The export is not an authorized work record or electronic signature.

Inputs stay in the current page until the user explicitly downloads a CSV; the kit does not automatically persist, submit, or transmit them. Without JavaScript, every step remains visible but results are not calculated and CSV download is unavailable. Print styling reveals every step and hides interactive procedure controls. See the [inspection page template](../Examples/HtmlSite/procedure.html) and its [YAML data](../Examples/HtmlSite/procedure.yaml).

### Browser verification checklist

Build the example as above and open `procedures/inspection.html` directly from the output directory, including its copied assets. With a keyboard, verify confirmation gating, focus moving between headings with previous and next, and the finish announcement. Revisit a completed step without editing and verify completion remains; edit an earlier result and verify reconfirmation and finishing are required without clearing later values. Check manual pass, fail, and not applicable; test numeric values at and outside both limits, an empty reading, and explicit not applicable. For file verification, check a matching UTF-8 file, a non-matching file, invalid UTF-8, a missing selection, and a changed file; verify no content or filename appears in CSV. Check a single-step procedure's gate, finish control, and CSV export. Download the CSV before and after finishing and inspect its contents and escaping. On the index page, check the document ID, site index, callouts, responsive tables, revision history, escaped code, and copy success/failure or unavailable-clipboard fallback. Repeat with JavaScript disabled and in print preview for both authored and generated steps: all steps must remain readable and procedure controls must not print. Check status announcements with an assistive technology where available. To check isolation, repeat with two procedures whose radio group names differ. The functional JavaScript tests can be run with `node --test HtmlKit\tests\procedure.test.js`; Node is not required by generated pages.

## Trust and template delimiters

Templates, data, HTML fragments, shell and assets are trusted inputs. Ordinary expressions interpolate values without HTML escaping or sanitization. Use `{% EMIT HTML VALUE value %}` for untrusted text or quoted HTML attribute values, as shown in the HTML example; this does not validate URLs or sanitize markup. Authors remain responsible for safe URLs and content.

Template delimiters in source code snippets are parsed as template syntax, including inside HTML code blocks. Store literal delimiters in data and interpolate them instead, as in the [example fragment](../Examples/HtmlSite/pages/intro.html); inserted data is not parsed again as a template.

Output/dependency conflict checks compare normalized paths case-insensitively on every platform. These checks do not resolve symbolic links, junctions, hard links or every filesystem-specific alias; avoid aliases between sources and output. A write failure can leave some output files updated.

## Example sources

- [HTML site example](../Examples/HtmlSite)
- [Standalone HTML Kit](../HtmlKit/README.md)
- [Manifest reference](manifests.md)
- [This page's source template](../Examples/Templates/Docs/html-sites.md)

## Regenerate this documentation

Run from the repository root:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/Templates/Docs/manifest.json --output Docs
```

Use `--framework net6.0` with the .NET 6 SDK or `--framework net8.0` with the .NET 8 SDK. Each framework produces the same generated documentation.

The checked-in files under `Docs` are generated output. Edit sources under `Examples/Templates/Docs` and regenerate rather than editing generated pages directly.
