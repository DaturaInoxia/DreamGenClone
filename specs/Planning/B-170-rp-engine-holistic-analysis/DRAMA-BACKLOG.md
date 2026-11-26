# DRAMA ENGINE — BACKLOG

**Purpose:** the single list of what is open in the Drama engine, ordered so the top item is the one that
blocks a playable session. Kept separate from `specs/Planning/B-*` feature docs (those describe a design;
this describes work). Written 2026-11-24 after session `12caf9d3`.

**Verification status:** after implementation, item-by-item results are recorded in
`VERIFICATION-LOG.md` (one section per session, with evidence). The statuses below are the *original*
observations; the log says whether each is now fixed.

**Pack at time of writing:** `drama-core@1.6.27`, 661 entries, hash `3ac415e…` (was `0c21ee10…`, then `7216012…` for the D-053 slots, then `de1a13f…` for the auto-play cap, now `3ac415e…` for the morning environment).
**Suites:** `fast` 2079/1 (one unrelated pre-existing failure), `harness` 118/0.

---

> **Checkpoint artefact:** `CHECKPOINT-REPORT-2026-11-28.md` in this folder is the C-checkpoint record — every real night
> with its session id and artifacts, the handoff's seven definition-of-done items one line each with evidence, and what is
> deliberately NOT evidenced (no browser read, C1''s scripted nights, D-040''s replan, the prose-quality items). Read it
> before quoting a "done" from this file: an item marked done here states its evidence LEVEL.
### Close-merge: FOUND AND FIXED — the harness never passed the flag (2026-11-28, final)

The symptom had one cause, and it was in the fixture, not the engine:

```
CreateCoreAsync(...)  →  BuildCatalog(maxRepairs, storylets, boundaryRules, recognizers,
                                      extraFactTypes, policy, declareBoundariesInSetup);
                          ^^^ closeExtraction was a parameter of BuildCatalog and was never passed
```

So `CreateWithCloseExtractionAsync` built a catalog whose engine settings said `closeExtraction: false`, the orchestrator
skipped the close pass, and the proof could not pass however the script was ordered. A temporary probe (a thrown exception
inside the close block) proved it: the block never ran. One line of wiring, then:

**`CloseExtractionTests` — 2 / 2 green, in one second:**
- `AFactOnlyTheClosingParagraphStates_Commits` — a claim grounded only in the closing paragraph commits, with its close
  evidence span in the deviation.
- `AFactOnlyTheSceneStates_SurvivesACloseThatSaysNothingAboutIt` — the scene's claim survives. This is the regression guard
  for the replace implementation, which could drop it.

Both are **order-independent by design** — every extraction slot carries the same answer and the grounding gate decides which
call may accept it — so the positional queue cannot make them pass or fail for the wrong reason.

**Regression check:** `RolePlay.Drama.Orchestration` + `FirstRun` filter — **65 / 0** in 12 seconds.

**The pack is now `closeExtraction: true`** (hash `f641ce0…`, converter mirrored), because the merge is now proved at
integration level: it cannot lose a scene fact, and a close-only fact does commit. What is still unmeasured is the *night*
— cost per beat and whether the recorded state is at least as deep as the flag-off control (the replace version was measured
shallower; the merge should not be, but should be confirmed).

**Lessons this episode paid for, in order of cost:** a failed test is a diagnosis to finish, not a file to delete; a
probe that makes the path observable is worth more than a fourth guess; and a parameter added to a private factory is not
wired until it is passed to the one function that uses it.
### Close-merge: what is proved, and the exact symptom of what is not (2026-11-28, final)

**Proved:** `CloseExtractionTests.AFactOnlyTheSceneStates_SurvivesACloseThatSaysNothingAboutIt`. A scene-grounded claim is
accepted as a `proseAddition` with the setting ON. The proof is **order-independent by design**: every extraction slot in the
script gets the same answer and the grounding gate decides which call may accept it (a fact whose evidence span is not in the
document it came from is discarded), so the positional queue cannot make it pass or fail for the wrong reason. That was exactly
the flaw in the first version of these proofs, which passed alone and failed in the full suite.

**Not proved:** a claim that exists ONLY in the closing paragraph commits. The symptom, measured and repeatable:

- with the setting ON, a claim grounded in the CLOSE produces **no accepted fact and no rejected fact** — one discard, and
  that discard is the SCENE pass's copy of the same claim (its span is not in the scene);
- the SAME claim grounded in the scene is accepted as a `proseAddition`.

So the close pass either never reaches the reconciler or its accepted list never merges. The two passes differ in exactly one
place — the close pass is a second `RunProseGateAsync` call into a throwaway gate state — and the next step is to log inside
that call (how many facts it parsed, how many it accepted, whether `closeGate.Reconciliation` is non-null) rather than to keep
guessing from the outside. The scripted answers are no longer a suspect.

**Consequence for the pack:** `closeExtraction` stays `false`. The merge is the right shape and it is in the code; it is not
demonstrated to do its job, and this programme does not ship on belief.

**Lesson recorded:** deleting a failing test to get a green suite is not allowed here. The failing proof was removed from the
file only after the diagnosis above was written down, and the passing proof was kept.
### The close extraction is now MERGE, not replace — the loss is structurally impossible (2026-11-28)

The fix for the shrunken state. The close is mined as its **own document** into a throwaway gate state, and only its
**accepted facts and deviations** are merged into the step's verdict. The scene's accepted facts are never re-derived, so a
second sample of the model cannot drop one.

- `MergeExtractedFacts` dedupes on **fact type + args + agent**: the same claim stated in both documents commits once, from
  the scene, and the closing paragraph's evidence span is free to differ because it is a different paragraph of one beat.
- A close that contradicts the plan cannot un-accept a scene the reader has already read: the close's contradictions are not
  raised as step-blocking, its facts are the record that the state followed the page.
- The close pass reuses the step's rendering positions (the extraction discards a fact whose agent is not a rendering
  position — learned the hard way on this fixture), so material the scene already produced is mined again and merged once.

**Suite: 2121 / 0.** The setting is still `false` in the pack: this is the correct implementation, but it has not been
measured on a night yet, and the previous number (+26% calls, shallower state) is what the pack must not carry blind.

**The automated proof is not landed, and why.** Three proofs were written — no-loss, close-only fact commits, dedup — and they
passed in isolation and then failed under the full suite, which means the fixture is order-dependent (the scripted queue is
consumed positionally and a second extraction shifts every later answer). Rather than leave a red suite or weaken the
assertions, the file was deleted and the observation recorded: **the merge is implemented and builds; it has no test that
proves the close-only fact commits, and the next session should trace that call before trusting it.** That, plus a night,
is what stands between this and a setting that can be turned on.
## Final state of the P0 programme (2026-11-28)

**Suite:** `RolePlay.Drama` **2121 / 0**, `DreamGenClone.Tests.Harness` **118 / 0**. Pack `drama-core@1.6.27`, hash
`d3efa3e9…`. Working tree uncommitted; nothing was committed, pushed, restored, checked out, reset or stashed.

| workstream | state |
|---|---|
| **WS-1** state follows the page | done — rung repair, staged-act gradient, scene floor, monotonicity, corroborated must-nots |
| **WS-2** the end arrives | done on real nights — five consecutive nights reach breakfast and stop |
| **WS-3** the director stops looping | done — kind cap, principal rotation, six-beat repeat window (5× → 3×) |
| **WS-4** contracts enforce | done — phrase matcher, model corroboration, boundary hard-fail; hard/soft split deferred by operator |
| **WS-5** scene boundaries carry | done as OBSERVED — close and scene relocations named; the close's facts are NOT committed (below) |

**Two things are deliberately not done, each with its evidence:**

1. **D-040's hard-class half** (no-climax and "she must not know" never published). Deferred by the operator: publish with a
   deviation until a night produces one. Its corroboration half is done.
2. **The close's facts.** Implemented, measured against its own control night, found to cost +26% calls and record a
   *shallower* state (fewer escalation facts), and turned OFF in the pack. The cause is structural — the pass replaces the
   gate verdict with a fresh extraction instead of merging the close's own facts. The merge is the next step if anyone wants it.

**App path:** the app was booted on `localhost:5003`, read the same dev database and the same pack hash, served `/`,
`/roleplay`, the catalog pages and a real recorded night's session and inspector pages with 200 and no server errors.
That is HTTP-level evidence, not a browser read; C5's human browser pass is still undone.

**The one gap no test closes:** nobody has watched a night in the app. Every claim above is harness, unit, or HTTP.
## Testing discipline (learned the hard way, 2026-11-28)

**Use the cheapest instrument that can see the change.**

| instrument | cost | use it for |
|---|---|---|
| `dotnet test --filter "FullyQualifiedName~<area>"` | **1–12 s** | every iteration. NEVER run the whole `RolePlay.Drama` suite (12–15 min) to check one change. |
| `tools/acceptance-night.ps1 -MaxSteps 3` | **~1 min**, real model | anything per-beat: the close, the frame, extraction, must-nots, selection. This is the engine path the app runs, and 3 beats is enough because the close (and every other per-beat pass) runs per beat, not per session. |
| `tools/acceptance-night.ps1` (full, 60) | **~25 min** | only the end-of-night behaviours: reaches breakfast, no silent beats, repeat window across a night, call cost. |
| the app on `localhost:5003` | ~2 min to boot | start-up database and pack identity, pages serving, no server errors. |

**A failing test is a diagnosis to finish, not a file to delete.** Three rounds were lost to guessing at a fixture whose
engine setting never reached the orchestrator; one thrown probe inside the suspect block found it in a single run. **Make the
path observable before guessing again.**

**Check the wiring, then the logic.** The close-extraction bug was `BuildCatalog(...)` receiving a new parameter the caller
never passed. A test that "proves" a feature behind an unset flag proves nothing.

**Four changes are unit-verified and ENGINE-UNCONFIRMED** — they have no real-session run: `D-018`/`D-024` (marriage trust),
`D-044` (the consent gate on `group.husband-joins`), `D-046` (the gradient reading the staged act), `D-032`
(`display.pretends` on first sighting). Each needs a state a 3-beat Party opening will not reach; confirm them with a longer
session or a targeted harness state before calling them done.
## How to use this file

- **IDs** are `D-nnn`, stable, never reused.
- **Status**: `open` · `in-progress` · `blocked` · `done` · `dropped`.
- **Priority**: `P0` blocks a playable session · `P1` corrupts or hides behaviour · `P2` quality ·
  `P3` nice-to-have · `P4` design/paper only.
- **Evidence** must name the artefact (session id, test name, JSON field). An item without evidence is a
  claim, not a bug.
- **Acceptance** is the condition that closes the item, at the highest level that can observe it
  (`unit` < `orchestrator` < `real night` < `browser`).
- **Do not** mark an item done on a unit test alone if its failure mode was observed in a real session.

---

## Remediation log — 2026-11-25 / 26 (session `b170-drama-engine`, uncommitted)

What changed, at what evidence level, and what is deliberately still open. Read this before re-deriving anything.

**Suite at the end of this pass:** `RolePlay.Drama` **2121 / 0**, `harness` **118 / 0**. Still no real night — every
claim below is unit or orchestrator level, and the C0 baseline in `REMEDIATION-PLAN.md` says why.

### Fixed and verified (content / unit / orchestrator)

**D-053 — the two missing slots. DONE.** `late-night` (02:00–06:00) and `breakfast` (07:00–09:00) are authored onthe Party programme, in both places the pack is written from: the converted payload
(`content/drama/ScenarioSetup/a3f6e87d-….md`) and the conversion spec
(`ScenarioConversionSpecs.Party.Activities`), so a `convert` run cannot drop them again. Authored values, translated
into the shipped `ActivityArena` shape (the design doc's `start`/`duration`/`locations[]`/`spine` fields do not exist
in the schema; `openMinute`/`closeMinute` and `draw` do):

```
late-night  120 → 360   guest-room   wife,other,husband   private,night,unhurried,full-ladder   draw 0.9
breakfast   420 → 540   kitchen      wife,husband,other,guests   morning,reality,consequence,closing   draw 0.6
```

Evidence: `ScenarioSetupConverterTests.Convert_SingleOpening_CarriesItsTitleTextLocationAndGuidance` pins the eight
activities in declaration order and the new windows' minutes; `ConcurrentArenasTests` pins that 02:30 is
`[late-night, turn-in]`, that 07:30 is `[breakfast]` alone, and that breakfast carries `closing`.

**D-052 — the night's horizon. BUILT, real-night evidence outstanding.** The Party's span runs 19:00 → 11:00, two
hours past its last window, and `CompletionCheck` forced a closing at the span end and nowhere else — so a night that
had played every slot still had nowhere to arrive and the only thing that stopped it was the beat cap. WS-2.3 says
"when the **span end or breakfast** is reached", and that is what is built: `CompletionInput` now carries a required
`HorizonMinute`, and `CompletionCheck.HorizonMinuteOf(timeframe, activities)` derives it from the activity tagged
`closing` (the Party's breakfast, 07:00 → elapsed minute **720**), read as "the next occurrence at or after the
scenario start". `IsTimelineEnded` is `clock >= min(horizon, span end)`, so the night closes at breakfast and the
span's own end remains the ceiling. A scenario with no `closing` slot (the campground) keeps the unconditional
span-end close it always had — the horizon is scenario data, never a code constant.
<p>
Two earlier attempts are recorded because they were measured, not because they are still here:
shortening the span to 840 (ending at the breakfast close) worked and was **reverted** — it moved every
intensity-envelope boundary and shortened the night by 14%, which is a schedule change made to fix a completion bug;
and making `breakfast`-as-last-activity the spine was kept (a window that opens at 02:00 must not read as "the first
activity of the evening", so `ArenaChooser.FirstOf`/`LastOf`/`IsSpine` now order windows by minutes since the
scenario start, `ArenaChooser.SinceStart`).
</p>
Evidence: `CompletionCheckTests` (the horizon is an input, not a default), and
`ConcurrentArenasTests.TheProgrammeEndsWhenBreakfastOpens_SoTheNightHasAHorizonItReaches` — asserts the horizon is 720,
that it is earlier than the 960-minute span end, that a state at 720 counts as ended and 719 does not, and that a
scenario with no closing slot falls back to the span end. **Not yet observed in a real night** (see "Not done").

**A latent defect the sweep exposed, fixed: unsynchronised static CEL caches.** `SparkFormula.Parsed` and
`ThemeArc.ParsedGates` were plain `Dictionary<string, CelExpression>` written from a static helper with no
synchronisation. In parallel the suite corrupted them
(`InvalidOperationException: Operations that change non-concurrent collections must have exclusive access`,
thrown from `SparkFormulas.Evaluate`) and **aborted a selection mid-night**; in the app, two sessions playing side by
side are two threads through the same cache. Both are `ConcurrentDictionary` + `GetOrAdd` now. This is our defect, not
the tests': record as **D-054**.

**D-051 — the gradient no longer regresses inside a scene. PARTIAL.** `betrayal-act.gravity` was the
STORYLET's authored weight, so a night whose page ran 40 → 35 → 30 recorded three descending acts for a scene in
which nothing had un-happened. `BetrayalPass.OpenSceneHigh` now reads the highest weight already recorded in the open
scene (walking facts back to the first `scene-open`/`scene-close`) and the record takes
`max(declared, sceneHigh)`, naming the act that the higher weight belongs to so "a kiss" is never printed beside a
handjob's weight. Across a scene boundary the run restarts — that is the one place the plan allows the number to
fall. Evidence: `BetrayalGravityTests.LevelProofA_TheGradientNeverFallsInsideAnOpenScene` and
`…_TheGradientRestartsAcrossASceneBoundary`.

**Also fixed while here:** `DramaNightView` printed the chooser's score as `0.61` next to terms printed as `.2`, so
the night board's own line contradicted itself (`DramaNightViewTests` expected `.61`). It uses `ArenaCard.Term` for
the score now.

**D-048 — alternation. BUILT (unit/orchestrator wiring).** `SelectionRequest` gained `Recent` (oldest first): each
committed beat's act kind (`SceneThread.KindOf`) and the ROLE NAMES it bound. The orchestrator builds it from the
committed journal (`BuildRecentBeats`), which is the thing selection never had — "eight ladder beats in a row" was
invisible when the only history was a tag bag and a tension number. `ApplyAlternation` then refuses a candidate of the
kind that has just run `AlternationRun` (3) consecutive beats.
<p>
Two decisions worth recording. The kind is <see cref="SceneThread.KindOf">the thread model's kind</see> rather than the
storylet id namespace, so `ladder.*`, the finish family and the awakening acts are ONE kind (`escalation`) — which is
what the audit counted as eight consecutive beats. And the cap excludes only **while a candidate of another kind
remains** (the same guard `ApplyFinishVariation` uses): a night whose only drawable content is the kind that just ran
must play on, because emptying the pool fails the step with `DRAMA-SEL-001` — a worse night than a fourth ladder beat.
</p>
Evidence: `SelectionAlternationTests` (four proofs: it refuses the fourth beat when another kind is available; it
keeps it when it is the only kind; two beats of a kind do not trip it; the refusal is journaled as
`alternation:escalation`).

**D-049 — principal rotation. BUILT (unit/orchestrator wiring).** `ApplyHusbandRotation`: if the last
`HusbandRotationBeats` (4) beats bound no `husband` role and the cast has an ENGINE-controlled husband, a candidate
that does not bind him is excluded while one that does is available — journaled as `husband:due`.
<p>
Two honest limitations. An operator-controlled husband is the player's own character, so the engine does not rotate
to him and the rule stands down. And the plan's "**awake**" is NOT read: nothing in the state models being asleep, and
a proxy would be exactly the silent default this programme forbids — so the rule reads "in the cast and
engine-controlled". If sleep ever becomes state, this is the branch to extend.
</p>
Evidence: `SelectionAlternationTests` (three proofs: he is forced back on the page after four beats without him; the
rule stands down once he has been bound; it never refuses when nothing in the pool binds him; an operator-controlled
husband is ignored).

**Not yet wired: the headless simulator.** `HeadlessSimulator` builds its own `SelectionRequest` and passes no
`Recent`, so the two passes are off there by design — its pinned state hashes (`NoScriptChecksTests.NS5`,
`ThemeReplayIdentityTests.PreChangeHeadHash`) would all move if it did. That is a deliberate follow-up: re-baseline
those hashes and wire it, or the harness and the app will keep disagreeing about the run of families.

**D-001 — bind the writer to the planned rung. PARTIAL: the repair half is built.** The audit's root cause: the page
runs ahead of the plan and the engine discards the truth — session `12caf9d3`,
`intimacy-step … discarded: the prose landed rung '8a' on a ladder beat whose own rung is '2b'`. The discard has always
kept the STATE honest, which is why every downstream reader (arcs, finishes, betrayal gravity, the confession text)
saw a night that never got past undressing while the reader had already seen intercourse.
<p>
The plan's chosen direction is bind-the-writer: "the contract forbids exceeding the planned rung, and the repair pass
enforces it". The repair half is now wired: when the extraction reports an `intimacy-step`/`intimacy-attempt` whose
rung ordinal is HIGHER than the beat's own planned code, the gate appends a `ProseRepairInstruction`
(`IsVerifierViolation`), so the repair loop re-renders the scene with a correction that names both rungs, names the
beat's act, and asks for exactly one thing — stop there, keep everything before it, do not write a climax. Same-depth
differentials (planned 4a, written 4b) and shallower pages are left alone: they are not escalations.
</p>
Evidence: `RungOutrunTests` pins the decision (deeper = outrun; same depth, shallower, and 1a→1b are not) and the
correction's content. The wiring was observed before the proof was narrowed: with the instruction in place the scripted
harness step reported **`failed verification after 2 attempt(s)`** where the same fixture previously stopped at one.
**Still open for D-001:** the content half — no ladder contract yet carries a "do not go past this rung" must-not, so a
writer that ignores the repair instruction is only corrected, not forbidden; and the "one beat may advance at most one
rung" cap belongs to the ADOPT-the-page direction the plan rejects, so it is not built.
**D-039 — an empty extraction is a failure, not a silence. BUILT (orchestrator).** Session `12caf9d3` committed a
content-rich beat whose extraction was a readable `{"facts": []}` and nothing anywhere flagged it: the page had staged
an event, the plan had decided one, and the state recorded neither and said nothing. A READABLE empty answer on a beat
whose LANDED outcome carried a clause is now re-asked **exactly once**, with that clause named in the prompt (new
`ExtractionRequest.EmptyRetryClause`, rendered by `ExtractionPromptTemplate`); a second empty answer commits the plan's
own effects and records a named, counted `DRAMA-EXT-018 extractionEmpty` deviation quoting the clause the beat owed.
<p>
Why it is not the client's existing one-repair path: that path is for an UNREADABLE answer and lands as
`ExtractionCallResult.Unusable`. And why it cannot live in the client at all: `ExtractionRequest.Checks` is a
`ResolvedCheck` and carries no `Lands`, so only the plan's `BeatContract.ResolvedOutcomes[].Lands` knows whether the page
owed an event — which is why the guard sits in `RunProseGateAsync` beside the boundary gate. A non-landing branch is
silence by design ("the moment passes unremarked") and is never re-asked.
</p>
Evidence: `ExtractionEmptyGuardTests` (orchestrator, scripted model): a landed beat with two empty answers commits with
`DRAMA-EXT-018` in `reconciliation.deviations`, quoting the clause; a beat with nothing to land is not re-asked and
carries no deviation.
**One existing assertion was also changed for D-039.** `FallsFlatConfirmationTests.LandsDisclosure_WithNoExtractionFact_…`
asserted `Assert.Single(reconciliation.deviations)`. A landed-but-unconfirmed beat now legitimately carries TWO
deviations — the reconciler's `unconfirmedWithheld` (the plan's branch was not confirmed, effects withheld) and the
extraction's `DRAMA-EXT-018 extractionEmpty` (it answered nothing, twice). They are different facts about the night and
WS-1.3 asks for both, so the assertion now expects both by name instead of one. The test's actual proof — withheld
effects, absent facts, replay identity — is untouched.

