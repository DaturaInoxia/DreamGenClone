# HOLISTIC STATE — 2026-11-29

**How to use this page (read this first, then follow the rule for the job):**

1. **Orientation — always.** §1–§3 first: what is in flight, and therefore what is currently *unproven*. This is the
   fastest way not to re-diagnose a fixed item or trust an unlanded one.
2. **Diagnosing an issue — this page, then the item.** Find the id in §4. If it is closed, the item's evidence says
   why: do not re-open it without new evidence. If it is open, read the item's section in `DRAMA-BACKLOG.md` — that is
   where the evidence lives (session id, test, file). This page gives priority, not proof.
3. **Analysing a prose — the session is the authority.** Read the journal/render first; use this page only to know
   what has already been diagnosed. A night can contradict this page (it is a snapshot); when it does, the night wins
   and the page gets corrected.
4. **Implementing a work item — the item's handoff and its code sites first** (`D122-ACT-CHAIN-HANDOFF.md`,
   `D123-ACTS-HANDOFF.md`, or the item's section), then this page for order and dependencies. Do not implement from
   this page: it carries no specification.
5. **Never cite this page as evidence.** Cite the session id, the test name or the file line. This page is an index.
6. **When anything lands, update it in the same pass** — the item *and* §2/§4 here. An index that is not re-stamped
   becomes the next stale document, which is exactly the problem it exists to solve.

**One entry point.** Everything else in this folder is evidence for a line below. If a fact here disagrees with an
older document, this page is newer and wins; the older document is still the evidence.

---

## 1. Where the system stands in one paragraph

The engine runs end to end: sessions, prose, extraction, facts, journals, the web app, 2,145 orchestrator/unit tests
green. The **act chain** — the sex-ladder the whole product depends on — is the one thing that has never worked
through a night: acts repeated, failed on the rung check, and after the latest work stopped advancing at all. The
cause of the "stops advancing" was found and fixed at the root (a duplicated code extraction returning a digit), and
a night is playing to prove it. Everything else — the husband's awareness, the theme variety, the length, the role
state — is downstream of that chain and is organised below.

---

## 2. What landed this week (code + content)

| change | what it does | where | status |
|---|---|---|---|
| **D-123 A — mechanics clause** | acts carry a structured `mechanics` (hands/body/sound/response/pacing/stop) composed into the clause | `Storylet.Mechanics`, `ContractBuilder.MechanicsClause` | landed, 29 acts carry it |
| **D-123 A — bodies block** | `BODIES IN THIS SCENE` from the character profile, in words | `CharacterBodyProjection`, `DramaPromptBuilder` | landed |
| **D-123 A — stop point** | `stop-at-act` / `finish-in-act`, `endsEncounter`, narrow verifier suppression | `ContractBuilder`, `DeterministicVerifier`, `StateCommitter` | landed |
| **D-122 1.1 — act ceiling** | the heat ceiling and style text now come from the act's own code, not the plan's band | `ActRungs.CeilingOf`, orchestrator | landed |
| **Register split** | style register from the code **family** (1x/2x/3x…), ceiling from the code number | `ActRegisters` | landed |
| **D-122 4 — rung earned** | a failed beat writes no `intimacy-step`; `CommitInput.Verified` | `StateCommitter` | landed |
| **D-122 5 — monotonic ladder** | next act is exactly the next code; a finish closes the scene; 1x opens it | `LadderPolicy`, `LadderGate` | landed, gate wired |
| **the gate's code (lead)** | `IntimacyCode` returned only the digit, so every act was denied "anchor 1c, expected 1d". Now delegates to `ActRungs.CodeOf` | `StoryletSelector` | **fixed 2026-11-29, tests 67/67** |
| **D-131 — first-time guard** | `not exists(fact('finish'))` on `fling.first-time` | content | landed |
| **D-132 — test debt** | retired ladder fixtures moved to `Tests/Fixtures/retired-storylets`, scoped quarantine list | tests | 2145 pass / 79 skipped |
| **D-133 — act bands** | truncated to 1..5 mechanically | content | placeholder, not authored |
| **D-142 — act in progress (spec v2, operator choice (a))** | a new `ActSituation` kind (facade/brief/private/open, actBudget/finishAllowed/privacyFloor); the kind derived per beat from journal facts; `act-in-progress`/`act-closed` engine records with I-17 provenance; the contract suppresses the act's "one act per beat" rule while an act is open and replaces it with a continuity clause (named for the pair, soft for the husband, dressed by the place); the selector promotes the matching finish once the kind's budget is spent (`BudgetFinishBonus` ×4.5 with the ceiling term, exempt from the reservation once per scene, journaled) | `ActSituation`, `ActSituationDerivation`, `ActContinuity`, `SceneBrief`/`SceneBriefBuilder`, `ContractBuilder`, `StoryletSelector`, `SceneBoundary`, `DramaStepCatalog`; pack `drama-core@1.7.0` | landed 2026-11-29 — unit 13/13, orchestrator 1/1 on the real pack, night `368f2886` derives all four kinds; **the brief/private acceptance waits on act selection (D-139/D-140)** |

