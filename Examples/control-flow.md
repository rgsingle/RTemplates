# Example: generate a release checklist

This example combines a conditional status with numeric and array loops. It demonstrates how JSON values determine the generated Markdown.

## Command

Run from the repository root:

```sh
dotnet run --project RTemplates -- Examples/Templates/control-flow.md --data Examples/Data/control-flow.json --output Examples/Output/control-flow.md
```

## Before: template

Source file: [`Templates/control-flow.md`](Templates/control-flow.md)

```markdown
# Control flow: generated release checklist

This page demonstrates conditional sections and both loop forms. The statements control which Markdown is emitted; the text and list formatting remain ordinary template content.

## Release status

{% IF isReady %}**Ready:** every required check can be reviewed below.
{% ELSE %}**Not ready:** resolve the outstanding checks before release.
{% ENDIF %}
## Numbered review steps

{% FOR step IN pageCount %}{{ step + 1 }}. Review step {{ step + 1 }}.
{% ENDFOR %}
## Checks

{% FOREACH check IN checks %}- [x] {{ check }}
{% ENDFOREACH %}
```

Input data: [`Data/control-flow.json`](Data/control-flow.json)

```json
{
  "isReady": true,
  "pageCount": 3,
  "checks": ["Build succeeds", "Tests pass", "Docs are current"]
}
```

## After: rendered page

```markdown
# Control flow: generated release checklist

This page demonstrates conditional sections and both loop forms. The statements control which Markdown is emitted; the text and list formatting remain ordinary template content.

## Release status

**Ready:** every required check can be reviewed below.

## Numbered review steps

1. Review step 1.
2. Review step 2.
3. Review step 3.

## Checks

- [x] Build succeeds
- [x] Tests pass
- [x] Docs are current
```
