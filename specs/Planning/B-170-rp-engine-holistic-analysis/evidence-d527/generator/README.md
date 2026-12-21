# Regenerating candidate exports

Run from the repository root with the permanent DbQuery dispatcher, for example:

```powershell
dotnet run --project DreamGenClone.DbQuery -- sql specs/Planning/B-170-rp-engine-holistic-analysis/evidence-d527/generator/operator-rows.sql
dotnet run --project DreamGenClone.DbQuery -- sql specs/Planning/B-170-rp-engine-holistic-analysis/evidence-d527/generator/session-cast.sql <sessionId>
```

`{{id}}` is substituted by the second argument. Text ids must be quoted in the SQL. These commands print to stdout;
their raw output is not the reviewed package. The committed JSON files are the reviewed, converted versions. If an
export is too large for a direct terminal read, redirect it to a file and inspect bounded ranges. Do not create a new
query project; extend `DreamGenClone.DbQuery` only with a permanent named command if an allowlisted export must be
reused.
