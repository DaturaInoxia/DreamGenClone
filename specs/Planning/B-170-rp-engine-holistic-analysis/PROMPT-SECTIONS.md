# PROMPT SECTIONS — legacy structure as the guide, the new prompt's registry and changelog

**Status:** living document. The legacy prompt is the reference architecture; the new engine's prompts are built
incrementally from it, section by section, in the legacy's own priority order. This file is the single place that says, for
each legacy section: **where it goes in the new engine**, **whether it exists**, **what data feeds it**, and **the evidence
that it works**.

## The ownership rule (non-negotiable)

The new engine splits the legacy's single character prompt into **three prompt classes**. A section belongs to exactly one
of them; nothing crosses the line:

| class | what it may contain | what it must never contain |
|---|---|---|
| **Scene prompt** (the narrator) | the public scene, the observable state, the beat's direction | any character's private interior, or another character's knowledge |
| **Position prompt** (the character) | only what **that character** perceives / knows / believes (the `ActorView`), that character's own memory and state | another character's private state, facts the character cannot know (the band words of someone else, the affair, the husband's suspicion) |
| **Manager** (D-168, the encounter) | the intent: the goal, the cast, the place/privacy, the wife's ceiling/willingness as a **hard condition**, the theme contract/pattern, the stage | any prose, any beat naming, any per-scene line |

The engine (selector, gates, verifier) owns the **enforcement**; the manager owns the **conditions and the intent**; the
prompts own the **words**.

## The legacy section registry

Legacy priority order. "Owner" is where the section lands in the new engine. "Status" is present / partial / gap.

| # | legacy section | owner | status | data source | evidence |
|---|---|---|---|---|---|
| 0 | **System preamble + section-priority legend** (writer identity, no-same-sex HARD CONSTRAINT, build/release guidance, what each labeled section is for) | both prompts' **system message** (above the sections) | **present** | the legacy preamble; per prompt class (scene narrator / character voice) | `PromptPreambleTests` |
| 1 | HARD CONSTRAINT blocks (no same-sex; boundaries) | engine (BoundaryRule) + scene prompt (one line) | present | `BoundaryRule` entries, `EngineSettings` | verifier boundary rules |
| 2 | User Direction / Staged Scene Directions | manager/operator → contract (scene prompt) | **partial** — the operator `+` positions are not in the prompt | step `InputJson` operator positions, the contract | — |
| 3 | Scene Context (Last Narrative, Current Turn) | scene prompt | **partial** — last scene only, no Current Turn | `SceneMemory` | — |
| 4 | Interaction History | scene prompt (public history: the last 5 beats) / position prompt (`MEMORY`, per-character prose, D-500) | **present (split)** — the scene half is INTERACTION HISTORY; the position half is the writer's `MEMORY` (own channels + perceived shared scene), while the raw perceived facts stay in the verifier view reference | the journal's prior beats' prose (`StepProse`) | `DramaScenePromptBuilderTests` (INTERACTION HISTORY), `D500WriterPromptTests`, `ActorMemoryBuilderTests`; D-500 |
| 0.5 | **Perceived body** (D-172) | position prompt: the others' body lines only when the recorded wardrobe exposes them | **present** | `WardrobeExposure.BodyExposed` -> `PresentAgent.BodyExposed` -> the `BODIES` gate | `WardrobeExposureTests` |
| 5 | Behavioral Frames | scene prompt (observable) / position prompt (own state) | **partial** — mood+bands, not the relational frames | the stance, the bands, the boundary rules | D-169 bands |
| 6 | Character Role Intents / Seduction style | scene prompt | **gap** — the jobs exist in the pack, the style is not rendered | `RoleDefinition`s, character presets | — |
| 7 | Scene Guidance / Phase | scene prompt + manager | **partial** — the brief/frame, no phase guidance | the situation kind, the brief, the theme stage | — |
| 8 | Scene Direction | contract (scene prompt) | **present** | the storylet's must-include/must-not | — |
| 9 | Style Guide (per heat level) | scene prompt | **present** — the legacy five fields per rung | `IntensityRung` 1-5 (verbatim legacy text) | D-170; 40/40 tests |
| 10 | Theme Contract | **manager** (intent/pattern) + scene prompt (current stage register only) | **gap** — the theme contract is not the manager's input yet | the theme machine/definition | — |
| 11 | Session Memory | scene prompt (scene memory) / position prompt (own `MEMORY`) | **partial** — scene memory is the last scene; the position gets per-character prose memory (D-500), no LLM roll-up yet | the journal (`StepProse`/plans), the arcs/milestones | `ActorMemoryBuilderTests`, `D500WriterPromptTests`; D-500 |
| 12 | Scenario / AI Guidance Notes | scene prompt | **partial** — setting/place, not the guidance notes | `ScenarioSetup` | — |
| 13 | Turn Context / POV / subsequent actor | **position prompts** | **partial** — the per-position render exists | the position index, the actor view | — |
| 14 | Pacing / Phase | scene prompt (brief) | **partial** | the brief's pacing; the phase | — |
| 15 | POV Character / Characters / Wardrobe | scene prompt (CHARACTERS: appearance/observable body) + position prompt (SELF/PRESENT: own state; BODIES: the sexual stats) | **present (split)** — the scene gets the appearance, the character prompt gets the sensations; the character prompt still lacks the perceived appearance of the others | `CharacterDefinition` physical attributes + description; the preset/wardrobe state | `CharacterDescriptionBuilderTests`; the scene `CHARACTERS` test uses Dean's real definition (6'1", brown hair, green eyes, a long, thick cock) |
| 16 | Wife Willingness to Cheat (verdict/ceiling/ladder) | **manager + engine gate** (numbers); scene prompt gets only the register sentence | **gap** | the wife's dimensions, the `IntensityWindow`, the boundary rules | — |

## The prompt layout (physical section order)

The ORDER of the sections in the prompt is part of the prompt's behaviour, not a formatting detail: the legacy placed its
hard constraints first and its style last, and the writer's attention follows that order. Every section addition must say
where it goes physically, and the builders must emit the sections in the documented order. A test pins the order so a
refactor cannot silently reshuffle the prompt.

**Legacy physical order (the reference):**

1. HARD CONSTRAINT blocks
2. User Direction
3. Staged Scene Directions
4. Scene Context (Time, Last Narrative, Current Turn)
5. Interaction History
6. Behavioral Frames
7. Character Role Intents
8. Scene Guidance
9. Scene Direction
10. Style Guide
11. Theme Contract
12. Session Memory
13. Scenario
14. Turn Context
15. Pacing / Phase
16. POV / Characters / Wardrobe
17. HARD CONSTRAINT — Wife Willingness
18. Style (the closing heat/word target)

The **system message** (the preamble + the legend) is sent before the user sections; it is not one of the user sections,
so it precedes the layout below.

**Current scene-prompt order (2026-12-20):**

The `SCENE` system section is sent as the **system message only** (D-506); the user-message sections are:
`SETTING AND TIME` -> `SCENE FRAME` (when present) -> `PREVIOUS PAGE` (when present) -> `INTERACTION HISTORY` (when present) -> `PLACE` -> `PRESENT` -> `CHARACTERS` (when present) -> `STATE RIGHT NOW`
(when present) -> `STATE IN WORDS` (when present) -> `WHAT EVERYONE IS WEARING` (when present) -> `SPEECH` (when present) -> `CONTINUE FROM HERE` (when present) -> `CONTRACT` -> `STYLE` -> `OUTPUT FORMAT`

This is **not yet the legacy order** (the direction/contract sits after the scene context; the hard constraints are inside
SCENE, not first). The port moves the sections toward the legacy order: the scene context/history before the direction, the
hard constraints first, the style last. Each move is a change-log entry and a test update.

**Current position-prompt order (2026-12-20, D-500 + D-506):** `SYSTEM` -> `CONTRACT` -> `SETTING AND TIME` -> `SELF` (own appearance: "You look like: ..."; state in words: `State in words:` from `DimensionBandLexicon`, not the raw `affect.<key>=`/`need.<key>=` table) -> optional `WHAT YOU KNOW OF THE TWO MEN` (wife only, after SELF) -> `LOCATION` -> `BODIES`
-> `MEMORY` -> `BELIEFS` -> `STYLE` -> `OUTPUT FORMAT` (the position prompt is a response to a decided beat, so the decision comes first; the perception follows as its material. `MEMORY` is the character's own prose memory, newest first; `BELIEFS` is natural language, with the named suppressions of `BeliefWriter.SuppressedFactTypes`. The raw perceived facts and raw beliefs are the verifier's separate structured view reference, not writer sections; it keeps the raw self frame).

## The summary output (not a prompt section)

D-192 (2026-12-05): the close call is the step's **summary**. It is a RECAP of the beat, not prose: the story is the
scene and the positions. The summary is stored on `StepProse.Summary` (the `summary` key in `RendersJson`; old rows carry
`close`), and it is rendered as its own actor line **after** the positions — never appended to the narrative passage. It
is not fed back to a character as prose and it never decides an outcome. **It is not validated at all**: no extraction,
no verifier, no boundary or relocation check, and it writes no fact. A failed or timed-out summary is non-fatal: the step
commits without it and journals `DramaSummaryFailed`.

## The incremental rule

- Add a section **only when an observed failure asks for it** (the finish prompt asked for the style fields; the continuity
  failures will ask for Interaction History; the knowledge leak will constrain the position prompts).
- Add it in the legacy priority order above.
- Each addition: the **data source** named, a **test** pinning the section's content/order, and (when it changes
  behaviour) a **night** cited. "In the prompt" is not "proven".