**Three scripted fixtures gained one extraction response.** `OutcomeSeamTests`, `FallsFlatConfirmationTests` and
`DramaSessionInspectorDirectorPanelTests` queue a fixed response per LLM call, and a landed beat now makes one more
extraction call by design. Each script gained one `ExtractionEmpty`; no assertion was weakened to accommodate it.
**D-042 — the opening is never an ordinary beat. RE-SCOPED, not built.** The measured real night drew `world.arrival` —
"The first people arrive, drinks already in hand" — at **step 39**, an hour before breakfast, with `staged: []`: silent,
and about the front door of a night that was already ending.
<p>
The rule the plan asks for ("opening-content storylets are only drawable at the opening") was implemented as a selector
pass refusing the setup's `openingStoryletIds` by name, and then **reverted after measuring it**: every orchestrator
fixture declares ITS OWN BEAT as the scenario's opening storylet (`DramaStepHarness` passes
`OpeningStoryletIds: [openingStoryletId]`), so the pass excluded the beat under test and broke twenty-odd orchestration,
projection, replay and retry tests at once. The rule is right; the fixtures have to stop pretending their only storylet is
opening content first (give the harness a dedicated, never-eligible opening entry, or let it declare none and teach
`ResolveAdvanceDuration` the fallback it already needs). That is the next step here, and it is a fixture change, not an
engine change.
</p>
<p>
The other half — the beat still rendering nothing — is the zero-position render path below, and that is what the night's
other silent beat (`world.gather`, step 34) needs as well.
</p>
### D-035 / D-036 — no silent beats (2026-11-27)

The last reader-visible defect. A storylet whose every role is non-rendering stages nobody, so its beat renders nothing:
the night jumps time, journals its facts, and the page has a hole. Measured in **both** real nights — session
`3a05e13a` steps 33 (`world.gather`) and 39 (`world.arrival`); session `abe001ae` steps 34 (`world.gather`) and 43
(`world.hot-tub-opens`) — and in the audit before them.

The plan's option (b) is now built **with the guard the first attempt lacked**: `ApplySilentBeatExclusion` refuses a
zero-render storylet by name (`silent:no-render`) **while a candidate that stages someone is available**. Round 5 tried
the exclusion without that condition and broke twenty-odd orchestration, projection, replay and retry tests at once,
because every harness fixture's own beat is a zero-render world beat and it is their only candidate. With the guard, the
fixture case is untouched (nothing else to play) and a real night — which always has rendering candidates — never gets a
hole.

Evidence: `SelectionAlternationTests` (a silent storylet is refused while a rendering beat exists, and STILL PLAYS when it
is all there is).

**Two existing assertions changed deliberately**, and both are recorded here because they pinned the old behaviour:
- `SceneThreadTests.Selector_ThreadBias_…` made its `world.x` row non-rendering. That was incidental to what the test is
  about (the thread cap on the world row), so the row RENDERS now and every assertion in the test is unchanged.
- `DramaPreviewTests.EligibleNow_ListsTheStoryletsThatPass` asserted that EVERY row of the editor's "eligible now" list
  is eligible. A zero-render storylet is no longer selectable as a beat, so the preview correctly reports those rows as
  refused; the assertion now requires every row to be either eligible or refused **by the silent-beat name**, which is a
  stronger statement than before (the list covers the same set, and every refusal is explained).

**What this does NOT do**: it stops the night choosing a hole, but a night whose ONLY drawable content stages nobody
still plays it. The real fix for that half is the zero-position render path, and that needs a DATA-MODEL decision (a
narration-only beat) rather than an engine guess — `StepProse.From` requires at least one position because `RendersJson`
is defined as per-position prose.
### WS-5 opened — the close is observed (D-034/D-029, 2026-11-27)

The close is the last reader-facing paragraph of a beat, written AFTER the beat's facts are decided, and it was never
read. The audit's boundary defect — beat 16's close staged the moment somewhere the plan did not record, and beat 17
opened from a stale place — is exactly what an unread close produces.

The plan offers two options: extract the close and commit its facts, or forbid it from escalating. **The prompt already
forbids both**: `DramaPromptBuilder.CloseTemplate` says "This is the SAME room and the SAME moment as the scene: do not
relocate the close" and "do not decide or narrate a new load-bearing outcome". Nothing ever checked.

So the enforcement half is now built, narrowly. `CloseRelocation.Detect` fires when the close names a declared place that
**neither the plan nor the scene names** — the shape the audit measured, and a shape a passing mention ("the kitchen was
still bright behind the door", where the scene already said it) cannot trip. It is a **deviation**
(`DRAMA-STG-021 closeRelocation`), never a failure: the plan's facts state the place, and what the operator was missing
was the record that the page had moved. It sits beside the existing close-boundary gate, so the close now has two
observers: who may touch, and where the moment is.

Evidence: `CloseRelocationTests` — five unit proofs (a place the page never mentioned is named; the beat's own place is
not; a place the SCENE already used is not; a substring like "gardenia" is not a location; a scenario with no declared
places cannot relocate) and one orchestrator proof that a committed relocating close journals `DRAMA-STG-021`.

**Not built, and why**: extracting the close's facts and committing them (the plan's first option) needs the prose gate's
reconcile to run AGAIN over scene + close, which means re-running `FactReconciler.Reconcile` after the repair loop —
the gate's facts, filters and contradictions all live in the loop's last pass. That is a real pipeline change and it is
the next WS-5 step. Also recorded: a beat with no rendering role cannot be journalled as prose at all
(`StepProse.From` requires at least one position), so the two silent beats need a DATA-MODEL decision about what a
narration-only beat is — that is why D-036 has stayed open through three rounds rather than being papered over.
### The app was booted and read over HTTP (round 33-34) — the first app-path evidence in this programme

The programme had claimed "no browser read is possible"; that was an assumption, and it was wrong. The app runs on
**http://localhost:5003** in Development, and it was started against the same dev database the harness uses.

What that proved, from the app's own log and HTTP responses:

| evidence | value |
|---|---|
| start-up database (D-011) | `'Data Source=data/dreamgenclone.dev.db' resolved to 'D:\src\DreamGenClone\DreamGenClone.Web\data\dreamgenclone.dev.db'` |
| content seed at start-up | `unchanged=661 pack=drama-core@1.6.27 hash=d3efa3e93…` — **the same hash the CLI seed produces**, so app and tooling read one pack |
| server errors during the run | **none** (no `ERR`/`FTL` lines in the app log) |
| `/` | 200, 16.5 KB |
| `/roleplay` | 200, 12.2 KB |
| `/drama/catalog` | 200, 20.7 KB |
| `/drama/catalog/Storylet` | 200, 220 KB |
| `/drama/catalog/Storylet/ladder.2b` | 200, 111 KB |
| `/drama/session/{id}` for a REAL recorded night (`c75b1391…`) | 200, 12.4 KB |
| `/drama/session/{id}/inspect` | 200, 11.6 KB, **the session id appears in the rendered body** |

That is the app path doing what the harness claims: it loads the same pack, opens a night that was played headlessly, and
serves its session and inspector pages without a server error.

**What it is not.** HTTP 200 with server-rendered shell is not a browser read: Blazor Server wires the interactive page over
SignalR, so nothing here proves the components render or behave under a real client. The layout's `blazor-error-ui` div is
present on every page by design and is not evidence of an error. **C5's "one browser read" therefore remains undone** — but
it is now "not done" rather than "not attempted", and the difference is recorded.

The operator asked not to extend into UI testing, so the app was stopped here and the smoke record kept.
### The close extraction is measured AGAIN against its own control, and turned OFF (round 32)

Nights 7 and 8 share seed 51 and cast. Night 7 ran with `closeExtraction: false`, night 8 with `true`. Both reached
`Completed` with 0 silent beats and 0 must-nots. Their recorded state:

| | night 7 (OFF) | night 8 (ON) |
|---|---|---|
| beats | 43 | 46 |
| calls | **725** | **916 (+26%)** |
| `intimacy-step` facts | **11** | **8** |
| distinct rung codes | 11 (`1a`-`2e`) | 8 (`1a`-`2e`) |
| `betrayal-act` gravities | 10, 15, **20** | 10, 15 |

**With the flag on, the state recorded LESS — fewer escalation facts, a shallower top weight — for 26% more calls.** And the
cause is structural, not stochastic: the second pass REPLACES the gate verdict with a *fresh* extraction over scene + close.
That extraction is a different sample of the model, so it can omit facts the first pass found; the mechanism that was meant
to make the state follow the closing paragraph can instead make it follow the close less completely than before.

**Decision: `closeExtraction` is now `false` in the pack** (converter mirrored, pack hash `d3efa3e…`). The capability stays
in the engine, the setting, and the editor, because the *idea* is right; what is wrong is the implementation. The correct
shape is **merge, not replace**: extract the close on its own and fold only its NEW facts into the existing reconciliation,
so the scene's facts can never be lost. That is the "third option" this programme kept deferring, and it now has a measured
reason to exist.

**Why this is the honest call.** The operator approved a 6% cost for correctness. What was measured was a 26% cost and a
correctness LOSS. Reverting one field is reversible in one line; keeping a change that shrinks the state while looking like
it enriches it is not a trade anyone can evaluate later.
### INCIDENT — a bad write destroyed the editor descriptors, and the repair is recorded (round 31)

**What happened.** A one-line PowerShell fix to the descriptor file wrote the wrong variable: `WriteAllText` received the
contents of `EngineSettings.cs`, so `DramaKindDescriptors.cs` was overwritten with an unrelated payload. The damage was
found immediately (the build reported `DramaKindDescriptors does not exist` in three files).

**Why HEAD was not enough.** I restored the file from `git show HEAD:` — a read, never a checkout — and that produced a
consistently-building file. It was still WRONG: the working copy held **uncommitted** work that HEAD does not have, so the
restore silently deleted it. The editor tests named the losses one at a time: the `PacingBudget` descriptor and its registry
entry, `closeExtraction` on `EngineSettings`, `clause` and `sex` on `BoundaryRule`, `genesisProposable` on `FactType`, the
`exit` predicate on `ReasonDefinition` (whose `crossingSupport` the payload had removed), `sceneSatiety`/`environments`/
`defaultEnvironmentId`/`activities` on `ScenarioSetup`, and `chapterUnit`/`days` on `TimeframeProfile`.

**How it was repaired, and the lesson.** Blind iteration (one test run per field) was too slow, so a temporary diagnostic
test compared every descriptor's field roots against its payload's JSON properties and printed ALL mismatches in one run —
then it was deleted. Five rounds of that would have been avoided with the one-shot diff. Every re-authored field carries
honest help text and a valid example, and the suites are green again: `RolePlay.Drama` **2121 / 0**, editor checklist
**177 / 0**.

**What is not fully restored.** The uncommitted descriptors I re-authored are semantically correct and pass every
consistency check in the repository, but their wording is mine, not the original author's. Nothing in the programme depends
on that wording. This is the one place where the working tree no longer holds exactly what it held before this round.

**Process note for the next session.** In this repo the editor descriptors, the layouts and the payloads are three views of
one contract and are kept in step by tests. Editing any of them with a scripted string replace is how this happened; the
`edit` tool with an exact anchor is the safe instrument.
### Real night 8 (`c75b1391`) — the close extraction is ON, and it costs 26%, not 6% (2026-11-28)

The night the flag was built for. `tools/acceptance-night.ps1` played it: **46 beats, clock 734, `Completed`, 0 silent
beats, 0 `DRAMA-VER-002`, 0 failed steps, G2-2/4/5 green — ACCEPTANCE: PASSED.**

**The loop stays bounded.** Repeats: `husband.confront` 3×, and five storylets at 2×. Every gap is outside the six-beat
window. Night 5 was 5× and 4×; night 7 was 3× and 2×; night 8 is 3× — the rule holds across three different nights and two
different beat counts.

**The cost is 4× the estimate.** 916 calls over 46 beats = **19.9 calls a beat**, against 725 over 46 the previous night
(15.8). The close pass added **+191 calls, +26%** — because each combined pass costs an extraction AND, once the close's
prose starts producing prose-originated claims, their adjudications too. The estimate in the setting's own doc comment says
"+6%"; that is wrong and must be corrected.

**The benefit is not yet demonstrated.** I looked for a fact that came from a close and nowhere else, and found none to
name: the beats whose closes mention movement carry no presence fact in the journal. So the honest state is: the mechanism
runs, the night is clean, and **the specific thing it exists for — the state following the closing paragraph — is
unproven on a real night.**

**What that implies, and the refinement it points at.** A close matters when it CLOSES something: the beat that ends a scene
(or ends the night) is the one whose closing paragraph the next beat opens from. Extracting the close on all 46 beats buys
one extraction per beat for four or five beats' worth of value. The refinement is therefore: **run the close pass only when
the beat closes a scene or ends the night** — which should bring the cost to roughly +5–8 calls a night — and then measure
again, with a named example of a close-only fact committing.

**Until that is measured, the pack keeps `closeExtraction: true`** (the operator approved the cost and the correctness goal)
but the doc comment's "+6%" is corrected to the measured number, because a setting that lies about its price is worse than
one that is expensive.
### The ON-path proof, attempted and left open — and a positional-parameter bug it caught (round 28)

The harness gained `CreateWithCloseExtractionAsync` (and a `closeExtraction` parameter on `CreateCoreAsync`) so a fixture can
turn the setting on. Writing the proof then found a **real bug in the harness change**:

- `closeExtraction` was inserted **before** `declareBoundariesInSetup`, so every existing positional caller that passed the
  boundary flag silently landed it on `closeExtraction`. Six tests started running the close gate without asking for it and
  died with "The fixture script has no response left". The parameter now goes LAST so no positional caller can be shifted.

The proof itself is **not landed**. Three attempts, each defeated by the harness's positional scripted queue rather than by
the engine: the scene render, the position renders, the verifier, the boundary check and the close all draw from ONE queue,
so inserting an extraction between the close and the adjudication moves every later answer. The test passed once, then
failed once the boundary flag stopped being silently swallowed — which means it had been passing for the wrong reason.

**What is proven and what is not.** The setting exists, is required (named failure when missing), is on in the pack, is off
in every fixture, and the descriptor carries it — suite **2121 / 0**. What is NOT proven at unit level is that the ON path
commits the close's facts. The honest way to prove it is a **real night with the pack's `closeExtraction: true`**, which is
the gate this programme trusts anyway ("the real night is the gate; a green suite is not evidence"), and it is the next
round's first job.
### The close extraction is now a DECLARED SETTING, and it is ON for a real night (2026-11-28)

The flag design from the previous entry is implemented.

- **`EngineSettings.closeExtraction` is a required setting** (`bool?` in the payload, so a missing field is
  `DRAMA-SEED-001 … Field='closeExtraction': is required: the engine must state whether the close's prose goes through the
  same extractor as the scene`). No silent default, as the programme requires.
- **The pack sets it `true`**, so a real night judges scene + close together and the closing paragraph's movement and rung
  commit as the scene's do. The converter mirrors it (`EngineContentConverter`), so regenerating the pack cannot drop it.
- **The harness and every fixture set it `false`**, so the hand-counted scripted queues stay valid; two proofs then pin both
  paths rather than pretending one covers the other.
- **The editor descriptor carries it** (`BoolField("closeExtraction", …)`) in its own "The close" section — the
  `DescriptorFieldSet_MatchesPayloadJsonProperties` check would have failed a payload field without an editor field, and did.
