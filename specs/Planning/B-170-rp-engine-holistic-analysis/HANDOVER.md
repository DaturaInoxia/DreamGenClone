# Handover — Drama engine state

*Written 2026-11-24. For whoever picks this up, including a future session of me.*

---

## 1. The short version

The engine works **in the harness** and is **unverified in the app**. Two separate problems were
conflated for most of the last two days:

1. **Engine faults** — several were real and are fixed; the biggest surviving one (a theme holding a
   dead slot) now has a fix and a real-orchestrator test.
2. **Operational faults** — the app the operator was using runs from a *published folder with its own
   database*, seeded at start-up. Every pack update since then went to a different database. **The
   operator was, in effect, playing a two-day-old snapshot.**

That second point explains "I see none of the changes" better than any engine bug does.

---

## 2. What exists, and at what evidence level

| area | state | evidence level |
|---|---|---|
| Nine themes (exhibitionism, under-his-nose, affair, fling, awakening, stag, cuckold, competition, collection) | implemented as bundles + sparks + acts | harness nights: 8 of 9 themes act |
| Emergent theme selection (wife×husband product, calibrated priors) | implemented | calibration matrix (8 casts) + harness |
| Theme lifecycle (dud, exhausted, arc-past, cooldown) | implemented; dead-slot fixed | **pure function + one orchestrator test** |
| Husband knowledge/acceptance (`watched`, `knows-she-does-not`, `accepted`, ladder) | implemented | unit |
| Party as concurrent arenas (6 activities, windows, movement, gather-back) | implemented | harness: live arena lists per beat |
| Chooser: play / pass / skip / deviate | implemented; verdicts now journaled each beat | **12-beat harness session shows play/skip with reasons** |
| Chapters / multi-day spans (campground) | implemented | unit |
| Cheating gradient (betrayal weight, self-justification, per-act gate) | implemented | unit |
| Boundaries (same-sex, attribution) | implemented | unit + measured false positive fixed |
| Session survival (mustNot / prose-contradiction commit with deviation) | implemented | harness: nights no longer die |
| Multiple other men as scenario-character slots | implemented | unit (Sam proves slot 2) |
| **Session page showing theme / activity / verdict** | **implemented, NOT verified in the app** | unverified |
| **Full nine-theme rendered sweep** | **NOT done** | — |

Current pack: **`drama-core@1.6.27`, 661 entries, hash `0c21ee10…`**.
`fast`: 2079 passed / 1 failed (a pre-existing untracked-file guard, unrelated) · `harness`: 118/0.

---

## 3. THE OPERATIONAL TRAP (read this first)

The web app's connection string is:

```json
"ConnectionString": "Data Source=data/dreamgenclone.db"
```

It is **relative**, and the app is started from a published folder:

```
artifacts/runtime/web/<timestamp>/DreamGenClone.dll
  --urls http://localhost:5177
  --contentRoot D:\src\DreamGenClone\DreamGenClone.Web
  --webroot   ...\wwwroot
```

So `data/dreamgenclone.db` resolves **inside that runtime folder**. Consequences:

- `drama-seed` run from the repo updates **the repo's** database, not the running app's.
- **But the app re-seeds its own database from `content/drama` on every start** (log: `inserted=661 …
  pack=drama-core@1.6.27`), so **additions and updates do reach it on restart**.
- What did **not** propagate was **deletions** — the seed only inserted and upgraded, so a removed pack
  entry stayed in the database forever. That is now fixed (§4.4), and it is the real cause of the
  "changes don't appear" complaint, not a frozen snapshot.

An earlier version of this document said the app was frozen at its seed pack. That was wrong and is
corrected here.

**What to do instead** (recommended): start the app from the repo root, so `data/` is unambiguous, or
set an explicit absolute connection string via configuration/environment for the run. Verify by
logging the resolved database path at start-up (it currently logs
`SQLite persistence initialized using Data Source=data/dreamgenclone.db` — relative, which is exactly
the trap).

Database files on disk at time of writing:

```
DreamGenClone.Web/data/dreamgenclone.db            1.3 MB   ← tooling has been reading this one
DreamGenClone.Web/data/dreamgenclone.dev.db      897.3 MB   ← large legacy/dev database
artifacts/runtime/web/<each folder>/data/*.db              ← one isolated copy per published app
```

---

## 4. Known faults and their state

