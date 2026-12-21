# G1 — the four-flip night: runbook and five-night scripts (O-CD-10)

**Ruled 2026-12-01 (O-CD-10): hybrid.** The lead runs the four *flip* nights with live models and hands over the
transcripts; the operator plays the **base** night in the app and reads all five. The plan flips to `done done` when the
§7 entry recording the five readings is written.

**Pack:** `drama-core@1.9.8` (707 entries, hash `508d6626…`) — the dev DB is already seeded to exactly this
(`DramaContentPackState` = `1.9.8 / 508d662642557708acae1496698d7c8274f1f2703ec7b86f5d08061f08e68803`).

## The one thing each night flips

| night | who plays | the ONE flip | everything else held |
|---|---|---|---|
| **BASE** | **operator, in the app** | nothing — the shipped Party | seed, profiles, scenario, model, length |
| **W** | lead | wife's preset: `wife.curious`+`sexself.balanced` (base) → `wife.uninhibited`+`sexself.high-libido` | seed, husband, both suitors, scenario |
| **H** | lead | husband's preset: `husband.caring` → `husband.observer` | seed, wife, both suitors, scenario |
| **OM** | lead | **Dean's** preset: `om.charmer` → `om.dominant` | seed, wife, husband, Sam, scenario |
| **+1** | lead | topology: the shipped two suitors → the **one-suitor** Party (Sam out) | seed, wife, husband, Dean |

The +1 night needs the one-suitor fixture (O-CD-11). If that fixture is not ready when the other three are, the +1 night
runs on the **divergence harness** (deterministic) and its column stays unit-level — the operator reads the other four.

## What to read, per night

1. **The wife** — does her trajectory follow her preset (W: does the night get bolder/shyer in the acts she reaches)?
2. **The husband** — does what he *knows* differ (H: does the observer notice what the caring one explained away)?
3. **Dean** — do his moves and their stakes differ (OM: does the dominant man press where the charmer circled)?
4. **The topology** — with one man, do the two-man scenes simply not exist (+1)?
5. **The prose itself** — is the state the engine recorded *visible on the page* (the D-137 voice lines, the stance line,
   the explain-away, the group beats naming two men)? This is the claim the unit tests cannot make.

## Transcripts

Each lead-run night: session id, seed, the five-flip column, the plan/state facts for the key beats, and the prose.
Stored under `artifacts/nights/g1-<night>/`. The operator's base night: same folder convention, `g1-base/`.

## Runbook — creating the lead's four nights

1. `helpers/publish-and-run.ps1` (the running app must be the 1.9.8 build; the script republishes and restarts it).
2. In the app: **new Drama session → The Party**, one **fixed seed** for all four nights (record it), `Engine` control for
   every principal, the preset choices above pinned in Genesis Review (the reviewer's preset dropdowns), same beat count.
3. Play the same number of beats on each night; export the transcript; store it as above.
4. The **base** night: the operator plays it with the shipped presets (no pins) and the same seed if they want the four
   flips directly comparable.

## Evidence already held (deterministic, for the table's cells)

`VERIFICATION-LOG.md` §G1 carries the deterministic four-column table (W/H/OM/+1) — this runbook's live runs are what
turn its OM sequence and the +1 column from mechanism evidence into night evidence, and its prose column from unproven to
read.

## Status at the end of this session (2026-12-01, O-CD-10/11/12)

- **The app is republished to the 1.9.8 build**: release `artifacts/runtime/web/20261201-192150`, started by
  `helpers/publish-and-run.ps1`, listening on **http://localhost:5199** (the previously running dev instance was
  stopped by the script). The dev DB is seeded to `drama-core@1.9.8`, hash
  `508d662642557708acae1496698d7c8274f1f2703ec7b86f5d08061f08e68803`, 707 entries — confirmed from
  `DramaContentPackState`.
- **This runbook + the five-night scripts are written** (above): base = operator in the app; W/H/OM = lead, one flip
  each; +1 = lead, one man vs two.
- **Not yet run:** the four live flip-nights. Two reasons: (1) the **one-suitor fixture layer** is incomplete — the
  session path's `LoadCastControls` reads the **store** setup, so the one-suitor topology needs `SeedOneSuitorAsync` in
  the store plus a **two-pair genesis proposal** (the four-origin proposal makes the assembler retry and exhaust the
  scripted double); the two shaped tests and E4's one-vs-two test are quarantined with that exact reason; (2) driving four
  **live model** nights needs a run path (the app's own UI, or a harness command with a live completion client), which this
  session does not have configured.
- **Ready for the operator now:** the **base night** — open http://localhost:5199, create a Drama session on The Party
  (one fixed seed, the shipped presets, Engine control, note the beat count), play it, and store the transcript under
  `artifacts/nights/g1-base/`. That is the one night the operator plays by ruling.