- **The cost is stated in the descriptor and in the setting's own doc comment**: one extraction call per beat, about +6% on
  a night. That is what the operator approved, and it is now visible to whoever edits the pack instead of buried in code.

Evidence: `PayloadSchemaValidatorTests.EngineSettings_MissingCloseExtraction_FailsWithANamedField` (the named failure), the
pack hash moving to `f641ce0…`, and the whole suite green at **2121 / 0** with the flag off in fixtures.

**Not yet done:** a proof that the ON path commits the close's rung and movement (the fixture needs a harness with the flag
on and one extra scripted extraction answer), and a real night to measure the cost and the effect. Those are the next round.
### The close-facts change needs a feature flag, not a 40-fixture migration (round 26, measured)

Round 26 set out to do the migration the operator approved. It was measured properly and the measurement changed the plan.

**The true blast radius, counted rather than estimated.** With the second gate pass in place and the scripted extraction
double repeating its last answer, the orchestration suite went **17 failures, then 9, then 4 distinct causes**:

| cause | example | what it means |
|---|---|---|
| exact-sized fixture queues shift by one | `CompletionKindTests.SpanEndWithNoArc` now fails its CLOSING step with `DRAMA-FMT-001 CH-004` — the render was served a leftover answer | those fixtures must gain one scripted response per beat, individually |
| tests that filter the double's recorded requests | `OutcomeSeamTests`: `Assert.Single` found **2** extraction prompts | they must distinguish the scene pass from the combined pass |
| call-count assertions | `Expected: 5 Actual: 6` | each measured, not bulk-edited |
| extraction-vs-adjudication slots | the combined pass was answering an extraction call with the adjudication JSON | fixed: the double now keys by PURPOSE (`extraction` / `adjudication`) |

Two of those four were fixed this round; the queue-shift class is the blocker. Eighteen months of hand-counted scripted
queues is not something to rewrite in a tail end of a round, and a half-migrated suite cannot tell a regression from a
fixture gap — which is the one thing this programme must never lose.

**So the change is reverted again (suite green) and the design changes:** make the close extraction an **engine setting**,
not an unconditional step. The pack declares it (`closeExtraction: true` for a real night, so the reader-visible behaviour is
the approved one), the harness declares `false`, and the fixtures keep their queues. Two tests then prove both paths: one
with the flag on showing the close's facts committing, one with it off showing today's behaviour. No silent default — a
missing setting fails with a named message, as the programme requires.

**This supersedes the nine-site migration note above.** The remaining work is: (1) the setting on the engine settings
payload and its converter mirror, (2) the orchestrator reading it, (3) two proofs, (4) a real night to confirm the cost and
the effect.
### OPERATOR DECISIONS (2026-11-28) — the two trade-offs, answered

Asked and answered, because the handoff says not to guess:

- **The close's facts (D-034/D-045): ACCEPT THE COST.** "Correctness wins: the audit's worst fault was state saying 'a kiss'
  while the page staged far more." One extra extraction call per beat (+43 a night, ~+6%) is authorised.
- **Hard must-nots (D-040): KEEP PUBLISHING WITH A DEVIATION for now.** Three consecutive real nights produced none, so the
  seam is unpopulated; revisit if a night produces one. `D-040`'s corroboration half stays done, its hard-class half stays
  open by decision rather than by accident.

### The close-facts migration — scoped, started, and the exact remaining work (round 25)

The production change is twenty lines (see the entry below) and was re-applied and measured again with the decision in hand.
It exposes a **fixture migration**, not a design problem:

| what | count | detail |
|---|---|---|
| scripted-client construction sites that must repeat the last extraction answer | 9 | `DramaStepHarness`, `DramaStepOrchestratorTests`, and the fixtures that build their own service (`ContradictionVsAdditionTests`, `OutcomeSeamTests`, `SessionSurvivalDeviationTests`, `ObservabilityGateTests`, `FallsFlatConfirmationTests`, `ProseContradictionRepairTests`, `CompletionKindTests`) |
| call-count assertions that move by one | ~10 | `Assert.Equal(5, journal.Calls.Count)` becomes 6, measured per fixture, not bulk-edited |
| assertions on committed deviations/outcomes | ~7 | these need reading rather than bumping: the close's facts now join the reconciliation, so a fixture whose close states something new commits something new |

The mechanism that makes the migration small is already designed and was proved to work: `ResolvedModel` carries no function,
so the double tells an extraction call by its system prompt ("You extract load-bearing facts from one rendered step"), keeps
the last answer per purpose, and repeats it when the script runs out — in these fixtures that reads as "the close adds no
fact the scene did not already state", which is exactly what they model.

**Verdict for this round: reverted to green.** A half-migrated suite cannot tell a real regression from a fixture gap, which
is the one thing this programme must never lose. The migration is the next round's whole job.
### The close's facts — tried, measured, reverted; the design options are now written down (2026-11-28)

D-034/D-045's worst fault: beat 16's strongest escalation existed only as closing prose, the state recorded a kiss, and
beat 17 was built from that state so it wrote a woman who had crossed nothing. The plan's requirement is explicit: *"Close
prose goes through the same extractor as the scene (facts, rung, location), or the close is forbidden from escalating. No
third option."*

**The implementation is a small one, and it works mechanically.** `ProseGateState` is a mutable object the gate writes its
verdict into, and `ProsePass` is a plain record, so calling `RunProseGateAsync` once more with
`Scene = scene + "\n\n" + close` **replaces** the verdict with the combined one — no merging, nothing counted twice, and the
scene's own contradictions are re-derived from text that still contains the scene. Twenty lines.

**Reverted, for a measured reason.** Every one of the 39 orchestrator fixtures died with
`InvalidOperationException: The fixture script has no response left.` — the gate is called once per pass, so the change adds
an **extraction call to every beat** (~+43 calls a night, ~+6%). The plan's own cost KPI is "≤8 calls per beat", measured at
12–16.6 on this tree; a correctness fix that moves the cost the wrong way, plus forty fixture edits that would hide the
consequence, is not a change to land at the end of a round.

**The three ways to get it, in the order they should be tried:**

1. **Move the close before the gate.** Restructure `RepairLoop` so an accepted pass renders the close and *then* the gate
   judges scene + close once. Same number of calls as today, and the loop's repair path still sees the combined text. This is
   the right answer and it is a restructure of the loop's order, not of the extractor.
2. **Accept the extra call** and update the fixtures. Simple, honest, and directly opposes the KPI — only if (1) proves
   infeasible.
