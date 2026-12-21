# Drama Engine Code-Side Analysis — Working Notes

Running index of work cycles. One entry per work cycle: date, finding, what was done, what is awaited.
Canonical state is the finding files in `findings/`; this file is the index and the memory.

---

## 2026-11-29 — Session start; initial inventory; F-001 investigated

**Agent:** code-side analysis (Drama engine, B-170). Prose session under analysis:
`9373e52d-d2b5-401d-b92d-3adc81f1d747` ("the-party", steps 1–10, ARC CHECKPOINT 1 ranked five systemic findings).

**What I read (input order per METHODOLOGY):**

1. `docs/drama-code-analysis/METHODOLOGY.md` (v1.0) — role, six-step protocol, classification set,
   finding-file format, quality bars (P1–P9, no fallback, no git restore, tests green).
2. `.github/instructions/drama-engine.instructions.md` — binding rules 1–20 (no fallback, DB catalogs,
   pure domain, seeded streams, journal-truncate, legacy freeze, I-16/I-17/I-18/I-19), P1–P9 spec-authority protocol.
3. `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` — §6 overview, §7 step pipeline,
   §9 core contracts, §11 Director, §12 knowledge/views/rendering (incl. 12.1a one-writer rule), §13 Verification,
   §14 Extraction v2 (amendments 2026-11-10), §15 journal/replay, §16 world model + §16.1 recorded beat
   location/presence (rules 1–6, amended 2026-11-10/11-19).
4. `docs/drama-prose-analysis/METHODOLOGY.md` (v1.2 + v2.0 protocol: five passes, intention tracker,
   What-is-this? test, preset-rendering rules, no interpretive charity).
5. `docs/drama-prose-analysis/sessions/9373e52d-d2b5-401d-b92d-3adc81f1d747/notes.md` — all ten steps,
   rolling ledger, ARC CHECKPOINT 1, reader-feedback addenda L026/L045/L049/L050/L055(implicit)/L056.
6. Code: `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`
   (`RunStagesAsync`, `BuildScenePrompt`, `BuildSceneBrief`, `BuildSceneMemory`, `EstablishedFactDetails`),
   `Prompts/DramaScenePromptBuilder.cs`, `Prompts/SettingAndTime.cs`,
   `DreamGenClone.Web/Application/RolePlay/Drama/DramaLocationsProjector.cs`,
   `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` (`ApplyAlternation` D-048,
   `ApplyEscalationShare`, `EscalationReservationEveryBeats`), `Director/SceneThread.cs` (`TagRules`, `KindOf`).
7. Backlog cross-check: `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-BACKLOG.md`
   (D-001, D-015, D-048, D-069, D-074, D-076, D-082, D-083, D-085, D-086, D-090, D-113, D-119, D-121–D-125).

**My working model of the render pipeline** (one paragraph, spec-cited):

A Drama step is one pass of the twelve-stage pipeline (ARCHITECTURE-V2 §7, implemented in
`DramaStepOrchestrator.RunStagesAsync`). Stage 0 loads the head state and the pinned catalog; the session's
`ScenarioSetup` was projected ONCE at session creation (`DramaLocationsProjector.Project`: asset-backed
locations take their reader-facing description from the Asset Manager node's NarrativeDescription, the authored
setup keeps only the affordances) and pinned in `DramaSessions.ResolvedSetupJson`. Stage 0 advances the clock by a
seeded draw inside the storylet's duration+gap band (WorldAdvancer; TIME-SYSTEM-DESIGN §4.1); stage 1 runs drift
and derives intentions; stage 2 selects a storylet (`StoryletSelector`: eligibility incl. presence per §16.1 rule 3,
boundaries, cooldowns, D-048 kind-run alternation, D-049 husband rotation, arena chooser) and resolves the beat's
`SceneLocationId` ONCE (§16.1 rules 1–2 — storylet-declared, else the initiator's place), then CheckResolver
resolves outcome/noticing checks on seeded streams; stage 4 builds the intensity rung and the BeatContract
(must-include/must-not from storylet + checks + the SceneBrief). Stage 6a renders the SCENE (the only writer of
Public — §12.1a) from a prompt whose sections are System+premise+scene-memory (tail of the previous scene + its
close), Setting-And-Time (absolute clock), Scene Frame, PLACE (the recorded location's description),
PRESENT, HER STATE RIGHT NOW, CONTRACT, STYLE, OUTPUT FORMAT; stage 6b renders each position's covert+private from
that character's ActorView with the scene text as what it perceived. Stage 7 verifies (deterministic: format, word
band, absent names, leakage; LLM: must-include/must-not/stop/tempo/knowledge) and repairs ≤K with per-class
policy; stage 8 closes; stage 9 extracts load-bearing facts with reconciliation (additions apply; contradictions
reject; silence is not contradiction — §14); stage 10 commits atomically — effects, presence facts (§16.1 rule 4:
prose `moved`/`arrived`/`left` are authoritative, unresolvable ones are journaled rejections), beliefs,
milestones/arcs, journal entry, compatibility projection. The next selection reads only what the journal commit
recorded — anything the prose showed but extraction did not turn into a fact does not exist for the director.

**What I did this cycle:**

- Created finding stubs F-001…F-005 from the prose session's ranked systemic findings (each quotes the prose
  evidence verbatim from the notes).
