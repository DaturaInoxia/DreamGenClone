# ISSUES — the drift ledger

Every issue in this epic resolves to exactly one of two things. Nothing gets worked on until it has a classification and
a citation. This is the working protocol (`.github/instructions/drama-engine.instructions.md`, P2); the point is that a
reader can see, for any change, whether the design moved or the code moved.

- **DESIGN GAP** - the spec is silent, ambiguous or contradictory. Only the operator can authorise the spec change
  (ARCHITECTURE-V2 section 25). Do not build around it.
- **IMPLEMENTATION GAP** - the spec says it, the code does not do it (missing, stubbed, or wrong). The fix is code.
- **IMPLEMENTATION BUG** - the code does something the spec forbids, or contradicts itself.

## The rule that keeps this honest

**If code and spec disagree, the code is wrong until an operator decision says otherwise.** Editing the design to match
what was built is what produced the drift this ledger exists to stop.

## Open issues

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-12 | `DRAMA-CFG-002 fact arg value 'Dean' must be a string or decimal` | **IMPLEMENTATION BUG (two parts)** - (a) a fact read back through the journal has its args deserialised as `JsonElement` nodes, not CLR strings/decimals, and `DramaPromptBuilder.FormatArg` accepted only `string` and `decimal`, so the prompt threw on a value that *was* a string. (b) The same mismatch silently broke fact matching: `exists(fact('desire-spoken', {a: wife}))` compares a JSON node against a bound string and answered false, so an arc milestone on a replayed fact never fired | DATA-MODEL 6.3; ARCHITECTURE-V2 §14 | **RESOLVED** - `FormatArg` accepts `JsonElement` string/number, and `StateCommitter` normalises replayed fact args to CLR values on absorb (the serialised form is unchanged, so the canonical hash is unaffected). 796 drama + 44 architecture tests passing |
| I-11 | Turn 2 fails: `DRAMA-CEL-003 agent 'Ken' does not exist` | **IMPLEMENTATION BUG** - a fact argument typed `Agent` was validated only as "a non-empty string", so a display name from the model ("Ken") went straight through. Commit stage 2a then applies the FactType's own effects (`add(agent(a).sex.libido, 1)`), and `agent(a)` with a name throws mid-commit, stopping the session | DATA-MODEL 3.2 (`FactArgType.Agent`); ARCHITECTURE-V2 §14; §7 stage 10 | **RESOLVED** - `ExtractionOutputParser.ReadArgs` resolves an Agent-typed value to the agent id, matching first by id then by display name; a value matching neither is left as written, because a fact may name a character who is not rendering this beat. Evidence: `ExtractionAgentArgumentTests` (name resolves, id kept), 796 drama + 44 architecture tests passing |
| I-10 | Step 1 of a new session fails: `DRAMA-EXT-001 ... proseLoadBearing: the prose originated the load-bearing Disclosure fact 'asked'/'desire-spoken' that the plan did not decide` | **IMPLEMENTATION GAP (now resolved by operator decision)** - the prose writes what a character says, extraction reads it as a load-bearing fact the plan never named, and the reconciler threw the step away. With `Disclosure -> RejectStep` (ARCHITECTURE-V2 §13's *recommendation*), (a) the very first honest line of dialogue killed the session and (b) every beat without a declared outcome could never pass | §13 vs the operator's requirement (2026-11-06): "the story should flow... it should NOT throw exceptions and just stop the session" | **RESOLVED** - `VerifierPolicy.perClass` now rejects only the hard limits (`Boundary`, `Format`, `Leak`); `Crossing`, `Disclosure`, `Perception`, `Commitment`, `Presence` accept **with a journaled deviation**. Evidence: `BeatChangesTheWorldTests.FirstStep_ProseOriginatedDisclosure_CommitsInsteadOfStoppingTheSession` (first step, `wife.socialize`, no outcomes, prose-originated Disclosure -> step commits, fact kept) and the seeded catalog's `perClass` |
| I-01 | Five turns pass and nothing in the world changes | **IMPLEMENTATION GAP** - the check/outcome/effect mechanism exists (§11.4: `StateCommitter` stage 1 applies the storylet's effects and each committed outcome's effects) but the character and agenda storylets declared no outcomes, so no fact or dimension ever moved. I-10 also means the prose's own facts were being discarded | ARCHITECTURE-V2 §11.4, §11.14 | **RESOLVED** - every agenda beat declares one check with two branches: `lands` writes the fact its agenda tag implies, `falls-flat` commits the refusal's consequence (§11.6). The taxonomy is one table keyed by agenda tag rather than authored beat by beat. Evidence: `om.brag` writes `desire-spoken`; `BeatChangesTheWorldTests` proves the committed fact and the `arc.affair` instance it starts |
| I-13 | One beat rendered as two contradictory scenes; the initiator often absent from its own prose | **IMPLEMENTATION GAP** - each rendering position built its prompt from the state alone, so nothing tied them to the same moment. One step had Ken dealing cards in the guest room and Dean dealing in the game-room | ARCHITECTURE-V2 §12.3 | **RESOLVED** - `RepairLoop` passes the accepted text of earlier positions into later ones as a `SCENE SO FAR` section requiring the same room, minute and conversation |
| I-14 | Every character wrote in the same register; `Guest 2` appeared as a name in prose | **IMPLEMENTATION GAP** - `CharacterDefinition.voice` was declared, described in the editor as "the renderer reads it with the selected presets", and never consumed; and the setup named the background cast `Guest 1..3` | DATA-MODEL 3.2; §12.3 | **RESOLVED** - the voice travels from the catalog's `Voices` map into `ActorFrame.Voice` and renders first in the self section (test: `Build_CarriesTheCharactersAuthoredVoiceIntoItsSelfFrame`); the cast is Graham, Priya, Marcus and Dana |
| I-15 | The reader close re-narrated the beat and was overwritten | **IMPLEMENTATION GAP** - the close template asked the model to "synthesize the moment the positions just played", which invites a replay | ARCHITECTURE-V2 §7 stage 8 | **RESOLVED** - the close must not re-narrate; it says what the moment costs, changes or forecloses, in three sentences at most |
| I-02 | A session cannot end: `DRAMA-CFG-002 no arc instance rests in a basin` | **DESIGN GAP (ambiguous)** - §11.12 says "the timeline end, or every active arc instance resting in a basin, schedules a closing storylet chosen by the basins". It does not say whether the timeline end alone suffices when no arc exists. `CompletionCheck` currently throws. Since I-01 a session that plays an agenda beat now does start an arc, so this is reachable only when no milestone fact is ever written | ARCHITECTURE-V2 §11.12, A-17, A-42 | open - operator decision needed |
| I-03 | Themes are not in the new engine (17 legacy themes, 336 guidance notes, 85 phase-guidance rows) | **IMPLEMENTATION GAP** - A-39 defines the conversion (theme -> tendency bundle: tag weights + arc recognizers); the pack carries only 3 tendency bundles and none of the guidance | ARCHITECTURE-V2 A-39, §11.5 | open |
| I-04 | No scenario opening and no main-character introduction | **DESIGN GAP** - the Drama prompt has sections for System/Self/Location/History/Beliefs/Contract/Style/Format and no scenario-guidance section. The legacy system had `OpeningGuidanceText` + `ScenarioGuidanceSlot`. The new design never replaced it | ARCHITECTURE-V2 §12.3; legacy `ScenarioGuidanceSlot` | open - operator decision needed |
| I-05 | Scenario locations carry slugs where legacy GUIDs belong, so no Asset/Production Studio link | **IMPLEMENTATION BUG** - `ScenarioSetupConverter` passes `legacyLocationId: "game-room"` instead of the legacy GUID | DATA-MODEL location payload; CONTENT-MIGRATION-PLAN | open |
| I-06 | A scenario with no Drama setup cannot be played (Campground) | **IMPLEMENTATION GAP** - `ScenarioSetupConverter` hard-codes The Party's cast and seven locations; nothing derives a setup from an existing scenario | CONTENT-MIGRATION-PLAN fate map; I-15 (content ships with the code) | open |
| I-07 | Beat dwell was hard-coded per turn; a sixteen-hour night died in six beats | **RESOLVED** - tempo carried minutes and `WorldAdvancer` drew from it. Now tempo is mode + word target, the storylet declares its duration and gap, and the envelope keys to the span fraction | TIME-TEMPO-GRANULARITY.md | fixed |
| I-08 | Elision gaps are computed but unwired | **BLOCKED BY I-01/I-02** - reaching the timeline end without an arc triggers I-02. Unwired rather than left as dead code (P8) | TIME-TEMPO-GRANULARITY.md §4 | blocked |

## Closed

| id | symptom | classification | resolution |
| --- | --- | --- | --- |
| I-09 | Test coverage was green while the operator path was broken | **PROCESS** - scripted clients supplied facts directly, so the real effect path was never exercised | P5 added; a first real-path test is required with I-01 |

## How to use this

1. A symptom arrives. Find it here or add it.
2. Classify it with a citation. If you cannot cite the behaviour, the spec has not been read yet - read it.
3. DESIGN GAP: stop and ask the operator. IMPLEMENTATION: fix the code, never the spec.
4. Close an issue only with evidence in the row - a test name, a query result, a journal row, a page state.
