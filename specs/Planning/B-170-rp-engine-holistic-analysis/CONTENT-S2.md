# B-170 Slice S2 - Content Manifest for "The Party" (planning deliverable P4)

| Field | Value |
|---|---|
| Status | **PLANNED 2026-11-03.** The entries listed here are **produced by the S2 conversion tasks** (`TASKS-S2.md` phase 2.4), never hand-written. Deterministic (D) entries have exact ids now; LLM-assisted (L) and generated (G) entries have id patterns, minimum counts, and the coverage rules that accept them |
| Rules | `CONTENT-MIGRATION-PLAN.md` sections 4 and 4.1 (no-script conversion), R-1..R-8; B-193 DESIGN-SPEC; `DATA-MODEL.md` section 3 (payloads) and section 10 (pack format) |
| Evidence | Tracked snapshot DB via the scratch copy (`artifacts/tmp/b170-snapshot-read/`), queries `DreamGenClone.DbQuery/queries/b170-s2-table-columns.sql`, `b170-s2-party-manifest.sql`, `b170-s2-party-details.sql`, `b170-s2-party-sources.sql` (2026-11-03). **Re-run them against the main machine's dev DB before the conversion runs**; the converters are data-driven |

---

## 1. Source facts (snapshot, 2026-11-03)

| Item | Value |
|---|---|
| Scenario | "The Party", id `a3f6e87d-a6b0-4161-9888-efec7db35039` |
| Plot | "Wife and Husband are at a small party of friends and co-workers. They are staying the night in one of the guest rooms." Goal: "Spontaneous innocent flirtation leads to intense physical encounters." Conflicts: none (one empty string) |
| Timeframe | "Occurs over a single day including early evening, night and overnight and into the next morning." |
| Setting | A house party; areas in the house and on the property give distinct spaces. No world rules, no environmental details |
| Cast | Becky (`4a3e7417-119a-4a86-a1b0-2284f9032d0b`, Wife, template `de351eb3-69d3-421a-a762-79ae8ee183ed`, stats Desire 40 / Restraint 85 / Dominance 45 / Loyalty 95 / SelfRespect 80 - identical to the "Loyal Good Wife" profile); Dean (`a9e0782a-137e-4016-8e9c-d99fdc16a94e`, OtherMan, template `a4894571-2513-4063-9e16-ef8c4f8134ed`, stats 70 / 85 / 90 / 15 / 90); the husband is the session persona (Becky's `RelationTargetId` = `persona-template:e5043e83-e414-4ced-9f79-239623df0ab3`) |
| Character text | Becky: loving and compassionate almost to a fault; needs significant emotional build-up **and alcohol** to lower her inhibitions; second-guesses; may pull back if things move too fast. Dean: confident, flirtatious, enjoys the chase; tests boundaries with humor and subtle touches; backs off and switches to charm when she resists; not malicious but opportunistic; the life of the party; friendly camaraderie with men |
| Locations | Game Room `f396764c-4584-4612-b6e5-918a4196054a` (default start); Secluded Garden - Hot Tub Overlook `7c08e220-e1ea-4786-99a1-30f1273d4051`; Bunkie's - Tiny Cabins on the Property `f3d6db69-2ee8-4cf3-938d-f0684e146029`; The Den - Other Man's Overnight Room `92ae907b-2411-436f-ae99-7637dfefe4ec`; Guest Room `591db697-f95e-4aff-b8b6-34ad4c53d3e8` |
| Opening | "Arrival" `b00735c2-1c7d-4f7d-b86b-1be64d1f47bc`: the couple has just arrived and is in the upstairs guest room; conversation and music drift up; guests still arriving |
| Scenario defaults | `DefaultRPThemeProfileId` `b8d7bf4866f24676a468468c55c2b345`; `DefaultIntensityProfileId` `96b9e19cd16048a49e6460d0c115e658`; `DefaultSteeringProfileId` `ba99d5b9f5be4584ab72e93bb311dae4` (style "Sultry"); intensity floor `Atmospheric`, ceiling `Hardcore` |

### 1.1 Data issues the converters must report (never guess)

| Issue | Converter behavior |
|---|---|
| The persona template `e5043e83-...` is not in `Templates` | The husband's `CharacterDefinition` uses identity source `Persona` (the session's persona); report the dangling id |
| `DefaultRPThemeProfileId` `b8d7bf48...` is not in `RPThemeProfiles` | Irrelevant to Drama (tendencies come from section 3.12); report it |
| The plot goal is arc-direction language ("leads to intense physical encounters") | Not copied into any contract (A-43); used only as evidence for the default tendencies |
| No supporting cast exists | Generated once into the pack (section 3.17), per `CONTENT-MIGRATION-PLAN.md` section 7 |

