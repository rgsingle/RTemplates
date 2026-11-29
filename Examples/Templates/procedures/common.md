{% DEFINE "setup" WITH equipment %}
## Setup

1. Connect the {{ equipment }} to the test bench.
2. Confirm the bench is in a known state.
{% ENDDEFINE %}
{% DEFINE "safety" WITH holdPoint %}
## Safety

Do not continue beyond {{ holdPoint }} until the operator confirms the area is safe.
{% ENDDEFINE %}
{% DEFINE "execute" WITH stimulus %}
## Procedure

1. Apply {{ stimulus }}.
2. Record the displayed result.
{% ENDDEFINE %}
{% DEFINE "verify" WITH limit %}
## Verification

Record a pass only when the measured result is at or below {{ limit }}.
{% ENDDEFINE %}
{% DEFINE "teardown" WITH equipment %}
## Teardown

Disconnect {{ equipment }} and restore the bench to its idle state.
{% ENDDEFINE %}
{% DEFINE "test_procedure" WITH title, equipment, holdPoint, stimulus, limit %}
# {{ title }}

{% CALL "setup" WITH equipment %}
{% CALL "safety" WITH holdPoint %}
{% CALL "execute" WITH stimulus %}
{% CALL "verify" WITH limit %}
{% CALL "teardown" WITH equipment %}
{% ENDDEFINE %}
