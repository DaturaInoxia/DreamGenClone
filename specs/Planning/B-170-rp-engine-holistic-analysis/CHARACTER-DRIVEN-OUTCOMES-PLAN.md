# CHARACTER-DRIVEN OUTCOMES — the all-cast program plan

| Field | Value |
|---|---|
| Status | **Phases B–F landed 2026-12-01 (pack `drama-core@1.9.9`, 707 entries). G1 ran 2026-12-01 (four live flips + the operator's base night); its readings replaced the arc-shaped acceptance with a property rubric and exposed four gaps (page-level why, both POVs, thin aftermath, personality not choosing the response). The work continues in `EROTIC-ARC-PLAN.md` (5 phases, awaiting the operator's go on Phase 1).** Rulings O-CD-1..O-CD-12 recorded in §5; DQ-4 keeps its standing by-design ruling. |
| Authority | Directs WHAT is built next and HOW agents propose it. Does not amend ARCHITECTURE-V2 (accepted, unchanged) or any invariant; it expands HOLISTIC-STATE Wave 2 ("make the people real") into the all-cast program. |
| Operator direction | 2026-11-29 conversation: goal text §1, decision protocol §2 (O-CD-1..O-CD-3 in §5). |
| Discovery | Wired through `AGENTS.md` (job row + documents table), `.github/instructions/drama-engine.instructions.md` (§ at end), and `HOLISTIC-STATE-2026-11-29.md` §5/§7. |
| Maintenance | §6. Amend only by operator ruling, recorded in §5's RULING LOG. |

---

## 1. The goal (the operator's words, 2026-11-29)

> "Sessions are determined by the characters' stats and each character is a full actor on its own. Sessions should
> generate different outcomes based on minor variations in the characters — the more the variation in the character,
> the more the story session will be different."

> "I have provided the specs and the expected outcomes. I should only need to intervene to make choices: the agent
> presents the options, pros and cons, so I can make an informed choice. I do not know the inner details of the
> system, only what I want as an outcome."

