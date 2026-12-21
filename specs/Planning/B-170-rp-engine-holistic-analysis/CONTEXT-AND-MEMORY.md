# CONTEXT AND MEMORY — analysis of porting the legacy model into the Drama engine

**Status:** implemented in source and tests (D-500 + D-501, 2026-12-19); the operator session after rebuild + reseed is the acceptance (D-500). Decision A stands.
**Evidence (historical):** `PERCEIVED HISTORY` was empty in every live render prompt while the session's state held 16 public facts (2026-11-06); that premise was fixed, and D-500 later replaced the writer's raw history/belief tables with prose MEMORY and natural BELIEFS (see §9).

## 1. What the legacy system does

The legacy prompt is built from **22 ordered slots** with zones and trim priorities, so context is a managed budget. Four mechanisms carry continuity:

**1.1 Three-layer interaction history (FR-015, `InteractionHistorySlot`).**
- Layer 1: the last `HistoryFullDetailTurnBand` turns rendered in full.
- Layer 2: the next `HistoryNarrativeOnlyTurnBand` turns as one- or two-line summaries.
- Layer 3: older turns omitted — *"delegated to SessionMemory"*.
- Grouped by turn. A narrative variant sends only the current turn, because *"prior turns are already captured by each previous turn's narrative close."*

**1.2 Three-tier session memory (FR-016, `SessionMemorySlot`).**
- Tier 1 long-term: encounter summaries from before `SessionMemoryLongTermTurnThreshold` — *persistent character self-knowledge*.
- Tier 2 medium-term: recent encounter summaries.
- Tier 3 short-term: recent LLM-enhanced milestone summaries.

**1.3 Scene continuity anchor (FR-017).** Always written, low trim priority: cross-character perceptions with self-perceptions dropped, plus time-of-day grounding.

**1.4 The narrative close as the memory unit.** Every turn ends with a close. The close is what gets compressed into the encounter summary, and the summary is what tiers 1 and 2 hold. Memory is built from prose, at decreasing resolution.

**1.5 Storage.** `RolePlayV2EncounterSummaries` is ranged and rich: `StartInteractionIndex`/`EndInteractionIndex`, `CycleIndex`, `FromPhase`/`ToPhase`, `SceneLocation`, `TemplateSummary`, `LlmSummary`, `CharacterStatsSnapshotJson`, `EnrichmentPrompt`. Thresholds are session columns that fail fast when missing.

## 2. What the Drama engine has

Eight prompt sections: SYSTEM, SELF, LOCATION AND PRESENT AGENTS, PERCEIVED HISTORY, RELEVANT BELIEFS, CONTRACT, STYLE, OUTPUT FORMAT.

- History is `HistoryWindow(Steps: 12, Hours: 6)` — two numbers, no layers, no compression.
- Memory does not exist as a concept.
- `DramaNarrativeClose` produces a reader paragraph per step and **it is discarded**: nothing reads it back.
- The view (`ActorView`) is the only perception-scoped material, and its history is fed facts, not prose.

So the engine has the legacy's memory *unit* (the close) and none of the legacy's memory *system*.

## 3. The constraint that shapes the whole design

`ARCHITECTURE-V2` hard rule 7: *"Character prompts are built only from that character's `ActorView`. Never pass the reader transcript, the narrative close, or another agent's private or unnoticed covert text into a character prompt."*

This looks like it forbids the legacy model. **It does not.** The rule forbids the **reader** transcript — the omniscient text the player sees, which knows every character's interior. It does not forbid **the character's own** material: their own renders, what they publicly perceived, their own private interior, and the covert actions they witnessed.

That distinction is the key to the port. **A per-character memory is legal under rule 7; a shared reader memory is not.**

