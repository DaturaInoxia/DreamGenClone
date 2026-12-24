# Requirements — Leg 1: Narrative Engine

**Source:** operator requirements, stated 2026-12-22. These are **goals the product must meet**, not
implementation tasks and not design decisions. The requirement text below is the authority; every linked file
is **reference material only** — supporting evidence of what already exists or was designed toward the
requirement, never a source that can narrow it.

Where a requirement has no existing backing doc, that is stated explicitly — it is a gap, not a rejection.

---

## REQ-N1 — Deep, dynamic, customizable story generation

A deep roleplay narrative story generator. Dynamic and customizable. **No two sessions will produce the same
story.**

Reference material:
- `../../B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md` — the north star (genre, encounter as goal).
- `../../B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md` §1b — D-439 session variation is
  OPEN (near-tie utility window not applied) and D-440/D-442 land the situational variation seeds.
- `../../B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` — cast parity/variety program.

## REQ-N2 — Autonomous actors

Actors are autonomous: they make their own decisions and reactions, and handle the consequences of their
actions.

Reference material:
- `../../B-174-character-actor-model-research/DESIGN-SPEC.md` — the character actor model design (`designed`).
- `../../B-170-rp-engine-holistic-analysis/d527-handoffs/` — agent-policy/actor-director proposals
  (PROPOSED; no implementation authorised — DQ rulings pending).
- `[code]` `DreamGenClone.Domain/RolePlay/Drama/Director/AgentDirector.cs`, `AgentPolicy.cs` — the current
  autonomy machinery.

## REQ-N3 — World systems: time, weather, scenarios, arcs, encounters, history

The story has time, weather, scenarios, arcs, encounters, and history as first-class systems.

Reference material:
- Time: `../../B-170-rp-engine-holistic-analysis/TIME-SYSTEM-DESIGN.md` (Phase A built; B–E design only);
  `../../B-173-continuous-world-clock-research/DESIGN-SPEC.md` (continuous clock, `designed`).
- Weather: `backlog.md` B-062 (`designed`) — design exists, no implementation. **Gap: no weather code.**
- Scenarios: scenario setup is catalog data today — `[code]`
  `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs`, `content/drama/ScenarioSetup/`.
- Arcs: `[code]` `Director/ArcRecognizer.cs`; the no-script invariant (arcs are recognized afterwards, never
  scripted) is I-18 in `AGENTS.md`.
- Encounters: `../../B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md`;
  `ENCOUNTER-MODEL-ONE-PAGE.md` + `[code]` `Director/EncounterPhase.cs`.
- History: the journal system — `[code]` `DreamGenClone.Domain/RolePlay/Drama/Journal/` (StateCommitter,
  DyadHistory, DayCycle, …).

## REQ-N4 — Robust indefinite memory with full recall

Actors and the engine have robust memory. **A session can last indefinitely.** Memory recall remembers all
important aspects of what has happened: who they met, what they talked about, what they did, where they did
it, and how it changed them — or did not.

Reference material:
- `../../B-170-rp-engine-holistic-analysis/CONTEXT-AND-MEMORY.md` — D-500/D-501 memory design (implemented,
  acceptance owed).
- `[code]` `Rendering/ActorMemory.cs`, `ActorMemoryBuilder.cs`; `Journal/DyadHistory.cs`, `DramaJournalDelta.cs`.
- Belief/evidence (the "how it changed them" half): `../../B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md`
  §1b — D-514 belief-evidence plan is OPEN (no code). **Partial gap: recall of *change* vs *events* is not yet
  evidenced.**
- Indefinite-session scaling is not addressed by any existing doc found in the sweeps. **Gap.**

## REQ-N5 — Unattended operation

The engine can run with no operator, from beginning to end.

Reference material:
- `[code]` `DreamGenClone.Domain/RolePlay/Drama/Headless/HeadlessSimulator.cs` — the headless path exists.
- `../../SessionHarness` (`drama-create`) — the opt-in validation harness (single-session rule applies).
- **Gap:** no doc states an end-to-end unattended session (genesis → conclusion) as an acceptance target.

## REQ-N6 — Operator guidance and steering

