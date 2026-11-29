[index.md](index.md) / errors

# Errors and troubleshooting

Diagnose source, expression, context, dependency, and publication failures.

## Parse errors

Unterminated delimiters, unknown statements, mismatched block ends, invalid arguments, and invalid procedure interfaces throw `TemplateParseException`. `Position` is the zero-based character offset. File-backed failures also expose source path, line, and column metadata.

## Expression and render errors

`Template.Render` throws `TemplateRenderException` for expression and render failures. Its `InnerException` preserves the original error, such as `ExpressionParseException` for invalid expressions, `KeyNotFoundException` for a missing `FOREACH` collection or mapped `INCLUDE` variable, or `InvalidOperationException` for a wrong loop type or null output expression. This changes the outer exception type: callers that previously caught those errors around `Render` should catch `TemplateRenderException` and inspect `InnerException`. Parsing during template construction and direct use of the expression parser are unchanged.

FOREACH expression indexing can also report missing keys or invalid indexes. Null and non-array collection results are rejected.

`Location` identifies the source file and failure position. `Offset` is zero-based in UTF-16 code units; `Line` and `Column` are one-based, with columns also counting UTF-16 code units. Expression parser errors use their expression-relative position; runtime evaluation errors identify the expression start when no more precise position is available. `Frames` lists actual `INCLUDE` and `CALL` sites from outermost to innermost. Imported definition errors identify the definition file and runtime call chain, not an inferred import route.

For example, the CLI reports a failing expression in an included file and its caller:

```text
Error: Unknown identifier 'missing' (/templates/child.md:2:5)
  INCLUDE /templates/child.md at /templates/page.md:4:1
```

## Source graph errors

Missing files produce `FileNotFoundException`. Circular include/import graphs and recursive definitions are rejected. Imported libraries cannot emit ordinary page content.

## CLI and manifest errors

The CLI prints failures to standard error and exits nonzero. Check entry paths against the working directory and include/import paths against their containing source. Manifest builds reject overlapping sources and destinations before publication.

The `check` commands report the first validation or render failure without publishing output. Manifest check errors during compilation or rendering identify the document and preserve the underlying message. A successful check only covers the supplied data and cannot guarantee a later write will succeed.

## Example sources

- [Reusable procedure validation examples](../Examples/Templates/procedures/common.md)
- [Nested include path example](../Examples/Templates/chapters/deployment.md)
- [Working manifest](../Examples/manifest.json)
- [This page's source template](../Examples/Templates/Docs/errors.md)


[← Previous: cli](cli.md) · [Back to index.md](index.md) · [Next: html\-sites →](html-sites.md)