## Changelog

| date | section | change | pack | test / evidence |
|---|---|---|---|---|
| 2026-12-20 | Position SELF / scene system / BELIEFS / watcher / handoff (D-506) | position SELF renders `State in words:` from `DimensionBandLexicon` (no raw `affect.<key>=`/`need.<key>=` table; the verifier reference keeps the raw self frame); the scene `SCENE` system text is no longer repeated as a user `## SCENE` block; `discovered` beliefs are suppressed by the named `BeliefWriter.SuppressedFactTypes` set (never the generic `learned what X was hiding`); a watcher's prior cover matching the handoff is removed from MEMORY; PREVIOUS PAGE omits the recap summary when the scene text is present; INTERACTION HISTORY is strictly older committed beats than PREVIOUS PAGE; rung-3 STYLE states the act-terms precedence; the open-act stop is `ContractBuilder.OpenActStopClause`; the wardrobe clause labels the transition from the baseline | no pack change | `D500WriterPromptTests`, `ActorMemoryBuilderTests`, `BeliefWriterTests`, `DramaPromptBuilderTests`, `DramaScenePromptBuilderTests`, `ActStagingTests`, `ContractBuilderTests`, `SceneHistorySplitTests`; D-506 |
| 2026-12-19 | Position MEMORY / BELIEFS (D-500/D-501) | the writer's raw `PERCEIVED HISTORY` / `RELEVANT BELIEFS` tables are replaced by prose `MEMORY` (recent beats full, older beats deterministic excerpts, configured by `historyWindow.memory`) and natural-language `BELIEFS`; the verifier keeps a separate structured view reference | 1.9.171 | `ActorMemoryBuilderTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `DramaPromptBuilderTests`; D-500/D-501 |
| 2026-12-05 | Summary output | the close call writes the step's **summary** (an omniscient recap), stored on `StepProse.Summary` and rendered as its own actor line after the positions; it is not appended to the narrative and a failed/timed-out call is non-fatal | - | `StepProseTests`, `DramaTranscriptBuilder`, `DramaPromptBuilderTests`; D-192 |
| 2026-12-04 | Style Guide | scene prompt prints the legacy five fields per rung; finish beats are the Hardcore phase ([5,5]) | 1.9.37 | `FinishSystemS1Tests`, `FinishContractDirectnessTests`, `DramaScenePromptBuilderTests` 40/40 |
| 2026-12-04 | State in words | the band lexicon (10 dimensions) rendered for the position's own agent | 1.9.35 | `DimensionBandLexiconTests`, `DimensionBandPromptWiringTests` |
| 2026-12-04 | Finish direction | `finish.him` contract is one coherent scene direction; the finish clause is direct; the generic mechanics skipped | 1.9.36 | `FinishContractDirectnessTests` |
| 2026-12-04 | Ignition journal | the director's re-selection carries the full ignition report on every beat | 1.9.32/1.9.36 | harness probes; `WithIgnition` |
| 2026-12-04 | Perceived body gate (D-172) | the other agents' body lines in `BODIES` render only when the recorded wardrobe exposes them (the man's cock out, the woman's cunt bare); a clothed body is not in another character's prompt | - | `WardrobeExposureTests` 5/5; prompt suites 57/57 |
| 2026-12-04 | Own appearance in SELF (D-172, own half) | the character prompt's SELF opens with the character's own appearance ("You look like: ..."), from their own `CharacterDefinition`; the others' bodies stay in BODIES and await the seen gating | - | `DramaPromptBuilderTests` 52/52 |
| 2026-12-04 | INTERACTION HISTORY (D-174, scene half) | the scene prompt carries the last 5 committed beats before the previous scene (oldest first, after SCENE MEMORY, truncated at the history budget with a marker) | - | `DramaScenePromptBuilderTests` 23/23; the section-order test updated |
| 2026-12-04 | Position CONTRACT-first (D-173) | the character prompt's section order is now SYSTEM -> CONTRACT -> SETTING AND TIME -> SELF -> LOCATION -> BODIES -> PERCEIVED HISTORY -> BELIEFS -> STYLE -> FORMAT; the legend matches | - | `DramaPromptBuilderTests` 48/48; the architecture-order test updated |
| 2026-12-04 | CHARACTERS (D-171) | the scene prompt gains the present characters' appearance and observable body from the `CharacterDefinition` (the endowment in prose: "a long, thick cock", the wife's "an extremely tight cunt"); the private sensation stats stay in the position prompts' BODIES | 1.9.37 | `CharacterDescriptionBuilderTests`; the scene `CHARACTERS` test uses Dean's real definition (6'1", brown hair, green eyes, a long, thick cock); 26/26 |
| 2026-12-04 | System preamble | both prompts open with the legacy identity, the no-same-sex HARD CONSTRAINT and the section-priority legend | - | `PromptPreambleTests`; scene/position templates |
| 2026-12-04 | Layout | the physical section order is recorded (legacy order, current scene/position orders) and pinned by `TheScenePromptSections_AreInTheDocumentedOrder` (relative order; conditional sections omitted) | - | `DramaScenePromptBuilderTests` 21/21 |

## Open decisions (operator)

- The **seduction style / role intent** text: authored per character/scenario in the pack, or derived from the role
  definitions?
- The **theme contract** as the manager's intent: authored where (the scenario's theme definition)? The writer gets only
  the stage register.
