{% INCLUDE "partials/page-header.md" %}
## What you will build

Follow these steps to create a complete offline site: an introduction with two requirements, and two procedures that reference them. The finished files match the [example site](../Examples/HtmlSite). The engineering scenario and limits are illustrative training data, not approved criteria or evidence that work was performed.

You need the repository (the kit is not included in the release package), a browser, and either the release executable or a .NET SDK; see [Getting started](getting-started.md). Run commands from the repository root. To work alongside the existing example, create `Examples/TutorialSite` with `pages` and `partials` subdirectories. Keep it at that location so the relative kit paths below work. The commands later write to `Examples/TutorialOutput`, not the checked-in example.

Create each file below with the **entire** corresponding code block, including all lines. Use UTF-8. You can compare your work to [Examples/HtmlSite](../Examples/HtmlSite).

## 1. Declare the site build

Create `Examples/TutorialSite/manifest.json`:

```json
{
  "files": [
    { "source": "../../HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "../../HtmlKit/site.js", "output": "assets/site.js" }
  ],
  "documents": [
    { "template": "index.html", "data": "data.yaml", "imports": ["../../HtmlKit/components.html"], "output": "index.html" },
    {
      "template": "procedure.html",
      "data": "procedure.yaml",
      "imports": ["../../HtmlKit/components.html"],
      "output": "procedures/inspection.html"
    },
    {
      "template": "procedure.html",
      "data": "reference.yaml",
      "imports": ["../../HtmlKit/components.html"],
      "output": "procedures/reference.html"
    },
    { "template": "pages/notes.md", "data": "data.yaml", "output": "notes.md" }
  ]
}
```

`files` copies the kit stylesheet and script; `source` is relative to the manifest and `output` is relative to the build output directory. Each `documents` item selects a `template`, a YAML `data` file, the definition-library `imports`, and an output path. The two procedure entries use the same template with different data and produce different pages. The fourth entry copies a rendered Markdown note: the builder does **not** convert Markdown to HTML. There is no implicit navigation: its links are authored in templates and data.

## 2. Create the introduction template

Create `Examples/TutorialSite/index.html`:

```html
<!doctype html>
<html lang="en">
<head>
{{ statementOpen }} CALL "html_metadata" WITH "Offline documentation" AS title {{ statementEnd }}
{{ statementOpen }} CALL "html_site_assets" WITH "assets/site.css" AS stylesheet, "assets/site.js" AS script {{ statementEnd }}
</head>
<body>
{{ statementOpen }} CALL "html_skip_link" {{ statementEnd }}
{{ statementOpen }} CALL "html_document_id" WITH documentId AS document_id {{ statementEnd }}
  <nav aria-label="Documents"><a href="procedures/inspection.html">Inspection procedure</a> | <a href="notes.md">Notes</a></nav>
  <main id="main">
{{ statementOpen }} CALL "html_site_index" WITH documentPages AS pages {{ statementEnd }}
{{ statementOpen }} INCLUDE "pages/intro.html" {{ statementEnd }}
    <section aria-labelledby="engineering-reference">
      <h2 id="engineering-reference">Engineering reference examples</h2>
{{ statementOpen }} CALL "html_note" WITH "Offline behavior" AS title, "All example assets are local; no server or network request is required." AS content {{ statementEnd }}
{{ statementOpen }} CALL "html_warning" WITH "Trusted templates" AS title, "Template authors remain responsible for safe URLs and trusted source content." AS content {{ statementEnd }}
{{ statementOpen }} CALL "html_caution" WITH "Training data" AS title, "Example acceptance values are illustrative and are not approved work criteria." AS content {{ statementEnd }}
{{ statementOpen }} CALL "html_data_table" WITH "Requirements example" AS caption, referenceHeaders AS headers, referenceRows AS rows {{ statementEnd }}
{{ statementOpen }} CALL "html_requirement" WITH exampleRequirement AS requirement {{ statementEnd }}
{{ statementOpen }} CALL "html_requirement" WITH referenceRequirement AS requirement {{ statementEnd }}
      <p>See <a href="#figure-setup">Figure 1</a> for the illustrative setup.</p>
{{ statementOpen }} CALL "html_traceability" WITH "Requirement traceability" AS caption, exampleTraceability AS links {{ statementEnd }}
{{ statementOpen }} CALL "html_verification_summary" WITH "Illustrative verification summary" AS caption, exampleVerification AS results {{ statementEnd }}
      <h3>Glossary</h3>
{{ statementOpen }} CALL "html_glossary" WITH exampleGlossary AS entries {{ statementEnd }}
{{ statementOpen }} CALL "html_figure" WITH exampleFigure AS figure {{ statementEnd }}
{{ statementOpen }} CALL "html_revision_history" WITH revisionHistory AS revisions {{ statementEnd }}
{{ statementOpen }} CALL "html_code_block" WITH "powershell" AS language, codeExample AS code, "Copy command" AS copy_label {{ statementEnd }}
    </section>
  </main>
</body>
</html>
```