The engine allows operator inputs: guiding actors and steering the story.

Reference material:
- Legacy steering exists (`/steer`) but the legacy pipeline is frozen (O-6).
- `../../B-170-rp-engine-holistic-analysis/WATCHER-HUSBAND-PATH-PLAN.md`, operator-ruled watcher items
  (`DECISIONS.md`) — the current-era operator-influence designs.
- **Gap:** no Drama-era steering design doc was found in the sweeps; this requirement likely needs a design
  item in the B-170 backlog.

## REQ-N7 — Operator-offered actor choices (branching decision points)

The engine offers the operator **actor choices**: main decision points that the actors make, which guide the
rest of the story down different paths.

Reference material:
- `../../B-170-rp-engine-holistic-analysis/d527-handoffs/00-IMPLEMENTATION-ENTRY-GATE.md` — decision-gate
  architecture proposals (PROPOSED).
- `DECISIONS.md` / the DQ ruling queue — the operator-decision machinery pattern.
- **Gap: no existing doc describes operator-facing branching decision points as a feature.** Nearest
  relative: `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` (opportunity bands shape what *can* happen, not
  operator-chosen forks). This requirement is new scope.

## REQ-N8 — Data-driven scenarios

Scenarios are set up in data in the system. The engine should only need to consume the data to fully play
the scenario.

Reference material:
- `[code]` catalog payloads (`Catalog/Payloads/`), CEL rules (`Cel/`), `content/drama/` packs — the
  data-driven scenario substrate exists.
- `../../B-170-rp-engine-holistic-analysis/CONTENT-MIGRATION-PLAN.md` — packs generated from legacy DB; the pack
  is the source, migration code is not the content (AGENTS.md rule).
- Genesis invariant I-19 (`AGENTS.md`): every session starts from its own accepted genesis seed; genesis never
  invents the cast and never changes hard limits.

## REQ-N9 — Time system (narrative feature)

A robust time system built for this purpose, allowing: **urgency**, **appointments**, **time skipping**,
**time summaries**, and **time-of-day world adjustments**. The best option needs research.

Reference material (research inputs, not decisions — the requirement explicitly leaves the option open):
- `../../B-170-rp-engine-holistic-analysis/TIME-SYSTEM-DESIGN.md` — Phase A built; B–E design only (ledger §1a).
- `../../B-173-continuous-world-clock-research/DESIGN-SPEC.md` — the continuous-clock research; gates: no code
  until plan + operator confirmation. Directly relevant to urgency/appointments (clock-native timeline).
- `../../B-170-rp-engine-holistic-analysis/TIME-AND-OCCASIONS-DESIGN.md` — occasions/appointments design (partial).
- `../../B-170-rp-engine-holistic-analysis/TIME-TEMPO-GRANULARITY.md` — approved, not implemented (ledger §1b).
- `[code]` existing seeds: `Journal/TimeJump.cs`, `Journal/DayCycle.cs`, `World/BeatTime.cs`,
  `World/ArenaSchedule.cs`, content `TimeframeProfile` / `TempoBounds` packs. Time-skip exists in the frozen
  legacy pipeline only; no Drama-era time-skip implementation found.
- Gap: **time summaries** (recapping elapsed story time) has no design doc found; urgency/appointments are
  implied by the clock research but not stated as requirements anywhere until now.

## REQ-N10 — Weather system (narrative feature)

A dynamic but random weather system that also knows the **time of year** and can adjust conditions. Weather
aids the dynamically rendered stories: conditions shape available choices — hot sunny days offer different
choices than snowy cold days.

Reference material:
- `backlog.md` **B-062** (`designed`) + `../../B-062-weather-environmental-system.md` — the only weather design
  found: `WeatherCondition`/`WeatherIntensity`/`WeatherState` domain model, LLM-based weather detection,
  theme interaction. Design-only; nothing implemented.
- `[code]` no weather implementation exists in the Drama domain (no signature found in the 2026-12-22 sweep).
- Choice-shaping substrate that exists today: `[code]` `Director/FrameBands.cs` (opportunity bands),
  `StoryletSelector.cs` — the mechanism that would consume weather-conditional gates, if B-062 lands.