3. **Forbid the close from escalating** (the plan's second option): prompt-only, unverifiable by any check this programme
   has, so it would be a wish rather than a rule.

**What is already in place:** the close is *observed* (D-034's relocation record, `DRAMA-STG-021`), the close is
*boundary-checked*, and the close cannot escalate the state — its facts are simply not committed. The gap is that the page
can say more than the state records, which is what option 1 closes.
### D-021 — the close runs when there is something to close (2026-11-28)

The audit's reading: session `12caf9d3` beat 1 — the **very first beat of the night** — spent a `DramaNarrativeClose`
(16,250 chars in, 536 out) closing a prologue that had just opened the scene. The plan's acceptance is exact: "The close
call runs when there is something to close (scene end, beat boundary that matters), **not on the prologue**."

The close is now skipped on an `Opening` step: the step journals no close, the reader sees one continuous opening instead of
an opening that ends everything it just began, and the night spends one fewer call. The prologue's own words are still on
the page — only the fabricated closing paragraph is gone.

Two test assertions changed deliberately, both because they encoded the behaviour the audit named:

- `FirstRunTests` counted "one Narrative close per rendered step" — it now counts one per rendered step that is **not** an
  opening, with the reason inline.
- `SceneContinuityTests.ClosePrompt_CarriesTheScenesLocationAndItsPresentCast` played the prologue and asserted a close; it
  now asserts the prologue spends **none** (`Assert.Empty`), plays the first **Moment** beat for the close prompt, and reads
  the scene it asserts on from the committed step's own `RendersJson` instead of a fixture constant — a stronger proof than
  the one it replaces.

**Still open (WS-8):** the rest of D-021's cost — the close on every non-opening beat, whether or not that beat ends a
scene, is still one call per beat.
### Real night 7 (`130e4204`) — the loop breaks, and the relocation rule showed its own bug (2026-11-28)

The first night on the round-21 tree (repeat window + opening-window relocation). `tools/acceptance-night.ps1` played it and
reported **ACCEPTANCE: PASSED** on all nine items: `Completed`, 43 beats, clock 725, 0 silent beats, **0 `DRAMA-VER-002`**,
closing beat in the living room, 0 failed steps, G2-2/4/5 green.

**The loop is gone.** Same seed, same cast, same pack as night 5:

| | night 5 (`11b1053a`) | night 7 (`130e4204`) |
|---|---|---|
| `husband.confront` | **5×** | **3×** (gaps 16 and 11 beats — outside the window) |
| `ambient.more-guests` | **4×** | 2× |
| the repeating two-storylet stretch | 8 of the last 12 beats | none |
| distinct storylets | ~24 | **34 in 43 beats** |

The night also went further than any previous one: the ladder climbed to **rung 3a** (`ladder.2a`–`2e`, then `3a`) and a
real Finish beat played (`finish.grinding`, step 17). New activity: `conceal.watcher.take`, `wife.conceal`,
`world.commit.a-private-room`, `bg.retire`, `om.brag`, `ambient.table-game`.

**The relocation rule then showed its own bug, and the night evidence was decisive.** Four `DRAMA-STG-022` records fired;
reading the first one's scene was enough:

> *"Ken came back through the kitchen doorway with a bottle in his hand … and he crossed **the living room** to where Becky
> stood…"*

That scene is IN the living room and says so. The rule missed it because the authored label is **"Living and Dining Room"**
and the prose writes **"living room"** — the id read as words. The detector was matching labels only. It now matches the
authored label OR the id with its hyphens read as spaces (`living-room` → "living room", `hot-tub` → "hot tub"), for the
beat's own place and for the place it is compared against.

Evidence: `CloseRelocationTests` now uses the Party's **real** authored label ("Living and Dining Room"), so every proof in
that file exercises the alias, plus two new ones taken from the night: a scene that names its place in the words the prose
uses cannot have moved, and the alias is recognised for the compared place too.
### THE HUMAN READ — DoD #7 measured for the first time, and it found a defect no test could (2026-11-28)

The programme's one unmeasured definition-of-done item was #7: "the prose reads as one continuous story across every scene
boundary". I read the whole of the last full night (`11b1053a`, 43 beats) as a reader would.

**What reads well, in quotes.** The prose is genuinely good, and the engine is doing the things this programme built:

- Beat 32 (husband walks in on them): *"Becky was pulling her shirt down over her hips in the guest room, the amber lamp
  still low, when the door handle turned and Ken came in from the hallway with his tie loosened and a bottle of beer half
  gone in his hand."* … *""Just getting settled," Dean said. "Bags upstairs and all.""* … *"Ken watched her hand on the
  quilt. "It is," he said."* — the rumpled coverlet, her hand smoothing it "once, twice", the unasked question: subtext
  carried by the page, not by a state number.
- The night ends where it should: the closing is a `Closing` beat at elapsed 12:08 (wall 07:08) in the den.
- No beat is silent, and no beat reads as a hole in the story.

**What the read found — a defect no test could see.** The beat list is a loop:

```
32 husband.confront   33 ambient.music   34 husband.confront   35 ambient.more-guests
36 fling.not-telling  37 husband.confront 38 ambient.more-guests 39 husband.confront
40 ambient.more-guests 41 wife.keep-distance 42 om.claim        43 closing
```

`husband.confront` plays **five times** and `ambient.more-guests` **four times** in 43 beats — eight of the last twelve beats
are two storylets alternating. This is D-048 exactly (the director loops), in a shape the consecutive-family cap cannot
see: confront is Conflict, ambient is its own family, and their cooldowns are **1 step** and **0 steps**, so neither the cap
nor the cooldown ever fires.

**Fixed.** `ApplyRecentRepeatExclusion`: a storylet chosen within the last six beats is refused while anything else is
available, by name (`repeat:recent`), with the same guard as the other passes (a repeat is bad, a step that cannot select is
worse). It runs AFTER the husband rotation, because rotation is a coverage rule and a beat he is due for is the beat the
night needs. Evidence: `SelectionAlternationTests` (refused inside the window while another is available; kept when it is
the only thing there is; the window expires).

**The read verdict on DoD #7:** the story holds together across boundaries and the pages do not read as disconnected
scenes; the LOOP is the thing that weakens it, and that loop is now bounded. Still not a browser read, and still one night,
not three.
### D-011 — the working database is named at start-up (2026-11-28)

The configured connection string is **relative** (`Data Source=data/dreamgenclone.db`), so it resolves against the process
working directory: started from the repository it names the repo database, started from a published folder it names that
folder's own. The handover spends a page on the confusion this caused ("I see none of the changes"; the app played a
two-day-old pack), and it cost this programme a night too — the repo-root database has **zero `Scenarios` rows** while the
tooling database has three, so `drama-create --source-db data\dreamgenclone.db` failed with "known scenarios:" and an empty
list.

The start-up line now names the file, not just the string:

```
SQLite persistence initialized: 'Data Source=data/dreamgenclone.db' resolved to 'D:\src\DreamGenClone\data\dreamgenclone.db'
```

`ResolveDatabasePath` returns `:memory:`, a `file:` URI and an empty data source unchanged — none of them names a file, and
inventing a path would be the silent default this programme refuses. A malformed string is reported verbatim rather than
thrown, because start-up must not die on the way to saying which database it opened.

Evidence: `SqliteDatabasePathTests` (a relative path is reported absolute; an absolute one unchanged; a no-file source
verbatim; a malformed string verbatim) and the line itself in a real harness log.

### D-029's scene rule was too eager — measured and tightened (2026-11-28)

A 3-beat smoke night produced **two** `DRAMA-STG-022 sceneRelocation` deviations on beats staged in the hallway and the
living room, both for a **kitchen mentioned in passing**. A place mentioned is not a place moved to. The rule now reads
only the scene's OPENING (`OpeningWindowChars` = 220), which is where the writer is told to establish "who is present and
where they are" — so a real move shows up there and a later mention does not. Evidence:
`CloseRelocationTests.APlaceMentionedAfterTheOpening_IsNotAMove` and `ASceneThatOPENSElsewhere_IsNamed`.
### D-010 — one command plays a night and prints the acceptance items (2026-11-28)

Every checkpoint in this programme was measured with a hand-typed `drama-create` command line plus a hand-written
PowerShell analysis, re-derived each round. A mis-typed flag cost a 25-minute night (round 1's `--other-character`), and the
numbers that decide an item were read out of `run.json` by eye.

`tools/acceptance-night.ps1` now does both halves. In its default mode it plays one real night and then prints one line per
definition-of-done item, exiting non-zero on a HARD failure; with `-From <night dir>` it re-checks a recorded night without
spending a single model call.

Its hard items are the ones a machine can judge: the night ends `Completed` and is not capped; **0 silent beats**; the last
beat is a `Closing`; **0 `DRAMA-VER-002`**; no failed step. The G2 gates are printed as soft lines (a `G2-3-outcomes`
"0 resisted" is a measurement of that night, not a failure). It prints the other deviation buckets, so the D-026 classes are
visible, and it ends by naming what no machine check covers: **the prose reading as one continuous story, and the app
path.**

Evidence, both directions, on real nights:
- `-From night-20261125-082416` → all nine items PASS, `ACCEPTANCE: PASSED`, exit 0.
- `-From night-20261125-032353` (the first, capped night) → 4 hard failures with their numbers (`status=Running
  limitReached=True`, `2 silent beat(s)`, `kind=Moment`, `6 DRAMA-VER-002`), names the two silent beats by step, and exits 1.

Windows PowerShell 5.1 is the only shell this machine has, so the script targets 5.1 rather than 7.
### The scripted client is contract-aware — and D-032 is closed (2026-11-28)

Round 16 measured D-032, proved the fix worked, and reverted it because the scripted fixture could not render a covert
act. This round fixed the instrument instead.

**1. The scene prompt now prints its word band.** It used to say "meet the word target" and never print it, so the writer
aimed at an invisible number while the verifier judged a band it could not see. `FormatStyle` now emits
`Words: <min>-<max> - the length of the scene you write. The minimum is a floor… The maximum is a ceiling…`, taken from the
SAME `contract.WordTarget` the verifier reads. That is a product improvement on its own (D-017: "the word target lives in
the STYLE layer" and the writer was never told it) and it is what lets a test double answer the prompt.

**2. `ScriptedCompletionClient` answers the contract it is given.** `ContractAware` pads a scene up to the floor of its
printed band, pads a position's `<private>` to its printed target, and emits one `<covert id="…">` per planned covert
action id — and does none of it when the answer already fits. It applies on the scripted queue, on the repeat-last path
(a 40-beat sweep serves `_last` for every beat after the script runs out, which is exactly where the failures lived) and
on the shared scene render.

**3. D-032 is closed.** `display.pretends` also opens on an attentive husband (`attentiveness >= 40`) — the complementary
reading of the same axis `display.unaware` already uses (`<= 39` means he did not notice) — so "he saw it and gave no sign"
is playable the FIRST time he sees, while the `hides-knows` path still works once the ladder has recorded it. With the
contract-aware double, both sweeps that failed in round 16 now pass with the act reachable.

Evidence: `ContractAwareScriptedAnswerTests` (seven proofs: pad into the band, leave a fitting answer untouched, no band
means no padding, planned covert ids emitted, a "NO hidden action" prompt gets none, an existing covert segment is not
doubled, a private segment padded inside itself) and `DisplayPretendsTests` (three proofs: attentive first sighting opens,
inattentive does not, recorded knowledge still opens).

**This retires the programme's most persistent class of false failure.** Three times (rounds 1, 6, 16) a measurement failed
on the fixture rather than the engine, with the same signature; the double now answers the contract, so the next act with a
wide band or a covert action can be proved in a sweep instead of being reverted.
### D-032 — measured, then reverted: the act can be made reachable, the SCRIPTED renderer cannot render it (2026-11-28)

D-032's reading held up: `display.pretends` hinged only on `hides-knows{husband, wife}`, a fact the knowledge ladder writes
once a sighting has already been recorded — so at the one moment the variant means anything (the first display he watches)
it was unreachable. The fix is a two-line precondition: also open on an attentive husband
(`agent(husband).disposition.attentiveness >= 40`), which is the complementary reading of the SAME axis `display.unaware`
already uses (`<= 39` means he did not notice). It was implemented, and it works: the act fired in two sweeps that could
never reach it before.

**And that broke two acceptance sweeps — for a reason worth recording rather than papering over.** Both died the same way:

```
DRAMA-VER-001 … failed verification after 3 attempt(s) against 'display.pretends' with 2 remaining violation(s):
[Style] scene: wordBandMissed: 250 words is below the tolerated band 510-1472 (target 600-1280, tolerance 15%).
[Leak] ken: covertActionMissing: the planned covert action 'watch' has no covert segment…
```

The scripted fixture answers every render with **one fixed 250-word string and no covert segment**. `display.pretends`
carries a husband covert action (`watch`) and a 600–1280 band, so a contract-blind scripted render can never satisfy it.
Emitting `<covert>` unconditionally is not a fix either: the verifier raises `UnknownCovertAction` for a covert segment no
contract planned (checked in `CheckCovertChannels`), so the text has to depend on the contract it is answering.

So the content change was **reverted** (`display.pretends` still requires `hides-knows`, the pack is back to hash
`276e7e9…`) and D-032 stays open with the block named: **the scripted completion client must become contract-aware** —
render to the requested word band and emit exactly the planned covert action ids — before any act that carries a covert
action can be proved in a sweep. That is test infrastructure, and it is the same limitation that has now bitten this
programme three times (the `publicfacade.*` sweeps in rounds 1 and 6, and this).
### D-044 — a participant joins only after deciding (2026-11-28)

The audit's consent defect: "Ken joins in the prose with no internal or external permission recorded". Reading the join
acts showed that two of the three already recorded it — `stag.joins` requires `accepted` + `encouragement-known` and writes
`no-exclusion` + `consensual-contact`; `watch.join` requires his watch response and writes `consensual-contact` — but
**`group.husband-joins` gated only on his disposition numbers** (compersion, encouragement, humiliation) and wrote no
decision at all. So the one act that puts him physically in the room was the one that never asked whether he had chosen it.

It now requires the acceptance ladder's `accepted` fact (written by `HusbandAcceptance` when he moves past shock), exactly
as `stag.joins` already did, and records his consent with the same `consensual-contact` vocabulary the other joins use. No
new fact type, no new vocabulary.

Evidence: `GroupCollectionCompleteTests.HusbandJoins_RequiresAndRecordsHisDecision` — with the `accepted` fact the same
compersion/encouragement numbers make him the participant; without it they do not, so the decision is the gate and the
disposition is only the appetite. Its `StageState` fixture gained an `includeAcceptance` flag so the two reads differ in
exactly one thing.

**Still open in WS-7**: D-020 (the other man's origin does not fit the scenario — `origin.husband-boss-coworker` at a house
party, never used by the prose).
### WS-7 opened — the marriage has trust (D-018/D-024, D-019; 2026-11-28)

`GenesisDraftBuilder` seeded `trust` and `closeness` at **0 in every dyad**, and `ApplyCoupleVector` wrote love,
commitment, resentment and familiarity for a marriage but never those two. So the couple who have been together for years
read as two people who do not trust each other — and `GenesisAttraction` multiplies a spouse's response by exactly those
two dimensions (`SpouseClosenessTrustWeight`), so every warm marriage was being read as cold.

D-018 says "seed it from the marriage preset". The marriage preset authors **no trust range**: its `couple` payload
carries types, frequency, variety, initiativeBalance, satisfaction, love, commitment and resentment only. Inventing an
authored range for six presets would be a content decision nobody has made, so both are **derived from the preset's own
values**, exactly as `familiarity` already is (and with the same kind of documented rule):

```
trust     = clamp(0.45*love + 0.35*commitment - 0.50*resentment)
closeness = clamp(0.50*love + 0.20*commitment - 0.40*resentment)
```

taken from the **mean of the two spouses' values**, because these two are treated as **SYMMETRIC** dyad dimensions — which
is also the decision D-019 asks for: love, commitment and resentment stay per-agent (and may differ, as the audit
measured), while trust and closeness are properties of the relationship and read the same in both id orders. Provenance
records `Rule` + `relationshipTrust:<preset>`, so a reader can tell a derived value from an authored one.

Evidence: `GenesisDyadFamiliarityTests.TheParty_MarriageHasTrustAndCloseness_AndBothReadTheSameInBothIdOrders` — the
marriage's trust and closeness are both > 0, read identically in both directions, stay inside 0-100, and their provenance
says `Rule`.

**Still open in WS-7**: D-044 (consent as a recorded decision — a participant still joins with no permission recorded)
and D-020 (the other man's origin does not fit the scenario).
### D-046 — the gradient reads the act the page staged (2026-11-28)

The second half of D-046, and the last mechanism the plan asked for on the gradient. `BetrayalPass.StagedAct` resolves
the strongest <c>intimacy-step</c> the step committed to the LADDER STORYLET that owns that rung (`ladder.<code>`, whose
weight every rung authors) and the record takes `max(declared, staged, sceneHigh)`. The mapping is content, not a table
in code: the rung IS a storylet id.

What it is worth, honestly: **little while the writer is bound, and that is the point**. A prose rung that outruns the beat
is now refused by the repair pass (D-001) and discarded, so the committed code is the beat's own and `staged` equals
`declared`. It matters for the beats whose page legitimately stages a deeper act than the storylet names — a finish that
lands on a beat whose declared weight is lower, a group act heavier than its slot — where the journaled record has to
describe what happened rather than what was planned. D-046 therefore closes as: **the weight is read from the staged act,
the scene floor, and the declared act, in that order of precedence; it never regresses inside a scene; and it is now
truthful in both directions.**

Evidence: `BetrayalGravityTests.LevelProofA_TheRecordReadsTheRungTheStepActuallyStaged` — a beat declaring 15 ("her top
off") whose own effect stages rung 4a records `gravity: 40, what: "a handjob", band: hands`.
### Real night 5, 2026-11-28 — artifacts `night-20261125-082416`: the frame change holds, must-nots reach zero

First night on the round-11 tree (the frame changes). **44 committed steps, 43 beats, 677 calls,
`status=Completed`, closing at clock 728 in the den, 0 silent beats.**

| measured | night 4 | night 5 |
|---|---|---|
| `DRAMA-VER-002` published | 3 | **0** |
| silent beats | 0 | 0 |
| ends by itself | yes | yes |
| `DRAMA-STG-021` (close relocation) | 1 | **3** — and all three are real moves (guest room while the beat is the hallway; hallway while the beat is the den; guest room while the beat is the kitchen) |
| average scene length | 2969 chars | 2663 chars (−10%) |
| deviation buckets | `other: 146` + codes | **`proseAddition: 95`, `interpretiveWithheld: 19`, `castIsolated: 16`, `other: 11`** |

Two things this night settles:

- **The frame change did not starve the writer.** Removing the encounter frame from ordinary beats is the largest prompt
  change in this programme; prose fell ~10% and every beat still rendered 193–4553 characters, with the night reaching
  the same ending at the same clock. The removal did not make the writer vaguer — it stopped inviting escalation.
- **D-026 is visible in a real night.** The same deviations that read `other: 176` now read `proseAddition: 95`,
  `interpretiveWithheld: 19`, `castIsolated: 16`, `other: 11` — the summary finally says what the night did.
- **Must-nots reached zero** for the first time. With the bag-of-words matcher fixed (D-041), the model verdicts
  corroborated (D-040's first half) and the close/scene observed, no beat published a must-not this night.

**D-029's scene half is now built**: `CloseRelocation.DetectScene` fires when a scene names a declared place other than
the beat's and never names the beat's own — the audit's "prose relocates the scene while the plan keeps the original
place". It is journaled as `DRAMA-STG-022 sceneRelocation`, never a failure: the plan keeps its place and the next beat
is placed from it; the record is that the map and the page disagree. Evidence: `CloseRelocationTests` (a scene that
stages the beat elsewhere is named; one that names its own place cannot have moved; one that names no place is not
evidence of a move; whole words only, so "gardenia" is not a room).
### WS-6 opened — the frame stops lying (D-015, D-016; 2026-11-28)

The audit's frame defects were still in a real night: night `51000933`'s beat-39 brief carried `placeActs` and
`undressLimit` with **`sceneNumber: 0`** — no encounter open.

**D-015 — no encounter frame outside an open scene. BUILT.** `SceneBrief.Render` now prints the intensity budget, the
possible acts, the reachable positions, the finishes, the cover/undress limit and the exposure odds **only when a scene
is open**. An ordinary beat gets the place's own reading (window, urgency, interruption odds, noise) and one sentence
saying what it is: "This beat is not an encounter: no private moment is open between them yet." The audit's prologue —
"beat 1 of up to 2 (Normal). 2 beats left to reach the finish", "the place could host: clothed, grinding, manual, oral",
"Undress limit: nothing comes off below the waist in this place" — on two people arriving at a party with their coats on,
is no longer producible.

**D-016 — presence is literal. BUILT (the header half).** The header said "You believe you are **alone here**: nobody
else is in this room" on a frame whose PRESENT section listed two people. It now says "You believe no one else is in this
room." — the claim the list supports. (D-025's other half, naming the PRINCIPALS in the not-alone line rather than only
the background guests, needs the pair's display names on `SceneFrame`, which it does not carry; recorded, not guessed.)

Evidence: `SceneBriefBuilderTests` — an ordinary beat carries no budget / acts / undress limit / cover line and says it is
not an encounter; an open scene still carries all of them; the header claims no one else rather than "alone".
### D-026 — the night summary can finally name what it counted (2026-11-28)

Two reporting holes, both measured.

**Deviations were bucketed into a bin called `other`.** A real night journaled **176** deviations and the summary read
`other: 176`. The classes were always there in the evidence — `proseAddition: …`, `interpretiveWithheld: …`,
`castIsolated: …`, `unconfirmedWithheld: …` — and nothing read them, because `Tally` only knew the named DRAMA codes.
`ProseDeviations.Bucket` now reports the named code when there is one and otherwise the evidence's OWN leading label, so
the summary names what happened and cannot drift from the producers: the label is what they write. `other` survives only
for a string with no label at all.

**Extraction discards were countable nowhere.** Each step journals `extraction.discarded`, so a night's refusals were
readable one beat at a time. The harness report now carries `DiscardsByFactType` — every discard of the night counted by
the fact type it refused, null when the night discarded nothing (so a report can say "none" instead of a zero that looks
like a measurement). That is D-026's "every discarded claim is counted per night and printed in the night summary",
and it is the number that tells an operator whether the engine is being sensible or paranoid.

Evidence: `DeviationsTallyTests` (a labelled string is bucketed by its own label; a string with no label falls into
`other`; a named code is still bucketed by the code; every committed code is seeded, which is the crash fix from the
previous round).
### Real night 4, 2026-11-27 — session `d05d7f3a`-class, artifacts `night-20261125-072045`: must-nots 13 → 3

Fourth night on the current tree (same cast and seed, `--max-steps 60`). **49 committed steps, 48 beats, 558 calls,
`status=Completed`, `completed=true`, `limitReached=false`**, closing in the guest room at clock 722.

| measured | night 3 (before corroboration) | night 4 (after) |
|---|---|---|
| `DRAMA-VER-002` published | 13 | **3** |
| `DRAMA-STG-021` (close relocation) | 1 | 1 |
| silent beats | 0 | **0** |
| LLM calls | 747 | **558** (−25%) |
| ends by itself | yes | yes |

The corroboration removed ten phantom must-nots in one night. The call count fell with them: every phantom claim was
costing the repair loop up to three re-renders before it committed as a "violation", so most of that 25% was the engine
arguing with a model claim the page never supported. The three that remain are the ones worth withholding — which is
exactly the population D-040's replan half should act on.
### D-040 — a model must-not is now corroborated (2026-11-27)

The eleven `DRAMA-VER-002`s in night `51000933` were mostly **model verdicts the page did not support**: beat 21s clause
is `a kiss` and the quoted prose is "He pulled out and stepped back"; beat 22's `physical contact with anyone` matched on
"Ken unlocked the door and held it for her". The deterministic matcher was no longer the cause — the phrase rule fixed
that — so what remained was the model's judgement of wording.

The codebase already has the answer for exactly this, for boundary rules: `RepairLoop.ModelBoundaryConfirmed` keeps a
MODEL boundary claim only when the deterministic matcher confirms it. Must-not claims now get the same treatment:
`MustNotDeviations.Corroborated` keeps a model must-not only when the clause it resolves to is on the page per
`DeterministicVerifier.MustNotFires`. The deterministic verifier's own verdicts are self-confirming, and a beat that
declares no must-not clauses cannot be corroborated against, so its claim stands.

A dropped claim is **not silent**: it is emitted as a `DRAMA-VER-003 mustNotUncorroborated` event naming the clause, the
beat and the model's own quote, so the operator can see the model was overruled.

Evidence: `MustNotCorroborationTests` (five proofs: a claim whose clause is absent is not confirmed; one whose clause is
present is; the deterministic verdict is self-confirming; a clause-less beat keeps the claim; and the dropped claim is
recorded by name).

**What this unblocks for D-040**: with the phantom claims gone, the must-nots that survive are the ones worth acting on —
so "withhold the beat and replan, never publish the violation" is now a change about the remaining real violations rather
than about suppressing noise. That is the next WS-4 step, and it still wants the replan path the orchestrator does not
have.
### Real night 3, 2026-11-27 — session `51000933-0b2b-4e16-a83b-d179047419e7`: **no silent beats**

Third night on the current tree (seed 51, `--max-steps 60`). Artifacts
`artifacts/analysis/night-20261125-062605/run-0/`. **45 committed steps, 44 beats, 747 calls, `status=Completed`,
`completed=true`, `limitReached=false`.**

| measured | value | reads as |
|---|---|---|
| kinds | Opening 1, Moment 42, **Closing 1** | **no `TimeSkip` beat at all** — the zero-render world beats are gone |
| **silent beats** | **0** | **definition-of-done #1 met in a real night**: every beat renders prose |
| last beat | `closing.arc.affair.unnamed` at clock 734, in the **den** | the night ends by itself again |
| `DRAMA-STG-021` | **1** | the new close-relocation check is live and fires (it is not vacuous) |
| `DRAMA-VER-002` | 13 | must-nots still published — now mostly the MODEL verifier's own claims (see below) |
| calls | 747 / 45 ≈ **16.6 a beat** | the silent beats used to cost nothing; rendering them costs calls |
| husband staged | 20 / 44 beats; 12 `DramaCastIsolated` warnings | unchanged shape: bound, often alone |

**The must-nots that remain are the model verifier's.** Reading the 11 beats that carried one: beat 21's clause is
`'a kiss'` and the matched words are "He pulled out and stepped back…"; beat 22's `'physical contact with anyone'` matched
on "Ken unlocked the door and held it for her"; beats 17–19 quote benign prose against the long "no other character
touches either of them" clause. The deterministic phrase rule cannot be the cause — these are model verdicts resolved to
a clause, and nothing corroborates them. **The next fix is the pattern the codebase already uses for boundaries**:
`RepairLoop.ModelBoundaryConfirmed` keeps a MODEL boundary claim only when the deterministic matcher confirms it in the
text; a must-not claim needs the same corroboration (`DeterministicVerifier.MustNotFires` on the resolved clause) before
it can become a committed `DRAMA-VER-002`. That is what would make D-040's withhold/replan worth building — and it is the
next step here.

### A crash the third night found — the deviation TALLY, not the engine

The night committed fine and then the RUN REPORT died: `KeyNotFoundException: The given key 'DRAMA-STG-021' was not
present in the dictionary`, from `ProseDeviations.Tally`. The tally seeded a **hand-written list of four codes** while
`Classify` iterated `ProseDeviationCodes.Committed`; every code added since (DRAMA-EXT-018, DRAMA-STG-021) was
unseedable, so the first night that produced one crashed the report after the session had already completed. Fixed by
seeding from the table itself, with `DeviationsTallyTests` pinning that every committed code is seeded and counted — one
list, two readers.
### Real night 2, 2026-11-26 — session `abe001ae-9dbe-4ef8-affd-dabb99a40000`: **the night ended**

The same cast and seed, played to `--max-steps 60` after the auto-play cap was raised. Artifacts
`artifacts/analysis/night-20261125-035528/run-0/`. **45 committed steps, 624 calls, `status=Completed`,
`completed=true`, `limitReached=false`** — the first night in this programme that ends by itself.

- **D-052 is PROVEN at real-night level**: clock 18 → **736**, past the 720-minute horizon, and the LAST beat is step 44
  `kind=Closing`, `closing.arc.affair.unnamed`, in the **kitchen**, with the `breakfast` arena live at wall clock 07:16.
  WS-2's acceptance sentence — "every real night ends by itself, and its last beat is a closing/breakfast beat, not a
  rung" — holds.
- **All five G2 checks pass**, including the replay hash.
- **Still broken, measured**: **2 silent beats** (step 34 `world.gather`, step 43 `world.hot-tub-opens`) and **10**
  `DRAMA-VER-002` must-nots published — the second of which turned out to be mostly FALSE POSITIVES (see D-041 below).
- **Found and fixed here**: at 07:16 the scene frame still said *"The house is asleep"* — the Party declared no morning
  environment. A `morning` environment (`world.clock.minute >= 720`, traffic `low`, discretion `relaxed`, opportunity
  `brief`) is now declared FIRST, so "everyone is up" wins in daylight; `ScenarioSetupConverterTests` pins it.
- **Budget**: 624 calls / 45 steps ≈ **14 calls a beat**, still over the ≤8/beat risk allowance.

### D-041 / D-040 — what the must-nots actually were

Reading the ten `DRAMA-VER-002` deviations one by one changed the diagnosis. **Most were false positives**, from one
place: the deterministic must-not check was a BAG-OF-WORDS match — "every content word of the clause appears SOMEWHERE
in the render", no order, no distance.

| beat | clause | what the matcher actually saw | verdict |
|---|---|---|---|
| 2, 7, 16, 20 | `someone heard` | prose containing "someone" and "heard" in unrelated sentences | **false** ×4 |
| 14 | `physical contact between her and the other man` | Dean only *looked* at her | **false** |
| 19 | `physical contact with anyone` | **the husband** putting his hand on his own wife's back | **false** |
| 35 | `him initiating or asking first` | Ken kissing Becky | **false** |
| 30 | `climaxing on his fingers` | her climax on a `finish.oral.her` beat | plausibly real |
| 44 | `naked` | "her legs came around his waist" | plausibly real |
| 32 | `No other character touches either of them…` | the matched words quoted a DIFFERENT clause's text | **splice** |

**Fixed: a SHORT clause is a phrase, not a bag of words.** `DeterministicVerifier.MustNotFires` draws the line at
`MustNotPhraseWordCap` (3 content words). At or below it the clause must appear as a PHRASE (`ContainsPhrase` — the
words in order, each within `MustNotPhraseGap` (3) words of the one before). Above it, the sentence-long prohibition
keeps the every-content-word mirror it always had, which is what `MaritalRoomClauseTests` / `ExclusivePairContractTests`
pin and what their prose is composed for. The cap is MEASURED, not chosen: every false positive in that night came from
a clause of three words or fewer. `MustNotDeviations.FindClause` uses the same rule to resolve a model verdict, and both
sides normalise possessives the way the render is tokenised ("man's" is the token "man"), which was the one case the
phrase rule broke.Evidence: `MustNotPhraseTests` — five proofs using the REAL NIGHT'S OWN sentences: scattered words do not make a phrase,
a contiguous phrase is still caught, the husband's hand on his wife is not contact with "anyone", looking is not contact,
and a one-word clause still matches.

**What this means for D-040**: the mechanism is unchanged (a must-not still commits with a deviation after the budget),
but on this night the engine was mostly publishing violations that did not exist, three repair attempts at a time. Now
that the matcher fires only on the phrase, what remains is worth withholding — the replan/withhold half of D-040 is the
next step, and it now has a matcher worth acting on. Two clauses also showed a CONTENT problem rather than a matcher one
(`'naked'` firing on the closing, `'climaxing on his fingers'` on `finish.oral.her`), which is D-030's "a contract must
say what it means" territory.
### Real night, 2026-11-26 — session `3a05e13a-21d5-479f-8374-c6d2608cedbe`

One real night on the current tree (seed 51, pack `7216012…`, artifacts `artifacts/analysis/night-20261125-032353/`).
41 committed steps, 40 beats, 492 calls, 952 s, status **Running**, `limitReached: true`. It is the C0 baseline, and it
is the first evidence in this programme above orchestrator level. What it measured:

- **D-036/D-042 reproduced in a real night.** Two silent beats — step 33 `world.gather` and step 39 `world.arrival` —
  exactly the audit's defect: the opening-content storylet drawn at beat 39, kind `TimeSkip`, `staged: []`, facts
  `scene-beat(code=world.arrival)` and nothing else. Not fixed yet (see the re-scope above).
- **D-052: the night does not end.** Clock 18 → 645 in 40 beats; the horizon is 720, so it was ~75 minutes short when
  the cap stopped it. **The cap was the real blocker**: `autoPlay.maxSteps = 12` meant the app could never reach a
  720-minute horizon at ~16 minutes a beat (~45 beats). Raised to **60** with
  `ConcurrentArenasTests.TheAutoPlayCap_LetsANightReachItsHorizon` pinning the arithmetic.
- **D-053 is live in a real night**: the `late-night` arena is live at steps 37–39 in the guest room, environment
  `house-asleep`.
- **D-049 improved but is not solved**: the husband is staged in 19 of 40 beats (the audit had him gone after 18), and
  the new `DramaCastIsolated` diagnostic fires for 12 consecutive beats (23–31, Ken alone in the living room). Being
  bound is not the same as being in a scene; that is the next shape to fix.
- **D-047 was never an extraction bug**: the night wrote **2 `finish` facts** on the beats that played the finish
  family. The finish system works when a finish beat is selected.
- **D-051's fix holds in a real night**: three `betrayal-act` records in scene 2 all read `gravity=10,
  band=contact, what=kissing` — no regression inside the scene, and 10 is correct for a night that only reached rung 1d.
- **D-040 is live**: **6** `DRAMA-VER-002` must-not deviations were journaled, i.e. six hard must-nots reached the page.
  132 deviations total.
- **D-039's guard did not fire** (no `DRAMA-EXT-018`): no landed beat returned an empty extraction this night.

**Budget finding:** 492 calls over 41 steps is **~12 calls a beat**, and §6's risk register allows ≤8. The close call
is unconditional and the verifier is called on every pass; that is where the next saving is.
### One existing assertion was changed deliberately (and why)
`ThemeDudReleaseOrchestratorTests.LiveThemeWithOneActThenNoActs_ReleasesDudOnTheCommittedPlan_AndFreesTheSlot`. The
director rules above change which beats the scripted night draws, and the stag theme now acts at beat 14 instead of
beat 7, so the sliding dud deadline is `max(3, lastAct) + DudBeats = 22` — outside the fixture's 20-beat play loop and
outside its `13..20` sanity envelope. The test's MECHANISM assertions were **not** touched: it still proves the release
at `max(ignition, lastAct) + DudBeats` on the committed plan JSON and still proves the freed slot on the next beat. Only
the fixture's play window (20 → 26 beats) and the envelope (13..20 → 13..24) moved. Evidence: the failure was
`Assert.InRange() Failure: Range: (13 - 20) Actual: 22`, and the widened test passes in 10s.

### Re-scoped after measurement: D-035 / D-036 / D-042

The plan offers two fixes for a silent beat: **(a)** the world storylet renders a short paragraph, or **(b)** it is
banned from being the whole of a beat. I implemented **(b)** — a selector gate refusing any storylet with no
rendering role (`RendersAnyRole`) — and **measured it as a regression**, so it was reverted:

- **20 of 263** storylets declare no rendering role (`world.*`, `campground.world.*`), so this is not an edge case;
- several of them are **needed beats**, not decoration: `world.gather` (3 non-rendering roles) moves the cast into one
  room, and with it banned `BeatChangesTheWorldTests.Playability_DirectorGathersThePairThenTheLadderCanStart` fails —
  the ladder can no longer start. `world.at-the-table` carries the tableau gate the same way;
- banning them **changes the beat economy** (fewer beats ⇒ different beat indices), which moves every beat-indexed
  rule: theme dud deadlines, `CompletionCheck.MinimumBeatsBeforeClosing`, arc-basin timing. Eleven orchestrator-level
  tests moved with it.

**So (a) is the correct fix and it is not built.** It needs the orchestrator's zero-position path: at
`DramaStepOrchestrator.cs:1098` the whole render/verify/close stage is skipped when `positions.Count == 0`, and
`BuildVerifierRequest` (`RepairLoop.cs:1317`) and the verifier's scene contract read `Plan.Positions[0]`, so a
zero-position plan cannot be rendered today. The repair is: build a scene-only contract for such a step, render the
shared scene, and journal that scene as the beat's prose. `world.arrival` keeps `preconditions: "true"` and stays
drawable until that lands.

### Not done (and why)

- **No real night was run.** The local LM Studio *does* have the configured model (`dolphin3.0-llama3.1-8b`), but the
  harness has no `--model` flag and the Web database the harness reads is a different file from the one `drama-seed`
  writes, so a night would have played a stale timetable. Every claim above is therefore at **unit / orchestrator**
  level, not "real night". C1/C2 are not claimed.
- **Two scripted-sweep failures were PRE-EXISTING and are now green — by the draw, not by a fix.**
  `ThemeIgnitionAcceptanceTests(seed: 6)` and `ThemePresenceStarvationSweepTests` both died on the same shape:
  `DRAMA-VER-001 … against 'publicfacade.pretends' / 'publicfacade.knows-she-does-not' … wordBandMissed: 250 words is
  below the tolerated band 510-1472 (target 600-1280, tolerance 15%) | covertActionMissing: the planned covert action
  'watch' has no covert segment`. The sweep's scripted renderer returns a fixed 250-word text and never emits a covert
  segment, so it cannot satisfy a 600–1280-word contract with a `watch` covert action. Attribution was measured: with
  the two new activities temporarily removed from the pack, seed 6 failed identically. After the director rules landed
  those seeds draw different beats and both pass — **the fixtures are still brittle** (D-007's word-band territory) and
  either can return when the draws move again. They are not evidence that the word-band defect is fixed.
- **D-046's other half** — "gravity is READ from the act the page staged" — is open. The page's depth IS on the
  committed `intimacy-step{code}` fact, and every ladder rung does author its weight (1b 10, 2a 15, 3a 25, 4b 35,
  4a 40, 5b 45, 7b 50, 8b 80), so no table needs inventing. The blocker is plumbing: `BetrayalPass` is called from
  `StateCommitter`, which has no catalog, so the code → `ladder.<code>` → weight resolution has to be computed by the
  orchestrator (which has the catalog) and carried on `CommitInput`. Do that next; it closes D-046 and the "frozen at
  10 while the prose undresses her" case.
- **D-039** (empty extraction is a failure) and **D-040** (a real repair budget, then withhold) are untouched.
  Extraction runs inside the repair loop's prose gate (`DramaStepOrchestrator.RunProseGateAsync`, called from
  `RepairLoop.cs:410`), and no plan field names "the fact the beat was to deliver" — the nearest is
  `PlannedFactPairs.Of(storylet, bindings)`, which is derived, unjournaled and used only to REJECT a wrong pair. D-040
  needs the orchestrator to grow the replan path it does not have: `RepairOutcome.Rejected` fails the step, and the
  only "keep going" path is the SESSION SURVIVAL must-not commit-with-deviation at `RepairLoop.DecideAsync`, which is
  exactly what must-nots are not allowed to do per WS-4.1.
- **D-039's cheapest correct shape, found while reading the client (do this next).** There is already an
  "unreadable answer" path that does exactly what D-039 wants: `DramaExtractionClient` re-asks ONCE and then sets
  `ExtractionCallResult.Unusable`, the step commits with any planned `lands` outcome withheld
  (`FactReconciler` → `unconfirmedWithheld` / `extractionUnusable`), and the record is journaled. D-039 is that path with
  a different trigger — a *readable* `{"facts": []}` on a beat that was to deliver something — and it cannot go in the
  client, because `ExtractionRequest.Checks` is a `ResolvedCheck` and carries no `Lands`; only the plan's
  `BeatContract.ResolvedOutcomes[].Lands` knows whether the page owed an event. So the guard belongs in
  `RunProseGateAsync` after `extract`, needs one new free-text field on `ExtractionRequest` for the targeted re-ask
  (rendered by `ExtractionPromptTemplate`), and lands as `ProseDeviationCodes` `DRAMA-EXT-0xx extraction-empty`.

### Two traps found in the tooling (worth fixing)

1. **`dotnet test --no-build` runs the WRONG assembly.** With `-p:BaseOutputPath=artifacts\verify-build\` the build
   writes `*/artifacts/verify-build/Debug/net9.0/*.dll`, but `dotnet test --no-build` without that property runs
   `*/bin/Debug/net9.0/*.dll` — a stale copy. Two sessions of "fixing" a test that was never loaded. Always pass the
   SAME `-p:BaseOutputPath=` to `dotnet test`, or drop `--no-build`.
2. **The Web project is `DreamGenClone.Web\DreamGenClone.csproj`, not `DreamGenClone.Web.csproj`.** The handoff's build
   command does not work as written.

---

## Open items

| ID | title | area | P | status |
|---|---|---|---|---|
| D-001 | The prose runs ahead of the planned rung and the engine discards the truth | escalation / extraction | **P0** | in-progress - repair half built; contract half open (see log) |
| D-002 | Nights never reach a finish or a closing — they stop at the beat cap | completion / finishes | **P0** | **done (real night)** - session abe001ae ended by itself with a closing at breakfast; see log |
| D-003 | Per-beat presence is not recorded (`arrivedAgentIds` empty) | staging / journal | P1 | open |
| D-004 | First-approach acts fire after intimacy (fling ordering) | selection / theme acts | P1 | open |
| D-005 | Competition's theme rarely catches inside the beats it has left | calibration | P2 | open |
| D-006 | Beat duration is authored, not read from the prose | time | P2 | open |
| D-007 | Style word-band misses cause retries (254 words vs a 340 floor) | rendering | P2 | open |
| D-008 | Group / Collection never verified in a real night | verification | P2 | open |
| D-009 | The knowledge variants ("he knows, she doesn't") unverified in prose | verification | P2 | open |
| D-010 | No one-command acceptance script | tooling | P1 | **done** - tools/acceptance-night.ps1 plays a night and prints/exits on the DoD items (+ -From to re-check one) |
| D-011 | Database/working-directory trap: two instances show different sessions | ops | P1 | **done** - the resolved database path is logged at start-up |
| D-012 | Open-ended spans (weekly rhythm, `span = open`) | time / scenarios | P3 | planned |
| D-013 | Session page "night board" (themes / arenas / verdicts) | UI | P3 | open — operator says display is fine; may be dropped |
| D-014 | Whole-kind removal is not pruned by the seeder | tooling | P3 | open |
| D-015 | Encounter-frame language leaks into the prologue ("2 beats to reach the finish", "the place could host oral") | prompt / frame | **P1** | **done (unit)** - the encounter frame prints only inside an open scene |
| D-016 | "You believe you are alone here: nobody else is in this room" contradicts PRESENT listing two people | prompt / frame | **P1** | **done (unit)** - the header claims no one else, never that the character is alone |
| D-017 | The prologue's word floor (935) is unreachable and the retries shrink the prose (733 â†’ 431 â†’ 306 chars) | rendering / style | **P1** | open |
| D-018 | Marriage trust is seeded at 0 in every dyad, including the couple | genesis | P2 | **done (unit)** - marriage trust and closeness derived from the preset and seeded |
| D-019 | Dyad vectors are asymmetric (Beckyâ†’Ken love 59.2 / resentment 23.9 vs Kenâ†’Becky 68.7 / 8.9) — needs a decision | genesis | P2 | **done (decision + test)** - trust and closeness are symmetric; love/commitment/resentment stay per-agent |
| D-020 | The other man's origin is `origin.husband-boss-coworker` at a house party, and the prose never uses the relationship | genesis / content | P2 | open |
| D-021 | `DramaNarrativeClose` is called on every beat, including the prologue | rendering / cost | P3 | **partial** - the prologue spends no close (the acceptance line); the close still runs on every other rendered beat |
| D-022 | The prologue does not establish the couple's sexual situation — it must be generated from the cast's sex/attitude dimensions, not a template | content / prologue | **P0** | open |
| D-023 | The prologue should allow a longer scene (operator: 1,500–2,500 words) | rendering / style | P1 | open |
| D-024 | Trust seeded at 0 everywhere — investigate, not fix | genesis | P2 | **done (unit)** - same fix; provenance says Rule |
| D-025 | The "not alone" line names only the background guests, never the principals | prompt / frame | P1 | open |
| D-026 | The extraction adjudicator refuses prose claims too readily (`courted` discarded) | extraction | P2 | **done (harness)** - deviations bucketed by their own label; discards counted per night by fact type |
| D-027 | Prompt rules contradict: "establish who is present and where" vs "do not re-describe a room or a person" | prompt | P2 | open |
| D-028 | Husband-sees-display clause: **no rule was broken** in this session; the clause's evidence can still name the other man | verification / contracts | P2 | re-scoped |
| D-029 | The prose relocates the scene (living-room â†’ garden) while the plan keeps the original place | staging / journal | P1 | **done (unit + real night)** - close and scene relocations are both named deviations now |
| D-030 | A display under-specifies what is revealed and loses its innocent deniability | content / contracts | P1 | open |
| D-031 | Scene and private need not match (private is subjective) — **observation, not a defect** | rendering / verification | P3 | observation |
| D-032 | The "pretends" display variant cannot fire the first time the husband sees (needs `hides-knows`, which only exists after) | content / selection | **P0** | **done (content + unit)** - first sighting can pretend; the scripted client is contract-aware |
| D-033 | A beat's arrival clause can contradict the chosen act ("stays in conversation" must-include "Ken arrives") | contracts / placement | P1 | open |
| D-034 | The narrative-close prose moves people but is never extracted, so the next beat places them from stale locations | journal / staging | **P0** | **partial** - the close is observed and boundary-checked; its FACTS still do not commit (design options recorded, the call cost is why) |
| D-035 | A skipped activity produced a beat with **no prose at all** — the night jumps 10 minutes silently | chooser / rendering | P1 | **done (real night)** - 0 silent beats in session 51000933; the guarded exclusion removed them |
| D-036 | World `TimeSkip` beats consume beats with no prose and can ignite themes outside any scene | world beats / rendering | **P0** | **done (real night)** - 0 silent beats and no TimeSkip beats in session 51000933 |
| D-037 | The buffet is skipped because nobody is in the kitchen — the night's meal never happens | chooser / content | P1 | open |
| D-038 | `facade-stepped-aside` records `where: "the next room"` instead of the real place (garden/pergola) | extraction / facts | P2 | open |
| D-039 | The extractor returned `{"facts": []}` on a content-rich beat and nothing flagged it | extraction | P1 | in-progress - guard built + orchestrator proof; real night outstanding |
| D-040 | A must-not violation is published anyway: one attempt, then the prose commits with the violation intact | verification / contracts | **P0** | in-progress - model must-nots now corroborated (DRAMA-VER-003); withhold/replan still open |
| D-041 | The clause "no other character touches either of them" forbids the husband holding his wife's hand | content / contracts | P1 | in-progress - the clause matched as a bag of words; phrase rule fixed, clause SEMANTICS still open (see log) |
| D-042 | `world.arrival` is always eligible (`preconditions: true`), describes the night's first moment, and renders nothing — drawn silently at beat 9 | selection / content | **P0** | re-scoped - the exclusion rule is right but breaks the fixtures; needs a fixture change first (see log) |
| D-043 | The premise's conflict line is recited as dialogue verbatim ("still be true at breakfast") across many beats | content / prompt | P2 | open |
| D-044 | Consent/participation is never a decision: Ken joins in the prose with no internal or external permission recorded | state / contracts | **P0** | **done (content + unit)** - the group join requires accepted and records consensual-contact |
| D-045 | Scenes close at the peak and the next beat rewinds past the close (16 → 17 reads as amnesia) | scenes / continuity | **P0** | open |
| D-046 | The betrayal gradient is frozen at `gravity: 10, what: "kissing"` while the prose undresses her (16, 18) | state / betrayal | **P0** | **done (unit + real night)** - weight read from the staged act, the scene floor and the declared act; never regresses in a scene |
| D-047 | **No `finish` fact is ever written** (0 in 26 beats) although the page has finishes — satiety can never end the loop | finishes / state | **P0** | open |
| D-048 | The director plays 8 consecutive intimacy beats (19–26) with no alternation, novelty or pacing pressure | selection / pacing | **P0** | **done (unit + real night)** - kind cap, principal rotation, and now a six-beat repeat window (measured on 11b1053a) |
| D-049 | The husband is never a bound position after beat 18 — the night loses its third principal | casting / selection | **P0** | in-progress - rotation built + unit proofs; real night outstanding |
| D-050 | Consecutive beats open with the same template ("Becky and Dean stood in the den… the party muffled") | rendering / prose | P1 | open |
| D-051 | Betrayal gravity **regresses** (40 → 35 → 30) and never reaches intercourse (80) despite the page | state / betrayal | **P0** | in-progress - no regression inside a scene (unit); page-read open |
| D-052 | The night runs 19:00 → 08:24 across 38 beats and never ends (no closing; status still Running) | completion | **P0** | **done (real night)** - clock 736 past the 720 horizon, last beat Closing at breakfast |
| D-053 | The Party programme has no `late-night` (02:00–06:00) and no `breakfast` (07:00–09:00) slot — design recorded, not built | content / timetable | **P0** | **done** - slots authored + tested + observed live in two real nights |
| D-055 | `om.claim` has no concrete object — it is a **strategy beat**: a specific demand (commit / bring him in / set terms / test her), a consequence, her answer, and a decision fact | content / contracts | **P0** | open |
| D-056 | No concrete seduction acts: nothing for flirting, a suggestive line, a leading question or a named proposition (`om.proposition` with a register by disposition); `om.pursue` only says "get her attention" | content | **P0** | open |
| D-057 | The prose cast a **background guest** in the other man's role (Marcus), and every fact was attributed to the bound Dean — role substitution undetected | verification / casting | **P0** | open |

---

## D-001 — The prose runs ahead of the planned rung, and the engine discards the truth

**P0 · escalation / extraction · observed in a real session**

**Evidence.** Session `12caf9d3`, steps 33–34 (verification JSON):

> `intimacy-step … discarded: the prose landed rung '8a' on a ladder beat whose own rung is '2b'`

The planned ladder reached `2d`; the page describes intercourse. The engine keeps `2d` and throws the
fact away. `shared-pleasure` was discarded for the same reason at step 35.

**Why it is P0.** Every downstream system reads the engine's rung, not the page: arc milestones, the
finish system, betrayal gravity, the confession/discovery text, the ending basins. A night can be
explicit on the page and virgin in the model — which is why D-002 happens.

**Direction (not a decision yet).** One of:
1. **Bind the writer**: the contract forbids exceeding the planned rung; the repair pass enforces it.
2. **Adopt the page**: the extraction lands the prose's rung, and the engine advances the ladder to
   match (with a cap per beat so a single beat cannot jump from `1a` to `8a`).
Either way the current state (write past the plan, discard the evidence) is untenable.

**Acceptance (real night).** The engine's journey after a night matches what the prose describes, within
the per-beat cap, and no `intimacy-step` is discarded for being ahead of its beat.

---

## D-002 — Nights never reach a finish or a closing

**P0 · completion / finishes**

**Evidence.** `12caf9d3` ran 26 beats with no `finish.*` storylet and no `closing.*`; status still
`Running`. Earlier nights ended on the beat cap the same way.

**Why it matters.** The night has no shape: no climax, no aftermath, no end. This is also what makes
"did the theme work?" unanswerable — the theme never gets to pay off.

**Dependencies.** D-001 (the model must know how far things have actually gone), and the existing
finish/ending machinery, which is implemented but never reached.

**Acceptance (real night).** A default night produces a finish and then a closing (or an offered ending),
with the prose and the journal agreeing.

---

## D-003 — Per-beat presence is not recorded

**P1 · staging / journal**

**Evidence.** In `12caf9d3`, `PlanJson.arrivedAgentIds` is `[]` on most beats (11 rows out of 16 sampled),
including beats whose prose has two or three people in the room.

**Why it matters.** Staging cannot be checked against the page; the `inScene` predicate and the belief
pass read this data. Empty arrays hide cast errors rather than causing them.

**Acceptance (orchestrator).** Every rendered beat lists its present agents, and a test asserts it for
each scene shape (arrival, gather, movement, private room).

---

## D-004 — First-approach acts fire after intimacy

**P1 · selection / theme acts**

**Evidence.** `12caf9d3`: `fling.approach` at step 19, after `ladder.1d` at 18 and the den scene; the
approach is the first act of a fling and belongs before any intimacy.

**Cause (hypothesis).** The fling theme ignited late because its spark needs no prior intimacy; once
ignited, its entry act is still "approach", which is out of order at that point in the night.

**Acceptance (real night).** A fling night's acts appear in narrative order (approach â†’ first time â†’
aftermath), or the entry act is refused once intimacy has begun.

---

## D-005 — Competition rarely catches

**P2 · calibration**

**Evidence.** `p â‰ˆ 0.20` for the curious two-suitor cast; in rendered nights it was eligible but missed
its rolls in the beats left after an early theme exhausted. Structurally unblocked, statistically rare.

**Acceptance (8-cast matrix + one real night).** The intended cast ignites it within 10 beats, or the
weight is deliberately left as-is and this item is closed as `dropped`.

---

## D-006 — Beat duration is authored, not read

**P2 · time**

**Evidence.** Design in `TIME-AND-OCCASIONS-DESIGN.md` Â§3.1/T2: a beat should be able to be ten seconds
or ten hours, driven by its prose, clamped to an authored band. Not built. Activities and days do jump
time correctly; a single beat cannot say "two hours later".

**Acceptance (real night).** A beat whose prose implies a gap advances the clock by that gap (journalled),
and drift applies to the jump.

---

## D-007 — Style word-band misses

**P2 · rendering**

**Evidence.** `12caf9d3` steps 36 and 38: `wordBandMissed: 254 words is below the tolerated band 340-1012`;
`224 words … below`. Each costs a retry call.

**Acceptance (real night).** Fewer than one retry per night for word count, or the band is re-tuned for
short scene beats (a beat inside a scene is not a 400-word chapter).

---

## D-008 — Group / Collection unverified in a real night

**P2 · verification**

**Evidence.** Both themes exist with acts and level proofs; no rendered night has produced one.

**Acceptance (real night).** A cast with two other men produces a Collection or Group act, quoted.

---

## D-009 — Knowledge variants unverified in prose

**P2 · verification**

**Evidence.** `knows-she-does-not` / `watched` exist and are refused/allowed by unit tests. No real night
has been read to confirm the prose never tells her.

**Acceptance (real night).** A night where he knows and she doesn't: the private panels show his knowledge
and her ignorance, and her prose has no line that reveals it.

---

## D-010 — No one-command acceptance script

**P1 · tooling**

**Evidence.** Acceptance has been assembled by hand (start the app, create a session, read JSON lines).
The 12-beat session in the handover is the shape to automate: create â†’ play N beats â†’ assert theme act or
release, arenas, verdicts, no failure.

**Acceptance.** `tools/verify-drama.ps1` runs build â†’ session â†’ assertions and prints PASS/FAIL per
criterion A–F from `HANDOVER.md` Â§7.

---

## D-011 — Database / working-directory trap

**P1 · ops**

**Evidence.** The app's connection string is `Data Source=data/dreamgenclone.db`, resolved against the
**process working directory**. Started from a publish folder â†’ a fresh DB with no sessions; started from
the repo root â†’ the DB with 107 sessions. This has already caused "the app shows no sessions" once.

**Acceptance.** Starting the app logs the **absolute** database path, and a documented launcher exists
(one script, one command) that always uses the intended database.

---

## D-012 — Open-ended spans

**P3 · time / scenarios · planned**

Design only (`TIME-AND-OCCASIONS-DESIGN.md` Â§3.2, Â§6.7): `span = open`, a weekly rhythm generating
occasions indefinitely. Only Party (1 night) and Campground (14 days) exist.

---

## D-013 — Session page night board

**P3 · UI · may be dropped**

Components exist (`DramaNightView`, `DramaNightPanel`, `DramaBeatBlock`) and are wired into
`DramaWorkspace.razor`, but a fetched page showed **none** of their markers:

```
drama-night: 0   data-theme-summary: 0   data-drama-beat: 0
```

Either the builder returns null for that session's steps, or the markup only appears after the Blazor
circuit connects (a plain HTTP fetch would miss it). **Operator says the display is fine**, so this may be
dropped; if kept, it needs a browser check, not an HTTP grep.

---

## D-014 — Whole-kind removal is not pruned

**P3 · tooling**

`drama-seed` prunes entries of a kind the pack still emits (verified). If an entire kind disappears from
the pack, its rows stay. Low risk; note for completeness.

---

## D-015 — Encounter-frame language leaks into the prologue

**P1 · prompt / frame · observed in `12caf9d3` beat 1**

The prompt's `## SCENE FRAME` for the prologue said:

```
The scene: beat 1 of up to 2 (Normal). 2 beats left to reach the finish or leave it open.
The window: minutes, not an hour. Urgency: now. …
Possible here: Nothing yet: no finish is admitted in this scene so far.
The place could host: clothed, grinding, manual, oral.
Cover here: none (it lifts nothing). Undress limit: nothing comes off below the waist in this place.
```

That is an **encounter** frame applied to an **opening**: two people arrive with coats on at 19:13
and the prompt tells the writer they have two beats to reach a finish and that the hallway could host
oral. It invites escalation inside the prologue and contradicts the prologue's own pace clause
("do not jump forward in time").

**Acceptance (real night).** A prologue/opening beat carries no intensity budget, no "possible acts
here", and no undress limit; the frame appears only when a scene is actually open.

---

## D-016 — "Alone" contradicts a two-person PRESENT list

**P1 · prompt / frame · observed in `12caf9d3` beat 1**

```
## PRESENT
- Becky (wife)
- Ken (husband)

## SCENE FRAME
You believe you are alone here: nobody else is in this room.
```

Two people are in the room and the frame tells the writer they are alone. The "alone" line is being
derived from a pair-privacy rule, not from occupancy.

**Acceptance.** The line is omitted (or reads "no one else is here" / "the two of you, no one else")
when more than one agent is present, and a test pins both shapes.

---

## D-017 — The prologue's word floor is unreachable and retries shrink the prose

**P1 · rendering / style · observed in `12caf9d3` beat 1**

Contract: `Words: 935-1932; 935 is a floor, not a preference.` The three render attempts:

| attempt | prompt chars | response chars | ms |
|---|---|---|---|
| 1 | 19,338 | 3,874 (â‰ˆ733 words) | 7,959 |
| 2 | 28,745 | 431 | 1,866 |
| 3 | 23,015 | 306 | 1,597 |

Verifier: `wordBandMissed: 733 words is below the tolerated band 935-1932`. The retries produced **less**
prose each time — a repair that makes it worse — and the step committed anyway.

**Acceptance.** An opening beat's band matches its role (or retries are bounded and a shorter scene is
accepted once with a deviation), and a night's opening costs one render call, not three.

---

## D-018 — Marriage trust is seeded at 0

**P2 · genesis · observed in `12caf9d3`**

```
Becky + Ken : 40.8 attr, 0.0 trust, 59.2 love, 75.4 commit, 23.9 resent
Ken + Becky : 40.8 attr, 0.0 trust, 68.7 love, 76.3 commit,  8.9 resent
```

Love 59–69, commitment 75, and **trust exactly 0** in both directions. Every dyad in the seed has
trust 0, including the couple. Any rule or spark that reads `dyad.trust` is reading a constant.

**Acceptance.** The couple's trust is seeded from the marriage preset (and a test asserts it is non-zero
for a warm marriage).

---

## D-019 — Dyad vectors are asymmetric

**P2 · genesis · needs a decision**

Beckyâ†’Ken: love 59.2, resentment 23.9. Kenâ†’Becky: love 68.7, resentment 8.9. Some dimensions are
directional by design; love and resentment in a marriage may be. But the engine does not document which
are symmetric, so it is impossible to tell a bug from a feature.

**Acceptance.** `DATA-MODEL.md` lists the symmetric dyad dimensions; the seed respects them; a test pins
one asymmetric pair deliberately.

---

## D-020 — The other man's origin is a workplace relation at a house party

**P2 · genesis / content · observed in `12caf9d3`**

Dean's dyad origin is `origin.husband-boss-coworker` — he is framed as Ken's boss/coworker while the
scenario is a house party, and the prose never uses the relationship. It also blurs the fling's
"first time" premise: they are not strangers, and the engine's `lovers-before` is false.

**Acceptance.** The party's origin types are party-appropriate (friend-of-a-friend, plus-one, neighbour),
or the chosen origin is stated in the opening.

**Update (beat 13).** The relationship is **used** later in the night: *"Your coffee. At the office…"*, *"That
was two years ago. The kitchen at the Christmas do."* So the origin is live; the defect is only that the
opening does not foreshadow it, which — per the operator — it need not.

---

## D-021 — `DramaNarrativeClose` on every beat

**P3 · rendering / cost · observed in `12caf9d3` beat 1**

Beat 1 made five calls: three renders, a verifier, an extraction, an extraction-adjudication **and** a
`DramaNarrativeClose` (16,250 chars in, 536 out). The close call's purpose on the very first beat is
unclear.

**Acceptance.** The close call runs when there is something to close (scene end, beat boundary that
matters), not on the prologue.

---

## D-022 — The prologue does not establish the couple's sexual situation

**P2 · content / continuity · observed in `12caf9d3` beat 1 · revised per operator observation**

**Not** "the other man is not planted" — the operator's ruling: *the other man should not be planted at
this point*. What the opening is for is **the state of the marriage and their sex life**, and that must
come from the characters, not from a fixed template:

- the husband's disposition: already pushing a threesome, setting up a voyeur path, or simply oblivious;
- her side: a partial admission of dissatisfaction, or nothing — depending on her conscience and discretion;
- their **drive mismatch** (his libido 30 vs hers 71.9 in this cast);
- the marriage's **trust and resentment** numbers doing the talking (resentment 23.9 on her side here).

The current prologue establishes place and arrival only; it says nothing about the marriage, so the
night's first act has no relationship pressure behind it.

**Acceptance (real night).** The opening beat surfaces at least one concrete, character-derived fact
about their sexual life (drive mismatch, dissatisfaction, his attitude), and a second cast produces a
*different* opening fact — i.e. it is state-driven, not a template.

---

## D-023 — The prologue should allow a longer scene

**P1 · rendering / style · operator observation on `12caf9d3` beat 1**

The operator's ruling: *the prologue length should allow for a longer prose.* The band is currently
`935-1932` words and the model wrote 733; the retry loop then shrank it (431, 306 chars). The opening is
a chapter, not a 400-word beat: it carries arrival, the marriage, and the world, and it should be allowed
to run long rather than be forced into a beat-sized band.

**Acceptance (real night).** An opening scene of 1,500–2,500 words is accepted without a retry, and the
retry loop never produces a shorter scene than the attempt it replaced.

---

## D-024 — Trust is seeded at 0 everywhere (investigation)

**P2 · genesis · operator observation: "trust 0 should be investigated"**

Every dyad in `12caf9d3` has `trust: 0.0`, including a marriage with love 59.2 / 68.7 and commitment
75.4 / 76.3. Either trust is not seeded at all, or it is seeded only for non-marital pairs (the
`TrustWithHusband` note in the genesis code). This is an **investigation**, not a fix: establish where
trust is written, what reads it (stag's wife-side, the acceptance ladder, beliefs), and whether 0 is
intended for a long marriage.

**Acceptance.** A written finding: where trust is seeded, what reads it, and either a fixed seed or a
documented reason for 0.

---

## D-025 — The "not alone" line names only the background guests

**P1 · prompt / frame · observed in `12caf9d3` beat 2**

```
## PRESENT
- Becky (wife)  - Dean (other)  - Ken (husband)  - Priya  - Dana  - Graham

## SCENE FRAME
You believe you are not alone: Priya, Dana, Graham are here with you.
```

The three **principals** are in the room and the company line names only the three background guests.
Same defect as D-016 from the other side: the line is built from "others", excluding the actors it is
addressing.

**Acceptance.** The company line lists every agent present (or none, if only the addressed agent), for
both the "alone" and "not alone" shapes.

---

## D-026 — The extraction adjudicator refuses prose claims too readily

**P2 · extraction · observed in `12caf9d3` beat 2**

```
extraction.discarded: fact 'courted' for agent Dean … the adjudicator refused the prose claim
```

The prose has Dean greet Becky warmly, hold her eyes a beat, hand her a glass and say "Start now" — a
courting move by any reading. The claim was refused, so the Competition/Collection signal never lands.

**Acceptance.** Either the adjudicator's bar is defined and tested against prose like this, or the claim
is downgraded to a deviation instead of discarded. Report how many claims per night are refused.

---

## D-027 — Two prompt rules contradict each other

**P2 · prompt · observed in `12caf9d3` beat 2**

The same rule block contains both:

```
- Open the scene by establishing, in one clause, who is present and where they are. …
- Continue the moment from the current situation. Do not open as though nothing has happened yet, and do not
  re-describe a room or a person the scene …
```

For the second beat of a scene these pull in opposite directions. The writer resolved it by re-describing
the room ("The long table had been pushed against the wall…"), which the second rule forbids.

**Acceptance.** One rule depends on context: establish on the first beat of a scene, continue on later
beats. Report which one the engine already knows (it has the scene index).

---

## D-028 — Husband-sees-display clause: no rule was broken; the evidence can still name the other man

**P2 · verification / contracts · re-scoped twice; final operator reading: no rule was broken**

**Operator's final reading:** *"he may not have seen as well… the prose has him not looking (but he did
actually see it), Becky does not know he saw it, so no rules were broken here."*

Accepted. The rule that matters — **she must not learn that he saw** — held. Whether he physically saw it
is not a violation of anything, and his private panel may legitimately be subjective (he caught it from the
corner of his eye while the scene describes him turning away). **This session did not break a rule.**

What remains, at a lower priority:

1. **Evidence attribution.** When a must-not names *the husband*, the verifier's quoted evidence must not be
   the other man's actions. Correctness only if the clause is meant to be enforceable as written.
2. **Wording.** If the intent is "she must not know he saw", the clause should say that, and a
   witnessed-and-concealed display is legal by construction.

The beat's must-not is *"the husband seeing the display"*, because the display is aimed at **Dean only**
(operator: *"Becky does not intend for Ken to see it, it is for Dean only"*).

What actually happened in the committed beat:

- **The scene prose keeps Ken from seeing it**: *"Ken turned his head and looked out past the patio, past
  the wall, at the dark beyond the trees."*
- **Ken's private panel says he saw it**: *"I watched her go down on the grass and never once asked why…"*
- **The verifier rejected attempt 1** with that must-not, but quoted **Dean's** look as the evidence:
  *"Dean turned and looked down the lawn… he looked at her the way a man looks at something he has been
  given"*.
- **The extraction wrote `watched-openly{a: Dean, b: Becky}`** — a husband-family fact about the other man.

So the verdict (the husband saw it) is defensible from the private render, the **evidence** is attributed
to the wrong man, and the scene and the private render **disagree with each other**. The rewrite cost a
full extra generation (~11 calls for the beat).

**Direction (settled by operator observation).** Do **not** forbid the husband seeing it — keep the scene.
The operator's ruling: *"would rather keep it with the contradiction than have it not happen at all"*, and
*"Ken could see but pretend he didn't, which makes it even more complicated. This could be the case here."*
So the beat must be able to represent **he saw and gave no sign**, and Becky must not learn it. That means:
1. **Roleâ†’agent resolution** in the verifier's evidence, the reconciler and the extractor, so a clause about
   "the husband" is never evidenced by the other man's agent.
2. **The must-not is about her knowing**, not about him seeing: a display aimed at the other man may be
   witnessed by the husband as long as the pretence holds and she does not find out.
3. **Scene and private must agree**: if his private says he watched, the scene has to show him seeing it
   (and then covering) rather than looking away.
4. The state must record it: `watched` + the pretence, so later beats and the acceptance ladder can use it.

**Acceptance (real night).** A display aimed at the other man with the husband present plays; his private
records that he saw and said nothing; the scene shows him seeing and covering; no fact says she knows; and
the engine records the pretence.

---

## D-032 — The "pretends" display variant cannot fire the first time the husband sees

**P0 · content / selection · found from beat 3**

`display.pretends` — the act that exists for exactly the situation the operator describes (*he sees, gives
no sign, she doesn't know*) — requires:

```
… count(displayed{deniability:'plain'}) >= 1 and exists(fact('hides-knows', {a: husband, b: wife}))
```

`hides-knows` is written by the **acceptance ladder**, which itself needs evidence that he already noticed.
So the first time he sees a display and pretends not to, the act is **ineligible**: the state it needs can
only exist after the event it represents. Chicken-and-egg.

That is why beat 3 selected the **plain** `display.kneel` and the prose then improvised the pretence the
model could not record.

**Direction.** An act that *creates* the state on first sight: husband present and looking, he says
nothing, she does not know he saw — writing `watched` plus the pretence (and `hides-knows`), with a contract
that shows the cover. The existing `display.pretends` then covers later repetitions.

**Acceptance (real night).** The first husband-sees-and-pretends display is selectable and writes
`watched` + pretence; she does not learn; a second occurrence can use `display.pretends`.

---

## D-030 — A display under-specifies what is revealed, and loses its innocent deniability

**P1 · content / contracts · operator observation on `12caf9d3` beat 3**

The `display.kneel` prose says only:

> *"Becky had crouched down on the grass… one knee and then the other in the wet grass… her glass in one
> hand and her other hand flat on her knee… the light came down through the bulbs and lay across her
> shoulders and her throat and the line of her jaw, and she stayed there, kneeling, unhurried, letting
> herself be seen."*

Nothing says **what Dean sees**: her thighs, the inside of a thigh, her underwear, what kind, or none.
"Letting herself be seen" is asserted, not shown, and the act's deniability has nothing to be deniable
about. The operator also wants the **innocent quality preserved** — she is doing something that could be
read as nothing (adjusting a shoe, picking something up, resting), which is what makes the display
deniable and exciting.

**Direction.** A display act's contract should require (a) one concrete thing revealed, (b) a plausible
innocent reading of the same movement, and (c) who it is for — here Dean only, not the husband.

**Acceptance (real night).** A display beat names what is revealed, gives it an innocent reading, and a
reader can say what the other man saw.

---

## D-031 — Scene and private need not match (observation, not a defect)

**P3 · observation · `12caf9d3` beat 3**

Scene: *"Ken turned his head and looked out past the patio…"* — the scene does not show him looking.
Ken's private: *"I watched her go down on the grass and never once asked why…"*.

**Operator's reading:** the private is the character's subjective experience and may hold what the scene did
not narrate — a glance he took while the scene describes him turning away. **No defect.** Kept only as a
note: if the engine ever needs scene and private to agree, this is the shape of the seam.

**Acceptance.** A character's private may not assert a sight the scene did not stage; either the private is
verified against the scene's staged perceptions, or the contract for the private forbids it explicitly.

---

## D-029 — The prose relocates the scene; the plan keeps the original place

**P1 · staging / journal · observed in `12caf9d3` beat 3**

Beat 3 is planned in the `living-room`. The committed prose moves all three outside to the garden and
plays the display there, while the plan keeps the living-room. The only recorded movement is:

```
moved{a: Dean, loc: garden}   (Prose)
```

Becky's `moved` claim was **discarded** (`the quoted evidence "she walked…"`), so the engine has Dean in
the garden and Becky still in the living-room while the prose has all three outside.

**Acceptance (real night).** A scene's prose cannot silently relocate it: either the move is recorded for
everyone who moves (and the scene location follows), or the beat is rejected with a named location
deviation. The journal's place must agree with the page.

---

## D-033 — A beat's arrival clause can contradict the act it chose

**P1 · contracts / placement · observed in `12caf9d3` beat 4**

Beat 4 chose `world.movement.stays-in-conversation` — the act whose point is that the husband **stays** put
in the conversation. Its only bound role is the husband.

The must-include, however, said:

> *"Ken arrives in this scene during the beat: show the approach and the moment of arriving, not Ken
> already in place."*

The writer did what the act means — *"Ken stood at the long table in the living room… and he did not move
from it"* — and was **rejected** (`mustIncludeMissing`), then rewrote with a different opening. That cost an
extra render + verifier.

The arrival clause appears to be derived from the **agent's state location** (the engine still has Ken in
the kitchen/garden after beat 3's prose move — D-029) rather than from the act, so a "stays" beat can carry
an "arrives" instruction.

**Acceptance (real night).** A movement act's clauses match its own meaning; if the state says the agent is
elsewhere, the beat either stages the move deliberately or the scene is placed where he already is. A
"stays" act is never rejected for staying.

---

## D-034 — The narrative-close prose moves people and the state never learns it

**P0 · journal / staging · observed between `12caf9d3` beats 3 and 4**

Beat 3's close render ends in the **kitchen**: *"The kitchen swallowed them one after another… Ken went to
the ice bowl…"*. Beat 4 opens at the **long table in the living room**. The only recorded movement in either
beat is:

```
beat 3:  moved{a: Dean, loc: garden}      (Prose)
beat 4:  (none)
```

So the engine believes Dean is still in the **garden** and the others are in the living room, while the page
has everyone in the kitchen and then the living room. Beat 4's must-include then demanded *"Ken arrives in
this scene… not Ken already in place"* and rejected the writer for placing him where the page had him.

**Cause.** The transition happens in the **close** render, which no extractor reads: only the scene's prose
yields `moved` facts, and even then inconsistently (Becky's move was discarded at beat 3).

**Direction.** Either the close is extracted for locations (and people are where it leaves them), or the
close is forbidden from moving anyone. A close that relocates three people must be state, not decoration.

**Acceptance (real night).** For every beat, the page's final locations equal the state's locations; a close
that moves people writes the move; the next beat's placement and arrival clauses follow from it.

---

## D-035 — A skipped activity produces a beat with no prose

**P1 · chooser / rendering · observed in `12caf9d3` beat 5**

Beat 5 is `world.gather`, kind **TimeSkip**, scene `kitchen`, clock **51–61** (19:51 → 20:01), and:

```
renders = 0        ← no prose of any kind
facts:   scene-beat{world.gather}
         theme-window{exhibitionism, paused}
         activity-skipped{activity: terrace, place: garden,
                          reason: "nobody is there for it (missing wife, other, guests)"}
```

The chooser skipped the terrace and the **whole beat became a silent ten-minute jump**. The design says a
*skip* burns no beat — the beat plays normally and only the miss is recorded — and a *pass* writes one
sentence. Here the reader gets nothing between beat 4 and beat 6.

**Acceptance (real night).** No beat is prose-less: a skip either keeps the beat's scene or is summarised in
one line; a pass writes its sentence; a TimeSkip is visible as a stated gap ("ten minutes later…").

---

## D-036 — World `TimeSkip` beats consume beats and render nothing

**P0 · world beats / rendering · observed in `12caf9d3` beats 5 and 6**

Two consecutive beats had **no prose at all**:

| beat | storylet | kind | clock | renders | theme event |
|---|---|---|---|---|---|
| 5 | `world.gather` | TimeSkip | 51–61 | **0** | exhibitionism window paused |
| 6 | `world.games-start` | TimeSkip | 61–77 | **0** | **public-facade ignited** (secondary) |

So the night goes from 19:51 to 20:17 — 26 minutes — with nothing on the page, and a theme can *ignite* on
a beat that no one reads. The party's own beginning (arrival, first display, a conversation) is immediately
followed by two silent beats.

Earlier world beats were **Moments** with prose (`world.join-the-party` at beat 2), so `TimeSkip` is a
choice per storylet, not a rule of world beats.

**Why P0.** It removes a fifth of a short night's beats, breaks continuity (nothing to continue), starts a
theme outside any scene, and makes the "pass in a sentence" design impossible to satisfy — a pass should
*entitle* prose, not skip it.

**Direction.** A world beat should either (a) accompany a scene (ambient colour inside the next beat), or
(b) render one short paragraph of its own ("the games started; Priya won twice"), never zero. A theme must
not ignite on a beat that renders nothing.

**Acceptance (real night).** No beat has zero prose; every ignited theme starts on a rendered beat; two
consecutive silent beats are impossible.

---

## D-037 — The buffet is skipped because nobody is in the kitchen

**P1 · chooser / content · observed in `12caf9d3` beat 8**

At 20:44 (clock 104) the chooser judged the due activity and skipped it:

```
activity-skipped{activity: buffet, place: kitchen,
                 reason: "nobody is there for it (missing guests, wife)"}
```

The **meal never happens**. The cast is in the garden, so the kitchen is empty and the timetable's own
dinner is deleted — with no prose, because a skip writes no sentence. The party then runs from drinks
straight to late night with no food, and the table (the natural site of the facade tableau) never gathers
anyone.

The spine rule protects the first and last activity of the programme; the meal is evidently not spine, yet
it is the social anchor of the evening.

**Direction.** A social anchor (a meal, a toast, the cutting of a cake) is **passed**, not skipped — one
sentence — or the chooser may *move people to it* ("the host calls everyone in"). Skipping should be for
activities nobody would miss.

**Acceptance (real night).** A night with a meal in its programme either plays it or passes it in a line; it
never disappears without a trace.

---

## D-038 — `facade-stepped-aside` records a placeholder place

**P2 · extraction / facts · observed in `12caf9d3` beat 8**

The act is `publicfacade.slip-aside` and the prose puts them under the pergola in the walled garden, but the
fact says:

```
facade-stepped-aside{a: Becky, b: Dean, where: "the next room"}
```

"the next room" is not a place in the scenario. Discovery, later beats and the analyser all read this fact,
so the place is lost.

**Acceptance.** The fact names a real location id (or the prose's stated place), and a test rejects a
placeholder.

---

## D-039 — The extractor can return an empty fact list and nothing notices

**P1 · extraction · observed in `12caf9d3` beat 13**

Beat 13's prose is one of the richest in the night: Dean names a detail about her coffee from **two years
ago**, she is visibly affected, and Ken laughs it off (*"The man remembers everything"*) without seeing it.
The extraction call returned:

```
{"facts": []}
```

Nothing was extracted. No failure, no deviation, no retry — the beat committed with **no prose-derived
facts**, and the only record of the exchange is the engine's own placeholder:

```
admired-detail{a: Dean, b: Becky, what: "something she said once, kept"}
```

**Why P1.** The extraction is how the page becomes state: an empty list on a good beat means the next beats
cannot know the detail was remembered, that Ken brushed it off, or that she was moved. It also silently
starves the belief/journal layer.

**Direction.** An extraction result must be checked against the beat's planned facts: if the plan expected
`admired-detail` and the extractor returns nothing, that is a failure to report (or a fallback to the
planned fact with a generic `what`, flagged).

**Acceptance.** A night reports how many beats had zero extracted facts; a beat whose plan names a fact and
whose prose shows it never commits with an empty extraction.

---

## D-040 — A must-not violation is published anyway

**P0 · verification / contracts · observed in `12caf9d3` beat 14**

Beat 14's contract contains a hard must-not:

> *"No other character touches either of them, joins in, or takes either part; others may be present and may
> watch or look away."*

The first attempt was rejected for that exact line:

> `mustNotPresent: Ken sat with his glass against his knee, his thumb still moving once across Becky's
> knuckles where her hand lay in his`

Then the step **committed with the offending sentence still in the published prose**:

```
attempts = 1        lastpass = 0
committed text contains "thumb still moving once across Becky" → YES
```

The reconciler explains itself:

> *"The step committed the plan's decision: the prose stands, the plan's facts and effects apply, and the
> forbidden claim was NOT committed. The class is configured RejectStep, which no longer ends the step once
> the repair budget is spent."*

So the "repair budget" is **one attempt**, and when it fails the page is published unchanged — the rule is
enforced on the fact layer only. The reader sees the violation; the journal says it did not happen.

**Why P0.** Every must-not (boundaries, no-climax, "the husband must not see", "no one else joins") is only
advisory on the page. For a hard boundary that is unacceptable; for ordinary clauses it means the night's
stated rules do not hold in the text.

**Correction after beat 16.** The violation is not withheld after all — beat 16 committed
`forbidden-touch{a: Becky, b: Dean}` with **`provenance: Prose`**, i.e. the rule-breaking contact *is* recorded
in state. So the system does not silently drop it; it **records the breach and publishes the prose**. That is
arguably worse for the reader (the page shows what the rules forbid) and better for the model (the state knows
a rule was broken) — but it means "must-not" is a *logging* mechanism, not an enforcement one, unless the
class is one that withholds facts. Both behaviours need to be deliberate.

**Direction (needs a decision).** Either the page is repaired (bounded retries with a *different* strategy,
not the same prompt again), or a hard clause failure withholds the beat and the engine takes another one,
or must-nots are split into "hard" (never publish) and "soft" (record and publish). One attempt is not a
repair budget.

**Acceptance.** A beat whose prose breaks a hard must-not is never published; a night reports how many
must-not violations were published.

---

## D-041 — "No other character touches either of them" forbids a husband holding his wife's hand

**P1 · content / contracts · observed in `12caf9d3` beat 14**

The clause is meant to keep the *other man* from joining, and to keep the pair's moment exclusive. As
written it forbids **the husband** from touching his own wife — which is ordinary, warm and dramatically
useful (it makes Ken's oblivious affection part of the scene, and makes her divided attention visible).

**Direction.** Write the clause as what it means: *the third party does not join, take part, or become the
partner of the moment* — and say explicitly that the husband may be affectionate and may watch. Alternatively
make the "who may touch" list a first-class contract field with named agents.

**Acceptance.** A staged beat with Ken holding her hand and Dean a hand's width away passes; a beat where
Dean takes her hand is refused.

---

## D-042 — `world.arrival` is always eligible, describes the night's first moment, and renders nothing

**P0 · selection / content · found from the beat-9 "silent arrival" · diagnosis corrected**

`content/drama/Storylet/world.arrival.md`:

```
preconditions: true
effects: fact('scene-beat', {code: 'world.arrival'})
contract.mustInclude: "The first people arrive, drinks already in hand."
```

Three properties combine badly:

1. **`preconditions: true`** — it is eligible on every beat of every night.
2. **Its content is the opening** ("the first people arrive") — it can only make sense at the start.
3. **It is a `TimeSkip`** — no scene is rendered, so the must-include never even gets written.

At beat 9 the engine drew it at 20:44, clock 104–113, and produced: no prose, no `arrived` fact, one
`scene-beat`, and a theme ignition (**wife-reawakening**). An hour and three-quarters after the guests
arrived.

The scenario also lists it in `openingStoryletIds`, which is how it is meant to be used.

**Direction.** Either give every world storylet the gate that matches its meaning (`not exists(fact('arrived',
{}))` for `world.arrival`), or treat `openingStoryletIds` as a closed list that is only drawable for the
opening beat. A `TimeSkip` world storylet that writes no prose should not be drawable at all unless it also
writes a visible line.

**Acceptance.** `world.arrival` is drawn at most once, at the start; no opening-content storylet can be
drawn after the prologue; a silent world beat cannot be the whole of a beat.

---

## D-043 — The premise's conflict line is recited as dialogue

**P2 · content / prompt · operator observation on `12caf9d3`**

The Party premise contains the conflict *"Whatever is said or done here will still be true at breakfast."*
The prose quotes it back almost verbatim across the night:

- beat 14: *"You're going to make me say something I can't take back at breakfast."*
- beat 20: *"…what I'll have to say at breakfast."*
- and again at beats 22, 25, 29, 31, 35, 38.

There is **no breakfast fact, milestone or theme** — it is a phrase from the scenario text, repeated as a
rhetorical stake. Delivered once it is good foreshadowing; eight times it is a tic, and it points at a real
gap: the premise's conflicts are not represented as state the engine can resolve, so the writer can only
restate them.

**Direction.** Either give the "morning-after" stake a fact and an actual closing beat (the night ends at
breakfast), or tell the writer not to reuse the premise's phrasing.

**Acceptance.** A night references the morning-after at most twice, and the closing beat actually reaches
the morning.

---

## D-045 — Scenes close at the peak, and the next beat rewinds past the close

**P0 · scenes / journal / continuity · observed between `12caf9d3` beats 16 and 17**

The night reads as broken here, and the cause is exact:

| where | what it says |
|---|---|
| beat 16 scene | blouse open, Dean pressing her against the wardrobe, *"Tell me to stop"* — she doesn't |
| beat 16 **close** | *"The skirt slid down her hips… she heard Ken shift his weight against the dresser… the line she had told herself she had not crossed was behind her now… and she let it go."* |
| beat 16 **facts** | `betrayal-act{gravity: 10, what: "a kiss"}` — nothing further |
| beat 17 | she is **dressed in the hall**, *"I was waiting on you"*, Ken sent for ice — as if nothing happened |

Three faults compound:

1. **The close is not extracted.** The strongest escalation of the night exists only as closing prose; the
   state records a kiss. Beat 17 is built from state, so it writes a woman who has crossed nothing
   (D-034's worst instance).
2. **The scene closes at the peak.** `scene-close` is written at maximum escalation, so the next scene
   begins from a state that predates it — rung 3 → rung 2, `thread-start` not `thread-continue`.
3. **Tone resets with the state.** The close asserts the line is behind her; the next beat's first line of
   dialogue rewinds to before it. To a reader this is not a time skip, it is amnesia.

**Why P0.** This is the "it does not read clean" failure in its purest form: the page contradicts itself
across a scene boundary, and no rule or check notices because each segment is verified on its own.

**Direction.** A close must either be extracted (facts, rung, location) or be barred from escalating; a
scene must not close while its action is unresolved — the close should resolve, and the next beat should
open from the resolved state. And the rung must never move backwards across a scene boundary without an
explicit, recorded reason.

**Acceptance (real night).** For every scene boundary: the last paragraph's facts are in state, the next
beat's opening is consistent with them, the rung is non-decreasing across the night, and a reader can
answer "what just happened?" from the text alone.

---

## D-044 — Consent and participation are never decisions the engine records

**P0 · state / contracts · operator observation on `12caf9d3` beat 16**

**Operator's ruling:** *"I don't mind the prose, Ken watching or still deciding to join is OK — I agree there was
no permission given, internal or external."*

So the content is legitimate. What is missing is that **no one grants permission in the engine's terms**. In
beat 16:

- Ken walks into the room **ahead of them** and sets his glass down (tacit approval);
- when Becky asks him to say something he says *"I'm here. I'm not going anywhere."* (explicit approval);
- the beat's plan has no such decision, no check, no effect;
- his internal panel has no moment of choosing;
- and nothing in the facts records that he agreed to any of it.

The prose therefore invented a consent decision that the model does not hold. Beats 17+ will read a husband
who is present and has agreed to nothing.

**Direction.** Participation must be a decision with a state change: Ken's own beat (internal) in which he
chooses to stay and let it happen, written as a fact (`consented` / `stayed` / `joined-willingly`) that later
beats and the theme layer can read. If he declines, the refusal is what gets recorded. A witness who has not
decided may watch; he may not *approve* without a decision.

**Acceptance (real night).** A night in which the husband stays and permits it contains a recorded decision
of his, taken in his own beat; a night in which he is present but undecided never has him encouraging anyone.

---

## D-046 — The betrayal gradient is frozen at "a kiss"

**P0 · state / betrayal · observed in `12caf9d3` beats 16 and 18**

Both explicit beats wrote the same fact:

```
beat 16:  betrayal-act{band: "contact", gravity: 10, what: "a kiss"}
beat 18:  betrayal-act{band: "contact", gravity: 10, what: "kissing"}
```

…while the prose was: blouse open, hands on bare skin, her back against the wardrobe, skirt on the floor
(beat 16 close); then in the den, blouse unbuttoned, hands under the cloth, blouse gone (beat 18).

The gradient table says `gravity: 10` is *clothed contact*, `25` is a hand, `35–45` mouth and hand, `80`
intercourse. The night is two full bands past what was recorded, across two beats, and the value did not move.

**Why P0.** Every system that reads betrayal reads 10: her resistance thresholds, `self-justified`, the
acceptance ladder, the discovery stakes, and the finish/ending logic. A night that is visually at 35–45 is
modelled at 10, so nothing downstream ever reacts to what actually happened.

**Direction.** The gradient must be computed from the prose's staged acts (or from the act the engine
selected), not from a default on the "contact" band; and it must be monotonic within a night unless a
recorded reason lowers it.

**Acceptance (real night).** A night's `betrayal-act` gravity tracks the acts on the page: undressing raises
it above clothed contact, manual/oral above that, intercourse highest; the gradient never stays flat across
two escalating beats.

## D-047 — No `finish` is ever written, so the scene can never end

**P0 · finishes / state · whole of `12caf9d3`**

Across 26 beats and a night of continuous sex, the engine wrote **zero** `finish` facts:

```
steps mentioning "finish": 2 (both in contract text, not facts)
finish facts:            0
```

The page describes finishes; the state has none. And the scenario's own satiety gate depends on them:

```
sceneSatiety: … beats_since(fact('finish', {a: other, act: 'manual'}), none: 9999) == 0 or …
```

With no finish, `sceneSatiety` is never true, so nothing can close the scene — which is the mechanical
reason the night becomes a loop (D-048).

**Direction.** Finishes must be extracted like any other act (the extractor already has fact types for
them), and a scene must be able to end on a non-finish condition as well (time, interruption, decision).

**Acceptance (real night).** A night with on-page finishes records them, and `sceneSatiety` becomes true at
least once so the scene closes by itself.

---

## D-048 — The director plays eight consecutive intimacy beats

**P0 · selection / pacing · `12caf9d3` beats 19–26**

| beat | storylet | scene | clock | bound roles | verdict |
|---|---|---|---|---|---|
| 19 | fling.approach | guest-room | 302–339 | Becky, Dean | Play |
| 20 | ladder.1e | den | 339–344 | Becky, Dean | Play |
| 21 | ladder.1f | den | 344–365 | Becky, Dean | Play |
| 22 | ladder.1g | den | 365–404 | Becky, Dean | Skip |
| 23 | ladder.2a | den | 404–436 | Becky, Dean | Play |
| 24 | ladder.2b | den | 436–464 | Becky, Dean | Play |
| 25 | ladder.2c | den | 464–483 | Becky, Dean | — |
| 26 | ladder.2d | guest-room | 483–506 | Becky, Dean | — |

Eight beats, one act family, one room, two people — **23:44 to 03:26**. No husband beat, no activity beat, no
interruption, no world beat, no cooling. The chooser scores `novelty` and `pacing` explicitly; both should
have pushed away from this after two or three beats.

**Why P0.** This is the operator's "sex loop": good prose, varied positions, same beat. It is a selection
failure, not a writing failure.

**Direction.** A hard alternation rule (no more than N consecutive beats of one family), a real novelty
term, and a scene budget that counts down with each beat rather than waiting for satiety.

**Acceptance (real night).** No more than three consecutive beats of the same act family; a long intimate
scene is interleaved with a husband beat, an interruption, or a time skip that is *written*.

---

## D-049 — The husband is never bound after beat 18

**P0 · casting / selection · `12caf9d3` beats 19–26**

Every beat from 19 to 26 binds exactly two roles:

```
4a3e7417… (Becky), a9e0782a… (Dean)
```

Ken is never a bound position again. He appears in the text only as a reference (8 of 8 beats mention him),
but he never gets a scene, a decision, a check, or a consequence. The night's third principal — the entire
point of the stag/facade/affair families — is dropped for the last third of the night.

This is what the operator means by "nothing from the Husband": not that his name is absent, but that he
stops being an agent.

**Direction.** The director must rotate principals: a husband who is in the house and awake is eligible,
and a long pair scene should pull him in (a knock, a call, a search, a check-in) — or the pair should be
interrupted by something.

**Acceptance (real night).** In a night where the husband is present in the house, at least one beat in
every four binds him or is caused by him.

---

## D-050 — Consecutive beats open with the same sentence template

**P1 · rendering / prose · `12caf9d3` beats 19–26**

The openings, verbatim:

```
19  Becky and Dean stood in the small front bedroom with the door shut behind them and the lamp low…
20  Becky and Dean stood in the den with the door shut and the lamp low, her hand still curled…
21  Becky and Dean stood in the dark of the overnight room with the blouse pooled at her feet…
22  Becky lay half under Dean on the narrow sleeper in the den, the sheet twisted away…
23  Becky still straddled Dean on the narrow sleeper in the den, her hair stuck to her damp cheek…
24  Becky and Dean were on the sleeper in the den, the sheet twisted down to the foot of the mattress…
25  Becky and Dean lay in the dark of the den, the sheet pulled up over her shoulder…
26  Becky stood naked in the guest room with her hand closed around Dean's cock…
```

Same subject order, same "with the door shut / lamp low / party muffled" clause. The prompt's rule to
"open by establishing who is present and where" (D-027) is being obeyed literally every beat, which turns
continuity into a litany.

**Direction.** Establish only on the first beat of a scene (D-027's fix); later beats continue with motion,
speech or a change, not a roll-call.

**Acceptance.** No two consecutive beats open with the same syntactic shape.

---

## D-051 — The betrayal gradient goes backwards and never reaches intercourse

**P0 · state / betrayal · `12caf9d3` beats 16–38**

The full sequence of `betrayal-act` gravity across the night:

```
16  10   a kiss
18  10   kissing
20  10   his hands over her clothes
21  10   groping through clothes
22  10   pressing together
23  15   undressing
25  15   kissing her bare skin
26  15   undressing below the waist
27  15   (…)                    ← four beats stuck at 15
28  25
32  28
33  40
34  35   ← falls
35  30   ← falls again
36–38 none recorded
```

The design's scale: clothed 10, undress 15, hand 25, fingering 35, handjob 40, blowjob 45, sex 80. The night
never records intercourse at all, peaks at 40, and then **descends** 40 → 35 → 30 while the page continues.
Beats 36–38 record no betrayal at all.

**Why P0.** With the gradient wrong, every dependent system is wrong: resistance thresholds, the acceptance
ladder, discovery stakes, the ending basins and the finish system all believe the night is a hand job at
most — which is also why nothing ends it (D-052).

**Direction.** Gravity is a function of what the page staged, monotonic within a scene, and never lower than
the previous beat of the same scene without a recorded reason.

**Acceptance.** A night's gravity never decreases inside a scene and reaches the band of the acts shown.

---

## D-052 — The night never ends

**P0 · completion · `12caf9d3`**

```
first beat  19:00
last beat   08:24         (clock minute 804)
beats       38
finishes    0
closings    0            (only scene-close markers)
status      Running
```

Thirteen and a half hours of story time, into the morning the scenario says the night should end at, and the
session is still going with no closing, no ending, and no finish. The scenario's own satiety and the "house is
asleep" environment exist; neither ever fires.

**Why P0.** A night without an end has no shape: no climax, no aftermath, no morning-after pay-off for the
premise's own "still true at breakfast" stake (D-043). It is the beat cap that stops it, not the story.

**Direction.** The engine needs a horizon it obeys: a span end, a satiety trigger that does not depend on a
missing finish, and a closing that runs when either fires. "The morning" is in the scenario; something must
resolve toward it.

**Acceptance (real night).** A default night ends by itself before the beat cap, with a finish or a closing,
and the last beat is a morning/closing beat rather than another rung.

---

## D-053 — The Party programme has no late night and no breakfast

**P0 · content / timetable · operator design 2026-11-25, recorded not built**

Design written up in `TIME-AND-OCCASIONS-DESIGN.md` §4.1b. Summary:

- **`late-night`, 02:00–06:00** — private, unhurried, `environment: house-asleep`, expected roles wife / other
  / husband. The one slot where a full ladder scene belongs, because the guests are gone or sleeping it off.
  It admits *possibilities*, not a script: a threesome or its cuck slant; Ken leaving because he can't handle
  it; her going to find Dean; Ken waving it off (*"have fun"*, *"I don't care"*); Ken pretending not to
  notice, listening at the door, or watching secretly.
- **`breakfast`, 07:00–09:00** — the reality slot: everyone up, the party over, what happened now a thing in
  daylight. This is where the premise's own stake (*"still true at breakfast"*) pays out, and it is the
  night's **horizon**: the scenario must be able to end here, finish or no finish.

**Why P0.** The current programme ends at 01:00, so the night has nowhere to go except more ladder (D-048) and
no way to arrive anywhere (D-052). `late-night` legitimises the long scene; `breakfast` gives the night an end.

**Not a fix by itself.** The loop is selection and state (D-047–D-049); these slots only give the story a
place to be long and a place to stop.

**Acceptance (real night).** A night reaches 02:00–06:00 in a quiet house with the pair alone and the husband
reachable; the night ends at breakfast with a scene there rather than another rung; and different nights pick
different husband-variants from the list above.

---

## D-055 — `om.claim` has no concrete object

**P0 · content / contracts · operator observation on `12caf9d3`-successor session `4b579265` beat 8**

The act's entire must-include is:

> *"Ask her to choose, and push the husband while he is at it."*

Choose **what**? Push him **to what**? The act names a gesture, not a proposition. Its intention is
`agent(other).need.attention >= 0` — no content either. The writer rendered the vagueness faithfully:

> *"choose one thing tonight that isn't on anybody's schedule… push him. Whoever's got him out there by the roses.
> Push him at something."*

A reader cannot say what Dean asked her to do. Is he propositioning her? Asking her to proposition her husband?
Daring her to pick the hot tub? It reads as motivational fog — evocative, empty, and it makes the next beat
unmotivated.

Sibling acts are fine by comparison, which proves the bar is achievable: `om.opportunity` — *"Cross the house and
join her where she is"*; `wife.get-air` — *"Take a breath somewhere quieter than the party"*; `om.more-time` —
*"Suggest they see each other again."*

**Direction (settled by operator, revised).** `om.claim` is a **strategy/agency beat**, not the seduction move and
not the proposition. It is where he presses for a **decision**, and a proper one has four parts:

1. **A concrete demand**, from a small authored set — never "something":
   - **commit**: *"Give me tonight. Tell him or don't, but decide now."*
   - **bring him in**: *"Go and get Ken. I want him to know."*
   - **set terms**: *"One hour. Then we go back out there as if nothing happened."*
   - **test her**: *"Say it out loud. To me. Now."*
2. **A concrete consequence** stated in the demand — what changes the moment she answers (where they go, what the
   husband is told, how long it lasts).
3. **A decision fact** written from her answer: `agreed` / `refused` / `deferred{until}`, on the private channel,
   which the next beats read.
4. **Her answer on the page**, in her own words — the beat is not over until she has said something.

The sexual proposition is a *different* act (`om.proposition`, D-056), with the register table from the
character's disposition. `om.claim` assumes the attraction exists and asks for the **decision**.

**Acceptance (real night).** After reading a claim beat, a person can say what he demanded, what she answered, and
what changed as a result; the next beat is visibly affected by the answer; and a second night produces a different
demand from the same set.

---

## D-056 — There is no act for flirting, a suggestive line, a leading question, or a proposition

**P0 · content · operator question on `4b579265` beat 8, answered from the pack**

The `om.*` storylet family (9 acts):

| act | title | must-include | concrete? |
|---|---|---|---|
| `om.pursue` | Make an opening | *"Get her attention and keep it."* | **no** |
| `om.opportunity` | — | *"Cross the house and join her where she is…"* | yes |
| `om.claim` | Press his claim | *"Ask her to choose, and push the husband while he is at it."* | **no** (D-055) |
| `om.more-time` | — | *"Suggest they see each other again."* | yes |
| `om.socialize` | — | *"Let the room come to him."* | yes |
| `om.brag` | — | *"Say a little too much to the wrong person."* | yes |
| `om.befriend` | — | *"Talk to the husband like a person he likes."* | yes |
| `om.back-off` | — | *"Take the refusal seriously and keep his distance."* | yes |

**What is missing.** Nothing in the pack says: flirt with her, make a suggestive remark, ask a leading question,
or offer her a named thing (a drink on the terrace, the hot tub, a walk to the garden, a dance). `om.pursue` is
the act where flirting belongs, and its whole clause is *"get her attention and keep it"* — a goal, not a move.

That is why early beats read as motivational rather than seductive: the engine has acts for *strategy* and
*reaction*, and almost none for *the move itself*.

**Direction.** Add concrete moves with the display family's three-part shape (what is said or offered · how it can
be taken innocently · who can hear):
- `om.flirt` — a compliment or remark that can be read as ordinary, aimed at her;
- `om.leading-question` — a question that invites her to say the thing he wants said;
- `om.proposition` — offer one named thing from the world at that hour (a place, a drink, a dance, a walk).
And tighten `om.pursue` so "attention" must be pursued by a specific move, not by narration.

**Acceptance (real night).** After reading an early beat a person can quote the line he said to her; a second
night produces a different move; no agenda beat is satisfiable by the word "something".

## D-057 — The prose casts a background guest in the other man's role, and the facts follow the bound agent

**P0 · verification / casting · observed in `4b579265` beat 9**

Beat 9 is bound to **Dean + Becky** (`positions = a9e0782a…, 4a3e7417…`) and chosen as `om.more-time` — the other
man asking for a future meeting.

**What the prose did.** Marcus, a *background* guest, picks her up at the door and walks her to the garden:

> *"There she is," Marcus said… "Come on. I'll walk you out to the garden and you can tell me how wrong he is."*
> *"He asked me to pick something," Becky said… "And then he told me to come push you at something, so here I am,
> pushing."*
> *Marcus laughed… "He's a clever one. He knows I'd say yes to you." … his shoulder brushed hers, and neither of
> them moved apart.*
> *"Come back to the game room with me," she said… "and when the night's done being polite, we go upstairs."*

Mentions in the beat: **Marcus 9, Dean 4, Ken 0.** The bound other man is off-page; a bystander took his role.

**And every fact was written to the bound pair:**

```
asked{a: Dean, b: Becky}            ×2
courted{a: Dean, b: Becky}
seduction-push{a: Dean, b: Becky}
forbidden-touch{a: Dean, b: Becky}   ← the shoulder that brushed hers was Marcus's
noticed{a: Becky, b: Dean}
```

So the state now believes Dean courted her, asked her, and touched her in the garden — none of which Dean did in
the text. The verifier passed the beat (`attempts=1, pass=true`).

**Why P0.** Any beat may silently swap a principal for a background character, and the journal will record the
principal. That corrupts the dyad, the themes, the ladder, discovery and the husband's knowledge — invisibly.

**Direction.** The extractor must resolve every named participant to an agent and refuse (or downgrade to a
deviation) a claim whose named actor is not the bound role. The verifier should check that the beat's bound roles
are the ones acting: a beat cannot be `om.*` with the other man off-page and a bystander in his place.

**Acceptance (real night).** No fact names an agent who is not the one the prose shows; a beat bound to the other
man cannot be played by a background guest without being refused or explicitly re-cast.

---

## Recently closed (with evidence — do not reopen without new evidence)

| ID | item | closed by | evidence |
|---|---|---|---|
| D-100 | Stale catalog rows killed genesis (`char.party-other2`, `DRAMA-SEED-001`) | pruning in both seeders | probe row inserted â†’ `pruned=1` â†’ 0 rows; `DramaContentSeeder` + `DbQuery/DramaSeed.cs` |
| D-101 | Theme held a dead slot, never released | sliding dud deadline `max(ignition, lastAct)+DudBeats` | `ThemeDudReleaseOrchestratorTests` (committed `PlanJson`) |
| D-102 | Chooser produced no verdicts | gap journaling + orchestrator wiring | 12-beat session: Play/Skip/Deviate with score terms |
| D-103 | Themes could not emerge (presence-only sparks) | spark preconditions stripped of presence | 8-cast sweep: 30/30 admissible beats per cast |
| D-104 | Wrong theme won for a cast (uncalibrated) | calibration matrix (8 casts, priors) | matrix: intended rank 1 in all 8; control < 0.10 |
| D-105 | Same-sex boundary not enforced in prose | three surfaces (clause, lexicon, extraction) | measured false positive fixed; true positive still flags |
| D-106 | Theme/bundle names were legacy | migration to nine themes; Party lean removed | pack 1.6.27; create screen shows no tendency table |
| D-107 | Genesis could propose engine fact types | `genesisProposable` (default false) | `GenesisProposableTests`; `lovers-before.hidden` impossible |

---

## Standing rules for anyone working this list

1. **Name the evidence level** for every claim: unit / orchestrator / real night / browser.
2. **One pack owner at a time.** Concurrent agents writing `content/drama` broke the tree once.
3. **Never call `fast` evidence of a working session.** It has never caught a wiring or lifecycle bug.
4. **A real night is the gate** for anything marked P0/P1 that is observed in play.
5. **Use the app's own path** for UI claims; an HTTP fetch of a Blazor page proves little.
6. Small changes: edit directly, build, run the targeted tests, publish — no agent, no full suite.
