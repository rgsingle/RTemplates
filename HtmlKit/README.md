# HTML Kit

The top-level `HtmlKit` directory is a reusable offline HTML template and asset set. It is independent of the `Examples/HtmlSite` sample so another project can reuse it without copying the example pages.

The kit contains:

- `components.html` — definition-only library for head metadata, local asset links, a skip link, and data-driven procedures.
- `site.css` — responsive, focus, skip-link, and print styling.
- `site.js` — optional JavaScript enhancement; navigation works without it.

Copy assets with a manifest's `files` array and link them from complete HTML templates:

```json
{
  "files": [
    { "source": "HtmlKit/site.css", "output": "assets/site.css" },
    { "source": "HtmlKit/site.js", "output": "assets/site.js" }
  ]
}
```

Manifest source paths are relative to the manifest; copied-file destinations must stay inside the selected output directory. File copies preserve bytes and are not interpreted as templates. The builder does not add a shell or inject assets. Import `components.html` via a document's `imports` array or a template `IMPORT`, then call the desired definitions in the page's chosen order. `html_metadata` accepts `title`, `html_site_assets` accepts `stylesheet` and `script` URLs relative to the generated page, and `html_skip_link` targets `#main`. Values are HTML-encoded; authors must choose safe URLs and supply the document structure and navigation. The [site example](../Examples/HtmlSite/manifest.json) links copied assets, while its standalone page uses inline styling.

Call `html_procedure` with a `procedure` argument. The [example manifest](../Examples/HtmlSite/manifest.json) loads its steps from [YAML data](../Examples/HtmlSite/procedure.yaml); the [page template](../Examples/HtmlSite/procedure.html) calls the kit definition. The optional procedure enhancement supports single or multiple steps, revisiting earlier steps, manual and numeric results, and an explicit local CSV download. See [sequential procedures](../Docs/html-sites.md#sequential-procedures) for the data contract, privacy limitations, and browser checklist.

Existing users of `procedure.html` should update imports to `components.html`; the procedure definition names and data contract are unchanged. The former `shell.html` and its head and body partials have been removed: migrate those pages to explicitly authored HTML and calls to the needed components.

Node is not needed to use the kit; contributors can run its functional tests with Node 22 or later:

```powershell
node --test HtmlKit\tests\procedure.test.js
```

The print-output regression runs when Windows Microsoft Edge and `pdftotext` are available; otherwise that test is skipped.
