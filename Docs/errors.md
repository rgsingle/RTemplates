[index.md](index.md) / errors

# Errors and troubleshooting

Diagnose source, expression, context, dependency, and publication failures.

## Parse errors

Unterminated delimiters, unknown statements, mismatched block ends, invalid arguments, and invalid procedure interfaces throw `TemplateParseException`. `Position` is the zero-based character offset. File-backed failures also expose source path, line, and column metadata.

## Expression and render errors

Invalid expressions and unknown variables throw `ExpressionParseException`. A missing `FOREACH` collection or mapped `INCLUDE` variable throws `KeyNotFoundException`. Wrong loop types produce an invalid-operation error, and rendering a null expression result is forbidden.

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


[← Previous: cli](cli.md) · [Back to index.md](index.md)