- The **wife's ceiling**: the numeric derivation stays in the engine; the writer gets only the register sentence — confirm.
- The **knowledge boundary**: a per-position prompt audit test is required before the position prompts gain the history/
  memory sections.

## D-494 / D-495 prompt changes (2026-12-19)

- The **scene prompt** gains `WHAT <wife> KNOWS OF THE TWO MEN` after `CHARACTERS` (when the wife is present): the husband's full physical description always and the other man's full description after the pair has crossed, his observable appearance only before it. The **wife's position prompt** gains `WHAT YOU KNOW OF THE TWO MEN` after `BODIES` (D-500 later moves it directly after `SELF`, before `LOCATION`).
- The **SPEECH** section (D-437 / D-512 / D-525) now carries a per-speaker instruction block for every V/X setting and the role-relative adoration band, plus (D-525) the other man's own Husband reference bullet for the other-man speaker only; `EngineSettings.sectionBudgets.speech` is raised to 4000 in pack 1.9.167. The composition rule states the independent adoration and husband-reference axes. The shared scene stays watcher-blind; the watcher's hearing clause reads the same bands.
- `CharacterDescriptionBuilder.Text` now prints every authored physical trait (sexual confidence, oral skill, clothing style, attractiveness and the authored face/body fields); `AppearanceText` is the observable-only split.
- The D-172 perceived-appearance gap for the two men in the wife's prompt is closed: her husband's full description always, the other man's after the crossing; before the crossing she has only what she can see of him, not his body or performance. The D-475 clothed-touch tactile clause remains a specific pre-crossing tactile exception.

