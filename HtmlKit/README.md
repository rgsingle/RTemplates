# HTML Kit

The top-level `HtmlKit` directory is a reusable offline HTML template and asset set. It is independent of the `Examples/HtmlSite` sample so another project can reuse it without copying the example pages.

The kit contains:

- `shell.html` — the page template, composed with the built-in `DEFINE`, `CALL`, and `INCLUDE` statements.
- `procedure.html` — definition-only library for rendering a procedure and its steps from data.
- `partials/head.html` and `partials/body.html` — reusable document fragments included by the shell.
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

Manifest source paths are relative to the manifest; copied-file destinations must stay inside the selected output directory. File copies preserve bytes and are not interpreted as templates. The builder does not automatically apply the shell or inject assets. To render `shell.html` directly, provide its `title`, `style`, `script`, `top`, `toc`, `content`, and `bottom` context values; authors are responsible for safe HTML and embedded assets. See [HTML site documentation](../Docs/html-sites.md) and the [site example](../Examples/HtmlSite/manifest.json).

Import `procedure.html` through a manifest document's `imports` array and call `html_procedure` with a `procedure` argument. The [example manifest](../Examples/HtmlSite/manifest.json) supplies its steps in document parameters; the [page template](../Examples/HtmlSite/procedure.html) calls the kit definition. The optional procedure enhancement supports manual and numeric results and an explicit local CSV download. See [sequential procedures](../Docs/html-sites.md#sequential-procedures) for the data contract, privacy limitations, and browser checklist. Node is not needed to use the kit; contributors can run its functional tests with Node 22 or later:

```powershell
node --test HtmlKit\tests\procedure.test.js
```