- Gap: **season/time-of-year awareness** is not covered by B-062's doc (weather detection ≠ seasonal cycle);
  **weather→choice coupling** is new scope beyond B-062 (which targets theme interaction). Also depends on
  REQ-N9 (a clock/calendar to know time of year) — sequencing signal, recorded here not decided.

## REQ-N11 — Operator storylet choice (within realism rules)

Operators will be able to **choose the storylet that will be played next**. Selection by the operator does
not bypass the engine's realism rules — the chosen storylet must still satisfy them (boundary rules,
verifiers, and the engine's consistency checks).

Reference material:
- `[code]` storylet substrate: `Director/StoryletSelector.cs`, `content/drama/Storylet/` packs (act content,
  registers), `Catalog/Payloads/Storylet.cs`.
- Realism rules substrate: `[code]` `Catalog/Payloads/BoundaryRule.cs`, `Director/Verification/`
  (`DeterministicVerifier`, `MustNotDeviations`, `BoundaryFactGate`), `Catalog/Payloads/VerifierPolicy.cs`.
- Related existing designs: `../../B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md` §1b —
  PROMISE-TO-SCHEDULED-ENCOUNTER-PLAN (PROPOSED) is the nearest scheduled/storylet-steering design found;
  `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` defines the opportunity framing picks are made inside.

**Flagged tension (surfaced, not resolved):** `DRAMA-ENGINE-INTENT.md` states the **manager's pick is the
law** (gates-are-routes). This requirement gives the operator a pick as well. As written, the requirement is
compatible — the operator chooses *among what the realism rules and gates permit* — but the exact interaction
(operator pick vs manager pick vs gate filtering order) is undesigned. Per the intent page's precedence rule,
this requirement should be encoded into the intent/backlog when the design item is created; until then the
requirement text above is the operator's statement of goal.

Gap: no existing doc describes an operator-facing storylet picker; the UI surface and the pick's position in
the selection pipeline are new scope.

## REQ-N12 — Beat replay with operator text directives

Operators will have the ability to **replay beats**, entering **specific text directives** for the replay —
redoing a beat with new guidance rather than only accepting or discarding it.

Reference material:
- `[code]` replay/building blocks that exist today: `Journal/JournalReplay.cs` (journal replay),
  `InteractionRetryService.cs` (legacy retry — the Done item B-088 records retry using the character variant
  rather than the narrative prompt, fixed), `Director/BeatBookkeeping.cs` (beat bookkeeping), and the
  `DreamGenClone.DbQuery` replay/delta tooling named in the D-527 handoffs.
- Directive-injection precedent: the legacy pipeline's `/steer` + active-instruction slot (frozen with the
  legacy pipeline, O-6); the Drama-era prompt builder (`DramaScenePromptBuilder`) is the surface any
  replay directive would enter.
- Journal-based determinism: the Drama engine's journal/commit model requires edits to go through the journal
  (Drama-engine instructions) — a replay is a journal event, and its directive handling must be designed
  against that rule.

Gaps: no doc found describing **Drama-era beat replay** (the retry machinery above is legacy-era except
JournalReplay); no doc describes **operator text directives as replay input** (directives as a feature, with
history/persistence). The interaction of replay-with-directive against journal determinism (does a replay
truncate the journal, fork it, or append a corrected beat?) is undesigned.

## REQ-N13 — Beat text rewrite with canned options and free directives

Operators will be able to **select a beat's text to rewrite**, with **canned options** (make shorter, make
longer, remove fluff, etc.) and free-form guidance. The operator guides the edit — example use case from the
operator verbatim: *"rewrite so they are talking about cars, removing the conversation about boats."*

**Governing rule (operator-stated):** the engine must keep **engine state and page in proper alignment** —
user inputs must not break the engine or deviate too far from the engine rules. Guidance and editing are
both allowed; neither may corrupt state or violate the engine's rules. (This is the companion rule to
REQ-N12's replay: N12 re-runs a beat, N13 edits its text.)

Reference material:
- `[code]` edit/retry substrate: `InteractionRetryService.cs` (legacy retry, B-088-fixed),
  `Journal/JournalReplay.cs`; state-alignment machinery: `State/StateHasher.cs`, `Journal/StateCommitter.cs`,
  the journal-commit model (Drama-engine instructions: edits go through the journal).
