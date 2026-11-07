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
