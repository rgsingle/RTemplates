# HTML Kit

The top-level `HtmlKit` directory is a standalone, offline HTML template and asset set for manifest-generated documentation sites. It is intentionally independent of the `Examples/HtmlSite` sample so another project can reuse it without copying the example pages.

The kit contains:

- `shell.html` — the page template, composed with the built-in `DEFINE`, `CALL`, and `INCLUDE` statements.
- `partials/head.html` and `partials/body.html` — reusable document fragments included by the shell.
- `site.css` — embedded responsive, focus, skip-link, and print styling.
- `site.js` — optional JavaScript enhancement; navigation works without it.

Use the kit in a manifest's `files` array. The first three reserved output paths identify the shell and embedded assets; include the partials as well to copy the complete kit into the project output:

```json
{
  "files": [
    { "source": "HtmlKit/shell.html", "output": "HtmlKit/shell.html" },
    { "source": "HtmlKit/site.css", "output": "HtmlKit/site.css" },
    { "source": "HtmlKit/site.js", "output": "HtmlKit/site.js" },
    { "source": "HtmlKit/partials/head.html", "output": "HtmlKit/partials/head.html" },
    { "source": "HtmlKit/partials/body.html", "output": "HtmlKit/partials/body.html" }
  ]
}
```

Manifest source paths are relative to the manifest; copied-file destinations must stay inside the selected output directory. File copies preserve bytes and are not interpreted as templates. When HTML is generated, the builder compiles `shell.html` and its includes using the normal template engine, then supplies `title`, `style`, `script`, `top`, `toc`, `content`, and `bottom` values. Include dependencies are protected from output collisions. CSS and JavaScript are embedded into the shell as text and checked for closing `style` or `script` tags. Any manifest that emits HTML must include the three reserved destinations. See [HTML site documentation](../Docs/html-sites.md) and the [complete site example](../Examples/HtmlSite/manifest.json).
