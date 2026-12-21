# D-527 evidence package (Git transport)

**Purpose:** the minimum database-derived evidence for Neon's second pass. This is review evidence, not a database
backup and not a runtime seed. It intentionally avoids full prompts, prose renders, state snapshots, model outputs and
all provider/credential tables.

**Generated:** 2026-12-21 with `DramaEvidenceExport` compact mode (read-only DbQuery).
**Live source:** `DreamGenClone.Web/data/dreamgenclone.dev.db` (4,351,754,240 bytes at export time). The source DB is
never tracked.

## Reproduce

```powershell
dotnet run --project DreamGenClone.DbQuery -- drama-evidence-export <newOutputDir> --compact `
  9d5555aa-e1b0-43c8-a5dc-d8c3c45a7cd6 `
  703f6f21-9d08-4d6f-b2f1-865dac74e026 `
  020dc906-5aa8-4be5-a722-7e280fb41821 `
  882f9755-d2f4-4a8a-9537-c6263c5325cb `
  4f1b1890-7b28-44e4-afaa-5d261be1851d `
  342a2401-4079-444e-b5b3-826198faeaf7 `
  4eec4d96-a1f8-47dd-ad76-d41a03889c2b `
  1077f996-82f0-49e9-ac07-cab203457b37
```

Output directory must be absent or empty. The command writes `manifest.json` (rows/bytes/SHA-256 per file). This
package is the reviewed copy of the compact output; `checksums.sha256` is a convenience digest of the top-level files
and may differ from manifest hashes if files are added/removed locally.

## What is here

| File | What it answers | Rows |
|---|---|---:|
| `pack-state.json` | active pack version/hash + the exact `skippedOperatorEdited` set | 1 |
| `operator-rows.json` | ACTIVE/RETIRED history of operator-edited catalog rows; only two ACTIVE rows matter | 22 |
| `catalog-inventory.json` | active catalog kind counts (503 Storylets, 2 ScenarioSetups, etc.) | 24 |
| `group-facts.json` | all live `group-act`/`group-scene` facts, including `c:'other2'` proof | 4 |
| `cast-020dc906.json`, `cast-882f9755.json` | resolved state cast proving only one `other` in those sessions | 7 each (8 for `4f1b1890`, which also has legacy `other2`) |
| `session-inventory.json` | candidate-session selection metadata only; no snapshots/prompts | 8 |
| `active-arc-recognizers.json` | DQ-11: the 3 active ArcRecognizer rows are old ContentPack 1.6.27 rows, not operator edits | 3 |
| `generator/` | the exact SQL used; future data requests stay allowlisted and small |

## What is deliberately absent

- No `.db`, `.sqlite`, `.bak`, WAL, snapshot DB or sanitized whole-DB copy.
- No `DramaLlmCalls.RequestJson`, `ResponseText`, `ParsedJson`, or `RolePlayDebugEvents.MetadataJson`.
- No provider/model credential tables and no `Providers`/`RegisteredModels`/`ModelManagerSecrets` rows.
- No `DramaStateSnapshots.StateJson`, `DramaSteps.PlanJson`, `DramaSteps.RendersJson`, `VerificationJson`,
  `DeltasJson`, `IntentionsJson`, or `EligibilityJson`. These are available only if a reviewer proves they are
  necessary; request a narrower extract instead of adding them wholesale.
- No full prose, prompt text, or other actor-private material. `group-facts.json` includes prose-derived `what` values
  because the participant-identity defect cannot be shown without them; review them before sharing beyond the
  architecture task.

## Integrity / regeneration

`checksums.sha256` covers every data file. Verify with a SHA-256 tool before use. Regenerate the *candidate query
outputs* (not this reviewed package) via `DreamGenClone.DbQuery` and the SQL in `generator/`.

The package is a point-in-time snapshot. A new session or operator edit requires a new dated directory, e.g.
`evidence-d527-YYYY-MM-DD`, not an in-place overwrite.