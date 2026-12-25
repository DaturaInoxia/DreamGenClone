# Beat intake — the exact pull

All paths are from the repo root. The DB tool is the built query exe (it reads the dev DB by default); a harness run's
copy is selected with `DREAMGEN_DB`.

```
$exe = 'DreamGenClone.DbQuery/bin/Debug/net9.0/DreamGenClone.DbQuery.exe'
& $exe sql <file.sql> <sessionId>        # file uses {{id}} for the session id
$env:DREAMGEN_DB = '<out>\working\session.db'   # a drama-create/drama run copy
```

The dev DB is `DreamGenClone.Web/data/dreamgenclone.dev.db` (the connection string in
`appsettings.Development.json`). A harness run writes its copy to `<out>/working/session.db`; its per-run summary is
`<out>/run-0/run.json`, the prose is `<out>/run-0/transcript.md`, and the full report is `<out>/report.json`.

## The tables

The complete schema (every column, type, PK, default, FK, index and `CREATE TABLE` DDL) is checked in at
`docs/db-schema.md` — read it instead of introspecting the DB; `helpers/dbq.ps1 schema <TableName>` gives one table.
The Drama tables are:

| table | what it holds |
|---|---|
| `DramaSessions` | `SessionId`, `ScenarioId`, `Status`, `SeedValue`, `PinnedCatalogJson`, `HeadStepIndex`, `CreatedUtc`, `UpdatedUtc` |
| `DramaSteps` | one row per attempt: `StepIndex`, `Attempt`, `Status`, `Kind`, `InputJson`, `PlanJson`, `IntentionsJson`, `EligibilityJson`, `DrawsJson`, `RendersJson`, `VerificationJson`, `FactsJson`, `DeltasJson`, `FailureJson` |
| `DramaFacts` | `StepIndex`, `FactTypeId`, `ArgsJson`, `Provenance`, `Channel`, `ClockMinute`, `IsMilestone` |
| `DramaStateSnapshots` | `StepIndex`, `StateJson` (the committed state; `dims`, `dyads`, `couples`, `facts`, `cooldowns`) |
| `DramaLlmCalls` | `StepId`, `Role`, `Purpose`, `ModelIdentifier`, `RequestJson`, `ResponseText`, `DurationMs` |
| `DramaCatalogEntries` | `Kind`, `EntryId`, `Version`, `Scope`, `Status`, `PackVersion`, `PayloadJson` |
| `DramaContentPackState` | `PackVersion`, `PackHash`, `AppliedUtc`, `ReportJson` (the seed's inserted/upgraded/skipped) |

## The pull, per beat

1. **The step** — `queries/step-overview.sql` gives every step's status, kind, clock and JSON lengths. `PlanJson`,
   `RendersJson` etc. are single-line JSON; dump one with `SELECT PlanJson ... WHERE StepIndex=<n>` and read it with a
   JSON parser (PowerShell `ConvertFrom-Json` after splitting the header line). Key fields:
   - `storyletId`, `storyletVersion`, `sceneLocationId`, `arrivedAgentIds`, `rung`, `picked`, `stopPoint`, `time`,
     `brief` (`sceneNumber`, `beatNumber`, `actKind`, `actBudget`, `actFinishAllowed`, `sceneOpen`, `sceneOpens`),
     `positions[].contract` (`mustInclude`, `mustNot`, `stopCondition`, `wordTarget`, `intensityCeiling`),
     `checks`, `draws`, `ignition`, `agentDirection`.
   - `ignition.sparks[]` (`sparkId`, `theme`, `probability`, `roll`, `caught`, `blocked`, `actExpected`),
     `ignitedTheme`, `reservation` (`theme`, `decision`, `actIds`, `honoured`, `ineligible`), `counters`.
   - `agentDirection.proposals[]` (`agentId`, `goal`, `storyletId`, `utility`, `urgency`), `chosenAgentId`,
     `managerAllowed`, `managerFailedCondition`, `note`, `blocked[]`, `intent`, `unmet`, `intentMatch`.
2. **The report** — `EligibilityJson`: `candidates[]` (`storyletId`, `eligible`, `failed`, `failedClauses`,
   `interest`, `envelopeFit`, `salience`), `drawn`. **A one-row report means the pinned re-selection overwrote the
   baseline** (the director read a different, unpinned report).
3. **The facts** — `queries/facts.sql`: filter the beat's fact types. `displayed`, `courted`, `missed`, `noticed`,
   `moved`, `garment-*`, `intention`, `scene-open`, `intimacy-step`, `intimacy-attempt`, `theme-ignited`,
   `theme-window`, `thread-*`, `advance-refused`, `boundary-asserted`.
4. **The page** — `RendersJson.scene`, `.summary`, `.positions[].private`, `.positions[].covert`. Read the scene
   against the contract's must-include/must-not/stop, and against the operator's expectation. The summary is a recap,
   never story.
5. **The verification** — `queries/verification.sql` returns the stored `VerificationJson` and the raw verifier
   `ResponseText` for the step. A verdict in the raw response that is not in the stored set was discarded by the engine
   (a finding, not silence).
6. **The state** — `DramaStateSnapshots.StateJson` at the head (or the step): the wife's/other's/husband's `dims`,
   `locationId`, the dyads, the couple. This is the state the next beat's gates read.
7. **The deltas** — `DeltasJson`: before/after per dimension, cooldowns, moves. Use it to answer "did the beat move
   the ladder?".
8. **The calls** — `queries/llm-calls.sql` for the beat: the render/extraction/verifier prompts and responses. For the
   writer prompt, `SELECT RequestJson` for the `Purpose='render'` call, split the header, parse `system`/`user`, and
   read the sections by their `## ` headings: `SCENE`, `SETTING AND TIME`, `SCENE FRAME`, `WHAT HAS ALREADY
   HAPPENED`, `INTERACTION HISTORY`, `PLACE`, `PRESENT`, `CHARACTERS`, `STATE RIGHT NOW`, `STATE IN WORDS`, `WHAT
   EVERYONE IS WEARING`, `CONTRACT`, `STYLE`, `OUTPUT FORMAT`.
9. **The log** — `DreamGenClone.Web/logs/dreamgenclone-<yyyyMMdd>.log`. Search `WRN|ERR|FTL|Exception|PICK-MISS` and
   the beat's timestamps. The Serilog file can flush late (an empty current-day file is not proof of no entries); the
   verification failure is usually **not** in the log — only the DB.

## The prompt checks

- **The word target**: the CONTRACT prints the position `wordTarget` (e.g. 200–400); the STYLE prints the scene band
  from `ContractBuilder.SceneWordTarget` (the sum of the rendering positions + 80, ± the policy tolerance, e.g. 420–1,664).
  Two numbers for one scene; the writer follows the STYLE. Record both.
- **The STYLE directives**: `- Advance the scene forward. Move between locations, escalate the dynamic — drive the
  story toward its next beat.` sits next to a contract stop; it is a known conflict (the writer moves a character out).
- **STATE RIGHT NOW / STATE IN WORDS**: `AffectMood` bands (arousal/tension/thrill) + `DimensionBandLexicon` words
  (low <34, mid 34–66, high ≥67). Identical lines for all principals usually mean the affect seed is flat (arousal 25,
  tension 25, thrill 30 — D-007 keeps the arousal seed flat).
- **The memory**: `WHAT HAS ALREADY HAPPENED` is the previous beat's full prose + its summary; `INTERACTION HISTORY`
  is older beats, truncated. The writer mirrors the previous beat's length.
- **PRESENT**: the cast in the room, the husband's stance (`unaware`/…), the background roles. A character the beat
  moved out is not present for the next beat.

## The night sequence, quickly

`queries/beat-list.sql` (or the run's `run-0/run.json` `beats[]`) gives one line per beat: `StepIndex`, `storyletId`,
`sceneLocationId`, `rung`, `theme`, `intimacyStep`. Read it first: it tells you the shape (display loop, act chain,
husband beats) before any prose.