Evidence: `SpeechBandsTests`, `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests`, `DramaScenePromptBuilderTests`, `DramaPromptBuilderTests`; prompt/pack union 162/162; D-494/D-495 in `DECISIONS.md`.
## D-496 prompt rework (2026-12-19) - the context becomes writer instructions

| section | change | pack | test / evidence |
|---|---|---|---|
| PRESENT | it now prints the voice and **every** selected genesis layer under its structural label (`Personality:`, `Sexual self:`, `Circumstance:`), never the preset id; the old code printed only `notes[0]` (the personality) and dropped the sexual self. A lead says to write the people from voice/casting, not repeat the lines. | - | `DramaScenePromptBuilderTests.Build_NamesEachPresentAgentsGenesisLayers_AsAuthoredVoice`, `Present_PrintsEveryGenesisLayer_NotOnlyThePersonality`; D-496 |
| CHARACTERS / SELF | `CharacterDescriptionBuilder.Text` appends `SexualTraitGuide.Summary`: each sexual/physical band is translated into a direct instruction (`Skilled` = good in bed above average; `High` drive = wants sex regularly and is eager; `Extremely tight` = the partner feels it; `Highly sensitive` = every touch lands; `Very wet` = gets soaked quickly; `Multi-orgasmic` = comes easily and repeatedly; `Virtuoso` = a really good lover; a Long/Thick endowment = the partner feels it). `AppearanceText` remains observable-only. | - | `SexualTraitGuideTests`; `CharacterDescriptionBuilderTests`; D-496 |
| Wife knowledge | after the crossing, the wife's two-men block also carries the pair crossover (`SexualTraitGuide.Pair`): Dean's skill/endowment and Becky's tight/wet/sensitive/multi-orgasmic body combine; he feels and knows her tightness/wetness; she comes easily and repeatedly; ordinary scenes carry her drive and his confidence. Before the crossing the pair line is absent. | 1.9.168 | `WifeCharacterKnowledgeTests.AfterTheCrossing_ThePairInstruction...` / `BeforeTheCrossing_ThePairInstructionIsAbsent`; D-496 |
| STATE IN WORDS | labels + band + use guide instead of `need.climax=...` raw keys (`- Need to come - about to break: the pressure for her own release; ...`); the lead now tells the writer to use the state as a lens, show it in behaviour/voice, never print the label/band/number, and never add a new action. | 1.9.168 | `DimensionBandLexiconTests`; `DramaScenePromptBuilderTests.Build_RendersTheStateInWordsBlock_ForThePositionsAgent`; D-496 |