This restates the founding intent the binding documents already carry: the B-170 epic README's operator goal
(*"runs are varied and surprising even with identical inputs"* — retrievable via
`git show 2d692335:specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) and its Part 4 nine dislikes;
B-193 README §1 (*"every character is an actor"*; *"this is where the different outcomes come from"*);
ARCHITECTURE-V2 §4's dislikes→mechanisms table; and D-064's recorded goal (*"different characters should behave
differently based on their stats"*). **No new architecture is required.** This program closes the gap between that
intent and the build.

## 2. The decision protocol (BINDING on every agent doing this work)

1. **The operator decides; agents propose.** Every design choice inside this program is presented to the operator
   as options with pros/cons and a recommendation, written in **outcome language** (what changes in the nights),
   not implementation language. Never decide a design direction for the operator; never pick a value and call it
   done (AGENTS.md "No guessing").
2. **Check §5 first.** Before asking anything, read the RULING LOG; never re-present a ruled question. When the
   operator rules, record it in the RULING LOG (date + choice + one-line consequence) in the same pass.
3. **The first session of any step opens with the queue.** Present the open DECISION QUEUE items relevant to the
   step, take the rulings, then execute the ruled plan end-to-end — the approved plan is the approval unit; stop
   only for a scope change, a destructive mutation the plan does not cover, or a blocker.
4. **Calibration before structure** (RULED, O-CD-4 — in force): any proposal that adds a beat-shaping rule — a
   reservation, a budget, a monotonic command, a forced beat class — must name the **measured defect** it fixes
   (session id), show **why character calibration cannot hold that line instead**, and cite the divergence tests
   (Phase B) as proof it does not flatten profile-driven variety.
5. **Evidence, always.** Every claim cites a session id, test name, or file line. The drama-engine working protocol
   (P1–P9 in `.github/instructions/drama-engine.instructions.md`) applies to all of this program.
6. **Every step ends green and re-stamped.** Tests pass; the step's line in §4, the HOLISTIC-STATE page, and the
   backlog item are updated **in the same pass**. New items take the next free D-number; never renumber.

## 3. Where the system stands against the goal (2026-11-29, evidence)

| finding | evidence |
|---|---|
| The skeleton honors the goal and is proven: salience is per-agent stat-driven CEL; same seed replays identically; different seeds diverge; two wife profiles diverge by beat 2 | `ProfileDrivenDivergenceTests` (green, re-run 2026-11-29), `NoScriptChecksTests` NS5/NS6 |
| The wife is the only full actor: 446 arousal writers for her vs 62 (other man) and 2 (husband sex.*); every agent's mood rendered in her feminine voice | `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` probes; D-136 splits; D-137 open |
| The husband's noticing is decided by seeded checks that do not read his stats ("the preset said aware; the check said does-not-notice"); stance flips unmarked | `docs/drama-code-analysis/findings/F-003-preset-rendering.md`; D-124/D-090/D-117 open |
| Mid-scene act choice is rule-decided, not people-decided: the next act is exactly the next code; every 3rd beat mandates an escalation class | `LadderPolicy` (D-122/D-139); `StoryletSelector.EscalationReservationEveryBeats` |
| Divergence is carried by check branches, not selection; no test measures that bigger stat deltas produce bigger story deltas | `ProfileDrivenDivergenceTests`' own caveat; no dose–response test exists |
| The pair "click" is compressed: 63.5% of 200 seeds dealt a weak hand; High attraction unreachable (best 44.62/100) | `GEN-W02-DEAD-HAND-MEASUREMENT.md` |
| The other man is half-wired: 10 `om.*` presets + 15 origin types seeded + pursuit partially read, but **zero storylets read origin**; entanglement has no dimension and no readers; discretion has no leak beats | greps 2026-11-29; `OM-FAMILY-DESIGN.md` |
| Identical openings across replays | ruled BY DESIGN 2026-11-29 (`F-012`); reopenable as an explicit request (DQ-4) |

## 4. The program (phases, steps, acceptance)

Lanes: **W** wife · **H** husband · **OM** other man · **+1** second other man. Every ⚙️ step is agent work with a
plan + operator go-ahead (the repo's RP-engine change gate); each ends tests-green and re-stamped (rule 6).

### Phase A — rulings (operator only; see the DECISION QUEUE, §5)

A1 = DQ-1 (repair rule — RULED, O-CD-4) · A2 = DQ-2 (freeze — RULED, O-CD-5) · A3 = instruments scheduled P0 (in force).

### Phase B — instruments (one session; tests + read-only audits; no behavior changes)

- **B1 ⚙️ W dose–response test** — extend `ProfileDrivenDivergenceTests`: three profiles ordered by stat distance
  assert monotonically growing divergence, **plus a mid-scene variant** (the funnels' territory, which no test
  currently covers). Acceptance: red/green baseline recorded.
  — **landed 2026-12-01.** Two instruments (opening beats; mid-scene beats — every profile inside an encounter past its
  opening), three shipped wife profiles per window ordered by the MEASURED L1 distance between their accepted starting
  dimensions, one seed, real pack + orchestrator, D-134 projected setup. The measure has two halves: changed beats
  (monotone but SATURATED — 5/6 then 5/6 opening, 4/4 then 4/4 mid-scene) and END-STATE distance (strictly growing —
  613.9 → 1172.5 opening, 492.3 → 995.7 mid-scene). Baseline: `B1-DIVERGENCE-BASELINE.md`; tests green 4/4 in the
  class. **Reading: the funnel-flattening hypothesis is not visible on this seed** (mid-scene divergence is not lower
  than opening divergence); the mid-scene window is 4 beats because the profiles' encounters start at different beats.
  B2/B3 (H/OM divergence) not started.
- **B2 ⚙️ H divergence test** — `husband.oblivious` vs `husband.observer`, same seed, assert *noticing outcomes*
  diverge. Expected red today; it is F-003's acceptance bar.
  — **landed 2026-12-01, red as expected (instrument; quarantine).** Two tests in `ProfileDrivenDivergenceTests`: the
  measurement (green — the presets really are 75 points apart on BOTH perceptiveness and attentiveness, `sexself.low-libido`
  held for both, and it prints the channel) and the quarantined acceptance (oblivious must fall flat, observer must not).
  `husband.watchful` is pinned on the first ordinary beat through the operator's steer pick because it is not selected
  naturally in 20 beats for either profile. Measured on seed `20261118`, pack `drama-core@1.9.1`: perceptiveness/
  attentiveness 10/10 vs 85/85, libido 20 on both, **the identical propensity (0.2000 vs 0.2000), the identical draw
  0.4422, the identical branch `falls-flat`** — the shipped check reads `sex.libido` only (F-003 Point 2). Baseline:
  `B2-HUSBAND-DIVERGENCE-BASELINE.md`; class 5 passed / 1 skipped / 0 failed. The `Skip` reason is the measured red; **C2
  removes it and the body becomes the acceptance**.
- **B3 ⚙️ OM divergence test** — `om.nice-guy` vs `om.dominant`, same seed, assert the beats **he initiates**
  diverge. Partial-green today; the reds name his wiring gaps.
  — **landed 2026-12-01: mechanism green, behaviour red (quarantine).** `OtherManDivergence_MeasuresHisChannel` (green)
  proves his own checks move with his own character at the same state: `om.flirt`/`om.pursue` **0.4818 → 0.2901**,
  `om.claim` **0.60 → 0.925** (assertiveness 30 → 87.5, selfRegard 60 → 92.5, libido 50 held for both).
  `OtherManDivergence_HisOwnBeatsDiverge` is QUARANTINED: on seed `20261118` the two men initiated the **IDENTICAL**
  sequence (`om.brag:falls-flat | om.flirt:lands | om.pursue:lands | om.proposition:falls-flat`, steps 5/6/7/18) — the
  same draws landed the same branches, and selection does not read his dims. That is B3's "partial-green": the odds
  move, the story does not. Baseline: `B3-OM-DIVERGENCE-BASELINE.md` (B4's audit explains which dimensions are unwired);
  C5 removes the Skip.
- **B4 ⚙️ OM wiring audit** (read-only) — one table: for origin, entanglement, discretion, pursuit, persistence —
  which storylets read each. Scopes C5.
  — **landed 2026-12-01 (`B4-OM-WIRING-AUDIT.md`).** Measured (pack `drama-core@1.9.1`, 288 storylets): **origin — 0
  storylet readers** (it is a genesis label only, 15 `OriginType`s); **entanglement — no dimension and no references**
  (89 `DimensionDefinition`s, none named it); **discretion — 6 readers, none for the other man** (4 wife, 2 husband);
  **pursuit — 9 readers (7 `other`, 2 `other2`) + 1 writer, all interest/eligibility, never his own `om.*` checks**;
  **persistence — 1 reader** (`rival.withdraws`, `other2`, interest only). His *personality* is not unwired: his `om.*`
  checks read assertiveness/conscience/impulseControl/selfRegard/libido.
- **B5 ⚙️ +1 casting check** (read-only) — can a scenario cast `other2` today (the pool rule and rival/compete beats
  exist); does genesis draw a second man's preset/origin/click independently. Scopes Phase E.
  — **landed 2026-12-01 (`B5-SECOND-OTHER-MAN-CHECK.md`).** **Yes at the engine level**: `DramaRoles` pools `other`/
  `other2`/… by cast order and leaves unbound slots ineligible; `rival.one-ups`/`rival.withdraws` author `other2`
  slots; `MultiOtherMenCompleteTests` and the `PacingAcceptanceTests.WithSecondOtherMan` fixture cast a second man.
  Genesis draws **per cast member** (`BuildAgents` iterates `Setup.Cast`) and **per declared pair** (dyads from
  `Setup.Pairs`: preset, origin, click all independent). **No shipped scenario casts one** (Party and Campground each
  have one other man), so Phase E is content/scenario authoring + rivalry content + group naming, not engine work.
- **B6 ⚙️ divergence column in the night protocol** — `NEEDS-A-NIGHT-MATRIX.md` + HOLISTIC-STATE §6: every
  acceptance night runs twice, one preset flip. Apply first to the in-flight D-142 night.
  — **landed 2026-12-01.** `NEEDS-A-NIGHT-MATRIX.md` gained the "divergence column" section (run A vs run B, same
  seed, one `--{wife,husband,other,other2}-personality` flip; record the first differing beat, the differing beats and
  what moved — or `identical`, which is a finding) and the reporting format; HOLISTIC-STATE §6 gained the same overlay
  plus step 8. The D-142 nights (`368f2886`, `0a8b2607`) predate it; **the next acceptance night is the first to carry
  it**. No night has run under it yet.

### Phase C — parity wave (H and OM may run as parallel sessions; C1 → C2 → C3 ordered)

- **C1 ⚙️ D-137** — mood lines per agent, that agent's voice, named. Unblocks C2–C5.
  — **landed 2026-12-01.** `AffectMood` now emits one named line per bound agent, in the voice the role declares: the role→sex
  mapping moved to the role authority (`DramaRoles.SexOf`) and the verification surface (`BoundarySexes.OfRole`) delegates to
  it, so the prompt and the same-sex matcher cannot disagree. Masculine bands for the husband and every other man (`hard`,
  not `wet`), feminine for the wife (unchanged text), and a pronoun-free neutral form for a background extra. The scene
  prompt's heading is now `STATE RIGHT NOW` (was `HER STATE RIGHT NOW`). Evidence: `D137MoodVoiceTests` 7/7 including one real
  step's scene prompt (`ken: He is …`, `becky: She is …`, `dean: He is …`, every line named), `AffectMoodTests` +
  `DramaScenePromptBuilderTests` green (28/28 in the set), prompt/step regression 33 passed with only the pre-existing D-134
  `PrologueTests` reds; build 0 errors. **The prose effect is night-unproven** — the prompt is fixed, a night must show the
  writer using it.
- **C2 ⚙️ F-003 routes 1–2 (H)** — perception propensities read perceptiveness/attentiveness; the preset reaches the
  render. Acceptance: **B2 goes green.**
  — **landed 2026-12-01. B2 IS GREEN** (its quarantine removed; measured 0.1000 → `falls-flat` vs 0.8500 → `lands` at the
  same 0.4422 draw). Three parts, all at the SOURCE (P9): (1) the husband Perception beats whose derived propensity read
  `sex.libido` (`husband.watchful`, `husband.games`) now read the awareness pair — perceptiveness AND attentiveness —
  replacing that one term and keeping the event's others (`AgendaStoryletConverter` + `AgendaPropensityDerivation.Replacing`);
  (2) a husband's missed Perception contracts the explain-away instead of the flat null (`BranchWording`, scoped to the
  husband); (3) the scene render's PRESENT block names each present agent's genesis personality as authored voice
  (`DramaScenePromptBuilder`, §25-approved point 1). **Restored while landing:** `husband.confront`'s D-117 gate
  (`perceptiveness >= 40`) was applied in 2026-11-28 but LOST in the 11-30 pack regeneration (the converter never carried
  it) — it now lives at the converter, so a regeneration cannot drop it again. Pack regenerated from the converters +
  `pack-manifest`: **`drama-core@1.9.2`**, 704 entries, dev DB reseeded (`upgraded=5`). Evidence: B2 green;
  `C2NoticingContentTests` 4/4, `HusbandStancePresetTests` 6/6, `AgendaPropensityTests` responsive, scene-prompt preset
  line 2/2; `AgendaPropensityDerivationTests`' parity loop passes (its 3 reds are stale pre-existing pins — D-132).
  **New finding:** the same regeneration also dropped the stance-writing facts from `husband.confront`/`affair.near-miss`
  (`HusbandStanceCarryTests` 3 reds) — filed as **D-149** for C3.
- **C3 ⚙️ D-124 + D-090 (H)** — stance as monotonic state, no unmarked flips.
  — **landed 2026-12-01.** (1) The two stance-writing facts are back AT THE SOURCE (`AffairFlingActConverter` writes
  `suspects` on the near-miss's lands, `AgendaStoryletConverter` writes `confronts` on the confrontation's lands), which
  also closes **D-149**. (2) One reader/rule — `HusbandStance`: the stance is the newest fact (unaware until one is
  recorded), the knowledge ladder is `unaware < suspects < knows-and-ignores < confronts`, and a proposed value may not
  regress; participation stances sit off the ladder. (3) The commit boundary refuses a **prose-extracted** regression by
  name (`DRAMA-STANCE-001`) — the extraction is a model and the measured `b8141d12` flip (`refuses` → `unaware` with no
  beat in between) is exactly that; a beat's own authored stance effect is never filtered (that beat is the transition).
  (4) The scene prompt states it in D-137's style: `Ken's stance right now: unaware.` Pack **`drama-core@1.9.3`**
  (regenerated; dev DB reseeded, `upgraded=3`); the fact type's extraction hint now lists every value the model uses.
  Evidence: `HusbandStanceTests` 19/19, two new `StateCommitterTests` (regression refused, forward claim kept),
  `HusbandStanceCarryTests` **4/4** again, scene-prompt stance tests, C3 set 82/82, divergence class unchanged.
  **Night-unproven** (does the page follow the man); `knows-and-ignores`/`permits` still have no writers (D-136b).
- **C4 ⚙️ D-136a (H+OM)** — state writers for both in the 29 acts / 12 finishes. Acceptance: the F-014 writer-count
  probe shows 446/62/2 collapsing toward parity.
  — **verified 2026-12-01 (landed 2026-11-29; it survived both regenerations because it lives in the converters).** The
  probe is now EXECUTABLE (`WriterParityMeasurementTests`, 288 storylets): **wife 113 / other 58 / husband 18** arousal
  writers and **74 / 54 / 53** tension writers — F-014's **446 / 62 / 2** (≈7.2:1) has collapsed to **≈2:1** on the
  bound man and the husband now has his own channel; `D136HisStateTests` 2/2 (every act writes the counterpart's
  arousal/tension; both finish renderers charge both partners). The 5 `FinishWillingGateTests` reds are the pre-existing
  D-146 finish-model migration (`finish.manual.him` missing), not this step. Named remainder: the finish embedded in
  `act.penetrative.pounding` still does not read his readiness (D-136a's own follow-up note).
- **C5 ⚙️ OM wiring (D-136b scope, from B4)** — origin effects as catalog CEL on the 15 existing entries with
  storylet readers (a best friend and a random man are different nights); an entanglement dimension + expression
  beats (asks for more, possessive, pushes to take her away) feeding the arc basins that already exist;
  discretion/brag leak beats through the background cast; `om.*` family breadth per `OM-FAMILY-DESIGN.md`.
  Acceptance: **B3 fully green; an origin flip changes the night.**
  — **slice landed 2026-12-01.** (1) **B3 is GREEN**: the nice-guy and dominant other men now initiate DIFFERENT
  beats (12:om.befriend:falls-flat / 18:om.proposition:falls-flat vs 5:om.claim:lands / 12:om.brag:lands on seed
  20261118) because his own `om.*` interests read his own dims (assertiveness, pursuit, selfRegard, warmth) instead of
  the flat 8. (2) **The origin reaches the story**: the three guaranteed origin-seeded dyad dims (`familiarity`,
  `access`, `stakes`) and the husband-dyad `trust` now have content readers (`om.opportunity`/`om.flirt`/
  `om.proposition`/`om.befriend`), with a salience dose-response proven across opposite origin ends
  (`C5OriginWiringTests` 13/13). (3) **The discretion leak**: `om.brag`'s propensity now carries his discretion as one
  appended term (B4's "read by nothing he initiates"). Pack **`drama-core@1.9.4`**, dev DB reseeded. Evidence:
  `C5OriginWiringTests` 13/13, B3 green, B2 unchanged (0.1/0.85 on the same draw), B1's numbers moved (see its doc),
  the divergence class 8/8 with zero skips. **Remaining in C5's stated scope** (untouched): the entanglement dimension
  and its expression beats, the brag leak through the background cast, `om.*` family breadth per
  `OM-FAMILY-DESIGN`, and the origin flip at the NIGHT level (salience movement is unit evidence, not a night).
- **C6 ⚙️ D-136c → D-136b/d** — affect parity, his arcs, the CEL surface.
  — **parity verified 2026-12-01; D-136b authoring remains.** The erosion/appetite machinery was already written against
  `agent(self)` and `DriftApplier` binds it to EVERY agent, so the state erodes for the husband and the other man too;
  D-137 made the prompt state per-agent; the `om.*` interests (C5) and every storylet's intention strength read the
  INITIATOR's role. New `AffectParityTests` (3) pins it: no agent-owned drift rule names a role (or it would stop
  drifting for the men), every intention strength is `agent(<initiator>)` (231 storylets carry one), and the audit
  reports the gaps instead of hiding them — **57 storylets carry no intention at all** (a beat that cannot feed
  selection from anyone; D-136b's authoring), and **1** of 69 checks is a non-wife beat whose propensity reads
  `agent(wife)` (D-136d's CEL surface is otherwise clean). `D136HisStateTests` + the probe make the write side live.
  **Still open: D-136b** — authoring the husband's/other man's own arcs (~30-40 storylets) and the 57 missing
  intentions; **night unproven**.

### Phase D — calibration (parallel with C; content-only, never collides)

- **D1 ⚙️ GEN-W02 (RULED, O-CD-6 — raise the distribution)** — recalibrate attraction/compatibility amounts; **both dyad directions stay separate
  readable dials** (his→hers and hers→his; the 46 asymmetric seeds are a playable story shape, not a warning to
  hide). Acceptance: the 200-seed measurement re-run — High band reachable, weak-hand rate collapsed.
  — **acceptance MET 2026-12-01 on pack `drama-core@1.9.4`; no code or preset change was needed.** The re-run of
  `GenesisDeadHandMeasurementTests` (log `logs/d1-measure-0.log`) gives **0/200 dead hands** (was 127/200 = 63.5 %),
  checked-pair best **min 39.31 / median 70.04 / max 100** (was 5.25 / 32.18 / 44.62), bands **low 0 / mid 100 /
  high 100** (was 127 / 73 / 0) — High reachable, weak-hand rate zero. The accumulated preset/appeal and
  compatibility-rule changes since the 1.2.2 measurement already produced the distribution. A `+30` flat base was tried
  and **reverted**: it overshot to 99.5 % High and lifted the reserved wife out of Low (32.5 → 62.5), destroying the
  appetite gradient; the two dials stay separate (uninhibited wife her→him 88.45 High vs reserved 32.52 Low at the same
  man). Recorded in `GEN-W02-DEAD-HAND-MEASUREMENT.md` §Update 2026-12-01.

### Phase E — the second other man (+1) (RULED, O-CD-7 — enabled once C1–C4 land)

- **E1 ⚙️ casting + genesis enablement (from B5)** — a scenario declares two other men; genesis draws each man's
  — **blocked 2026-12-01 (D-150).** A principal cast member must be a legacy scenario character: the converter refuses `DRAMA-CFG-002` and the runtime `GEN-011`. The attempt (Marcus as a principal other + `char.marcus` + two pairs + proposal + pins) was measured and reverted cleanly; the pack is back to `drama-core@1.9.4` (hash `e914887a…`). Two options in D-150: (a) add the legacy `ScenarioCharacter` row (data migration, P9-faithful, recommended) or (b) extend `Scenario.Characters`/GEN-011 to pack-authored principals. **Operator decision; E2–E4 depend on it.**
  preset, origin, and click independently, and both dyads with her separately.
- **E2 ⚙️ rivalry dyad content** — widen `rival.*`/`compete.*`: the two men interact **independent of her** (status
  games, one-upping, tacit awareness); two different `om.*` presets must produce two different triangles.
- **E3 ⚙️ group-scene parity** — `group.*` beats name the acting pair (D-142 §9 already specifies this) and read
  each man's own stats.
- **E4 ⚙️ the +1 divergence test** — same seed, one other man vs two: the night diverges; flip the second man's
  preset: his initiated beats diverge. **Capstone: adding a person must change the world.**

### Phase F — funnel audit (RULED, O-CD-8 — all six, trial-gated; parallel; selector-side; one at a time)

- **F1 ⚙️** for each funnel — escalation reservation → ladder's "exactly the next code" (keep the no-repeat/
  no-backwards half) → theme act reservation → thread pricing → scene bands → D-142 budgets after its night lands:
  a mini-spec naming the **original measured defect**, re-run that night with the funnel softened, and **keep the
  funnel only if the defect returns**. Never remove by fiat (P8 — each removal is a design change with its own
  measured night).

### Phase G — the proof nights (after C2–C5, D1, E1–E3)

- **G1 ⚙️ the four-flip acceptance night (mechanism ruled, O-CD-10: hybrid — scripts run the four flips, the operator plays the base night in the app and reads all five)** — one base night, four reruns, each flipping exactly one thing:
  **W** preset (the trajectory must move) · **H** preset (the drama/knowledge must move) · **OM** preset (the
  stakes and the ending must move) · **+1** (the topology itself must move). Record all four divergence columns in
  `VERIFICATION-LOG.md` + HOLISTIC-STATE. **This table is the program's completion criterion**: one scenario,
  four different worlds, each true to its people.

## 5. DECISION QUEUE and RULING LOG

### RULING LOG (decided — binds all agents; never re-ask)

| id | date | ruling |
|---|---|---|
| O-CD-1 | 2026-11-29 | The goal text in §1 is the operator's direction for this program. |
| O-CD-2 | 2026-11-29 | Decision protocol adopted: agents propose options with pros/cons in outcome language; the operator chooses; rulings bind and are recorded here. |
| O-CD-3 | 2026-11-29 | This plan is the path of record for cast parity and variety; discoverability wired (AGENTS.md, drama-engine instructions, HOLISTIC-STATE). |
| O-CD-4 | 2026-11-29 | **DQ-1 ruled: binding calibration-first gate.** Any beat-shaping rule proposal must name its measured defect, show why character calibration cannot hold the line, and cite the divergence tests. Protocol rule 4 is in force. |
| O-CD-5 | 2026-11-29 | **DQ-2 ruled: hard wife-first freeze** until Phase C's parity items land; act-chain defect fixes exempt. |
| O-CD-6 | 2026-11-29 | **DQ-3 ruled: raise the attraction distribution** (GEN-W02 option d). D1 is approved as a content recalibration: pack version bump and genesis-test re-baselining in the same pass. |
| O-CD-7 | 2026-11-29 | **DQ-5 ruled: enable the second other man as Phase E once C1–C4 land.** |
| O-CD-8 | 2026-11-29 | **DQ-6 ruled: audit all six funnels, trial-gated** — each keeps its job only if its original measured defect returns without it. |
| O-CD-9 | 2026-12-01 | **F's scale corrected by the operator:** the audit needs only enough evidence to see each funnel works as designed — roughly **12 sessions total**, not per-funnel × per-arm sweeps of 120+. The operator will not hand-test personas; every claim must come from a structural check or an automated smoke, and a funnel is kept or softened only on that evidence. |
| O-CD-10 | 2026-12-01 | **G1 mechanism ruled: hybrid.** The lead prepares the five-night scripts + runbook and runs the four flip-nights (W/H/OM/+1) with live models; the operator plays the BASE night in the app (republished to the current build first); the operator reads all five. |
| O-CD-11 | 2026-12-01 | **One-suitor fixture pack ruled: build now, before the night** — G1's +1 column runs as designed (one man vs two men), and the two D-150-quarantined shaped tests come back green with it (D-150's recorded four steps; no JSON-seam retries). |
| O-CD-12 | 2026-12-01 | **Named residuals accepted:** B3 red (lever: E2 rivalry/pool content breadth) and the two quarantined shaped tests stand with their tracked levers — each closes on its lever, never by hiding. |

### DECISION QUEUE (ruled 2026-11-29 except DQ-4; the options and pros/cons below are the record of what was chosen)

**DQ-1 — the repair rule. RULED 2026-11-29 (O-CD-4): binding calibration-first gate.** *Outcome: when a night misbehaves, may the engine keep adding beat-shaping rules, or
must character calibration be tried first?* **(a) Binding calibration-first gate** [recommended] — pros: stops the
one drift pattern that quietly recreated "similar endings" inside scenes; cost: one extra spec pass when a funnel is
genuinely needed. (b) Advisory guidance only — flexible, but the drift habit continues. (c) No rule.

**DQ-2 — the wife-first freeze. RULED 2026-11-29 (O-CD-5): hard freeze until Phase C's parity items land; act-chain defect fixes exempt.** *Outcome: may new wife-only enhancements land before the husband/other-man
catch-up work closes?* **(a) Hard freeze until Phase C's parity items land; act-chain defect fixes exempt**
[recommended] — forces sequencing; the wife keeps every fix she needs to stay working. (b) Soft priority only —
history shows new wife polish wins scheduling fights.

**DQ-3 — the click calibration (GEN-W02). RULED 2026-11-29 (O-CD-6): raise the attraction distribution.** *Outcome: how often is a night dealt a pair that actually wants each
other?* (a) Leave as-is — 63.5% of seeds get a weak hand. (b) Fix the warning's scope only — cosmetic. (c)
Guarantee at least one mid-band pair via a repair draw — changes determinism/provenance rules. **(d) Raise the
attraction distribution (content recalibration)** [recommended] — the only option that makes strong click
reachable; costs a pack version bump and re-baselining the genesis tests.

**DQ-4 — opening freshness (F-012).** *Outcome: should replays of one scenario open with different scenery?* The
current ruling stands (identical **by design**, 2026-11-29 — replay determinism). Reopen as a seeded
prologue-rails design item after this program if variety still feels low. [recommended: keep for now.]

**DQ-5 — the second other man (+1). RULED 2026-11-29 (O-CD-7): enable as Phase E once C1–C4 land.** *Outcome: can a scenario field two rival other men?* **(a) Enable as Phase E
once C1–C4 land** [recommended] — the biggest new story shape; content cost is real but bounded by the existing
pool machinery and rival/compete beats. (b) Defer until single-man parity is fully proven — lower risk, delays the
unlimited-cast goal. (c) Out of scope for now.

**DQ-6 — funnel audit scope. RULED 2026-11-29 (O-CD-8): all six, trial-gated.** *Outcome: which beat-shaping rules get re-tested against character calibration?*
**(a) All six, trial-gated** [recommended] — each keeps its job only if its original defect returns without it.
(b) Only the two strongest suspects (escalation reservation; ladder's exact-next-code). (c) None until parity
lands.

## 6. The session protocol (BINDING — how work is logged and resumed)

**START — every session, before touching anything:**
1. Read `AGENTS.md`, then the newest `HOLISTIC-STATE-*.md` (§1–§3: what stands; what is in flight and therefore
   unproven).
2. For any cast-parity/variety work, read this plan in order: **§5 RULING LOG** (what is decided — never re-ask a
   ruled question), then the **tail of §7 SESSION LOG** (where the last session stopped), then the §4 step lines.
3. Do not trust an unproven claim from the last session's log: verify the evidence it cites (test name, night id,
   file line) before building on it. The night beats the page; the journal beats the memory.

**END — in the same pass, before reporting anything done:**
1. Append the session's entry to §7 SESSION LOG. **Not logged = not done** — no step is complete without its
   entry, and no claim in a report may exceed what the entry evidences.
2. Mark the landed step lines in §4 (`— landed <date>`).
3. Re-stamp HOLISTIC-STATE in the same pass: §2 (what landed), §3 (what is in flight / unproven), §4 (the item).
4. Update the touched `DRAMA-BACKLOG.md` items; new work items take the next free D-numbers, never renumber.
5. A session that stops **mid-step** — blocked, interrupted, or out of turn budget — still appends its entry, with
   the **Next:** line naming the exact resume point. The Next line is the hand-off contract; the next session
   starts there and does not re-derive the plan.
6. Tests green before the entry is written. A red test is a finding to log, not a step to mark done.

**Log entry format (append-only; one per session; newest last):**

```
### <date> · <harness/agent> · steps <ids>
- Done: <step> — <what landed>, evidence: <test name / night id / file line>.
- Unproven: <what is claimed but not yet evidenced — carried forward until proven>.
- Next: <the exact resume point for the next session>.
- Rulings needed: <queued items to present to the operator, or "none">.
```

**Maintenance (standing rules):**
- This plan is amended only by operator ruling, recorded in §5's RULING LOG.
- Pointers elsewhere (AGENTS.md, the drama-engine instructions, HOLISTIC-STATE) reference this file and never
  duplicate its content — one canonical source, no drift between copies.
- When Phase G is recorded, this plan's status becomes `done done` and HOLISTIC-STATE §1 gains one sentence:
  *same scenario, four flips, four different nights.*

## 7. SESSION LOG (append-only — the cross-session resume point)

### 2026-11-29 · Copilot chat session · plan creation + rulings
- Done: the drift audit and independent review that motivated this program (evidence: `F-014-role-state-asymmetry.md`,
  `F-003-preset-rendering.md`, `GEN-W02-DEAD-HAND-MEASUREMENT.md`, `LadderPolicy.cs`, and the divergence tests
  re-run green 2026-11-29: `ProfileDrivenDivergenceTests` 2/2, `NoScriptChecksTests.NS6`); this plan written and
  wired into `AGENTS.md`, `.github/instructions/drama-engine.instructions.md`, and HOLISTIC-STATE §5/§7; rulings
  O-CD-1..O-CD-8 recorded, the five operator choices taken via the decision queue the same day.
- Unproven: nothing in Phases B–G has started; every step's acceptance is untested. The concurrent D-142 landing
  (the `ActSituation` kind, `actsituation.*` entries, `D142EligibilityAuditTests`) was observed mid-flight in the
  working tree — that work owns its own log entries.
- Next: **Phase B, step B1** (the W dose–response test). No rulings required; B1–B6 may run as one session.
- Rulings needed: none — DQ-1/2/3/5/6 are ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps B1
- Done: **B1** — two dose–response instruments added to `ProfileDrivenDivergenceTests`:
  `DoseResponse_ThreeProfiles_MoreStatDistanceChangesMoreOfTheNight` (six opening beats) and
  `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` (24 beats, compared only on beats where every profile
  is inside an open encounter past its opening — measured window: beats 14–17). Three SHIPPED wife profiles per window
  ordered by the measured L1 distance between their accepted genesis dimension vectors (opening: asexual 0 / curious
  509.5 / nymphomaniac 1099.5; mid-scene: conflicted 0 / curious 297.5 / nymphomaniac 847.5), one seed (`20261118`),
  pack `drama-core@1.9.1`, real genesis + orchestrator with scripted prose. Measured baseline recorded in
  `B1-DIVERGENCE-BASELINE.md`: changed beats monotone but SATURATED (5/6 → 5/6 opening; 4/4 → 4/4 mid-scene), end-state
  distance strictly growing (613.9 → 1172.5; 492.3 → 995.7). The class was also migrated to the D-134 projected-setup
  pattern (`DramaPartyAssets` link + projection + `resolvedSetupJson`), which un-reddened its two existing tests
  (`DRAMA-CFG-002 … 'hallway' … declares no such location` before). Evidence: the class is green 4/4 with the detailed
  logger; `logs/b1-final-class.log`; build 0 errors.
- Unproven: one seed and scripted prose — the numbers say nothing about other seeds or prose variety; the mid-scene
  window is 4 beats and compares the same NIGHT beat, not the same in-scene depth; the changed-beat count cannot rank
  two already-diverged nights (only the end-state distance is graded); no funnel was varied, so nothing here shows any
  funnel is load-bearing (Phase F still owed). B2–B6 not started.
- Next: **Phase B, step B2** (the husband divergence test — `husband.oblivious` vs `husband.observer`, same seed,
  assert the noticing OUTCOMES diverge; expected red today, it is F-003's acceptance bar), then B3.
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps B2
- Done: **B2** — the husband divergence instrument in `ProfileDrivenDivergenceTests`
  (`HusbandDivergence_MeasuresTheNoticingChannel`, `HusbandDivergence_NoticingOutcomesDiverge`). Two husbands on one
  seed with `sexself.low-libido` held for both: `husband.oblivious` (perceptiveness/attentiveness 10/10) vs
  `husband.observer` (85/85). Because `husband.watchful` is not selected naturally in 20 beats for either profile, the
  noticing beat is PINNED on the first ordinary beat through the operator's steer pick, so both runs face the same beat
  at the same state and the same seeded draw. Measured (seed `20261118`, pack `drama-core@1.9.1`): the identical
  propensity **0.2000 vs 0.2000**, the identical draw **0.4422**, the identical branch **`falls-flat`** — the check is
  `clamp(agent(husband).sex.libido / 100, 0, 1)` and both sides pin libido 20, so the 75-point character difference
  never reaches the decision (F-003 Point 2). The acceptance assertion is QUARANTINED with that measured red as its
  `Skip` reason (oblivious must fall flat, observer must not); C2 removes the Skip and the body becomes the acceptance.
  Baseline: `B2-HUSBAND-DIVERGENCE-BASELINE.md`. Evidence: the class is **5 passed / 1 skipped / 0 failed** with the
  detailed logger (`logs/b2-final-class.log`); build 0 errors. Also in this pass: the fixture now pins any agent's
  profile (the wife for acceptance/B1, the husband for B2), and the stale F-003/F-014 pointers (AGENTS.md,
  HOLISTIC-STATE §5, README, this plan §3) now name `docs/drama-code-analysis/findings/`.
- Unproven: one seed and one pinned beat; the pinned beat holds the beat constant, so nothing here says whether the
  profiles would select the same beats naturally; `husband.games` is only REPORTED (its propensity moves 0.275 → 0.300
  via impulseControl, not awareness) and `affair.near-miss` already reads perceptiveness, so "every husband perception
  beat is blind" is not claimed; C2 not started.
- Next: **Phase B, step B3** (the OM divergence test — `om.nice-guy` vs `om.dominant`, same seed, assert the beats HE
  initiates diverge; partial-green today, the reds name his wiring gaps), then B4 (read-only OM wiring audit).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps B3–B6 (Phase B complete)
- Done: **B3** — the other-man divergence instrument. `OtherManDivergence_MeasuresHisChannel` (green): with only Dean's
  personality preset flipped (`om.nice-guy` vs `om.dominant`, `sexself.balanced` held, libido 50/50), his own checks
  respond — `om.flirt`/`om.pursue` **0.4818 → 0.2901**, `om.claim` **0.60 → 0.925**. `OtherManDivergence_HisOwnBeatsDiverge`
  is QUARANTINED red: on seed `20261118` the two men initiated the **identical** sequence
  (`om.brag:falls-flat | om.flirt:lands | om.pursue:lands | om.proposition:falls-flat`, steps 5/6/7/18) — the seeded
  draws never fell inside the propensity gaps, and selection does not read his dims (flat `om.*` interests, no `need.*`
  in his preset). Baseline `B3-OM-DIVERGENCE-BASELINE.md`. **B4** (read-only) — `B4-OM-WIRING-AUDIT.md`: origin has **0
  storylet readers** (genesis label only), entanglement **does not exist** (no dimension, no references), discretion has
  **0 readers for the other man** (6 for wife/husband), pursuit has **9 readers + 1 writer** but only in
  interest/eligibility, persistence has **1** (`rival.withdraws`, salience only). **B5** (read-only) —
  `B5-SECOND-OTHER-MAN-CHECK.md`: the engine already casts `other2` (pool/slot by cast order, unbound slots ineligible,
  `rival.*` authored for `other2`, `MultiOtherMenCompleteTests` + the `PacingAcceptanceTests` fixture), genesis draws
  preset/origin/click **per cast member and per declared pair**, and **no shipped scenario casts one** — Phase E is
  content, not capability. **B6** — `NEEDS-A-NIGHT-MATRIX.md` gained the divergence-column section and reporting format;
  HOLISTIC-STATE §6 gained the same overlay plus step 8: every acceptance night runs twice, same seed, one preset flip
  (`--{wife,husband,other,other2}-personality`), recording the first differing beat, the differing beats and what moved
  — or `identical`, a finding. The D-142 nights predate it; the next acceptance night carries it first. **Phase B is
  complete.** Evidence: the class is **6 passed / 2 skipped / 0 failed** with the detailed logger
  (`logs/b345-class.log`); build 0 errors.
- Unproven: B3's red is one seed and 20 beats — a different draw could flip a branch, so the measured statement is "the
  story did not move on this seed", not "it never can"; the fields B4 finds unwired (origin, entanglement, his
  discretion, persistence) have no reader at all, so no seed can move them. B4 is static and B5 is read-only: no night
  has yet bound `other2`, and no night has yet carried the divergence column. **C1–C6, D1, E, F, G are not started.**
- Next: **Phase C, step C1** (D-137 — each agent's state lines in that agent's voice, named; it unblocks C2–C5), then
  **C2** (F-003 routes 1–2, which removes B2's `Skip`), then C3 → C4 → C5 (which removes B3's `Skip`).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C1
- Done: **C1 (D-137)** — the prompt's mood lines are per-agent, named, and in that agent's own voice. `AffectMood` now has
  `Notes(state, bindings)` / `Line(agent)` / voice-aware band methods: masculine for the husband and every other man (the
  male bands say `hard`, never `wet`), feminine for the wife (text unchanged), and a pronoun-free neutral form for a role
  whose sex is undeclared (a background extra). The role→sex mapping moved to the role authority (`DramaRoles.SexOf`), and
  the verification surface (`BoundarySexes.OfRole`) now delegates to it, so the same-sex matcher and the prompt read one
  truth. The scene prompt's heading is `STATE RIGHT NOW` (it said `HER STATE RIGHT NOW` above lines about the husband and
  the other man); the orchestrator passes `AffectMood.Notes` so only BOUND agents are described, once each. Evidence:
  `D137MoodVoiceTests` 7/7 — including a real step through the orchestrator whose scene prompt carries `ken: He is …`,
  `becky: She is …`, `dean: He is …` with every line `"Name: …"` and no `HER` heading; `AffectMoodTests` +
  `DramaScenePromptBuilderTests` green (28/28 in the set); the prompt/step regression set 33 passed with only the
  pre-existing D-134 `PrologueTests` reds (13, all `DRAMA-CFG-002 … 'hallway' … declares no such location`); build 0
  errors.
- Unproven: **the prose effect is night-unproven** — the prompt now names and voices each person, but only a night shows the
  writer using it (the measured defect was a night's prose). The writer may still ignore the attribution; the divergence
  column (B6) and the D-137 row's own reading are the next check.
- Next: **Phase C, step C2** (F-003 routes 1–2: repoint the husband's Perception propensities at perceptiveness +
  attentiveness, make `falls-flat` render the preset's explain-away, gate `husband.interrupt-unaware`; acceptance: **B2's
  quarantine comes off and goes green**).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C2
- Done: **C2 (F-003 routes 1–2)** — the husband's noticing now reads his ABILITY to notice, and a miss renders.
  (1) **The propensity** (F-003 route 1, operator ruling: perceptiveness AND attentiveness, "both gate the draw"): a
  husband Perception beat whose derived propensity read the legacy desire predictor (`sex.libido`) replaces that ONE term
  with both awareness dimensions, keeping the event's others. Implemented as `EventPropensity.Replacing` +
  a documented, scoped rule in `AgendaStoryletConverter` (`husband.watchful` → awareness pair;
  `husband.games` → awareness pair + its existing impulseControl). (2) **The explain-away** (route 2a): a husband's
  missed Perception contracts "he explains it away - the small story he tells himself…", not the flat null
  (`BranchWording`, scoped so a wife's concealment keeps "the concealment holds"). (3) **The preset reaches the render**
  (§25 point 1): the scene prompt's PRESENT block now names each present agent's genesis PERSONALITY as authored voice
  ("Becky: Curious wife: …"), never the preset id, and is silent for an agent with no selection. Also restored at the
  source: **`husband.confront`'s D-117 gate** (`perceptiveness >= 40`), which had been applied on 2026-11-28 and LOST when
  the pack was regenerated on 11-30 (the converter never carried it). Pack regenerated exactly as P9 requires (convert
  into a temp dir, diff — only the 5 intended entries differed — copy, `pack-manifest`): **`drama-core@1.9.2`**, 704
  entries; dev DB reseeded (`upgraded=5`, `+1.9.1 → 1.9.2`). Evidence: **B2 goes green** — its `Skip` is gone and
  `HusbandDivergence_NoticingOutcomesDiverge` passes with the expected flip (oblivious 0.1000 falls flat / observer
  0.8500 lands at the same 0.4422 draw); `C2NoticingContentTests` 4/4, `HusbandStancePresetTests` 6/6,
  `AgendaPropensityTests` responsive, `DramaScenePromptBuilderTests` preset-line 2/2; `AgendaPropensityDerivationTests`'
  parity loop and the husband.watchful/games theory cases pass (the class's 3 reds are pre-existing stale pins, D-132).
  Build 0 errors.
- Unproven: the **prose effect** — the propensity and the contract are fixed and the prompt names the man, but only a
  night shows the writer rendering an oblivious miss as an explain-away rather than a null (and B6's divergence column is
  the way to read it). D-117's unaware-interruption acceptance is still placement-blocked (his co-location), unchanged.
  The `husband.games`/`socialize`/`drink` beats now carry the explain-away too and were not separately night-read.
- **Found while landing:** the same 11-30 regeneration also dropped the STANCE-writing facts from `husband.confront` and
  `affair.near-miss`, so `HusbandStanceCarryTests` is 3 reds at HEAD and after C2 (verified against `git show HEAD`).
  Filed as **D-149** for C3 (D-124/D-090 own the stance fix; the facts must come back through the converters, not the
  pack file).
- Next: **Phase C, step C3** (D-124 + D-090 — stance as monotonic state, no unmarked flips; now also restoring D-149's
  dropped stance facts at the source).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C3
- Done: **C3 (D-124 + D-090, closing D-149)** — the husband's stance is one monotonic state again.
  (1) **The writers, at the source:** `affair.near-miss` lands writes `husband-stance{suspects, prose, knownToWife}`
  (`AffairFlingActConverter`); `husband.confront` lands writes `{confronts}` (`AgendaStoryletConverter`). The 11-28 landing
  had put both only in the pack, so the 11-30 regeneration dropped them (D-149) — a regeneration can no longer lose them.
  (2) **One reader and one ladder:** `HusbandStance` — newest fact wins (unaware until one is recorded), knowledge ladder
  `unaware < suspects < knows-and-ignores < confronts`, participation stances off it, and `Regresses()` states the rule;
  `ClaimModeReadings` and the prompt both read it. (3) **No unmarked flips from the model:** the commit boundary refuses a
  prose-EXTRACTED stance that regresses (`DRAMA-STANCE-001`, the per-fact-claim shape): the claim is rejected by name, the
  prior stance stands, the step commits; the beat's own authored stance effect is never filtered. (4) **The prompt states
  it:** the scene PRESENT block carries `Ken's stance right now: unaware.` (D-137's named style) when he is in the scene.
  Pack **`drama-core@1.9.3`** (exactly the two storylets + the fact type changed; dev DB reseeded, `upgraded=3`); the
  `husband-stance` fact type's extraction hint now lists every value the engine uses (`knows-and-ignores`, `confronts`,
  `permits` were missing). Evidence: `HusbandStanceTests` 19/19; two new `StateCommitterTests` (a prose `suspects →
  unaware` refused with the state keeping `suspects`; a forward claim kept); `HusbandStanceCarryTests` **4/4** again (its
  three reds were D-149); scene-prompt stance tests 2/2; the C3 set **82/82**; the divergence class 7 passed / 1 skipped
  with B1/B3 numbers unchanged; build 0 errors.
- Unproven: **the night** — the state is recorded, guarded and stated, but only a night shows the page following the man
  (one stance at a time, no re-derived flip). `knows-and-ignores` and `permits` have guard entries but no beat records
  them yet (D-136b authoring). The extraction path that the new guard refuses has unit evidence, not a night's.
- Next: **Phase C, step C4** (D-136a — state writers for the husband and the other man in the 29 acts / 12 finishes;
  acceptance: the F-014 writer-count probe collapses 446/62/2 toward parity), then C5 (OM wiring; removes B3's quarantine).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C4
- Done: **C4 (D-136a)** verified end to end. D-136a had landed 2026-11-29 in the converters + content (all 29 acts write
  the counterpart's arousal/tension, both finish renderers charge both partners, 8 his-finishes read readiness) and it
  survived the pack regenerations because it is converter-emitted. **The F-014 probe is now an executable measurement**
  (`WriterParityMeasurementTests`): on 288 storylets the arousal writers are **wife 113 / other 58 / husband 18** and the
  tension writers **74 / 54 / 53** — the old **446 / 62 / 2** (≈7.2:1) is **≈2:1** on the bound man, and the husband has
  a real channel of his own. `D136HisStateTests` 2/2. Evidence log `logs/c4-tests.log`.
- Unproven: no night reads the new state back as prose (D-136c's per-agent feed is C6's job); the named follow-up (the
  finish embedded in `act.penetrative.pounding` does not read his readiness) remains open; the five `FinishWillingGateTests`
  reds are the pre-existing D-146 finish-model migration, untouched by this step.
- Next: **Phase C, step C5** (OM wiring — origin readers, the OM's own dims reaching his beats, the discretion leak,
  `om.*` breadth; acceptance: **B3 fully green; an origin flip changes the night**).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C5
- Done: **C5's wiring slice (B3 green)**. (1) Every `om.*` beat's interest now reads the OTHER MAN'S own dimensions
  (`om.opportunity`: pursuit+assertiveness, `om.flirt`: assertiveness+pursuit, `om.pursue`: pursuit+selfRegard,
  `om.claim`: assertiveness+selfRegard, `om.proposition`: pursuit, `om.befriend`: warmth, `om.back-off`: inverse
  assertiveness/pursuit), replacing the flat 8 — so his character changes WHICH beats he initiates. (2) The origin's
  three guaranteed dyad seeds + the husband-dyad trust now have readers: `om.opportunity`/`om.proposition` read
  `dyad(other, wife).familiarity`, `om.flirt` reads `.access`, `om.befriend` reads `dyad(other, husband).trust` — the
  "how they know each other" channel is live. (3) `om.brag`'s propensity carries `disposition.discretion` (one appended
  term under the derivation's mean rule) — the leak. Pack `drama-core@1.9.4` (converter-emitted for the agenda beats;
  the authored `om.flirt`/`om.proposition` interests were wired in place), dev DB reseeded.
- Evidence: **B3 green** — `OtherManDivergence_HisOwnBeatsDiverge` now passes with no skip: the two profiles initiate
  different sequences (nice-guy 12:om.befriend/18:om.proposition, dominant 5:om.claim:lands/12:om.brag:lands), while B2
  is unchanged (0.1000 falls-flat / 0.8500 lands at draw 0.4422) and the whole divergence class is 8/8 with **zero
  skips**. `C5OriginWiringTests` 13/13: every origin-seeded dim has a reader, every `om.*` beat reads his dims, the brag
  reads discretion, and the salience dose-response across opposite origin ends moves (opportunity/flirt/befriend up,
  back-off down). B1's opening end-state distances moved to 616.9 / 1188.46 (changed 5/5 of 6) and its mid-scene to
  458.6 / 993.42 (changed 4/4 of 4) — the om salience change is visible in every run, not only B3's.
- Unproven: the origin flip at the **night** level (a real session with two different origins — the salience movement is
  unit evidence, and the origin is still not pinnable in the harness); the entanglement dimension, the brag leak through
  the BACKGROUND cast, and `om.*` family breadth remain C5's open scope (see §4).
- Next: **Phase C, step C6** (D-136c affect parity → D-136b/d: every bound agent's state erodes, feeds selection and
  reaches the prompt in its own voice; acceptance: affect-parity tests green + a night).
- Rulings needed: none — DQ-1/2/3/5/6 remain ruled; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 · DeepSeek Harness (lead) · steps C6 + D1
- Done: **C6's parity half (D-136c verified) and D1's acceptance (GEN-W02 re-measured)**.
  - **C6:** the affect machinery was already parity-by-construction — every `DriftRule` with an Agent owner uses
    `agent(self)` and `DriftApplier.BindingsFor` binds it to EVERY agent, so the husband's and the other man's state
    erodes exactly like hers; D-137 made the prompt state per-agent; C5 gave the `om.*` interests his own dims. New
    `AffectParityTests` (3/3) pins the two halves that could regress (no role-named drift effect; every intention
    strength reads the INITIATOR's role — 231 storylets carry one) and REPORTS the audit instead of hiding it: **57
    storylets carry no intention at all** (D-136b's authoring gap) and **1 of 69 checks** is a non-wife beat reading
    `agent(wife)` (D-136d is otherwise clean).
  - **D1:** the 200-seed re-run on `drama-core@1.9.4` already meets the ruling: **0/200 dead hands** (63.5 % before),
    checked-pair best median **70.04**, max **100**, all 200 seeds Mid-or-High, **100/200 reach High**. No preset or
    formula change (a `+30` base was measured, overshot to 99.5 % High and broke the appetite gradient, and was
    reverted). Recorded in `GEN-W02-DEAD-HAND-MEASUREMENT.md`.
- Evidence: `AffectParityTests` 3/3; `GenesisDeadHandMeasurementTests` 4/4 with the table in `logs/d1-measure-0.log`;
  `C5OriginWiringTests`/`HusbandStanceTests`/`WriterParityMeasurementTests` unaffected (37/37 in the combined set).
- Unproven: no night has shown the husband's state eroding on the page (unit + probe only); D-136b's authoring (his own
  arcs, the 57 missing intentions) is open; D1's measurement is a report, not a night.
- Next: **Phase E, step E1** (the second other man — casting + genesis enablement, then E2 rivalry content, E3 group
  parity, E4 the test) and **Phase F** (the funnel audit). F is the first step that needs an operator decision: the
  trial-sweep budget (how many seeds × runs per funnel) — see the question this session raises.
- Rulings needed: **F's trial budget** (options presented in the session's closing message). Everything else in the
  ruling log still binds.

### 2026-12-01 · DeepSeek Harness (lead) · F/E handoff (operator correction recorded)
- Done: **O-CD-9 recorded** — F's audit is structural + a ~12-session automated smoke, not per-funnel × per-arm
  sweeps; the operator will not hand-test personas. The six funnel sites are located for the mini-spec: escalation
  reservation (`StoryletSelector.ReserveEscalation`, `Storylet.cs`, `SceneTableau.cs`), memory-ladder
  exactly-the-next-code (`LadderPolicy.cs`), theme act reservation (`StoryletSelector.cs:2055`,
  `ThemeIgnition.cs:416`), scene bands (`FrameBands.cs`, `PacingBudget.cs`), D-142 group budgets
  (`PacingBudget`/`SceneBrief`), and the thread-pricing site (no `ThreadPricing` symbol — it lives inside the
  selector's pricing, to be named in the mini-spec). Each mini-spec owes: the original measured defect, the gate,
  the holding test, and the 12-session smoke that exercises it.
- Next: **Phase F's mini-spec + smoke** (`F-FUNNEL-AUDIT.md`, one section per funnel, evidence-listed), then
  **E1** (the second other man: scenario casting + genesis draw per man), E2/E3/E4.
- Rulings needed: none — O-CD-9 covers F's scale; E was ruled at O-CD-7.

### 2026-12-01 (round 2) · DeepSeek Harness (lead) · F's mini-spec + E1's blocker
- Done: **F's mini-spec authored** (`F-FUNNEL-AUDIT.md`): all six funnels with their gate, their ORIGINAL measured defect
  quoted from the code's own note, the holding tests that are green today, and the operator's 12-session smoke plan
  (six funnels × permit/forbid, 6–10 beats each, deterministic harness — O-CD-9's scale). Structural verdict: all six
  gates present, none bypassed by content on `drama-core@1.9.4`, every defect held by a green named test — **keep all
  six**; no funnel is softened (that needs the measured night O-CD-8 requires).
- Blocked: **E1 (the second other man)** — attempted end to end and **filed as D-150**. Every content route fails by
  design: a principal cast member must be a legacy `<c>ScenarioCharacter</c>` row (`DRAMA-CFG-002` in
  `ScenarioSetupConverter.BuildCast`), and the runtime re-checks it (`GEN-011`, `DramaSessionCreation.LoadCastControls`).
  The full attempt (Marcus as a principal other, `char.marcus`, two extra pairs, proposal entries, test pins) was
  implemented, measured, and **reverted cleanly**: pack back to `drama-core@1.9.4` (hash `e914887a…`), 23 passed / 12
  pre-existing skips / 0 failed. D-150 carries the two options — (a) a legacy-scenario-character data migration
  (P9-faithful, recommended) or (b) extending `Scenario.Characters`/GEN-011 to pack-authored principals. **This is an
  operator decision, not an agent's**; E2–E4 depend on it.
- Evidence: `F-FUNNEL-AUDIT.md` (six sections, cited tests); `logs/e1-revert-tests2.log` (green after the revert);
  `logs/d1-measure-0.log` for D1's numbers.
- Next: the operator's choice on D-150 (a or b), then E1 again; F's 12-session smoke once E1 is in so the topology is
  final; then G1's four-flip night, which needs real sessions and the operator's eyes.
- Rulings needed: **D-150's option (a) or (b)**.

### 2026-12-01 (round 3) · DeepSeek Harness (lead) · the test-debt sweep
- Done: **the four standing red families are green** (neither was program logic — they were fixture debt and stale pins,
  and two of them had a real content consequence behind them):
  - `PrologueTests` **24/24** — the fixture seeds the Party's places (`PartySetupFixture`), and **B7's aspect removal is
    restored at the converter source** (the pack had two, the spec still four; a regeneration would have brought the
    `arrival`/`situation` clauses back and re-templated the opening). Pack `drama-core@1.9.5`.
  - `HusbandApproachTests` **5/5** — the same fixture supplies the seven places (all affordances + one private room), so
    the prologue at 'hallway' and the relocation resolve.
  - `FinishWillingGateTests` **3/3** — migrated to the two renderers (the D-146 model).
  - `AgendaPropensityDerivationTests` **12/12** — the keep-distance dimension order, the 0.6017 pin (its own comment
    already said 0.60167), the derived-check count 30 (only two acceptance-formula acts remain), and C5's `om.brag`
    discretion term in the rebuilt expectation.
- Evidence: `logs/prologue-tests3.log`, `logs/prop-deriv2.log`, the combined **44/44**, and the round-close regression
  `logs/round3-regression.log` — **82 passed / 0 failed / 12 pre-existing skips**, divergence class 8/8 included.
- Unproven: the B7 prologue content change is unit-level (the rendered prologue's two clauses are not night-read).
- Next: **still D-150's decision** (E1's blocker); then E1–E4, F's 12-session smoke, G1's four-flip night.
- Rulings needed: **D-150 option (a) or (b)** — the only thing E1–E4 wait on.

### 2026-12-01 (round 4) · DeepSeek Harness (lead) · E1 attempted with Sam; the fixture migration is the last mile
- Done: **D-150 is answered** — Sam is a proper Party character (`28d673b0-…`, role OtherMan, template `4684be8f-…`) that
  the 2026-11-24 correction removed from the *pack setup*, not from the system. E1 was implemented at the source:
  `char.sam`, Sam as the second principal suitor in the Party spec, his two origin pairs and start presence, the genesis
  proposal, the pins, pack `drama-core@1.9.6` (705 entries) and a seeded DB — the converters accepted it.
- Blocked at the last mile and **reverted to green**: with two suitors the shaped fixtures stop measuring what they were
  written for (B3's pinned comparison goes identical, `TogetherGateTests`/`ApproachSalienceTests` assert on one man's
  location, two legacy `MultiOtherMenCompleteTests` assertions still name the removed `char.party-other2`). That is a
  ~35-file fixture migration, not a content gap; the tree is back to `drama-core@1.9.5` (hash `b0d2704f…`) with no half
  state, and D-150's section now carries the four remaining steps (one-suitor seam for B1–B3, E4's +1 comparison, the
  shaped-fixture migration, the re-baseline).
- Evidence: `logs/e1s-blast*.log` (the blast radius measured, 28 → 6 → 3 as the fixtures were migrated and the revert
  landed), `pack.json` at `b0d2704f…`, the DB reseeded (`pruned=1`).
- Unproven: **no night has played Sam**; E4 does not exist yet; the two `MultiOtherMenCompleteTests` legacy reds and one
  `ApproachSalienceTests` fixture-affordance red remain (all named in D-150).
- Next: E1's four steps above, then E2–E4, F's 12-session smoke, G1.
- Rulings needed: none — Sam's decision settles D-150; the rest is fixture work.

### 2026-12-01 (rounds 4–7) · DeepSeek Harness (lead) · E1 landed with Sam; E4's second half green
- Done: **E1 — the second other man.** The operator's ruling ("Sam is the other character … the system has Becky, Ken,
  Dean, Sam") meant no data migration: Sam was already a proper Party character (`28d673b0-…`, role OtherMan, template
  `4684be8f-…`), removed from the *pack setup* by the 2026-11-24 correction. He is cast again at the source: `char.sam`,
  principal suitor, both open-origin pairs, start presence, the genesis proposal, the pins — pack **`drama-core@1.9.6`**
  (705 entries), DB seeded. Two-suitor topology: `MultiOtherMenCompleteTests` **9/9** (slot order Dean→Sam, own
  definitions, genesis draft both), `HusbandApproachTests` **5/5**, divergence **8/9**.
- Done: **E4's second half** — `SecondOtherManDivergence_HisOwnBeatsDiverge` flips Sam's own preset (om.nice-guy vs
  om.charmer, the two his definition allows) and compares the beats HE initiates, using the new per-beat initiator
  attribution; they differ. The +1 preset axis is measured.
- Named, not hidden: **B3 is red on the two-suitor topology** and it is E2's lever — flipping Dean's preset changes *which
  man acts*, so the pinned-man sequence can be empty in one run and the pair-level sequences cannot be compared on that
  seed; the pool/rivalry content is what turns the race into a choice. **Two shaped tests are quarantined with a reason**
  (`TogetherGateTests`, `ApproachSalienceTests`): the `FirstRunFixture` genesis double exhausts on the two-suitor Party;
  they must build through the `DramaPartyAssets` projection path the divergence tests use. E4's first half (one man vs
  two) needs the same one-suitor seam.
- Next: E4-first-half + the two shaped fixtures (one harness job), then **E2** (pool/rivalry content: `compete.*`/`rival.*`
  breadth, the two men interacting independent of her) and **E3** (group-scene parity), then **F** (the 12-session smoke),
  then **G1** (the four-flip night, operator-reviewed).
- Rulings needed: none.

### 2026-12-01 (rounds 8–11) · E2, E3 and E4 measured
- **E2 landed**: `rival.status` — the men interact independent of her (roles other2+other, no wife bound), writing
  `rival-status{a, b, what}`, read by `rival.one-ups`; five rivalry acts, eleven competition acts; pack `1.9.7`.
- **E3 landed**: group parity — six group beats now read the men's own stats (both men's arousal, the second man's
  pursuit, the men's mutual attraction in the watching act); **D-044's acceptance gate restored at the source** for
  `group.husband-joins` (the pack had lost it); pack `1.9.8`. `GroupCollectionCompleteTests` 10/10.
- **E4 measured**: second half green (`SecondOtherManDivergence_HisOwnBeatsDiverge` — flipping Sam's own preset changes
  his initiated beats); first half green at unit level (`E4_OneOtherManCannotReachTheOther2Acts_AndTwoCan` — the
  `other2` family is unreachable with one man, reachable with two). The night-level one-vs-two comparison still needs a
  scenario-level one-suitor fixture pack; every json-shaped seam was measured and reverted (D-150).
- **Left:** F's 12-session smoke (mini-spec authored) and **G1's four-flip night**, which needs real sessions and the
  operator. Known reds: B3 (the +1 lever, by design) and the two shaped tests quarantined with the D-150 reason.

### 2026-12-01 · Copilot chat session (plan maintainer) · completion review + the G1 rulings
- Done: the lead's completion report verified independently before the operator ruled — pack `drama-core@1.9.8`
  (707 entries, tonight 6:27 PM) confirmed; `VERIFICATION-LOG.md` §G1's deterministic table confirmed with its own
  live-session caveat; `F-FUNNEL-AUDIT.md` and D-150 confirmed; the divergence class re-run fresh in this session:
  **8 passed / 1 failed**, the failure being exactly the B3 red the report named (evidence: this session's
  `dotnet test --filter Divergence`, 3m04s). **O-CD-10/11/12 ruled by the operator** — hybrid night; fixture pack
  first; residuals accepted — and the Status header re-stamped to match reality. Note: the lead's closing round
  (F's smoke 100/2/0 + the G1 deterministic table) has its evidence in `F-FUNNEL-AUDIT.md` / `VERIFICATION-LOG.md`,
  but its §7 entry is owed by the lead's next pass — the trail above this line ends one round early.
- Unproven: the night — G1 stays open until the base night is played and the four flips run; nothing in this entry
  changes that.
- Next: the lead executes (1) the one-suitor fixture pack (D-150's four steps), (2) G1 prep — the five-night scripts +
  runbook, and the app republished to the 1.9.8 build so the operator's base night runs current bits, (3) the four
  flip-nights headlessly with live models, transcripts handed to the operator. The operator plays the base night in
  the app and reads all five; G1's entry then closes the plan.
- Rulings needed: none — O-CD-10/11/12 cover the night; DQ-4 keeps its standing by-design ruling.

### 2026-12-01 (round 13, O-CD-11 status) · the one-suitor fixture pack: first slice built, one layer still owed
- **Built:** `PartySetupFixture` rewritten as the one-suitor fixture (`SetupJsonAsync(db, scenarioId, oneSuitor)`) — the
  setup is edited as the engine's own `ScenarioSetup` object (places added, Sam removed from cast/pairs/presence) and
  serialized with `DramaJson`, never hand-edited json. The **divergence harness** gained the `oneSuitor` switch and E4's
  first half (`E4_OneOtherManVsTwo_PlayDifferentNights`) uses it.
- **Measured, and still owed:** the two shaped tests cannot yet take the one-suitor path, because the **store setup**
  (not `ResolvedSetupJson`) drives `LoadCastControls` at session creation (`GEN-011` when the store still casts Sam), and
  the store-level `SeedOneSuitorAsync` route then exhausts the scripted genesis double unless the proposal is trimmed to
  the two remaining pairs. Both are recorded, and the tests are re-quarantined with that sharper reason
  (`O-CD-11: one-suitor fixture needs store seeding + a two-pair genesis proposal`) rather than left red.
- **Next:** store-seeded one-suitor setup + a two-pair proposal in those two fixtures, then the un-quarantine; then the
  four live flips of O-CD-10 and the runbook.

### 2026-12-01 (O-CD-11) · F's smoke and the G1 deterministic table, appended as owed
- **F — the six funnels, measured:** the funnels' own holding-test classes run together: `SelectionAlternationTests`,
  `ThemeLivenessTests`, `SceneThreadTests`, `SceneFrameContentTests`, `LadderPolicyTests`,
  `D142ActSituationTests` + `D142EligibilityAuditTests` → **100 passed / 2 skipped / 0 failed**
  (`logs/f-funnel-evidence3.log`). The two skips are the D-146-superseded per-code finish audit (the renderers carry no
  per-act codes; the engine selects the move via `FinishMoveSelector`). Verdict: **keep all six** — every gate present,
  every forbid case blocks, nothing bypassed on `drama-core@1.9.8`.
- **G1 — the deterministic four-flip table recorded** in `VERIFICATION-LOG.md` §G1: seed `20261118`, real pack.
  - **W** GREEN: opening end-state 0 / 616.9 / 1188.46, changed 0 → 5/6 → 5/6; mid-scene 0 / 458.6 / 993.42, changed
    0 → 4/4 → 4/4.
  - **H** GREEN: `husband.watchful` 0.1000 vs 0.8500 at draw 0.4422 → `falls-flat` vs `lands` (`husband.games` 0.1833
    vs 0.7000).
  - **OM** mechanism GREEN (`om.flirt`/`om.pursue` 0.4818 → 0.2901; `om.claim` 0.60 → 0.925), **sequence RED** (B3; the
    +1 lever, accepted under O-CD-12).
  - **+1** GREEN at unit level (the `other2` family is unreachable with one man and reachable with two; flipping Sam's
    own preset changes his beats).
- **Owed for G1's night (O-CD-10):** the four live flip-nights and the operator's base night, then the five readings and
  the `done done` stamp.

### 2026-12-01 (O-CD-10, status) · app republished, runbook written, the four live flips pending
- **Done:** `helpers/publish-and-run.ps1` republished the app to the 1.9.8 build — release
  `artifacts/runtime/web/20261201-192150`, listening on **http://localhost:5199**; dev DB confirmed at
  `drama-core@1.9.8`, hash `508d6626…`, 707 entries. `G1-NIGHT-RUNBOOK.md` written: the five-night scripts
  (base = operator; W/H/OM = lead, one flip each; +1 = lead, one man vs two), what to read per night, transcript
  convention, and the runbook steps.
- **Pending:** the four live flip-nights need (a) a live-model run path (the app's own UI or a harness live client — not
  configured here), and (b) for the +1 night, the store-level one-suitor fixture layer (O-CD-11: store seeding + a
  two-pair genesis proposal; the two shaped tests and E4's one-vs-two test are quarantined with that reason).
- **The operator can play the base night now** at http://localhost:5199 and store it under `artifacts/nights/g1-base/`.

### 2026-12-01 (O-CD-10/11/12, night run) · the four flip nights ran live; the base night is the operator's
- **Ran live** (DeepSeek `deepseek-flash`, 0 LLM failures), each on its own DB copy, at the operator's seed
  **`3607989132087759282`**, 16 beats: **W** `5a696020…` (363 calls, ends `act.grind.naked`), **H** `889605d5…` (258,
  `act.neck`), **OM** `8790429a…` (190, `act.hand-brush`, Dean → `om.dominant`), **+1** `c480c633…` (252, `act.hold`,
  Dean + Sam). Artifacts and the five-night readings: `artifacts/nights/G1-READINGS.md` (+ `g1-*/run-0/report.json`).
- **Harness work that made it possible:** `--other-personality` added properly to `drama-create` (record param, parser
  case, runner preset edit); the +1 night required binding Sam **as the scenario's canonical drama character**
  (`28d673b0…`) in a DB copy — in the copy only, never the operator's DB.
- **Finding (night-level):** W/H/OM each changed the sequence and the ending, so a character flip changes the night. The
  **+1** night diverged too — but by **displacing the `om.*` family entirely** (0 of 16 beats, where the one-suitor nights
  had `om.proposition`/`om.claim`/`om.pursue`/`om.brag`). That is B3's red reproduced at night level and is precisely
  E2's lever (the pool/rivalry content must let the second man's presence reach the night without suppressing the first).
- **Owed:** the operator's read of the five (base `b08d5e8d…` + the four above); then the `done done` stamp.


### 2026-12-01 (D-153/D-154/D-156 pass, separate session) ? the B1 dose-response instruments went red between two full-suite runs - attribution evidence for the owning session
- **What this session changed** (approved by the operator, all landed): pack `drama-core@1.9.10` (D-154: both claim beats
  retire once `accepted` exists; `om.claim` binds the husband, non-rendering, so its placement now requires him in the
  room; the claim-mode theme flags read the journal; D-153: the extraction's every-walker relocation rule) and pack
  `1.9.11` (D-156: `stag.husband-offers`/`stag.wife-offers` ask HIM once the knowledge pair is made, his answer is a
  Commitment check on the other man, and `stag.watches`/`stag.joins`/`facilitate.arrange-to-watch`/`group.husband-joins`
  gate on his accepted `offer-answered` fact). Backlog D-153/D-154/D-156 carry the full evidence.
- **Red instruments** (green at the 02:04 baseline run, red at the 03:05 run):
  `DoseResponse_ThreeProfiles_MoreStatDistanceChangesMoreOfTheNight` ("bigger stat distance changed FEWER beats:
  base->middle 5/6, base->far 4/6") and `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` ("no shared
  mid-scene beat was reached in 24 ordinary beats").
- **Attribution evidence for the owning session to adjudicate:** BOTH failure sequences are pinned at
  `@s0b1` / "scene 0 beat 1 (facade)" repeating for dozens of beats in the base profile - a scene-identity/beat-numbering
  symptom, not a selection one. The tree ALSO moved between the two runs: the scene-identity work
  (`SceneBriefBuilder` `HasOpenScene`/`OpensScene`/`AftermathNote`, D-157/D-158) landed at ~02:39 (this session hit its
  mid-save build break), and run 3 compiled with it. This session's pack changes have no path into these nights: the two
  offer acts are ineligible in them (no `accepted`, no live stag theme), and `om.claim`'s eligibility in the party room
  is unchanged (the husband is present). The one residual channel this session cannot rule out from here is a
  pool-salience shift from `om.claim`'s new placement requirement at beats where the husband was elsewhere - re-run the
  instruments on a tree without the D-157/D-158 edits if the pinning symptom persists after that work stabilises.
- **Owed:** nothing from this session on the instruments; the night-level divergence program (G1 readings) is unaffected
  and already owed the operator's read.

### 2026-12-01 (night read, operator's catch) · the flips surface THROUGH the theme, not through the character's own beats
- **Observed by the operator:** the W night (wife `uninhibited`/`high-libido`) plays the **`humiliate.*` family** — the
  cuckold shape ("He tells her he wants it") — rather than a wife-driven night. Checked against the runs: W's beats are
  `humiliate.admit-it`, `humiliate.thank-him`, `humiliate.compare` plus the ladder; the base night (drawn presets) played
  `display.reach-up`, `publicfacade.slip-aside`, `cover.pair.take`, `brief.slip-away`, `brief.return-composed`,
  `finish.him`. The visible difference between base and W is therefore **which theme ignited**, not her own beats.
- **Mechanism (from the same reports):** the spark table's `wifeScore`/`husbandScore` per theme differ between runs, and
  theme ignition reserves the beat slot. So the personality flip reaches the page mostly by moving the *theme
  probabilities*; the per-character act reading (C5) is not what is carrying it at this scale.
- **Consequences recorded:** (1) the base-vs-flip comparison is not a clean single-variable test — base was drawn through
  the app path, flips through the harness path, and a harness control night at the same seed was started to separate
  path from flip; (2) the night-level evidence for "a character flip changes the night" is **theme-mediated**, which is
  weaker than the plan's intent and is a finding for E2/C5 follow-up (the character must reach the page in its OWN
  beats, not only by redirecting the theme slot).
- **Not claimed:** that the four flips prove character-driven variety at night level. The deterministic divergence suite
  is still the strongest evidence, and it measures propensity/selection, not prose.

### 2026-12-01 (G1, corrected baseline) · same seed, different characters: the creation PATH changes the draw
- **The harness control night** (same scenario, same seed `3607989132087759282`, no flags, harness path) drew
  **`wife.devoted` / low-libido, `om.charmer` / balanced, `husband.yielding` / low-libido** — while the operator's base
  night (same seed, app path) drew **`wife.uninhibited` / high-libido, `om.dominant` / high-libido, `husband.oblivious` /
  low-libido**. Same seed, different characters: the genesis draw depends on the creation path (the app projects asset
  places into the resolved setup; the harness uses the stored one), not on the seed alone.
- **Consequence for the earlier reading:** my W and OM flips pinned exactly what the operator's base had drawn (no-ops
  relative to the app base — the operator's catch) but were REAL changes relative to the harness control
  (`uninhibited` vs `devoted`, `dominant` vs `charmer`), as were H (`observer` vs `yielding`) and +1 (one man vs two).
  Both readings are true; the baseline was the error.
- **The correct G1 set is one path only:** harness control `1a9f76ad-da74-426d-a204-2d6952bbb86b` vs W `5a696020…`,
  H `889605d5…`, OM `8790429a…`, +1 `c480c633…` — all same path, same seed, exactly one pinned difference each.
- **The theme still dominates:** the app base (uninhibited wife) and the harness control (devoted wife) BOTH played the
  `humiliate.*` family — opposite wife presets, same cuckold content. That is the finding to act on (C5/E2): the
  character must reach the page in its own beats, not only by redirecting which theme wins.
- **Follow-up recorded:** the genesis draw's path-dependence is itself a defect-worthy finding (same seed should mean the
  same draw on any path) — logged for the backlog, not fixed here.

### 2026-12-01 (operator judgement) · the theme/ignition/storylet layer is called into question
- **Operator:** *"the whole theme and ignites and storylets is either not designed properly or not implemented properly."*
  Accepted as the session's finding. The night evidence supports it: with one live-theme slot and a held reservation, a
  full wife flip moved the spark score only `0.625 → 0.672`, and both the app base (uninhibited) and the harness control
  (devoted) played the same cuckold `humiliate.*` family. The character flip cannot reach the page when one theme owns the
  night.
- **Assessment written** (not a fix): `docs/drama-code-analysis/findings/THEME-IGNITION-ASSESSMENT.md` — what was measured,
  what looks like a design problem (single live slot, long reservation, `wifeScore × husbandScore`, curated families),
  what still needs a code read (the score formulas, the slot budget firing `slots-full` at beat 1 for 7/9 themes).
- **Options put to the operator** (outcome language, §5 protocol): A diagnose-then-rule (recommended); B open the night up
  (multi-theme live / capped reservation) and re-run the pair; C character-first beat pricing inside a family; D stop the
  character-variety program and treat themes as the variety mechanism.
- **Consequence for G1:** the four flips do **not** satisfy the acceptance criterion and are not recorded as passing. The
  theme pin (`--tendency` in the harness) was implemented to test option B's premise but the pair was stopped when the
  judgement landed, because the design question comes first.
- **Next action:** the operator rules A–D; then the chosen path is executed and the plan's status re-stamped.

### 2026-12-01 (A: diagnose) · the theme layer is implemented as designed; the DESIGN is the limit
- **Code read** (`SparkFormula.cs`, `ThemeIgnition.cs`, `StoryletSelector.cs`). Three corrections to my own assessment:
  (1) there are **two live slots** (`ThemeSlot.Dominant` / `Secondary`), so `slots-full` on 7 of 9 themes is the policy
  working, not a bug; (2) the **W × H product is deliberate** — the operator asked that neither side alone can produce a
  theme, and the tendency is a ±15% nudge ("never an enabler"), so a personality flip moving `0.625 → 0.672` is the
  construction, not a defect; (3) the **reservation + curated family** is the by-design "one beat reserved for the live
  theme" policy, so a night reads as that family.
- **Verdict:** implemented as designed; the design is what caps character-driven variety. Character still enters through
  each storylet's `Interest` CEL (the acting agent's dims price the candidates), but a family's beat set is small, so a
  flip has few alternatives — and the lottery usually picks the family anyway.
- **Proposal written** (`docs/drama-code-analysis/findings/THEME-IGNITION-ASSESSMENT.md`, "What changes"): L1 spark weights
  (cheap), L2 a third live slot (medium, re-baselines the funnel tests), L3 character-first beats inside the family (the
  real fix; L3a interests, L3b two personality-opposed beats per family), L4 re-scope as theme-mediated. Recommendation:
  L1 + L3a, then measure with the held-theme pair.
- **Awaiting:** the operator's ruling on L1/L2/L3/L4 (a genuine design decision — proposals only, no unilateral change).

### 2026-12-01 (design honesty) · the theme design delivers SITUATION variety, not CHARACTER-RESPONSE variety
- **Operator:** "my design may not deliver the results i want." Agreed, and put plainly: the theme layer is a
  **situation-lottery** — it decides which *kind of scene* a night has. It cannot make the same situation resolve
  differently because a character is different. Those are two different products, and only the second one is
  "character-driven outcomes".
- **The missing layer (not a tweak of the theme code):** for each situation, several **character-appropriate responses**
  exist, and the response is priced from the acting character's dims (bold vs hesitant, jealous vs secure, dominant vs
  yielding, devoted vs callous). Themes then only decide which *situations* occur — never which response.
- **Decision to make with evidence, cheaply:** a PILOT — one situation (e.g. the other man's proposition), three
  personality-opposed responses, the situation pinned, her preset flipped between runs. If the responses select
  differently, the design can deliver the result and the work is content breadth. If they do not, the selection read is
  wrong and no content investment would help.
- **Status:** awaiting the operator's go for the pilot; nothing content-scale is built before it.

### 2026-12-01 (the precise "why not") · family beats read the SAME dims, and none is an opposing response
- Measured on the family that actually ran (`humiliate.*`, the cuckold shape):
  - `humiliate.thank-him` interest = `clamp(8 + 18·wife.assertiveness + 16·husband.humiliation, 0, 38)`
  - `humiliate.compare`  interest = `clamp(8 + 18·wife.assertiveness + 16·husband.humiliation + 6·husband.jealousy, 0, 40)`
  — **the same terms with the same weights**. A wife flip therefore scales *all* the family's candidates almost equally:
  the ranking does not change, only the overall rate. That is why the flip was invisible even with the theme held.
  - `humiliate.admit-it` reads **only the husband's** dims (`humiliation`, `compersion`, `encouragement`) — a wife flip
    cannot move it at all.
- **No beat in the family is an opposing response.** The alternatives are neighbouring forms of the same act (admit /
  thank / compare / watch), not "she refuses" vs "she complies". With no opposed option, there is nothing for a
  personality to choose between.
- **So the answer to "why not?" is not the theme layer.** The ignition is a situation-lottery, but the reason a held-theme
  flip cannot change the response is that (a) the family's interest formulas are undifferentiated along personality, and
  (b) the family contains no opposed responses. Both are content/formula properties and both are fixable without touching
  the theme design.
- **The fix (small, testable):** give each family 2–3 opposed responses whose interests read **disjoint** dims
  (assertiveness vs guilt vs fear vs self-regard), so a flip changes the *ranking*, not just the rate. Pilot on one
  situation first.

### 2026-12-01 (operator's idea) · one storylet, attribute-conditioned prose — yes, and two of the three routes already exist
- **Operator's proposal:** instead of three opposed storylets, ONE storylet that produces different prose from the
  characters' attributes (dominant vs yielding). **Answer: yes.** Three routes, cheapest first:
  1. **Voice-only (exists today).** `DramaScenePromptBuilder` already renders the PRESET personality line and the
     per-agent `STATE RIGHT NOW` lines (C1/C2). One storylet + her dims in the prompt = the same act told in her register.
     Zero new content. Limit: it shades the telling, never the act.
  2. **Personality-gated branch (exists today).** One storylet with a `check` whose CEL reads her dims; the landed and
     refused branches already render differently by contract (`BranchWording`). So her dominance decides *whether* the
     move lands and the page shows either branch. Limit: two outcomes, not two intents.
  3. **Opposed responses (new content).** Two or three storylets for one situation, each a different act. Most variety,
     most cost.
- **Recommendation:** make route 1+2 the *primary* mechanism ("one storylet, personality-gated branch, personality-toned
  prose") — it is cheap, it uses machinery that already ships, and it makes a held-theme flip observable in the prose.
  Reserve route 3 for the two or three pivotal situations where *which act she chooses* is the point.
- **Why the flips were invisible anyway:** the families' checks read the SAME dims, so the branch odds moved together; and
  the render prompt's personality line was not enough to change an act fixed by the contract. Both are content/convention
  fixes, not engine gaps.
- **Next:** pilot one situation with route 1+2 (personality-gated branch + neutral contract) and measure a held-theme flip.

### 2026-12-01 (concrete form of the fix) · "opposed responses" = different ACTS, priced by DIFFERENT dims
Worked example — one situation, three responses, all in the same family and all legal at the same moment:

| storylet | the act (what she does) | its `interest` reads | so her profile decides |
|---|---|---|---|
| `om.move.her-laugh` | she laughs it off, keeps it light | `warmth` + `playfulness` | warm/playful wife → this |
| `om.move.her-freeze` | she freezes, goes quiet, withdraws | `conscientiousness` + `guilt` | dutiful/guilty wife → this |
| `om.move.her-lean` | she leans in and lets it happen | `exhibitionism` + `thrill` | bold/thrill wife → this |

- Same trigger: same `preconditions` (other man present, the moment, the theme), same rung, same duration.
- **Not metadata:** the "personality" is the CEL in `interest` (and optionally a gate such as `assertiveness >= 60` in
  `preconditions`). Each response reads a *different* dimension, so the three weights do not move together — that is what
  "disjoint dims" means, and it is exactly what tonight's `thank-him`/`compare` pair (both `18·assertiveness`) lacked.
- **Different acts** means different `effects`/facts too, so the night's consequences differ, not just its adjectives.
- Cost: 2–3 storylets per situation. Pilot = 3 storylets for one situation + two runs (her preset flipped, theme held).

### 2026-12-01 (scaling) · the "thousands of storylets" fear, and the route that avoids it
- **Operator:** "this is complicated, there will be thousands of storylets." Correct for the naive form (2–3 files per
  situation). Three ways to get the same effect without the file explosion, cheapest first:
  1. **Response REGISTER on one storylet (no new files).** The storylet declares the situation; the *register* of her
     response (`deflect | freeze | yield | press | retreat | play`) is chosen at selection from her dims (a small CEL
     table), written as a fact, and passed to the render prompt (which already carries her personality + state lines). The
     effects can branch on the register, so consequences differ without a new storylet. Six registers × one storylet.
  2. **Generated variants (the pack's own mechanism).** Where genuinely different acts are needed, author a **spec row**
     (2–4 lines: act, dims, effects) in a converter table; the converter emits the storylets, as it already does for the
     707-entry pack. Content breadth is authored as rows, not as hand-written files.
  3. **Opposed storylets, hand-written, only at pivots** (2–3 per family, not per situation).
- **Recommendation:** route 1 as the default mechanism, route 2 where the act must differ, route 3 for the few pivots.
  That keeps the pack roughly the size it is while making a character flip visible.
- **Owed:** operator ruling; nothing built yet.

### 2026-12-01 (independent verification) · Copilot analysis session · the theme layer vs the four flip nights
- Done: re-read the whole ignition/reservation path from source (`SparkFormula.cs`, `ThemeIgnition.cs`, `ThemeArc.cs`,
  `StoryletSelector.cs` — `ApplyThemeActReservation`/`Honour`/`BiasLiveThemeActs`) and re-measured the G1 journals
  (`artifacts/nights/g1-{base,w,h,om,plus1}/run-0/run.json`, seed `3607989132087759282`). The verdict above
  (implemented as designed; the design caps character-driven variety) is **confirmed independently**. Four NEW measured
  facts the entries above do not carry:
  1. **The secondary slot is unreachable for 6 of 9 dominant families.** `ThemeIgnition.CompatiblePairs` is an allowlist
     of exactly three pairs (exhibitionism|public-facade, public-facade|wife-reawakening, exhibitionism|
     wife-reawakening); a cuckold/stag/affair/fling/competition/collection dominant refuses every companion
     `slots-full`, so those nights are structurally single-theme (measured: base step 7 — 5× `slots-full`, 1×
     `already-live`, 2× `role:other2`, 1× preconditions). Any "second theme" remedy must confront this table, not just
     the slot count.
  2. **The base night's cuckold is the calibration working, not a defect.** The shipped cast is `wife.devoted` +
     `husband.yielding` (measured dims: humiliation 74.23, attentiveness 84.44), cuckold p=0.211 > catch 0.18 at
     step 2 — the HUSBAND is that family's selector by design (`ThemeCalibrationMatrixTests` level proof D pins
     cuckold > stag for exactly this). "Opposite wives, same night" is the husband pinning the family, as intended.
  3. **The W flip DID move the lottery** (wife halves ×2+ on exhibitionism/fling/public-facade, ×1.8 on stag; W
     ignited a second theme, stag, at step 12) — it did not change the WINNING family because cuckold's wife half
     reads assertiveness/warmth (near-overlapping preset ranges: assertiveness devoted 35–55 vs uninhibited 35–70)
     and its husband half (0.742) dominates the product. **The H flip DID change the family** (cuckold refused
     `arc-gate:state:disposition.humiliation`; the om/claim track ran). **The OM flip moved NOTHING in the lottery**
     (identical spark tables base vs om — sparks read wife/husband only; the OM preset can enter only at beat level,
     via interests/checks), and the +1 sparks (competition 0.095, collection 0.097) stayed under cuckold 0.211.
  4. **`AlreadyActed` is per-IGNITION, not per-scene** (`StoryletSelector.cs`, `lastAct >= theme.IgnitedStep`) while
     three doc comments say "acted this scene" — doc/code mismatch. Reservation measured: `honoured` until the
     family's first act lands (base step 3; W steps 13–14, where step 13's `act.gaze` was drawn through the D-142
     no-open-scene bootstrap hole and was NOT a family act — tags `ladder, content:om`), then `fulfilled` for the
     theme's life. The "family owns the night" mechanism after fulfilment is `BiasLiveThemeActs` (×2.0 dominant +
     tendency) against the ×0.2 `SceneOrdinaryInterestCap` — not the reservation.
- Unproven: nothing new claimed as fixed — analysis only; no code, content, or tests touched this session.
- Next: unchanged — the operator rules the pending pilot (routes 1+2 on one situation, theme pinned, preset flipped)
  before anything theme-side is built; L2 (a third slot) must additionally weigh finding 1 above.
- Rulings needed: (a) the pilot go/no-go (already queued); (b) whether the 3-pair compatibility allowlist is intended
  scope for the secondary slot (the slot exists in code but cannot fire for 6/9 dominants); (c) whether the
  `AlreadyActed` doc/code mismatch is a doc fix or a per-scene re-arm request.

### 2026-12-01 (goal restated by the operator — the frame the program should have started from)
- **Scope:** a session is a *slice*; the product is a relationship over time — memory, arcs, consequences across nights
  (one-night slice, a summer, a home life). Multi-session continuity is core, not a feature.
- **Conflict resolved:** in-character surprise IS the product working. And the GAME is "try to figure out how to get her
  to do things she would not normally do". So the core loop is **influence under resistance**:
  player attempt → her dispositions + current levers decide → resist / partially yield / yield → consequences persist.
- **What that implies (three pillars):** (1) STABLE people, so "not normally" means something; (2) DISCOVERABLE LEVERS —
  the player must be able to learn what moves her (mood, timing, trust, circumstances, cumulative pressure) and see
  signals of progress; (3) PERSISTENT MEMORY across sessions (arcs, history, consequences).
- **What the engine has:** per-session journal/facts/state, dims/affect/dyads, arcs and theme stages, per-beat character
  interests, verification. **What it lacks:** cross-session continuity as a first-class thing; legible levers (the gates
  are invisible preconditions, not signals the player learns); and a resistance model the player can play against.
- **The test that matters now:** one thing she would not normally do — can the player shift her into it over a session,
  by visible levers, with her resistance and yielding rendered in character? That, not "does a flip change the beat
  sequence", is the acceptance test for the product.

### 2026-12-01 (goal corrected by the operator) · the product is an NTR / cheating / wife-erotica STORY GENERATOR
- **Operator correction:** "It is not just 'you want your wife to do something she wouldn't normally do' — you put too much
  weight into it. It is NTR, cheating, wife erotica story generator." So the influence/resistance loop is a *component*
  (the conflict that makes the taboo land), not the goal. The GOAL is: generate a good erotic story of that genre, with
  the player inside it.
- **What that means for quality (reader's view, not engine's):** the wife as a person with desire, guilt and
  rationalisation; the husband's position as the NTR core (knowledge, denial, humiliation, complicity); the other man as a
  character with a strategy; secrecy/discovery as the engine; escalation of acts earned and physically specific;
  continuity so the affair has history.
- **The engine's genre spine already exists:** the nine themes (exhibitionism, under-his-nose, affair, fling, awakening,
  stag, cuckold, competition, collection), the act families and intensity ladder, the husband-stance ladder
  (unaware → suspects → knows-and-ignores → confronts → permits), the knowledge/near-miss facts, the finish renderers and
  the boundary rules.
- **Consequence for how the program is judged:** not "does a preset flip change the beat sequence", but "is the generated
  story a good one of this genre" — does it escalate, does it excite, does it read as people rather than mechanisms. The
  character/personality work serves that, it is not the score.
- **Owed:** operator's confirmation of the POV emphasis (husband's experience vs wife's vs third-person) and what a great
  session's arc is, then the programme's acceptance test is rewritten around prose quality in-genre.

### 2026-12-01 (the definition of done) · erotica with the WHY, not escalating acts
- **Operator's definition:** "The product first is erotica generation. NTR and cheating-wife kink is the niche. Erotica to
  me is not just an uncensored sex scene — it involves the choices, the build up, the emotions, why did she cheat, regret,
  guilt, happiness and joy, thrill, and pleasure. The payoff is erotic scenes that seem like they could be real."
- **POV:** all three — the husband's NTR lens (what he sees/knows), the wife's fall *and her reasons*, and third-person
  erotic scenes.
- **The four canonical arcs** (any of them is a great session):
  1. ordinary evening → first boundary crossed → his suspicion/discovery → aftermath: *he is happy for her*.
  2. ordinary evening → first boundary crossed → his suspicion → **he watches secretly** → aftermath.
  3. ordinary evening → **he encourages her secretly** → she is reluctant → worn down by the other man AND the husband →
     gives in → enjoys it a lot → takes other lovers → **husband regret**.
- **Acceptance test (reading, not beat ids):** a session must reach one of those shapes, with the emotional beats legible
  — her reasons at the moment of choice, his experience of it, and an aftermath that changes the marriage.
- **What already carries this:** the ladder (build-up), the act families (escalation), the stance ladder
  (unaware→suspects→knows→confronts→permits: the NTR lens), near-miss/evidence/cover/brief/return beats (secrecy), the
  finish renderers and intensity bands.
- **What starves it (the gap list):** (1) **"why she cheated" is not first-class state** — her dissatisfaction, his
  neglect, her reasons need to exist as facts and be recalled; (2) **her choice moments are gated, not dramatised** — the
  moment of decision needs to be a beat with her reasons, not just a precondition passing; (3) **aftermath/relationship
  change beats are thin** — "he is happy for her", "husband regret", "she takes other lovers" have no arc of their own;
  (4) **no cross-session continuity** for an affair with history (needed by arc 3's "takes other lovers").
- **Consequence:** the last two nights produced *acts* (grind/finish/hand-brush) with a boundary crossed and a cover —
  arc 1's middle, without the why, the suspicion/discovery dramaturgy, or the aftermath. That is the honest comparison.

### 2026-12-01 (principle corrected) · NO preset arcs — the arc emerges from characters × scenario × play
- **Operator:** the four shapes were examples thought up on the spot; "the arcs should not be preset, it will all depend
  on the character variations and the scenario they are in."
- **So the principle is:** the engine ships **ingredients and causality**, never an arc menu. What happens must be a
  consequence of who these people are, what the scenario puts them in, and what the player does. The four shapes are
  illustrations of *what an arc can look like*, not targets to script or test for.
- **Acceptance therefore becomes property-based (rubric), not shape-based:**
  1. **Causality** — every escalation has a legible reason traceable to a fact, a relationship or a state (the "why").
  2. **Character-consistency** — choices fit the dispositions; a deviation is explained by a lever that moved.
  3. **Both POVs legible** — his experience (what he sees/knows) and her reasons are both on the page.
  4. **Consequence** — the session changes something that would carry forward (knowledge, a promise, the marriage, a fact).
  5. **Coherent escalation** — intensity rises through plausible steps; refusal and stall are real possibilities.
  6. **Erotic payoff** — at least one scene that lands as erotica, earned by 1–5.
- **The same four gaps remain valid, now as missing INGREDIENTS** (not as missing arc steps): why-she-cheated state;
  dramatised choice moments; aftermath/relationship-change edges; cross-session continuity.
- **Consequence for the programme:** no arc is ever authored as a script; the work is the ingredients + the rubric as the
  acceptance test (a reading rubric, assisted by structural checks that facts/choices/consequences exist).

### 2026-12-01 (correction of my own gap list) · willingness to cheat IS designed and implemented in Drama
- **Operator:** "we have designed the willingness to cheat." Confirmed in code, not just the legacy spec:
  - `Director/DesireAcceptance.cs` (D-079, 2026-11-26): a two-sided model — what she WANTS (`libido 0.45`,
    `arousal 0.35`, pair `attraction 0.20`) against what STOPS her (`conscience 0.40`, `boundary 0.25`,
    `exposure 0.20`, `guilt 0.15`), mapped through a bounded ramp, and "every refusal that survives has a dominant cause
    that can be named on the page" (`CauseClause`).
  - `Catalog/Payloads/ReasonDefinition.cs`: a reason to transgress, with subject role, entry/exit conditions and progress.
  - `Catalog/Payloads/BetrayalGravity.cs`: the cheating gradient the group/collection acts are authored against.
  - `specs/001-wife-resistance-motivation/spec.md`: the driver catalogue (neglect, sexual frustration, validation seeking,
    persistence, connection, revenge, breakdown, crisis, substances, power).
- **So my "why-she-cheated is not state" was wrong.** The why exists as a two-sided propensity with a nameable cause; the
  refusal is designed to have a reason.
- **The remaining question (for the operator):** at the moment of the choice, is the *why* actually articulated on the page
  (her reason spoken/thought), and is it *carried* into the aftermath? The model computes it; the prose and the aftermath
  are where tonight's nights were thin.

### 2026-12-01 (rubric audit) · which of the six properties the engine ALREADY does
- **1 Causality — YES mechanically.** Every beat's preconditions read facts/state; refusals carry a named cause
  (`DesireAcceptance.CauseClause`, D-079); `ReasonDefinition` holds reasons to transgress. On-page: only where a contract
  demands it (`mustInclude` hints).
- **2 Character-consistency — YES mechanically.** Interests/gates read dims; drift rules move them hourly; deviations come
  from state (arousal, tension, facts), all journaled. Player-legibility partial.
- **3 Both POVs — CHANNEL EXISTS, not guaranteed.** The scene prompt renders each agent's state line in its own voice
  (C1/D-137) and the PRESET personality line; whether the *prose* gives his experience and her reasons is the writer's
  choice, unenforced.
- **4 Consequence — YES inside a session, NO across sessions.** Facts/knowledge/stance/dyads persist within the session row;
  a new session starts fresh (no cross-session memory).
- **5 Coherent escalation — YES, the engine's strongest area.** Ladder + intensity bands + gates; refusal is real since D-079
  gave refusals causes.
- **6 Erotic payoff — PRODUCES it, quality unjudged.** Act families + finish renderers; whether a scene lands as erotica is
  a reading judgement, not measured.
- **So the rubric is largely engineered already.** The two genuine gaps are: POV/why *guaranteed on the page* (3), and
  cross-session continuity (4). That is a much smaller and better-targeted conclusion than "the engine can't do erotica".

### 2026-12-01 (correction plan) · what to do about the two remaining causes
Ordered by leverage; each is independent of the theme design except where noted.

**1. Make the page say WHY (highest leverage, small).** `DesireAcceptance` already names the dominant cause of a
*refusal* (`CauseClause`). Do the symmetric thing for an *acceptance*: compute the dominant desire term (libido / arousal /
attraction) and the weakest stop (conscience / boundary / exposure / guilt), and require the crossing beat's contract to
render that clause — "she gives in because X, not Y". Cost: one symmetric clause + contract wiring. Effect: every crossing
states its reason in words; the erotica's "why" stops being invisible.

**2. Force both points of view (small).** The scene prompt carries per-agent state lines; add a render directive for beats
where the husband is present/knowing ("show what he sees and what he tells himself") and inside a crossing ("show her
reason, not only the act"). Cost: prompt + a test asserting the clause is present. Effect: the NTR lens is on the page, not
just in the model.

**3. Give the aftermath its own beats (medium).** After a crossing, a beat family that changes the marriage: he is happy
for her / he regrets / she justifies / the new terms (what they may now do). Some fragments exist (`brief.return-composed`,
`facilitate.retire-early`, `humiliate.watch-and-dismiss`); the missing thing is the pair's aftermath and its effect on state.
Effect: the night ends with a changed marriage instead of at the act.

**4. Make character decide the RESPONSE inside a family (medium; the "opposed interests" fix).** Within a live family,
each beat's `Interest` must read disjoint dims; add 2-3 opposed responses at the pivots (via spec rows or the response
register), so a personality flip changes *which* response wins. Effect: personality visible with the theme held.

**5. (Optional, structure) A third live theme slot.** Lets a character-driven family coexist with the emergent one. Only if
4 shows the family set is the limit; re-baselines the theme/funnel tests.

**6. Cross-session continuity (needed for "over weeks").** A persistent relationship record carried between sessions
(knowledge, stance, betrayal gradient, history facts). Effect: the affair has history; arc 3's "takes other lovers" means
something.

### 2026-12-01 (clarification) · correction item 4 IS the "three opposed storylets" idea
- Item 4 ("make character decide the RESPONSE inside a family") **is** the worked example: one situation, 2–3 storylets,
  identical preconditions/rung/duration, each a *different act* whose `interest` reads a **disjoint** dimension set
  (warmth+playfulness / conscientiousness+guilt / exhibitionism+thrill), each writing its own facts/effects.
- **Enforcement idea (testable):** a pack lint/test that flags *sibling* storylets in the same family whose interest
  formulas share the same top-weighted dimension — the defect tonight's `humiliate.thank-him` / `humiliate.compare` pair
  exhibits. That converts the convention into a rule the build can hold.
- **Relationship to items 1–3:** 1–3 improve how the story *tells* (why, both POVs, aftermath); 4 changes what *happens*
  (which response wins). Both are needed; they are independent and can land in either order.
- **Pilot:** 3 opposed storylets for one situation (e.g. the other man's move) + two runs with her preset flipped, theme
  held; pass = the selected act flips with the preset and the prose says why.

### 2026-12-01 (estimate) · how many storylets item 4 needs
Current pack: **259 storylets** (act 30, theme 29, world 21, campground 12, display 12, closing 11, frame 11, om 11,
humiliate 10, husband 9, wife 9, group 8, facilitate 7, publicfacade 7, stag 7, collect 6, compete 6, affair 5, awaken 5,
bg 5, rival 5, ambient 4, brief 4, …).
- **Pivot-only slice (recommended first):** the 4–6 moments per family where a response could go several ways — about
  **12 families × ~4 pivots × 3 variants ≈ 145 placements**, replacing ~85 existing single-response beats →
  **≈ +60 to +75 new storylets**, i.e. **~320–335 total**.
- **All situations (complete):** every family's every act gets opposed variants — **≈ +100 to +150**, i.e. **~360–410
  total**. ±50% depending on how many pivots are declared.
- **Same coverage without new files:** the register/parameterised route (~6 registers per pivot declared in a table) — no
  storylet growth; cost moves to a register table + a contract/prompt change.
- **How to get an exact number cheaply:** run the sibling-interest lint (top-weighted dim shared) over the current pack —
  each flagged sibling group is a pivot that needs splitting. That turns the estimate into a measurable count before any
  authoring.

### 2026-12-01 (measured, not estimated) · the sibling-interest lint over the real pack
Ran `artifacts/tmp/sibling_interest_lint.py` over `content/drama/Storylet/*.md` (numeric `interest` only):
- **149** storylets carry a numeric interest; **19 families flagged**; **28 sibling groups share their top-weighted
  dimension**; **107 storylets** sit in such a group.
- Worst offenders (the ones that matter): `humiliate.compare` + `humiliate.thank-him` (both `wife.assertiveness`);
  `om.proposition` + `om.pursue` + `om.opportunity` (all `other.drive.pursuit`); `facilitate.*` (6 on
  `husband.encouragement`); `display.*` (12 on `wife.exhibitionism`); `humiliate.*` (8 on `husband.humiliation`);
  `group.directs-them`/`gathers-them`/`husband-waits` (all `wife.assertiveness`).
- **Caveat:** `act.*` (30) shares `wife.arousal` but is a *rung ladder*, not a set of alternatives — the lint flags
  sequence as well as choice, so ~27 of the 28 groups are candidate pivots and `act.*` is the exception (unless we want
  opposed acts at the same rung, which is a separate decision).
- **So the pivot-only slice is ~25 groups ≈ 60–75 placements** (matches the earlier estimate) and "full all" adds the
  act-rung work (~+30–60).
- **Follow-up:** promote the lint into the test suite so the convention is enforced for future content.

### 2026-12-02 · the correction work is now a PLAN
`specs/Planning/B-170-rp-engine-holistic-analysis/EROTIC-ARC-PLAN.md` — five phases with sites, tests, reading
acceptance and rollback:
- **Phase 1** — the page says why (symmetric acceptance cause clause) + both POVs forced in the prompt.
- **Phase 2** — the aftermath has its own beats (`after.*`, the marriage changes).
- **Phase 3** — character chooses the response (opposed interests at the ~25 measured pivots; first batch
  `humiliate` + `om`), with the sibling-interest lint promoted into the test suite.
- **Phase 4** — cross-session continuity (a relationship record).
- **Phase 5 (optional)** — a third live theme slot, only on measured need.
Measured basis: the lint (149 numeric interests, 19 families, 28 shared-top-dim groups, 107 storylets) and the G1
nights. Open decisions put to the operator: D1 files-vs-rows-vs-register, D2 act-ladder scope, D3 continuity scope.

### 2026-12-02 (EROTIC-ARC Phase 1 landed) · an acceptance now names its reason
- `DesireAcceptance.AcceptanceClause` added (the mirror of the refusal clause: libido 0.45 / arousal 0.35 / pair
  attraction 0.20, strongest wins, "not because he argued well").
- **Wired in `ContractBuilder`**: for every beat whose propensity is the acceptance formula, the taken branch appends
  the cause clause to the verifier-checked `MustInclude` — acceptance on the landed branch, the previously-unwired
  refusal clause on the falls-flat branch. `CauseClause` had no production caller before this.
- Tests: `ContractBuilderTests.Build_AcceptanceFormulaBeat_NamesTheReasonOnTheTakenBranch` — 2/2 green. Targeted
  regression 65/69; the four reds are pre-existing (three the fixture-places `DRAMA-CFG-002`, one a stale propensity
  pin `0.83125` vs `0.95`) and unrelated to the clause.
- Item 2 (his POV) re-sited: interiority is forbidden in the scene prompt and the husband is not a rendering role on
  crossing acts, so his experience lands in the Phase 2 aftermath family (see `EROTIC-ARC-PLAN.md` §11/§12).

### 2026-12-02 (EROTIC-ARC Phase 2 landed) · the aftermath family, and his POV finally has a position
- New converter `AftermathConverter` (generated spec rows, D1): `after.glad` (compersion >= humiliation and >= 55),
  `after.regret` (humiliation > compersion), `after.justifies` (her guilt >= 40), `after.terms` (his acceptance >= 40
  or compersion >= 55). Each gated on a landed crossing and one-shot via its own `aftermath{kind}` fact; two new
  FactTypes (`aftermath`, `marriage-terms`).
- **His POV is rendered here, not on the crossing** (§11): the three marriage rows bind the husband as a rendering role
  and stage the couple alone (`not together(other, wife)`), so the husband's interior reaches the private render, where
  the architecture puts it.
- Pack `drama-core@1.9.12` (684 entries), DB reseeded. `AftermathFamilyTests` **11/11 green**; pack-integrity set 34/35
  (the one red is the pre-existing fixture-locations `DRAMA-CFG-002`).
- Two real bugs caught by the build before landing: CEL `and`/`or` precedence in the `terms` gate (parenthesised), and
  a V-016 absence clause that belonged in `mustNot` (reworded).
- Phase 3 (registers at every pivot) is in progress: `humiliate` + `om` rows, a new `ActRegisterConverter` for the
  pivotal acts at their existing rungs, and the sibling-interest lint promoted into the test suite.

### 2026-12-02 (EROTIC-ARC Phase 3, first batch landed) · registers exist at 11 pivots
- `humiliate` 6 opposed rows (proud/ashamed, grateful/resentful, eager/dreading), `om` 2 new ids
  (`om.pursue.patient`, `om.claim.tender`), and a new `ActRegisterConverter` emitting 18 act-register storylets
  (hesitant/hungry/performative × kiss, grind.clothed, grind.naked, three penetrative rungs) at their base rungs,
  with `act-register{kind}` facts and the aftermath reading the hesitant register.
- **`SiblingInterestLintTests` is in the suite (4/4)** — the measured defect is now a guard, scoped to the fixed
  families, with a synthetic failing case.
- Pack `drama-core@1.9.13` (711 entries), DB reseeded. Lead verification: build 0 errors; lint+aftermath+act-cycle
  20/21 (one pre-existing `act.manual.him` window drift).
- **Remaining Phase 3 scope:** the other ~17 pivot groups and 24 act rungs — same pattern, batch work.

### 2026-12-02 (EROTIC-ARC Phase 3, second batch landed) · 9 more pivots
- Pack `drama-core@1.9.14` (729 entries): 18 generated register rows in `facilitate` (give-the-room/look-away ×
  eager/reluctant), `display` (kneel/bend/upskirt × unaware/daring), `publicfacade` (three pairs) and `facade`
  (almost-seen × composed/shaken). No new fact type; each row writes its base's committed fact so the pivot is
  one-shot and every downstream read is unchanged.
- `SiblingInterestLintTests` now guards 20 pivot groups across 7 families; the measurement script handles negated terms.
- Verification: build 0 errors; family filter 83/84, brief set 90/100 — all reds pre-existing at HEAD.
- Remaining: `group`/`collect`/`compete`/`rival`, the small families (`frame`, `conceal`, `discovery`, `brief`,
  `affair`, `awaken`) and the 24 act rungs.

### 2026-12-02 (EROTIC-ARC Phase 3 COMPLETE) · registers at every pivot and every act rung
- **Pack `drama-core@1.9.16`, 847 entries, hash `f90d8c59…`**, DB reseeded (`--check` validates 847).
- Phase 3 total across the four batches: **humiliate** 6, **om** 2, **facilitate** 4, **display** 6,
  **publicfacade** 6, **facade** 2, **group** 6, **collect** 4, **compete** 4, **rival** 4, and the small families
  (brief, discovery, frame, conceal, affair, awaken) 28 — plus **90 act-register storylets** (3 registers × all 30
  acts) at their base rungs, each with its base's betrayal weight, mechanics and `intimacy-step` code.
- **The lint is the guard:** `SiblingInterestLintTests` (4/4) enforces the pivot rule — **67 in-scope pivot groups,
  0 violations**. The one named exception (`wife.keep-distance` + `.witnessed`) is two knowledge states, not
  alternatives at the same moment, so it is correctly out of the rule.
- **Lead verification:** build 0 errors; `SiblingInterestLint + Phase3FinalBatch + Aftermath + PackValidity +
  PackCatalogValidation` = **28/28 passed**.
- **Residual, pre-existing and outside these phases:** the Party `ScenarioSetup` declares no `locations` (behind the
  Prologue `DRAMA-CFG-002` reds), missing `finish.penetrative.her.md`, the D-153 Sam-id mismatch in `convert`,
  `display.*` B6/D-115/D-032 clauses, `DisabledThemeTests`, `ConcurrentArenasTests`, `HusbandApproachTests` bank bud,
  `ActCycleTests.APublicPlace`. All were verified at HEAD and none was hidden by weakening a test.

### 2026-12-02 (hotfix from a live failure) · DRAMA-CEL-003 'other' and the self-prompt budget
- **Reported:** session `6fd64272-3d72-4b9f-a63d-667cf9b9f458` failed at step 1 with `DRAMA-CEL-003: unknown binding
  'other'`, stage `drift`. Reproduced deterministically in the harness at the same seed.
- **Root cause (my Phase-3 content):** the three `act.show.him` register variants were emitted with a **wife
  initiator** while keeping the base's intention `agent(other).affect.arousal`. Intentions are computed per actor from
  every storylet on every step, so the mismatch threw on the prologue's drift stage — before any beat was selected —
  for **every** session.
- **Fix at the source:** `ActRegisterConverter.BaseAct` gained an `Initiator` (default wife) copied from the base;
  `act.show.him` declares `other`. Pack `drama-core@1.9.17`, reseeded.
- **Guard:** new `IntentionBindingTests.EveryStorylet_IntentionBindsOnlyItsInitiatorRole` scans the pack and fails on
  any intention binding a role other than its initiator — **1/1 green**. This class of defect cannot return unnoticed.
- **Second failure surfaced once the first was fixed:** `DRAMA-BUD-001: prompt section 'self' is 17029 characters, over
  its budget of 11000`. The self section lists the actor's derived intentions, which grew with the ~220 new storylets.
  The configured budget was raised to **20000** in the pack's `EngineSettings` (pack `drama-core@1.9.18`), a visible,
  reversible change. **Debt recorded:** the structural fix is to rank/cap the intentions list (top-N by strength with a
  truncation note) so the prompt does not grow with the catalogue; not done here.
- **Verified:** the same seed now plays step 1 (`status Running, beats 1, no failure`).

### 2026-12-02 (hotfix 2) · DRAMA-CEL-003 'no dimension disposition.possessiveness'
- **Reported:** a new session failed with `DRAMA-CEL-003: agent 'e5043e83…' (Ken) has no dimension
  'disposition.possessiveness'`.
- **Root cause (my Phase-3 batch-C content):** `discovery.someone-notices.suspicious` read
  `disposition.possessiveness`. The dimension is registered and has a definition, but it is **not in
  `GenesisDimensions.RequiredAgentDimensions`**, so genesis never seeds it — and the engine's own comment in that file
  says a CEL read of a missing agent dimension throws exactly this error inside a precondition.
- **First attempt (reverted):** adding it to the required list made genesis demand a *source* for it
  (`GEN-003: has no source for required dimension … a preset range or a seed rule is required`), which is a bigger
  content/genesis change.
- **Fix landed:** the register reads `affect.jealousy` instead (already seeded for every agent, same semantic:
  possessive suspicion). Pack `drama-core@1.9.19`, reseeded. Playback of the same seed: **2 beats, no failure**
  (`Running`).
- **Debt recorded:** if `disposition.possessiveness` should be a real reading, it needs a genesis source (preset
  ranges or a seed rule) — a deliberate content decision, not a silent seed.
- **Note for the operator:** only new sessions see these fixes; sessions created before the pack change keep their
  seeded state.

### 2026-12-04 · DeepSeek Harness (lead) · second other man — the model question (design only)
- Done: the second man's model re-planned in `SECOND-OTHER-MAN-DESIGN.md`. The audit found the cast model symmetric but
  the content asymmetric: every single-man family (`act.*`, `finish.*`, `display.*`, `om.*`, `fling.*`, `affair.*`,
  `stag.*`, the frames) binds `other` only, and `RoleBinder` makes `other` the first cast-order man (`RoleBinder.cs:36–47,
  112–143`; the Party casts Dean then Sam). The competition family is not peer-symmetric either: `compete.chooses` writes
  `chose {a: wife, b: other, unchosen: other2}`, so the choice can only land on `other`. The display family is therefore
  not a display bug but the tip of the single-man layer; a display row for `other2` alone is a cul-de-sac because no act,
  finish, or pursuit binds him. D-190 filed; HOLISTIC §4 D-150 re-stamped (E1 landed with Sam).
- Unproven: everything — no code or content changed, and no two-suitor night has been read for this shape.
- Next: the operator rules DQ-A..DQ-F (the M1/M2 fork first); then the ruled slice — `C` piloted (M2) or the `D`
  competition beat (M1) — with its test and its night.
- Rulings needed: DQ-A..DQ-F in `SECOND-OTHER-MAN-DESIGN.md` §7.

### 2026-12-21 · D-527 Phase 3 review follow-up · blocked
- [code] `AdvanceMatrix.TargetsFor` infers the joining man from the highest bound other slot; `StoryletSelector`
  excludes a join on a non-accept before its response can be committed. `ContactAudienceRoles` omits principal
  outsiders. The retry path in `DramaStepOrchestrator.Retry.cs` does not collect additional response effects.
- [code] `AdvanceResponse.EffectsOf` has no `encounter-joined` effect; handoffs 04 and 05 require its `path` but do
  not define that field's source or values. `content/drama/FactType` has no `encounter-joined` entry, and
  `MaterialChangeFramesFor` counts membership effects only from authored storylet/check effects, not engine responses.
- Requested targeted baseline: **103 passed, 0 failed**. No production code was changed.
- Next: resolve the required join `path` contract and production fact-type/content prerequisite, then implement the
  approved review gaps together with focused lifecycle and audience tests. Operator-session acceptance remains open.

### 2026-12-21 · D-527 Phase 3 join follow-up · blocked on policy prerequisite
- [code] `EncounterFrameResolver.Resolve` only reads `ActBudgetPolicyTable` and `ActSituationKind`; it cannot
  resolve the five-axis policy for an expanded participant set. `SceneSelectionContext` does not carry the
  `EncounterParticipantSet`, and `ActiveEncounterRegistry` is currently called by `SceneBoundary` for validation,
  not by selection. Handoff 01 §2–3 requires participant-dependent policy resolution for a membership successor.
- Requested `--no-build` targeted baseline: **116 passed, 0 failed**; this tests the existing binaries, not a change.
  No production code, content, database, app or harness was changed.
- Next: implement the prerequisite participant-aware `EncounterPolicy` catalog/resolver and selection wiring under
  an approved scope, then complete the authored-path join lifecycle and its focused tests. Operator-session acceptance
  remains open.

### 2026-12-21 · D-527 participant-aware policy foundation · blocked on authored inputs
- [code] `EncounterFrameResolver.Resolve` still selects `ActBudgetPolicyTable` by situation; `SceneBoundary` routes
  by copying the old frame, and `DramaStepOrchestrator.MaterialChangeFramesFor` resolves that same situation again.
- [inference] Handoff 01 requires an authored `EngineSettings.Encounter.TimeBandMatrix`, but specifies no entries;
  neither the settings payload nor the content pack contains that matrix. It also names
  `AllowPartialDepartureContinuation` without specifying values for its policy rows. Inventing either would violate
  the configured-values-only rule. No implementation, content, database or tests were changed in this attempt.
- Next: obtain the authored time-band matrix and partial-departure policy values, then implement the requested policy
  foundation and run the specified targeted tests. Operator-session acceptance remains open.

### 2026-12-25 · DeepSeek Harness (lead) · Phase 8 closure preset matrix (planning)
- Done: wrote `PHASE8-ACCEPTANCE-PRESET-MATRIX.md` — the character-preset/cast configuration for all 18 Phase 8 acceptance rows; C1 is the preset set pinned on sessions `1be74b5d`/`21984a4b` [journal presetOverrides]; the row-18 A/B flips hold `SexualSelf` constant and change one personality preset [code GenesisPresetRanges.Merge]. Linked from the Phase 8 tracker and master plan §7; logged in VERIFICATION-LOG.
- Unproven: no new night; no row status changed. The 3-man rows need a third other man (DQ-14=A) and `maxOtherMen >= 3` (The Party is 2) [code].
- Next: run the closure rows under the assigned casts; the paired flips are the row-18 suite per DQ-17=A.
- Rulings needed: none (DQ-14..18 already ruled 2026-12-23).

### 2026-12-27 - D-590f selector re-gate: route reopens after close and the coverage passes keep the entry acts
- Done: closed-pair route reservation (`ApplyClosedPairRouteReservation`, `route:reserved-after-close`, scene-pair guard and `route:not-the-open-pair`) and the shared open-encounter action predicate (`IsOpenEncounterActionCandidate`) used by the open-encounter guard, husband rotation, and recent-repeat exclusion; the D-443 entry acts now count as encounter actions. `ProfileDrivenDivergenceTests.DoseResponse_MidScene` passes at the 30-beat horizon, the new rotation regression passes, D-590 union 81/81, pack 2.0.26/hash unchanged and valid [code; test].
- Evidence: baseline divergence trace opens route encounters at `enc:13:2`, `enc:24:3`, `enc:26:4`; the mid-scene instrument now finds baseline beats 28-30; `SelectionAlternationTests` three unrelated reds reproduced on detached HEAD and are not this change [journal; test].
- Unproven: one opt-in 30-step fresh-genesis night (`96fee7d5-ed8b-4c1d-b785-2dee12f73c03`) ran. Route beats open `enc:14:1` (step 14) and, after the step-15 close, `enc:16:2` (step 16, hot-tub). The night fails at step 29 on a separate `DRAMA-VER-001` placement/prose miss and did not complete; no route was committed after the step-21 close. The route-opener is live-proven; the post-close re-route remains unit/instrument-proven. No app publish/restart; no second night.
- Next: operator acceptance on a clean night; the step-29 `om.follow-her` placement/verifier failure is a separate item.

### 2026-12-30 · DeepSeek Harness (lead) · D-613 husband stance utility — aligned base scales per stance family
- Done: `AgentPolicy.HusbandAlignment` is now the six-family stance resolver (watching→voyeurism; facilitating open/covert→max(encouragement, compersion); participating→compersion; couple/presence→attachment; confront→max(assertiveness, humiliation)); most-specific match (content outranks agenda; `stag.joins` participating special case; covert = `content:facilitate` without `agenda:encourage`; `agenda:intimacy` dropped). Seven required `DirectorPolicySettings` knobs (six scales + `husbandMaxUtility`), with validator, descriptor, `engine.md`, converter (operator-authorized, DECISIONS D-613b) and fixtures in the same pass; new `reason.permission` content (genesis-time entry; progress `facilitated` +8 / `opportunity-change` +6). Pack `drama-core@2.0.42` (987 entries) seeded. [code; content; test]
- Evidence: `AgentPolicyTests` 59/59 (stance families, most-specific, `stag.joins`, covert>open, unaligned branch, `agenda:intimacy`-only pin, missing-dim `DRAMA-CFG-002`), `AgentDirectorTests` 26/26, `AgentDirectorMultiManTests` 6/6, `PayloadSchemaValidatorTests` 185/185, `DramaKindDescriptorsTests` 3/3, `PackValidityTests` 15/15; build 0 errors. [test]
- Unproven: live acceptance — a new session where the husband takes the highest-utility beat and his utility tracks his stance dims; the old session `c1ffadfb` is evidence, not the test bed. No app publish/restart, no harness night. [inference]
- Next: operator acceptance on a clean night. Board: D-613 backlog ledger; `DECISIONS.md` D-613/D-613a/D-613b; selection spec §4.4/§6 re-pointed; HOLISTIC §2/§4.

### 2026-12-31 · DeepSeek Harness (lead) · Husband Agency plan review + rulings (D-621)
- Done: full review of `HUSBAND-AGENCY-PLAN.md` — every critical gap (G1–G18, the D1–D8 defects, F1/F3) re-verified against live code/content and the journal (sessions `75d271ec`/`0bafd771` in the dev DB; `conceal.watcher.follow*` gate absence, `husband.interrupt-unaware` dead ends, `reason.permission` covert leak, `WatcherReturn`/`HusbandStanceBinding` bugs, `EnforceOpenEncounterHasAction` exemptions all confirmed), plus a parallel reference-doc alignment review (encounter reference, selection spec, watcher plan, D-592/D-604/D-613/D-618/D-572). Operator rulings R1–R7 + Q8/Q9 recorded (follow gate at 45; interrupt Option A; seams/window/public surface with the D-590 amendment and the S2 invariant exemption; motive model + covert variant + D-572 Option A bridge; departure cue with the concealed-lane carve-out; D-621 filed and Slices 1–5 authorized; D-618 fixes + husband reason tracks; reconciler guard + G15/G16 folded). Applied: plan status → APPROVED with §9.3 ruling record and §9.4 assumptions; §14 alignment rows added; §15 handoff updated; `DECISIONS.md` D-620 + D-621 entries (incl. D-613 status/amendment notes); `DRAMA-BACKLOG.md` D-621 filed; HOLISTIC-STATE §3/§4 re-stamped; DRAMA-BACKLOG/WATCHER-HUSBAND-PATH-PLAN invalid-byte encoding repairs. Evidence: the plan's §9.3/§15, `DECISIONS.md` D-621, backlog D-621. [code; journal]
- Unproven: no implementation; the plan's §11 acceptance (observer earns the follow and watcher POV; oblivious misses + interrupt; facilitator motive forms; D-363/D-271/D-534/D-609 regressions hold) is untested until Slices 1–5 land and a new operator session runs.
- Next: implement `HUSBAND-AGENCY-PLAN.md` §15 Slices 1–5 in order (Slice 1 = generalized plan-time `HusbandWitness` + G16 + reconciler guard; targeted tests per slice; same-pass docs; no publish/restart); Slice 3b waits on the operator's 6–12 storylet mapping table; Slice 6 (preset acceptance suite) only on separate authorization.
- Rulings needed: none for the next slice — R1–R7 are ruled (plan §9.3). Next rulings owed by the implementer: the `husbandWitness`/`husbandInterrupt` authored values (with Slice 1/4) and the Phase 3b mapping table (before Slice 3b).

### 2026-12-31 · DeepSeek Harness (lead) · D-621 Husband Agency implementation (Slices 1–5 + 3b)
- Done: implemented the D-621 plan §15 under the D-621a decide-and-document protocol. Slice 1: plan-time `HusbandWitness` (public surface; `StepPlan`/retry parity, `witness-response`, DiscoveryObservation single authority, shared contract clauses, own-view prompt projection, holder isolation, cast-husband stance guard G16, prose-noticing reconciler guard Q9); Slice 2: grounded departure cue, both departure producers and variants rewritten for alibi/concern, non-concealed follow/trail cue gate with concealed carve-out, follow motive/no-watch gates, `FollowGround`, stale conceal release G15; Slice 3: `EncounterSeam` S1–S4 across the five selector passes, S2 invariant exemption, all `facilitate.*` motive re-gates + `withdraw`, `facilitate.arrange-to-watch.covert`, no-watch marker/global watcher exclusion, `husband.encourage` permits bridge, `reason.permission` leak/exit fix, `ValidateReasonCel` fact-arg bindings, husband reason tracks; Slice 3b: 9-storylet interest mapping; Slice 4: seeded oblivious interrupt event, tag recognition, event reservation and `SceneBoundary` interrupted consumer; Slice 5: D-321/D-336 scope on the two search beats and cover/witness replacement of the attentiveness gates. Pack `drama-core@2.0.46` (983 entries) re-manifested and seeded into dev.db only. Agent decisions D-621b/c/d recorded in DECISIONS (settings values, 3b mapping, missing reason track reads 0, `withdraw`, interrupt formula, D-463 ordering fix); plan §15 and HOLISTIC §2/§4 re-stamped. [code; content; test]
- Evidence: targeted tests — `HusbandWitnessTests` 6/6, `EncounterSeamTests` 6/6, `ReasonEvaluationTests` (D-621 cases), `HusbandStanceBindingTests`, `ViewBuilderTests` witness holder isolation, watcher suite 31/31, `PackValidityTests` 15/15, `PayloadSchemaValidatorTests`, `StateCommitterTests` stale-conceal release; build 0 errors. Milestone night ids/seeds are appended in the D-621 backlog ledger. [test]
- Unproven: operator acceptance on a new session (plan §11) and the milestone nights' target situations; no app publish/restart, no Slice 6 multi-preset sweep. Two pre-existing concurrent-tree reds (`S3StartRungFrameTests`, `ObservabilityGateTests`) remain unfixed. [inference]
- Next: operator reviews the vetoable decisions D-621b/c/d, the milestone night evidence, and runs the acceptance session on the republished build. [inference]
- Rulings needed: none blocking; D-621b/c/d are operator-vetoable, and a veto is implemented forward-only. [inference]

### 2026-12-31 · DeepSeek Harness (lead) · D-621 implementation-gap remediation (D-621-IMPLEMENTATION-GAPS)
- Done: remediated all fourteen audit gaps IG-01..IG-14 and W1..W14 under D-621a — origin-room witness on relocations, room-to-room `withdraw` (with the retirement bedroom hint), encounter-scoped no-watch/departure cues, positive `reason.neglect`, fail-fast reason tracks with typed reason-progress validation, interrupt RNG draw/ceiling/presence, single `facilitated` fact, seam bounds, witness cover/sightline/compersion, Facade sightline fall-through, structural search-beat concealment, tests, `.gitignore`, descriptions, line endings, pack `drama-core@2.0.47` and seed. Added the `PairPlacementIntegrity` guard that refuses a prose presence move returning a principal to the staged place after an authored withdrawal. [code; content; test]
- Evidence: build 0 errors; targeted remediation filters **504/504**; pack 2.0.47 seeded; M2A `a1c18021-c7bc-4cfd-8f2b-41eafac355ef` seed `2026123101` (16 steps, exit 0; **Inconclusive for departure/follow** — no departure beat); M3B `7b0301fb-69e7-4a38-9197-a323d894074b` seed `2026123103` (12 + 6 steps, exit 0; `give-the-room.eager`/`retire-early` single no-watch facts; **Inconclusive for `finishresolve.return`** — no finish in the cap; the step-7 deltas revealed the prose-move-back defect now fixed). [test; journal]
- Unproven: operator acceptance (plan §11); a fresh M2A night that actually reaches a departure; a fresh M3B night that reaches finish+resolve. No app publish/restart; Slice 6 remains separately authorized.
- Next: operator review of DECISIONS D-621g and the D-621 ledger; run the acceptance session on the republished build.

### 2027-01-01 - D-621 Round 3 implementation (R3W1–R3W8)
- Done: implemented R3W1–R3W8 for D-623/D-624. Build green; core HusbandWitness/WatcherTrail tests pass after rebuild. Pack `drama-core@2.0.51` seeded to dev DB only. R3W9 live M2A/M3B remains unstarted pending separate authorization. [code; test]
- Evidence: D-621 Round 3 ledger, D-623/D-624 backlog entries, `DECISIONS.md` D-621t.
- Next: live M2A/M3B reruns only on explicit operator authorization. [inference]

### 2027-01-01 - DeepSeek Harness (lead) - D-621 Round 2 remediation (R2-01..R2-08) and R2-09 live verification (M2A/M3B), findings D-623/D-624
- Done: remediated Round 2 R2-01..R2-08 under D-621a: witness/interrupt fixtures and `witness-response` coherence; S2/S3 seam guard and consumer tests; Option 3 shared `EngineSettings.husbandResponse` policy; trail return-freshness plus the non-concealed cue exclusion; pair-room protection in `PairPlacementIntegrity`; witness origin `loc` on every `witness-response`; facilitate descriptions, the observability catalogue (187 fact types / 120 LoadBearing / 67 Texture; `observed-interaction` and `witness-response` interpretive), CRLF normalization, and pack `drama-core@2.0.50`. Then, with operator authorization, ran fresh-seed M2A (session `b5d2f0d1-e728-410d-b664-4e7da3b97805`, seed `7465577684448317490`) and M3B (session `5ab5552d-7455-4f29-b4b3-74305210995a`, seed `-424814440817248545`) on The Party with no seed pinning. M2A: 7 committed steps; failed at step 7 (`b5d2f0d1-e728-410d-b664-4e7da3b97805:step:7:1`) on `conceal.watcher.trail` verification after 3 attempts (DRAMA-VER-001; how-he-knows, forbidden-touch, first-movement); no departure/follow target. M3B: stopped at the operator's instruction at head 19; step 7 (`5ab5552d-7455-4f29-b4b3-74305210995a:step:7:1`, `facilitate.give-the-room.eager`, enc:6:1) is stuck not starting the encounter, stuck at touch and watch (operator finding); journal steps 8-19 are clothed touch/watch, no finish/`finishresolve.return`; no-watch held (no `conceal.watcher.*`/`watch.*`); R2-07 `loc` live-visible; the R2-06 guard was not triggered by a prose move-back. D-623 and D-624 filed; R2-09/RW9 not accepted. No app publish/restart. [code; content; test; journal]
- Evidence: build 0 errors; R2-08 tests 27/27; D-621 filter 229 passed / 1 pre-existing red; R2-07 28/28; R2-06 52/52; R2-05 55/55; M2A report `artifacts\tmp\harness\r2-09-m2a\report.json`; new journal queries `r2-09-session-steps.sql`, `r2-09-witness-facts.sql`, `r2-09-principal-locations.sql`, `r2-09-facilitate-finish-facts.sql`; DECISIONS D-621i/j/l/o/p/q/r/s; backlog D-623/D-624. [test; journal]
- Unproven: R2-09 live acceptance; the M2A departure/follow target (the night failed at step 7); the M3B `finishresolve.return` target (no finish; stopped at head 19); the R2-06 guard's live prose-move-back proof (the step-7 prose moved only Dean; the guard was not triggered). Operator acceptance (plan section 11) remains owed. No app publish/restart.
- Next: diagnose D-623 (give-the-room step-7 encounter stall/touch-watch) and D-624 (trail step-7 verification failure); operator decision on fixes and on whether to authorize fresh reruns; then rerun R2-09. No further harness runs are authorized by this entry.
- Rulings needed: whether to prioritize D-623/D-624 and authorize fresh-seed reruns; no other rulings.

### 2027-01-01 - DeepSeek Harness (lead) - D-621u Round 3 follow-up: facilitate.give-the-room.reluctant withdrawal/stay-put contract contradiction (session 3018b7e7 step 15)
- Done: fixed the DRAMA-CFG-006 contract failure on session 3018b7e7 step 15. ContractBuilder now emits SceneWithdrawalPlaceClause only on a withdrawal beat (no generic stay-put place clause) and resolves the departing agent from role or agent id; the missed Round 3 re-stage of facilitate.give-the-room.reluctant (stale key/bed must-include -> leaving the space) is completed. Pack drama-core@2.0.52 (983 entries, hash a59ffbe2816d2407af4109ccb7a9c12ec8085d512d9dbe8de359a94b7f41cb69) re-manifested and seeded to dev DB only. [code; content; test]
- Evidence: new tests ContradictionGuard_RejectsAStayPutClauseOnAWithdrawalBeat, Build_AWithdrawalBeat_CarriesTheDeparturePlaceClause_NotTheStayPutClause, GiveTheRoom_AllThreeRegisters_StageTheHusbandLeavingTheSpace_NotAKeyAndBed 3/3; ContractBuilder+ScenePlaceClause+PackValidity 94/97 (3 pre-existing missing act.grind.her.other.hungry.md reds); content/placement/committer/place 78/79 (pre-existing AnObliviousHusband red); session 3018b7e7 journal (head 14, no step-15 row; pin reluctant v4); pack state 2.0.52. [test; journal]
- Unproven: live acceptance - retry step 15 after rebuild/restart or a new session; the existing session pins facilitate.give-the-room.reluctant v4 (2.0.51) and needs an operator re-pin or a new session for v5. No app publish/restart; no harness run.
- Next: operator rebuild/restart + retry/re-pin/new session.
- Rulings needed: none.