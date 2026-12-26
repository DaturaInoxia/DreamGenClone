# DreamGenClone.SessionHarness (B-177, S1)

Runs roleplay sessions through the web-app service container (in-process, `WebApplicationFactory<Program>`),
normally against a **copy** of the database. The explicit `drama --live-new-session` and `--live-resume` modes write
to the development database instead; see below.

## Commands

```
legacy  --source-db <path> --recipe <path> --runs <n> --max-steps <n> [--judge-temperature <t>] [--out <dir>]
v1      --source-db <path> --fixtures <dir> --samples <n> --judge-temperature <t> [--only <caseId>] [--out <dir>]
convert --source-db <path> --out <dir>
headless --source-db <path> --recipe <json> --runs <n> --max-steps <n> --seed <n>
drama   --source-db <path> --session <id> --runs <n> --max-steps <n> [--scripted] [--live-new-session | --live-resume] [--out <dir>]
drama   --source-db <path> --live-fresh-genesis --scenario <id|name> --max-steps <n> [--seed <n>] [--add-other <spec> ...] [--remove-other <charId> ...] [--actor-preset <spec> ...] [--introduce-other <spec> ...] [--out <dir>]
drama-create --source-db <path> --out <dir> --max-steps <n> [--runs <n>] [--seed <n>] [--scenario <id|name>]
             [--live-fresh-genesis] [--add-other <spec> ...] [--remove-other <charId> ...]
             [--actor-preset <spec> ...] [--introduce-other <spec> ...]
             [--wife-personality <id>] [--wife-sexual-self <id>] [--wife-dimension <path>=<value> ...]
drama-situation --source-db <path> --case <caseId> --max-steps <n> [--seed <n>] [--scenario <id|name>] [--session <id>] [--live | --scripted] --out <dir>
drama-compare   --source-db <path> --out <dir> --seed <n> --max-steps <n> --actor <agentIdOrSlot> --preset-a <spec> --preset-b <spec> [--scenario <id|name>] [--actor-preset <spec> ...] [--add-other <spec> ...] [--remove-other <charId> ...] [--live]
```

`headless` runs the pure Drama layers with no LLM (A-44); it prints the `HeadlessBatchReport` JSON to stdout. Run `i`
uses session seed `seed + i`.

`drama` (T-S2-62) copies the source database, auto-accepts genesis when the session is still in Genesis, and auto-plays
`--runs` sessions with at most `--max-steps` steps each. Run 0 is the named session; later runs are fresh genesis
sessions created in the working copy with `seed + i` (same scenario and settings), so each run has its own session
seed and its own genesis content and G2 check 9 can compare them. It prints a JSON report covering G2 checks 2-5 and 9
(completion, crossing/resisted outcomes, boundaries/leaks/deviations, the state-hash replay chain, and genesis plus
distinct seeds and fingerprints) and exits 4 when a run crashes, fails to complete, or fails to replay. `--scripted`
composes a deterministic offline completion client (no DI, no network) for CI; without it the command uses the web
container's real Drama services and is a main-machine live run (O-17). The scripted renderer answers the fixture's
`public` channel tag and the scripted genesis derives its proposal from the prompt, so the offline path is meant for a
fixture pack, not arbitrary live content.

- `--source-db` is the database to **copy** (on the main machine:
  `DreamGenClone.Web/data/dreamgenclone.dev.db`). The harness refuses to run when the resolved working connection string
  equals the source path or points outside the run folder.
- `--out` absent → the run folder is created under `artifacts/tmp/harness/` with a timestamped run id.
- Every run path is made absolute, and the process `TMP`/`TEMP` are pointed at `harness/_tmp` (inside the repo): a
  confined runner may not be able to write the host temp directory, and SQLite reports that as
  `SQLite Error 14: unable to open database file` the first time a query needs a temp file.

### App-visible live session