### Late 2026-11-29 — D-142 landed, then the act chain was made to START (two more fixes, two nights)

- **D-142 (spec v2, operator choice (a))** is in: a new `ActSituation` kind (facade/brief/private/open with
  actBudget/finishAllowed/privacyFloor), the per-beat kind derivation from journal facts, `act-in-progress`/`act-closed`
  as engine-written state with I-17 provenance, the contract's suppression of "one act per beat" while an act is open
  (continuity clause named for the pair, soft for the husband, dressed by the place), and the selector's act-budget
  promotion (×4.5 with the ceiling term, exempt from the reservation once per scene, journaled). Evidence: unit 15/15,
  real-pack orchestrator 1/1 (the record is written, closed `escalated`, and the next contract carries the clause), pack
  `drama-core@1.7.0`. The brief-path eligibility audit ran FIRST and is now a dated artifact: only the four
  `finish.*.her` variants are reachable in a brief; his-finishes are accepted as unreachable (his readiness gate is 80.0
  for the seeded Dean).
- **The first night exposed the real bug (session `368f2886`, 40 beats):** the kind derivation ran on every beat
  (facade 17, brief 4, private 8, open 6) and **no act was played all night** — 29 act candidates on every beat, eligible on
  one, *drawable* on none. The journal's own failure strings named the cause: `thread:exposure` and
  `theme:reserved:public-facade` excluded the ladder, and no scene can open without a first act.
- **The fix (three parts):** the thread pass and the live theme's act reservation may not exclude an eligible escalation
  beat **while no scene is open** (the bootstrap; in-scene precedence is unchanged and the theme sweeps still pass);
  the act record is now written at the commit and **gated on the rung** (an act whose prose did not earn its `intimacy-step`
  writes no record); `SceneBoundary` closes the act `finished` when the step's own `finish` fact says so.
- **Two nights prove the chain now runs.** `316170b2` (40 beats): 15 act/finish beats, 12 rungs, **3 `finish.grinding`
  beats**. `0a8b2607` (40 beats, final build): 8 act beats, 5 rungs, **2 finishes** (both finish-in-act). Records
  correct across scenes 1–5 (`escalated`, `finished`, `separated`, `scene-closed`).
- **Named, not fixed:** three act beats still earn no rung; the writer over-performs (`ladderRungOutrun`, 7 attempts on
  some beats) — D-122 change 3's territory; and the night's slip-away was never superseded, so the kind stayed `brief`
  for 22 beats (the return beat is not reachable for that long — a content item).


### Late 2026-11-29 — two root fixes landed by the lead

- **`IntimacyCode` returned only the digit** (`"1"` instead of `"1d"`), so every act was denied "anchor 1c, expected
  1d". It now delegates to `ActRungs.CodeOf` — one derivation, not two.