### 4.1 Theme holds a dead slot — FIXED (needs app verification)
Session `35d34bd0`: `stag-vixen` ignited at beat 3, produced **zero acts**, was **never released**.
Root cause: the dud deadline was `ignition + DudBeats` with an `acted` check, so once an act landed at
beat 7 (`lastAct = 7 < deadline 9`) `acted` stayed true and the theme never dudded.
Fix (in tree, by agent-58): sliding deadline `max(ignition, lastAct) + DudBeats`.
Test: `DreamGenClone.Tests/RolePlay/Drama/Content/ThemeDudReleaseOrchestratorTests.cs` — real
orchestrator, asserts the committed `PlanJson` release and the freed slot.
**Status: builds; not yet seen in an app session.**

### 4.2 Chooser produced no verdicts — FIXED IN THE HARNESS, UNVERIFIED IN THE APP
Same session: `arenaChoice` null on all 24 beats. After the fix, a 12-beat harness night journals:

```
arena drinks: play (fit .2, opp .5, nov 1, pace 1) — the night opens on a scene
arena drinks: play (fit .9, opp 1, nov .8, pace 1) — worth a scene under Normal pacing
arena terrace: skip (fit .5, opp 0, nov 1, pace .6) — nobody is there for it
```

### 4.3 Session page shows nothing — IMPLEMENTED, NEVER COMPILED BEFORE HANDOVER
Agent-60 added `DramaNightView.cs`, `DramaNightPanel.razor`, `DramaBeatBlock.razor`, and wired them
into `DramaWorkspace.razor`. The tree did **not compile** when the agent stopped (missing
`using DreamGenClone.Domain.RolePlay.Drama.State;` in `DramaNightView.cs` — fixed by hand afterwards).
Web and Tests builds are green now, but **no one has loaded a session page on this build**.

### 4.4 Stale catalog rows are never pruned — **FIXED AND VERIFIED**
The removed `char.party-other2` stayed in the database and **failed schema validation at genesis**
(`DRAMA-SEED-001: CharacterDefinition.identity.source` — the `Authored` enum member no longer exists);
every session died at genesis until the row was deleted by hand.

Fixed in **both** seeders (they are duplicates of each other):
`DramaContentSeeder.PruneRemovedEntriesAsync` and `DbQuery/DramaSeed.cs` `PruneRemovedEntriesAsync`.
Any `Origin = ContentPack` row of a kind the pack still emits whose `EntryId` is not in the pack is
deleted; operator-edited rows are protected. Verified:

```
insert probe row → drama-seed:
  Drama seed: pruned removed pack entry FactType:zz.prune-probe2
  … pruned=1 pack=drama-core@1.6.27
  probe rows remaining: 0
```

Limitation: a **whole kind** disappearing from the pack is not pruned (only entryIds within kinds the
pack still emits).

---

## 5. What was verified today (only this)

A 12-beat harness session on the current tree (`artifacts/validation/accept3`), default settings,
exhibitionist wife + oblivious husband, pack 1.6.27:

```
status:      Running, 12/12 (limit reached)
themes:      ignitions=3  acts=5 (exhibitionism=3, public-facade=1, wife-reawakening=1)
             duds=1  secondary=2  no-act=25
spark tests: 132 tested, 7 eligible, 4 caught
arenas:      drinks@living-room · terrace@garden, live per beat
verdicts:    play / skip with score terms and reasons (quoted above)
```

That is the first session on the final tree that shows: a theme igniting **and acting**, a release
firing, arenas live, and real verdicts — with no failed step.

Everything else in §2 marked "unit" has **not** been seen in a real session.

---

## 6. How to run things