**Correction (verified 2026-11-06):** the legacy did NOT share one memory across characters. `RolePlayV2EncounterSummaries` is keyed by `CharacterId` and the development database holds summaries for three distinct characters, so each character accumulated their own self-knowledge. My earlier reading — that the legacy slots ran on a shared transcript — was wrong. The legacy and the Drama engine's `ActorView` are therefore built on the *same* premise: a character's context is what that character perceived.

That makes the port more direct than a translation, not less. The work is not to change the premise but to restore the mechanisms the new engine dropped while keeping the one it got right: perception-scoped context, per character.

## 4. The mapping

| legacy mechanism | Drama equivalent | where it lives |
| --- | --- | --- |
| Interaction history, 3 layers | The character's own recent renders, tiered by recency | New `MEMORY` prompt section fed from a per-character record |
| Session memory, 3 tiers | Per-character encounter summaries, tiered | New `DramaMemories` store, written at commit |
| Scene continuity anchor | `LOCATION AND PRESENT AGENTS` (exists) plus the last beat's position | Existing section, one added line |
| Narrative close as memory unit | The character's own close — the part of the beat **they** witnessed | Derived per character from the renders, not the reader close |
| Thresholds (`HistoryFullDetailTurnBand`, `ContextWindowTurns`, `SessionMemoryLongTermTurnThreshold`) | Session settings, required, no defaults | Session creation, beside the intensity floor |
| Encounter summary (ranged, rich) | A summary over a step range, per character | `DramaMemories` |

## 5. What has to be built

**5.1 Fix the empty history first (bug, not design).** The state holds public facts, `Perceives` should admit them for an agent at the scene location, and the section is empty. Three candidate breakpoints — the scene location the step resolves, the agent's location in state, the window anchor — and a test that replays a session, builds the views and prints the history identifies which in a minute. **Nothing else in this document matters until this works**, because a memory tier on top of an empty history is still an empty prompt.

**5.2 A per-character memory record.** At commit, for each rendering position, append the beat as that character experienced it: their own public text, their own private text, and the public facts they perceived. That is the raw memory, one row per character per step, in the journal.

