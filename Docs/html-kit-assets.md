# HTML Kit assets

Understand the local stylesheet and JavaScript enhancements shipped with the kit.

The kit has two optional local assets. Copy them through a manifest `files` array, then link them from the authored HTML page with `html_site_assets` or explicit `<link>`/`<script>` elements. Paths are relative to the manifest when copied and to each generated page when linked. Neither asset makes a network request or requires a server.

## `site.css`

Provides the baseline page layout and component presentation:

- Skip-link, focus-visible, navigation, callout, table, and code-block styling.
- Responsive horizontal scrolling for wide tables, with a focus outline on the scroll region.
- Procedure steps and controls, including visible disabled states.
- Print rules that reveal every procedure step, hide interactive controls and navigation, allow tables and code to print, and avoid splitting individual steps where possible.
- Forced-colors adjustments for callouts and table borders.

The stylesheet does not add structure or content; use the corresponding semantic markup and definitions from the [page](html-kit-pages.md) and [content](html-kit-content.md) references. Without this file, generated content still exists but uses browser-default styling.

## `site.js`

Adds progressive enhancements after page content is available:

- Sequential controls for `[data-procedure]` lists: confirmation/result gating, previous/next/finish controls, heading focus movement, and live status messages.
- Optional manual, numeric, and author-configured UTF-8 text-file regex result checks.
- Explicit CSV export of entered values, with spreadsheet-formula mitigation; file contents and filenames are excluded.
- Code-copy controls when the browser Clipboard API is available, with an announced manual-copy fallback on failure.

The script does not automatically save, submit, or transmit entered data. File verification reads the selected file locally into browser memory; it has no size limit, so very large files can affect memory and responsiveness. Procedure criteria and templates are trusted author inputs. If JavaScript is disabled or initialization rejects invalid procedure markup, procedure content remains visible instead of being silently hidden. See the [procedure reference](html-kit-procedures.md) for boundaries and the [sequential procedure guide](html-sites.md#sequential-procedures) for detailed behavior.
