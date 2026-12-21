# DreamGenClone.SessionHarness (B-177, S1)

Runs whole roleplay sessions through the **real** web-app service container (in-process, `WebApplicationFactory<Program>`)
against a **copy** of the database, and reports what happened: JSON + Excel reports and Markdown transcripts.

## Commands

```
legacy  --source-db <path> --recipe <path> --runs <n> --max-steps <n> [--judge-temperature <t>] [--out <dir>]
v1      --source-db <path> --fixtures <dir> --samples <n> --judge-temperature <t> [--only <caseId>] [--out <dir>]
convert --source-db <path> --out <dir>
headless --source-db <path> --recipe <json> --runs <n> --max-steps <n> --seed <n>
drama   --source-db <path> --session <id> --runs <n> --max-steps <n> [--scripted] [--out <dir>]
drama-create --source-db <path> --out <dir> --max-steps <n> [--runs <n>] [--seed <n>] [--scenario <id|name>]
             [--wife-personality <id>] [--wife-sexual-self <id>] [--wife-dimension <path>=<value> ...]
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