The template supplies the complete HTML document and language. `html_metadata` supplies the charset, viewport, and title; `html_site_assets` emits links to the copied assets. The body uses `html_skip_link` (targeting `main`), `html_document_id`, and an ordinary navigation link. Inside `main`, `html_site_index` uses the page list in YAML, and the relative `INCLUDE` inserts the introduction partial.

The engineering section illustrates all content components: `html_note`, `html_warning`, and `html_caution` call the internal `html_callout` helper; `html_data_table` displays a caption, headings, and rows; `html_requirement` renders each requirement with its own heading ID. `html_traceability` links each requirement to a procedure; `html_verification_summary` explicitly marks each example unperformed, not evidence. `html_glossary`, `html_figure`, `html_revision_history`, and `html_code_block` render the remaining structured content. The figure's alternative text and ID come from data, as do the code sample and revision entries.

## 3. Add the introduction partials and note

Create `Examples/TutorialSite/pages/intro.html`:

```html
<h1>{{ statementOpen }} EMIT HTML VALUE title {{ statementEnd }}</h1>
{{ statementOpen }} INCLUDE "../partials/site-intro.html" {{ statementEnd }}
<h2>Getting around</h2>
<p>Use the document links to explore this offline site.</p>
<h2>Template syntax</h2>
<p>For example, write <code>{{ expressionOpen }} expressionOpen {{ expressionEnd }} title {{ expressionOpen }} expressionEnd {{ expressionEnd }}</code> in a template.</p>
```

This partial uses `title`, emits it as HTML-encoded text, then includes a second partial relative to its own directory. `expressionOpen` and `expressionEnd` are data values used to show template syntax literally.

Create `Examples/TutorialSite/partials/site-intro.html`:

```html
<p>{{ statementOpen }} EMIT HTML VALUE introduction {{ statementEnd }}</p>
```

The inner partial emits the `introduction` value, HTML-encoded. Includes inherit the caller's data. Create `Examples/TutorialSite/pages/notes.md`:

```markdown
# Markdown notes

This page remains Markdown and is linked from the authored HTML index.
```

This optional, linked Markdown document is included to show that a manifest can publish other text alongside HTML. A browser may display Markdown as text instead of rendering it.

## 4. Supply introduction data

Create `Examples/TutorialSite/data.yaml`:

```yaml
title: "Offline documentation"
documentId: "ENG-TRN-001"
documentPages:
  - href: "index.html"
    title: "Offline documentation"
  - href: "procedures/inspection.html"
    title: "Inspection procedure"
  - href: "procedures/reference.html"
    title: "Reference check procedure"
  - href: "notes.md"
    title: "Notes"
procedureBreadcrumbs:
  - href: "../index.html"
    title: "Documents"
procedureCurrentTitle: "Inspection procedure"
procedureNavigation:
  - rel: "prev"
    href: "../index.html"
    label: "Previous: Offline documentation"
procedureSections:
  - id: "walkthrough"
    title: "Procedure walkthrough"
  - id: "inspection-title"
    title: "Inspection"
referenceHeaders:
  - "Requirement"
  - "Example acceptance criteria"
referenceRows:
  -
    - "REQ-001"
    - "Pages open from disk without a server."
  -
    - "REQ-002"
    - "Procedure results stay in the current page until a CSV is explicitly downloaded."
exampleRequirement:
  id: "req-inspection"
  identifier: "REQ-TRN-003"
  title: "Inspect the setup"
  statement: "Before taking the illustrative reference reading, inspect the instrument and leads for damage."
referenceRequirement:
  id: "req-reference"
  identifier: "REQ-TRN-004"
  title: "Check the reference"
  statement: "For training, compare the simulated reference reading with the illustrative range in the reference check procedure."
exampleTraceability:
  - requirementHref: "#req-inspection"
    requirementLabel: "REQ-TRN-003"
    testHref: "procedures/inspection.html#inspection-title"
    testLabel: "Bench instrument inspection procedure"
  - requirementHref: "#req-reference"
    requirementLabel: "REQ-TRN-004"
    testHref: "procedures/reference.html#reference-title"
    testLabel: "Reference check procedure"
exampleVerification:
  - item: "REQ-TRN-003"
    result: "Not performed (training example)"
    evidenceHref: "procedures/inspection.html#inspection-title"
    evidenceLabel: "Procedure reference (no execution evidence)"
  - item: "REQ-TRN-004"
    result: "Not performed (training example)"
    evidenceHref: "procedures/reference.html#reference-title"
    evidenceLabel: "Procedure reference (no execution evidence)"
exampleGlossary:
  - term: "V"
    definition: "Volt, a unit of electric potential."
exampleFigure:
  id: "figure-setup"
  src: 'data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20width%3D%22240%22%20height%3D%2260%22%20viewBox%3D%220%200%20240%2060%22%3E%3Crect%20x%3D%221%22%20y%3D%221%22%20width%3D%22238%22%20height%3D%2258%22%20fill%3D%22%23f6f8fa%22%20stroke%3D%22%2324292f%22%2F%3E%3Ctext%20x%3D%22120%22%20y%3D%2235%22%20text-anchor%3D%22middle%22%3EInstrument%20and%20leads%3C%2Ftext%3E%3C%2Fsvg%3E'
  alt: "Illustrative instrument and leads label."
  caption: "Figure 1. Illustrative inspection setup."
revisionHistory:
  - revision: "0.1"
    date: "2026-11-29"
    change: "Initial training example."
codeExample: 'Write-Output "<ready> & checked"'
introduction: "This page was rendered from an HTML template and YAML data."
expressionOpen: "{{ expressionOpen }}"
expressionEnd: "{{ expressionEnd }}"
```

`documentPages` supplies the site-index links relative to the generated introduction. The `procedureBreadcrumbs`, `procedureCurrentTitle`, `procedureNavigation`, and `procedureSections` entries are retained for the broader example data but the two procedure outputs use their own YAML files below. `referenceHeaders` and `referenceRows` supply the table. `exampleRequirement` and `referenceRequirement` provide unique heading IDs, labels, and statements. Each `exampleTraceability` row points to one of those IDs and to the corresponding procedure heading; `exampleVerification` uses the same procedure references but says the work was not performed. `exampleGlossary`, `exampleFigure`, `revisionHistory`, and `codeExample` supply the remaining content. The figure is an embedded local SVG data URL; its `alt` text describes it. Finally, `introduction` is used by the partial and the two expression delimiters display literal template syntax.

## 5. Create the reusable procedure template

Create `Examples/TutorialSite/procedure.html`:

```html
<!doctype html>
<html lang="en">
<head>
{{ statementOpen }} CALL "html_metadata" WITH procedureCurrentTitle AS title {{ statementEnd }}
{{ statementOpen }} CALL "html_site_assets" WITH "../assets/site.css" AS stylesheet, "../assets/site.js" AS script {{ statementEnd }}
</head>
<body>
{{ statementOpen }} CALL "html_skip_link" {{ statementEnd }}
{{ statementOpen }} CALL "html_document_id" WITH documentId AS document_id {{ statementEnd }}
{{ statementOpen }} CALL "html_breadcrumbs" WITH procedureBreadcrumbs AS breadcrumbs, procedureCurrentTitle AS current_title {{ statementEnd }}
{{ statementOpen }} CALL "html_table_of_contents" WITH procedureSections AS sections {{ statementEnd }}
  <main id="main">
    <h1 id="walkthrough">{{ statementOpen }} EMIT HTML VALUE procedureCurrentTitle {{ statementEnd }} walkthrough</h1>
    <p>See <a href="{{ statementOpen }} EMIT HTML VALUE requirementHref {{ statementEnd }}">{{ statementOpen }} EMIT HTML VALUE requirementLabel {{ statementEnd }}</a> for the requirement this procedure illustrates. This sample has an ordered checklist, expected results, record fields, and a confirmation gate before advancing.</p>
    <p><strong>Training example:</strong> Follow approved site procedures and equipment instructions. This page does not submit or store entered readings or uploaded text files. File verification is local to this page; a downloaded CSV records only its match result. The CSV may contain sensitive information and is not an authorized work record.</p>
{{ statementOpen }} CALL "html_procedure" WITH procedure {{ statementEnd }}
  </main>
{{ statementOpen }} CALL "html_page_navigation" WITH procedureNavigation AS links {{ statementEnd }}
</body>
</html>
```