- Investigated F-001 end-to-end (see `findings/F-001-unbridged-state-changes.md`): verified every sub-finding
  against the session DB (DramaSteps plans/verification/facts, DramaLlmCalls prompts, DramaCatalogEntries,
  SceneAssets), traced the mechanism for each of the five sub-findings, classified each, and established the
  blast radius. Key discoveries:
  - **F-001a (walled garden):** the session's pinned setup carries the ASSET node's description
    ("Secluded Garden — Hot Tub Overlook" → walled garden/pergola/fountain/bamboo), not the authored setup's
    ("Gravel, a lit path, a trellis… bench under the tree… firepit"), because `DramaLocationsProjector` takes
    asset descriptions by design; and no prompt before s6 carried ANY garden description, so the s2/s3
    "established garden" was model invention. Two independent sources of place truth, never reconciled.
  - **F-001b (s5→s6 seam):** s5's prose returned the pair inside; extraction caught the outbound `moved→garden`
    but not the return ("the noise took them back in" — no fact), so head state said garden; s6 rendered from
    state; the model contradicted the visible memory ("Dean had not gone back inside"); the verifier has no
    contradicts-close check (D-076's OPEN part).
  - **F-001c/d (bags, garments):** no object/garment state exists in S2 (world objects are §16 S5 scope); no fact
    type, no verifier check; authored setup says bags on the guest-room luggage rack, s1 invented stairs, s7/s8
    invented the bed's foot and a phantom shirt.
  - **F-001e (unnarrated hour):** prose-analyzer correction — engine time says 13 minutes (s7 ends 21:02, s8
    21:15; "quarter past nine" matches the engine clock exactly), no hour was skipped. The real defects: the act
    was never staged because D-048's kind-run cap (s5 om.claim + s6 act.kiss + s7 act.undress = three consecutive
    escalation-kind beats per `SceneThread.TagRules`) excluded every escalation candidate at s8 — D-085's open
    "alternation must not block the payoff" class; and the scene memory carries no elapsed-gap marker (§12.2
    requires clock markers in view gaps; the scene memory block has none).

**Awaiting:** operator route decision on F-001 (per sub-finding; F-001e includes a correction the prose analyzer
should fold into its notes). No further findings investigated until the route is decided.

---

## 2026-11-29 (later) — F-001 routed by the operator