## 2. The Party's Drama setup (`ScenarioSetup`, scope `Scenario:a3f6e87d-a6b0-4161-9888-efec7db35039`)

| Field | Value | Method |
|---|---|---|
| `timeframeId` | `timeframe.the-party` | L |
| `writingStyleId` | `style.sultry` | D |
| Cast | `becky` (wife, principal, Engine), `dean` (other-man, principal, Engine), `husband` (husband, principal, `OperatorChoice`: the session decides engine or operator control), `host`, `guest-1`, `guest-2`, `guest-3` (background) | D + G |
| Pairs with origin left open | `becky-dean`, `husband-dean` (genesis proposes from all 15 origin types; the plot's "friends and co-workers" is passed to genesis as context) | D |
| Couples | `becky-husband`, marriage options: all six marriage presets, weights proposed by L with rationale | L |
| Arrangement | Not stated: chosen at session creation from `none`, `hotwife`, `open` (sanctioned arrangements feed `arc.sanctioned`) | D |
| Locations | The five scenario locations, plus `kitchen` and `living-room` (G: the party needs public spaces; derived from "areas in the house") with privacy values (L, rationale per location) and adjacency. **Current (2026-11-09):** the active setup still has seven entries for legacy sessions; new sessions project 12 asset-backed locations, including the Hallway and the sub-spaces. | D + G + L |
| Start presence | Everyone in their arrival places: the couple in the Guest Room (opening text), Dean and the guests in the Game Room / living room | L |
| Openings | `world.arrival` | L |
| Tendencies | `tendency.brief-disappearance`, `tendency.public-facade`, `tendency.ntr-open-world`, equal weights | D |
| Session defaults | Intensity floor rung 1 and ceiling rung 5, from the scenario's `DefaultIntensityFloor` `Atmospheric` and `DefaultIntensityCeiling` `Hardcore` (section 3.8 map) | D |
| Boundaries | The global boundary set (section 3.7) | D |

> **Amendment 2026-11-09:** the active `ScenarioSetup` remains v15 for legacy sessions. New sessions
> snapshot a projected setup; locations come from `SceneAssets`. The cast voyeur flag is resolved from
> each character's `DefaultEncounterProfileId` encounter profile (`HiddenVoyeur` or `Voyeurism > 45`),
> not from a preset dimension. See `DRAMA-LOCATION-BRIDGE-PLAN.md`.

## 3. Manifest by kind

Columns: **Ids** (exact for D, pattern + minimum for L / G), **Sources**, **Method**, **Accepted by** (validator rule from
`DATA-MODEL.md` section 5.7 or a coverage test from `TASKS-S2.md`).

### 3.1 `DimensionDefinition`

| Ids | Sources | Method | Accepted by |
|---|---|---|---|
| Every path marked S2 in B-193 DESIGN-SPEC section 3 plus `DATA-MODEL.md` section 5.1 (about 45) | B-193 spec; stat -> dimension map | G (from the spec) | V-001/002 over every pack entry; `RegistryCoverageTests` (every path any S2 entry reads exists) |

### 3.2 `FactType`

| Ids | Sources | Method | Accepted by |
|---|---|---|---|
| The 48 legacy event ids (`betrayal-committed` ... `wife-orgasm`; 33 used by the Party families) | `RPThemeSemanticEventMappings` (165 rows), stat mappings (230) | D (+ G for missing descriptions) | Args schema present; effects CEL valid |
| Knowledge: `told`, `asked`, `lied`, `confessed`, `noticed`, `suspected`, `discovered`, `hides-knows`, `feigns-innocence`, `alibi-believed`, `alibi-doubted`, `evidence-found` | `CONTENT-MIGRATION-PLAN.md` section 7 | G | Each has `outcomeClass` Disclosure or Perception |
| Presence: `arrived`, `left`, `moved` | ARCHITECTURE-V2 section 5 (Presence class) | G | `outcomeClass` Presence |
| Intimacy: `intimacy-step` (args `a`, `b`, `code`) | Climax beat codes `1a`..`8g` | G | Used by every ladder storylet's preconditions |
| Party texture: `drink-taken`, `game-played`, `danced`, `stepped-out` | Scenario text | G | Referenced by at least one storylet |

### 3.3 `Storylet` (about 120)

| Group | Ids | Sources | Method | Accepted by |
|---|---|---|---|---|
| Per-pair escalation ladder | `ladder.1a` .. `ladder.8g` (32) | `ClimaxBeatEntries` (32 rows, `HintsJson`) | D (structure, hints -> must-include) + L (stop conditions) | Preconditions read only the pair's `intimacy-step` facts and state (A-41); crossing checks on 1c, 2b, 2d, 3a, 3b, 5a, 5b, 8b; `MinTurnsBeforeAdvance` and `NextBeatCode` not used |
| Party world events (initiator `World`) | `world.arrival`, `world.drinks-flow`, `world.games-start`, `world.hot-tub-opens`, `world.someone-leaves-the-room`, `world.interruption`, `world.guests-thin-out`, `world.bedtime`, `world.overnight`, `world.morning` (10) | Opening, timeframe, location texts | G | Keyed to `world.clock.*` and presence; none reads a count |
| Becky's agendas | `wife.*`: socialize, couple-time, keep-distance, get-air, seek-attention, conceal, confess, retire (>= 8) | B-193 section 10; Becky's description | G | V-012: >= 2 non-transgression agendas |
| The husband's agendas | `husband.*`: socialize, games, drink, couple-time, check-in, watchful, confront, encourage (>= 8) | B-193 section 10; `CONTENT-MIGRATION-PLAN.md` section 10 example | G | V-012 |
| Dean's agendas | `om.*`: socialize, befriend, pursue (offer a drink, invite to a game, private compliment, get her alone), opportunity (follow her out, join her alone), back-off, brag (>= 10) | B-193 section 7.1; `SeductionArchetypeCatalog`; `otherman-*` events | G + L | V-012; intentions read `dyad(...).attraction` (no click, no traction) |
| Background agendas | `bg.*`: host, pull-into-games, gossip, notice, retire (>= 5) | B-193 section 10 | G | Every background agent can initiate >= 2 |
| Tendency situations | `brief-disappearance.*` (>= 8), `public-facade.*` (>= 8), `ntr-open-world.*` (>= 6) | Phase guidance: 15 + 20 + 5 rows; AI notes: 77 + 90 + 11 (KeyScenarioElement, InteractionDynamics, Variation, Avoidance, HardConstraint); scenario-guidance template `5f9a5d7b-2b34-4a2f-ae6d-9a8a2d8d1005` (brief disappearance) | L | Each has an owner (V-004); no phase name, stage, or count anywhere (V-003); contracts pass the lexicon (V-006) |
| Knowledge and consequences | `knowledge.*`: lie/alibi, suspicion, confrontation, confession, discovery; `consequence.*`: after a refusal (each side), after a crossing (guilt, thrill) (>= 10) | `CONTENT-MIGRATION-PLAN.md` section 7; events `lying-to-husband`, `excuse-cover`, `near-discovery`, `guilt-*`, `deep-regret` | G + L | At least one storylet creates a false belief (G2 needs a lie) |
| Closings | `closing.<recognizer>.<basin>` for every S2 basin + `closing.<recognizer>.unnamed` (>= 11) | B-193 section 7.2 | G | Every basin has exactly one closing (`ClosesBasins`) |

### 3.4 `ArcRecognizer`

| Ids | Basins (S2) | Sources | Method | Accepted by |
|---|---|---|---|---|
| `arc.affair` (wife x other man) | `fling-ended`, `feelings`, `hidden-ongoing`, `recommits` + unnamed | Brief-disappearance and public-facade families' arcs | G + L | V-005 (>= 2 basins + unnamed) |
| `arc.discovery` (husband x wife x other man) | `confronted`, `pretends` + unnamed | `infidelity-public-discovery`, `near-discovery` | G + L | V-005 |
| `arc.sanctioned` (couple x other man) | `open`, `joins` + unnamed | `ntr-open-world` | G + L | V-005 |

Milestones (fact patterns): first flirt, first private moment, first kiss (`intimacy-step 1c`), crossing, repeat, lie
to the husband, suspicion, near-discovery, discovery, confession, recommitment, the husband allows, the husband joins.

### 3.5 `ReasonDefinition`

| Ids | Sources | Method | Accepted by |
|---|---|---|---|
| `reason.neglect`, `reason.intimacy-gap`, `reason.curiosity`, `reason.opportunity-chemistry` | Wife profiles (Neglected, Dutiful / Asexual, Curious / Exploring, Drifting), `wife-reawakening`, events `husband-neglect-felt`, `focus-shift`, corpus `seduction.md` | L | Entry / exit / progress CEL valid; progress keyed to existing fact types; every crossing check's propensity reads `crossingSupport` |

### 3.6 `DriftRule` (>= 8)

Unmet needs grow per hour; met needs fall on matching facts; `affect.intoxication` rises with `drink-taken` and
decays per hour; arousal and tension decay; guilt decays slowly unless reinforced; attraction and familiarity grow
through contact facts; the couple's satisfaction drifts with frequency. Method G; accepted by V-010 and
`DriftRuleTests` (bounded under 24 simulated hours).

### 3.7 `BoundaryRule`

| Ids | Sources | Method | Accepted by |
|---|---|---|---|
| `boundary.no-same-sex` | The primer's global rule (`SystemPrimerSlot`) | D | Applied at all four stages (tests) |
| `boundary.deal-breaker.<catalogId>` | `ThemePreferences` rows with `Tier = 'HardDealBreaker'` (join `ThemeCatalog`) | D | One entry per row; zero rows is reported, not an error |

Character hard limits are compiled from `CharacterDefinition.hardLimits` at genesis (not pack entries).

### 3.8 `IntensityRung` (5)

| Id | Source tone profile | `imageNarrativePhase` |
|---|---|---|
| `rung.1` | Emotional `a441720bf98d49d5b599aa460114a8f6` | `BuildUp` |
| `rung.2` | Suggestive `532a47bbd12440a4ac389b82a1fb3ece` | `Committed` |
| `rung.3` | Sensual `516919b1749847e8bc14a60663695f28` | `Approaching` |
| `rung.4` | Erotic `3e2e718f84c246b8a447a2d96b57f9ca` | `Climax` |
| `rung.5` | Hardcore `1d17c36adbe9446785e6d9ae75a829dd` | `Climax` |

Directives copied verbatim (D); phase-offset columns dropped. The six `PhaseRuleOfThumb` rows (`phase-rot-*`) attach
as `rulesOfThumb` through this fixed map: Opening -> 1, BuildUp -> 2, Committed -> 3, Approaching -> 4, Climax -> 5,
Reset -> 1; sentences with arc direction are dropped by L (A-43). The scenario's intensity floor `Atmospheric` maps to
rung 1 and ceiling `Hardcore` to rung 5 (explicit map in the converter). The `imageNarrativePhase` column is the
`DATA-MODEL.md` section 9.3 compatibility value for the image pipeline only.

### 3.9 `TimeframeProfile`

`timeframe.the-party` (L from the timeframe text): start day 0 at early evening, span to late morning of day 1,
`endBehavior` `Close`, an intensity envelope that permits lower rungs while the party fills and the morning arrives and
every rung through the night (proposed with rationale, operator-editable), history window. Accepted by a test that
the envelope covers the span without gaps.

### 3.10 `TempoBounds`

`tempo.linger` (0-15 min), `tempo.steady` (15 min-6 h), `tempo.push` (1-18 h, the overnight step) from B-173
section 3.2 (D); word targets from the Sultry style (200-400; narrative from `NarrativeWordTarget*`) (D).

### 3.11 `VerifierPolicy`, `EngineSettings`

`verifier.default` (G from ARCHITECTURE-V2 section 13: `RejectStep` for Crossing, Disclosure, Perception;
`AcceptWithDeviation` for Style and Tempo; `maxRepairs` 2). `engine` (G: every field of `DATA-MODEL.md` section 3.2
with a rationale line; `modelSeeds` per Drama role; `ScenarioEngineSettings` `default` holds only legacy selection
weights, none of which carry over - the converter records that finding).

### 3.12 `TendencyBundle` (3)

| Id | Sources (themes) | Method |
|---|---|---|
| `tendency.brief-disappearance` | `infidelity-brief-disappearance`, `-v2` (disabled), `-v3` | D (merge, labels, ScenarioDistinction notes) + L (tag weights) |
| `tendency.public-facade` | `infidelity-public-facade-v3`, `-v4`, `infidelity-public-facade-exhibition`, `infidelity-public-discovery` | D + L |
| `tendency.ntr-open-world` | `ntr-open-world` | D + L |

Accepted by NS-7 (a tendency biases its basins without scripting them).

### 3.13 `WritingStyle`, `RoleDefinition`

`style.sultry` (`ba99d5b9f5be4584ab72e93bb311dae4`), `style.atmospheric` (`e8f2a1c3d5b74f6a9e4d2c8f1a3b5d7e`) - D.
`role.wife` (`5fa3cb52-...`), `role.husband` (`3ae516f2-...`), `role.other-man` (`bb4d7751-...`), `role.background`
(`39c9393a-...`) - D for ids and descriptions; agenda tags and ranges G from B-193 sections 7.1 and 10.

### 3.14 `CharacterPreset` (S2 subset)

| Ids | Sources | Method |
|---|---|---|
| `wife.devoted`, `wife.reserved` | Loyal Good Wife; Shy / Reserved; Prude | D (range rule, B-193 section 4.1) + L (text-derived dimensions) |
| `om.charmer` | The Charmer; The Jedi Master | D + L |
| All 8 `husband.*` | The husband profiles per B-193 section 9 | D + L |
| `bg.host`, `bg.guest`, `bg.observant-friend`, `bg.reveller` | none (new) | G |
| `sexself.low-libido`, `sexself.balanced`, `sexself.high-libido` | Dutiful / Asexual; Nymphomaniac; new | D + L |
| The six `marriage.*` presets | B-193 section 4.7 | D + L |

### 3.15 `CharacterDefinition`

| Id | Identity | Personality options | Sexual-self options | Hard limits |
|---|---|---|---|---|
| `char.becky` | template `de351eb3-...` | `wife.devoted` (her stats equal Loyal Good Wife), `wife.reserved` - weights by L with rationale | `sexself.low-libido`, `sexself.balanced` | L proposes from her description; the operator confirms at G2 |
| `char.dean` | template `a4894571-...` | `om.charmer` | `sexself.balanced`, `sexself.high-libido` | L |
| `char.party-husband` | `Persona` | all 8 `husband.*`, equal weights | all three generic sexual selves | L |
| `char.host`, `char.guest-1..3` | generated names and looks | `bg.*` | `sexself.balanced` | `[]` |

### 3.16 `OriginType`, `CompatibilityRule`, `GenesisRule`, `Vocabulary`

| Kind | Ids | Method |
|---|---|---|
| `OriginType` | The 15 `origin.*` of B-193 section 5 | G |
| `CompatibilityRule` | `click.1` .. `click.6`, `click.12` | G |
| `GenesisRule` | `seed.need.*` (6), `seed.affect.*` (7), `contradiction.*` (>= 4, incl. neglected marriage with a caring husband), `requirement.*` | G |
| `Vocabulary` | `sexual-tags` (L from climax beat hints, `RPPositions`, `RPFinish*`, theme keywords), `attraction-tags`, `agenda-tags`, `arc-direction-lexicon` (A-43 phrases + phrases mined from legacy directive prose), `trait-tags` | G + L |

### 3.17 Supporting cast (generated once into the pack)

`host` (the party's host; sociable, attentive), `guest-1..3` (friends and co-workers per the plot; one observant, one a
reveller) with names, looks, voices, and presets; G from the scenario text with provenance
`generated: supporting cast for "The Party"`.

## 4. Model Manager rows

Seeded by the Drama seeder (`DATA-MODEL.md` section 11), not by the pack: `DramaRender`, `DramaNarrativeClose`,
`DramaVerifier`, `DramaExtraction`, `DramaGenesis`, `DramaContentConversion` -> the `RolePlayGeneration` model with the
`EngineSettings.modelSeeds` values.

## 5. Coverage and acceptance (all automated, `TASKS-S2.md` phase 2.4 and 2.12)

1. Every entry passes V-001..V-014.
2. Every entry has a description and provenance; every legacy row id named in sections 1-3 appears in some entry's
   `SourceJson` (`ProvenanceCoverageTests`).
3. NS-1..NS-4 static checks pass; NS-5..NS-8 headless checks pass on 200 seeds.
4. The first-run test creates a Drama session from "The Party" on a fresh database copy and auto-plays it to
   `Completed` with zero manual input.
5. Re-running every D converter on the same source produces byte-identical entry files (R-5).

## 6. Conversion work packages

| Package | Produces | Prompt file (L) |
|---|---|---|
| CP-1 tone, style, rules of thumb, roles, boundaries, events | 3.2 (legacy events), 3.7, 3.8, 3.10, 3.13 | `tools/drama-conversion/prompts/rules-of-thumb.md` |
| CP-2 ladder | `ladder.*` | `tools/drama-conversion/prompts/ladder-stop-conditions.md` |
| CP-3 presets and characters | 3.14, 3.15 | `tools/drama-conversion/prompts/presets-from-profiles.md`, `character-definitions.md` |
| CP-4 tendencies and situations | 3.3 tendency situations, 3.4, 3.12 | `tools/drama-conversion/prompts/situations-from-guidance.md`, `recognizers.md` |
| CP-5 party world, agendas, cast | 2, 3.3 world / agendas / knowledge / closings, 3.9, 3.17 | `tools/drama-conversion/prompts/party-world.md`, `agendas.md` |
| CP-6 reasons, drift, genesis rules, origins, click, vocabularies | 3.5, 3.6, 3.16 | `tools/drama-conversion/prompts/reasons.md`, `vocabularies.md` |

Every L prompt states the no-script rules verbatim (`CONTENT-MIGRATION-PLAN.md` section 4.1), asks for JSON matching the
kind payload, and asks for a rationale per value; outputs are validated, then written as pack entries with provenance
`generated: <prompt file> v<version> (DeepSeek flash, call <id>)`.
