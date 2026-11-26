# DRAMA REMEDIATION — START HERE (handoff for a fresh session)

You are continuing a fix programme on the Drama engine. The engine plays a journaled, storylet-driven night:
a deterministic director picks a storylet, a model writes the prose, checks decide outcomes, facts mutate
state. The prose is already good. **The model of the night is wrong, and that is what you are fixing.**

Read this document top to bottom before touching anything. It is deliberately short; the detail lives in the
two documents it points at.

---

## 1. Read in this order (about 25 minutes)

1. **This file** — the rules and the commands.
2. `REMEDIATION-PLAN.md` — the eight workstreams, phases and checkpoints. **This is your work queue.**
3. `DRAMA-BACKLOG.md` — items **D-001 … D-053** with the evidence for each. The top of the file has the
   priority table; the body has one section per item.
4. `HANDOVER.md` — the state of the tree and the operational traps (databases, publish folders).
5. `TIME-AND-OCCASIONS-DESIGN.md` §4.1b only — the `late-night` and `breakfast` slots you must build.

Do **not** re-derive the audit. Its evidence is in the backlog, in `artifacts/analysis/` (render dumps per
beat), and in the session `12caf9d3-5001-406f-bf33-c74be6c331d8` in the database.

---

## 2. Ground rules (non-negotiable)

- **Never commit, never push.** Do not run `git restore`, `git checkout --`, `git reset --hard`, or `git stash`.
- **No fallbacks, no silent defaults.** A missing config fails with a named message. Do not add a "just in
  case" value to make something run.
- **A defect closes only at the level where it was observed**: unit < orchestrator < real night < browser.
- **The real night is the gate.** A green suite is not evidence that the night reads well.
- **Do not change an existing test's assertion** to make a fix pass. If the assertion was wrong, say so in the
  backlog with the evidence, then change it deliberately.
- **One pack owner.** Only one person (you) edits `content/drama/**` at a time. When you change the pack,
  re-seed and record the new hash.
- **Ask when a task leaves something undecided.** Do not guess.

---

## 3. State of the tree

| what | where |
|---|---|
| branch | `b170-drama-engine` (uncommitted work, as handed over) |
| pack | `drama-core@1.6.27`, 661 entries, hash `3ac415e…` (after the 2026-11-26 engine-settings and morning-environment changes) |
| plans | `specs/Planning/B-170-rp-engine-holistic-analysis/` — `REMEDIATION-PLAN.md`, `DRAMA-BACKLOG.md`, `HANDOVER.md` |
| audit evidence | `artifacts/analysis/beat*-render*.txt`, session `12caf9d3…` in the database |
| a working session | `12caf9d3` — 38 beats, the audit subject; use it to check "before" behaviour |

Known pre-existing failure: `RolePlayNoFallbackGuardTests.LegacyFolders_MatchTheDebtList` (unrelated untracked
file). Everything else in `fast` is green.

---

## 4. Commands

**Build**
```powershell
dotnet build DreamGenClone.Web\DreamGenClone.Web.csproj -p:BaseOutputPath=artifacts\verify-build\ -v q --nologo
dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj -p:BaseOutputPath=artifacts\verify-build\ -v q --nologo
dotnet build DreamGenClone.SessionHarness\DreamGenClone.SessionHarness.csproj -p:BaseOutputPath=artifacts\verify-build\ -v q --nologo
```

**Targeted tests** (inside a phase — never the full suite)
```powershell
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --filter "FullyQualifiedName~RolePlay.Drama"
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --filter "FullyQualifiedName~DreamGenClone.Tests.Harness"
```

**Seed the catalog** (after any `content/drama` change)
```powershell
dotnet run --project DreamGenClone.DbQuery -- drama-seed
```

**Session harness** (creates and plays a night against the real model; this is how you get a transcript)
```powershell
dotnet DreamGenClone.SessionHarness\artifacts\verify-build\Debug\net9.0\DreamGenClone.SessionHarness.dll drama-create `
  --scenario <scenarioId> --seed <n> --max-steps <n> `
  --wife-personality wife.uninhibited --wife-sexual-self sexself.exhibitionist `
  --husband-personality husband.oblivious --other-character char.dean
