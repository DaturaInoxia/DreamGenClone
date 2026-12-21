# AREA 5 - Views and prompt sections (conformance review)

**Scope.** `ARCHITECTURE-V2.md` section 12.2 (views and the reader transcript, lines 526-533), section 12.3 (prompt sections and output format, lines 535-544), with section 12.1/12.1a as the binding context for who writes which channel, section 16 (the view renders time, line 593), section 13 (word band / verifier), and section 19 (roles and the budget comparison, lines 650-674) where it constrains the calls made.

**Question this pass answers.** What is the writer actually told? Does the prompt exist as the specified set of sections, with the specified contents, budgets, scene inputs, resolved outcome, clock/setting, output contract, and view contents - and does any position prompt carry material that is private to someone else?

**Method.** One verdict per normative statement. Every finding below carries a spec citation (section and line) and a code or journal citation. Real prompt text is preferred over builder reading wherever a journal row exists. The two reviewed sessions were read only through `DreamGenClone.DbQuery sql` against `DreamGenClone.Web/data/dreamgenclone.dev.db`; `DramaLlmCalls.RequestJson` was decoded from JSON and `Purpose='render'` rows were split into scene vs position by their system text (`You write one moment of a live drama...` vs `You render exactly one character's present moment...`). No source, test, content or database file was modified.

**Evidence base (real prompts quoted below).**

| Session | Step | Artifact | Call id |
|---|---|---|---|
| `4b0f8da4-51d2-4cd6-bd8c-8a6944590221` | 1 | prologue scene / position (Becky) | `ed998e8eeac341348c52c7730c0a769d` / `1358ceeb8fc34fe3946f6b012eba0335` |
| `4b0f8da4-...` | 2 | scene | `ef6941f6fd514bc8ac3f1c1565bbb5d0` |
| `4b0f8da4-...` | 2 | position Becky / Ken | `3e4fdf6ee4ee4685b1eabf7f768afd9c` / `4ec2054de452489bbc6c23c628e8ba4f` |
| `4b0f8da4-...` | 2 | close | `4a5384fe523541c3997c19cf4acb909a` |
| `4b0f8da4-...` | 3 | scene / position | `cb80810c905044189933a39458b74a17` / `f586ca2d3bba4e3f81ad30c0e35bd442` |
| `4b0f8da4-...` | 9 | scene (dawn) | `d725d70827fb4f34a4b76c11a2c82d0f` |
| `0e20bdc6-70a8-424e-b918-5eeaabca1a8b` | 2 | scene (falls-flat check) | `4426332eb929450b8729e0671392eeb4` |
| `0e20bdc6-...` | 18 attempt 1 | `DRAMA-BUD-001` system 8201/8000 | no call (failed at prompt build) |

## Verdict summary

- **S1: 5** - A5-01, A5-02, A5-03, A5-07, A5-08.
- **S2: 13** - A5-04, A5-05, A5-06, A5-09, A5-10, A5-11, A5-14, A5-15, A5-16, A5-23, A5-24, A5-25, A5-27.
- **S3: 8** - A5-12, A5-13, A5-17, A5-18, A5-19, A5-21, A5-22, A5-26.
- **Total: 26 findings** (one verdict per normative statement/failure class; several statements are CONFORMANT and are listed separately at the end).

The single most important result: the prompt does not give the writer a usable resolved check outcome. It gives the storylet template's success action **and** the resolved failure branch's clause in the same `Must include` line, and the scene prose in both reviewed sessions plays the action as succeeding while the plan recorded `falls-flat` (A5-03). The second most important result is that the `Perceived history` section is built from `FactType.extractionHint` - instructions for the extractor and schema notes - and a private `advance-refused` fact is shown to both named characters (A5-06, A5-07). The time/opening defect the operator already observed is reproduced and explained in A5-01, A5-02 and A5-08.

## Findings