**Routing received** (F-001's Outcome section updated in place; forward-only). **Corrected 00:25 per the
operator:** the Drama engine's work list is `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-BACKLOG.md`
(D-### items, "kept separate from `specs/Planning/B-*` feature docs"), NOT the project backlog — my first
placement of the two new items as B-200/B-201 in `specs/Planning/backlog.md` was wrong; those two rows were
removed (forward correction of this session's own additions; nothing else in that file touched).

- **F-001a → DRAMA-BACKLOG D-134** (`open`, P0): the place-description channel contradicting the authored setup
  and the session's established prose (asset-backed locations).
- **F-001c/d → DRAMA-BACKLOG D-135** (`open`, P0): Character Wardrobe — **garments only** per the operator's
  explicit scope ruling; bags/objects excluded (stay with S5/B-188). Cross-references B-196's garment
  vocabulary and B-134/B-147 without duplicating them.
- **F-001e → cross-linked to B-173** (the existing Continuous-world-clock item, `designed`, implemented by
  B-188) with a dated note in its backlog row — kept there because B-173 IS a project-backlog item; its
  Drama-side counterpart is **D-006** (beat duration / the close's own time cue, Phase A landed, B–E open). The
  alternation half stays on D-085 (`DRAMA-BACKLOG.md`) with session `9373e52d` as its clean reproduction. No
  new time item created, per the operator.
- **F-001b:** no decision yet — the D-076 remainder (contradicts-close check + brief prose line, extraction
  recall) is still awaiting routing.

**Next free numbers:** `backlog.md` → B-200 (my rows removed); `DRAMA-BACKLOG.md` → D-136.

---

## 2026-11-29 (00:07) — Inventory expanded: the complete finding set is now F-001…F-013

Operator challenge: "there should be more items discovered by the prose analysis than what you have, there was
major issues with continuity and character consistency." Correct — the initial five took only ARC CHECKPOINT 1's
ranked list, which had folded distinct systemic issues under umbrella findings. Re-scanned all ten steps' issue
lists and rolling checks; eight more findings created as evidence-complete stubs:

| # | Finding | Steps | First suspicion (to verify, not a conclusion) |
|---|---|---|---|
| F-001 | Unbridged state changes (routed: D-134, D-135, B-173 cross-link, D-085 evidence) | 6–8, 10 | routed |
| F-002 | Role-binding drift — Dean's host markers vs Graham | 4–5 | content/cast binding; D-057 closed agent-id substitution, so suspicion is cast TEXT |
| F-003 | Preset rendering — Oblivious blended with watchful/yielding; discovery split s8/s9 | 1, 4, 5, 8, 9 | preset→prompt path (B-193 §8.2); related open D-090/D-117/D-124 |
| F-004 | Ungrounded references and filler (hedge round, window, the bend) | 2, 9, 10 | grounding channels + Prompt Tester |
| F-005 | Prose tics incl. the s7 misattributed line leak ("Nobody needs you till morning") | 1–10 | prompt construction, sampling |
| F-006 | **Interiority contradicts the scene it sits under** (s2 "He said now before I did") | 2, 8–9 | §12.1a position-render chain |
| F-007 | **Open intentions/promises have no narrative ledger** (2 a.m. dangling; s9 promise broken-unmarked in s10) | 5–10 | suspicion: DESIGN GAP vs I-18 ("contracts describe only the current moment") |
| F-008 | **Secrecy posture not staged** (s7's brazen crossing vs s5's stealth ask) | 5, 7 | suspicion: act-storylet contracts carry no cover clauses; ConcealmentState exists |
| F-009 | Declared style contract delivered late (sultry s1–s3 unkept, s10 dormant) | 1–5, 10 | **BY DESIGN — closed** (operator 2026-11-29 00:51; §11.9/A-41 rung heat directives, §13 style policy) |
| F-010 | **Fixed house architecture + light cues unguarded** ("all four of them"; garden through the drive window; stairwell light; dusk leftover) | 4, 7–10 | suspicion: DESIGN GAP — §16.1 rule 5 checks presence only |
| F-011 | **Principals untracked on the page** (Dean invisible s9–s10; Ken off-page s4–s7; "somewhere in this house") | 4–7, 9, 10 | suspicion: adjacent to §16.1 rule 6 (whole-cast-only warning) |
| F-012 | Cross-session opening convergence + the absent third principal in the prologue | 1 | **BY DESIGN — closed** (operator 2026-11-29 00:51; scheduled setup-derived prologue, §7 stage 2, §15 determinism) |
| F-013 | **In-dialogue time claims contradict the anchor** (s3 "in that room for an hour") | 3, 2 | **LINKED TO THE TIME SPEC** (operator 2026-11-29 00:51): TIME-SYSTEM-DESIGN §4.1 Phases B–E, B-173 DESIGN-SPEC, D-006 |
| F-014 | **Role-state asymmetry — wife-specific enhancements generalized without adaptation** (mood lines render Ken as "she… cold to it", Dean as "she"; the ladder moves only the wife; M13/D-064 lineage) | all (prompt-level) | CLASSIFIED: mood rendering = BUG (D-064's own goal); state-content parity = CONTENT-CONFIG + M13/B-187 |

The continuity-heavy cluster (F-006, F-007, F-008, F-010, F-011) and the character-consistency cluster (F-003,
F-006) are the operator's named majors; none has been investigated yet — per the working discipline, one at a
time, starting with the operator's pick (default order: F-002 next, then the F-006–F-011 cluster by severity).

**Awaiting:** the F-001b route decision, and the operator's go-ahead on the next finding (F-002 role-binding
drift is next in the ranked order).

---

## 2026-11-29 (00:29) — Operator hypothesis audit: wife-role enhancements vs the other roles — CONFIRMED, recorded as F-014

The operator asked whether wife-only enhancements explain the Husband issues. Verified against docs and
implementation; written up as [F-014](findings/F-014-role-state-asymmetry.md) (classified). Evidence: M13
("wife hardcoded as the only transgressor… wife-only axes in code"); FINISH-VOCABULARY-FIT §4.4 ("the ladder
moves only the wife… zero of the 145 storylets write the other man's arousal"); D-064 (the affect machinery is
her arousal/tension/thrill; part 5 = "HER STATE RIGHT NOW"); DESIGN-QUESTIONS F.8 + wife-only pursuit axes;
counter-evidence: the dimension registry is role-agnostic and `RoleBaseExtras` is keyed wife/husband/other.
Concrete prompt defect: `AffectMood`'s hard-coded feminine bands render EVERY bound agent — s8's scene prompt
told the writer KEN's state as "Nothing has started in her body - she is cold to it so far", s6's rendered DEAN
as "She is warm and getting warmer", all unattributed under a wife-worded heading. DB counts (633 storylets):
agent(wife) 539 / husband 108 / other 122 / self 0; wife.arousal 446 vs other.arousal 62; husband sex-writes 2.
F-014 also feeds new evidence into F-003 (genesis selected `husband.observer`, NOT `husband.oblivious`; s8's
blindness was the beat's own `falls-flat` noticing branch with no monotonic stance behind it — D-090/D-124).

**Awaiting:** operator routing on F-014 (bug-fix plan ready; content half routes to D-135/M13/B-187), F-001b,
and the next finding pick.

---

## 2026-11-29 (00:51) — Operator routings: F-013 linked to the time spec; F-012 and F-009 closed BY DESIGN

- **F-013** → linked to the time-system workstream: TIME-SYSTEM-DESIGN §4.1 (Phases B–E open), B-173
  DESIGN-SPEC, D-006 (the Drama backlog's time item). Any spoken-time fix plans there.
- **F-012** → **BY DESIGN, closed** (scheduled setup-derived prologue; §7 stage 2; §15 determinism; the
  prologue's couple-only cast is the scheduled beat's shape).
- **F-009** → **BY DESIGN, closed** (the style follows the rung's heat directives; §11.9/A-41; §13 treats style
  as AcceptWithDeviation).

---

## 2026-11-29 (00:54) — Operator correction applied; F-003 investigated (per the operator's three-point order)

**Correction:** the F-014-era claim "Ken seeds `husband.observer`" described `9373e52d` ONLY. Genesis seed
probes (json_extract on DramaGenesisSeeds) pin all three probed sessions — the preset is a PER-SESSION draw and
the fix cannot assume either: `65f7ef4d` = husband.oblivious (perc 5.81 / att 17.56 / libido 19.86, Dean
om.nice-guy), `b8141d12` = husband.oblivious (18.26 / 10.05 / 23.59, Dean om.dominant), `9373e52d` =
husband.observer (87.08 / 85.10 / 11.59, Dean om.experienced); Becky `wife.uninhibited` in all three. Recorded
in F-003's header; every claim there is now session-pinned.

**F-003 investigated and classified** (findings/F-003-preset-rendering.md):
1. **Preset seeding** — journal-grade in SeedJson + each position prompt's SELF; the SCENE prompt (the one
   writer of Public, which stages Ken's visible behavior) never sees the selection (probe: 0 occurrences in all
   s8 scene-prompt variants of 9373e52d) — DESIGN GAP (§12.3 scopes the scene render to AUTHORED voice; silent
   on genesis state) — operator §25 decision.
2. **Per-beat noticing check** — `husband.watchful`'s propensity is `clamp(agent(husband).sex.libido/100,0,1)`
   (libido 11.59-23.59 in all three sessions → propensity ~0.11-0.24 REGARDLESS of preset); falls-flat
   contracts a flat NULL ("the noticing does not happen and the moment passes unremarked") — double-blindness
   for the oblivious sessions, forced blindness against attentiveness 85 in the observer session. BUG vs
   AWARENESS-PROFILES-FIT S3.4/S4.2 (perceptiveness/attentiveness gate the draw); fix = catalog CEL (content
   change under spec citation). `discovery.someone-notices` has NO checks (the unconditional awakening);
   `husband.interrupt-unaware` hardcodes unawareness with no gate (D-117's open half).
3. **Stance state** — `b8141d12` fact rows: step 3 `refuses` (engine) → step 12 `unaware` (prose) → step 27
   `unaware` — the regression is D-090/D-124's defect; the only code reader of stance is `ClaimModeReadings`
   (claim beats only), non-monotonic, last-fact-wins.

**Awaiting:** approval of F-003's routes (1-2 pack changes; 3 rides D-090/D-124; 4 needs the §25 ruling), the
F-014 mood-fix approval, F-001b's route — then F-002 per the operator's order.

---

## 2026-11-29 (01:10) — All three F-003 routes ruled; file list + test plan delivered; execution sequenced behind D-132

Operator rulings: (1) routes 1-2 APPROVED — the propensity reads BOTH perceptiveness and attentiveness (S3.4
"both gate the draw"); falls-flat renders the preset's explain-away, never the contracted null;
husband.interrupt-unaware gets D-117's gate in the same change; the tests must include the two regression
sessions (65f7ef4d perc 5.81 falls flat AND explains away; 9373e52d 87.08/85.10 must NOT be blind).
(2) §25 APPROVED — the scene render may carry the genesis selection as authored voice only ("Ken: a curious
observer — aware, interested, mostly watching."), per present agent, in the same block as the F-014/D-137 mood
fix, silent with no genesis selection. (3) D-090/D-124 keep the stance fix. Wife-draw question answered: the
3/3 uninhibited was the sample, not the draw (corpus: wife 7 presets / husband 8 / other 5) — no item.

**Discoveries while planning:** D-136/D-137/D-138 already exist in DRAMA-BACKLOG.md (parallel work) — F-014's
content half = D-136 (a-d splits), the mood fix = D-137 ("should land first"), the unconditional-discovery gap
= D-138. `husband.interrupt-unaware` ALREADY has its gate (`perceptiveness <= 30` in intention + preconditions,
source "generated: B-170 D-117 (2026-11-28)") and `husband.confront` gates `perceptiveness >= 40` — D-117's
halves are applied and its backlog row is stale; the preset-range table (perc <= 30 cannot co-occur with att
>= 75) shows the single-dim gate cannot misfire across families; the change set's tests will pin the gate.
S4.2's belief-confidence half scoped to D-136c (Fact carries no confidence; fact() takes none; believe()'s
required pretence has no null literal).

**Classification ledger updated (P2):** ISSUES.md I-22 (noticing propensity — IMPLEMENTATION GAP, fix approved),
I-23 (scene-render preset blindness — DESIGN GAP, operator-authorised), I-24 (AffectMood voice — IMPLEMENTATION
BUG, = D-137).

**File list + test plan delivered (see the F-003 report, 2026-11-29 01:10). Execution BLOCKED by the concurrent
D-132 working set** (StoryletSelector/ContractBuilder/StateCommitter/DramaContentSeeder/Storylet.cs + ~40 test
files modified in flight; pack rebuilt 06:08Z today; ~24 known reds — "the re-wire and the night still wait").
Sequencing owed by the operator: land/commit D-132's pass first, or hand the change set to that work stream.

---

## 2026-12-02 — F-007 investigated to root cause, classified, routed to D-161

**Finding:** `findings/F-007-no-promise-ledger.md` (stub -> routed). **Plan:** `specs/Planning/B-170-rp-engine-holistic-analysis/D161-PROMISE-LEDGER-PLAN.md`. **Backlog:** DRAMA-BACKLOG **D-161** (`planned`, P1). **Classification ledger:** ISSUES **I-26a/b/c**.

**Probes run (all on dev DB, session `9373e52d`):** `DramaFacts` steps 5–10 and all `intention`/`planned`/`decided` rows; `DramaLlmCalls` s5 extraction attempt 1 (the appointment WAS reported as `planned`+`decided`) and its 11 `extraction-adjudication` verdicts (both commitment claims `false`); s9 extraction attempt 1 (six facts, none a commitment); s1–s4 adjudication (`intention` claims passed).

**Root cause is three links, not one.** (a) `AdjudicationPromptTemplate.BuildUserPrompt` passes only the fact-type id, so the judge asks whether the future event *happened* and refuses a promise by construction; planned's catalog meaning is "A future was promised" and decided's hint says "deferred is a real answer". (b) The `intention` extraction hint never names a promise to another person about the next beat — the s9 shape — so it is never reported. (c) `StatedIntention` is live for exactly one beat, and `ApplyStatedIntention` treats "a candidate binds the named person" as discharge: s10 binds Ken in the living room for its own reasons, so it silently satisfies the s9 promise with no keep-or-mark obligation. Underneath: `planned`, `decided` and `intention.horizon` have **no reader at all**; the only commitment with a consumer is `offer-answered` (four `stag.*` preconditions).

**Classification correction.** The stub's suspicion ("DESIGN GAP vs I-18") is wrong as stated. A promise is a recorded fact, read as the character's own state (11.1, A-40's own-state parenthetical), due by the scenario clock (A-40 "clock time ... only as world facts"), surfaced as a this-moment contract clause with both branches (A-43). That is inside I-18/A-43, so **no architecture change** (25 first branch is satisfied with a FactType + CEL/state predicate + contract clause + clock-keyed world storylet). Two IMPLEMENTATION GAPs + one operator DESIGN DECISION.

**Counter-example explained:** Becky's s3 vow worked because it was *desire state* the ladder CEL reads. The engine models wanting; it does not model promising.

**Awaiting:** the operator on **DQ-A..DQ-F** (D-161 §6). Recommendation: keep-or-mark for the next beat, contractual once due; relative horizon categories with a configured offset (CEL has no fact-arg accessor — DATA-MODEL 5.4); owner state + contract as the surfaces; close stays out of it. If DQ-A = "nothing", the prose methodology's Intention tracker must be told so it stops scoring continuity against behaviour the engine will not deliver.

**Sequencing:** T0.1 (adjudicator) has no gate; T0.2 shares `ExtractionPromptTemplate.cs` with **gate zero** (`ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §3) and rides it; T0.3 (selection) needs the RP-engine gate and lands after D-132/D-146.
**Next:** start at the top of `D161-PROMISE-LEDGER-PLAN.md` §7 once the ruling exists.

---

## 2026-12-02 (later) — D-161 RULED; the model is now the operator's, not the proposal

The operator did not take any of the four DQ-A options as written. The ruling (verbatim: `D161-PROMISE-LEDGER-PLAN.md` ): commitments are **kept**; **many may be open and not all can be kept**; **some are more important**; timing is honoured **next beat, hours away, or the next day**; they **build anticipation** (the sex appointment they are excited about); **they may not be able to wait** (early fulfilment is legitimate); **missed ones are still mentioned**. The defect they named: made, then forgotten next beat, no anticipation — breaks realism.

**Re-scoped, still no architecture change.** Anticipation is the part my proposal under-weighted and it is what makes this feel like a story rather than a ledger. It is expressible without new machinery: a **drift rule on existing dimensions** (`agent.affect.thrill` / `affect.arousal` / `need.sexual`) conditioned on an open, approaching commitment, rendered by the landed per-agent `STATE RIGHT NOW` channel (D-137). Priority needs two validated Tag args (`importance`, and `horizon` on `planned`) plus the Tag allowed-value validation that today's `horizon` drift proves is missing. Lapse and early fulfilment need one settlement fact with five outcomes. Due is computed by a pure helper from the commit clock plus a configured band offset (CEL cannot read a fact's argument — DATA-MODEL .4), never stored.

**Files written this cycle:** plan rewritten (state `designed`/ruled,  RULING LOG,  B1— B7,  N-1— N-8); DRAMA-BACKLOG D-161 rewritten with the ruling and the model; ISSUES I-26c **RULED**; both HOLISTIC-STATE lines updated and a dated ruling entry appended.

**Next:** operator 'go ahead'. Order: T0.1 (adjudicator, no gate) -> T0.2 (rides gate zero, shared `ExtractionPromptTemplate.cs`) -> T0.3 -> B1/B1b (+manifest seed) -> B2 -> B3/B4 -> B5/B6 -> B7 -> the eight night claims. **Unproven:** all of it.
---

## 2026-12-02 (implementation) — D-161 T0.1 + T0.2 landed; the item is D-161, not D-160

**Number collision.** A concurrent session created its own D-160 (the grind family) in the same minutes; it landed first, so it keeps the number and this item is now **D-161** (plan renamed `D161-PROMISE-LEDGER-PLAN.md`; ISSUES/HOLISTIC/F-007 references updated). Pack lineage: their 1.9.23 manifest (`e9c3e7a…`) predated these hint edits; a 1.9.23 rebuild covered both changes (`55ee829a…`), so it was re-stamped **1.9.24** and reseeded. Rows were already correct (`upgraded=0 unchanged=846`); dev DB shows both hints Active at v2.

**What changed in code.** `AdjudicationPromptTemplate.BuildUserPrompt` now takes the `FactTypeEntry` and sends `outcomeClass` + `definition`; its system prompt names commitment facts as established by the utterance. `DramaExtractionClient` resolves the type (`RequireFactType`, `DRAMA-CFG-002` when absent) before judging. `ExtractionPromptTemplate.SystemPrompt` gains the commitment exception. `intention`/`planned` hints widened.

**Evidence:** `AdjudicationPromptTests` 2/2, `CommitmentExtractionTests` 2/2, `DramaExtractionClientTests` 12/12 (incl. the wiring proof), LLM+prompt set 68/68, build 0 errors, pack 1.9.24 seeded. **Unproven:** no night yet — N-1..N-3 in plan §8.
---

## 2026-12-02 (T0.3) — the promise is addressed by EVERYONE it names; 88 reds are pre-existing D-132 debt

**Change.** `StatedIntention` -> `LiveCommitment(AgentId, What, AimedAtAgentId)`; `Addresses(commitment, boundIds)` is the single rule used by `StoryletSelector.ApplyStatedIntention` and by the orchestrator clause. Selection excludes non-addressing candidates only while an addressing one exists; every non-addressing beat carries `StatedIntention.Clause` (both branches, names the promise and the person). `AbandonClause` is gone (no duplicate wording).

**Evidence.** 23/23 `OpeningSituationTests` + `SelectionAlternationTests`; full Drama suite 88F/2261P/81S vs `e39ec408` baseline 88F/2259P/81S — identical failures, +2 tests. Baseline measured in a detached `git worktree` (removed after).

**Reported, not hidden:** 88 pre-existing reds on `RolePlay.Drama` (`drive.pursuit` missing on the fixture agent, `dean|ken` dyad missing, `om.claim` outranking `world.gather`). They are D-132 debt re-grown after the content passes; D-132 must be reopened on this evidence. **Night:** N-2/N-3 still owed.