- **D-139 — the ladder has holes** (2c, 4a, 4b and 4d are in the 32-code order but no act carries them). A strict
  next-code rule dead-ends in the first hole. The policy now advances to the **next implemented code** (forward only,
  never backwards, never a repeat, may cross a hole); the gate supplies the implemented set from the candidate
  universe. Test: `LadderPolicyTests.TheNextImplementedCode_CrossesTheLadderHoles` — 55/55 green with the selector and
  ceiling suites.

**What that means for the running night:** it is the first night on a build where the gate is fed a real code and the
ladder can cross its holes. If it still stalls, the next suspect is eligibility, not the ladder.

### 2026-11-30 — D-145: a prose move undid the gather (live session `2ba96e0f`)

A live web session (24 beats, head step 23) fired two acts and then stalled: `act.bare-skin` `2a` at step 7, `act.neck`
`1d` at step 22, and `fling.first-time` at step 23 rendered but wrote no rung and no `act-closed`.

The cause was not the ladder. `world.gather-back` wrote `gathered(wife, other, husband)` and placed the pair in the
living room (stage-0 moves in the `moves` delta), then the **prose's presence facts** moved the wife, the husband and two
guests to the game room and left the other man behind. The journal asserted a gather the location map denied;
`together(wife, other)` is location equality, so all 30 act candidates were refused `preconditions` for **13 consecutive
beats** (9-21), and `DramaCastIsolated` logged him "alone ... for 12 beat(s)".

**Landed:** `GatheredIntegrity` + `StateCommitter` stage 1d — a presence move that takes an agent a same-step `gathered`
fact names out of the room the beat already placed the group in is dropped (`DRAMA-GATH-001`), the same shape as
`MovementIntegrity`; authored `move()` effects are untouched, and the guard only arms when the beat gathered them first.
Unit 7/7, `HusbandApproachTests` 5/5 (two earlier drafts regressed it 3/5 and were rejected); night unproven.

**Refuted, recorded so nobody re-chases it:** at step 23 the theme reservation was *not* a defect. `reservation: honoured`
with `actIds = [fling.aftermath, fling.first-time]` means a theme act was drawable and drawn (`picked=false`); the ladder's
0 drawable is the theme outranking it by design. Whether a theme act that cannot end an encounter may outrank the ladder
inside an open encounter is an operator decision.

## 3. What is in flight (do not assume it works)

1. **The acceptance night** — running now (`tools/acceptance-night.ps1 -Seed 51 -MaxSteps 40`, log
   `artifacts/analysis/acceptance-after-1d-fix.log`). It decides whether the act chain climbs. **Until it is read,
   the chain is unproven.**
2. **`lovers-before` effect** — the fact that stops `fling.first-time` repeating. Adding it crashes the harness before
   the journal opens; cause unknown; reverted. The fix must be captured from process stderr.
3. **D-137 — prompt voice** — the scene prompt prints every agent's state in a feminine voice under "HER STATE RIGHT
   NOW" (*"she is cold to it"* for Ken). Approved, not started.
4. **F-003 routes** — perception propensities that ignore perceptiveness/attentiveness; the scene render not seeing the
   genesis preset. Approved in principle, not started.
5. **D-136 — role-state parity** — the engine's live state channel is the wife's (539/108/122 storylets; 446 vs 62
   arousal writers). Large; decomposed into D-136a–d; not started.

## 4. The backlog, organised

**Closed and verified (do not re-open without new evidence):** D-004, D-021, D-022, D-025, D-027, D-028, D-030, D-033,
D-034, D-039, D-045, D-047, D-049, D-055, D-056, D-057, D-060, D-062, D-063, D-064, D-065, D-067, D-073, D-100,
D-114, D-116. **Withdrawn:** D-072, D-089, D-120. **Deferred:** D-075.

**P0 — the act chain and the state it depends on**

