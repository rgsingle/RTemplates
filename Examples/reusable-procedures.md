# Reusable test procedures

The reusable procedure example generates two specialized procedures from one definition library and one entry template. It demonstrates shared setup, safety, execution, verification, and teardown blocks without copying procedure bodies.

Run the manifest build from the repository root:

```powershell
dotnet run --project RTemplates/RTemplates.csproj --framework net10.0 -- build Examples/manifest.json --output Examples/Output
```

The manifest imports [`Templates/procedures/common.md`](Templates/procedures/common.md) once for the build. Each procedure document uses [`Templates/run-procedure.md`](Templates/run-procedure.md), the shared [`Data/procedures.json`](Data/procedures.json) context, and a small `parameters` object for equipment-specific values.

The definition library declares separate setup, safety, execution, verification, and teardown subprocedures. The `test_procedure` definition composes those blocks in a consistent order:

```text
{% DEFINE "test_procedure" WITH title, equipment, holdPoint, stimulus, limit %}
# {{ title }}

{% CALL "setup" WITH equipment %}
{% CALL "safety" WITH holdPoint %}
{% CALL "execute" WITH stimulus %}
{% CALL "verify" WITH limit %}
{% CALL "teardown" WITH equipment %}
{% ENDDEFINE %}
```

The entry template is intentionally small:

```text
{% CALL "test_procedure" WITH title, equipment, holdPoint, stimulus, limit %}
```

The oscilloscope and meter entries share the same procedure structure. Their manifest `parameters` replace the relevant top-level values from `Data/procedures.json`, while values not overridden, such as `holdPoint`, remain shared.

Review the generated `Examples/Output/procedures/oscilloscope.md` and `Examples/Output/procedures/meter.md` after building. The definition library is a source dependency and is not emitted as a separate document.
