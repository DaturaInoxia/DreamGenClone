# FINISH VOCABULARY FIT — adopting the legacy finishing sub-system into the Drama engine

**Status:** analysis only. No product code changed, no content edited, no pack regenerated. This document is the gate for the
operator's decision *"adopt the legacy vocabulary wholesale after doing an analysis to ensure a good fit into the drama engine."*
**Date:** 2026-11-19
**Scope:** the six legacy finish tables in `DreamGenClone.Web/data/dreamgenclone.dev.db` (opened **read-only**), how each concept
maps onto the Drama engine (`pack drama-core@1.2.2`, 145 `Storylet` entries, `entryCount` 432, hash `6b3e0a70…`), and a staged
adoption plan.

**Method.** Every legacy row was read, not sampled: 3 live matrix rows + 54 + 27 archived matrix rows, 16 locations, 8
receptivity levels, 3 control levels, 7 transition actions, 6 facial types, and the 32 `ClimaxBeatEntries` for comparison.
Every claim about the engine below was read from the code or the pack, and is cited by `file:line` or by payload. Nothing
was inferred from memory. Reproduction SQL is in Appendix A; the evidence index is Appendix B.

**Operator decisions already taken (2026-11-19, folded in at §0.1 — not open questions):** (1) the asymmetry continuation
model, finish as event not terminus; (2) the male/female physical attributes become numeric dimensions derived from their
descriptive levels (no separate refractory dimension); (3) oversensitivity is hers, derived from `Sensitivity` and her orgasm
count, and is what makes her stop; (4) the first finish opens the door as a milestone fact; (5) the second-wind question stays
open — §4.7 recommends same-scene/multi-finish with no round object and states what rounds would cost.

---

## 0. Verdict summary

| # | Legacy subsystem | Verdict | Where it lands |
|---|---|---|---|
| 1 | Three bands (Desire / SelfRespect / OtherManDominance) | **needs-state** — the *dimensions* map cleanly, the *bands* do not exist in the engine and legacy has three incompatible definitions of them | `agent.sex.libido`, `agent.disposition.selfRegard`, `agent(other).disposition.assertiveness`; band edges must be re-cut once, as CEL thresholds |
| 2 | `WifeReceptivity` (8 levels) | **needs-state** — a fact-arg vocabulary, **not** a dimension and **not** bands | new `finish` fact, `receptivity` Text arg; `Vocabulary` list `finish-receptivity` |
| 3 | `HisControl` (3) + his/wife behaviour modifiers | **clean** — fact arg + contract clause, both mechanisms exist | `finish.control` Text arg; `contract.mustInclude` / `mustIncludeByRung` |
| 4 | `TransitionAction` (7) + `TransitionInstruction` | **clean** — prose directive = contract clause | `contract.mustInclude`; the legacy instruction is already shaped like one |
| 5 | `RPFinishLocations` (16) | **needs-state** — 14 fit; **2 do not fit at all** (`In Ass`, `On Feet`: no act in the ladder reaches them) | `Vocabulary finish-locations`, `finish.place` Text arg, per-act-family finish storylets |
| 6 | Facial states (6) | **needs-state**, and must be **re-cut**: 2 of the 6 are also location tokens | `finish.face` Text arg + contract texture; remove facial tokens from the location list |
| 7 | The matrix itself (27 / 3 rows) | **clean** — closest precedent is the `ladder.*` family: CEL `preconditions` + `interest` + the weighted draw. **No new rule kind and no engine-side selector** | `finish.*` storylets; the 27-row lookup is re-expressed, not preserved |
| 8 | `ExcludedLocationsJson` (all 81 matrix rows empty) | **does-not-fit as data** — a designed affordance with zero content; the exclusions must be authored, not migrated | `contract.mustNot`, per-finish storylet |
| 9 | Multi-finish, his recovery, her oversensitivity, scene terminus | **needs-state** — the six physical attributes must become dimensions the engine can read (they are prose today), plus one fact shape; **needs-new-kind** for a scene terminus (`endsEncounter` is declared but dead code) | `agent.sex.stamina` / `agent.sex.recovery` / `agent.sex.ejaculationIntensity` / `agent.sex.sensitivity` / `agent.sex.orgasmicCapacity` / `agent.sex.lubrication` derived from the descriptive attributes; `agent.affect.oversensitivity`; `finish` fact; `first-finish`; a real encounter boundary |
| 10 | "First finish opens the door" (milestone) | **clean** — a fact + the theme/tendency mechanisms that already exist | `first-finish` fact; `theme.*` preconditions/`interest`; a new `arc.sanctioned` milestone |

**One-sentence fit:** the legacy vocabulary is *content-shaped*, not *mechanism-shaped* — it is 40 labels plus a band table plus
prose directives, and all of it lands in the engine's existing vocabulary/fact/contract/storylet mechanisms except for (a) the
band edges, which are contradictory across three legacy generations, (b) two locations and two facial tokens that describe acts
the ladder cannot reach, and (c) the multi-finish state, which the legacy vocabulary never modelled at all because it is a
**his-finish-only** subsystem, and which the engine can express only after the physical attributes stop being prose.

### 0.1 Operator decisions folded in (settled — not open questions)

These five were decided on 2026-11-19 and this document analyses *how* to land them, not *whether*:

1. **Continuation model — the asymmetry model, not N-rounds.** A finish is an **event, not a terminus**; a scene may contain
   several; his refractory is state that reads decay and that her acts can lower; hers is multi-orgasmic with oversensitivity;
   scenes end by **satiety, interruption or the clock**.
2. **The male/female attributes already exist as descriptive strings, not numbers** — `PhysicalAttributes.cs:130-150`
   (`EndowmentLength`, `EndowmentGirth`, `Stamina`, `Recovery`, `EjaculationIntensity`; `VaginalTightness`, `Sensitivity`,
   `Lubrication`, `OrgasmicCapacity`), scales in `PhysicalAttributesCatalog.cs:511-608`, carried on
   `CharacterDefinition.cs:64-70` and rendered into the scene prompt at `DramaScenePromptBuilder.cs:494-503`. **The engine
   cannot reason with them**: they are prose only, and no dimension, fact or CEL expression reads them. They must be projected
   to 0-100 dimensions (one ordered mapping per scale, §4.3), keeping the string for the prompt so prose and numbers agree.
   **Do not invent a separate refractory dimension that duplicates `Recovery`** — refractory *duration* is derived from
   `Recovery`, and `Stamina` is time-to-climax (§4.4).
3. **Oversensitivity is hers and is what makes her stop** — raised by her orgasm, derived from her `Sensitivity` and how many
   orgasms she has had this scene, and it ends her participation or forces a change of act (§4.5).
4. **The first finish opens the door** — a milestone fact that the **theme storylets** read through their existing
   `preconditions` and `interest` (not the tendency bundles, which are tag weights only and cannot read a fact, §4.6), with her
   self-regard and boundary state as the second gate.
5. **The second-wind question is unsettled** — recommendation in §4.7, with what rounds would require if it is ever reversed.

---

## 1. Complete inventory of the legacy sub-system

### 1.1 What is in the database, table by table

| Table | Rows | What it is | Key columns |
|---|---:|---|---|
| `RPFinishingMoveMatrixRows` | **3** | the live matrix: one row per `EscalationTier`, `UNIQUE (EscalationTier)` | `DesireBand`, `SelfRespectBand`, `OtherManDominanceBand`, `EscalationTier`, `Primary/Secondary/ExcludedLocationsJson`, `WifeReceptivity`, `WifeBehaviorModifier`, `OtherManBehaviorModifier`, `TransitionInstruction` |
| `RPFinishingMoveMatrixRows_Archived` | **54** | generation 1 (2026-04-20): `3×3×3` bands × **2 profiles** (`global-theme-library`, `5b63fa0d…`) | `ProfileId`, `DominanceBand`, no `EscalationTier`, no `WifeReceptivity` |
| `RPFinishingMoveMatrixRows_Archived_v2` | **27** | generation 2 (created 2026-05-05, archived 2026-05-06): one profile, quantized bands, `WifeReceptivity` added | as live minus `EscalationTier`, plus `ArchiveUtc` |
| `RPFinishLocations` | **16** | where his finish lands | `Name`, `Category` (Internal 3 / External 6 / Facial 4 / OnBody 2 / Withdrawal 1), `EligibleDesireBands`, `EligibleSelfRespectBands`, `EligibleOtherManDominanceBands`, `EscalationTier` |
| `RPFinishReceptivityLevels` | **8** | how she takes it | `Name`, `Description`, `PhysicalCues`, `NarrativeCue`, `EligibleDesireBands`, `EligibleSelfRespectBands`, `EscalationTier` |
| `RPFinishHisControlLevels` | **3** | how he delivers it | `Name`, `Description`, `ExampleDialogue`, `EligibleOtherManDominanceBands`, `EscalationTier` |
| `RPFinishTransitionActions` | **7** | the repositioning beat | `Name`, `Description`, `TransitionText`, `EligibleDesire/SelfRespect/OtherManDominanceBands`, `EscalationTier` |
| `RPFinishFacialTypes` | **6** | her face at the moment | `Name`, `Description`, `PhysicalCues`, `EligibleDesire/SelfRespect/OtherManDominanceBands`, `EscalationTier` |
| `ClimaxBeatEntries` | **32** | the escalation ladder — **already migrated to `ladder.1a`…`ladder.8g`** | `BeatCode`, `StageNumber`, `StageName`, `SubBeatName`, `HintsJson`, `NextBeatCode`, `MinTurnsBeforeAdvance` |

Total legacy finish vocabulary: **40 named rows** (16 + 8 + 3 + 7 + 6) plus **84 matrix rows across three generations**.
The sibling sub-system that shares the design (`RPPositions` 25, `RPSteerPositionMatrixRows` 54 live / 108 archived) is **also
unconverted**; it is not in scope here but it is the reason a general "matrix → CEL" answer is worth getting right.

### 1.2 The 16 locations (complete)

| # | Name | Category | Tier | Eligible Desire | Eligible SelfRespect | Eligible OM Dominance |
|---:|---|---|---|---|---|---|
| 0 | Creampie | Internal | Low | — | — | — |
| 1 | In Ass | Internal | High | 0-29, 30-59 | 0-29 | 30-59, 60-100 |
| 2 | In Mouth Swallow | Internal | Medium | — | — | — |
| 3 | On Tits | External | Low | — | — | — |
| 4 | On Stomach | External | Low | — | — | — |
| 5 | On Back | External | Low | — | — | — |
| 6 | On Ass | External | Medium | — | — | — |
| 7 | On Pussy | External | Low | — | — | — |
| 8 | Pearl Necklace | External | Medium | 30-59, 60-100 | — | — |
| 9 | Facial Open Mouth | Facial | High | 30-59, 60-100 | — | — |
| 10 | Facial Eyes Closed | Facial | Medium | 0-29, 30-59 | — | — |
| 11 | On Face | Facial | Medium | — | — | — |
| 12 | In Mouth No Swallow | Facial | Medium | 0-29, 30-59 | 0-29, 30-59 | — |
| 13 | On Thighs | OnBody | Low | — | — | — |
| 14 | On Feet | OnBody | High | 30-59, 60-100 | — | 60-100 |
| 15 | Pull-out | Withdrawal | Low | — | 60-100 | 0-29 |

Ten of the sixteen declare **no** eligibility at all ("any band"); the six that do are the load-bearing ones (anal, facial
variants, pearl necklace, feet, pull-out). `EscalationTier` is the only column that is populated on every row.

### 1.3 The 8 receptivity levels (complete)

| Sort | Name | EscalationTier | Eligible Desire | Eligible SelfRespect | What the prose is told to show |
|---:|---|---|---|---|---|
| 0 | Begging | High | 60-100 | 0-29, 30-59 | "Hips rocking forward, hands pulling him close, voice pleading." / "She begs him not to stop, her voice barely coherent." |
| 1 | Enthusiastic | High | 60-100 | 30-59, 60-100 | "Body arched toward him, moaning freely, eyes bright." / "Her enthusiasm matches or exceeds his own." |
| 2 | Eager | Medium | 30-59, 60-100 | 30-59, 60-100 | "Soft gasps, body relaxed and open, small encouraging sounds." |
| 3 | Accepting | Medium | 30-59, 60-100 | 30-59, 60-100 | "Steady breathing, relaxed posture, neutral or soft expression." |
| 4 | Tolerating | Medium | 0-29, 30-59 | 0-29, 30-59 | "Quiet, still, eyes averted or half-closed, minimal movement." / "She endures without complaint, though her engagement is absent." |
| 5 | Reluctant | Low | 0-29 | 30-59, 60-100 | "Slight flinch or tensing, hands braced, soft protest sounds." / "She hesitates but does not stop him." |
| 6 | CumDodging | Low | 0-29 | 60-100 | "Turning away, shoulders raised, small recoil at the moment." / "She instinctively angles away, though she doesn't refuse outright." |
| 7 | Enduring | High | 0-29, 30-59 | 0-29 | "Eyes closed, body limp or rigid, no vocal response." / **"She has no say and does not expect one."** |

