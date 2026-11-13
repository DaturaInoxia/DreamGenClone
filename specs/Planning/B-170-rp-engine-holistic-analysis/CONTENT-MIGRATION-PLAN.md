# B-170 - Content Migration and First-Run Plan (round 4b, 2026-11-03)

| Field | Value |
|---|---|
| Status | **ACCEPTED 2026-11-03 - binding.** Closes the content and UI gap the operator raised after round 4. |
| Owner | The architect and the implementation-planning session. The operator never authors content to make the engine run. |
| Authority | Second only to `ARCHITECTURE-V2.md` (decisions A-31..A-37, invariants I-15..I-17, finding X1) |
| Round 4c | 2026-11-03: conversion follows the no-script rules (section 4.1; ARCHITECTURE-V2 I-18, A-38..A-44). The knowledge in the legacy content migrates; its track (phases, gates, beat sheet, directive prose) does not |
| Round 4d | 2026-11-03: profiles are converted into layered presets per B-193 (not fitted as they are); the pack never fixes what a scenario leaves open - session genesis fills it for every session (ARCHITECTURE-V2 A-45..A-47, I-19) |
| Planning | 2026-11-03: the S2 manifest is `CONTENT-S2.md`; the pack format is `DATA-MODEL.md` section 10; the profile conversion map is B-193 `DESIGN-SPEC.md` section 9 |
| Evidence | Tracked snapshot DB inventory 2026-11-03 (queries `DreamGenClone.DbQuery/queries/b170-*.sql`), the `specs/v2/ThemeDefinitaions/` corpus, and content held in code (`SeductionArchetypeCatalog`, the primer's global rule, `WifeWillingnessCalculator`, `RolePlayDerivedFormulaEvaluator`) |

---

## 1. The gap (honest account)

After round 4 the operator asked whether the plan left a large gap. It did, in three places:

1. **Content ownership.** Seed content was a late track (W17, slice S8) described as "authoring" with "operator
   review", and the earlier round-2 position "legacy content may be purged; new-format-only, no conversion tooling"
   (D-03, E15) was read as "start the content from scratch".
2. **First run.** No requirement said a new session must start and run with no one entering data.
3. **Editors.** "One generic catalog editor" risked exactly the wireframe UI the operator rejects.

The mechanisms in `ARCHITECTURE-V2.md` do not change. The deliverable does: **the legacy content is the source of the
Drama catalogs, migrating it is part of the epic, and the epic is not done until a new session runs on first start
with migrated content and complete editors.** "Purge" applies to legacy code, tables, and formats - never to the
knowledge in the content.

## 2. Requirements (binding)

| ID | Requirement |
|---|---|
| R-1 | **First-run completeness.** After the epic, a Drama session can be created from every existing scenario and auto-played to completion with zero manual data entry and zero validation errors. |
| R-2 | **Migration is an epic deliverable.** Every Drama catalog kind ships entries migrated or derived from the legacy data and the corpus. |
| R-3 | **Provenance and description.** Every seeded entry records its sources (legacy table + row ids, corpus file + section, or `generated: <method> from <inputs>`) and a plain-language description of what it does at runtime. |
| R-4 | **Guided editors.** Every catalog kind is editable through editors that meet `ARCHITECTURE-V2.md` section 18.1 (no wireframes, no raw ids, no required JSON). |
| R-5 | **Re-runnable migration.** Converters are deterministic and idempotent; the content pack is versioned; seeding never overwrites operator-edited entries. |
| R-6 | **Coverage grows per slice.** Each slice migrates the content its mechanisms need, so every gate runs on real migrated content - never on hand-made test content. |
| R-7 | **No script (round 4c).** Converted content keeps the legacy knowledge and drops the legacy track: no stages, no counters or threshold gates, no arc direction in contracts, an owner for every situation, and independent agendas for every principal agent (section 4.1). |
| R-8 | **Every session individualized (round 4d).** The pack holds presets, ranges, and stated facts; whatever a scenario leaves open is filled per session by genesis, never fixed in the pack (ARCHITECTURE-V2 A-45, A-46). |

## 3. Legacy content inventory (tracked snapshot DB, 2026-11-03)

Re-run the `b170-*` queries against the operator's working database before the conversion runs; the converters are
data-driven, so larger counts change volume, not design.

| Dataset | Rows | Notes |
|---|---|---|
| Scenarios | 3 | **The Party** (Becky = Wife, Dean = OtherMan, husband = the operator's persona; 5 locations; early evening -> next morning). **Campground Intimacy** (Ken = Husband, Dean = OtherMan, Becky = Wife; 5 locations; 2+ week midsummer stay; world rules on line-of-sight and near-misses). **Forbidden Renovation** (description only: no cast, no locations, no timeframe). |
| Templates | 19 | 4 character (Becky, Dean, Ken, Sam), 10 location, 5 scenario-guidance (confession, dominance, forbidden-risk, infidelity-brief-disappearance, threesome-spontaneous-exclusion-v2) |
| CharacterProfiles | 46 | 17 husband, 16 wife, 13 other man; 5-stat baselines + encounter stats + descriptions |
| BackgroundCharacterProfiles | 0 | Supporting cast does not exist yet |
| RoleDefinitions | 4 | Husband, Wife, The Other Man, Background Characters |
| RPThemes | 17 (13 enabled) | v2/v3/v4 clones of 5 families |
| RPThemePhaseGuidance | 85 | Guidance + directive prose per theme x phase |
| RPThemeAIGuidanceNotes | 336 | KeyScenarioElement 90, InteractionDynamics 66, HardConstraint 57, Avoidance 54, Variation 25, ScenarioDistinction 24, FitPattern 11, FitNote 8, FitFormula 1 |
| RPThemeGuidancePoints | 18 | Emphasis / avoidance per phase |
| RPThemeKeywords | 1,701 | 42 groups |
| RPThemeStatAffinities / StatDecayOverrides | 85 / 63 | |
| RPThemeFitRules / clauses | 27 / 109 | |
| RPThemeNarrativeGateRules / NarrativeGateProfiles | 210 / 2 | |
| RPThemeSemanticEventMappings / StatMappings | 165 / 230 | 48 distinct event ids; about 30 have descriptions |
| RPThemeSuccessorLinks / machines | 8 / 2 (10 states, 8 transitions) | |
| RPThemeProfiles / assignments | 3 / 18 | |
| ToneProfiles | 5 | Emotional, Suggestive, Sensual, Erotic, Hardcore - scene, prose, voice, tone, focus, heat directives |
| StyleProfiles / PhaseRuleOfThumb | 2 / 6 | |
| ClimaxBeatEntries | 32 | 8 stages (clothed contact, undressing, intimate touch, sustained manual, oral initial/building/intense, penetrative) with hint lists |
| RPPositions / steer matrix / finishing matrix | 25 / 54 / 3 | Positions tiered low / medium / high |
| RPFinish* vocabularies | 40 | Locations 16, facial types 6, receptivity 8, his control 3, transition actions 7 |
| Stat keyword categories / rules | 12 / 98 | |
| Willingness / resistance / husband-awareness profiles | 1 / 1 / 4 | Husband awareness is an obsolete type |
| ThemeCatalog / ThemePreferences / ThemeProfiles | 10 / 7 / 1 | Story-analysis tiers, including HardDealBreaker |
| ScenarioEngineSettings | 1 | |
| Corpus | 7 files | `seduction.md`, `infidelity-public-facade.md`, `infidelity-public-facade-discovery.md`, `infidelity-brief-disappearance.md`, `threesome-spontaneous-exclusion.md`, `character-stat-presets.md`, `theme-template.md` |

## 4. Fate map (legacy -> Drama catalog)

Method: **D** = deterministic converter (code; inexpensive agents). **L** = LLM-assisted conversion (conversion prompts
written by the implementation session, run on DeepSeek flash through the harness host - section 8; validated; output
committed to the content pack). **G** = new content generated from the listed inputs (same pipeline; validated).

| # | Legacy source | Drama catalog kind | Method | Slice | How |
|---|---|---|---|---|---|
| 1 | ToneProfiles (5) | `IntensityRung` | D | S2 | 1:1; every directive copied; phase-offset columns dropped |
| 2 | StyleProfiles (2) + PhaseRuleOfThumb (6) | Writing style + rung directives | D | S2 | Style copied; rules of thumb attached to rungs through a fixed phase -> rung map |
| 3 | ClimaxBeatEntries (32) | `Storylet` (physical escalation, per pair) | D + L | S2 | One storylet per sub-beat with the pair (initiator + partner) as roles; prerequisites are the pair's prior intimacy facts, forming a partial order (A-41) - not "the previous sub-beat in this episode"; any rung can end the encounter (refusal, interruption, being noticed, satisfaction) and the next encounter starts from the pair's history; crossing-class checks at the first-time beats (first kiss 1c, tops removed 2b, lower undressing 2d, first intimate touch 3a/3b, first oral 5a/5b, first entry 8b); hints -> contract must-include texture; `MinTurnsBeforeAdvance` is dropped (dwell comes from tempo and repeated rungs); L writes stop conditions |
| 4 | RPPositions (25) + steer matrix (54) + finishing matrix (3) + RPFinish* (40) | Vocabulary entries + CEL selection rules | D | S4 | Each matrix band row becomes a CEL predicate over migrated dimensions; positions and finish vocabularies become contract vocabulary |
| 5 | RPThemes (13 enabled families) | `TendencyBundle` (capped bias over storylet tags) + `ArcRecognizer` | D + L | S2 (3) -> S4 (all) | v2/v3/v4 clones merge into one tendency whose tags select its situations; labels, descriptions, and ScenarioDistinction notes kept; the theme's arc becomes a recognizer with at least two basins (A-38, A-42), never a stage list |
| 6 | StatAffinities (85) + StatDecayOverrides (63) | Tendency pressure weights + drift effects | D | S3 | Through the stat -> dimension map (section 6) |
| 7 | RPThemeKeywords (1,701) + stat keyword rules (98) | `FactType` texture vocabulary | D | S3 | |
| 8 | Phase guidance (85) + guidance points (18) + AI notes KeyScenarioElement / InteractionDynamics / Variation (181) | `Storylet` (situations with an initiator, an intention, and state preconditions) + moment-level contract clauses | L | S2 (Party tendencies) -> S4 (all) | Each theme x phase text is mined for the situations it describes; each becomes a storylet whose preconditions are the state that situation needs (presence, privacy, the pair's history, needs, beliefs) and whose initiator is the character who wants it. The phase name is dropped - it never becomes a stage, tag, or precondition (section 4.1). Arc-direction language is dropped (A-43); concrete behaviors become must-include / must-not clauses for the moment; guidance points -> must / must-not |
| 9 | AI notes Avoidance (54) | Contract must-not clauses (tendency-scoped) | D + L | S2 -> S4 | |
| 10 | AI notes HardConstraint (57) | `BoundaryRule`, must-not clause, or channel rule | L (classify) | S2 -> S4 | Each note classified; for example "exposure acts hidden from husband" becomes a covert-channel requirement |
| 11 | AI notes FitPattern / FitNote / FitFormula (20) + fit rules (27 / 109) | `ReasonDefinition` entry conditions + role eligibility CEL | D + L | S3 | Stat clauses translated to CEL over migrated dimensions |
| 12 | Gate rules (210) + gate profiles (2) | Calibration data for check propensities (never gates) | D | S4 | Stat thresholds tell the conversion where a propensity should be high or low (A-40); counter-based rules are dropped; nothing becomes a precondition |
| 13 | Semantic event mappings (165 / 48 ids) + stat mappings (230) | `FactType` (global) + CEL effects | D + G | S2 | 48 types carried; missing descriptions generated; stat deltas mapped to dimension deltas; knowledge types added (section 7) |
| 14 | Successor links (8) | `Interest` terms | D | S4 | After the predecessor tendency's milestone facts, the successor tendency's situations become more interesting; no tendency switching at runtime |
| 15 | Machine definitions (2) | `ArcRecognizer` basins + the situations their states describe | D + L | S4 | States become basins or milestone patterns; transitions become storylets with causal preconditions - never a state machine |
| 16 | CharacterProfiles (46) | `CharacterPreset` entries in the B-193 layered model - 6-8 personality presets per role (O-11) | D + L | S2 (Party cast) -> S3 (all) | Split by what each profile really is (B-193 section 3): personality -> personality presets; Neglected, Workaholic, Trapped, Resentful -> marriage or circumstance presets; Cuckold, Hotwife, Swinger, Stag, Vixen -> sexual-self dispositions + an optional starting arrangement; Cheating Wife, Shocked, Suspicious, Trying-to-Recover -> backstory options or reachable states, never starting identities; Coworker, Ex-Boyfriend, Boss -> origin types + a personality preset; duplicates merge; encounter stats -> dispositions via the section 6 map; render instructions in notes -> contract rules derived from state; description kept as voice |
| 17 | HusbandAwarenessProfiles (4) | Disposition presets folded into priors | D | S3 | |
| 18 | Willingness / resistance profiles + `WifeWillingnessCalculator` + derived formulas (13) | CEL propensity expressions (data) | D | S2 | Formulas become CEL propensity entries; their thresholds become calibration data, never gates (A-40) |
| 19 | RoleDefinitions (4) | Role catalog (role-agnostic) | D | S2 | |
| 20 | Scenarios (3) | Scenario setup + `TimeframeProfile` + locations + agents | D + L | S2 (The Party) -> S5 (others) | Facts the scenario states (plot, goals, conflicts, world rules, timeframe, locations) are migrated; world rules -> boundary or perception rules; timeframe text -> timeframe profile; opening guidance -> opening storylet without the hardcoded "settled couple" premise. What the scenario leaves open (backstory, origins, reasons) is filled per session by genesis (A-45, A-46) |
| 21 | Character templates (4) + scenario characters | Cast templates + stated dyad facts | D + L | S2 | Stated facts are kept (Becky's sex with Ken "a few times a year" -> low frequency, low satisfaction); everything else about origins, the sex life, desires, fantasies, limits, and initial beliefs is proposed per session by genesis |
| 22 | Location templates (10) + scenario locations (+ B-168/B-169 nodes) | World locations | D | S2 | |
| 23 | Scenario-guidance templates (5) | `Storylet` sets (confession, dominance, forbidden risk, brief disappearance, threesome exclusion) | L | S4 | |
| 24 | RP theme profiles (3) + assignments (18) | Session tendency presets | D | S4 | |
| 25 | HardDealBreaker tiers + the primer's same-sex rule | `BoundaryRule` | D | S2 | |
| 26 | `SeductionArchetypeCatalog` (8) + `otherman-*` events | Other-man tactic storylet sets + prior tags | D + L | S3 | |
| 27 | ScenarioEngineSettings (1) | Engine settings entries still meaningful | D | S2 | |
| 28 | Corpus (7 files) | `ReasonDefinition` + storylet sources + prior calibration | L | S2 (starter reasons) -> S3 (catalog) | |

### 4.1 No-script conversion rules (round 4c, binding; ARCHITECTURE-V2 I-18, A-38..A-44)

The legacy content is a script: phase guidance tells the model what to write at each stage, gate rules time the
stages, and the beat sheet walks every encounter up the same ladder. Migration keeps the knowledge and drops the track.

1. **Phases disappear.** A phase name only tells the conversion which state a situation belongs to (little shared
   history versus established intimacy); it never becomes a stage, a precondition, or a tag that selection reads.
2. **Every situation has an owner.** A storylet names the character who wants it (initiator + intention) or `World`.
   Text in which the theme "makes" a character act becomes a situation that character wants under stated conditions.
3. **Every principal agent gets agendas of its own.** For each scenario the conversion also produces situations the
   husband, the other man, the wife, and the background cast start for reasons unrelated to the transgression
   (enjoying the party, looking after guests, work worries, jealousy, boredom), so the story has independent sources.
4. **Thresholds calibrate, never gate.** Gate rules, stat bands, and willingness thresholds set where propensities are
   high or low; they never become preconditions. Counter rules (turns in phase, minimum turns) are dropped.
5. **Escalation is per pair.** The ladder becomes a partial order over the pair's intimacy facts; an encounter can stop
   at any rung, a later one resumes from the pair's history, and rungs can be skipped when state supports it.
6. **Arcs become recognizers.** Each theme's arc becomes an `ArcRecognizer` with milestone fact patterns and at least
   two basins (for example hidden affair, recommitment, discovered, sanctioned, separated). Nothing reads it to choose
   what happens next.
7. **Contracts describe the moment.** Directive prose is mined for concrete behaviors; arc-direction language ("build
   toward", "escalate", "by the end of the night") is dropped and rejected by the validator lexicon (A-43).
8. **Validated twice.** The validator rejects stage, counter, and arc reads in storylet CEL, storylets without an
   initiator, and arc language in contracts; the headless simulator then runs the scenario's content for many seeds
   and must pass the no-script checks (`EXECUTION-PLAN.md` section 3) before the content pack is committed.

## 5. What the key catalog kinds need and where it comes from

### 5.1 Storylet

| Field | Source |
|---|---|
| Id, description | Migrated row ids + generated plain-language summary |
| Initiator + intention | The character the source text has wanting or starting the situation; intention CEL over that character's needs, dispositions, beliefs, and dyads (A-39); `World` for schedule events, arrivals, and interruptions |
| Roles + eligibility | Theme role language + fit rules -> CEL |
| Preconditions | The state the situation needs: presence and privacy, the pair's prior facts (escalation partial order), beliefs, an active reason for crossing-class checks. Never a phase, stage, step count, or gate threshold (section 4.1) |
| Interest | Generated CEL for dramatic interest (for example the spouse nearby, recent tension); tendency weights are applied by the director, never written into the storylet |
| Checks + propensity | Outcome classes; propensity CEL from the willingness formula, priors, and reason progress; legacy thresholds as calibration only |
| Effects | Semantic stat mappings -> dimension deltas; facts; milestone facts |
| Contract | Moment-level clauses only: ladder hints, concrete behaviors from guidance, guidance points, avoidance notes, hard constraints (A-43) |
| Tags, tempo, intensity band | Tendency family, agenda, outcome class, content tags; the source text's heat -> rung band; tempo from the moment described |

### 5.2 ReasonDefinition (new kind; derived content)

Starter catalog (S2) and full catalog (S3): neglect / attention starvation, intimacy needs gap, reawakening,
curiosity / exploration, opportunity + chemistry, validation / status, thrill (exhibitionism), emotional drift,
resentment, sanctioned (partner-encouraged). Sources: wife profile names and descriptions (Neglected, Dutiful /
Asexual, Curious / Exploring, Drifting, Trophy, Vixen, Trapped), themes (`wife-reawakening`, exhibitionism family),
scenario conflicts ("Being loyal and unsatisfied or unfaithful and fully satisfied like never before"), and
`seduction.md`. Each reason carries entry CEL, progress rules keyed to fact types (for example `husband-neglect-felt`,
`focus-shift`), and the crossing predicate.

### 5.3 Character presets (layered model, final in B-193)

| Layer | Source |
|---|---|
| Personality (dispositions) | Encounter stats + the 5 stats via the section 6 map; text-derived dimensions via L |
| Sexual self | Libido from Desire; desires, fantasies, limits, and attractions from description, notes, and boundary-firmness stats via L; individualized per session by genesis |
| Needs baselines | Desire + description; the marriage preset |
| Role drive | Other man: standing drive + strategy (pursuer / opportunist / mixed) + entanglement tendency, from archetype text via L |
| Circumstances, origin, starting arrangement | Split out of the profiles that fused them (row 16); otherwise from the scenario or genesis |
| Voice | Description + additional notes (render instructions removed) |

## 6. Dimension registry and the stat -> dimension map (initial; finalized in `DATA-MODEL.md`)

| Legacy stat | Drama dimension(s) |
|---|---|
| Desire | `need.desire` (+ arousal baseline) |
| Restraint | `disposition.impulseControl` |
| Dominance | `disposition.assertiveness` (+ dyad power baseline) |
| Loyalty | spouse dyad `commitment` |
| SelfRespect | `disposition.selfRegard` |
| Encounter stats (for example Tension, Connection, receptivity, boundary firmness, voyeurism) | `affect.tension`, dyad `closeness`, `disposition.receptivity`, limit firmness, `disposition.voyeurism` |

> **Amendment 2026-11-09:** this table maps legacy stats to Drama **state**, not prompt gates. The
> voyeur-prompt gate is the scenario character's encounter profile
> (`CharacterProfile.HiddenVoyeur` or `EncounterStats["Voyeurism"] > 45`), snapshotted as
> `CastMember.Voyeur`; `disposition.voyeurism` is ordinary generated state. See
> `DRAMA-LOCATION-BRIDGE-PLAN.md` §3.4.

## 7. Genuinely new content (not in legacy data) - generated by the epic

- Reason catalog (section 5.2) and the dimension registry (about 25-40 dimensions).
- Knowledge fact types: told, asked, lied (with content), confessed, noticed, suspected, discovered, hides-knows,
  feigns-innocence, alibi-believed, alibi-doubted, evidence-found.
- Mundane storylets per scenario setting (party: drinks, games, conversation, the guest-room night; campground: heat,
  campfire, meals, chores; renovation: workdays in the kitchen), generated from scenario text + locations.
- Supporting cast (none exists today): host and guests for The Party, park neighbors for Campground, the contractor's
  crew for Forbidden Renovation - generated agents with priors.
- Dyad origins and backstory: taken from the scenario where it states them; whatever it leaves open is produced per
  session by genesis (A-45, A-46), never fixed in the pack.
- Arc recognizers per tendency family: milestone fact patterns (first flirt, first kiss, crossing, lie, suspicion,
  discovery, confession, recommitment) and at least two basins each; re-entrant episodes (section 4.1 rule 6).
- Agendas for every principal agent and the background cast that are not about the transgression, with intention CEL
  for every initiator (section 4.1 rule 3).
- Forbidden Renovation: cast (wife, absent husband, contractor / old acquaintance, crew), locations, and timeframe
  generated once from its description as the scenario's starting cast - every scenario carries one; genesis only fills
  details (O-14).
- A husband agent for The Party (today the operator persona), controllable by the engine or the operator per session.

## 8. Pipeline

1. **Converters (D)** in `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/` read legacy tables and emit catalog
   entries with provenance. Deterministic, idempotent, unit-tested with fixtures taken from the snapshot.
2. **Conversion runs (L, G)** use versioned conversion prompts kept under `tools/` (approved-tools rule) and execute
   through the W0 harness host (B-177: the real completion client and Model Manager resolution against a database
   copy) on DeepSeek flash (O-5; it handles the explicit source material without sanitising it). The implementation
   session launches them; outputs are validated (CEL, references, coverage) and committed as the content pack. They
   never run at app startup or during normal app use.
3. **Content pack**: one markdown file per entry with front matter, description, sources, and a JSON payload block -
   `content/drama/<Kind>/<entryId>.md` plus `content/drama/pack.json` (format: `DATA-MODEL.md` section 10).
4. **Seeding**: an idempotent, versioned seeder imports the pack into the catalog tables at startup (precedent: the
   existing `SeedDefaultsAsync` services in `Program.cs`) and through a DbQuery named command for portable hosts. It
   inserts missing entries and new versions, never overwrites operator-edited entries, and logs every action. This is
   a data migration, not a runtime fallback: runtime reads only the catalog tables.
5. **Model Manager**: a one-time seed assigns every Drama `AppFunction` to the model currently assigned to
   `RolePlayGeneration` (DeepSeek flash), as explicit rows visible and editable in Model Manager (O-5).
6. **Validation in the test suite**: every pack entry valid; every reference resolves; coverage rules hold (for
   example every principal agent has agendas of its own, every arc recognizer has at least two basins, every enabled
   tendency's basins are reached in the headless runs, every scenario has a complete setup including its starting cast,
   O-14); the no-script checks
   NS-1..NS-8 pass (`EXECUTION-PLAN.md` section 3.1).
7. **First-run test (harness)**: for each scenario, create a Drama session through the same service the UI uses,
   auto-play to completion, and assert no validation errors and no manual input.
8. **Per-session individuation is not seeding (round 4d)**: the pack carries presets, ranges, and stated facts;
   genesis writes each session's seed (A-45, A-46). The first-run test runs genesis in auto-accept mode.

## 9. Coverage by slice

| Slice | Content delivered (migrated or generated; nothing hand-entered by the operator) |
|---|---|
| S2 | The Party end to end: intensity rungs and the timeframe intensity envelope, writing style, per-pair escalation storylets, three party-relevant tendencies (infidelity-brief-disappearance family, infidelity-public-facade family, ntr-open-world) with arc recognizers and basins, starter reasons (neglect, intimacy needs gap, curiosity, opportunity + chemistry), fact types (48 + knowledge types), boundaries, Becky / Dean / husband presets (B-193) with agendas and intentions, individualized per session by minimal genesis, dyads, locations, timeframe, the party's world events, mundane storylets, background guests with agendas; passes the headless no-script checks |
| S3 | All 46 profiles converted into presets per B-193; origin types and compatibility rules; full reason catalog; dyad, intimacy, and origin facts the scenarios state; texture vocabulary; other-man tactic sets |
| S4 | All 13 enabled tendency families with their situations and arc recognizers (basins); positions and finish vocabularies + CEL rules; scenario-guidance storylet sets; session presets |
| S5 | Campground (two-week timeline, schedules, world objects) and Forbidden Renovation (generated cast, locations, timeframe) complete |
| S8 | Completeness audit: coverage rules green for every kind; every entry described; first-run test green for all scenarios |

## 10. Worked examples (illustrative; final shapes in `DATA-MODEL.md`)

- **Ladder beat 1c "First kiss"** -> storylet `ladder.1c.first-kiss`: initiator = whichever of the pair holds the
  pursue intention (attraction and opportunity high, guilt low enough); roles initiator / partner; preconditions "the
  pair has close-contact history (1a or 1b, in any earlier encounter) and no kiss yet; both present; the partner's
  spouse not watching" (unless the arrangement is sanctioned); crossing-class check on the partner with a propensity
  from desire, attraction, impulse control, guilt, and reason progress; accept -> fact `kissed(pair)`, thrill up, guilt
  by conscience; refuse -> attraction and the initiator's confidence down, the partner's commitment up, and the
  encounter ends; contract must-include = the three hint lines; stop condition "end as the kiss deepens - no touching
  under clothing yet".
- **Profile "Neglected Wife"** (Desire 80, Restraint 60, Dominance 40, Loyalty 50, SelfRespect 45; "starved for
  attention and intimacy") splits in two (B-193 DESIGN-SPEC section 9): the marriage preset `marriage.neglected` (her
  attention and intimacy needs high, the husband's attentiveness low, a dead or plain bedroom, her satisfaction low)
  and her dispositions (seduction receptivity 70, boundary firmness 30, emotional engagement 80, discovery caution 50;
  impulse control 60, assertiveness 40, self-regard 45), which widen the ranges of the nearest personality preset.
  Genesis must reconcile the marriage preset with the husband drawn for the session: a caring husband with a neglect
  backstory is a contradiction it reports or resolves (for example, he was absent for years and is now trying -
  `marriage.recovering`).
- **Tone "Sensual"** -> rung 3 with heat "passionate kissing, caressing, exploration ... avoid graphic" and focus "the
  progression of physical intimacy" copied verbatim.
- **Event `near-discovery`** (used by 11 themes) -> load-bearing perception fact type with args {observer, subject};
  effects raise the observer's belief confidence by attentiveness and add tension.
- **ntr-open-world BuildUp guidance** ("establish the three characters ... the Husband is a steady presence; the Other
  Man is present and drawn to the Wife") -> storylets with owners: `World` ordinary-life texture, the other man
  (attraction rising) notices her, the husband (attentive disposition) checks in on her. None of them reads a phase.
  The directive "do not impose a predetermined direction" is a property of this architecture, so it is dropped rather
  than copied (A-43).
- **The husband's own agenda at the party** (no legacy source; generated per section 4.1 rule 3) -> storylets such as
  `husband.enjoy-the-games` (initiator husband; intention: sociability and the party's schedule), `husband.check-in`
  (intention: attentiveness and how long since he last saw her, in clock time), and `husband.drinks-too-much`. When he
  checks in, her attention need drops and the other man's opportunity closes; this is what makes the recommitment
  basin reachable without anyone scripting it.

## 11. Acceptance (binary)

- The first-run test passes for all three scenarios (R-1).
- The catalog validator reports zero errors and every coverage rule holds (R-2).
- Every seeded entry has provenance and a description (R-3).
- The guided-editor checklist (`ARCHITECTURE-V2.md` section 18.1) passes for every catalog kind (R-4).
- Re-running the migration on the same source produces identical entries (R-5).
- The no-script checks pass for every scenario (R-7): the validator's static rules and the headless simulator's
  dynamic checks in `EXECUTION-PLAN.md` section 3.