| id | verdict | sev | spec | statement | evidence (code / journal) | player-visible consequence |
|---|---|---|---|---|---|---|
| A5-01 | IMPLEMENTATION GAP | S1 | 12.2:532; 16:593; 12.3:537 | Views render time, "day N of M", and the clock; a view history's gaps render as clock markers. No render prompt carries the current story time or phase. | `ActorView` has no clock (`ViewBuilder.cs:61-72`); `HistoryBody` prints the raw offset only (`DramaPromptBuilder.cs:602-603`); `ScenePromptRequest`/`ClosePromptRequest` have no clock (`DramaScenePromptBuilder.cs:15-26`, `DramaPromptBuilder.cs:183-194`). Step 2 scene prompt (call `ef6941...`) has no clock; step 2 position history says `-- clock 11 (step 1) --`. At clock 22 (19:22) the scene says "the hour turns"; at clock 33 (19:33) the party is over; at clock 140 (21:20) Becky wakes to dawn. | The reader is given a party that begins at 19:00, thins at 19:22 and is over at 19:33, then a dawn at 21:20; the prose contradicts the engine's clock and the authored opening. |
| A5-02 | DESIGN GAP + IMPLEMENTATION GAP | S1 | 12.2:532; 12.3:540; 16:589-593 | The setting/state of the world (the party has not started, guests are still arriving, the room) is carried beyond the prologue; the history window is the last N steps and M hours, smaller wins. The authored opening is only a prologue must-include; the scene's memory is one previous step. | `Prologue.cs:400-410` puts `OpeningText` into the prologue storylet's `mustInclude` only; `DramaStepOrchestrator.BuildSceneMemory` returns only the most recent committed step (`DramaStepOrchestrator.cs:1177-1200`); `SceneMemory` has no clock. `LIKE '%the party has not started%'` matches only step 1 prompts. Step 2 scene memory is step 1's scene+close; step 3 memory is step 2's scene+close only. | After the prologue the writer has no standing statement that the party has just begun; the next beat writes it as ending, and each later scene continues the error. |
| A5-03 | IMPLEMENTATION BUG (with a DESIGN GAP on composition) | S1 | 11.4:463; 9:369-370; 12.3:540 | The scene render sees the director's decision: the resolved check outcome is committed before rendering and is what the scene expresses. The scene prompt must state the resolved outcome in a usable form. | `ContractBuilder.Build` starts from the storylet template's `MustInclude` and **appends** the resolved branch's clauses (`ContractBuilder.cs:64-84`); `BuildScenePrompt` passes `plan.Positions[0].Contract` (`DramaStepOrchestrator.cs:1082`). 4b0f step 2 (`falls-flat`): `Must include: Get him alone for a few minutes and remember why she married him. \| the attempt lands on nobody`; the scene writes "There... That's why" and the attempt lands. 0e20 step 2 (`falls-flat`): `Must include: Ask how she is doing and mean it. \| the attempt lands on nobody`; the scene writes "How are you doing?" and "I'm actually good. I'm glad we came." | The reader reads the attempt landing; the state records `advance-refused` and adds tension/confidence, so later beats react to a refusal the reader never saw. This is a state contradiction, not a taste issue. |
| A5-07 | IMPLEMENTATION BUG | S1 | 12.1:507; 12.2:528; I-05:171 | Private is author-only; a view contains its own material and others' *perceived* public/covert material, never another agent's private text. | `ViewBuilder.Perceives` maps `Private`/`Backstory` to `ArgsNameAgent` (`ViewBuilder.cs:419-421`), so a private fact naming both agents is in both views. Step 3 position prompts (both `f586...` and `16b2...`) contain `Becky and Ken: A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt... [private] (step 2 @ 22)`. The fact is the private `advance-refused` {a: wife, b: husband, beat: agenda:couple-time}. | Ken's prompt contains Becky's private failed advance, labelled `[private]`, so the scene or his private monologue can show him knowing what he was never told. The drama's information asymmetry collapses. |
| A5-08 | IMPLEMENTATION GAP | S1 | 12.3:538 | Style is voice + rung heat; pace belongs to the Contract. | `DramaScenePromptBuilder.FormatStyle` includes `style.Directives` (`DramaScenePromptBuilder.cs:535`) and `DramaPromptBuilder.StyleBody` includes them too (`DramaPromptBuilder.cs:786`); `style.sultry` authors "Advance the scene forward. Move between locations, advance time when appropriate, escalate the dynamic - drive the story toward its next beat." The same prompt's CONTRACT says `Pace: steady; do not jump forward in time inside this moment.` (step 2 scene, `ef6941...`). | The writer is told to advance time and not to advance time in one prompt. It follows the Style; the party ends in 33 minutes. |
| A5-24 | DESIGN GAP | S2 (latent S1 for secrets) | 12.3:540; 12.1a:517-521 | The scene render does not see any position's Private or Covert material. | `BuildSceneMemory` returns `new SceneMemory(prose.Scene, prose.Close)` (`DramaStepOrchestrator.cs:1192-1195`); `BuildSceneMemoryBody` prints `"Then it closed: " + close` (`DramaScenePromptBuilder.cs:258-259`). The close is an omniscient synthesis of every position's public, covert and private text (`DramaPromptBuilder.BuildClose`, lines 211-280). Step 3's scene prompt contains step 2's close, e.g. "she thought: not here, not with the whole house listening". | A private thought or covert act can pass through the close into the shared scene and be staged publicly, with no perception event; a secret can become common knowledge. |
| A5-04 | IMPLEMENTATION GAP (latent S1) | S2 | 12.3:540; 9:379 | The scene render sees the BeatContract - the beat's decision - not one position's contract. | `BuildScenePrompt` uses `plan.Positions[0].Contract` (`DramaStepOrchestrator.cs:1082`); the same choice is used for scene verification (`DeterministicVerifier.cs:161`). All shipped storylets happen to put every check on the role with `order: 0` (catalog scan of all Storylet versions: 0 checks on a non-first role), so the two sessions do not trigger it; the catalog validator only checks the role exists (`CatalogValidator.cs:630`). | A future storylet with a check on a non-first role would render its outcome only in that position's contract; the scene would never see it and would be verified against the wrong clauses. |
| A5-05 | IMPLEMENTATION GAP | S2 | 12.3:540 | The scene render sees the authored voice of each character it writes. | `DramaScenePromptBuilder` looks up `request.Voices` by `person.AgentId` (`DramaScenePromptBuilder.cs:205`); `catalog.Voices` is keyed by `characterDefinitionId` (`DramaStepCatalog.cs:537-546`; `RequireVoice` uses that key at 84-103). Step 1 prologue PRESENT includes `Voice: Warm, careful, and more tired than she lets on.` (via `AppendPrologue`); step 2-12 PRESENT is only `- Becky (wife)` / `- Ken (husband)` (31 characters). | The shared scene is written without the characters' authored voices; only the private position renders have them. The public party scene is generic, while the private monologues are in voice. |
| A5-06 | IMPLEMENTATION BUG | S2 | 12.2:528; 12.3:538 | Perceived history is what the character has seen and heard; facts it was told are carried as beliefs. | `ViewBuilder` stores `factHints[id] = entry.Payload.ExtractionHint` (`ViewBuilder.cs:171`); `FormatFact` prints that hint (`DramaPromptBuilder.cs:677`). Step 2 history: `USE ONLY IN A PROLOGUE BEAT: report one fact for each declared prologue aspect the prose actually established...` (a non-prologue beat), repeated for arrival/situation/relationship/wants. Step 3 history: `A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt...`. Step 2 history: `Becky: Legacy semantic event 'husband-neglect-felt'. [backstory] (step 0 @ 0)`. | The memory section contains extraction instructions and schema notes, not memories; the writer cannot tell what happened. The prologue-aspect facts are the one place the authored opening could survive, and they are rendered as the extractor's instruction instead. |
| A5-09 | IMPLEMENTATION GAP | S2 | 12.3:537-543; 12.1a:521 | The prompt has the specified sections, each within its budget, with the output format last; the scene text is part of the view. | `RepairLoop` appends `DramaPromptBuilder.SceneSoFarSection` to the finished user message (`RepairLoop.cs:328-334`; `DramaPromptBuilder.cs:712-715`). The step 2 position prompt's last block is `SCENE SO FAR... Continue this exact scene...` after `## OUTPUT FORMAT`. Measured: the OUTPUT FORMAT bucket is 4070 chars at step 2 and 3927 at step 12 against the format budget 1500; the scene-so-far block is ~3.2k unbudgeted chars. `ViewSummary` excludes it (`DramaPromptBuilder.cs:149-176`). | The format contract is no longer the last thing the model reads; a long scene can push a prompt past its configured budget without the fail-fast; the verifier's "no knowledge outside the view" reference does not contain the scene the position is answering. |
| A5-10 | IMPLEMENTATION GAP (latent S1) | S2 | 12.3:541; A-35:123 | The render channel format is architect-owned configuration stored with the renderer template; the parser reads the same configuration. | `DramaScenePromptBuilder` hardcodes `<public>...</public>` in the scene's OUTPUT FORMAT (`DramaScenePromptBuilder.cs:236`), ignoring `request.Settings.ChannelFormat`; the position builder uses `format.PublicTag` (`DramaPromptBuilder.cs:815-837`). The scene test only asserts the default `<public>` (`DramaScenePromptBuilderTests.cs:32`; fixture 219). | With `channelFormat.publicTag` set to any non-default value (e.g. `[public]`, as the test fixture uses), every scene response is an unknown tag and the scene fails to parse; see A5-11 for what happens then. A supported configuration action breaks the one public writer. |
| A5-11 | IMPLEMENTATION GAP (latent S1) | S2 | 12.3:543; 12.1a:511-521 | A format violation triggers repair, then step failure. | `RenderSceneAsync` returns the empty string on any parse failure, by design (`RepairLoop.cs:410-443`: "returns the empty string rather than failing the step"); `RepairAsyncCandidates` explicitly skips `SceneAgentId` (`RepairLoop.cs:623-628`). No scene in either session is empty (`json_extract(... '$.scene')` lengths 1548-5159), so the path is latent. | After a scene parse failure the step commits with no public scene; the reader gets only the close and the positions' private material. The one writer of Public is the one render that is neither repaired nor failed. |
| A5-14 | IMPLEMENTATION GAP | S2 | 12.3:544 | Operator-controlled agents supply their position as text, default public; the UI can mark private or covert. | `DramaStepRequest.OperatorPositions` is `IReadOnlyDictionary<string,string>` (`DramaStepOutcome.cs:15`); `RenderRecord.OperatorText` writes the text as `Public` with empty covert/private (`RenderRecord.cs:49-61`); `RepairLoop` only has `RepairPosition.Operator(position, text)` (`RepairLoop.cs:317`). No private/covert marker exists anywhere in the operator path. | An operator playing a character can only speak publicly; they cannot take a hidden action or hold a private thought, so the operator's character is transparent to the table. |
| A5-15 | DESIGN GAP | S2 | 12.2:528; 12.3:537 | Self frame carries needs, intentions, limits, voice. | `SelfBody` renders `Intentions` as storylet id + agenda tag + strength (`DramaPromptBuilder.cs:482-502`). Step 2 Becky SELF: `Intentions: ladder.1a (agenda:intimacy, strength 55.36) \| ladder.1b ...` (40+ entries, ~2.5k chars of the 4377-char section). | The writer's "what you want" is a list of database keys at identical strength; the private monologue is driven by the numeric state, not by a readable intention. The Self budget is dominated by ids. |
| A5-16 | IMPLEMENTATION GAP | S2 | 12.3:537-540 | System is role, voice, format rules; a position writes private/covert only. | `SystemBody` appends the prologue block and `OpeningGuidanceText` for every position when `IsPrologue` (`DramaPromptBuilder.cs:425-442`). Step 1 Becky position system contains "This is the prologue. Introduce these people and this place..." and the authored direction "On-screen intimacy is allowed in the opening..." while the same system says `<private> is interiority only. Never write the scene...`. | The prologue position prompt carries scene-construction instructions it must not follow; the writer must ignore half its system message, and the private monologue can become a retelling of the establishing scene. |
| A5-23 | IMPLEMENTATION GAP | S2 | 12.2:528 | A view contains the agent's own renders (all channels) and others' perceived public segments. | `ActorView.PerceivedHistory` is only `ViewFactSegment`/`ViewClockMarker` (`ViewBuilder.cs:43-54`, `199-215`); the position prompt renders those as fact lines (`DramaPromptBuilder.cs:582-636`); no render text is in the view. Step 3 Becky history contains the `advance-refused` fact, not her step 2 private prose or the scene's public segment; the only prose is the current scene appended by A5-09. | The character's inner continuity is lost: it cannot build on what it thought, felt or said last beat, only on fact summaries. Every private monologue restarts from the numbers. |
| A5-25 | IMPLEMENTATION GAP (latent) | S2 | 12.3:539; A-18:106 | Prompt-section overflow fails fast, naming the section; no silent truncation. | `HistoryBody` keeps the newest lines that fit and prepends `-- N earlier entries are not shown; you remember them --` instead of failing (`DramaPromptBuilder.cs:611-633`); the scene memory keeps the tail and `[earlier prose truncated]` (`DramaScenePromptBuilder.cs:249-305`). No history in the two sessions exceeds the 12000 budget (max 4609), so it is latent. | When a long session overflows, the writer silently loses memories, and the operator gets no diagnostic naming the section to raise. The engine degrades memory instead of failing fast as A-18 requires. |
| A5-27 | IMPLEMENTATION GAP | S2 | 12.3:538; 13:548 | The Contract's word target is the render's contract; the verifier checks the word band and must-include. | The position System says "Meet the contract's word target with the private and covert material. Its minimum is a floor... a render under it is rejected" (`DramaPromptBuilder.cs:93`); when a scene exists, the deterministic verifier applies the word band only to the scene and skips the position word band (`DeterministicVerifier.cs:198-209`). Step 2's verification record has only a Tempo violation for the scene; neither position's private length is checked. | A position can write a short private monologue and never be rejected; the prompt's stated floor is not the enforced contract, and the reader receives thinner interiority than promised. |
| A5-12 | IMPLEMENTATION GAP | S3 | 12.3:537; 19.2:672 | The System section is a section; its budget is counted once. | The scene prompt's `Text` includes all sections including System (`DramaScenePromptBuilder.cs:240-241`), and `RenderSceneAsync` sends the System body as the system message and `Text` as the user message (`RepairLoop.cs:423-431`). Step 2 scene: system 2654 chars and user 9449 chars starting with `## SCENE` plus the same 2654 chars. The position builder deliberately skips System in `Join` (`DramaPromptBuilder.cs:371-375`) to avoid exactly this. | The scene call sends its role/voice/format rules twice (~700 duplicated tokens per scene call; 12 scene calls in 4b0f, 30 in 0e20); the System content is counted once against `sectionBudgets.system` but sent twice. |
| A5-13 | IMPLEMENTATION GAP (latent) | S3 | 12.3:539; A-18:106 | Each section has a configured budget; overflow fails fast naming the section. | `DramaScenePromptBuilder.Build` checks only `system` (157-164) and the memory body against `history` (170-177); `Location`, `PRESENT`, `Contract`, `Style`, `Format` are added with budget values but never length-checked (`DramaScenePromptBuilder.cs:186-238`). In the two sessions all are under budget (step 1: PRESENT 2867/6000, CONTRACT 2710/7000; step 2: 31/6000, 454/7000). | A verbose prologue cast/preset dump or a long contract can exceed a configured budget without the fail-fast the spec requires. |
| A5-17 | IMPLEMENTATION GAP | S3 | 12.2:531; 19.1:657 | The close is one reader paragraph synthesized from every position's channels. | `BuildClose` prints the whole scene once under `## SCENE`, then prints each position's `PUBLIC` (which for an engine position is the shared scene) again under `## MOMENT` (`DramaPromptBuilder.cs:240-276`; `RepairLoop.PositionRecord` sets the scene as the public, lines 699-700). Step 2 close contains the scene three times (under SCENE and under each of the two positions' `PUBLIC:` lines) and no check outcome. | The close call is much larger than needed and sees the same scene as if each position had written it; it is not told the check outcome (A5-03), so it can reinforce a success that the check refused. |
| A5-18 | IMPLEMENTATION GAP | S3 | 19.1:654-657; 19.2:672 | Positions + close + one verifier + one extraction (+ repairs); the budget comparison accounts for the roles that run. | The scene render uses the same `DramaRender` client and journal purpose `render` (`DramaRenderClient.cs:25-26, 47-61`); `RepairLoop.RenderSceneAsync` calls it before positions (`RepairLoop.cs:417-432`). A step with two positions journals three `DramaRender` calls with `Purpose='render'` (e.g. 4b0f step 2: `ef6941...`, `3e4fdf...`, `4ec205...`), all indistinguishable by purpose. | The §19.2 budget comparison undercounts one call per step and the scene call's cost/latency is invisible as a role; the W0 measurement cannot attribute the extra call. |
| A5-19 | IMPLEMENTATION GAP | S3 | 12.3:537 | The section is "Location and present agents"; the present agents belong to the location section. | The scene builder puts the cast under `DramaPromptSection.Self` with heading `PRESENT` (`DramaScenePromptBuilder.cs:219`), while the position builder puts present agents in `LocationBody` (`DramaPromptBuilder.cs:545-564`). The scene has no `Self` frame, so the enum is being used for a different meaning. | Section-budget semantics and any inspector/export grouped by `DramaPromptSection` mislabel the cast as Self; the cast uses the Self budget (6000) rather than the Location budget (2000). No player-visible prose defect observed. |
| A5-21 | IMPLEMENTATION GAP | S3 | 12.3:540-543; 13:548 | The scene output is `<public>` only; channel format is checked. | `RenderSceneAsync` keeps only `rendered.Record.Public` (`RepairLoop.cs:436-441`); `ChannelParser` accepts optional covert/private and only requires exactly one public (`ChannelParser.cs:136-199`); the scene verifier treats the parsed public text as a single channel (`DeterministicVerifier.cs:161-179`). No scene in the two sessions emitted covert/private. | A scene that emits private/covert segments is silently accepted and those segments are dropped; no repair and no violation. The scene can "leak" material that then vanishes rather than being rejected. |
| A5-22 | IMPLEMENTATION GAP | S3 | 12.3:540 | The scene render does not see any position's Covert material. | `ContractBuilder.Render` prints `Cover or imply` from `contract.CovertActionIds` and `You noticed` from `contract.NoticedActionIds` (`ContractBuilder.cs:148-150`); the scene prompt gets position 0's whole contract (`DramaStepOrchestrator.cs:1082`). No covert actions exist in either session, so latent. | When a beat has a covert action, the scene is told about it and about what a character noticed; it can stage the secret in the shared scene without the position's covert text. |
| A5-26 | DESIGN GAP | S3 | 12.2:531; 12.1a:521 | The transcript contains every channel plus the close. Order is not specified. | `DramaTranscriptBuilder` adds one Narrative entry (scene + `\n\n` + close) **before** the position entries (`DramaTranscriptBuilder.cs:88-125`); positions are then added, silent ones skipped. | The reader reads the omniscient close (which synthesizes private/covert) before the private monologues it summarizes, so the close can spoil them; the close is no longer a closing paragraph. Not observed as a defect in these sessions, but the order is a design choice that should be decided. |

## Detail

### A5-01 - No current story time in any render prompt (S1)

**Spec.** `ARCHITECTURE-V2.md:593`: "Views render time, 'day N of M', and weather when configured." `:532`: "The history window inside views follows B-173: last N steps AND last M simulated hours, the smaller wins; gaps render as clock markers." `:537`: the section list has no time slot.

**Code.** `ActorView` (`ViewBuilder.cs:61-72`) has `StepIndex` but no clock. `DramaPromptBuilder.HistoryBody` renders a marker as `$"-- clock {marker.ClockMinute} (step {marker.StepIndex}) --"` (`:602-603`) - a raw elapsed-minute offset, not the story clock. `ScenePromptRequest` (`DramaScenePromptBuilder.cs:15-26`) has no clock field; `BuildScenePrompt` (`DramaStepOrchestrator.cs:1056-1093`) passes none. `ClosePromptRequest` (`DramaPromptBuilder.cs:183-194`) has no clock. The reader transcript *does* format the clock: `DramaTranscriptBuilder.FormatInstant` produces `Day 1, 19:22` (`:253-254`).

**Journal.** Step 2 scene prompt (`ef6941fd...`) contains no clock at all; its contract says `Pace: steady; do not jump forward in time inside this moment.` The step 2 Becky position prompt history has only `-- clock 11 (step 1) --` and fact lines dated `(step 1 @ 11)`. The plan's clock is 11-22. The scene wrote "The party had thinned at the edges, the way parties do when the hour turns..." (clock 22 = 19:22). Step 3 (clock 22-33 = 19:22-19:33) wrote "The hour stretched and thinned. People began to gather their things... When the last of them had gone out to the porch to find their cars, the house went suddenly quiet". Step 9 (clock 120-140 = 21:00-21:20) wrote "The dark had thinned to grey at the edges of the curtain when Becky woke". Becky's step 2 private says "Downstairs the lights were warmer than they'd been an hour ago" 11 minutes into the story.

**Consequence.** The writer has no anchor for "now", so it invents elapsed time. The reader gets a party that begins at 19:00, thins at 19:22, ends at 19:33, and a dawn at 21:20. This is the time half of the operator's observed defect and it is independent of the opening-text half.

### A5-02 - The authored opening and the setting are not carried beyond the prologue (S1)

**Spec.** `:532` (B-173 window: 12 steps / 6 hours for this timeframe), `:540` (the scene render sees the location and cast), `:589-593` (the world model's single-day clock and party events).

**Code.** `PrologueBuilder.Storylet` turns `ScenarioSetup.OpeningText` into one must-include clause on the *prologue* storylet: `"Establish the situation exactly as the scenario's authored opening 'Arrival' does: ... It is still early the party has not started yet..."` (`Prologue.cs:400-410`). Nothing else carries it. `DramaStepOrchestrator.BuildSceneMemory` returns only the most recent committed step with prose (`:1177-1200`); `SceneMemory` has `Scene` and `Close` only. The `TimeframeProfile` window is `{"steps":12,"hours":6}`, but the scene memory ignores it and keeps one step. The position view's history window *does* use 12/6 (`ViewBuilder.cs:295-338`), but the prologue facts are rendered as extraction hints (A5-06).

**Journal.** `LIKE '%the party has not started%'` matches only step 1 prompts. Step 2's scene memory is step 1's scene+close; step 3's is step 2's scene+close only. The authored opening is gone by step 2 in everything except the generated prologue prose.

**Consequence.** The setting the scenario authored - a couple just arrived, guests still arriving, the party not started - is not a standing statement after step 1. By step 3 the only memory is the previous (already wrong) scene, so the error compounds. This is the setting half of the operator's observed defect.

### A5-03 - The scene contract prescribes success and the failure branch together; the resolved outcome is not stated (S1)

**Spec.** `:463` "Results are committed in the plan before rendering." `:369-370` `OutcomeBranch.ContractClauses` vs `ContractTemplate`; `:540` the scene sees the BeatContract, the director's decision.

**Code.** `ContractBuilder.Build` initialises `mustInclude` with the storylet template's clauses and then appends each resolved branch's clauses (`:64-84`). There is no replacement, no outcome field on `BeatContract` (`PlanRecords.cs:42-52`), and no "this check failed" line in `ContractBuilder.Render` (`:129-153`). `BuildScenePrompt` uses the first position's contract (`DramaStepOrchestrator.cs:1082`).

**Journal, first instance (4b0f step 2, `wife.couple-time`, check `beat` class `Disclosure`, draw 0.6485 vs propensity 0.5074 -> outcome `falls-flat`).** The scene prompt `ef6941...` contract reads:

```
Must include: Get him alone for a few minutes and remember why she married him. | the attempt lands on nobody
```

The scene prose (`ef6941...` response, `DramaSteps.RendersJson` step 2) has Becky get Ken alone, put her hands on his chest, say "There... That's why", and the two stay up together. The attempt lands. The private fact the engine commits is `advance-refused` with effects `add(agent(wife).affect.tension, 4)` and `add(agent(wife).affect.confidence, -2)`.

**Journal, second instance (0e20 step 2, `husband.check-in`, check `beat` -> `falls-flat`).** The scene prompt `442633...` contract reads:

```
Must include: Ask how she is doing and mean it. | the attempt lands on nobody
```

The scene writes "How are you doing?" ... "I'm good... I'm actually good. I'm glad we came." The attempt lands.

**Why this is not a taste issue.** The contract contains both the action that only makes sense if the attempt succeeds and the clause that says it did not land. The writer has no outcome class, outcome id, or sentence "this attempt is refused"; the only failure text is the cryptic branch clause. The close prompt also receives no outcome (`DramaPromptBuilder.BuildClose` gets only the stop condition and the prose), so the close reinforces the same success. The player reads a landing; the state records a refusal.

**Operator question.** The composition rule is underspecified. See Q2.

### A5-07 - A private fact is in the other named character's prompt (S1)

**Spec.** `:507` "Private | The author only." `:528` the view contains the agent's own material, others' perceived public, covert it participated in or noticed, facts it was told, its beliefs, its self frame. I-05 (`:171`) a character prompt is built only from that character's view.

**Code.** `ViewBuilder.Perceives` treats `Private` and `Backstory` as visible to every agent named in the fact args: `return ArgsNameAgent(fact, agent.AgentId)` (`ViewBuilder.cs:419-421`). A private fact `{a: wife, b: husband, beat: agenda:couple-time}` therefore reaches both.

**Journal.** Step 3 position prompts for Becky (`f586...`) and Ken (`16b2...`) both contain:

```
Becky and Ken: A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt (agenda:<tag> or theme:<family>:<stage>). A rebuff leaves a trace the arcs can read. - "agenda:couple-time" [private] (step 2 @ 22)
```

The line is labelled `[private]` in both prompts. It is the `advance-refused` private fact. The same pattern appears in 0e20 steps 7-30 for `[private]` history lines (query count: 1-5 position prompts per step in 0e20, 2 per step in 4b0f from step 3).

**Consequence.** Ken can act on Becky's private failure; the writer may have him respond to an unspoken rebuff. The reader sees a character who knows what he was never told, and the dramatic irony the affair depends on is gone. This is the most important *new* finding in this pass.

### A5-08 - Style tells the writer to advance time, Contract forbids it (S1)

**Spec.** `:538` "Style (voice + rung heat)"; pace is in the Contract (`:538`, `:543`).

**Code.** `DramaScenePromptBuilder.FormatStyle` appends `style.Directives` (`:535`); `DramaPromptBuilder.StyleBody` does the same for positions (`:786`). The session's style is `style.sultry`:

```
Advance the scene forward. Move between locations, advance time when appropriate, escalate the dynamic - drive the story toward its next beat.
```

The same prompt's Contract (`ContractBuilder.Render`, `:141-143`) says:

```
Pace: steady; do not jump forward in time inside this moment.
```

**Journal.** Step 2 scene prompt (`ef6941...`) contains both blocks. Its memory (step 1) ends with the couple going down to the party as it fills; the step 2 scene instead opens "the party had thinned at the edges... when the hour turns" at 19:22, and ends "warmer now, fuller". Step 3 continues from that and then ends the party at 19:33. The position prompts carry the same directive, and Becky's private says "an hour ago" 11 minutes in.

**Consequence.** The writer cannot obey both instructions. It obeys the Style, and the reader sees the night collapse. This is a direct contributor to A5-01/A5-02 and should be fixed with them.

### A5-24 - The scene prompt carries the previous close, an omniscient synthesis of private/covert material (S2)

**Spec.** `:540` "it does not see any position's Private or Covert material." `:517-521` a position writes Covert and Private only; the scene is the public writer; the scene's public text is part of a position's view, not the reverse.

**Code.** `BuildSceneMemory` returns `new SceneMemory(prose.Scene, prose.Close)` (`DramaStepOrchestrator.cs:1192-1195`); `BuildSceneMemoryBody` appends `"Then it closed: " + close` (`DramaScenePromptBuilder.cs:258-259`). The close is generated from every position's `Public`, `Covert` and `Private` (`DramaPromptBuilder.BuildClose`, `:211-280`; `CloseTemplate`, `:200-209`: "You are omniscient: you know every position's public, covert, and private text").

**Journal.** Step 3's scene prompt memory includes step 2's close, e.g. "she thought: not here, not with the whole house listening. But she reached up and laid her palm flat against his cheek...". Step 3's scene then has "felt the landing still on her skin". The close is not raw private text, but it is a direct synthesis of it.

**Consequence.** A secret thought or covert act can travel: private -> close -> next scene -> public prose, with no perception event. Today the leaked content is mild; with an affair secret it is a state contradiction. The operator must decide whether the scene may use the close at all (Q4).

### A5-04 - The scene gets position 0's contract, not a beat contract (S2, latent S1)

**Spec.** `:540` the scene render sees "the BeatContract - the director's decision - with every bound and present character in one moment." `:379` `BeatContract` is per `PositionPlan`.

**Code.** `BuildScenePrompt` passes `plan.Positions[0].Contract` (`DramaStepOrchestrator.cs:1082`); the scene verifier uses `request.Plans[0].Contract` (`DeterministicVerifier.cs:161`). The comment admits "the plan has no plan-level contract; positions are in the deterministic role order".

**Journal.** In both sessions position 0 is the initiator and the check subject (4b0f step 2 Becky, 0e20 step 2 Ken), so the scene gets the outcome clause. The catalog scan of every Storylet version found 0 checks on a role other than `order: 0`; nothing enforces that (`CatalogValidator.cs:630` only checks the role exists). A future storylet with a check on the `husband`/`other` role would render the outcome only in that position's contract, and the scene would be both prompted and verified without it.

**Consequence.** Latent today; when triggered, the same class as A5-03: the scene writes the template action while the check on another role resolved a different branch.

### A5-05 - The scene render does not get the authored voices in non-prologue steps (S2)

**Spec.** `:540` "the authored voice of each character it writes."

**Code.** `DramaScenePromptBuilder` looks up `request.Voices.TryGetValue(person.AgentId, ...)` (`:205`). `catalog.Voices` is built by `BuildVoices` keyed by `characterDefinitionId` (`DramaStepCatalog.cs:537-546`); `RequireVoice` explicitly uses that key (`:84-103`). The prologue branch uses `PrologueCharacter.Voice` (`AppendPrologue`, `:328-329`) and so is the only path that works.

**Journal.** Step 1 prologue PRESENT includes:

```
- Becky (wife)
...
    Voice: Warm, careful, and more tired than she lets on.
```

Step 2-12 PRESENT is exactly:

```
- Becky (wife)
- Ken (husband)
```

(31 characters; no voice.)

**Consequence.** The shared scene is written without the characters' voice directives; only the private position prompts have them. The public prose is generic while the private monologues are in voice. This is a direct §12.3 miss.

### A5-06 - Perceived history is built from extraction hints, not memories (S2)

**Spec.** `:528` the view contains "others' perceived public segments... facts it was told (as beliefs)"; `:538` "Perceived history".

**Code.** `ViewBuilder` stores `factHints[id] = entry.Payload.ExtractionHint` (`:171`); `FormatFact` uses the hint as the fact's sentence (`DramaPromptBuilder.cs:677`). `ExtractionHint` is the instruction given to the extraction LLM, not a reader-facing memory.

**Journal.** Step 2 position history:

```
USE ONLY IN A PROLOGUE BEAT: report one fact for each declared prologue aspect the prose actually established, with args.code set to that aspect's code exactly as declared. Do not report an aspect the prose does not establish; an aspect that is missing is reported by its absence, never guessed. - "arrival" (step 1 @ 11)
```

Repeated for `arrival`, `situation`, `relationship`, `wants`, `wants` in a **non-prologue** step. Step 3 history:

```
Becky and Ken: A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded attempt (agenda:<tag> or theme:<family>:<stage>). A rebuff leaves a trace the arcs can read. - "agenda:couple-time" [private] (step 2 @ 22)
```

Step 2 history:

```
Becky: Legacy semantic event 'husband-neglect-felt'. [backstory] (step 0 @ 0)
```

**Consequence.** The memory section contains extractor instructions, schema notes with `a`/`b` placeholders, and legacy migration text. The writer cannot use it as memory. The prologue-aspect facts are the only place the authored opening could have survived; they are rendered as an instruction instead of "They have just arrived; the party has not started." This is a direct contributor to A5-02.

### A5-09 - The scene-so-far block sits outside the sections and budgets, after OUTPUT FORMAT (S2)

**Spec.** `:537-539` the sections, their order, and their budgets; `:521` the scene's public text is part of the position's view.

**Code.** `RepairLoop.RenderAllAsync` appends `DramaPromptBuilder.SceneSoFarSection(...)` to the completed user message (`:328-334`); `SceneSoFarSection` is just a string with its own heading (`DramaPromptBuilder.cs:712-715`). `ViewSummary` (the verifier's view reference) includes only Self/Location/History/Beliefs (`:149-176`). The block is not a `PromptSection`, not budgeted, and not in `ActorView`.

**Journal.** Step 2 Becky prompt (`3e4fdf...`) ends:

```
## OUTPUT FORMAT
...
Do not write text outside the tags, do not nest segments, and never repeat an id.

SCENE SO FAR (this same moment, already written by the characters who acted before you)
...
Continue this exact scene: the same room, the same minute, the same conversation. Do not start a new scene...
```

The measured format bucket is 4070 chars at step 2 (format budget 1500), 3927 at step 12; the scene-so-far block is ~3.2k of that. The block is after the format contract, so the last instruction the model reads is "continue this scene", not "return only the tags".

**Consequence.** Format compliance risk (the model's last instruction is continuation, not the channel contract), an unbudgeted prompt growth, and a verifier view that does not include the scene the position is answering.

### A5-10 - The scene OUTPUT FORMAT hardcodes `<public>` instead of the configured channel format (S2, latent S1)

**Spec.** `:541` and A-35 (`:123`): the render channel format is architect-owned configuration stored with the renderer template; the parser reads the same configuration.

**Code.** `DramaScenePromptBuilder` line 236:

```
"Return exactly one segment and nothing else:\n<public>...</public>\nThis is the scene as everyone present experiences it..."
```

`request.Settings.ChannelFormat` is available in the request (`:21`) but unused in the format section. The position builder correctly uses `format.PublicTag`/`CovertTag`/`PrivateTag` (`DramaPromptBuilder.cs:815-837`). The scene test asserts the default `<public>` (`DramaScenePromptBuilderTests.cs:32`), and its fixture uses `new ChannelFormat("public", "covert", "private")` (`:219`).

**Consequence.** Changing `channelFormat` to any other tag (the test fixture for other areas uses `[public]`/`[covert]`/`[private]`) makes every scene response an unknown tag; the scene parses empty (A5-11) and the reader loses the public scene. A-35 exists precisely to allow this configuration.

### A5-11 - A scene format violation is neither repaired nor a step failure (S2, latent S1)

**Spec.** `:543` "a format violation triggers repair, then step failure." `:511` the scene is the one writer of Public.

**Code.** `RenderSceneAsync`:

```
if (result is RenderCallResult.Rendered rendered) { ... return sceneText; }
return string.Empty;
```

(`RepairLoop.cs:436-443`). The doc comment says "A render that does not parse is journaled and returns the empty string rather than failing the step" (`:410-415`). `RepairAsyncCandidates` skips `SceneAgentId` (`:623-628`): "Scene violations are not repairable: the scene render runs once."

**Journal.** No committed step in the two sessions has an empty scene (`json_extract(RendersJson,'$.scene')` lengths 1548-5159), so this is latent. The only budget failure (0e20 step 18 attempt 1, `DRAMA-BUD-001` system 8201/8000) was fixed on attempt 2 by the memory move, not by this path.

**Consequence.** A scene parse failure leaves the step with only the close and the positions' private material; the reader gets no public scene, and the step commits. The one writer of Public is the one render with no repair/failure path.

### A5-12 - The scene call sends the System section twice (S3)

**Spec.** `:537` System is a section; `:539` its budget counts the section.

**Code.** `DramaScenePromptBuilder` builds `Text` by joining **all** sections, including System (`:240-241`); `RenderSceneAsync` sends `SceneSystemText(scene)` as the system message and `scene.Text` as the user message (`RepairLoop.cs:423-431`). The scene user message starts with `## SCENE` and the full 2654-char template; the system message is the same 2654 chars. The position builder deliberately skips System in `Join` (`DramaPromptBuilder.cs:371-375`) with the comment "repeating it here sent the model its own instructions twice."

**Journal.** Step 2 scene (`ef6941...`): system 2654, user 9449; the user's first block is the system text.

**Consequence.** ~700 duplicated tokens per scene call (12 scene calls in 4b0f, 30 in 0e20); the System content is counted once against `sectionBudgets.system` but sent twice. No player-visible prose defect observed, hence S3.

### A5-13 - Scene sections other than System/History are not budget-checked (S3, latent)

**Spec.** `:539` "Each section has a configured budget; overflow fails fast naming the section (A-18)."

**Code.** `DramaScenePromptBuilder.Build` checks `system` at 157-164 and `history` at 170-177; `Location` (195), `Self/PRESENT` (219), `Contract` (221), `Style` (227), `Format` (233) are added with budget values but no length comparison. The position builder checks all eight through `Add` (`DramaPromptBuilder.cs:322-340`), and the real 0e20 step 18 attempt 1 failure (`system` 8201/8000) proves the fail-fast fires and names the section.

**Journal.** All scene sections in the two sessions are under budget (step 1: PRESENT 2867/6000, CONTRACT 2710/7000; step 2: PRESENT 31/6000, CONTRACT 454/7000), so no observed overflow.

**Consequence.** A verbose prologue cast/preset dump or a long contract can exceed a configured budget without the fail-fast the spec requires. S3 because no observed player-visible effect.

### A5-14 - Operator text cannot be marked private or covert (S2)

**Spec.** `:544` "Operator-controlled agents supply their position as text (default public; the UI can mark private or covert)."

**Code.** `DramaStepRequest.OperatorPositions` is `IReadOnlyDictionary<string,string>` (`DramaStepOutcome.cs:15`). `RepairLoop` creates `RenderRecord.OperatorText(operatorPosition.Plan.AgentId, operatorPosition.Text, [])` (`:317`), which writes the text to `Public` with empty covert/private (`RenderRecord.cs:49-61`). There is no channel marker in the request, record, or UI path.

**Journal.** Both sessions are all-Engine (`ResolvedSetupJson.cast[].control` all `Engine`), so no operator prompt exists to quote; the gap is latent.

**Consequence.** An operator playing a character can only speak publicly; they cannot take a hidden action or have a private thought. The operator's character is transparent to the table, and the "UI can mark private or covert" clause is unimplemented.

### A5-15 - Self-frame intentions are opaque storylet ids (S2, design)

**Spec.** `:528` and `:537` "self frame (needs, intentions, limits, voice)."

**Code.** `SelfBody` renders `frame.Intentions` as `StoryletId (AgendaTag, strength N)` (`DramaPromptBuilder.cs:482-502`). The list is all intentions for the agent, not the top-K or the beat's driving intention.

**Journal.** Step 2 Becky SELF is 4377 chars; the intentions line is ~2.5k of it, e.g. `ladder.1a (agenda:intimacy, strength 55.36) | ladder.1b (agenda:intimacy, strength 55.36) | ...` (the ladder entries are all 55.36; the theme entries are 50.74). There is no sentence saying what the character wants.

**Consequence.** The writer's "what you want" is a list of database keys; the private monologue is driven by the numeric state, not by a readable intention. The Self budget is consumed by ids. The fix is a design choice: see Q6.

### A5-16 - The prologue direction is in every position's System (S2)

**Spec.** `:537` System is role, voice, format rules; `:540` a position writes covert/private only; the scene is the public writer.

**Code.** `SystemBody` appends the prologue block and `OpeningGuidanceText` whenever `request.IsPrologue` (`DramaPromptBuilder.cs:425-442`). The prologue block says "Introduce these people and this place... Establish, do not advance"; the same system says `<private> is interiority only. Never write the scene, another character's actions, or an exchange there`.

**Journal.** Step 1 Becky position system (`1358ce...`) contains the prologue block and the full `OpeningGuidanceText` ("On-screen intimacy is allowed in the opening only when their profiles and current state support it..."). The scene prompt also contains them, which is where they belong.

**Consequence.** The prologue position prompt carries scene-construction instructions it must not follow; the writer must ignore half its system message, and the private monologue can become a retelling of the establishing scene.

### A5-17 - The close prompt repeats the whole scene under every position (S3)

**Spec.** `:531` the transcript contains every channel plus the close; `:657` the close is one reader paragraph.

**Code.** `BuildClose` prints `## SCENE` (`DramaPromptBuilder.cs:240-241`), then for each render `POSITION <id>` / `PUBLIC: <render.Public>` (`:262-276`). For an engine position, `RenderRecord.Public` is the shared scene (`RepairLoop.PositionRecord`, `:699-700`), so the scene is repeated once per position. The close prompt receives no check outcome.

**Journal.** Step 2 close (`4a5384...`) contains the scene under SCENE and again under Becky's and Ken's `PUBLIC:` lines; it has no `falls-flat`/outcome line.

**Consequence.** The close call is much larger than needed, sees the scene as if each position wrote it, and is not told the outcome (so it reinforces the success in A5-03). S3 for the repetition; the outcome part is A5-03.

### A5-18 - The scene call is not accounted in §19.1/§19.2 and is indistinguishable by purpose (S3)

**Spec.** `:654-657` roles/calls per step: Position render (1-3), Reader close (1), Verifier (1), Extraction (1). `:672` "The Drama Engine replaces these with positions + close + one verifier + one extraction (+ repairs)."

**Code.** The scene render uses the same `DramaRender` client and journal `Purpose = "render"` (`DramaRenderClient.cs:25-26, 47-61`); `RenderSceneAsync` calls it before the positions (`RepairLoop.cs:417-432`). A step with two positions logs three `DramaRender` calls, all `Purpose='render'` (4b0f step 2: `ef6941...`, `3e4fdf...`, `4ec205...`).

**Consequence.** §19.2's budget comparison undercounts one call per step, and the scene call's cost/latency cannot be attributed as a role. `Purpose` does not distinguish scene from position calls in this journal; only the request text does.

### A5-19 - PRESENT is mapped to the Self section (S3)

**Spec.** `:537` "Location and present agents."

**Code.** `DramaScenePromptBuilder` adds the cast as `new PromptSection(DramaPromptSection.Self, "PRESENT", ...)` (`:219`). The position builder puts the present agents in the Location section (`DramaPromptBuilder.cs:545-564`). The scene has no Self frame.

**Consequence.** Section-budget semantics and any inspector/export grouped by `DramaPromptSection` mislabel the cast as Self and charge it to the Self budget (6000) rather than Location (2000). No player-visible prose defect observed.

### A5-21 - A scene that emits covert/private is silently accepted and dropped (S3)

**Spec.** `:540` the scene's output is `<public>` only; `:543` format violation triggers repair/failure.

**Code.** `RenderSceneAsync` keeps only `rendered.Record.Public` (`RepairLoop.cs:436-441`). `ChannelParser` allows optional covert/private segments (`ChannelParser.cs:145-164`) and only requires exactly one public (`:136-143`, `:196-199`). The scene verifier passes the parsed public text as a single channel (`DeterministicVerifier.cs:161-179`).

**Journal.** No scene in the two sessions contains `<covert` or `<private>` (query across all 42 scene calls), so latent.

**Consequence.** A scene that writes private/covert material is accepted and those segments vanish; no repair and no violation. The channels the scene is forbidden to write have no enforcement behind the instruction.

### A5-22 - The scene contract includes covert/noticed action ids (S3)

**Spec.** `:540` the scene does not see any position's Covert material.

**Code.** `ContractBuilder.Render` prints `Cover or imply: <covert action ids>` and `You noticed: <noticed action ids>` (`:148-150`); the scene prompt gets position 0's full contract (`DramaStepOrchestrator.cs:1082`).

**Journal.** No covert action ids in either session (all position contracts have empty `covertActionIds`/`noticedActionIds`), so latent.

**Consequence.** When a beat has a covert action, the scene is told about it and about what a character noticed; it can stage the secret in the shared scene without the position's covert text. S3 because latent and the ids are not the covert prose.

### A5-25 - History is truncated instead of failing fast (S2, latent)

**Spec.** `:539` "Each section has a configured budget; overflow fails fast naming the section (A-18)." A-18 (`:106`): "overflow fails fast; no silent truncation."

**Code.** `HistoryBody` keeps the newest lines that fit and prepends a count marker (`DramaPromptBuilder.cs:611-633`); the scene memory keeps the tail with `[earlier prose truncated]` (`DramaScenePromptBuilder.cs:249-305`). The code comments explain this replaced a step-abort failure. No journal event records the truncation.

**Journal.** No history in the two sessions exceeds 12000 (max 4609), so latent.

**Consequence.** A long session silently loses memories and the operator gets no diagnostic naming the section; the writer is told only that entries are missing. A-18's fail-fast is not met.

### A5-26 - The close is merged into the scene entry and placed before the positions (S3, design)

**Spec.** `:531` the transcript contains every channel plus the close; `:521` the transcript is the scene render plus every position's covert/private segments, in order.

**Code.** `DramaTranscriptBuilder` adds one `Narrative` entry with `scene + "\n\n" + close` before the position entries (`:88-125`); positions follow. Silent positions are skipped (`:110-114`).

**Consequence.** The reader reads the omniscient close (which synthesizes private/covert) before the private monologues it summarizes; the close can spoil them, and it is no longer a closing paragraph. This is a design choice; see Q11. The transcript otherwise meets "public scene + close, positions silent when empty".

### A5-27 - The position word target is stated but not verified (S2)

**Spec.** `:538` the Contract section carries the beat contract; `:548` deterministic check "word band"; `:551` the verifier checks must-include.

**Code.** The position System says "Meet the contract's word target with the private and covert material. Its minimum is a floor, not a preference: a render under it is rejected and thrown away" (`DramaPromptBuilder.cs:93`). `DeterministicVerifier` applies `CheckWordBand` to a position only when there is **no** scene (`:198-209`); with a scene it checks only the scene's word band (`:164`) and the position's covert/leak/perception.

**Journal.** Step 2's verification record has one violation - the scene's `stopOverrun: 556 words ... band 170-460` - and no position word-band check. Ken's step 2 private is visibly shorter than Becky's and was not rejected.

**Consequence.** A position can write a short private monologue and never be rejected; the prompt's stated floor is not the enforced contract. The reader receives thinner interiority than the prompt promises, and a model can also over-write to satisfy a floor nobody measures.

## CONFORMANT statements (do not re-audit)

| id | statement | citation |
|---|---|---|
| C1 | The position prompt emits the eight specified sections in the specified order: System, Self, Location, History, Beliefs, Contract, Style, Format. | `DramaPromptSection` enum order (`DramaPromptBuilder.cs:18-28`); `Build` adds them in order (`:131-138`). Step 2 position prompt headings confirm. |
| C2 | A configured character budget exists for all eight sections. | `SectionBudgets` (`EngineSettings.cs:6`); the session's `EngineSettings` v4 has `system=8000, self=6000, location=2000, history=12000, beliefs=4000, contract=7000, style=4000, format=1500`. |
| C3 | A section over budget fails fast with `DRAMA-BUD-001`, naming the section (A-18). | `DramaPromptBuilder.Add` checks all eight position sections (`:322-340`); `DramaScenePromptBuilder` checks `system`/`history` (`:157-177`). The real 0e20 step 18 attempt 1 failure is `DRAMA-BUD-001: prompt section 'system' is 8201 characters, over its budget of 8000`. |
| C4 | The scene render sees the location and the named present cast. | `ScenePromptRequest.LocationId/Present` (`DramaScenePromptBuilder.cs:18-19`); `PLACE` and `PRESENT` (`:186-219`). Step 2 scene: `Location: guest-room`, `- Becky (wife)`, `- Ken (husband)`; step 19 (0e20): `- Becky (wife)`, `- Dean (other)`, `- Ken (husband)`. |
| C5 | The scene render's output contract is `<public>` only (the prompt; see A5-10 for the config bug and A5-21 for the enforcement gap). | `DramaScenePromptBuilder.cs:233-238`; every scene response in both sessions contains exactly one `<public>` and no `<private>`/`<covert>`. |
| C6 | The position output format uses the configured tags and the deterministic parser; a position format violation is repaired, then fails. | `DramaPromptBuilder.FormatBody` (`:805-840`) uses `format.PublicTag/CovertTag/PrivateTag`; `ChannelParser` (`:43-206`); `RepairLoop.RepairAsyncCandidates` and `DecideAsync` (`:617-663`, `:497-574`); `DramaRenderClientTests` contract tests. (The scene render has no repair/failure path: A5-11.) |
| C7 | The reader transcript contains the scene, the close, and every position's covert/private text; a silent position is skipped, not an error. | `DramaTranscriptBuilder.Build` (`:45-139`), `BuildNarrative` (`:165-175`), `BuildSegments` (`:182-204`), skip (`:110-114`), `hasReaderText` (`:127-135`). |
| C8 | Private text is styled distinctly in the reader transcript. | `TranscriptSegmentStyle.Private` (`TranscriptEntry.cs:34-39`); `TranscriptEntryView.razor:34-37` renders `rw-transcript-private`. |
| C9 | The view history window is the intersection of the last N steps and the last M simulated hours (smaller wins). | `ViewBuilder.WindowFacts` (`:295-338`): `minStep = anchorStep - Steps + 1`, `minClock = anchorClock - Hours*60`, both filters; `timeframe.the-party` is `{"steps":12,"hours":6}`. |
| C10 | The view's history inserts a clock marker when the step changes between perceived facts. | `ViewBuilder.BuildView` (`:199-215`); real prompt `-- clock 11 (step 1) --` (step 2 Becky). (The marker content is a raw offset; A5-01.) |
| C11 | Relevant beliefs are filtered to the view's holder. | `ViewBuilder.BuildView` (`:234-251`): `belief.HolderId == agent.AgentId`; `DramaPromptBuilder.BeliefsBody` (`:731-765`). (No belief rows exist in either session, so the section is empty; that is a state gap, not a prompt bug.) |
| C12 | Operator text defaults to public. | `RenderRecord.OperatorText` (`RenderRecord.cs:49-61`), `DramaTranscriptBuilder` kind `User` (`:116-118`). (Private/covert marking is A5-14.) |
| C13 | The prologue scene sees the authored voice of its cast. | `DramaScenePromptBuilder.AppendPrologue` (`:322-395`) prints `Voice:` per character; step 1 scene PRESENT confirms. (Non-prologue misses it; A5-05.) |
| C14 | The scene render is the one writer of Public; a position's public is replaced by the scene's public. | `RepairLoop.PositionRecord` (`:694-700`); `StepProse.From` (`:94-106`); `DramaScenePromptBuilder` doc (`:36-44`). |
| C15 | The close is omniscient and receives every position's public, covert and private text. | `DramaPromptBuilder.BuildClose` (`:211-280`); `CloseTemplate` (`:200-209`). |
| C16 | The scene prompt does not contain a position's current-step private/covert prose. | The scene call is separate from the position calls (`RepairLoop.RenderSceneAsync` before the loop); the scene prompt sections have no position channel text. (The previous close and the contract ids are the exceptions: A5-24/A5-22.) |

## Operator questions (DESIGN GAPs)

**Q1 - Where does the current story time belong in the render prompt?** The section list in §12.3 has no time slot, but §16 says views render time and "day N of M".
- (a) Add a `NOW` section (formatted day, wall clock, phase, step span) with its own budget. Consequence: one new section and budget; the writer can pace against the clock.
- (b) Put it at the top of `LOCATION AND PRESENT AGENTS`. Consequence: no new budget; the location section becomes time+place.
- (c) Put it in `CONTRACT` as a `Moment: 19:11-19:22` line. Consequence: the contract becomes time-bearing; the verifier's stop/tempo can read it.
- If neither: the writer will keep inventing time (A5-01).

**Q2 - How do storylet-template must-includes and resolved outcome-branch clauses compose?** Today they are additive, so a `falls-flat` branch sits beside the template's success action (A5-03).
- (a) The branch replaces the template's must-include for the checked role. Consequence: a failure beat drops the success action; content must put the neutral action in the template.
- (b) The template must be outcome-neutral (enforced by the catalog validator) and each branch supplies the concrete result. Consequence: content migration for every checked storylet; the validator must reject a template that asserts an outcome.
- (c) `BeatContract` gains an explicit `Outcome` (class + outcome id + human-readable sentence) and the prompt prints `Outcome: this attempt falls flat: nobody responds.` Consequence: a new field and renderer line; no content migration; the writer can no longer read the result as ambiguous.
- (d) Keep additive and rely on the LLM verifier. Consequence: the verifier has already accepted success prose for `falls-flat` (A5-03); this does not fix it.

**Q3 - What history does the *scene* render get?** §12.2's B-173 window is written for views; the scene is not a view, and the code keeps only the previous scene+close (A5-02).
- (a) Give the scene the last N steps/M hours of scene publics with clock markers, same as a view. Consequence: the scene remembers the prologue for 12 steps/6 hours; larger prompt, History budget applies.
- (b) One previous scene only (no close). Consequence: no private leak (A5-24); shorter memory; the opening still ages out after one step.
- (c) One previous scene+close (current). Consequence: continuity is good, but private/covert leaks through the close (A5-24).
- (d) A persisted "world now" summary (party phase, guests, time) plus the previous scene. Consequence: new state/summary work; the most direct fix for the party-phase defect.

**Q4 - May the scene memory include the close?** The close is an omniscient synthesis of private/covert; the scene is forbidden to see private/covert (A5-24).
- (a) No: scene memory = scene public only. Consequence: no leak; the close's continuity is lost.
- (b) A filtered public-only close. Consequence: a second close-like render or a filter; more work, no leak.
- (c) Yes, accept the leak. Consequence: secrets can surface in public without a perception event.

**Q5 - Where does the authored opening live after the prologue?** Today it is a prologue-only must-include (A5-02).
- (a) A standing `SETTING` line in System (opening text, party phase). Consequence: every prompt carries it; the System budget grows (currently 2654/8000 for the scene).
- (b) A readable prologue-aspect fact in the history (description, not extraction hint). Consequence: fixes A5-06 at the same time; the window keeps it 12 steps/6 hours.
- (c) World-state facts (party phase, guest count) with CEL effects. Consequence: the most faithful to §16; more content and state work.
- (d) Rely on the scene memory. Consequence: it is gone after one step; the observed defect persists.

**Q6 - How should the Self frame render intentions?** Today: 40+ storylet ids at identical strength (A5-15).
- (a) Top-K intentions in plain words with strength. Consequence: the writer can act on the strongest want; a ranking rule is needed.
- (b) The beat's driving intention only (the one that selected the storylet), in words. Consequence: focused; other wants are lost.
- (c) Keep all ids. Consequence: the Self budget is spent on keys the model cannot use.

**Q7 - Should Style carry pacing directives?** Today `style.sultry` says "advance time when appropriate" while the Contract says "do not jump forward in time" (A5-08).
- (a) Remove pacing directives from render styles; pacing lives in the Contract. Consequence: style is voice/heat as §12.3 says; content edit for `style.sultry`.
- (b) Move the pacing directive into the Contract with a bound. Consequence: one place to change; the Contract budget grows.
- (c) Keep both and let the verifier reject the jump. Consequence: the verifier already accepted it; the prompt remains self-contradictory.

**Q8 - What happens when the scene render violates the output format?** Today it returns empty and the step commits (A5-11).
- (a) Repair the scene like a position, then fail if it still violates. Consequence: matches §12.3; more calls.
- (b) Fail the step immediately (`RejectStep`). Consequence: no reader-visible empty scene; a transient model failure stops the step.
- (c) Keep empty-scene + close. Consequence: the reader gets no public scene; the state advances without it.

**Q9 - Can operator text be private or covert?** Today it is public-only (A5-14).
- (a) Add a channel marker to the operator input and `RenderRecord.OperatorText` (public/covert/private). Consequence: operator characters can act secretly; the UI needs the control.
- (b) Keep public-only and amend §12.3. Consequence: the spec matches the code; operator characters stay transparent.

**Q10 - Should the scene get a beat-level contract or the initiator's?** Today position 0's (A5-04).
- (a) Synthesise a scene contract from the storylet + all resolved checks (union of must-includes/must-nots, explicit outcome). Consequence: the scene sees the whole decision; a new assembly step.
- (b) Keep the initiator's contract and add a validator rule that every check subject must be role order 0. Consequence: no new assembly; restricts content.
- (c) Keep the initiator's contract with no rule. Consequence: a future check on another role renders without its outcome.

**Q11 - Where does the close sit in the reader transcript?** Today scene+close as one Narrative entry before the positions (A5-26).
- (a) Keep scene+close before the positions (current). Consequence: the close summarizes before the private monologues are read.
- (b) Scene, positions, close last. Consequence: the close is a true closing paragraph; the reader reads the private material before the synthesis.
- (c) Scene, positions, close, but label the close. Consequence: clarity; more UI work.

## Method notes and limits

- The reviewed sessions were produced by different code versions: 0e20 started 2026-11-08, 4b0f 2026-11-10. The 0e20 step 18 attempt 1 `DRAMA-BUD-001` (system 8201/8000) is the pre-move-memory-into-History code; the current `DramaScenePromptBuilder` puts memory in History and checks it against `history`. The finding A5-13 (scene sections besides System/History unchecked) is current-code; A5-12 (System duplicated) is current-code; both were checked against the current builder.
- `Purpose` does **not** distinguish scene from position calls in the journal: all `DramaRender` rows have `Purpose='render'`. The split in this report used the system text. This is itself A5-18.
- The `RequestJson` values were decoded as JSON; `\\n` in the stored text is the literal newline escape of the JSON string. Quotes preserve the stored wording; one em dash in a location label was checked against the stored `\\u2014` and is not a prompt defect.
- The reader transcript was reviewed from `DramaTranscriptBuilder`/`TranscriptEntryView` (the path the Drama workspace uses), not from the legacy `RolePlayInteraction` rows (the compatibility projection), except to confirm the projection writes the same scene-once/close shape.
- No claim in this report is based on "the builder seems to"; every finding has either a real prompt fragment from `DramaLlmCalls.RequestJson` or a journaled failure such as the 0e20 step 18 `DRAMA-BUD-001`, or is explicitly labelled latent with the reason no instance exists in the two sessions.
