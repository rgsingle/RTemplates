# HTML Kit

The top-level `HtmlKit` directory is a standalone, offline HTML shell and asset set for manifest-generated documentation sites. It is intentionally independent of the `Examples/HtmlSite` sample so another project can reuse it without copying the example pages.

The files are:

- `shell.html` — the complete HTML document shell.
- `site.css` — embedded responsive, focus, skip-link, and print styling.
- `site.js` — optional JavaScript enhancement; navigation works without it.

Use the kit in a manifest's `files` array. The reserved output paths identify the shell and embedded assets, and the same entries copy the assets into the project output:

```json
{
  "files": [
    { "source": "HtmlKit/shell.html", "output": "HtmlKit/shell.html" },
    { "source": "HtmlKit/site.css", "output": "HtmlKit/site.css" },
    { "source": "HtmlKit/site.js", "output": "HtmlKit/site.js" }
  ]
}
```

Manifest source paths are relative to the manifest; copied-file destinations must stay inside the selected output directory. Copies preserve bytes and are not interpreted as templates. Any manifest that emits HTML must include all three reserved destinations. The kit shell requires exactly one each of the `TITLE`, `STYLE`, `SCRIPT`, `TOP`, `TOC`, `CONTENT`, and `BOTTOM` markers. See [HTML site documentation](../Docs/html-sites.md) and the [complete site example](../Examples/HtmlSite/manifest.json).