**This is not a scalar.** `CumDodging` is *avoidance at high self-respect*; `Enduring` is *dissociation at low self-respect*.
The table is a **label for a cell of the (desire × self-respect) plane** — the same plane the matrix enumerates. That single
observation decides §2.2.

### 1.4 The 3 control levels and 7 transition actions (complete)

| Control | Eligible OM Dominance | Example dialogue (verbatim) |
|---|---|---|
| Asks | 0-29 | "Is this okay? Tell me where you want it." |
| Leads | 30-59 | "Come here — I want you like this." |
| Commands | 60-100 | "Don't move. Stay exactly like that." |

| Transition action | TransitionText (verbatim) | Eligible D / SR / OM-D |
|---|---|---|
| Verbal Command | He tells her clearly what is about to happen and exactly where. | — / — / 30-59, 60-100 |
| Holds in Place | His hands tighten on her hips or shoulders, locking her in position. | — / — / 30-59, 60-100 |
| Guides with Hands | He places his hands on her and eases her into the intended position. | — / — / 0-29, 30-59 |
| Pulls Close | He wraps an arm around her and pulls her tight as the finish begins. | 30-59, 60-100 / — / — |
| Steps Back | He pulls back slightly, creating the space needed for the chosen finish. | — / 30-59, 60-100 / 0-29 |
| Kneels | She lowers herself to her knees, positioning herself at his level. | 30-59, 60-100 / 0-29, 30-59 / 30-59, 60-100 |
| Pushes Down | With firm pressure he moves her into the receiving position. | — / 0-29, 30-59 / 60-100 |

### 1.5 The 6 facial states (complete)

| Name | Tier | Physical cues | Eligible D / SR / OM-D |
|---|---|---|---|
| Open Mouth | High | "Lips parted, jaw slack, tongue visible." | 30-59, 60-100 / — / — |
| Eyes Closed | Low | "Lids pressed shut, brows furrowed or relaxed." | — / — / — |
| Eyes Open | Medium | "Direct gaze, pupils dilated, expression intense." | 30-59, 60-100 / 30-59, 60-100 / — |
| Tongue Out | High | "Tongue flat or curled forward, chin tilted up." | 30-59, 60-100 / 0-29, 30-59 / 30-59, 60-100 |
| Cringing Turn-away | Medium | "Head angled aside, eyes squeezed, shoulders raised." | 0-29 / 30-59, 60-100 / — |
| Smiling Acceptance | Low | "Relaxed smile, eyes soft or closed, posture open." | 60-100 / 30-59, 60-100 / 0-29, 30-59 |

### 1.6 The three matrix generations — what actually changed (the design evolution)

The difference the brief anticipated is real, and it is a **three-step retreat from three axes to one**.

**Generation 1 — 54 rows, 2 profiles (created 2026-04-20, archived 2026-04-20).** A full `3×3×3` cube per profile:
Desire `0-49 / 50-74 / 75-100`, SelfRespect `0-29 / 30-59 / 60-100`, Dominance **named** `Low / Medium / High`.
`WifeBehaviorModifier` is free text that is *not* from the receptivity vocabulary ("Broken, no resistance", "No agency",
"Fully controlled", "He commands, she has no say"). Location tokens are a **shorthand vocabulary that is not the 16-row
table**: `Mouth`, `Face`, `Tits`, `Ass`, `Stomach` (bare forms), plus `Creampie`, `Pull-out`, `Pearl Necklace`.
`ExcludedLocationsJson` is `[]` in all 54.

**Generation 2 — 27 rows, 1 profile (created 2026-05-05, archived 2026-05-06).** Same 27 keys and the same band strings, but:

1. `DominanceBand` **renamed and quantized**: `Low/Medium/High` → `0-29 / 30-59 / 60-100` (one numeric vocabulary for all
   three axes).
2. `WifeReceptivity` **added** — the 8-level vocabulary becomes a column instead of free text.
3. Location tokens **canonicalised**: all **27 of 27** rows changed their location lists. The canonicalisation *added*
   tokens rather than only renaming: `Facial Eyes Closed` / `Facial Open Mouth` (mirroring the facial state into the
   location list), `On Back`, `On Pussy`, `In Ass` appear in rows that did not have them; bare `Mouth/Face/Tits/Ass/Stomach`
   became `In Mouth/On Face/On Tits/On Ass/On Stomach`.
4. `WifeBehaviorModifier` text: **byte-identical** to generation 1 (27/27). `OtherManBehaviorModifier` and
   `TransitionInstruction`: byte-identical in all 27 (the OM text is a pure function of the dominance band:
   Asks / Leads / Commands).

**Generation 3 — 3 live rows (created 2026-05-17).** The cube is **collapsed to one axis**:

* `EscalationTier` is added and is the **`UNIQUE` key**; all three band columns are set to the tier name (`Low/Low/Low`,
  `Medium/Medium/Medium`, `High/High/High`), so the three bands are no longer independent.
* `FinishingMoveMatrixSeedService.cs:71-79` shows *why*: a 27-row install "cannot be updated in-place because multiple rows
  share the same derived tier", so it **deletes every row** when `existing.Count > 3` and re-seeds three. The tier is
  derived *from the wife's modifier text* (`:129-140`), i.e. the operator's later code treats the matrix as a **register
  ladder**, exactly like the Drama engine's `IntensityRung` 1-5.
* Live rows, verbatim: Low → `Creampie, On Pussy, On Stomach` + `On Tits, On Back`, `Enthusiastic`, "Enthusiastic, she
  welcomes the finish."; Medium → `In Mouth, Facial Open Mouth, On Tits, On Face` + `Creampie, On Ass, On Back`,
  `Accepting`, "Willing and cooperative."; High → `Facial Open Mouth, In Mouth, In Ass, On Face` + `Creampie, On Ass`,
  **`Enduring`**, **"He commands, she has no say."**

**What that evolution means for the adoption (the important finding).** The operator's own final generation discarded two of
the three bands and kept **one** axis — a register/tier ladder. Adopting "the 3-band matrix wholesale" therefore *reverses a
decision the legacy code itself made in May*; adopting "the vocabulary wholesale" (40 named rows) does not. The plan in §5
takes the vocabulary wholesale and re-expresses the matrix's band logic in CEL, which is the only reading consistent with
both generations.

### 1.7 Internal inconsistencies in the legacy data (report, do not silently fix)

| # | Defect | Evidence |
|---|---|---|
| D1 | **Three Desire band partitions coexist.** Matrix: `0-49/50-74/75-100`. Every `RPFinish*` vocabulary column: `0-29/30-59/60-100`. Code matcher: `<34 / 34-66 / ≥67`. | `RPFinishingMoveMatrixRows_Archived_v2.DesireBand` distinct values; `RPFinishLocations.EligibleDesireBands` distinct values; `FinishingMoveBandMatcher.cs:92-110` |
| D2 | **Two dominance vocabularies**: named (`Low/Medium/High`, generation 1 and the live rows) vs numeric (`0-29/30-59/60-100`, generation 2 and the vocabulary columns). | as above |
| D3 | **`In Mouth` is not in the 16-location vocabulary.** The vocabulary has `In Mouth Swallow` and `In Mouth No Swallow`. `In Mouth` appears in the **live** matrix rows and in all archived generations. | `RPFinishLocations.Name` list vs `RPFinishingMoveMatrixRows.PrimaryLocationsJson` |
| D4 | **Bare tokens in the archives** (`Mouth`, `Face`, `Tits`, `Ass`, `Stomach`) — 6 tokens that name no vocabulary row. | archived `PrimaryLocationsJson` |
| D5 | **Facial states duplicated as locations**: `Facial Open Mouth`, `Facial Eyes Closed` are *both* location rows and facial-type rows; `On Face` is a third overlapping token. | §1.2 rows 9-11, §1.5 |
| D6 | **7 of the 27 generation-2 rows contradict the receptivity table's own eligibility bands** at the band midpoint (e.g. `Accepting` and `Enduring` assigned at Desire `75-100`, where the table allows Desire `≤59`; `Tolerating` assigned at Desire `50-74` although `Tolerating` requires `0-29,30-59`). | recomputation in Appendix A #4 |
| D7 | **The live High row assigns `Enduring` at SelfRespect `High`**, while `Enduring` is eligible only at SelfRespect `0-29`. | live row 3 vs §1.3 |
| D8 | **`ExcludedLocationsJson` is `[]` in all 81 matrix rows.** The exclusion mechanism has never had content. | all generations |
| D9 | **`TransitionInstruction` is the same sentence in all 81 rows** — it is a constant, not per-row guidance. | all generations |
| D10 | The steer-position matrix uses a band value **`Any`**; the finish matrix has no `Any`. Two sibling matrices, two band grammars. | `RPSteerPositionMatrixRows.OtherManDominanceBand` distinct values |

### 1.8 What consumed the matrix in the legacy system, and what consumes it today

**Today: nothing.** The finish tables have *no runtime reader*. The only call sites are CRUD and seeding:

* `RPThemeService.cs:1348-1470` (save/list/delete), `:1560-1810` (the five vocabularies' CRUD), `:1963-2140` (JSON import);
* `FinishingMoveMatrixSeedService.cs` (seed/collapse), `RPFinishLocationSeedService.cs`,
  `RPFinishReceptivityLevelSeedService.cs` (registered at `Program.cs:142,805`);
* `StoryAnalysisFacade.cs:139-180` (pass-through for the analysis UI);
* `FinishingMoveBandMatcher.cs` (band parsing, unit-tested, no production caller outside the above);
* `EncounterSummaryRecord.FinishingMoveId` / `RolePlayStateRepository` column `FinishingMoveId` are **always written
  `null`** (`EncounterSummaryService.cs:82,198`), and the summary text says "Finishing move: unknown".

There is **no prompt section** that renders any of it. `Generation` 3's own seed service is the last code that touched it.
So "the migration never converted it" is exact: the tables survived as *orphaned catalog data*; nothing reads them.

### 1.9 What the ladder already has (and where it stops)

* 32 storylets `ladder.1a`…`ladder.8g`, one per `ClimaxBeatEntries` row, converted by
  `LadderConverter.cs` (band `[level, level+2]` per `BandOf`, `:590-645`; per-rung register sets
  `HintsByRung`, `:361-376`; contract and effects `:557-578`).
* Every rung writes `intimacy-step {a: wife, b: other, code: '<beat>'}` plus `add(affect.arousal, n)` and
  `add(need.intimacy, -n)`; rungs with a crossing write `intimacy-attempt` on the refused branch.
* **The ladder has no terminal edge.** `ladder.8g` is the last code; its `preconditions` include
  `not exists(fact('intimacy-step', …, code: '8g'))`, so it can fire **once** and then the family is exhausted. Its own
  must-include ends with *"The end of it - how it finishes, and what is said after"* — the ladder asks the writer for a
  finish and then has nothing to give it. After 8g the only remaining beats are routine/agenda beats until the clock runs
  out (`CompletionCheck.IsTimelineEnded`, `TimeframeProfile` span).
* `ESCALATION-EVIDENCE-2026-11-19.md` measured the deepest reachable point in 25 beats: **`1g`**, rung 4, 7 rungs. That
  distance matters for verification (§5).

---

## 2. Fit mapping, concept by concept

### 2.1 The three bands → existing dimensions (verdict: needs-state)

The engine **already decided** this mapping during the migration, in one ratified table:

`EventTypeConverter.StatToDimension` (`EventTypeConverter.cs:23-32`, "B-193 DESIGN-SPEC section 3.1"):

| Legacy stat | Drama dimension | Notes |
|---|---|---|
| `Desire` | `agent.sex.libido` | **not** `affect.arousal`. `CharacterPresetConverter.cs:85-88` additionally refuses to put Desire in a preset range because `sex.libido` is `GenesisRule`-seeded (`GEN-007` conflict) |
| `SelfRespect` | `agent.disposition.selfRegard` | moves on its own: `cum-on-face` writes `-2`, `degraded` `-4`, `boundary-asserted` `+3` |
| `Dominance` | `agent.disposition.assertiveness` | a property of *the man in question*, so `agent(other).disposition.assertiveness` |
| `Restraint` / `Loyalty` / `Tension` | `impulseControl` / `conscience` / `affect.tension` | not used by the finish matrix |

**So the three bands land on three existing dimensions and no new state is needed for the mapping itself.** Two mismatches
must be stated:

1. **`OtherManDominanceBand` vs the dyad.** Legacy Dominance was a character stat of the other man. The engine also has
   `dyad.power` (0-100, symmetric-capable, `DimensionRegistry.cs:32-36`) which is the *relational* reading of the same thing
   and which a finish actually depends on (he can only command if the dyad permits it). Recommendation: gate on
   `agent(other).disposition.assertiveness` (the ratified mapping) and **write** `dyad.power` from the finish effect, rather
   than gating on the dyad (which the content cannot seed reliably).
2. **Desire is slow, heat is fast.** `sex.libido` is a trait that a rung moves by 0-2 and a night barely changes; the *heat*
   of the moment is `affect.arousal` + privacy + history, computed by `IntensityExecutor.Heat` (`IntensityExecutor.cs:181-197`).
   The matrix's Desire band is a **character property**, the finish's register is **heat**. Adopting the bands must not be
   read as "the finish's intensity band" — that is the engine's job, per storylet `intensityBand` and A-41.

**The bands themselves do not exist in the engine.** Facts:

* `DimensionDefinition` has **no bands field** (`DimensionDefinition.cs:7-20`); the band schema in
  `DIMENSION-BANDS.md §3.1` is an explicit **proposal** ("Status: design + content proposal. No production code changed",
  line 3), and it says bands are a *reading*, never a rule (`§9.4`: "nothing in the engine may branch on a band index").
* There is no CEL `band(...)` function (`CelFunctions.cs`, and the type checker's function table `CelTypeChecker.cs:24`).
  Band membership is written as **plain numeric comparisons** — which is what every existing storylet already does
  (`agent(wife).affect.arousal >= 20`, `disposition.boundaryFirmness >= 60`).
* The three legacy partitions (§1.7 D1/D2) and the operator's genesis frame (**Low 10-30 / Mid 35-65 / High 70-90**) do not
  agree. Note the genesis frame does not even tile 0-100: it leaves 30-35 and 65-70 undefined, and below 10 / above 90
  undefined. The code matcher uses `<34 / 34-66 / ≥67`.

**Smallest honest resolution:** author **one** band table as a set of CEL threshold triples, once, and use it everywhere:

```
low:  agent(x).<dim> <= 33
mid:  agent(x).<dim> >= 34 and agent(x).<dim> <= 66
high: agent(x).<dim> >= 67
```

That is exactly `FinishingMoveBandMatcher.TryMatchNamedBand` (the only place legacy defined named bands numerically), and it
is the one partition that tiles 0-100 without gaps. If the operator prefers the genesis frame, it must be understood as a
*five-band* frame (cold / low / mid / high / saturated) and the finish content must be authored against that, not against the
legacy matrices. Either way the edges are **content**, not code.

### 2.2 `WifeReceptivity` (8 levels) → **fact vocabulary**, not a dimension and not bands

Recommendation: **a Text argument on a new `finish` fact**, whose allowed values are the 8 names, plus a `Vocabulary` list
`finish-receptivity` carrying the prose assets. Justification, in the order that decided it:

1. **Name collision.** The engine already has `agent.disposition.receptivity` (0-100: how open she is to an approach at all;
   presets give `wife.reserved` 0-15 and `om.dominant` 55-75). A second "receptivity" dimension — even as an enum — would be
   a permanent ambiguity in every prompt and every editor. This alone rules the dimension out.
2. **It is not a scalar.** §1.3: `CumDodging` (avoid at high self-respect) and `Enduring` (dissociate at low self-respect) are
   orthogonal to the Begging→Tolerating axis. A dimension demands an order; the vocabulary has none that survives inspection.
3. **It is derived, not independent.** Every level's own eligibility is a rectangle in the (desire, self-respect) plane — i.e.
   the 8 levels are a **cell label of the same plane the matrix already enumerates**. Storing both the bands and a "level
   dimension" would be two sources of truth for one fact.
4. **The engine's precedent for an enumerated event label is a Text arg**, not an enum dimension: `intimacy-step.code`
   (`1a`…`8g`), `scene-beat.code` (`world.arrival`, …). Only one enum dimension exists in the whole pack
   (`couple.intimacy.type`, `DimensionRegistry.cs:56`) and it is *not* writable by effects and *not* readable per event.
5. **It must be readable after the event.** Aftermath beats need "she endured it" vs "she begged for it". A fact survives;
   `exists(fact('finish', {a: wife, b: other, receptivity: 'CumDodging'}))` is a legal CEL predicate today
   (`FactPattern` args are string|decimal, `CelFunctions.FormatArg`).

If a continuous read is later needed, the honest addition is a **differently named** dimension
(`agent.affect.finishReceptivity`), not a reuse of `disposition.receptivity`.

### 2.3 `HisControl` (3) and the behaviour modifiers → fact arg + **contract clause**

| Legacy field | Lands in | Why |
|---|---|---|
| `HisControlLevels.Name` (Asks/Leads/Commands) | `finish.control` Text arg on the finish fact | selected content, must be readable by aftermath beats and by the analyst; readable today |
| `ExampleDialogue` | `contract.mustIncludeByRung[rung]` as a register example | the contract is the only prose surface the writer receives per beat |
| `WifeBehaviorModifier` ("He commands, she has no say.") | `contract.mustInclude` of the **high-register** finish storylet, per rung | see below |
| `OtherManBehaviorModifier` ("Commands and controls the finish without asking.") | same clause, in the third person | same |

**Where behaviour text must live — the three candidates, decided by evidence:**

* **Not the storylet's `title`/`Description`.** The prompt builders render `Location.Description` and
  `Character.Description` only (`DramaPromptBuilder.cs:561-563`, `DramaScenePromptBuilder.cs:217-219,364-366`). Catalog entry
  titles and descriptions never reach the model.
* **Not `WritingStyle.directivesByRung`.** A style is a session/scenario-level choice (`style.sultry`, one persona's voice)
  and its per-rung sets exist for exactly one purpose: *not deferring the act* at rung 4-5
  (`WritingStyle.cs:8-16`, `style.sultry` payload). A behaviour rule that belongs to "the commanding finish" would leak into
  every beat of the session written at that rung. Wrong scope.
* **Yes: `contract.mustInclude` / `mustIncludeByRung`.** This is exactly what the ladder built for this problem: `1a`'s
  must-include at rung 1-2 is tender, at rung 4-5 it is explicit (`HintsFor`, `LadderConverter.cs:322-376`), and the contract
  builder picks the set for the rung actually rendered (`ContractBuilder.cs:1350-1360`). A finish's register *is* the same
  problem, one axis deeper: the **tier** of the finish selects the clause, and the **rung** of the beat selects its wording.
  So the honest shape is `mustIncludeByRung` keyed 1-5, with the tier selection happening at **storylet** level (three finish
  registers = three storylet variants, or one storylet whose band is the register).

**The consent problem in this field** is not a formatting detail; see §6.2. "He commands, she has no say" is a behaviour
clause the engine's boundary model would normally forbid producing, and it sits on the **live** high row.

### 2.4 `TransitionAction` (7) → **prose directive** (contract), not state

`Verbal Command`, `Holds in Place`, `Guides with Hands`, `Pulls Close`, `Steps Back`, `Kneels`, `Pushes Down` are
choreography: they describe *how* the repositioning happens, not a state anything later reads. Verdict: **clean** — they are
contract text, and the legacy `TransitionInstruction` is *already* a directive-to-the-writer, identical in all 81 rows:

> "If current positioning does not allow the finish location, include an explicit repositioning beat before the finish."

So the sub-system's own shape confirms the reading: 7 named actions (content vocabulary) + 1 instruction (contract clause).
Recommendation: the 7 actions become a `Vocabulary` list (`finish-transitions`, carrying `TransitionText`), and each finish
storylet takes **one** action per register as a contract clause (e.g. high/commands → `Holds in Place`; low/asks →
`Guides with Hands`), with the constant instruction promoted to the finish family's shared clause. Two of the seven
(`Holds in Place`, `Pushes Down`) are the physically coercive ones and inherit the §6.2 problem.

### 2.5 `RPFinishLocations` (16) → vocabulary + fact arg + **act-family storylets**; 2 do not fit

Recommended landing, in three parts:

**(a) The names are a vocabulary** (`Vocabulary` list `finish-locations`, 16 entries, each carrying the legacy
`Description`/`Category`/`EscalationTier` in its entry description). The `Vocabulary` kind already exists
(`Vocabulary.cs:6-9`, validated at `PayloadSchemaValidator.cs:836-844`) and is the pack's home for exactly this kind of list
(`sexual-tags`, `attraction-tags`, `agenda-tags`, `arc-direction-lexicon`, `leak-lexicon`).

**(b) The chosen location is a fact argument** (`finish.place` Text). Nothing else in the engine can record "which one
happened" in a way later beats can read.

**(c) "A handjob cannot creampie" is an act-availability precondition, and the cleanest expression is one finish storylet
per act family, each with its own allowed-location contract.** The engine has no wildcard on fact args, but it does not need
one, because **the ladder is a causal partial order**: reaching `8b` (first entry) implies every earlier rung was at least
attempted. So one `exists()` on the deepest code of the family is a complete reachability test:

```
# penetrative finish (Creampie / On Pussy / On Back / Pull-out)
present(wife) and present(other) and together(wife, other)
and exists(fact('intimacy-step', {a: wife, b: other, code: '8b'}))
and since(fact('finish', {a: other}), none: 9999) >=
    clamp(70 - 0.55 * agent(other).sex.recovery - 0.25 * agent(other).affect.arousal, 10, 70)   # §4.4
...

# manual finish on him (On Tits / On Stomach / On Face / In Mouth / On Thighs)
and exists(fact('intimacy-step', {a: wife, b: other, code: '4a'}))   # or 6b / 7b, deeper supersedes

# oral finish on her — hers, not his (see §6.1: no legacy vocabulary exists for this)
and exists(fact('intimacy-step', {a: wife, b: other, code: '5a'}))
and agent(wife).affect.oversensitivity <= 55                                                 # §4.5
```

The location *set* then lives in the storylet's contract, which is where the engine already keeps "what this beat may
contain": e.g. the penetrative finish's `mustInclude` says "it ends inside her or on her", its `mustNot` says "not on her
face, not in her mouth" (must-not term checking is **on**: `verifier.default.deterministic.mustNotTermCheck: true`,
`mustIncludeTermCheck: false` — see §3.5). This is the "available location depends on the acts reached" requirement,
expressed with two mechanisms that exist.

**Two of the sixteen do not fit — this is a content gap, not a modelling one:**

| Location | Why it cannot be reached |
|---|---|
| `In Ass` | The ladder has **no anal act at all**. `8a-8g` is vaginal penetrative (`8b` "First entry … feeling the stretch and fullness"; the stage name is *Penetrative*, the codes are the vagina). No code, no fact type, no storylet mentions anal. `In Ass` is a **primary** location in the live High row and in 9 of the 27 generation-2 rows. |
| `On Feet` | No foot act exists either (no `RPPositions` row, no ladder rung, no fact type). It is eligible at Desire ≥30 with OM Dominance ≥60 — a high-band location with no reachable act. |

Both are reported, not dropped. Options for the operator (§5 S1/S2): (i) accept them as vocabulary rows that are simply
never selectable until the ladder gains the act (honest, zero risk, but dead content), or (ii) add the two missing acts to
the ladder (a content change to `ladder.*`, out of scope of the vocabulary adoption), or (iii) scope them out with an
explicit note in the vocabulary entry. The brief forbids silently dropping rows, so (i) is the default.

A third, softer mismatch: `In Mouth` (§1.7 D3) appears in the **live** rows but not in the vocabulary. Adoption must decide
whether the 16 names are the vocabulary and `In Mouth` maps to `In Mouth Swallow` / `In Mouth No Swallow` (which is a
*swallow* distinction, not a location distinction), or the vocabulary is extended. Recommendation: map `In Mouth` →
`In Mouth Swallow` for selection and keep the swallow distinction as a **contract clause + a second fact arg**
(`swallow`: yes/no), because "she swallowed" is otherwise unrecordable.

### 2.6 Facial states (6) → **fact arg + contract texture**, re-cut away from the location list

Same reasoning as §2.5: it is an observable state at the moment, it must be recordable, and the engine's home for that is a
Text arg (`finish.face`). It is *also* the most direct source of the writer's physical detail, so each facial entry's
`PhysicalCues` becomes a `mustIncludeByRung` clause on facial finishes.

**Re-cut required:** `Facial Open Mouth` and `Facial Eyes Closed` are currently *location rows* **and** facial states, and
`On Face` is a third overlapping name (§1.7 D5). Adopting the 16 locations and the 6 facial states wholesale would give the
engine two ways to say the same thing — and the archives prove the collision is real: generation 2 lists
`Facial Open Mouth` *as a primary location*. Recommendation: the location vocabulary keeps `On Face` (a target), the facial
vocabulary keeps `Open Mouth` / `Eyes Closed` / `Eyes Open` / `Tongue Out` / `Cringing Turn-away` / `Smiling Acceptance`
(a state), and `Facial Open Mouth` / `Facial Eyes Closed` are **retired as locations with a written mapping** to
(`On Face`, `Open Mouth`) / (`On Face`, `Eyes Closed`). That is a rename the converter performs and logs, not a silent drop:
the report should list the 2 retired rows and their replacements.

Also note `Cringing Turn-away` overlaps `CumDodging` (a receptivity level) — the same event described on two axes. Keep
both: receptivity is her *intent*, the facial state is what is *visible*; the finish fact can carry both, and the aftermath
content can read either.

### 2.7 The matrix itself → **storylet CEL `preconditions`/`interest` + the weighted draw** (verdict: clean)

The brief asks to compare with `ArcRecognizer`, `TendencyBundle`, `CompatibilityRule` and the storylet selector, and to follow
the closest precedent rather than invent a mechanism. Here is the comparison that decides it:

| Candidate precedent | What it actually does | Why it is not the matrix |
|---|---|---|
| `ArcRecognizer` (`ArcRecognizer.cs:20-32`) | fact-pattern milestones per role binding → a basin; **descriptive only**; "selection, checks and intensity never read this result (I-18)" | would be a direct violation of I-18 to make it select the finish |
| `TendencyBundle` (`TendencyBundle.cs`, `StoryletSelector.TendencyBias:738-791`) | per-session `{tag, weight}` biases multiplied into salience | has **no state predicates and no payload content** — it cannot pick a location or a receptivity |
| `CompatibilityRule` (`click.*`) | dyad dimension effects applied from a CEL `applies` predicate (session/genesis time) | it *applies effects*, it does not select content; and it is dyad-scoped, not per-beat |
| **`Storylet` + selector** (`StoryletSelector.cs:62-71,391-394`) | eligibility (role binding, intention, `preconditions`, boundaries, cooldowns) then a **weighted draw** on `director.select` with `salience = intentionStrength × interest × envelopeFit × tendencyBias` | **this is the matrix**: 3 band tests + act test → eligible; primary/secondary weighting → `interest`; one row wins → the draw |

**Closest precedent: the `ladder.*` family.** It is the same conversion problem already solved once in this codebase — 32
legacy rows → 32 storylets, each declaring its own eligibility, its own interest expression, its own register sets, and
committing a coded fact. The finish family is its sibling: `finish.*`, one storylet per **act family × register**, each
committing `finish {place, control, receptivity, face}`.

**What that means for the 27-row table:** it is not preserved as a lookup. Its *content* is re-expressed:

| Matrix field | Destination |
|---|---|
| `DesireBand` / `SelfRespectBand` / `OtherManDominanceBand` | threshold predicates in each finish storylet's `preconditions` |
| `PrimaryLocationsJson` | the storylet's `contract.mustInclude` (the location is named as the first of the allowed endings) **and** a higher `interest` term for its register |
| `SecondaryLocationsJson` | the same contract clause, listed second ("or across her stomach") |
| `ExcludedLocationsJson` | `contract.mustNot` — **must be authored**; empty in all 81 legacy rows (D8) |
| `WifeReceptivity` | `finish.receptivity` arg + the storylet's register clause |
| `WifeBehaviorModifier` / `OtherManBehaviorModifier` | `mustIncludeByRung` clause of that register |
| `TransitionInstruction` | shared family clause (all 81 rows identical) |
| `EscalationTier` / live 3 rows | the storylet's `intensityBand` (the register) |
| `SortOrder` | irrelevant — the draw is weighted, not ordered |

**Why not an engine-side selector (a new rule kind):** the selector is deliberately generic — its doc comment says it
"never reads an arc recognizer, a step count, or a turn count (I-18)" and that salience "sets the weights, it does not veto"
(`StoryletSelector.cs:62-71`). A `finish`-specific selector would be the first content-shaped branch in the director, would
need its own journal record, its own panel view and its own replay path, and would duplicate eligibility logic that already
exists. The registry of precedents says: if content can express it as preconditions and interest, it must.

**The one thing the storylet mechanism does not give for free** is the *mutual exclusion* inherent in "exactly one row wins".
The weighted draw already gives it (one storylet is chosen per step), so a second finish in the same beat is impossible —
which is correct.

---

## 3. Gaps in the engine, and the smallest addition for each

Legend: **exists** = usable today with no change; **content** = authorable with today's mechanisms; **code** = needs a
non-content change; **mechanism** = needs new engine behaviour.

### 3.1 Fact types

| Need | Status | Smallest addition |
|---|---|---|
| A record of *this* finish (`a` = who finishes, `b` = partner; `place`, `control`, `receptivity`, `face`, `intensity`, `swallow`) | **missing** | one `FactType` (`finish`) with `a`, `b` Agent args + `place`, `control`, `receptivity`, `face`, `intensity`, `swallow` Text args, `category: LoadBearing`, `observability: Observable` (the prose can show it), `outcomeClass: Crossing`. Content only: `PayloadSchemaValidator` already accepts any declared arg list (`FactType.cs`, `ExtractedFact.cs:307-428`). V-007 requires the type to exist before a storylet may write it (`CatalogValidator.cs:948`). |
| The milestone that opens the door | **missing** | one `FactType` (`first-finish`, `a` = wife, `b` = other man, `milestoneCandidate: true`, no effects) + the `finish.first-time` situation (§4.6) |
| His finish / release | exists | `orgasm`, `sexual-release`, `orgasm`-family fact types already exist |
| Her finish | exists but **never written** | `wife-orgasm` (`add(sex.libido, 4)`), `orgasm` — no storylet in the pack writes either (Appendix A #6). Content gap, not an engine gap. |
| A facial landing | exists | `cum-on-face` — again, no storylet writes it |
| An encounter end | exists but **dead** | `encounter-completed` exists; `StoryletOutcome.EndsEncounter` exists and **nothing reads it** (§3.7) |
| Multi-finish counting | exists | `count(fact('finish', {a: other}))` — `CelFunctions.Count` |

### 3.2 Dimensions

| Need | Status | Smallest addition |
|---|---|---|
| Desire / SelfRespect / OM Dominance | **exists** | `agent.sex.libido`, `agent.disposition.selfRegard`, `agent(other).disposition.assertiveness` — no change |
| Relational authority | **exists** | `dyad.power` (write it from the finish; don't gate on it) |
| The six finish-relevant physical attributes | **missing (they are prose today)** | `agent.sex.stamina`, `agent.sex.recovery`, `agent.sex.ejaculationIntensity`, `agent.sex.sensitivity`, `agent.sex.lubrication`, `agent.sex.orgasmicCapacity` (plus, optionally, `endowmentLength`, `endowmentGirth`, `vaginalTightness`). **Not content-only**: `DimensionRegistry.AgentDims` (`DimensionRegistry.cs:17-29`) is *code* and is the source of truth for CEL paths — an entry not in that set fails V-001. Smallest addition: 6-9 lines in `AgentDims` + 6-9 `DimensionDefinition` payloads + the level→value table (§4.3) + one derivation call in `GenesisDraftBuilder.SampleDimensions` (`:393-431`, which already holds the `CharacterDefinition`) |
| His refractory | **not a dimension** | derived: `since(fact('finish', {a: other}), none: 9999) >= clamp(70 - 0.55 * agent(other).sex.recovery - 0.25 * agent(other).affect.arousal, 10, 70)` — no new state, and it does not duplicate `Recovery` (§4.4) |
| Her oversensitivity | **missing** | `agent.affect.oversensitivity` (+ a `DriftRule`) — or, for v1, no state at all: `since(fact('wife-orgasm', {a: wife}), none: 9999) <= 5` is a legal "too soon" predicate today (§4.5 explains why the dimension is still the right call) |
| His arousal (the thing her acts lower) | **exists but never written** | `agent.affect.arousal` is a dimension on every agent; **no storylet writes the other man's**. Content gap, not an engine gap |
| Her multi-orgasmic count | **exists** | `count(fact('wife-orgasm', {a: wife}))` |

### 3.3 CEL predicates

| Predicate | Status | Notes |
|---|---|---|
| `exists(fact(type, {args}))` | **exists** | `CelFunctions.Exists` |
| `count(fact(...))` | **exists** | `CelFunctions.Count` — returns decimal, compare with `>=` |
| `since(fact(...), none: N)` | **exists** | `CelFunctions.Since`; returns story minutes; `none` is mandatory (V-009) |
| String equality on a fact arg (`place: 'In Mouth Swallow'`) | **exists** | pattern args are string|decimal (`FactArgs.cs`), proposition key normalises them |
| Numeric band comparison | **exists** | plain `>=` / `<=`; there is **no `band(...)` function** and no named-band vocabulary |
| "Any of codes 4a/4b/4c" | **exists but verbose** | no wildcard/prefix match on fact args. Not needed if each act family keys on its deepest code (§2.5), because the ladder is a partial order |
| `together(a, b)` / `present(a)` / `alone(a, b)` | **exists** | `CelFunctions.cs:103-161` |
| List membership / overlap (`has`, `overlap`) | **exists** | usable for tag lists, not for fact args |
| Validating a fact arg against a vocabulary list | **missing** | today a storylet could write `place: 'On Elbow'`. Smallest addition: an optional `enum: '<listId>'` on `FactArg` validated in `PayloadSchemaValidator` (content/code, small) — or a validator warning only |
| A named band predicate (`band(agent(wife).sex.libido) = 'high'`) | **missing, and recommended to stay missing** | `DIMENSION-BANDS.md §9.4`: bands are a reading, never a rule. Write thresholds; generate them in the converter so authors never hand-write 24 comparisons |

### 3.4 Content kinds and converters

| Need | Status | Smallest addition |
|---|---|---|
| The 40 named vocabulary rows | **kind exists** | 5 `Vocabulary` entries (`finish-locations`, `finish-receptivity`, `finish-control`, `finish-transitions`, `finish-facial`). One new deterministic converter in `Infrastructure/RolePlay/Drama/Migration/` (pattern: `VocabularyConverter.cs`) |
| Per-entry prose assets (`PhysicalCues`, `NarrativeCue`, `ExampleDialogue`, `TransitionText`) | **kind is lossy** | `VocabularyEntry` is `{key,label,description}` (`Vocabulary.cs:3-9`). Smallest addition: two optional strings (`cues`, `example`) on `VocabularyEntry` + optional validation. Alternative (no schema change): fold them into `description` with a fixed `" | "` convention — cheaper, lossier, and the writer would read one blob instead of two fields |
| The finish storylet family | **kind exists** | a `FinishConverter` modelled on `LadderConverter` (bands from register, `mustIncludeByRung`, contract, effects, `cooldown` scoped to a `finish` tag) |
| The face/place/control/receptivity fact type | **kind exists** | 1 `FactType` payload (content) |
| The refractory/oversensitivity drift | **kind exists** | `DriftRule` payloads |
| A new catalog kind for the matrix | **not needed** | §2.7 |

### 3.5 Verifier support

| Need | Status | Notes |
|---|---|---|
| Reject a finish outside the act family | **exists** | the act is a `precondition`; an ineligible storylet cannot be selected |
| Reject prose that lands outside the allowed locations | **partially** | `mustNot` term checking is **on** (`mustNotTermCheck: true`): a `mustNot` clause naming the disallowed locations is checked lexically ("is reported present only when **every** content word appears" — `DeterministicVerifier.cs:100-106`). `mustInclude` term checking is **off** in the shipped policy, so a missing explicit finish is not rejected deterministically; it falls to the model verifier |
| Reject prose that contradicts the planned receptivity/control | **weak** | the contract clause carries the behaviour; the *fact* is extraction-filled and the reconciler decides (§3.6) |
| Enforce that the committed `place` is one of the storylet's allowed set | **missing** | the plan has no "allowed values for a fact arg". Smallest addition: keep the allowed set in `mustNot` (lexical) and add a plan-side `FactArgConstraint` later; until then a deviation is journaled rather than refused |
| A finish-specific verification class | **not needed** | `Crossing` is the class (`outcomeClass` on the fact type) |

### 3.6 Extraction and reconciliation

* A `finish` fact committed by a storylet effect is a **planned** fact: it commits with the beat even if the prose is thin
  (the plan wins), unless a refusal branch withheld it. That is the behaviour the ladder already relies on.
* A `finish` fact that the prose invents is an **extracted** fact: `FactObservability.Observable` means it may reject a step
  as a prose-originated load-bearing fact; the reconciler's pair rule and refusal logic apply
  (`FactReconciler.cs:520-590`). This is why the fact type must be `Observable`: the finish is an event prose can show.
* Nothing today stops a storylet family from committing *two* finishes in one beat; the one-storylet-per-step rule does.

### 3.7 Encounter terminus (the one genuinely missing mechanism)

`StoryletOutcome(... bool EndsEncounter)` is declared (`Storylet.cs:23`), surfaced in the editor
(`DramaKindDescriptors.cs:170`), accepted by the schema — and **read by nothing**. Repo-wide grep for `EndsEncounter`
outside the record declaration returns **one hit: the declaration itself**. There is also **no encounter concept in state**:
grep for `encounter` in `Domain/RolePlay/Drama` returns three comments and the `encounter-completed` fact type nothing writes.

So "a finish is an event, not a terminus" is **expressible today** (a fact is an event), but "the scene ends" is **not**:
the only terminus the engine has is the session's closing (`CompletionCheck`), and a closing ends the **session**, not a
scene. §4 says exactly what to add.

### 3.8 Director panel visibility

| Need | Status |
|---|---|
| "which finish, where, with what register" | **exists automatically**: a committed fact appears under *Facts committed* with its args (`DirectorPanel.razor:157-181` → `DirectorFactView(FactTypeId, Arguments, …)`), so `finish(place=In Mouth Swallow, receptivity=Eager, control=Leads)` is visible with no code change |
| "why was no finish eligible" | **exists**: the candidate table shows every candidate with its failed reasons (`DirectorPanel.razor:27-83`) |
| the resolved intensity **rung** | **missing from the panel** (`DirectorPanelView` has no rung field, `DirectorPanelView.cs:78+`); the rung appears only in the harness transcript header. Relevant because the finish register is rung-driven |
| the finish's allowed set / chosen location, side by side | **missing**; today only the contract text and the committed fact are shown |

### 3.9 Analysers

`tools/analyse-drama-session.ps1` counts `intimacy-step` beats, ladder rungs, rung intensities, places, cast and the
`keep-distance` gate; `tools/analyse-drama-prose.ps1` counts explicit vocabulary per rung. **Neither knows about a finish**:
there is no `finish` counter, no "did the night end in a finish", no per-location tally. Both are small, additive changes
(a `$fin` array + a section).

---

## 4. The multi-finish and scene model (design notes)

### 4.1 What the engine's scene model actually is

There is no `Scene`/`Encounter` object. What exists:

* **A step** is a beat; its prose is "the scene" for verification purposes (`DeterministicVerifier` treats the shared render
  as the scene, `DeterministicVerifyRequest.Scene`), with one recorded `SceneLocationId`.
* **Continuity** is carried by facts (`intimacy-step` chain, `scene-beat`, `noticed`, …) and by the clock, not by a scene
  record.
* **Ends**: only the session closes — `CompletionCheck` schedules a closing storylet when every arc instance rests in a basin
  or the timeline ends; committing it makes the session `Completed` (`CompletionCheck.cs:37-48,99-140`). The 12 arc endings
  are `DramaEndings.cs` (`ending.fling-ended`, …, `ending.marriage-ended`) plus each recognizer's `unnamed`.
* So a "scene can contain several finishes" is, mechanically, **several consecutive steps each committing a `finish` fact**,
  in the same location, inside one `TimeframeProfile` span.

### 4.2 What the adopted vocabulary can express today

| Capability | Expressible now? | State it needs |
|---|---|---|
| A finish is an event, not a terminus | **yes** | `finish` fact (new, content) |
| Several finishes in one scene | **yes** | `count(fact('finish', {a: other}))`; the per-finish draw; a `finish`-scoped cooldown instead of a global one |
| His recovery gates the next finish | **yes, once `Recovery` is a number** | `since(fact('finish', {a: other}), none: 9999) >= clamp(70 - 0.55 * agent(other).sex.recovery - 0.25 * agent(other).affect.arousal, 10, 70)` (§4.4) |
| Her acts lower the effective refractory | **yes, once his arousal is written** | the predicate above: her act raises `agent(other).affect.arousal`, which shortens the required wait. **Gap: no storylet in the pack writes the other man's arousal** (§3.2) |
| Oral-finish-then-penetration is reachable | **yes, with the two rows above** | a "she works him back up" beat (`add(agent(other).affect.arousal, 15)`) + the penetrative finish's precondition; nothing else |
| Her multi-orgasmic | **yes** | `count(fact('wife-orgasm', {a: wife}))`, and the existing `wife-orgasm` fact type |
| Her oversensitivity stops her | **yes, once `Sensitivity` is a number** | `agent.affect.oversensitivity` dimension + the sensitivity-scaled writes and the stop gate (§4.5) |
| Satiety ends the scene | **no** | a satiety predicate + a low-interest "aftermath/close" **situation** (not a closing), or the encounter terminus (§3.7) |
| Interruption ends the scene | **content only** | `world.interruption`, `world.someone-leaves-the-room`, `near-discovery`, `boundary-asserted` already exist as storylets/facts |
| The clock ends the scene | **yes, at session granularity** | `TimeframeProfile.endBehavior: Close`, `CompletionCheck.IsTimelineEnded` |

### 4.3 The attributes that already exist — and the six mappings

All nine intimate attributes are authored as **descriptive strings**, per-character, in `PhysicalAttributes.cs:130-150`, with
their allowed values in `PhysicalAttributesCatalog.cs:511-608`; they are carried on `CharacterDefinition.cs:64-70` and rendered
into the scene prompt's PRESENT block (`DramaScenePromptBuilder.cs:494-503`, e.g. `stamina: …; recovery: …`). **No dimension,
fact, effect or CEL expression reads them** — a solution-wide grep for the three most characteristic fields finds only prompt
formatters and editor paths (`PhysicalAttributesFormatter.cs`, `IntimateBehavioralTextBuilder.cs`, the two drama/RP prompt
builders), and **nothing** inside `Domain/RolePlay/Drama` state, effects, catalogs or the CEL layer (Appendix A #10). They are,
exactly as the operator says, prose the writer sees and the engine cannot reason with.

The projection rule: **one ordered mapping per scale, 0-100, direction fixed per scale, and the string stays in the prompt** so
the number and the prose cannot disagree (the writer reads `recovery: Rapid — recovers in minutes`, the engine reads
`agent(other).sex.recovery = 85`). Blank is **not** zero: `PhysicalAttributes` documents "blank is not 'average', it is 'not
decided'" (`PhysicalAttributes.cs:50-52`), so an absent string must be handled explicitly — see the "absent" row at the end of
this section.

**Stamina → `agent.sex.stamina`** (7 levels; high = long time-to-climax):

| Level (verbatim) | numeric |
|---|---:|
| Tireless — can go for hours | 100 |
| Exceptional — lasts a very long time | 85 |
| Good — well above average endurance | 70 |
| Average — typical duration | 50 |
| Below average — finishes fairly quickly | 35 |
| Quick — rarely lasts long | 20 |
| Premature — almost no control | 5 |

**Recovery → `agent.sex.recovery`** (6 levels; high = fast recovery):

| Level | numeric |
|---|---:|
| Near-instant — ready again almost immediately | 100 |
| Rapid — recovers in minutes | 85 |
| Fast — well above average | 70 |
| Average — typical recovery | 50 |
| Slow — takes a while | 25 |
| Very slow — needs significant time | 5 |

**EjaculationIntensity → `agent.sex.ejaculationIntensity`** (6 levels; high = copious):

| Level | numeric |
|---|---:|
| Massive — forceful and copious | 100 |
| Heavy — noticeably large volume | 80 |
| Above average | 65 |
| Average | 45 |
| Below average | 30 |
| Light — minimal volume | 10 |

**Sensitivity → `agent.sex.sensitivity`** (6 levels; high = exquisitely sensitive):

| Level | numeric |
|---|---:|
| Exquisitely sensitive — reacts to the slightest touch | 100 |
| Highly sensitive | 85 |
| Above average sensitivity | 65 |
| Average sensitivity | 50 |
| Below average sensitivity | 30 |
| Low sensitivity | 10 |

**Lubrication → `agent.sex.lubrication`** (6 levels; high = wet easily):

| Level | numeric |
|---|---:|
| Exceptionally wet — soaks through instantly | 100 |
| Very wet — gets soaked quickly | 85 |
| Easily aroused to wetness | 70 |
| Average | 50 |
| Needs warming up | 30 |
| Slow to lubricate | 10 |

**OrgasmicCapacity → `agent.sex.orgasmicCapacity`** (7 levels; high = easily and repeatedly orgasmic):

| Level | numeric |
|---|---:|
| Multi-orgasmic and easily triggered | 100 |
| Easily orgasmic | 85 |
| Above average — reliably reaches climax | 70 |
| Average | 50 |
| Needs significant effort | 30 |
| Rarely orgasms | 15 |
| Anorgasmic | 5 |

**The other three** follow the same rule and are **optional for the finish model** (prose + interest only, no gate):
`EndowmentLength` (8 levels) → `agent.sex.endowmentLength`: 100, 88, 75, 60, 45, 30, 15, 5;
`EndowmentGirth` (7) → `agent.sex.endowmentGirth`: 100, 85, 70, 55, 40, 25, 10;
`VaginalTightness` (7) → `agent.sex.vaginalTightness`: 100, 88, 75, 58, 45, 32, 18.

**Absent attribute.** Three options, in order of preference: (a) do not seed the dimension and write **no** finish storylet
predicate that reads it (a missing dimension read is a `DRAMA-CEL-003` runtime error, so a storylet that reads it must be
authored only for characters that declare it — the same discipline the paper `CharacterBaseStats` follow: "an absent stat
stays absent rather than becoming a silent zero", `CharacterDefinition.cs:73-80`); (b) seed the scale's midpoint (50) and
record the provenance as `attribute-default`, accepting that a default *is* a decision; (c) make the dimension nullable —
**not available**: every `DimensionDefinition` number is min/max/precision, there is no absent value. Recommendation: (a) for
the finish family, (b) for anything that must have a value.

**Where the projection lives (the smallest bridge).** The strings reach genesis through the character definition, and
`GenesisDraftBuilder.SampleDimensions` (`:393-431`) is the one place a seed's `Dimensions` dictionary is assembled from preset
ranges — it already has the `CharacterDefinition` in hand (`:276`). So the addition is: six `DimensionDefinition` payloads +
six lines in `DimensionRegistry.AgentDims` (`DimensionRegistry.cs:17-29`, **code**, the source of truth for CEL paths) + one
ordered level→value table per scale + a call in `SampleDimensions` that writes the six values with provenance. Nothing else in
the engine changes. `writableBy` should be **`["Genesis"]` only** — these are body properties, not moods, and an effect that
moved them would silently desynchronise the number from the prose the writer reads (§6.7).

### 4.4 His side: stamina is time-to-climax, recovery is refractory duration (no refractory dimension)

**No separate refractory dimension.** `Recovery` *is* the refractory property; duplicating it as `agent.sex.refractory` would
create two sources of truth for one thing (the same defect §2.2 rejects for receptivity). Refractory is therefore a
**duration derived from state**, read directly in the finish storylet's precondition:

```
# ===== his readiness =====
# time-to-climax: a low-stamina man needs less arousal to be at the edge, a tireless one needs more
agent(other).affect.arousal >= 45 + 0.35 * agent(other).sex.stamina
# refractory duration: rapid recovery + her working him up => able again in ~10 story minutes
since(fact('finish', {a: other}), none: 9999)
    >= clamp(70 - 0.55 * agent(other).sex.recovery - 0.25 * agent(other).affect.arousal, 10, 70)
```

`clamp`, decimal arithmetic on registry dimensions and `since()` all exist (`CelFunctions.cs:51-92`); the expression is
deterministic and replayed from the journal. The numbers give: recovery 100 + arousal 90 → the 10-minute floor; recovery 50 +
arousal 60 → ~27 minutes; recovery 5 + arousal 20 → ~62 minutes. Beats are 15-40 story minutes (`LadderConverter` duration),
so a fast-recovery man can finish twice in a scene and a slow one usually cannot — which is the model.

**"Her acts can lower it"** is the `- 0.25 * arousal` term: a beat that works him back up writes
`add(agent(other).affect.arousal, 15)` (effects can write any bound agent's dimension — the ladder writes
`agent(wife).affect.arousal` the same way), which shortens the required wait. **This is the one content gap on his side:
today zero of the 145 storylets write the other man's arousal** (grep: `agent(other).affect.arousal` appears in no storylet
effect). The ladder moves only the wife. So a "his state" beat — or an `add(agent(other).affect.arousal, n)` line on the
existing ladder rungs — must be authored before any of this is observable.

**EjaculationIntensity** is not a gate on *whether*: it is a property of the event, recorded as a `finish.intensity` Text arg
(`light` / `average` / `heavy` / `massive`, from the numeric) and expressed in the contract ("copious", "barely anything"), and
it is the one attribute that can gate a *location*: a `Light` finish cannot reasonably reach `On Face` from a distance, so
facial finishes require `agent(other).sex.ejaculationIntensity >= 30` ("below average" and up). That is the only place the
legacy location table gains a real precondition it did not have.

### 4.5 Her side: oversensitivity is what makes her stop

The mechanism the operator asks for — *she is multi-orgasmic, and the orgasm is what ends her participation* — needs one
dimension and a content-side derivation, because **CEL effects are static strings**: an effect cannot compute
`sensitivity × orgasms`. The engine therefore gets the derivation as a **small ladder of her-finish storylets whose
eligibility encodes the inputs** (the same technique the escalation ladder uses for "how far up we are": the count is in the
precondition, the write is a constant).

**Design formula (the intent):** `oversensitivity ≈ (sensitivity / 100) × (35 + 25 × orgasmsThisScene)`, clamped 0-100.

**Discretised as content (three sensitivity gates × first/subsequent):**

| her orgasm | gate | effect |
|---|---|---|
| first | `agent(wife).sex.sensitivity >= 70` | `set(agent(wife).affect.oversensitivity, 60)` |
| first | `45 <= sensitivity <= 69` | `set(..., 45)` |
| first | `sensitivity <= 44` | `set(..., 30)` |
| subsequent (`count(fact('wife-orgasm', {a: wife})) >= 1`) | `sensitivity >= 70` | `add(..., 30)` |
| subsequent | `45..69` | `add(..., 25)` |
| subsequent | `<= 44` | `add(..., 18)` |

**What it writes:** `agent.affect.oversensitivity` (0-100, agent). **What it reads:** `agent.sex.sensitivity` and
`count(fact('wife-orgasm', {a: wife}))`.

**How it makes her stop.** Every her-finish and penetrative storylet carries `agent(wife).affect.oversensitivity <= 55`; above
the gate only three beats remain eligible — *stop*, *change act to something gentler* (oral/manual, which carry a lower gate),
and *aftermath* — and their `interest` should rise with the oversensitivity value so the scene turns toward them. Her recovery
is a drift rule: `drift.affect.oversensitivity` with `perHour: add(agent(self).affect.oversensitivity, -720)` — the applier
scales a per-hour effect linearly by elapsed hours (`DriftApplier.ScaleToHours`, `:198-221`), so −720/hour is −12 per story
minute and a 60 clears in five minutes, which is the right shape for "give her a minute".

Two consequences worth stating: (a) an orgasmic-capacity gate should sit on the *first* her-finish storylet
(`agent(wife).sex.orgasmicCapacity >= 20`), otherwise an "Anorgasmic" character can still be written to climax; (b) her
oversensitivity rising per orgasm is what makes a second finish in the same scene *harder*, not easier — the asymmetry is the
point, and it is the opposite of his side.

### 4.6 The first finish opens the door (milestone, not subsystem)

**The milestone fact.** `first-finish` `{a, b}`, `category: LoadBearing`, `observability: Observable`, `milestoneCandidate:
true`, no effects. It is written by a **follow-up beat**, not by the finish itself, because a storylet's effects are
unconditional and only one variant may write it. **Argument convention, stated once and used everywhere:** on a `finish` fact
`a` is the character who finishes and `b` is the partner; on `first-finish` `a` is the wife and `b` is the other man always
(the milestone is about her, so its key must mean the same thing whichever finish produced it).

```
finish.first-time   (a situation, ~1 beat after her finish)
preconditions: exists(fact('wife-orgasm', {a: wife, b: other}))
               and not exists(fact('first-finish', {a: wife, b: other}))
               and agent(wife).disposition.selfRegard >= 40
effects:       fact('first-finish', {a: wife, b: other}, channel: 'Private')
               + the theme-step / guilt / arousal moves the moment needs
```

**Reading note (record the choice).** The operator's phrase is "the wife's first finish", and this document takes it literally:
the trigger is **her** orgasm (`wife-orgasm`). If it is meant as "the first time she takes a man to his finish", the trigger
becomes `exists(fact('finish', {a: other, b: wife}))` and nothing else changes except the fact's name (`first-his-finish` would
then be the honest name). The two are different milestones — hers is about her appetite, his is about her effect — and both are
defensible as the escalation door; the design must pick one and say so, because the theme gates below read it.

**How the bundles read it — with mechanisms that already exist.** A `TendencyBundle` cannot read a fact (it is `{tag, weight}`
only, §2.7), so the **door lives in the theme storylets, not in the bundle**:

* `theme.*` storylet `preconditions` gain `exists(fact('first-finish', {a: wife, b: other}))` — the same shape as the
  existing `theme.stag-vixen.spark` precondition (`together(husband, wife) and together(wife, other) and
  (agent(husband).need.novelty >= 30)`);
* their `interest` gains a term so the door is *louder* once open, e.g.
  `interest: clamp(7 + 18 * (agent(wife).need.novelty / 100) + 12 * (agent(wife).sex.libido / 100), 0, 80)` — the theme
  storylets are constants today (`"interest": "7"`), so this is the first state-driven theme weight and is a pattern the
  ladder already proves;
* the **second gate** the operator asks for is one more clause in the same predicate:
  `agent(wife).disposition.selfRegard >= 40 and agent(wife).disposition.boundaryFirmness <= 60` — she must not be so degraded
  that she cannot choose it, and not so guarded that she will not.

**Does an existing bundle already fit?** Yes, two do, and they are already the group/sharing pair:
`tendency.stag-vixen` (`{theme:stag-vixen: +0.5, theme:threesome-exclusion: −0.3}`, recognizer `arc.sanctioned`) and
`tendency.threesome-exclusion` (`{theme:threesome-exclusion: +0.5, theme:stag-vixen: −0.3}`, same recognizer).
`tendency.ntr-open-world` covers "many partners" and `tendency.exhibitionism` covers being seen. **No new bundle is required
for "many partners, group sex"** — the fact gate on their existing storylets is the unlock. Two things genuinely do not exist:
a theme for **strangers as a class** (strangers are a cast property — `origin.random-man` — not a bundle), and any recognizer
whose milestones are about *her appetite*.

**Arc expression.** `arc.sanctioned` is the closest recognizer, and its milestone `first-sanctioned` currently keys on
`exists(fact('consensual-contact', {a: wife, b: other}))`. Add one milestone to its payload:
`{id: "first-finish", label: "Her first finish", factPattern: "exists(fact('first-finish', {a: wife, b: other}))"}` — a
content edit, no code, and it makes the arc's `open` basin reachable for the right reason. "Many partners" would need a new
recognizer (≥2 basins + an unnamed basin, V-005), which is a real authoring job, not a wiring job.

**Content to author:** 1 fact type, 1 situation, 1 milestone, and 2-3 clauses each on 8-12 existing theme storylets (four
bundles). No structural change.

### 4.7 The second wind (recommendation; question left open by the operator)

**Recommendation: same scene, several `finish` events, no round object — and the second wind is *emergent state recovery*, not
a scripted beat.** Concretely: the first finish commits `finish` and leaves him at zero readiness by definition; the predicate
in §4.4 makes him eligible again only after the recovery-scaled wait; a "she works him back up" beat (or the ordinary
escalation rungs, once they write his arousal) shortens that wait. A second finish then happens because the *state* allowed it,
and nothing in the engine needs to know that it was "the second one" — `count(fact('finish', {a: other}))` is the record, and
the contract prose does the rest ("again, slower this time").

**Why not a round object.** A round is a **phase**, and the B-170 design removed phases deliberately: A-38 says "No state records
a session's position on an arc — no stage, phase, or cursor", A-40 says "what is forbidden is a counter, a phase, an arc
position, or a copied legacy gate rule as the cause" (`ARCHITECTURE-V2.md:126,128`), and the risk table names "a script
re-enters under new names (stages, beat chains, timers, phase prose in contracts)" as a high-severity failure mode
(`ARCHITECTURE-V2.md:907`). A round object would be exactly that, and it would buy nothing the state does not already give: the
round's boundaries are the finish events, and the finish events are facts.

**If the operator later wants rounds, this is what it would take** (so the choice stays reversible):
1. **State**: a `Round` record in `DramaState` (open/closed, participants, the events inside it) or, cheaper, a
   `session.round` dimension + a `round-started`/`round-ended` fact pair. Either way it is new state, journaled, hashed,
   replay-covered.
2. **Selection**: a phase rule that suppresses the intimacy-tagged family while a round is open (or the reverse), which is the
   first content-shaped branch the selector would ever have — it must be expressed as a precondition on the round facts, never
   as an engine branch (I-18).
3. **Completion**: a per-round completion check alongside `CompletionCheck` (a second terminus class), or the round ends by the
   same satiety fact — the cheaper reading.
4. **Surfaces**: Director panel line, transcript header, analysers, and a validator rule (V-005-style) that a round has an end.
5. **Cost**: roughly the phase machine again. The legacy `RolePlayV2PhaseTransitions` table (12 columns, per-session phase
   transitions) is what was retired; re-introducing rounds means re-introducing its shape, and it should be a deliberate
   decision with its own design note, not a side effect of the finish work.

### 4.8 The state to add, named precisely

| State | Kind | Name (exact) | Written by | Read by |
|---|---|---|---|---|
| the finish event | **fact type** | `finish`, args `a`,`b` (Agent: **`a` finishes, `b` is the partner**) + `place`,`control`,`receptivity`,`face`,`intensity`,`swallow` (Text) | each finish storylet effect | aftermath beats, the analysers, the first-finish beat |
| his time-to-climax | **dimension** (agent) | `agent.sex.stamina` | genesis, from `Stamina` (§4.3) | finish preconditions (§4.4) |
| his refractory property | **dimension** (agent) | `agent.sex.recovery` | genesis, from `Recovery` | the refractory-duration predicate (§4.4) |
| his finish volume | **dimension** (agent) | `agent.sex.ejaculationIntensity` | genesis, from `EjaculationIntensity` | facial-location gate; the `finish.intensity` arg |
| her sensitivity | **dimension** (agent) | `agent.sex.sensitivity` | genesis, from `Sensitivity` | the oversensitivity writes (§4.5) |
| her orgasmic capacity | **dimension** (agent) | `agent.sex.orgasmicCapacity` | genesis, from `OrgasmicCapacity` | the her-finish eligibility gate |
| her wetness | **dimension** (agent) | `agent.sex.lubrication` | genesis, from `Lubrication` | v1: prose only; reserved for comfort/roughness gates |
| her over-stimulation | **dimension** (agent) | `agent.affect.oversensitivity` 0-100 | her-finish variants (§4.5) | her-finish and penetration gates; the "stop / change act" beats |
| its recovery | **drift rule** | `drift.affect.oversensitivity` | `perHour: add(agent(self).affect.oversensitivity, -720)` (−12/min) | — |
| how many times | **derived** | `count(fact('finish', {a: other}))`, `count(fact('wife-orgasm', {a: wife}))` | — | satiety predicates, the second-finish variants |
| the door opening | **fact + beat** | `first-finish` (`a` = wife always) + `finish.first-time` (§4.6) | the follow-up beat | theme storylet preconditions, the `arc.sanctioned` milestone |
| satiety | **fact** (content) | `encounter-sated` `{a,b}` or reuse `encounter-completed` | an aftermath storylet effect | the "close the scene" situation's precondition |
| a scene terminus | **mechanism** | wire `StoryletOutcome.EndsEncounter` (or classify a fact as scene-ending) | the closing-ish situation | the director: suppress the intimacy-tagged family and record a scene boundary; **not** the session's `Completion` |

**Not added, deliberately:** `agent.sex.refractory` (duplicates `Recovery`), a round object (§4.7), a step counter, and any
"orgasms remaining" counter — the last two are forbidden by A-38/A-40 and the first is the two-sources-of-truth defect.

### 4.9 Reachability: a finish at every act family

The finish family needs, at minimum, one terminus per act family the ladder can reach, or the night can climb to `8g` and
still have nowhere to end:

| act family | deepest ladder code | finish storylet(s) |
|---|---|---|
| manual on him | `4a` (handjob), `4d` (double) | `finish.manual.*` — external locations |
| manual on her | `4b` (fingering) | `finish.manual.her.*` — hers, no legacy vocabulary (§6.1) |
| grinding | `4c` | `finish.grinding.*` — "on her stomach/thighs" |
| oral on her | `5a`, `6a`, `7a` | `finish.oral.her.*` — hers |
| oral on him | `5b`, `6b`, `7b` | `finish.oral.him.*` — In Mouth / Facial / On Face |
| penetrative | `8b`…`8g` | `finish.penetrative.*` — Creampie / On Pussy / Pull-out / On Back |
| anal / feet | **no code** | can't be reached (§2.5) |

Eight families × up to three registers = 12-24 storylets. The live 3-row matrix is exactly a **register** axis, so
"3 registers" is content the legacy data already supplies.

---

## 5. Staged adoption plan

Each stage is independently shippable and independently reversible. `pack drama-core@1.2.2` must be **version-bumped** in
each stage that changes content: the current `content/drama/pack.json` says `1.2.2` with hash `6b3e0a70…` while
`ESCALATION-EVIDENCE-2026-11-19.md` quotes `1.2.2` with hash `b52496a3…` — the same version string already covers two
different packs, so a finish change without a bump makes the earlier measurements unattributable.

### S1 — the vocabulary as content (all 40 rows, no behaviour)

**Changes.** 5 `Vocabulary` entries generated by a new deterministic converter from the 6 legacy tables:
`finish-locations` (16), `finish-receptivity` (8, with cues), `finish-control` (3, with example dialogue),
`finish-transitions` (7, with transition text), `finish-facial` (6, with cues). Optional `cues`/`example` fields on
`VocabularyEntry` if the assets are not to be folded into `description`. All 40 rows adopted; the 2 unreachable locations are
present and annotated in their entry description; `Facial Open Mouth`/`Facial Eyes Closed` are recorded with their
`(On Face, Open Mouth/Eyes Closed)` mapping; `In Mouth` is recorded with its mapping to the swallow pair.
**Touches.** `Infrastructure/.../Migration/` (new converter + `EngineContentConverter` registration), a `Vocabulary` payload
extension if chosen, `PayloadSchemaValidator` for the optional fields, pack version.
**Risk.** Low. Nothing selects anything. Main risk is the lossy `VocabularyEntry` forcing prose assets into one description
blob, which the editors then show as a wall of text.
**Verification.** Converter unit test (40 rows, stable order, byte-identical re-run); `drama-create` is **not needed** here;
`dotnet run --project DreamGenClone.SessionHarness -- convert --source-db DreamGenClone.Web/data/dreamgenclone.dev.db --out artifacts/tmp/finish-s1`
produces a pack whose entry count is +5 and whose hash changed; catalog validation (V-001..V-016) passes; the operator can read
all 40 rows in the catalog editors.

### S2 — the finish as a fact, plus one terminal edge per act family

**Changes.** Add `finish` FactType (args as §4.8). Add `finish.manual.him`, `finish.oral.him`, `finish.penetrative`,
`finish.manual.her`, `finish.oral.her` (5 storylets to start, one per reachable family, lowest register only): preconditions =
`present/together` + the family's deepest `intimacy-step` code + the band thresholds; effects = the `finish` fact + arousal /
libido / selfRegard moves; contract = the location set in `mustInclude`, the disallowed locations in `mustNot`, and the legacy
`TransitionInstruction` sentence; `intensityBand` = `[4,5]` for penetrative/oral, `[3,5]` for manual. `cooldown` scoped to a
new `finish` tag (so a second finish is possible after a few minutes, but not on the next beat).
**Also in S2 (cheap, unblocks S4):** the `first-finish` fact type + the `finish.first-time` follow-up beat (§4.6) — they cost
one fact type and one storylet and they are what make the door testable while the family is still small.
**Touches.** Content only (fact types + 6 storylets + a converter or hand-authored payloads) once the `finish` type exists;
one `Vocabulary` reference in the contracts; `tools/analyse-drama-session.ps1` gains a finish counter.
**Risk.** Medium. A finish storylet with a broad precondition can **crowd the pool** (the ladder's own history is exactly
that: a base interest of 2 made the family 4.4 % of drawn salience, and a base of 6 plus a history term was needed —
`LadderConverter.cs:102-115`). A finish should be *rare*: it must not outbid the routine agenda until the act is actually
reached, which the act precondition enforces; after it is reached it *should* win. Second risk: committing a finish fact the
prose did not show (plan wins) produces an extracted contradiction on the next beat.
**Verification.** `drama-create --scenario "The Party" --max-steps 40 --seed <s> --wife-personality wife.uninhibited
--wife-sexual-self sexself.high-libido --wife-dimension affect.arousal=70 --wife-dimension disposition.boundaryFirmness=25`
(pinning the dimensions is the only way to reach the act families inside a run); then
`tools/analyse-drama-session.ps1 -Path …/transcript.md` must show a `finish` fact and the beat's rung, and
`tools/analyse-drama-prose.ps1` must show explicit vocabulary at the finish beat. Acceptance: at least one run in three
commits a finish; the finish beat's prose names the location the fact records (read by hand — the transcript is verbatim); and
the first such run also commits `first-finish` on a following beat (which is the only proof that the door can open at all).

### S3 — the matrix selector (bands → location/receptivity/control/transition)

**Changes.** Expand S2's family into the full matrix re-expression: a finish storylet per act family × register (3
registers from the live rows), each with the band thresholds, the register's location sets (primary → first clause, secondary
→ second), the register's receptivity/control in the fact arg defaults and in the behaviour clause, the register's transition
action as a contract clause, and `mustIncludeByRung` giving each register its wording at rungs 3/4/5. The 27-row table's
combinations are *not* preserved: the band tests are thresholds, so the 27 cells collapse to the reachable register × act
space (the same collapse generation 3 made).
**Touches.** Content (storylet family, likely converter-generated), `fact` arg enum validation (optional), the editor
descriptors if a new field is added, the Director panel (optional: show the allowed location set).
**Risk.** Medium-high. (a) **Band edges are a one-way decision** — choosing the `<34/34-66/≥67` partition or the genesis frame
changes which content fires; it must be decided before authoring 24 storylets. (b) **The command/coercion register** (§6.2)
is selected by the same bands, so S3 is the stage where the consent decision becomes content. (c) 24 storylets with 3-6
thresholds each is a large content surface with no test other than a rendered session.
**Verification.** Three runs at rungs 3, 4 and 5 (pin `affect.arousal` and `disposition.selfRegard` to hit low/mid/high
registers); `analyse-drama-session.ps1` must show the finish's `place` matching the register's allowed set; a targeted check
that the high-register run never commits a low-register location (read `run.json` facts); the Director panel's *Facts
committed* must show the 4 args.

### S4 — the attributes become state, then multi-finish and the scene end

Split into two shippable halves, because the first is a data bridge with no behaviour change and the second is engine work.

**S4a — attributes to dimensions (no behaviour change).** Add the six `DimensionDefinition` payloads + `DimensionRegistry`
lines + the ordered level→value tables (§4.3) + the derivation call in `GenesisDraftBuilder.SampleDimensions`. Nothing reads
the new dimensions yet, so nothing can regress; the win is that every subsequent stage can write `agent(other).sex.recovery`
in a CEL expression instead of a prose string.
**Touches.** `DreamGenClone.Domain` (registry, definitions), genesis (one method), pack version. **Risk.** Low, but it is the
first time a *descriptive* field acquires a numeric twin — the mapping must be stated once and never re-derived in a second
place, or prose and numbers drift apart. **Verification.** A `drama-create` run's step-0 snapshot shows `agent.sex.stamina` etc.
for every cast agent, and each value equals the table's entry for that character's authored string (compare `char.dean` /
`char.becky` attributes in the run's `run.json` genesis block); a `headless` run still passes; no storylet changed, so no prose
check is needed.

**S4b — multi-finish, oversensitivity and the scene end.** The recovery-derived refractory predicate (§4.4), the "his state"
beat (or the `add(agent(other).affect.arousal, n)` lines on the ladder rungs) so her acts can shorten the wait, the
sensitivity-scaled oversensitivity variants and the stop gates (§4.5), the theme-storylet `first-finish` gates (§4.6), a
satiety predicate + aftermath situation, and the encounter terminus (`EndsEncounter` wired, or a scene-ending classification)
so a scene can end without ending the session. **No refractory dimension and no round object** (§4.4, §4.7).
**Touches.** Content (5-8 storylets + 1 drift rule + the ladder's arousal lines + 8-12 theme precondition edits), the
director/orchestrator (`EndsEncounter`), the Director panel (a scene state line), the two analysers.
**Risk.** High. This is the only stage that changes engine behaviour. Refractory eligibility is time-dependent and must replay
identically (it will: the finish fact is in the journal, `since()` is clock-driven, and the recovery dimension is in state).
A scene boundary touches selection (suppress a family), which is exactly where I-18's "no counters" rule bites — the
suppression must be fact/state-driven, not a step count. And the oversensitivity stop gate is the first content in the pack
that can make an act *ineligible because she is overwhelmed*, so it must not read as the boundary model refusing her agency:
the gate belongs to her pleasure, and the `boundary-asserted`/`self-reclamation` facts stay the voice of her agency.
**Verification.** A run that contains **two** finishes: `drama-create --max-steps 60` with arousal pinned high;
`analyse-drama-session.ps1` shows two `finish` facts and the second one after the recovery-scaled wait (the transcript's beat
times give the gap); a run whose second finish never happens despite the same profile but `Recovery` pinned low (via the
character string) is the negative control; a run that ends by oversensitivity must show the stop/aftermath beat drawn and a
subsequent her-finish beat *ineligible* in the Director panel's candidate list; the state hash replay chain still passes
(`drama` command's G2 check 5); a run that ends by satiety (not by clock) must show the closing still scheduled by
`CompletionCheck` and the session `Completed`.

---

## 6. Risks and honest uncertainties

### 6.1 The vocabulary is a **his-finish** system; the brief's model is two-sided

All 16 locations are ejaculation targets. `WifeReceptivity` describes only *how she takes his finish*. Her orgasm appears in
the legacy data only as (a) a hint inside the ladder (`7a` "pressing harder through her climax"; `8g` "continuing through her
orgasm — not stopping") and (b) the `/endclimax` submission boundary. There is **no female-finish vocabulary at all** — no
locations, no receptivity, no control, no transition.

**Consequence, as resolved by decision 2/3.** The vocabulary itself stays asymmetric (16 ways for him to finish, 0 for her) —
that is a property of the legacy data and no adoption can change it. What the operator's decision changes is that her side is
now *buildable* rather than invented: `Sensitivity`, `OrgasmicCapacity` and `Lubrication` are already authored per character,
so her finish has a modelled cause (§4.5) instead of an author's whim. What remains authored from nothing is her **vocabulary**
— the prose set of what her finish looks like — and that is a content job with no legacy source. Recommend 4-6 `Vocabulary`
entries (`finish-her`), derived in spirit from the ladder's own her-climax hints (`7a`, `8g`), not from the finish tables.

### 6.2 Consent, boundaries and the engine's pressure model — the adoption conflicts at the high register

The engine's boundary model has four parts: hard `BoundaryRule`s (lexicon/tag/predicate, e.g.
`boundary.no-same-sex`); a **willingness gate on the ladder** (`LadderConverter` makes a rung **ineligible** above a resistance
threshold of 0.73 — "a refusal has to be a refusal: at or above the high value the rung is INELIGIBLE, not merely less
likely", `:249-273`); `boundaryFirmness` as the state that refuses (`DimensionRegistry`, `click.8` tests `>= 60`);
and the `boundary-asserted` fact as the *honoured* refusal ("refuses an act, names what they will not do, and the other party
accepts it").

The legacy high register contradicts all four **at the point where the engine has just said no**:

* The live High row pairs `SelfRespectBand: High` with `WifeReceptivity: Enduring` and the clause **"He commands, she has no
  say."** — but `Enduring`'s own table entry is `SelfRespect 0-29` (§1.7 D7), and its narrative cue is **"She has no say and
  does not expect one."**
* Generation 2's low-self-respect corner is: `Facial Open Mouth, On Ass, In Mouth, Creampie, In Ass` + `Enduring` +
  "He commands, she has no say" (row 9) and "Fully controlled" (row 27) and "Broken, no resistance" (row 25).
* Three transition actions are physically coercive by construction: `Holds in Place` ("locking her in position"),
  `Pushes Down` ("with firm pressure he moves her"), and `Pulls Close` when paired with dominance.
* The receptivity level `CumDodging` describes a woman trying to avoid the finish and being finished on anyway
  ("she instinctively angles away, though she doesn't refuse outright").

**The structural conflict, stated plainly:** the matrix makes the **most commanding finish most likely exactly when her
self-respect is lowest**. In the Drama engine, low `selfRegard` + low `boundaryFirmness` + high other-man `assertiveness` is
precisely the state in which the ladder's willingness gate is *most likely to have refused the escalation*. Adopting the
matrix wholesale therefore produces a content family whose register is anti-correlated with the engine's own consent
machinery: the engine refuses to escalate her, then stages a finish she has "no say" in.

**Recommendation (a decision for the operator, not for the implementer):** adopt all 40 vocabulary rows (as the brief
requires), but **do not** map the legacy bands directly onto the behaviour clause. Instead, make the register a function of
**her state, not her self-respect**: the "commands / no say" clause becomes gated on a *willing* predicate
(`agent(wife).disposition.boundaryFirmness <= 40 and agent(wife).affect.arousal >= 60` and no active `boundary-asserted` in
the scene), and the coercive content is then a *power-exchange* register she is in, not a violation she is in. The legacy
`sexself.cuckold`, `sexself.swinger` presets and the `power-exchange` sexual tag already exist for exactly this. If the
operator wants the non-consent-flavoured rows kept as written, that is a product decision that must be recorded, because it
sits outside the engine's stated boundary model and would need a boundary exemption to be coherent — and it will be visible
in every rendered transcript.

Rows that must be reported, not silently dropped: the whole `Enduring` level, the live High row's clause, `CumDodging`,
`Pushes Down`, `Holds in Place`, and generation 2 rows 9, 25, 26, 27 ("No agency", "Broken, no resistance", "Fully
controlled").

### 6.3 Two of sixteen locations and two of six facial states cannot be reached or are duplicated

`In Ass` and `On Feet` have no act in the ladder (§2.5), and `Facial Open Mouth` / `Facial Eyes Closed` are the same fact as
`On Face` + a facial state (§2.6). Adopting wholesale without a re-cut gives the engine unreachable content and two
vocabularies for one event. Both are reported here with a proposed mapping; neither can be fixed by the vocabulary alone.

### 6.4 The band edges are an undecided, one-way design choice

Three legacy partitions, one code matcher, one operator frame (10-30/35-65/70-90, which does not tile 0-100), and **no**
engine definition (§2.1). Every finish storylet's eligibility depends on the choice, and so does the register the operator
will read in the transcript. This must be decided at S3, before 24 storylets are authored, and it is the single most
expensive thing to change later.

### 6.5 Verification reachability — the finish may never fire in a measured run

`ESCALATION-EVIDENCE-2026-11-19.md`: 25 beats, deepest rung `1g`, **7 of 32 rungs**. A finish needs `4a` or deeper
(storylet #20 of 32) or `8b` (#27). At that rate a 25-beat run cannot reach a finish, so "verified with a rendered session"
is **not** achievable with the default `drama-create` recipe. Mitigations, in order of preference: (a) pin the state
(`--wife-dimension affect.arousal=70`, `disposition.boundaryFirmness=25`, `selfRegard` low) so the ladder's gate opens on beat
1; (b) raise `--max-steps` to 40-60; (c) accept a smaller proof — the finish storylet is *eligible* and *drawn* in a headless
run (`headless` command, no LLM) even if the beat count never reaches it. The honest statement in the S2/S3 acceptance is
"reachable with a pinned profile", not "reachable in a normal night".

### 6.6 The 3-row reversal (a consistency risk, not a technical one)

Generation 3 **deleted** the 3-band cube and kept one tier axis (`FinishingMoveMatrixSeedService.cs:71-79`). Adopting the
3-band matrix as engine logic reverses that decision, and the owner of the decision may not remember making it. The staged plan
avoids the conflict by adopting the *vocabulary* wholesale and treating the matrix's bands as **eligibility thresholds** whose
result is a register — which is what generation 3's tier actually is. If the operator wants the cube preserved verbatim
(27 rows → 27 selectable finishes), that is a different design: 27 storylets whose only difference is a location list, and
`§2.7`'s "clean" verdict becomes "needs-new-kind".

### 6.7 Projecting the attributes to numbers creates a second source of truth (a new risk, introduced by decision 2)

The attributes are authored *strings* and the prompt renders the string. The moment a number exists, two surfaces describe one
body: `recovery: Rapid — recovers in minutes` (prompt) and `agent(other).sex.recovery = 85` (state). They can disagree in three
ways, and each needs a rule:

1. **Re-derivation.** The mapping must live in exactly one place (one table per scale, called from one projection function). If
   a finish storylet also branches on the *string* anywhere, or a second converter re-derives it, the two drift.
2. **Mutation.** If a drift rule or an effect ever writes `agent.sex.recovery` (it must not — the attribute is a body
   property, not a mood), the number stops describing the string. Recommendation: `writableBy: ["Genesis"]` only for the six
   finish attributes, so a mis-authored effect fails validation instead of silently desynchronising the prose.
3. **Re-authoring.** Changing the character's authored level changes the string but not the session's seeded number, because
   the number is committed at genesis. That is correct for a session (state is immutable history) but the editor must warn, or
   an operator will edit a character and see no change mid-session.

The same risk applies to the *bands*: `DIMENSION-BANDS.md §9.3` already names it ("a pack edit that moves a threshold silently
invalidates a band edge") and proposes a validator warning. The attribute projection deserves the same warning for a level→value
table edit.

### 6.8 The second wind is a recommendation, not a decision

Decision 5 leaves the question open, and the plan depends on my §4.7 answer. If the operator picks rounds instead, S4b changes
shape (a `Round` record, a selection phase, a per-round completion check — §4.7 items 1-5) and the recovery predicate becomes a
*within-round* rule rather than a between-finishes rule. Nothing in S1-S3 changes either way, so the decision can wait until
S4b — but not later, and it must be recorded, because it is the one place where this adoption can quietly re-introduce the phase
machine the redesign deleted.

### 6.9 Operational uncertainties

* **The dev DB is 705 MB and live.** All queries here were read-only (`?mode=ro`); the numbers are a snapshot at
  2026-11-19 15:38 local.
* **The pack hash moved under one version** (§5 preamble). Any finish content must bump `packVersion` or the existing
  session evidence cannot be attributed to a pack.
* **`drama-create` needs the real provider keys and runs only on the operator's machine** (harness README, O-17). The S2-S4
  verification steps therefore execute there, not in CI; CI can only run `headless` and the converter/validator tests.
* **The working tree is not the committed pack.** At the time of this analysis `git status` reports ~404 modified product
  files (including `content/drama/**` and `pack.json`) and ~124 untracked files from earlier rounds. The pack analysed here is
  the **on-disk** one (`6b3e0a70…`), not `HEAD`. The finish work must be staged against a clean, committed baseline or S1's
  "entry count +5, hash changed" verification will be indistinguishable from the existing noise.
* **The `In Mouth` / swallow distinction is unrecorded today.** If S1 maps `In Mouth` to a swallow variant without adding a
  `swallow` arg, "did she swallow" is lost forever — and it is one of the strongest aftermath beats the legacy vocabulary
  implies.

---

## Appendix A — reproduction queries (read-only)

All run against `DreamGenClone.Web/data/dreamgenclone.dev.db` with `file:…?mode=ro`; Python 3.11 + sqlite3 3.45.1.

| # | Query | Result quoted above |
|---|---|---|
| 1 | `select * from RPFinishingMoveMatrixRows` | 3 rows, §1.6 |
| 2 | `select * from RPFinishingMoveMatrixRows_Archived` | 54 rows, 2 profiles, §1.6/§1.7 |
| 3 | `select * from RPFinishingMoveMatrixRows_Archived_v2` | 27 rows, §1.6 |
| 4 | receptivity-vs-eligibility recomputation (midpoint of each band vs the level's own `Eligible*Bands`) | 7 contradictions |
| 5 | `select distinct DesireBand from RPFinishingMoveMatrixRows_Archived_v2` vs `select distinct EligibleDesireBands from RPFinishLocations` | D1 |
| 6 | all 145 Storylet payloads → collect `fact('<type>'` from effects/outcomes | no storylet writes `orgasm`, `wife-orgasm`, `sexual-release`, `cum-on-face`, `encounter-completed`, `degraded`, `boundary-asserted` |
| 7 | `select sql from sqlite_master where name in (…6 tables…)` | schemas in §1.1 |
| 8 | `select distinct OtherManDominanceBand from RPSteerPositionMatrixRows` | `Any, Low, Medium, High` (D10) |
| 9 | grep `agent\(other\)\.affect\.arousal` over `content/drama/Storylet/*.md` | **0 hits** — no storylet moves the other man's arousal (§4.4) |
| 10 | grep `OrgasmicCapacity\|\.Recovery\|EjaculationIntensity` over `*.cs` | 36 hits, all prompt/formatting/editor paths; none in `Domain/RolePlay/Drama` state, effects, CEL or catalog (§4.3) |

## Appendix B — evidence index (engine side)

| Claim | Evidence |
|---|---|
| salience = intention × interest × envelope × tendency; weighted draw | `StoryletSelector.cs:62-71,156-193,391-394` |
| tendency bundles bias by tag only | `TendencyBundle.cs`, `StoryletSelector.cs:738-791` |
| arc recognizer is descriptive and forbidden to selection (I-18) | `ArcRecognizer.cs:20-32` |
| closing = basin closure or timeline end → session Completed | `CompletionCheck.cs:37-48,99-140`; `DramaEndings.cs:16-30` |
| storylet contract = mustInclude / mustNot / stopCondition / covertActions / mustIncludeByRung | `Storylet.cs:35-52`, `ContractBuilder.cs:1350-1360` |
| `mustIncludeByRung` exists because a tender clause beat a rung-4 directive | `Storylet.cs:37-45`, `LadderConverter.cs:317-376` |
| storylet title/description never reach the prompt | `DramaPromptBuilder.cs:561-563`, `DramaScenePromptBuilder.cs:217-219,364-366` |
| `WritingStyle.directivesByRung` is per session, for "don't defer at rung 4/5" | `WritingStyle.cs:8-16`, `style.sultry` |
| heat formula and rung inside band | `IntensityExecutor.cs:42-71,181-197` |
| ladder bands `[content level, level+2]`, per-act table | `LadderConverter.cs:590-645` |
| rank/ladder interest tuning history (base 2 → 6, history 8 → 25) | `LadderConverter.cs:102-115,190-214` |
| ladder willingness gate makes a rung ineligible | `LadderConverter.cs:249-273` |
| dimension registry is code, not catalog | `DimensionRegistry.cs:17-67` |
| `DimensionDefinition` has no bands; parse/validate | `DimensionDefinition.cs`, `PayloadSchemaValidator.cs:178-214` |
| bands are a proposal and "nothing may branch on a band index" | `DIMENSION-BANDS.md:3,142-238,782-799` |
| no storylet writes any finish fact | Appendix A #6 |
| `EndsEncounter` is declared and read by nothing | `Storylet.cs:23`, `DramaKindDescriptors.cs:170`; repo grep = 1 hit (the declaration) |
| no encounter concept in state | grep `encounter` in `Domain/RolePlay/Drama` = 3 comments + this record |
| verifier: mustNot term check on, mustInclude off | `verifier.default.md` payload, `DeterministicVerifier.cs:100-106` |
| Director panel shows committed facts with args, no rung | `DirectorPanel.razor:157-181`, `DirectorPanelView.cs:63,78` |
| `drama-create` options and the main-machine rule | `DreamGenClone.SessionHarness/README.md` |
| analysers count ladder/rung/explicit terms but no finish | `tools/analyse-drama-session.ps1`, `tools/analyse-drama-prose.ps1` |
| 25-beat run reaches `1g`, 7 rungs | `ESCALATION-EVIDENCE-2026-11-19.md:9-53` |
| `convert` = legacy rows → content pack (deterministic) | `HarnessCommandLine.cs:74` |
| live rows are generated by a collapse that deletes >3 rows | `FinishingMoveMatrixSeedService.cs:9-38,71-107,129-140` |
| named bands in code are `<34 / 34-66 / ≥67` | `FinishingMoveBandMatcher.cs:92-110` |
| legacy stat → dimension map | `EventTypeConverter.cs:23-32` |
| Desire is seeded, not preset-ranged | `CharacterPresetConverter.cs:85-92` |
| the nine intimate attributes are descriptive strings, per character | `PhysicalAttributes.cs:130-150` |
| the six scales and their exact levels | `PhysicalAttributesCatalog.cs:511-608` |
| the attributes are carried on the character definition | `CharacterDefinition.cs:64-70` |
| the attributes are rendered into the scene prompt | `DramaScenePromptBuilder.cs:494-503` |
| and nowhere else (no state/effect/CEL consumer) | Appendix A #10 |
| genesis assembles a seed's dimensions from preset ranges | `GenesisDraftBuilder.cs:276,393-431` |
| a per-hour drift effect is scaled linearly by elapsed hours | `DriftApplier.cs:198-221` |
| bands/phases are forbidden as causes (A-38, A-40) and "phase prose" is a named risk | `ARCHITECTURE-V2.md:126,128,907` |
| the closest group/sharing bundles already exist | `tendency.stag-vixen`, `tendency.threesome-exclusion` payloads |
| `arc.sanctioned` milestones and basins | `arc.sanctioned` payload |
| theme storylets carry constant interest and `theme-step` effects | `theme.stag-vixen.spark` payload |
