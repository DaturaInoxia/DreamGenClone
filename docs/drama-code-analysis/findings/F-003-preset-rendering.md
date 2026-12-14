# F-003 - Character preset rendering: the husband's awareness is decided per-beat, not by his preset (which varies per session and is invisible to the scene writer)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 1, 4, 5, 8, 9 | Status: classified
Cross-session probes: 9373e52d, 65f7ef4d-28cf-4d6e-9567-e7d04e55d456, b8141d12-87de-4350-86fc-928537789dc9 (all scenario a3f6e87d "the-party")

**SESSION + SEEDED PRESET PINNED TO EVERY CLAIM (operator correction 2026-11-29 00:54 — the two sessions seed
DIFFERENT presets and the analysis/fix may assume neither):** every claim below names its session; the probe
queries live in `artifacts/tmp/ca-f001/`.

## Prose evidence (quotes, step numbers)

Step 8 reader-feedback addendum #2 (operator, 2026-11-29): the operator identifies Ken's profile as the
**Oblivious** husband preset and judges the engine took it "too far and out of reality" — s8's rendering is "more
deliberately ignoring what is obvious" than oblivious. Logged as L045.

Mechanism named by the prose analysis: "the engine blends incompatible husband presets in one character.
Oblivious (never perceives: s8's 'Nothing in that room looked wrong to me') is mixed with watchful/yielding beats
(s1 'That's what you're for' + 'see what she's up to'; s4 'watched the two of them at the mantel'; s5 'I'll hold
the couch') — producing a Ken who only makes sense as a man *performing* not-knowing." Also: "A voyeur-husband
(`voyeur: true`, s1) cannot be oblivious to flirtation — his kink makes him hyperaware of exactly those signals."

Step 9 reader-feedback addendum #2 (L050): "the engine wrote Ken's discovery backwards. The evidence was total in
s8 (closet-dash, dress, belt, lamp lie, the hour); s9's flush-confrontation treats the *weakest* signal as the
awakening trigger… As written, s8 is a flat null and s9 is flat knowledge: two men stitched at the stair landing,
serving the farce template (s8) and the knowing-confrontation template (s9) at the character's expense. Rendering
rule for the generator: **a discovery is one event** — if the evidence was on stage, the later confrontation
cannot be an awakening; it must be marked as test or mercy."

Related prose-analyzer interiority findings: Ken's interior silent s4–s7 (four steps), restored in s8 as a "flat
null" ("Nothing in that room looked wrong to me"), then knowledge in s9 — the straddle unmarked (s9 issue 1).

## Mechanism trace (code + spec citations, probes run)

To trace (per the kickoff's suspected area — preset → ActorView/prompt building, interiority generation, beat
sequencing across steps). **Updated 2026-11-29 (F-014 audit) with new engine-side evidence:**

- **The genesis-selected preset for Ken is `husband.observer`** ("Curious observer: aware, interested, and
  mostly watching") + `sexself.low-libido` ("Dutiful / Asexual: sex is a duty, not a pull") — s8 position prompt
  SELF frame, probe `s8-position-self.sql`. `husband.oblivious` (attentiveness 0–20) exists in the catalog but
  was NOT selected. The operator read the rendered character as "the Oblivious preset taken too far" — the
  engine's selection says the s8 BLINDNESS did not come from the preset at all.
- **s8's blindness came from the beat's own check:** the contract's resolved outcome reads "check 'beat' took
  branch '**falls-flat**' (not 'lands'). This branch does NOT land: the perceiver does not notice and the moment
  passes unremarked" — a per-beat seeded noticing decision, with no monotonic stance state behind it (D-090:
  stance "recorded but not monotonic and not read"; D-124: three stances in one night). The preset said "aware";
  the check said "does not notice"; the render obeyed the check.
- **The state-in-words channel misdescribes him outright** — see F-014: the s8 scene prompt's mood section told
  the writer KEN's state in the wife's feminine vocabulary ("Nothing has started in her body - she is cold to it
  so far"), unattributed. The husband's interiority is rendered from a prompt that starves and mislabels his
  inner life (F-014 is a contributing mechanism, not the whole of this finding).
- Remaining context for the full picture: the s1/s2 voyeur interiority in `9373e52d` arrived despite the
  selected `sexself.low-libido` ("Dutiful / Asexual") — the scenario premise carries the watching premise, and
  the early beats rendered it before any stance fact existed; the interiority silence s4–s7 is the beats'
  binding/contract shape (which positions got renders), intersecting F-014's starvation. The per-beat
  noticing/awakening machinery is traced under Point 2 below.

## Mechanism trace (code + spec citations, probes run)

Traced in the operator's three-point order. **Every claim names its session and that session's seeded preset.**

### Point 1 — which preset each session actually seeds

Genesis seed probe (`genesis-presets.sql`, `husband-seeds.sql`, `husband-dims.sql` via `json_extract` on
`DramaGenesisSeeds.SeedJson`, all three sessions on scenario `a3f6e87d` "the-party"):

| Session | Becky (wife) | **Ken (husband): preset / perceptiveness / attentiveness / libido** | Dean (other) |
|---|---|---|---|
| `65f7ef4d` (36 steps) | `wife.uninhibited` | **`husband.oblivious`** / **5.81** / **17.56** / 19.86 | `om.nice-guy` |
| `b8141d12` (38 steps) | `wife.uninhibited` | **`husband.oblivious`** / **18.26** / **10.05** / 23.59 | `om.dominant` |
| `9373e52d` (10 steps) | `wife.uninhibited` | **`husband.observer`** / **87.08** / **85.10** / 11.59 | `om.experienced` |

- The operator's correction is confirmed exactly: `65f7ef4d` seeds `husband.oblivious` (perceptiveness 5.81,
  attentiveness 17.56 — the operator's 5.8/17.6). My earlier F-014-era statement ("the genesis-selected preset
  for Ken is `husband.observer`") described **`9373e52d` only** — the preset is a per-session genesis draw and
  the three sessions disagree. **The fix cannot assume either.**
- Where it is recorded downstream (probe `scene-preset-probe.sql` + `s8-position-self.sql`):
  - `DramaGenesisSeeds.SeedJson` — journal-grade (`agents[].presetRefs` + full dimension map). ✓
  - Every POSITION prompt's SELF frame renders it ("Personality (`husband.observer`): Curious observer: aware,
    interested, and mostly watching" — s8, `9373e52d`). ✓
  - **The SCENE prompt never sees it** — `husband.observer` occurs 0 times in all three s8 scene-prompt
    variants of `9373e52d` (and the PRESENT section carries only the AUTHORED `CharacterDefinition` voice, not
    the genesis selection — `DramaScenePromptBuilder` reads `catalog.Voices`). The scene render is the ONE
    writer of Public (§12.1a) — the channel that stages Ken's visible watching/blindness for the reader — and
    it does not know which husband the session seeded. The mood lines it carries instead misdescribe him in the
    wife's vocabulary (F-014).

### Point 2 — the per-beat seeded check vs the preset (the double-blindness)

`husband.watchful` v1 (DramaCatalogEntries, probe `watchful-check.sql`): one check, `id: beat`, class
Perception, subject husband — **propensity `clamp(agent(husband).sex.libido / 100, 0, 1)`**:

- Ken's libido across the three sessions: 11.59 (`9373e52d`), 19.86 (`65f7ef4d`), 23.59 (`b8141d12`) — every
  session seeds `sexself.low-libido`, so the noticing propensity sits at **≈ 0.11–0.24 in EVERY session,
  regardless of preset**. The dimension the presets actually vary — perceptiveness 5.81 → 18.26 → 87.08,
  attentiveness 10.05 → 17.56 → 85.10 — **is never read by the check**.
- The `falls-flat` branch then contracts the NULL: must-include "**the noticing does not happen and the moment
  passes unremarked**" (+ `advance-refused`, tension +8, confidence −4). Observed live: `9373e52d` s8's contract
  resolved exactly this branch ("check 'beat' took branch 'falls-flat'… the perceiver does not notice").
- Consequence, per session type:
  - **Oblivious sessions (`65f7ef4d`, `b8141d12`):** blindness is DOUBLY encoded — the preset already gates
    awareness beliefs at genesis (AWARENESS-PROFILES-FIT line 486: "`husband.oblivious`… **no awareness belief
    at genesis**"), and the beat's libido-keyed draw forces the null contract on top. The preset's DESIGNED
    rendering — the explain-away machinery a fresh reader must see (prose methodology L045: "oblivious is a
    perception filter, not a null… render the explain-away in front of the reader") — has no beat that can
    carry it, because the only noticing beats contract either `lands` or a flat null.
  - **Observer sessions (`9373e52d`):** the same libido-keyed draw forces the null AGAINST an attentiveness of
    85 — the s8 flat null the prose analysis flagged, which was therefore **not** preset-driven at all.
- The designed mechanism the shipped check misses: **AWARENESS-PROFILES-FIT S3.4** — "perceptiveness/
  attentiveness **gate the draw**" — and **S4.2** — "`suspected`/`noticed` confidence from the perceiver's
  `perceptiveness` and the evidence type"; line 456 fixes the model: awareness is a BELIEF plus
  `perceptiveness`/`attentiveness` as the ability to form one ("Do not add `disposition.awareness`").
- The siblings: `discovery.someone-notices` (the s9 awakening, `9373e52d`) carries **no checks in any version**
  — the awakening is unconditional content, which is how the weakest signal (the flush) triggered it one beat
  after the strongest evidence passed unremarked (L050's "discovery is one event" violation). And
  `husband.interrupt-unaware` hard-codes total unawareness ("does not register one thing that is wrong… never
  about her state") with no checks — D-117's "Gate it" half is its open remainder.

### Point 3 — the stance state (the real defect in `b8141d12`)

`husband-stance` facts in `b8141d12` (probe `stance-flip.sql`): step 3 `stance: refuses` (source **engine**),
step 12 `stance: unaware` (source **prose**), step 27 `stance: unaware` (source prose). The stance **regressed**
— a knowing stance at step 3 overwritten by unawareness at step 12 with no transition beat — exactly D-090's
"recorded but **not monotonic and not read**" and D-124's measured "three stances in one night" (this is the
session those items measured; the operator's "the flip in `b8141d12` is the real defect"). The only reader of
the stance in code is `ClaimModeReadings` (`DramaStepOrchestrator.cs` ~3236), which takes the LAST stance fact
(no monotonicity) and feeds ONLY the claim-beat plan (`om.claim` / `wife.test-him`); no beat that STAGES the
husband's perception reads it.

## Root cause (one paragraph, exact link in the chain)

The husband's awareness has no single decision path. Genesis draws a preset that varies per session
(`oblivious`/`oblivious`/`observer` in the three probed sessions) and correctly gates his starting BELIEFS
(S3.4), but the per-beat noticing machinery — the thing that decides what the reader sees him notice — keys its
propensity on `sex.libido` (his desire, pinned low by `sexself.low-libido` in every session) instead of the
preset's `perceptiveness`/`attentiveness` (S3.4/S4.2's named inputs), and its `falls-flat` branch contracts a
FLAT NULL rather than the preset's explain-away rendering; the discovery beat carries no check at all; and the
`husband-stance` state that could carry continuity is non-monotonic and read by nothing that stages him
(D-090/D-124, `b8141d12`'s refuses→unaware flip). The scene writer — the one writer of Public — never sees the
selected preset at all, and the mood lines it does see describe him in the wife's vocabulary (F-014). The
prose's "blended presets" is the reader-visible sum: three unsynchronized deciders of one man's attention.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

- **Point 2, the propensity (libido-keyed noticing): BUG / IMPLEMENTATION GAP** — AWARENESS-PROFILES-FIT S3.4
  ("perceptiveness/attentiveness gate the draw") + S4.2 ("confidence from the perceiver's `perceptiveness`")
  say what should gate it; the shipped storylet content keys it on `sex.libido`. The fix is CATALOG DATA (the
  propensity is a CEL string in the storylet payload), so the mechanics are a content change under a spec
  citation that mandates it.
- **Point 2b, the falls-flat null contract: CONTENT/CONFIG ISSUE** — the clause text ("the noticing does not
  happen and the moment passes unremarked") contradicts the operator's own rendering rule (methodology L045:
  oblivious is a filter, never a null); plus D-117's open "Gate it" half for `husband.interrupt-unaware`.
- **Point 3, the stance flip: already-owned by D-090 + D-124 (both P0, open)** — F-003 adds `b8141d12`'s fact
  rows as evidence; no new item.
- **Point 1, the scene render's preset blindness: DESIGN GAP** — §12.3 deliberately scopes the scene render's
  inputs to "the BeatContract, the location, the named present cast, and the **authored voice** of each
  character"; the genesis selection is absent from that list, and the spec is silent on whether the one writer
  of Public may know it. Operator decision required (§25); do not implement around it.

## Blast radius (components, callers, spec sections, migrations, tests)

- Point 2 content fix: `DramaCatalogEntries` Storylet `husband.watchful` (the propensity CEL) + every other
  storylet whose Perception-class propensity reads libido — reach the pack through the seeder/converter (P9),
  version-bump, re-seed; replay uses pinned catalog versions so committed sessions are unaffected. Tests: pack
  validation, `PackSeedingTests`, selector/checks tests.
- Point 2b content fix: the `falls-flat` contract clause (+ the L045 explain-away rendering), gated per preset
  family (D-117's open half); same pack path; tests: contract builder / verifier fixtures.
- Point 3: D-090/D-124's own blast radius (stance monotonicity + reads) — Domain state, facts, ClaimModeReadings
  callers; their tests.
- Point 1 (if the operator authorizes the §25 change): `DramaScenePromptBuilder` (a preset line in PRESENT or
  the SELF-adjacent section), `BuildScenePrompt` wiring, section budgets (A-18), tests; spec edit first
  (§12.3).
- F-014's mood fix (separate, plan ready) shares the scene-prompt builder surface — coordinate the two edits if
  both are approved.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Sequenced per the operator's order; NONE executable without approval:

1. **Point 2 (the propensity) — content change, spec-cited:** repoint the Perception-class propensities on the
   husband beats from `agent(husband).sex.libido` to a perceptiveness/attentiveness reading (exact CEL to be
   proposed in the change plan; no fallbacks — a missing dimension already fails fast with `DRAMA-CEL-003`).
   Via the pack source + seeder, never hand-edited.
2. **Point 2b — content change:** falls-flat contracts render the preset's explain-away for low-perceptiveness
   husbands instead of the null; gate `husband.interrupt-unaware` (D-117 open half). Pack change + version
   bump.
3. **Point 3 — ride D-090/D-124** (they own the stance fix); this finding supplies the `b8141d12` fact rows.
4. **Point 1 — needs the operator's §25 decision first** (may the scene render see the genesis selection?);
   then a small builder change (named preset line in the scene prompt's PRESENT section) — coordinate with
   F-014's mood fix in the same builder.

## Decision request (what the operator must approve or decide)

1. Approve route items 1–2 (the pack changes for the propensity + the null-contract clause) as one planned
   change with a file list and test plan? (Catalog data changes still need the gate — they change engine
   behavior.)
2. Rule the §25 question for point 1: does the scene render get the genesis preset selection (and F-014's mood
   lines get attribution in the same edit)?
3. Confirm D-090/D-124 remain the owners for the stance fix (F-003's evidence filed there, no duplicate item).

## Outcome

**Operator rulings, 2026-11-29 00:54–01:10 (all three points decided):**

1. **Routes 1–2 APPROVED** with three binding specifics: (a) the propensity reads BOTH `perceptiveness` and
   `attentiveness` (S3.4 "both gate the draw"; a single-dimension read just moves the blind spot); (b)
   `falls-flat` renders the preset's explain-away, never the contracted null — with the corrected propensity
   the branch becomes rare rather than universal; (c) `husband.interrupt-unaware` gets D-117's gate in the
   same change. File list + test plan delivered 2026-11-29 (see below); the tests must include the two
   regression sessions: `65f7ef4d` (perceptiveness 5.81 — falls flat AND explains it away) and `9373e52d`
   (87.08/85.10 — must NOT be blind).
2. **§25 APPROVED — the scene render may see the genesis selection**, only as authored voice, not numbers, not
   mutable: *"Ken: a curious observer — aware, interested, mostly watching."* / *"Ken: oblivious — misses what
   is under his nose."* Per present agent, in the same "who is in this scene" block as the F-014/D-137 mood
   fix (one builder, one truth), silent for an agent with no genesis selection.
3. **D-090/D-124 keep the stance fix** — confirmed; F-003 files the `b8141d12` rows (`refuses` step 3 →
   `unaware` step 12 → `unaware` step 27, no transition) as their evidence; no duplicate item.

**Execution status:** plan delivered, execution BLOCKED by the concurrent D-132 working set (see the report of
2026-11-29 01:10) — sequencing owed by the operator.

## Update 2026-12-01 — routes 1–2 landed (the program's C2 step)

All three of the operator's binding specifics are executed, at the SOURCE (the converters + pack, P9 — never the generated
files):

1. **The propensity reads BOTH awareness dimensions.** The husband's Perception beats whose *derived* propensity read the
   legacy desire predictor (`sex.libido`) now read `disposition.perceptiveness` **and** `disposition.attentiveness`,
   replacing that one term; the event's other predictors stay. `husband.watchful`:
   `clamp((agent(husband).disposition.perceptiveness / 100 + agent(husband).disposition.attentiveness / 100) / 2, 0, 1)`;
   `husband.games` keeps its `(1 - impulseControl)` term at three terms. Scope was the measurement: exactly the two husband
   Perception beats whose propensity read libido (B4's audit). Implemented as `AgendaPropensityDerivation.EventPropensity
   .Replacing` + a documented, class-and-role-scoped rule in `AgendaStoryletConverter.RequirePropensity`.
2. **`falls-flat` renders the explain-away, never the null.** A husband's missed Perception now contracts *"the noticing
   does not happen: the moment passes and he explains it away - the small story he tells himself about why nothing is
   wrong. Do not write the noticing."* (`BranchWording`, `explainAway` flag; scoped so a wife's concealment keeps "the
   concealment holds"). With the corrected propensity the branch is rare rather than universal, as the ruling says.
3. **The §25 preset line reaches the scene render.** The scene prompt's PRESENT block now names each present agent's
   genesis PERSONALITY as authored voice (`"Becky: Curious wife: …"`), never the preset id, silent for an agent with no
   selection, and omitted for the prologue (its own block already states the selection). Same builder as the D-137 mood
   fix.

**Acceptance.** The program's B2 instrument (husband divergence) is GREEN: with the noticing beat pinned and
`sexself.low-libido` held for both husbands, the oblivious husband resolves **0.1000 → `falls-flat`** and the observer
**0.8500 → `lands`** at the same 0.4422 draw (at the B2 baseline both were 0.2000 → `falls-flat`). `C2NoticingContentTests`
5/5, `HusbandStancePresetTests` 6/6, `DramaScenePromptBuilderTests` preset-line 2/2, `AgendaPropensityTests` responsive.

**Two losses from the 2026-11-30 regeneration found by this work, both verified against `git show HEAD`:**
`husband.confront`'s D-117 gate (`perceptiveness >= 40`) was gone because the converter never carried it — **restored at
the converter**; and the stance-writing facts from `husband.confront` / `affair.near-miss` were gone the same way —
**filed as D-149 for C3** (D-124/D-090 own the stance model; they must come back through the converters).

**Still owed:** a night (the prose effect — does the writer render the explain-away, and does the observer read as
noticing), and the stance work (D-124/D-090 + D-149).

## Update 2026-12-10 - A and C landed (D-310, from session `b7ed8b7b`)

The operator ("Husband was Watchful but did not behave any different than Oblivious") re-opened the husband's
preset causality, and the audit found the two remaining walls were **content**, not the check:

1. **The preset's own numbers.** `husband.watchful` authored perceptiveness 35-55 / attentiveness 15-35, while the two
   gates that read them sit ABOVE that ceiling: `discovery.someone-notices` needs `>= 45` on both (the D-016 ruling) and
   `display.pretends` needs `attentiveness >= 40` (the complement of `display.unaware`'s `<= 39`). A watchful husband
   could therefore never notice or discover. The ranges are now **50-70 / 50-70** (content only, `drama-core@1.9.105`),
   still strictly between `oblivious` (0-20) and `observer` (75-95); `HusbandWatchfulCalibrationTests` pins the relation
   to both gates and the ordering.
2. **The D-032 arm was lost.** `display.pretends` had been hand-fixed to open on an attentive husband, but commit
   `671450d3` (2026-12-01 "checkpoint") regenerated the entry without the arm and the converter never carried it - so the
   live pack had `hides-knows` alone (a fact only a prior sighting writes) and
   `DisplayPretendsTests.TheFirstSighting_WithAnAttentiveHusband_CanPlayThePretence` was red on the real pack. The arm is
   now in `DisplayStoryletConverter` (`AttentiveHusbandFloor = 40`) as well as the content file, proved by
   `TheConverter_CarriesTheAttentiveFirstSightingArm`.

**Still open (deliberately):** the policy's flat `0.80` alignment for `agenda:watchful` and the manager-urgency override
(`AgentPolicy.Alignment` line 141, lines 99-101), which keep the watchful beat losing the selection to a display or the
other man's pursuit; the display family's base must-nots; and D-115's sightline clause, which is in no display content
(`DisplaySightlineTests` 2/2 red, pre-existing). The acceptance is a night on 1.9.105 where the watchful husband is
eligible for the discovery and for the first-sighting display and writes a `noticed`/`watched` fact.
## Update 2026-12-10 (second pass) - D landed: the display's husband side is decided (D-311)

The A+C pass made the watchful husband able to notice and to see a display. The operator then chose option **D**, which
is the F-003 shape applied to the display family: the husband's perception of a display is now a **check**, not a
contract clause.

The kneel pivot - `display.kneel`, `.unaware`, `.daring`, the family's first display - carries a `Perception` check on
him (`clamp((perceptiveness/100 + attentiveness/100)/2, 0, 1)`; the average, because a co-located sighting is not an act
of vigilance). `lands` = he sees it and gives no sign (the position is told to render the sighting, and `watched` is
written on the Covert channel); `falls-flat` = the moment passes and he explains it away, with the blindness clause only
in that branch. The top-level contract is neutral, so the scene never states his perception either way, and the B13
"anyone else is background - takes no part in it" clause now defers his part to the resolved outcome
(`ContractBuilder.TheOtherManIsTheTargetClause`).

This supersedes D-248 for those three rows (the husband renders now; his private IS the decided outcome, so it cannot
invent a sighting the contract forbade). The other eight display acts keep the authored blindness until the slice is
extended. The `lands` branch has no covert action, so `watched` has no perceiver yet: the state records the sighting,
his next prompt does not learn it (a per-outcome `covertActions` is the follow-up).

Proofs: `DisplayPerceptionDecisionTests` 4/4 (the landed position sees and nothing forbids it; the failed position
explains it away; the scene position is neutral in both; the B13 clause defers his part); `ComposedPromptMatrixTests`
rewritten for the new invariant. Pack `drama-core@1.9.106`.