Both pages have their own title and document ID. Asset URLs start with `../` because the generated pages live inside `procedures/`, not beside the introduction. `html_breadcrumbs` displays an authored link to the introduction; `html_table_of_contents` links to `walkthrough` and the procedure heading. The requirement link explicitly returns to its introduction anchor. `html_procedure` renders the data object and calls the internal `html_procedure_step` once per step; page authors do not call that helper directly. `html_page_navigation` renders the supplied previous/next links after main. The kit does not derive or validate these URLs.

## 6. Define the inspection procedure

Create `Examples/TutorialSite/procedure.yaml`:

```yaml
documentId: "ENG-TRN-001"
procedureBreadcrumbs:
  - href: "../index.html"
    title: "Documents"
procedureCurrentTitle: "Inspection procedure"
requirementHref: "../index.html#req-inspection"
requirementLabel: "REQ-TRN-003"
procedureNavigation:
  - rel: "prev"
    href: "../index.html"
    label: "Previous: Offline documentation"
  - rel: "next"
    href: "reference.html"
    label: "Next: Reference check procedure"
procedureSections:
  - id: "walkthrough"
    title: "Procedure walkthrough"
  - id: "inspection-title"
    title: "Inspection"
procedure:
  id: "inspection-title"
  title: "Bench instrument inspection"
  instructions: >-
    Complete each step in order. Confirm each result
    to enable the next step.
  steps:
    - kind: "text"
      title: "Identify the instrument"
      description: "Check that the instrument and work order match before testing."
      details:
        - "Compare the asset label with the work order."
        - "Confirm the instrument is within its inspection interval."
      fieldLabel: "Asset or work-order reference"
      fieldName: "asset-reference"
      confirmation: "I confirmed the instrument identity and inspection interval."
    - kind: "manual"
      title: "Inspect the setup"
      description: "Visually inspect the instrument, leads, and approved test setup for damage or loose connections."
      details: []
      expected: "The equipment is intact and the setup matches the approved work instructions."
      resultLabel: "Inspection result"
      resultName: "setup-result"
      confirmation: "I recorded the inspection result."
    - kind: "file-regex"
      title: "Verify the text report"
      description: "Select the UTF-8 test report and confirm that it contains the expected completion line."
      details:
        - |-
          The example criterion is illustrative.
          Use an approved report format and criterion for real work.
      fileLabel: "Select report text file"
      fileName: "report-file"
      pattern: '^STATUS:\s*PASS$'
      flags: "im"
      confirmation: "I verified the selected report against the expected line."
    - kind: "numeric"
      title: "Record a reference reading"
      description: "For this training example, take a simulated reading using a 5 V reference. The illustrative acceptance range is 4.9 to 5.1 V inclusive; use the approved work order for real equipment."
      details: []
      min: "4.9"
      max: "5.1"
      readingLabel: "Observed reading (V)"
      readingName: "observed-reading"
      notApplicableName: "reading-not-applicable"
      notApplicableLabel: "This reading is not applicable."
      confirmation: "I recorded the reading or marked it not applicable."
    - kind: "text"
      title: "Record the disposition"
      description: "Document the result in the authorized work record and follow the approved process for any out-of-range result."
      details: []
      fieldLabel: "Disposition or work-record reference"
      fieldName: "disposition"
      confirmation: "I recorded the disposition and completed the work-order checks."
```

The top-level fields supply the template's document ID, breadcrumb, page title, requirement link, table of contents, and adjacent-page links. The `procedure.id` is the heading targeted by both the table of contents and introduction traceability. `title` and `instructions` introduce the ordered `steps`. Every step supplies `kind`, `title`, `description`, `details` (possibly empty), and `confirmation`.

The `text` steps use `fieldLabel` and `fieldName` for recorded text. The `manual` step uses `expected`, `resultLabel`, and `resultName` for pass/fail/not-applicable choices. The `file-regex` step uses `fileLabel`, `fileName`, `pattern`, and `flags` to check a local UTF-8 file; its criterion is illustrative. The `numeric` step provides `min` and `max`, a labeled reading, and a labeled not-applicable control. Its description states units and inclusive limits. Choose unique field names and radio-group names per page.