- Canned-option precedent: `Planning/Done/B-082-continuation-settings-popup` style UI controls (pacing,
  markers, word-count override) — legacy-era UI patterns this replaces/absorbs.
- Deviation guardrail precedent: `[code]` `ProseDeviationCodes.cs`, `Verification/MustNotDeviations.cs` — the
  engine already has a vocabulary for "how far prose may deviate"; a natural substrate for the alignment rule.

Gaps: no doc describes beat-text selection + rewrite in the Drama era; the canned-option set is an example
list ("etc."), not a locked menu — the design must define the full set; the alignment rule's enforcement
point (re-verify after rewrite? state re-derivation? deviation scoring?) is undesigned.

## REQ-N14 — Legacy feature parity in the Drama Engine

**All features the legacy engine provided will also be in the Drama Engine.** Parity is a requirement of
the new engine, not an optional carry-over.

Reference material:
- The legacy feature surface: `RolePlayWorkspace.razor` and the legacy RP service family (`RolePlayEngineService`,
  `RolePlayContinuationService`, prompt slot system) — frozen (O-6: bug fixes only) but functionally complete.
- `../../B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` — the cutover plan (legacy deprecated at cutover,
  purged later) is the document that must inventory parity, feature by feature.
- `docs/drama-code-analysis/findings/F-003-preset-rendering.md`, `F-014-role-state-asymmetry.md` — existing
  gap analyses (husband preset/noticing; wife-only state) are parity-relevant evidence.

Gap: no parity checklist exists — ARCHITECTURE-V2 does not enumerate legacy features against Drama-era
coverage. This requirement turns parity into an explicit, trackable obligation (a natural companion to the
cutover plan).

## REQ-N15 — Engine emits Production Studio data per beat (cross-leg)

The narrative engine **is** the production feed: as it produces beats, it also generates **all the data
required by the Production Studio** — the inputs needed to generate **image, sound, and video for each beat**.
Image generation for beats can additionally run **fully automatically** (no operator step per beat).

This is a cross-leg requirement (legs 1→2/3/4): the engine owns emitting the data; the production legs own
executing on it. Recorded here because the emission side is a narrative-engine capability.