`drama --live-new-session` accepts only the existing `DreamGenClone.Web\data\dreamgenclone.dev.db`, one unscripted
run, and at most 40 steps. It pins a **new** accepted genesis from `--session`, creates a separate app-visible session
header, and runs `DramaAutoPlay` through the web container's `IDramaSessionService`. The source session is not played.
It explicitly invokes the app's active-catalog repin for the new session and refuses to play if the result differs
from the source session's runtime pins; the accepted seed's original pins remain unchanged.

The new id is printed and saved in `session-id.txt` before repinning; open `/drama/session/<id>` in the app. A failed
run remains in the development database. The report is `report.json`; reaching the requested step limit without a
failure and with a matching replay is a successful harness execution, not proof that encounters started or stopped.
The host uses production services, model clients, handlers and hosted workers, including
`SceneAssetPendingJobRecovery`, `DurableBackgroundJobStartupRecovery`, and `TextAnalysisDurableWorker`.
Normal startup initialization and content seeding run against the development database; pending unrelated jobs may
also be recovered or processed.
The app and harness have separate process-local session locks: do not play the new session in both simultaneously.

`--live-resume` continues an existing accepted live-harness session by its new id. It checks the harness header,
parent/seed relationship, running status, synchronized projection, and a maximum of 40 total committed beats. The
limit passed to `--max-steps` is the number of **additional** beats; a resumed run is not an uninterrupted run.
It does not create or repin a session. Crash reports read the persisted status and committed progress and include
the exception stack.

```powershell
dotnet run --project DreamGenClone.SessionHarness -- drama --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --session <source-id> --runs 1 --max-steps 40 --live-new-session --out artifacts\tmp\harness\live-session
dotnet run --project DreamGenClone.SessionHarness -- drama --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --session <new-id> --runs 1 --max-steps <remaining> --live-resume --out artifacts\tmp\harness\live-resume
```

### App-visible fresh-genesis live mode (`--live-fresh-genesis`, D-527 Slice 7B)

`--live-fresh-genesis` (available on both `drama-create` and `drama`) runs directly against
`DreamGenClone.Web\data\dreamgenclone.dev.db` through `HarnessHostFactory` with full production web startup and seeding
parity, creating a brand-new session through the real `DramaSessionCreation` → `SessionCastBuilder` →
`DramaCastVoyeurResolver` → `DramaWardrobeResolver` → `DramaLocationsProjector` → `CreateGenesisDraftAsync` →
`AcceptGenesisAsync` pipeline so it is immediately inspectable at `/drama/session/<id>`.

Before step 1 executes, every fresh-genesis run executes **`GenesisValidationGate.ValidateAsync`** (checking cast
completeness & capacity, preset landing & range compliance, dyad & origin completeness, active catalog pins including
`EncounterPolicy`, and step-0 replay determinism). Any failure halts immediately with `GenesisValidationFailed` before
any LLM render call is made.

Per-session cast edits, concrete per-actor preset overrides, and mid-session introductions:

- `--add-other <characterId>[:location=<locId>,origin=<originId>]` — adds an other man to this session's projected
  `ScenarioSetup` snapshot via `SessionCastBuilder` (never mutates catalog `ScenarioSetup`).
- `--remove-other <characterId>` — removes an other man from this session's projected snapshot (enforces `DQ-15=B`
  minimum 1 starting other man).
- `--actor-preset <agentIdOrSlot>:personality=<id>,sexualSelf=<id>,vocal=<n>,explicit=<n>,adoration=<lvl>,husbandRef=<lvl>`
  — targets an exact concrete `AgentId` or 1-based slot (`wife`, `husband`, `other:1`, `other:2`, `other:3`), never
  broadcasting across all `Role == "other"` agents (`I-66b`).
- `--introduce-other <step>=<characterId>[:personality=<id>,sexualSelf=<id>,origin=<id>,location=<locId>]` — invokes
  real `IDramaSessionService.AdmitOtherManAsync` at step `<step>` (`DQ-16=1+X+R1`, `DQ-18=A`).

### Integrity preflight before a live write