| id | item | state |
|---|---|---|
| D-122 | act beats fail and repeat: ceiling/advance/relocation/verifier | ceiling + register + rung + ladder landed; **relocation clause still fires in the right room; "advance" still in the style directive** |
| D-123 | act detail + bodies | A/B landed; **Part C (finishes) ruled: fallback + bodies sentence, no 12 rewrites** |
| D-121 | a finish must end the encounter | partly in (`endsEncounter`), act gate not |
| D-145 | a prose move undid a same-step gather, so `together(wife, other)` was false for 13 beats and 0 of 30 acts were eligible (session `2ba96e0f`) | prose-move guard landed 2026-11-30, unit 7/7 + `HusbandApproachTests` 5/5; **night unproven** |
| D-146 | `finish-locations` (the move catalog) was designed and authored, then bypassed by twelve per-act finish beats with a hard-coded place rotation | move catalog wired 2026-11-30 (two renderers, engine-written `finish` fact, her limits + dominance override); per-act beats deleted, pack `1.8.1`; **night unproven**, old-model tests still to migrate |
| D-130 | a clause demands a witness nobody bound | open |
| D-131 | first-time fires twice | guard in; `lovers-before` blocked by the crash |
| D-083 | rung sequence no repeat/no skip | policy landed; night unproven |
| D-108 | theme ignites into an empty room | open |
| D-124 + D-090 | husband's stance flips with no transition | open (F-003 files the evidence) |
| D-117 | knowing confront on an oblivious husband | open |
| D-118 | consent fork lost after a spoken desire for both | open |
| D-119 | a character in the room not on the page | open |
| D-128 | acts play but write no `betrayal-act` | open |
| D-138 | `discovery.someone-notices` has no checks | open |
| D-137 | state printed in the wrong voice | open, approved |

**P0 — integrity**