Reference material:
- `../../B-100-progressive-scene-beat-pipeline/` — the designed leg for exactly this: one canonical Beat/Moment
  lineage per turn and compiled provider requests (`beat-production-decomposition-design.md`,
  `beat-production-tiered-contract-spec.md`, `contracts/progressive-beat-pipeline-contract.md`). State:
  planned/design — no runtime types found in the legacy sweeps ([doc] old roadmap: "No catalogue, production-plan,
  Moment … runtime types exist", 2026-09-05; re-verified absent in the 2026-12-22 sweeps [inference]).
- `[code]` legacy-era beat-image pipeline that exists today: `SceneImageBeatAnalysisService.cs`,
  `SceneImagePromptGenerationJobHandler.cs`, `SceneImageRenderingJobHandler.cs`; the consolidated image
  surface (`ImageStepComposer` + blueprint factory) and the Production Studio pages are the consumer side.
- `../../multimodal-production-program-roadmap.md` — B-100↔B-101 relationship (still its authority) and the
  "one canonical lineage, compiled requests" framing.

**Note on the B-111 handover:** the old roadmap hands the visual *execution* layer to B-111; this requirement
adds the *emission* obligation on the engine side (per-beat production data), which neither B-100's design nor
B-111's design states as an engine requirement — the design docs assume beats are analyzed after the fact
(B-100 analyzes turns) rather than emitted as they are produced. Flagged as a design-direction change the
future design item must address, not silently adopted.

Gaps: no doc states emission-at-production-time; the data contract (what fields, in what store, versioned
how) is undesigned for the Drama engine; "fully automatic beat images" has no operator-consent/quota/queue
design anywhere found.

---

## REQ-N16 — The wife actor has a reason for cheating

**Goal (operator wording, 2026-12-22):** "as a concept i want to add to the engine for the wife actor the
reason for cheating." The wife actor carries a persistent motive — authored at genesis, editable by the
operator — that shapes *why* she strays: who attracts her, when the window opens, how fast and deep the
affair runs, and how she behaves after. It is the *why* layer under the existing willingness gate; it never
replaces the gate.

**Fantasy-fiction extension (operator, 2026-12-23):** the taxonomy is extended for the NSFW genre with
three physically/explicitly-driven reason families — R11 the other man is really attractive and obviously
well hung while the husband is small and not good in bed; R12 he is actively pursuing her; R13 she just
wants a good long sex encounter. They compose (R11+R12 classic setup; R13 can stand alone) and read the
same willingness gate.

**Reference material (not implementation tasks):**
- Research taxonomy (13 reason families, R1–R13, incl. the 2026-12-23 fantasy extension) and design
  implications: [RESEARCH/cheating-reasons.md](RESEARCH/cheating-reasons.md) — created 2026-12-22,
  extended 2026-12-23.
- Repo fragments the concept binds together [code]: the neglect term in
  `WifeWillingnessCalculator.cs` (B-034), the post-act justification mechanism
  (`BetrayalGravity.cs` + `content/drama/FactType/self-justified.md`), the 8 OtherMan archetypes
  (`SeductionArchetypeCatalog.cs`), and the abandoned MotivationScore design
  (`specs/001-wife-resistance-motivation/`).

**Reason model (operator-approved, 2026-12-23):** a reason is a *cell* = (her drive D1–D7', his deficit
H1–H8) — every marriage has a deficit and the deficit is what the affair supplies; the husband can be good
in bed and still fail elsewhere. Genesis authors the cell (total mapping, no default, fail fast); the cell
drives stat tendencies and the after-stance, picks the OtherMan archetype that compensates the deficit, and
decides who/when/how-staged/prose — it never replaces the willingness gate. Reason ↔ willingness feed
table and stacking rules: RESEARCH/cheating-reasons.md §4; two-axis model: §5; flat R1–R13 cross-ref: §6.

**Gaps / flags:**
- No "reason for cheating" concept exists in code or content today — the four fragments are motives in
  pieces (verified by sweep 2026-12-22).
- The reason must be genesis-authored and UI-visible (no code-only defaults — RP engine rule); scenario
  data may constrain the allowed reason set.
- Tension flagged, not resolved: the existing self-justified mechanism generates a reason *after* the act;
  the new concept authors it *before*. The design item must decide how the two coexist (research §3
  proposes: justification reads from the authored reason, never invents its own).

---

## REQ-N17 — Combine compatible storylets into one render (idea — analysis + research required first)

**Goal (operator wording, 2026-12-23):** be able to combine storylets that are compatible into one render —
e.g. kissing and manual, kissing and groping, breast and manual-him. The operator flagged it as *maybe not
needed*: "the current acts are sort of cut and dry — no kissing in penetrative, no combined love making or
real world it is the act." **More analysis and research are required before this becomes a design.**

Reference material (substrate, not design):
- `[code]` the storylet catalog: `content/drama/Storylet/` holds 503 per-act storylets
  (`act.breast`, `act.grind.bare`, `act.gaze`, `act.bare-skin`, … each with hesitant/hungry/performative/
  other variants) — one storylet renders one beat; nothing combines them today.
- `[code]` `content/drama/CompatibilityRule/` exists but holds `click.*.md` decision-point files, not
  act-compatibility rules — the name is taken; act combination has no rule surface yet.

Open questions the analysis/research must answer:
1. Which act pairs are compatible, and is compatibility authored data (a compatibility catalog) or derived
   from act properties (body zone, contact type, intensity rung)?
2. Is kissing a stand-alone storylet or a *modifier* that rides on another act in a combined render?
3. How does a combined render interact with the act budget, staging, and the one-act clause — does a
   combined render consume one act or two?
4. What is the render order within the beat (simultaneous vs sequential — kiss-then-manual vs manual-
   while-kissing)?
5. Does the wife/husband knowledge and BetrayalGravity gradient read combined acts differently?

---

## REQ-N18 — The whole encounter is planned with logical thought process, not just stats and storylets

**Goal (operator wording, 2026-12-23):** the whole sex encounter should be **planned out with logical
thought process** — not just stats and storylets. Create the ladder **without the rigid ladder**: e.g. the
engine may plan *Kiss → Oral → Doggy*, or *Kiss → Missionary → Oral finish*, depending on the situation.
The encounter is a planned sequence of acts with reasons, chosen for this situation, instead of climbing a
fixed rung ladder.

Reference material (substrate, not design):
- `[code]` the rigid ladder today: `content/drama/IntensityRung/` + the encounter ladder in
  `../../B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md` (effective act budget, ladder,
  finish, resolve) — the machinery the idea replaces, not builds on blindly.
- `[code]` act storylets (`content/drama/Storylet/`, 503 files) are the vocabulary the plan would draw
  from; `ActBudgetPolicy`, `PacingBudget`, `TempoBounds` are the budget surfaces a plan must respect.
- Related: REQ-N17 (combining compatible acts *within one beat*) — this requirement is about the
  *sequence across the whole encounter*; the two compose (a planned sequence may contain combined renders).

Open questions the analysis must answer:
1. Where does the plan live — authored at genesis per character/scenario, or computed per encounter at
   start? (Genesis rule vs per-encounter planning.)
2. Who owns the plan — does the manager's pick become the plan's author (tension with "manager's pick is
   the law": the plan could *be* the manager's deliberate choice, not a replacement for it)?
3. How does the plan interact with the act budget, gates, and the finish/resolve stage — does a planned
   sequence guarantee budget fit, or can the plan be cut short by a gate?
4. Can the plan revise mid-encounter (a situation change re-plans the remaining acts), or is it committed
   at start?
5. What does the "logical thought process" record — a visible plan with per-act reasons (operator can see
   *why* Kiss→Oral→Doggy), or only the resulting sequence?
6. How does the reason cell (REQ-N16) feed the plan — the drive/deficit pair should shape which acts and
   which order (appetite R13 → long oral finish; comparison R11 → the husband's act first, then the other
   man's).

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| N1 | strong | variation machinery open (D-439/D-440/D-442) |
| N2 | strong | actor model designed; D-527 not authorised |
| N3 | mixed | weather + continuous clock are design-only |
| N4 | partial | memory landed-unaccepted; belief-evidence open; indefinite scaling undocs'd |
| N5 | partial | headless path exists; end-to-end unattended acceptance never stated |
| N6 | weak in Drama era | legacy steer frozen; no Drama-era steering design |
| N7 | none | new scope — no doc found |
| N8 | strong | data substrate exists and is binding |
| N9 | mixed | time design/research exists (TIME-SYSTEM, B-173, TIME-TEMPO); summaries + Drama-era time-skip undocumented |
| N10 | weak | B-062 design-only; season-awareness and weather→choice coupling are beyond it; depends on N9 |
| N11 | substrate strong / feature none | storylets + boundary rules exist in code; the operator picker and its place in the pick pipeline are undesigned; tension with "manager's pick is the law" flagged |
| N12 | building blocks exist | JournalReplay + legacy retry precedent exist; Drama-era replay, directive input, and journal-determinism interaction are undesigned |
| N13 | substrate exists / feature none | retry + state-hash/deviation machinery exist; beat-text rewrite UI, the full canned menu, and the alignment enforcement point are undesigned |
| N14 | obligation stated / checklist missing | legacy surface enumerable in code; no parity checklist exists in ARCHITECTURE-V2 or anywhere else |
| N15 | design exists but points the wrong way | B-100 designs post-hoc beat analysis; the requirement is emission-at-production-time — design direction change flagged; auto beat-image pipeline undesigned |
| N16 | fragments only | no reason-for-cheating concept exists; research taxonomy written 2026-12-22 (RESEARCH/cheating-reasons.md); four repo fragments identified as the binding points |
| N17 | substrate only | 503 per-act storylets render one-per-beat; CompatibilityRule folder holds click files, not act-compatibility; idea stage — analysis/research required before design |
| N18 | rigid ladder exists / idea none | IntensityRung + encounter ladder are the rigid machinery; planned-with-reasons sequence undesigned; idea stage — analysis required before design |