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
