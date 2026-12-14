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
| 4 | Interaction History | scene prompt (public history: the last 5 beats) / position prompt (perceived history, pending) | **partial** — the scene half landed; the position half waits on the knowledge audit | the journal's prior beats' prose | `DramaScenePromptBuilderTests` (INTERACTION HISTORY) |
| 0.5 | **Perceived body** (D-172) | position prompt: the others' body lines only when the recorded wardrobe exposes them | **present** | `WardrobeExposure.BodyExposed` -> `PresentAgent.BodyExposed` -> the `BODIES` gate | `WardrobeExposureTests` |
| 5 | Behavioral Frames | scene prompt (observable) / position prompt (own state) | **partial** — mood+bands, not the relational frames | the stance, the bands, the boundary rules | D-169 bands |
| 6 | Character Role Intents / Seduction style | scene prompt | **gap** — the jobs exist in the pack, the style is not rendered | `RoleDefinition`s, character presets | — |
| 7 | Scene Guidance / Phase | scene prompt + manager | **partial** — the brief/frame, no phase guidance | the situation kind, the brief, the theme stage | — |
| 8 | Scene Direction | contract (scene prompt) | **present** | the storylet's must-include/must-not | — |
| 9 | Style Guide (per heat level) | scene prompt | **present** — the legacy five fields per rung | `IntensityRung` 1-5 (verbatim legacy text) | D-170; 40/40 tests |
| 10 | Theme Contract | **manager** (intent/pattern) + scene prompt (current stage register only) | **gap** — the theme contract is not the manager's input yet | the theme machine/definition | — |
| 11 | Session Memory | scene prompt (scene memory) / position prompt (own memory) | **partial** — last scene only | the journal, the arcs/milestones | — |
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

**Current scene-prompt order (2026-12-04):**

`SCENE` -> `SETTING AND TIME` -> `SCENE FRAME` (when present) -> `SCENE MEMORY` (when present) -> `INTERACTION HISTORY` (when present) -> `PLACE` -> `PRESENT` -> `CHARACTERS` (when present) -> `STATE RIGHT NOW`
(when present) -> `STATE IN WORDS` (when present) -> `WHAT EVERYONE IS WEARING` (when present) -> `CONTRACT` -> `STYLE` -> `OUTPUT FORMAT`

This is **not yet the legacy order** (the direction/contract sits after the scene context; the hard constraints are inside
SCENE, not first). The port moves the sections toward the legacy order: the scene context/history before the direction, the
hard constraints first, the style last. Each move is a change-log entry and a test update.

**Current position-prompt order (2026-12-04):** `SYSTEM` -> `CONTRACT` -> `SETTING AND TIME` -> `SELF` (own appearance: "You look like: ...") -> `LOCATION` -> `BODIES`
-> `PERCEIVED HISTORY` -> `RELEVANT BELIEFS` -> `STYLE` -> `OUTPUT FORMAT` (the position prompt is a response to a decided
beat, so the decision comes first; the perception follows as its material. The "history" here is the perceived history,
never the scene's).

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