| D-040 | failed beats are published (41 in three sessions) | open |
| D-042 | `world.arrival` always eligible | open |
| D-074 | heat ceiling from the plan rung (same as D-122 1.1) | fixed by the ceiling change; confirm on a night |
| D-132 | ladder test debt | 63/64, one red quarantined with a reason |
| D-135 | garment continuity as Drama session state (D-134's wardrobe sibling; operator scope expanded 2026-11-30 to the production studio, state of dress, garment hints, invented garments) | plan authored 2026-11-30 (`D135-WARDROBE-STATE-PLAN.md`), all six rulings taken (§10 RULING LOG), decision-complete; awaiting go-ahead; no code touched |

**P1 — quality, verify on new sessions:** D-005, D-006, D-009, D-023, D-038, D-050, D-051, D-061, D-076, D-079,
D-082, D-086, D-091, D-112, D-113, D-115, D-125, D-126, D-127, D-129, D-133, D-136.

**P2/P3 — features or later:** D-008, D-012, D-013, D-014, D-020, D-031, D-037, D-043, D-058, D-060, D-066, D-069,
D-073, D-081, D-088, D-101–D-107 (implementer's own rows).

**Needs a night (test matrix):** `NEEDS-A-NIGHT-MATRIX.md` — 16 rows, 7 proven, 8 inconclusive (condition gaps), 1
blocked by D-129. Rows 3/10/13/16 must re-run after the act-chain build.

**Housekeeping:** the backlog now contains ~10 duplicate/obsolete rows (D-059, D-068, D-070, D-071, D-076–D-079 appear
twice; D-003 is re-scoped as not-a-defect). Archive them on the next pass so the open count is real.

## 5. Document map (what to read, in what order)

| document | role |
|---|---|
| **HOLISTIC-STATE-2026-11-29.md** (this) | the entry point; status, priorities, plan |
| `DRAMA-BACKLOG.md` | the item ledger; every item has evidence and a section |
| `NEEDS-A-NIGHT-MATRIX.md` | the 16 things that can only be proven by a night |
| `D122-ACT-CHAIN-HANDOFF.md`, `D123-ACTS-HANDOFF.md` | the two recent implementation briefs (what was asked and why) |
| `F-003-preset-rendering.md`, `F-014-role-state-asymmetry.md` | the two new analyses: husband preset/noticing; wife-only state |
| **`CHARACTER-DRIVEN-OUTCOMES-PLAN.md`** | **the all-cast program (operator-accepted 2026-11-29)**: the goal in the operator's words, the binding decision protocol, phases A–G, the DECISION QUEUE, the RULING LOG — read before scheduling any Wave 2/3 item |
| `SESSION-45bbdd2b-PASS6.md`, `SESSION-a0be8977-PASS4.md` | beat-by-beat prose analysis of two nights; the source of many items |
| `THEME-MODEL.md`, `OM-FAMILY-DESIGN.md`, `TIME-SYSTEM-DESIGN.md` | design references |
| `D064-AFFECT-EROSION-HANDOFF.md`, `D063-*` | the affect and claim-modes designs |
| `VERIFICATION-LOG.md` | the log of every verification (long; search by item) |
| `ISSUES.md` | the older drift ledger; superseded by the backlog for items, still useful for the 2026-11-08 genesis/themes history |
| `REMEDIATION-PLAN.md` | historical programme plan; superseded by this page |

## 6. The validation plan for the new sessions

**Per session, in this order — and only this order, because each step depends on the one above:**

1. **Does the act chain climb?** Read the `intimacy-step` codes in beat order. Pass = strictly increasing, no repeat,
   no backwards step, within a scene. Fail = the same code twice, or a lower code after a higher one.
2. **Does a beat pass on the first attempt?** Read `VerificationJson.attempts`. Pass = one attempt with `pass=true` for
   act beats. Fail = 3–4 attempts or `pass=false` published.
3. **Does the prose deliver the act?** Read one act beat's prose against its code and the register: is the act named
   and performed, with the bodies from the profile (*"long and thick… both hands and still not cover it"*)?
4. **Does a finish end the encounter?** After a `finish`, no act until a new scene-open; the aftermath is next.
5. **Is the husband a person?** His state exists in the prompt (his own arousal/tension, not hers); his stance does not
   flip without a beat; he does not "forget" what he saw.
6. **Are the themes varied?** Two themes ignite in a night, not one; a display uses the other man as the audience.
7. **Is the prose the right length?** Within the tempo band, and the band is printed in the prompt.

**What to record per session:** the id, the beat table (act → code → attempts → pass), the rung sequence, the themes
ignited, and the three worst prose lines. That becomes the next verification log entry.

## 7. The plan after the commit

**Wave 1 — prove the chain (this week).**
1. Read the running night. If the chain climbs: D-122/D-083/D-074 are proven; close them.
2. If it fails: the failure names an act code; trace the gate's input (the extraction is now single-sourced).
3. Land **D-121** (finish closes the encounter) and **D-130** (witness clause only when bound).
4. Capture the `lovers-before` crash from process stderr, then land **D-131**.

**Wave 2 — make the people real.**
5. **D-137** (prompt voice/attribution), then **F-003 routes 1–2** (perception propensities from perceptiveness +
   attentiveness; falls-flat explains away in the preset's voice).
6. **D-124 + D-090** (stance as state) and **D-117** (gate the knowing confront).
7. **D-118** (consent fork), **D-119** (present character on the page), **D-128** (betrayal-act facts), **D-138**
   (discovery needs a check).

**Wave 2/3 are scheduled by `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` (operator-accepted 2026-11-29).** That plan expands
"make the people real" to the whole cast (wife / husband / other man / second other man), adds the divergence
instruments, and carries the operator DECISION QUEUE — agents present its options (pros/cons, outcome language)
before starting any step, and its RULING LOG binds once ruled. **The queue was ruled the same day** (O-CD-4..O-CD-8:
binding calibration-first gate; hard wife-first freeze; raise the click distribution; enable the second man as
Phase E once C1–C4 land; audit all six funnels trial-gated). DQ-4 (opening freshness) keeps its current by-design
ruling. The plan's §7 SESSION LOG is the cross-session resume point — every program session reads its tail, starts
at its **Next:** line, and appends its own entry in the same pass (not logged = not done).

**Wave 3 — the quality pass.**
8. **D-050** (identical openings), **D-038** (`"the next room"`), **D-061** (takes-no-part false positive), **D-091**
   (phrase false positive), **D-126** (arousal pinned at 100), **D-113** (length band printed), **D-125** (cast the
   watcher), **D-127** (background POV).
9. **D-136a** (state writes in the 41 acts/finishes), then **D-136c** (affect parity), then D-136b/d.
10. Re-run the needs-a-night matrix rows 1/3/5/10/12/13 on the fixed build; close or itemise each.

**Wave 4 — hygiene.** Archive the duplicate rows, keep D-132's quarantine shrinking, and re-read this page each week.

---

## 8. The honest risks

- **The chain may still not climb** after the gate fix — the night will say. The next suspect is the *anchor* (a scene
  whose recorded code is stale) or an act's eligibility (a 1x act may not be eligible in the room).
- **`lovers-before` has an unexplained crash** — until it is understood, `first-time` can repeat.
- **The act prose may read tame** after the ceiling clamp (D-123's caveat): the register split mitigates it; a night
  decides.
- **The state asymmetry (D-136) is the deepest item** — until it lands, the husband is described, not alive.

### 2026-11-30 — operator ruling B landed: the Asset Manager is the single author of a Drama place (D-134)

The D-134 split authority (asset prose vs authored-setup affordances/owner role, the `9373e52d` garden teleport) is
dismantled. The projector reads the six affordances and the owner role from the asset row (shared affordance rule set,
fail-fast by node name); the S2-19 authored-place gate is gone, so sub-rooms project with no setup authoring;
`SceneAssets` gained the seven affordance columns (Location Studio edits them); the pack's `ScenarioSetup.locations[]`
is drama-only only (both shipped setups now `[]`), with the arena/presence place checks moved into the projection; a
one-time idempotent DbQuery migration valued the 18 linked rows (sub-rooms inherited their nearest complete ancestor);
the pack regenerated as `drama-core@1.9.0` with a new `pack-manifest` harness command replacing the hand-maintained
manifest. Evidence: `DramaLocationsProjectorTests` 9/9, converter/validator/B168 tests green, solution 0 errors, dev DB
rows verified. **Open:** the content-test migration to the projected-setup pattern (~35 test files read the pack setup
or create snapshot-less sessions — ~40 failures; helper `DramaPartyAssets` is built and the failing files are listed in
D-134's update); the D-146 session's in-flight finish-model migration shares the same suite with its own reds; the
in-session set-dressing decision (D-134 fix part 3) is still an operator call. Full record: DRAMA-BACKLOG D-134,
DRAMA-LOCATION-BRIDGE-PLAN §13.
### 2026-11-30 (late) - live-night read of the ruling-B build: mechanics green, one content defect filed (D-147)

Session `5e926fee-e0b8-4352-b5a0-fe5284f0b898` (created on the new build, pack 1.9.0 at creation): all 12 places in the
projected map (bunkies included), every prompt carries the right ## PLACE (id, asset prose, present cast), moves commit,
the ladder records its rungs (1c, 2e, 1d, 4c, 3a, 2e across four scenes - cross-scene repeats are allowed), the
facade slips the pair to the garden and the ladder stays there (privacy 90 suppresses `private-if-needed`, by design).
The operator-reported defect at step 4 - a living-room door and lock the place does not have - is the `brief.slip-away`
family staging where the pair are while its authored must-include orders a departure; the writer invented the door.
Filed as D-147 with three fix options (engine-authored destination, reworded contract, or accept-by-design). Also
noted: the concurrent D-146 session reseeded the pack to `drama-core@1.8.4` after the ruling-B 1.9.0 build - its note
at the backlog tail is the current pack lineage.
### 2026-11-30 (latest) - D-147 landed: slip-away is an engine-authored move

The operator ruled "do 1": `brief.slip-away` declares `relocation: "private-if-needed"` and its must-include no longer
names corridor/stair/garden, so the plan resolves the destination, carries the arrival and composes the relocation
clause - the writer never needs to invent a door (the step-4 defect in session `5e926fee`). `return-composed` and
`hide-mark` unchanged (they fire on co-presence with the husband). Pack regenerated + reseeded `drama-core@1.9.1`
(`upgraded=1`); the running build already carries the relocation machinery, so no restart is needed for new sessions.
`ThemeFocusActTests` + `RelocationTests` 54/54; the night acceptance is still due.