```
Inspect `--help` for the current flags (dimensions, other characters). Outputs land in the harness run folder;
copy the useful ones to `artifacts/analysis/<sessionId>/`.

**Publish and run the app** (for the browser check only)
```powershell
dotnet publish DreamGenClone.Web\DreamGenClone.Web.csproj -c Release -o artifacts\runtime\web\<timestamp>
cmd /c "cd /d D:\src\DreamGenClone && start "" /B dotnet artifacts\runtime\web\<timestamp>\DreamGenClone.dll --urls http://localhost:5178 --contentRoot D:\src\DreamGenClone\DreamGenClone.Web --webroot artifacts\runtime\web\<timestamp>\wwwroot"
```
**Start it from the repository root**, otherwise it opens a different `data/dreamgenclone.db` and shows no
sessions (this trap is explained in `HANDOVER.md` §3).

**Read a session's beats**
Use `DreamGenClone.DbQuery` with a SQL file; the audit queries are in this conversation's history and in
`artifacts/analysis/`. Useful tables: `DramaSteps` (`PlanJson`, `FactsJson`, `VerificationJson`,
`RendersJson`), `DramaLlmCalls`, `DramaSessions`.

**The reviewer's tool — run this on every session you claim is fixed**
```powershell
& tools\drama-night-report.ps1 -SessionId <sessionId>
```
It prints, from the journal: beats, clock span, **silent beats**, **longest family run**, **husband-bound
beats**, **finish facts**, the **betrayal-gravity sequence**, verdicts, **beats whose last verification
failed**, and whether a closing exists. Baseline for the audited session `12caf9d3` (this is what "broken"
looks like):

```
silent beats      : 3   [steps 5,6,9]
longest family run: 10 x ladder
husband-bound     : 6 of 39
finish facts      : 0
gravity sequence  : 10 10 10 10 10 10 15 15 15 15 25 28 40 35 30
beats failing     : 18
closing/end fact  : False
```

Your fixed night must beat every line of that, and the prose must be readable across the boundaries.

---

## 5. Your first 30 minutes

1. Read the five documents (§1).
2. Build all three projects; run the targeted Drama tests; confirm the known single failure only.
3. **Build the night harness output folder for one fresh session** (C0 in the plan). If the harness does not
   yet produce a per-beat transcript (plan + facts + prose + violations) in one folder, *that is your first
   task* — you cannot verify anything without it.
4. Run one real night on the current build and reproduce at least three of the audit's defects:
   a silent beat, a frozen `betrayal-act` gravity, and a night that does not end. Write the session id and
   the three facts into `REMEDIATION-PLAN.md` under "C0 baseline".
5. Only then start **P0 (WS-1, WS-5)**.

---

## 6. How to work

- **One workstream at a time, phase order.** Do not start WS-2 before C1 passes.
- **Small steps.** Each fix: change, build, targeted test, one real night if it is observable there, note the
  evidence, move on. Batch the full suite at checkpoints only.
- **Every change writes evidence**: session id, beat index, the JSON field or prose quote that proves it.
  "It works now" without a quote is not a result.
- **Checkpoints are gates.** Each produces a transcript and a verdict line per criterion. A failed checkpoint
  returns to its phase.
- **Update the backlog** as you go: `open → in-progress → done (evidence)` or `→ re-scoped`. Never silently
  drop an item.

### Using subagents (do not repeat the last cycle's mistake)

- You (the lead) do all edits in `DreamGenClone.Domain/RolePlay/Drama/**`,
  `DreamGenClone.Web/Application/RolePlay/Drama/**` and `content/drama/**`. Those are coupled; parallel edits
  break the tree.
- Agents are for: read-only reconnaissance, new test files against a frozen interface, mechanical edits across
  disjoint files, and independent verification of a finished fix.
- Max **3** agents alive; one task ≈ one deliverable, ≤ 5 files, ≤ ~20 min. Give each: the defect id, the
  evidence quote, the files it may touch, the test command, the done condition. Require: files changed, test
  output, open questions.
- Agents never commit, publish, seed, run the app, or touch a file another agent is editing.
- If an agent's brief grows, stop it and do the work yourself. If two agents need the same file, they are one
  task.

---

## 7. Definition of done for the whole programme

A default Party night, created and played through the app, in which:

1. every beat renders prose (no silent beats);
2. the husband is bound and can act (watching, deciding, interrupting, leaving);
3. the betrayal gradient and the rung match what the page describes;
4. a scene closes only when it is resolved, and the next beat opens from that state;
5. finishes and the night's end are recorded — the night reaches breakfast and stops there;
6. no hard must-not violation is ever published;
7. the prose reads as one continuous story a human can follow across every scene boundary.

Report with: session id, transcript path, one line per numbered item above, and the direct quotes that
support each line.