**Build (side output; the app's `bin` is locked while it runs):**

```
dotnet build DreamGenClone.Tests\DreamGenClone.Tests.csproj -p:BaseOutputPath=artifacts\verify-build\ -v q --nologo
dotnet build DreamGenClone.SessionHarness\DreamGenClone.SessionHarness.csproj -p:BaseOutputPath=artifacts\verify-build\ -v q --nologo
```

**Tests** (only run `fast` at a batch boundary — 12 minutes; it has never caught a wiring bug):

```
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --filter "FullyQualifiedName~RolePlay.Drama|FullyQualifiedName~Architecture"
dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-build --filter "FullyQualifiedName~DreamGenClone.Tests.Harness"
```

**A session** (this is the real gate):

```
dotnet DreamGenClone.SessionHarness\artifacts\verify-build\Debug\net9.0\DreamGenClone.SessionHarness.dll drama-create `
  --source-db DreamGenClone.Web\data\dreamgenclone.db --out artifacts\validation\run1 `
  --max-steps 12 --seed 51 --wife-personality wife.uninhibited --wife-sexual-self sexself.exhibitionist `
  --husband-personality husband.oblivious --no-tendencies
```

Then read `artifacts/validation/run1/run-0/transcript.md` and check the header lines:
`- themes:`, `- spark tests:`, `- arenas:`, and the per-beat `- arena …: <verdict>` lines.

**Pack regeneration** (only when content changes): rebuild the harness first, remove
`content/drama/working`, then `convert --source-db … --out content\drama`, then `drama-seed`.

**Publishing the app** (so a human can click it):

```
dotnet publish DreamGenClone.Web\DreamGenClone.csproj -c Debug -p:BaseOutputPath=artifacts\web-publish\bin\ -o artifacts\runtime\web\<ts> -v q --nologo
dotnet artifacts\runtime\web\<ts>\DreamGenClone.dll --urls http://localhost:5177 `
  --contentRoot D:\src\DreamGenClone\DreamGenClone.Web --webroot artifacts\runtime\web\<ts>\wwwroot
```
…and make sure the working directory's `data/dreamgenclone.db` is the seeded database (§3), or the
app will show old content no matter what is in the pack.

---

## 7. Acceptance criteria for "it works" (do not accept less)

| # | criterion | evidence |
|---|---|---|
| A | session creates, no GEN-* | session id + genesis line |
| B | a theme ignites within 10 beats, or is refused with a reason | `ignition` JSON |
| C | that theme acts, or releases and another ignites | `theme-act:` / `dudReleases` |
| D | arenas live each beat | `PlanJson.arenas` |
| E | a verdict on every ordinary beat; ≥1 montage on Collapse | `arenaChoice`, `Kind=Montage` |
| F | no failed step | report.json |
| G | the **session page renders** theme / arena / verdict | HTML from the running app |
| H | the prose reads coherently | quoted, read by a human |

**A claim of "works" requires A–G on the app path, plus H read.** Nothing else counts. In particular,
a passing unit test, or a harness transcript, is *not* evidence for G.

---

## 8. Next steps, in order

1. **Prove the app path** — publish, create a session **in the app**, and check A–H. Fix whatever fails.
   This is the only step that matters until it passes. (Note: the app re-seeds its database from
   `content/drama` on start, so a restart picks up pack additions/updates; deletions are pruned now.)
2. **Verify the session page** actually renders `DramaNightPanel` / `DramaBeatBlock`
   (`DramaNightView` was never compiled before handover; builds now, unproven in a browser).
3. ~~Prune stale catalog rows in the seeder~~ — **done and verified** (§4.4).
4. **Competition's last mile** — its spark is calibrated (p≈0.20) but it rarely catches in the beats
   left after an early theme exhausts; either raise its weight or accept the dice.
5. **The last time-design gap** — beat duration as a band read from the prose (activities and days
   jump time correctly; a single beat cannot yet say "two hours later").
6. Optional: the ArenaGap journal now records "no decision" beats — check it reads well in the UI.

---

## 9. Process lessons (the expensive ones)

- **Tests of the wrong level are worse than no tests**, because they licence the word "validated".
  Every lifecycle/wiring rule must be proved through the **orchestrator** against committed plan JSON;
  every behaviour claim through a **real session**; the UI through the **running app's HTML**.
- **One pack owner at a time.** Three agents writing the same pack produced a broken tree and a lost
  day.
- **Agents are poor value for small changes.** A mechanical edit costs them a build, a 12-minute suite,
  a pack conversion and a decisions essay. Do small things directly.
- **Never trust a green suite as a delivery claim.** State the level: unit / orchestrator / real night /
  browser.

---

## 10. Open design decisions (not implemented or not decided)

- **Beat duration from the prose** — designed (`TIME-AND-OCCASIONS-DESIGN.md` §3.1, T2), unbuilt.
- **Open-ended spans** (`span = open`, a weekly rhythm) — designed, unbuilt; only Party (1 night) and
  Campground (14 days) exist.
- **Theme model doc** (`THEME-MODEL.md`) — the nine themes, the husband knowledge matrix, the acceptance
  ladder. Mostly implemented; the bundle labels now match it.
- **`crossingSupport`** — deleted.
- **The "he knows, she doesn't know he knows" variant** — implemented as `knows-she-does-not` for
  facade/cuckold; verify it reads correctly in prose (never tells her).

---

## 11. Tree state

- **Nothing is committed or pushed.** No `git restore/checkout/stash` was used.
- The tree builds: `Domain`, `Web`, `Tests`, `SessionHarness`.
- `fast`: 2079/1 (the single failure is `RolePlayNoFallbackGuardTests.LegacyFolders_MatchTheDebtList`
  against the untracked `DreamGenClone.Web/Application/RolePlay/SceneVideoPromptTriggers.cs` — not
  ours; leave it or fix its owner's file).
- Two app instances may be running: `:5177` (old build, its own DB) and `:5178` (current build, its own
  DB). Neither is authoritative until §3 is fixed.