## 7. Define the reference-check procedure

Create `Examples/TutorialSite/reference.yaml`:

```yaml
documentId: "ENG-TRN-002"
procedureBreadcrumbs:
  - href: "../index.html"
    title: "Documents"
procedureCurrentTitle: "Reference check procedure"
requirementHref: "../index.html#req-reference"
requirementLabel: "REQ-TRN-004"
procedureNavigation:
  - rel: "prev"
    href: "inspection.html"
    label: "Previous: Inspection procedure"
  - rel: "next"
    href: "../index.html"
    label: "Next: Offline documentation"
procedureSections:
  - id: "walkthrough"
    title: "Procedure walkthrough"
  - id: "reference-title"
    title: "Reference check"
procedure:
  id: "reference-title"
  title: "Reference check"
  instructions: "Use simulated values for this training exercise and confirm each step."
  steps:
    - kind: "manual"
      title: "Check the setup"
      description: "For this exercise, confirm that the simulated reference and meter are identified."
      details: []
      expected: "The simulated setup matches the training work order."
      resultLabel: "Setup result"
      resultName: "reference-setup-result"
      confirmation: "I recorded the setup result."
    - kind: "numeric"
      title: "Compare the reading"
      description: "Record a simulated 5 V reference reading. The illustrative inclusive range is 4.9 to 5.1 V; it is not an approved acceptance criterion."
      details: []
      min: "4.9"
      max: "5.1"
      readingLabel: "Simulated reading (V)"
      readingName: "reference-reading"
      notApplicableName: "reference-not-applicable"
      notApplicableLabel: "This reading is not applicable."
      confirmation: "I recorded the reading or marked it not applicable."
```

This second data file supplies the same template fields with different document and heading IDs. `requirementHref` targets `req-reference` in the introduction, while the introduction's traceability row targets `reference-title` here. Its `manual` and `numeric` steps illustrate a simulated reference check. The previous link reaches the inspection page; the next link returns to the introduction. The range of 4.9–5.1 V is illustrative only.

## 8. Build and verify

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- check manifest Examples/TutorialSite/manifest.json --output Examples/TutorialOutput
dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 -- build Examples/TutorialSite/manifest.json --output Examples/TutorialOutput
```

Use the corresponding installed target framework, or replace `dotnet run --project RTemplates/RTemplates.csproj --framework net8.0 --` with `rtemplates.exe`. Check renders without publishing; build writes the site and copies its assets. Open `Examples/TutorialOutput/index.html` directly from disk. Follow each requirement's traceability link to its procedure, follow the requirement link back, and try the breadcrumbs, previous/next links, and keyboard skip link. Disable JavaScript and confirm all steps remain readable; check print preview shows every step. Without JavaScript, result calculations, progression, and CSV export are unavailable. The local kit assets make no network requests; browser policies may prevent local file-regex workers or clipboard access. See [assets and browser checks](html-kit-assets.md).

Finishing a procedure does not imply a pass. Entered data stays in the page unless the user downloads a CSV; file contents and filenames are not included. A CSV can contain sensitive entered data and is not an authorized work record. Use approved instructions and record systems for real work. Templates, data, and regex criteria must be trusted; authors must validate URLs, IDs, field names, and destinations because HTML encoding is not URL validation. See [procedure behavior and limits](html-sites.md#sequential-procedures).

## Component inventory

The example exercises every definition in [components.html](../HtmlKit/components.html):

| Purpose | Definitions and example use |
| --- | --- |
| Page shell and navigation | `html_metadata`, `html_site_assets`, `html_skip_link`, `html_document_id`, `html_site_index`, `html_breadcrumbs`, `html_page_navigation`, `html_table_of_contents` |
| Callouts | `html_note`, `html_warning`, `html_caution` call the internal `html_callout` helper |
| Engineering content | `html_data_table`, `html_revision_history`, `html_requirement`, `html_traceability`, `html_verification_summary`, `html_glossary`, `html_figure`, `html_code_block` |
| Procedures | `html_procedure` calls the internal `html_procedure_step` helper for each YAML step |

The helpers are exercised through their public wrappers rather than called independently. See the [component references](html-kit.md) for input contracts and accessibility details.