The `dimension-bands` vocabulary now authors a `use:` guide per dimension (D-169 extended); pack `drama-core@1.9.168` (959 entries, hash `9d3a6ac50e816339fcef7cfead85e8df0e9d4358108cec649580a3609e236c2e`). The `STATE RIGHT NOW` AffectMood prose is unchanged; it sits beside the explained band lines. The pair line is in the shared scene and the wife's prompt, not in the other man's private prompt.

The mood, opening-situation and speaking-register builders require the dimensions they read from seeded agent/dyad
state. Missing required dimensions fail as `DRAMA-CFG-002`; a stored zero remains a valid reading.

### D-498 (2026-12-19) - the STATE RIGHT NOW / STATE IN WORDS arousal bands now share the 34/67 boundaries

`AffectMood.Arousal` main bands are now `<34` low, `34-66` warm, `>=67` turned on past hiding; the old `>=60` "already aroused and it is not hiding" band is removed and the old `>=75` top is at 67. The 15-33 and below-15 lines remain low-band prose subdivisions. This matches `DimensionBandLexicon`'s 34/67 partition and removes the 34-35 gap where `STATE RIGHT NOW` said "not aroused yet" while `STATE IN WORDS` said "warm and rising" (session 933d9c50 step 40.2). `drift.affect.arousal` also now guards on both `a:self` and `b:self` intimacy-step facts so the other man does not decay during an open encounter; pack `drama-core@1.9.169` (959, `ecd8c3b9679b2a976721631452bd51154012a50390fc997f3a595acdd6bc35a4`). See D-498 in `DECISIONS.md`; `AffectMoodTests`, `ArousalDriftGuardTests`.
### D-499 (2026-12-19) - the trait guide pair is complete and the conditional clauses are explicit