**5.3 Tiering.** Old raw memories roll up: beyond `HistoryFullDetailSteps` keep the render text; beyond `HistorySummarySteps` keep a one- or two-line summary; beyond `MemoryLongTermSteps` keep an encounter summary. Roll-up is a step-time operation on committed memory, deterministic where possible and LLM-assisted where a summary is genuinely needed (the legacy's `LlmSummary` did exactly this, and journaled the prompt).

**5.4 A `MEMORY` prompt section.** Placed between `PERCEIVED HISTORY` and `RELEVANT BELIEFS`, carrying: the last beat in full (the flow the prose currently lacks), a handful of summarised beats, and the current encounter summary. Bounded by the existing section budgets.

**5.5 The scene continuity anchor.** The `LOCATION AND PRESENT AGENTS` section already names the room and who is in it. Add what the last beat left behind — who is where, what is unresolved — so a beat opens where the previous one closed.

**5.6 The reader's memory, separately.** The narrative close is the player's memory and belongs in the projection, not in a character prompt. It should be kept and shown in the reader transcript, and never fed to a character.

## 6. Why this fixes the symptoms

- **"Every prose is independent"** — the last beat's text is in the next prompt, so the room, the sentence in progress and the unresolved line carry over.
- **"No one responds to anyone"** — the character's own perceived material includes what the others did in front of them.
- **"The same lamp over and over"** — repetition is what a model produces when it has no memory of having used it. Memory removes the cause rather than patching the symptom.
- **"The engine is useless"** — the contract, verifier, journal and projection are sound. What is missing is continuity, and continuity is a memory system, not a tuning parameter.

## 7. The decision (made: A)

**What is the memory unit — the character's own experience, or the beat as the reader saw it?**

- **(A) Per-character, rule-7-clean.** Each character remembers what they perceived. Cheapest to justify, keeps the invariant, and means a character can be wrong about what happened in a way that is *in the story* rather than a bug. Cost: no shared narration, so two characters may remember the same beat differently — which is arguably the point.
- **(B) Shared beat summary, rule 7 amended.** Everyone gets the same compressed beat. Simpler, closer to the legacy, and produces tighter scenes. Cost: the spec's perception rule is weakened, and characters would know things they did not witness.

**Decision (operator, 2026-11-06): (A).** Per-character memory. This also matches the legacy, whose summaries are keyed by character, so the choice is to keep the model both systems already use rather than to weaken it.

## 8. Order of work

1. Fix the empty `PERCEIVED HISTORY` (bug) and prove it with a test.
2. Add the last-beat text to the render prompt (smallest change that produces flow).
3. Add the per-character memory record at commit.
4. Add tiering and roll-up with the configurable thresholds.
5. Add the `MEMORY` section and the continuity anchor.
6. Keep the reader close in the projection as the player's memory.
7. A playability test asserting that a character's prompt contains something they perceived in the previous step.

## 9. Implemented (D-500 + D-501, 2026-12-19)

**Status:** implemented in source and tests; the operator app session on a rebuilt + reseeded build is the acceptance (D-500). Decision A stands.

- The historical premise in the header ("`PERCEIVED HISTORY` is empty") was fixed before this pass: the view's raw perceived facts are rendered in the **verifier view reference**, not in the writer prompt. D-500 replaces the writer's raw `PERCEIVED HISTORY` / `RELEVANT BELIEFS` state-table dump with two writer-facing sections: `MEMORY` and `BELIEFS`.
- **One canonical view, two projections.** `ActorMemoryBuilder` builds a pure `ActorMemory` (newest-first entries) from the committed `StepProse` rows and their plans. The writer projection renders that memory as prose (the last configured `fullRecentBeats` in full; older beats as deterministic sentence-boundary excerpts within `excerptMaxChars`) plus natural-language beliefs (`BeliefWriter`). The verifier projection (`DramaPromptBuilder.ViewSummary(RenderPromptRequest)`, carried on `PositionPrompt.ViewReference`) renders the complete structured permitted view: setting/time, self frame, location/present/believed presence, every raw perceived fact segment with step/channel metadata, and every raw belief (proposition key/value/confidence/level/about/pretence/source). It is never scraped from writer sections.
- **Rule 7 stays intact.** Memory carries only the actor's own public/private/covert plus the shared scene when the actor had a non-watcher rendering position; the reader summary and other actors' private/unnoticed covert are never copied. A concealed watcher's memory is its own watch covert/private, not the pair's close-up scene. In this first slice, a non-rendered actor gets no prior-scene memory entry (perception is not inferred from current presence); natural beliefs and `LOCATION` carry those steps.
- **No new persistence or state hash.** Memory is derived at prompt time; it is not written to `StateCommitter`, `DramaState`, replay, or a new journal table.
- **D-501 settings.** `TimeframeProfile.historyWindow.memory = { fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars }` is required and authored for both first-party timeframes (party/campground: `1/4/2/400`). Missing `historyWindow.memory` or one of its fields fails `DRAMA-CFG-002` naming `TimeframeProfile`, the entry id and the field; invalid values fail catalog validation. The editor exposes the fields with writer-effect help. Writer memory is bounded by `EngineSettings.sectionBudgets.history`; old excerpts may be omitted with an honest marker, while over-budget full recent memory fails `DRAMA-BUD-001` naming the memory section. Beliefs are bounded by `sectionBudgets.beliefs`.
- **Belief wording.** No authored `Belief.Level` language exists in the catalog, so the writer uses the neutral "You believe that ..." / "You no longer believe that ..." wording approved with the handoff; it never prints confidence, level, pretence, source ids or proposition syntax. Presence rows (`seen`/`present`) are suppressed in writer BELIEFS because `LOCATION` owns believed presence through `BelievedPresence` (which now also omits the confidence percentage from the writer surface).