A live run writes the **Medium**-integrity development database, so the harness process itself must run at Medium
integrity. Windows creates a process at the minimum of the user's integrity level and the executable file's integrity
level, and a Low-integrity process cannot write a Medium-integrity file even when its NTFS permissions allow it
([Mandatory Integrity Control](https://learn.microsoft.com/en-us/windows/win32/secauthz/mandatory-integrity-control)).
Check the executable before interpreting a write failure:

```powershell
icacls .\DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe
```

A usable build prints no `Mandatory Label` line (an unlabeled object is Medium). If it prints
`Mandatory Label\Low Mandatory Level`, the harness runs Low and every permanent write fails with
`SQLite Error 8: 'attempt to write a readonly database'` while reads and `CREATE TEMP TABLE` still succeed. That is
not a read-only database and not a lock held by the web app; the database's own permissions are fine. A **copy** of
the database placed under a Low-labeled folder also inherits Low, which is why isolated copy runs can still succeed.

Fix the executable, not the database: build into a directory that is not Low-labeled (for example under
`artifacts\tmp`, which is Medium on this workspace) and run the executable from there, or have the output directory's
integrity label repaired. Do not lower the development database's integrity label or NTFS permissions to match the
process.

```powershell
# Fresh-genesis 2-man live session with distinct independent presets for Dean (other:1) and Sam (other:2)
dotnet run --project DreamGenClone.SessionHarness -- drama-create --live-fresh-genesis `
  --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --scenario "The Party" --seed 20261223 --max-steps 25 `
  --add-other char.sam:location=living-room,origin=origin.wife-friend `
  --actor-preset wife:personality=wife.uninhibited,vocal=3,explicit=2 `
  --actor-preset husband:personality=husband.oblivious `
  --actor-preset other:1:personality=om.experienced,sexualSelf=sexself.high-libido `
  --actor-preset other:2:personality=om.dominant,sexualSelf=sexself.balanced,husbandRef=Compare `
  --out artifacts\tmp\harness\live-two-men

# Fresh-genesis live session with scheduled mid-session introduction at step 3
dotnet run --project DreamGenClone.SessionHarness -- drama --live-fresh-genesis `
  --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --scenario "The Party" --seed 20261223 --max-steps 20 `
  --actor-preset other:1:personality=om.experienced `
  --introduce-other 3=char.sam:personality=om.charmer,sexualSelf=sexself.balanced,origin=origin.wife-friend,location=living-room `
  --out artifacts\tmp\harness\live-intro
```

## Non-scripted situation coverage (`drama-situation`) & paired A-vs-B comparison (`drama-compare`)

All 9 named situation profiles (`sit.oblivious-husband`, `sit.watchful-husband`, `sit.concealed-watcher`,
`sit.wife-reserved-restraint`, `sit.wife-uninhibited-facade`, `sit.group-two-men-start`, `sit.group-three-men-start`,
`sit.mid-session-intro`, `sit.pinned-genesis-regression`) carry **zero storylet pins** (I-18) and emit
`situation-evaluation.json` + `situation-evaluation.md` with verdict **`Pass`**, **`Fail`**, or **`Inconclusive`**
(never `Pass` when the target situation never emerged naturally). `--scripted` is supported **only** for
`sit.pinned-genesis-regression` (which runs offline via `DramaRunner.CreateOffline` with zero network calls); all
fresh-genesis situation cases and `drama-compare` require live LLM genesis creation and explicitly reject `--scripted`.

`drama-compare` runs paired Run A and Run B holding scenario, seed, cast, and active catalog pins identical while
flipping one actor's preset, emitting `comparison.json` + `comparison.md` (Genesis diff, Decision diff, End-state diff,
and directional verdict).

```powershell
# Run one named non-scripted situation profile
dotnet run --project DreamGenClone.SessionHarness -- drama-situation `
  --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --case sit.watchful-husband `
  --seed 20261223 --max-steps 25 --live --out artifacts\tmp\harness\sit-watchful

# Run a paired A-vs-B preset-sensitivity comparison (DQ-17=A, opt-in)
dotnet run --project DreamGenClone.SessionHarness -- drama-compare `
  --source-db DreamGenClone.Web\data\dreamgenclone.dev.db --scenario "The Party" --seed 20261223 --max-steps 25 `
  --actor husband --preset-a husband.oblivious --preset-b husband.watchful `
  --actor-preset wife:personality=wife.uninhibited --actor-preset other:1:personality=om.experienced `
  --out artifacts\tmp\harness\compare-husband
```

## `drama-create` (operator review sessions)

`drama-create` creates a Drama session for a scenario and seed through the same path the web app uses — the
`DramaSessionCreation` header (locations projected from the asset tree, voyeur flags from the encounter profile, the
engine/scenario defaults), the live `DramaGenesis` draft, and the review screen's draft-edit + accept calls — then
auto-plays it with the **real** completion client and writes the run to `--out`. It is the way to judge a content change
in a real playable session instead of a fixture.

```
drama-create --source-db DreamGenClone.Web/data/dreamgenclone.dev.db \
             --out artifacts/review-sessions/nymphomaniac \
             --scenario "The Party" --seed 20261118 --max-steps 25 \
             --wife-personality wife.uninhibited --wife-sexual-self sexself.high-libido
```

- `--scenario` matches a scenario id or, case-insensitively, a unique scenario name. Default `The Party`.
- `--seed` is the base seed; run `i` (of `--runs`, default 1) uses `seed + i`. Omit it and the command prints the fresh
  seed it used, so a run can be reproduced later.
- `--wife-personality` / `--wife-sexual-self` change the wife cast member's preset layers on the draft, which re-derives
  every dimension those presets declare (the same edit the review screen's preset dropdowns make).
- `--husband-personality` / `--husband-sexual-self` and `--other-personality` / `--other-sexual-self` pin the same
  profile layers for the husband and first other man. The extra sexual-self flags exist so a validation sweep can repeat
  an exact profile across seeds (the Party draws those layers at genesis otherwise). `--wife-dimension` and
  `--husband-dimension` pin dimensions after the preset edit.
- `--wife-dimension path=value` pins one of her draft dimensions after that re-derivation (repeatable), which is the
  review screen's second edit. The path is the draft's dimension path, e.g. `disposition.conscience=95`.
- Each run writes `run-<i>/transcript.md` (verbatim journal prose per beat), `run-<i>/run.json` (the analysis: beat
  sequence, places, staged cast, checks, facts, the `wife.keep-distance` gate trace, the drift/effect split, genesis),
  `run-<i>/g2-report.json`, `run-<i>/session-id.txt`, and a top-level `report.json` + `session-ids.txt`. A run that
  crashes or fails a step records where (step + storylet) and the journal code in `report.json`; the process exits 4.
- The command requires the real provider configuration in the database (Model Manager function defaults). It has no
  `--scripted` mode: a review session is a real-model session.

## Main-machine rule (O-17)

**Live runs execute only on the operator's main machine.** It holds the dev database and the provider keys (API keys are
DPAPI-encrypted per Windows user, so a database copy only decrypts on that machine and user). Other machines do code and
offline tests only. Live outputs are recorded as fixtures for offline development.

## Outputs

Under `<run root>` (default `artifacts/tmp/harness/<yyyyMMdd-HHmmss>-<command>/`):

- `working/` — the database copy the run reads/writes
- `logs/` — the app's Serilog output for the run
- `media/` — scene-image / scene-video roots (media jobs are suppressed in the harness)
- `transcripts/` — Markdown transcripts, one per run (or per V1 sample)
- `report.json`, `report.xlsx` — machine-readable + operator-facing reports

## Packages

- `Microsoft.AspNetCore.Mvc.Testing` (9.0.x, pinned) — `WebApplicationFactory<Program>` used as a host only (no HTTP).
- `ClosedXML` (MIT, pinned) — the Excel report.