`SexualTraitGuide.Pair` now prints every authored trait on both sides: his skill/drive/confidence/oral skill/cock/stamina/recovery/finish; her skill/drive/confidence/oral skill/cunt/sensitivity/lubrication/orgasms. The pair's "with a lover this skilled" clause is used only when his `SexualSkill` is top, and for Multi-orgasmic also requires top stamina/recovery; non-top skill says `his skill is {value}` and "not more than he is bringing". Above average/Average/Needs effort/Rarely/Anorgasmic use exact option meanings; `DriveMeaning` no longer conflates Very high/Very low; `EndowmentPhrase` picks a/an and is shared with `CharacterDescriptionBuilder` for the raw Body line. `SexualTraitGuideTests` now overrides fixed attribute values and adds coverage for the new cases. Wording and `PhysicalAttributesCatalog` option lists remain code; the content trait:option guide is the proposed next design (D-499). Guide/prompt tests 96/96.

## D-500 / D-501 — writer MEMORY and natural BELIEFS (2026-12-19)

- **Position order:** `SYSTEM` -> `CONTRACT` -> `SETTING AND TIME` -> `SELF` -> optional `WHAT YOU KNOW OF THE TWO MEN` -> `LOCATION` -> `BODIES` -> `MEMORY` -> `BELIEFS` -> `STYLE` -> `OUTPUT FORMAT`.
- **`MEMORY`:** the character's own experience as prose, newest first: the configured `fullRecentBeats` rendered in full (scene, own public, own covert, own private) and the configured `excerptOlderBeats` as deterministic sentence-boundary excerpts with a truncation marker. `fullRecentBeats`/`excerptOlderBeats`/`excerptSentences`/`excerptMaxChars` are authored on `TimeframeProfile.historyWindow.memory` (party/campground `1/4/2/400`); there is no code default. Full recent memory over `sectionBudgets.history` fails `DRAMA-BUD-001` naming the memory section; old excerpts are trimmed with an honest marker. The reader summary, raw facts and other actors' private/covert are never copied.
- **`BELIEFS`:** natural-language lines naming the cast, suppressing presence rows (`seen`/`present`; `LOCATION`/`BelievedPresence` owns them), with neutral "You believe that ..." / "You no longer believe that ..." wording (no authored Level wording exists; no numeric confidence/level/pretence/source ids/proposition syntax). Unknown proposition types fail `DRAMA-CFG-002`.
- **Verifier split:** `DramaPromptBuilder.ViewSummary(RenderPromptRequest)` builds `PositionPrompt.ViewReference` from the structured `ActorView` (setting/time, self frame, location/present/believed presence, all raw perceived fact segments with step/channel metadata, all raw beliefs). It is no longer scraped from the writer's sections; `RepairLoop`'s hidden-vantage check still finds the location's hidden vantage in it.
- **Evidence:** `ActorMemoryBuilderTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `DramaPromptBuilderTests`, `DramaStepOrchestratorTests` (memory on the operator path), `DramaRetryTests` (retry keeps the memory input), `PayloadSchemaValidatorTests`/`PackCatalogValidationTests` (D-501); pack `drama-core@1.9.171`; D-500/D-501 in `DECISIONS.md` and `DRAMA-BACKLOG.md`.

## D-506 - prompt-contract corrective (2026-12-20)

- **Position SELF state:** the raw numeric table (`State: affect.arousal=65.48, ...`) is replaced by `State in words:` built from the same `DimensionBandLexicon`/D-496 band lines the scene's `STATE IN WORDS` uses (`DimensionBandLexicon.Lines`). A position prompt with state dimensions but no authored band lexicon fails `DRAMA-CFG-002`; there is no raw-key fallback. The verifier's `ViewSummary` keeps the raw self frame (D-500 4.7) and its full structured reference. Evidence: `D500WriterPromptTests.PositionSelf_RendersStateInWords_AndNoRawAffectOrNeedKeys`, `DramaPromptBuilderTests.Build_SelfSection_DoesNotCarryTheSelectorsStoryletIntentionsTable`.
- **Scene system text:** `DramaScenePromptBuilder` sends the `SCENE` template only as the system message; the user `## SCENE` block is gone (`ScenePrompt.SystemText` is the one authoritative copy). A `ScenePrompt` still exposes its `Sections` list. Evidence: `DramaScenePromptBuilderTests.SceneSystemInstructions_AreSentOnlyAsTheSystemMessage_NotRepeatedInTheUserText`.
- **BELIEFS:** `BeliefWriter.SuppressedFactTypes` is the named suppression set (`seen`, `present`, `discovered`). `discovered` is suppressed because the belief proposition carries no concrete `what`; the generic `You believe that you learned what X was hiding.` template is removed. Presence stays with LOCATION; other templates keep names/meaning and never print raw keys, ids, confidence, level, pretence or source. Unknown types still fail `DRAMA-CFG-002`. Evidence: `BeliefWriterTests.DiscoveredBelief_IsSuppressedByTheNamedSet_AndDoesNotEraseOtherBeliefs`, `D500WriterPromptTests`.
- **Watcher handoff:** `ActorMemoryBuilder.Build` takes `previousWatcherCover` and drops an exactly matching prior covert from MEMORY; `YOUR PREVIOUS HIDDEN COVER` remains the authoritative handoff, and the watcher's private/older memories remain. Applies to `WatcherPov` and conceal Scene positions; the verifier view is unchanged. Evidence: `ActorMemoryBuilderTests.APreviousWatcherCoverMatchingTheHandoff_IsNotRepeatedInMemory_PrivateAndOlderMemoriesStay`, `D500WriterPromptTests.AWatcherPromptWithAMatchingPreviousCover_PrintsTheHandoffOnce`.
- **PREVIOUS PAGE / INTERACTION HISTORY:** `BuildSceneMemory` and `BuildInteractionHistory` share `PreviousSceneStepIndex`, so the history is strictly older committed beats than the previous page (the old code skipped only the newest journal row). `BuildSceneMemoryBody` omits the `In summary:` recap when the full previous scene is present; a summary-only memory still renders. Evidence: `SceneHistorySplitTests`, `DramaScenePromptBuilderTests.Build_WithSceneMemory_CarriesThePreviousScene_AndDoesNotRepeatTheRecapSummary`.
- **Style precedence:** the rung-3 authored text is unchanged (no content-pack edit); both the scene and position STYLE sections add `DramaPromptBuilder.ActTermsStylePrecedence` - the contract's body-words terms are required, with "no gratuitous graphic anatomy beyond the contract's explicit act terms". Evidence: `DramaScenePromptBuilderTests.Rung3Style_StatesTheActTermsPrecedence_WithoutHidingTheAuthoredRule`, `DramaPromptBuilderTests.Rung3PositionStyle_StatesTheActTermsPrecedence`.
- **Open-act stop / wardrobe transition:** see `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §1b. `ContractBuilder.OpenActStopClause` is the single stop instruction for open acts; `StagingGarments.Clause` labels the transition from the baseline.

## D-568 speech-budget follow-up (2026-12-31, session `e686b98e` step 6)

- **Mixed facade + ordinary SPEECH:** a facade speaker block and an ordinary speaker block can share the section (wife + other man under facade, outsider husband ordinary). The ordinary `CompositionRule` prints only when an ordinary speaker carries a non-None adoration or husband-reference allowance; a V0 husband with no content axis no longer adds the ~1,000-character axis rule that pushed the section to 4101/4000 (`DRAMA-BUD-001`).
- **Compact shared rules:** `SpeechBands.CompositionRule` (738), `SpeechBands.FacadeRules` (679) and `DramaScenePromptBuilder.LineOnceRule` (241) keep every tested instruction but fit the unchanged 4000 budget. Evidence: `DramaScenePromptBuilderTests.TheSpeechSection_MixedFacadeAndOrdinaryHusband_FitsInsideConfiguredSpeechBudget` (V0 and V1), `DramaScenePromptBuilderTests` + `SpeechBandsTests` **87/87**.