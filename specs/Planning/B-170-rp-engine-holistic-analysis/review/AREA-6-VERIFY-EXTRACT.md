# Area 6 — Verification and extraction (ARCHITECTURE-V2 §13, §14)

**Reviewer area:** 6 of 8 (verification and extraction).
**Spec:** `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` §13 (lines 546–555), §14 (557–567), §12.3 (535–544), §12.1a (540), §11.14 (493–495), §19.1 (652–667), plus A-02, A-09, A-11, A-29, I-03, I-06, I-08, I-17.
**Mode:** read-only. No source, test, content or DB file was modified. Only this report was written.
**Evidence base:** dev DB `DreamGenClone.Web/data/dreamgenclone.dev.db` via `DreamGenClone.DbQuery -- sql` (SELECT only); sessions **4b0f8da4-51d2-4cd6-bd8c-8a6944590221** (played 2026-11-10T00:50Z, i.e. 2026-11-09 evening, with today's uncommitted per-fact-discard change) and **0e20bdc6-70a8-424e-b918-5eeaabca1a8b** (played 2026-11-08, before it). Other sessions are cited where they carry a larger sample.
**Method:** one verdict per normative statement; every finding carries a spec citation **and** a code or journal citation; every finding names a player-visible consequence. S1 = breaks the loop, violates an invariant, or lets unverified prose become state; S2 = degrades what a player reads or the accuracy of state; S3 = hygiene.

---

## 1. Findings summary

| ID | Verdict | Spec | Statement | Evidence | Player-visible consequence | S |
|---|---|---|---|---|---|---|
| F1 | IMPLEMENTATION GAP | §14 (562–563), §12.1a (540) | Sync extraction runs "over all channels" | Extraction is given only the position renders; the shared scene — the step's only public prose — is in neither the request nor the prompt (`DramaStepOrchestrator.cs:652`, `IDramaExtractionClient.cs:24-32`, `ExtractionPromptTemplate.cs:86-91`; journal: extraction request for 4b0f8da4 step 6 is 27,718 chars, `"scene"` occurs 0 times) | What the reader reads in the scene is never extracted; planned outcomes the scene delivered come back unconfirmed (9 of its 12 play steps in 4b0f8da4, 22 of 30 in 0e20bdc6), so state and prose drift apart. | **S1** |
| F2 | IMPLEMENTATION BUG | §12.1a (540), A-03 (89), §14 | Extraction reads the step's prose; the public channel is the scene | A position's `<public>` is discarded at commit (`RepairLoop.cs:699-700`, `StepProse.cs:96-103`) but is still fed to extraction and to the grounding check (`DramaStepOrchestrator.cs:1260`, `ProseClaimGrounding.cs:13-26`); journal: 4b0f8da4 step 6 committed `moved` for Ken with `channel:"Public"` and evidenceSpan *"Ken follows her out, the fresh match flame shrinking behind them."* — text that exists only in Ken's raw `<public>` (`DramaLlmCalls` call `170ae21a…`) which the reader never saw (scene: "the two of them went out onto the landing…") | A Public fact enters state on prose the player never read. | **S1** |
| F3 | IMPLEMENTATION GAP (operator decision needed) | §13 (553–555) | "the seeded configuration recommends `RejectStep` for crossing, disclosure, and perception classes" | Active `verifier.default` v5 sets Crossing/Disclosure/Perception/Presence/Commitment = `AcceptWithDeviation` (DB `DramaCatalogEntries`), written by `EngineContentConverter.cs:65-87` whose comment records an operator decision that the decision register does not; the markdown description still claims RejectStep (`content/drama/VerifierPolicy/verifier.default.md:9` vs `:16`). Journal: 4b0f8da4 step 8 committed with a Disclosure `mustIncludeMissing` + `outcomeUnconfirmed`; step 6 committed a Crossing prose deviation. | A beat the verifier and extraction agree was not rendered still commits and advances the night; the operator-facing description of the policy is false. | **S1** |
| F4 | IMPLEMENTATION GAP | §7 stage 6a (273), §12.3 (543), §13 (552) | "Format violation: repair; then fail the step" | `RepairLoop.RenderSceneAsync` returns `""` on a scene `ParseFailed` (`RepairLoop.cs:436-443`); the verifier is only handed a scene when the text is non-empty (`:243-245`), so no `Format` violation can exist; `StepProse.From` then keeps each position's own public (`StepProse.cs:96-105`); the behaviour is asserted by `RepairLoopTests.cs:245-269`. | A step whose shared scene did not parse commits with position placeholders as the reader's public prose, with no repair and no failed step. | **S1** |
| F5 | IMPLEMENTATION GAP | §11.14 (493–495) | "prose-originated milestone evidence follows … verifier + extraction agreement; constants in config" | Arc recognizers evaluate fact patterns over every committed fact, including `Provenance='Prose'`, with no verifier input and no constant (`ArcRecognizer.cs:93-109`, `:263-281`; `StateCommitter.cs:300-307`). `arc.affair`'s `first-flirt` pattern names `desire-spoken` (a load-bearing prose type). DB: 21 prose `desire-spoken`, 24 prose `asked`, 5 prose `noticed`, 1 prose `told`, 1 prose `lied` facts. | An arc milestone, and through the basins the closing/ending, can be recognized on a claim only the extraction made. | **S1** |
| F6 | IMPLEMENTATION GAP | §13 (552) | "Repair: re-render the failing position … up to K attempts (config)" | `RepairAsyncCandidates` skips `scene` violations outright (`RepairLoop.cs:621-628`); K itself is config (`:229`). Journal: 4b0f8da4 step 2 has one attempt, scene `Tempo stopOverrun: 556 words … tolerated band 170-460`, no repair pass. | The text that carries the beat is never repaired; the reader gets a 556-word scene against a 400-word target. | S2 |
| F7 | IMPLEMENTATION GAP | §13 (550–551) | "tempo respected (no unplanned time jump)" | The verifier request carries `tempoId` and the word target but no clock and no tempo bounds (`VerifierPromptTemplate.cs:111-134`, `RepairLoop.cs:735-744`; `VerifierRequest` has no clock field). Journal: verifier request for 4b0f8da4 step 6 — 26,751 chars, `tempoId` at offset 4686, `clockStart` absent; step advanced 59→77 min while the prose said "Bought us another twenty minutes." | Prose can declare any elapsed time; the verifier has nothing to measure it against, so a time jump is invisible. | S2 |
| F8 | DESIGN GAP (operator) | §14 (564–565) | "a prose-originated load-bearing fact follows the deviation policy" | A third model gate (`DramaExtractionClient.cs:163-227`, one call per claim, plus `ProseClaimGrounding`) discards claims before the reconciler; the discard is journaled but is neither a rejection-vote nor a deviation. Journal: 4b0f8da4 step 6 discarded `desire-spoken` and step 8 discarded `suspected` — "the adjudicator refused the prose claim" — with no per-class decision recorded. | A prose event that really happened can vanish from state, and the configured `RejectStep` policy never sees it; conversely, a crossing the prose rendered but the adjudicator doubts leaves no trace in the story. | S2 (S1 risk) |
| F9 | IMPLEMENTATION GAP | §19.1 (659), §19.2 (671–674) | "Load-bearing extraction … 1 batched" | `AppFunction` documents "One batched call" (`AppFunction.cs:66-69`) but the client makes one call per prose-originated claim (`DramaExtractionClient.cs:202-210`, purpose `extraction-adjudication`). Journal call counts: 4b0f8da4 12 extraction + 5 adjudication; 0e20bdc6 30 + 26; 465db55b 24 + 41 (more adjudications than steps). | Per-step latency and cost are driven by a role the spec does not list, and the harness budget comparison (§19.2) undercounts. | S2 |
| F10 | IMPLEMENTATION GAP | §14 (559–561) | load-bearing types include "told / lied / confessed **with content**" | `told`, `lied`, `confessed` declare only `a` and `b` (DB `FactType` payloads; e.g. `content/drama/FactType/told.md:17`), and their influence effect believes only `fact('told',{a,b})`. | The state cannot represent *what* was told or confessed, so later prose, beliefs and closings cannot distinguish a disclosure about the affair from a disclosure about the caterer. | S2 |
| F11 | IMPLEMENTATION GAP | §14 (560–561) | "Each type declares an args schema" (and the schema is enforced on facts) | Arg **names** are validated only by the extraction parser (`ExtractedFact.cs:305-323`); genesis takes any names (`GenesisProposalParser.cs:198-224`), validates only the type id and that args exist (`GenesisProposal.cs:237-249`, `GenesisValidator.cs:31-49`), and normalises values only (`GenesisModels.cs:217-231`); nothing in `StateCommitter` or CEL checks. Journal: 0e20bdc6 step 0 `husband-neglect-felt {"agent":…}`, `otherman-charmer {"agent":…}`, `prologue-aspect {"aspect":"office-small-talk"}` where the types declare `a`,`b` and `code`; the genesis request (8,320 chars) lists `knownFactTypes` ids but contains no `"args"` schema (`GenesisPromptTemplate.cs:67-77`). | Those backstory facts are inert: their declared effects cannot bind `a`, no CEL pattern or arc can match them, and the aspect fact is invisible to `PrologueAspectProgress.Missing` (reads `code`, `PrologueAspectProgress.cs:71-75,158-171`), so the prologue can re-ask for an aspect it was told was established. | S2 |
| F12 | IMPLEMENTATION GAP (design question attached) | §13 (548–549) | deterministic check "absent-agent names in public text" | Implemented (`DeterministicVerifier.cs:503-528`) but off in the seeded policy (`EngineContentConverter.cs:92-104`; DB active v5 `"absentNameCheck":false`), and the code says why (the check cannot tell "spoken about" from "present"). | A character who is not at the scene can be named in public prose without a violation — the check §13 lists does not run. | S2 |
| F13 | IMPLEMENTATION GAP (cross-ref area 1/5) | §7 stage 8 (276) | "Close: … Boundary hit: repair; then fail the step" | `EnsureCloseObeysBoundaries` throws `DRAMA-BND-001` on the first lexicon hit with no re-render (`DramaStepOrchestrator.cs:637,1337-1362`). | One forbidden term in the closing paragraph throws away the whole step instead of one repair re-render. | S2 |
| F14 | S3 | §13 (552), §9 (386–387) | Repair attempts are inspectable | Render calls are always journaled with `Attempt = 1` and purpose `render` (`DramaRenderClient.cs:87`), so `DramaLlmCalls` cannot tell a repair from the first render; only `DramaRepairAttempt` debug events and `VerificationJson.attempts[]` show the order. | An operator diagnosing a failed step cannot tell which call was the repair from the call log. | S3 |
| F15 | S3 | I-02 (168) | "Every behavior control is DB-persisted" | The verifier-answer re-ask and the extraction-answer re-ask are hard-coded "exactly once" (`DramaVerifierClient.cs:82-98`, `DramaExtractionClient.cs:78-95`); nothing in the catalog configures them. | Two retry limits cannot be tuned by an operator. | S3 |

**Counts:** S1 = 5 (F1–F5), S2 = 8 (F6–F13), S3 = 2 (F14–F15). One judgement entry (J1) is CONFORMANT with a caveat.

---

## 2. Detail

### F1 — The extraction never reads the shared scene, i.e. the Public channel (S1)

- **Spec.** §14: "**Synchronous load-bearing extraction** runs once per step over **all channels**, with the `StepPlan` as context." §12.1a: "the scene … is the step's public prose"; `RepairLoop` records "the shared scene's public text, the one public every engine position answers" (`RepairLoop.cs:67-71`).
- **Code.** `DramaStepOrchestrator` builds the extraction input from `renderTexts` only — every rendered position's raw text (`DramaStepOrchestrator.cs:652`, `BuildExtractionPositions` `:1237-1264`). `ExtractionRequest` has no scene member (`IDramaExtractionClient.cs:24-32`) and `ExtractionPromptTemplate.BuildUserPrompt` serialises `positions` only (`ExtractionPromptTemplate.cs:86-97`). The system prompt even says "You extract load-bearing facts from rendered role-play **positions**" (`:18-19`).
- **Journal.** 4b0f8da4 step 6: extraction `RequestJson` is 27,718 characters and contains no `"scene"` (and no "shared scene"); it contains the positions' own `<public>`/`<private>` and the check list. The scene for that step ("The wick drowned in its own wax… his arm brushed hers, and she let her hand rest a moment on his sleeve") exists in `DramaSteps.RendersJson.$.scene` and in the verifier request, but not in the extraction request. Result: the plan's Perception check `beat=lands` — rendered in that scene — came back `outcomeUnconfirmed` and was committed under the permissive policy.
- **Sample.** 9 of the 12 play steps in 4b0f8da4 and 22 of 30 in 0e20bdc6 carry at least one `outcomeUnconfirmed` violation. The extraction cannot confirm what it cannot read.
- **Consequence.** The reader reads one account of the beat; the state is reconciled against another (the interiority), so prose and state diverge in both directions: outcomes shown in the scene are not confirmed, and public facts stated only in the scene never become state.

### F2 — Positions' discarded `<public>` is still extracted, grounded and committed as Public (S1)

- **Spec.** §12.1a (the scene is the only writer of the public channel), A-03 (public/covert/private channels), §14 (extract the step's prose and report facts with the channel where the prose states it).
- **Code.** `RepairLoop.ApplyRender`/`PositionRecord` replaces a position's public with the shared scene, or removes the record when the scene is empty (`RepairLoop.cs:678-700`). But `renderTexts` keeps each position's **raw** render and is passed to extraction (`DramaStepOrchestrator.cs:1249-1261`), and grounding compares against that raw text (`DramaExtractionClient.cs:189-190`, `ProseClaimGrounding.cs:15-26`).
- **Journal.** 4b0f8da4 step 6: Ken's raw response (`DramaLlmCalls` call `170ae21a62604d5eb3fc8ab231392c73`) is `<public>Ken follows her out, the fresh match flame shrinking behind them.</public>` + private. The committed fact `moved` (agent Ken, `channel="Public"`, `Provenance="Prose"`, evidenceSpan exactly that sentence) is in `DramaFacts`. The reader's scene for that step ends "the two of them went out onto the landing and down toward the noise." The sentence exists only in the discarded channel.
- **Consequence.** A fact labelled **Public** enters state on prose no player ever read; prompts, beliefs and arc patterns then treat it as shared knowledge.

### F3 — The seeded policy contradicts §13's seeded recommendation (S1)

- **Spec.** §13: "There is no default policy; the seeded configuration recommends `RejectStep` for crossing, disclosure, and perception classes and `AcceptWithDeviation` for style and tempo."
- **Code/content.** `EngineContentConverter.Verifier()` sets Crossing, Disclosure, Perception, Presence and Commitment to `AcceptWithDeviation` and says in a comment that "ARCHITECTURE-V2 section 13 recommended RejectStep for the load-bearing classes, but …" (`EngineContentConverter.cs:65-87`); the deviation is attributed to an "OPERATOR DECISION (2026-11-06)" that appears nowhere in §2.3 or the decision register. The generated markdown description still reads "Reject the step on a crossing, disclosure, perception…" (`content/drama/VerifierPolicy/verifier.default.md:9`) against the payload at `:16` — a broken I-17 description of the runtime effect.
- **Journal.** 4b0f8da4 step 8, status Committed: deterministic/LLM verifier reported `{scene, Disclosure, mustIncludeMissing: "the attempt lands on nobody — no failed advance is rendered"}`, extraction discarded `suspected`, reconciliation added `{agent, Disclosure, outcomeUnconfirmed: "the plan decided 'beat=falls-flat' (Disclosure) but the extraction did not confirm it"}`, and the step committed anyway. Step 6 committed with a Crossing prose deviation.
- **Consequence.** A beat both verifier and extraction say was not rendered still commits and advances the state; the deviation is journaled, so nothing is silent, but the §13 seeded posture (load-bearing classes reject) is not what ships.

### F4 — A scene render that does not parse is committed without a format violation (S1)

- **Spec.** §7 stage 6a failure behaviour: "Format violation: repair; then fail the step"; §12.3: "The parser is deterministic; a format violation triggers repair, then step failure."
- **Code.** `RenderSceneAsync` returns `string.Empty` on `RenderCallResult.ParseFailed` and journals the call (`RepairLoop.cs:436-443`). The verifier is handed `new PositionRender(scene, sceneText)` only when `sceneText.Length > 0` (`:243-245`), so the deterministic verifier cannot report `Format` for the scene and `CarriesFormatViolation` (`:247`) is false; the loop runs the LLM verifier on positions and the step can pass. `StepProse.From` then keeps each engine position's own public (`StepProse.cs:96-105`), i.e. the placeholders.
- **Test.** `RepairLoopTests.Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone` (`RepairLoopTests.cs:245-269`) asserts the `Passed` outcome and the retained position public — the deviation is intentional and locked in.
- **Journal.** No occurrence in the two sessions: the only two parse failures in `DramaLlmCalls` (`d6cbaa86…` step 9, `e7d115d1…` step 20) are position renders, and both go through the normal repair path. The defect is latent, not observed.
- **Consequence.** On a model hiccup, the step commits with the position placeholders ("The guest-room, late; the party a low murmur through the floor.") as the reader's public prose, and the beat is never written.

### F5 — Prose-originated milestone evidence needs no verifier agreement (S1)

- **Spec.** §11.14: "Milestones are recorded facts. Engine-originated milestones are recorded on commit of a verified step; **prose-originated milestone evidence follows the amended B-175 rules (verifier + extraction agreement; constants in config)**."
- **Code.** `StateCommitter.Commit` records the storylet's declared milestones (`StateCommitter.cs:254-284`) and then runs arc recognition over the post-effects fact list, which includes every accepted prose fact (`:300-307`). `ArcRecognizer.Recognize` evaluates each milestone's `factPattern` over the state and indexes evidence on any fact of a named type (`ArcRecognizer.cs:93-109`, `:263-281`) — there is no verifier vote and no configured constant anywhere in the path.
- **Journal.** `arc.affair`'s `first-flirt` pattern is `exists(fact('desire-spoken',{a:wife,b:other})) or … exists(fact('noticed',…))` (DB `DramaCatalogEntries`, `ArcRecognizer/arc.affair`); `desire-spoken`, `noticed`, `asked`, `told`, `lied` are load-bearing prose types. DB facts with `Provenance='Prose'` include 21 `desire-spoken`, 24 `asked`, 5 `noticed`, 1 `told`, 1 `lied`. In 4b0f8da4 the basin "recommits" was reached at step 4 from an **Engine** `loyalty-reaffirmed` fact, so this session does not exhibit the failure; the mechanism is nevertheless open to any prose fact of an arc type.
- **Consequence.** An ending can be selected on a claim only the extraction made; the arc state, the story summary and the closing all inherit the error.

### F6 — The repair loop never re-renders the scene (S2)

- **Spec.** §13 "Repair: re-render the failing position with the violation feedback, up to K attempts (config)". Under §12.1a the text that carries the contract is the scene, so the failing text and the repairable text are not the same object in this implementation.
- **Code.** `RepairAsyncCandidates` explicitly skips any violation whose `AgentId` is `scene` (`RepairLoop.cs:621-628`), so a scene violation can only be accepted or rejected, never repaired. K is genuinely configured: `totalPasses = Policy.MaxRepairs + 1` (`:229`), `MaxRepairs: 2` in the seeded payload, and the limit behaviour is covered by `RepairLoopTests.cs:66-120`.
- **Journal.** 4b0f8da4 step 2: `attempts = 1`, `Tempo stopOverrun: 556 words runs past the tolerated band 170-460`; no repair call was made. The reader gets the over-long scene.
- **Consequence.** The one render the player reads is never corrected; the reader sees a scene 20% over its band and the step pays no repair attempt.

### F7 — "Tempo respected" is judged blind (S2)

- **Spec.** §13 LLM verifier list: "tempo respected (no unplanned time jump)".
- **Code.** `VerifierContractSummary` carries `StopCondition`, `TempoId`, `IntensityCeiling`, `WordTarget` and ids — but not the tempo's mode/dwell and not the plan's `ClockStart`/`ClockEnd` (`VerifierPromptTemplate.cs:111-134`; `VerifierRequest` `IDramaVerifierClient.cs`). `BuildVerifierRequest` passes only positions, checks and scene (`RepairLoop.cs:702-745`).
- **Journal.** 4b0f8da4 step 6 verifier request: 26,751 chars, `tempoId` present at offset 4686, `clockStart` absent (0); the step advanced 59→77 minutes (`DramaSteps.ClockStart/ClockEnd`), and the prose said "Bought us another twenty minutes." Nothing in the request lets the verifier decide whether that is a jump; step 7 advanced 23 minutes with no tempo violation.
- **Consequence.** The prose can move the story any amount of time; the specified tempo check is unanchored and will not fire.

### F8 — An unlisted adjudication gate discards prose facts before the deviation policy (S2, S1 risk)

- **Spec.** §14: "a planned outcome that is not confirmed is a violation; **a prose-originated load-bearing fact follows the deviation policy**; a contradiction between extraction and the verifier rejects the step." The policy is §13's per-class `RejectStep`/`AcceptWithDeviation`.
- **Code.** Before reconciliation, every claim with no `plannedCheckId` is (a) grounding-checked against the quoted span (`DramaExtractionClient.cs:189-200`, `ProseClaimGrounding.cs`) and (b) sent to one extra model verdict (`:202-221`, `AdjudicationPromptTemplate`); on either failure it becomes an `ExtractionDiscard` — not a fact, not a rejection vote, not a deviation. Only facts carrying `plannedCheckId` and the prologue-aspect bookkeeping fact bypass the gate (`:177-187`). Operator-supplied positions' claims are adjudicated too (the source label at `:229-232` distinguishes them but does not exempt them), which sits oddly with I-14/A-29: operator input is operator input.
- **Journal.** 4b0f8da4 step 6: `extraction.discarded = ["desire-spoken … the adjudicator refused the prose claim"]`; step 8: `["suspected … the adjudicator refused the prose claim"]`. Neither discard produced a `rejected` entry or a `deviations` entry; the step committed.
- **Consequence.** A real disclosure or crossing that the adjudicator misreads never reaches the configured policy and never reaches state, while the prose that showed it still reaches the reader; the `RejectStep` guard for crossing is bypassed for exactly the claims it exists for.

### F9 — Load-bearing extraction is 1 + N calls, not "1 batched" (S2)

- **Spec.** §19.1: "Load-bearing extraction | `DramaExtraction` | yes | 1 batched | S2"; §19.2's budget comparison counts "one verifier + one extraction (+ repairs)".
- **Code.** `AppFunction.cs:66-69` says "One batched call", but `ConfirmProseOriginatedAsync` calls the model once per prose claim under the same role with purpose `extraction-adjudication` (`DramaExtractionClient.cs:30,202-210`).
- **Journal.** Calls by purpose (all sessions): 4b0f8da4 12 extraction / 5 adjudication; 0e20bdc6 30 / 26; 465db55b 24 / 41; e7d115d1 38 / 60. The adjudication calls are not bounded by the number of steps.
- **Consequence.** Per-step latency and cost are driven by an unlisted call pattern; the W0 budget numbers (§19.2, M11) do not reflect the engine's real spend.

### F10 — `told` / `lied` / `confessed` have no `content` (S2)

- **Spec.** §14: "load-bearing types (outcome classes, **told / lied / confessed with content**, presence changes)".
- **Code/catalog.** The three types declare `args: [{a:Agent},{b:Agent}]` and their influence believes `fact('told',{a,b})` only (DB `FactType`; `content/drama/FactType/told.md:17`). There is no `content`, `proposition` or `what` argument, and `FactArgType.Proposition` exists in the enum (`PayloadEnums`) but is unused here.
- **Journal.** 4b0f8da4 step 0–12: no `told`/`confessed` fact; across the DB, prose `told` = 1, `lied` = 1, `confessed` = 0.
- **Consequence.** Beliefs can record *that* something was told, never *what*; the husband's knowledge, the closing and the interrogation cannot distinguish an affair disclosure from small talk.

### F11 — Undeclared fact argument names are accepted at genesis (S2)

- **Spec.** §14 "Each type declares an args schema"; the catalog contract is enforced by CEL and by the effects at commit. B-193's genesis owns the backstory facts.
- **Code.** The extraction parser is the only place an arg **name** is checked against the type (`ExtractedFact.cs:305-323`). Genesis: `GenesisProposalParser.ReadArgs` copies whatever names the model wrote (`:198-224`); `GenesisProposalValidator` checks only the type id and that `args` exists (`GenesisProposal.cs:237-249`); `GenesisValidator.ValidateBackstory` re-checks the id and normalises values (`GenesisValidator.cs:31-49`); `GenesisValues.NormalizeArgs` accepts any key (`GenesisModels.cs:217-231`). `StateCommitter.FactBindings` binds `fact.Args` verbatim (`StateCommitter.cs:708-709`), so `agent(a)` has nothing to bind. The genesis prompt gives only `knownFactTypes` ids (`GenesisPromptTemplate.cs:67-77`; DB: genesis request 8,320 chars, `knownFactTypes` at 6264, no `"args"` anywhere).
- **Journal.** `DramaFacts` step 0 of 0e20bdc6: `husband-neglect-felt {"agent":"4a3e…"}`, `otherman-charmer {"agent":"a9e0…"}`, `prologue-aspect {"aspect":"office-small-talk"}`; 4b0f8da4: `guilt-recommitment {"agent":"e504…"}`, plus the two above. The declared schemas are `{a,b}` for all three facts and `{code}` for `prologue-aspect`. The genesis response (`DramaLlmCalls`, `DramaGenesis`) proposed exactly those names.
- **Consequence.** Those backstory facts are inert — their declared effects (`conscience ±`) never run and no CEL predicate can match them; the genesis `prologue-aspect` is invisible to coverage (which reads `code`), so the prologue can re-issue a clause for an aspect it was told was established, and the code it names is not even a declared aspect of the scenario (`arrival, situation, relationship, wants`).

### F12 — The seeded absent-name check is off (S2, design question)

- **Spec.** §13 deterministic checks include "absent-agent names in public text".
- **Code.** Implemented (`DeterministicVerifier.cs:503-528`, scene-only when a scene exists `:173-176`, position-only otherwise `:226-229`) but disabled by the seeded policy: `EngineContentConverter.cs:92-104` (`AbsentNameCheck: false`) and DB active v5 `"absentNameCheck":false`; the code explains that the heuristic cannot tell a character being *spoken about* from one being *present*.
- **Consequence.** The check §13 lists never runs in live play; an absent character can be named in public prose without a violation.

### F13 — A boundary hit in the close skips the specified repair (S2)

- **Spec.** §7 stage 8 failure behaviour: "Boundary hit: repair; then fail the step."
- **Code.** `EnsureCloseObeysBoundaries` throws `DRAMA-BND-001` on the first lexicon term with no re-render of the close (`DramaStepOrchestrator.cs:637,1337-1362`); the close client is called once (`:931`).
- **Journal.** No boundary hit in either session's close; the path is code-only. (Cross-references area 1/5; recorded here because it is a verification decision.)
- **Consequence.** One forbidden term in the closing paragraph fails the whole step instead of costing one repair, and the player loses the beat.

### F14 — Repair renders are indistinguishable in the call journal (S3)

- **Spec.** §13/§9 JournalEntry `Calls: LlmCallRecord[]`, I-08 "every step has exactly one journal entry carrying all LLM I/O references".
- **Code.** `DramaRenderClient` journals `Attempt = 1` and `Purpose = "render"` for every call, including repairs (`DramaRenderClient.cs:81-120`); `RepairLoop` passes an attempt number only to the `DramaRepairAttempt` event (`RepairLoop.cs:479`).
- **Consequence.** The call log cannot say which render was the repair; the operator must reconstruct it from `VerificationJson.attempts[]` and ordering.

### F15 — Two retry limits are hard-coded (S3)

- **Spec.** I-02 "Every behavior control is DB-persisted, editable in a guided editor…".
- **Code.** "re-asked exactly once" for an unusable verifier answer (`DramaVerifierClient.cs:82-98`) and for an unusable extraction answer (`DramaExtractionClient.cs:78-95`); no catalog field. (The §13 K for re-rendering *is* config; this is a different limit.)
- **Consequence.** Neither limit is tunable, and a stricter operator cannot raise the retry budget without a code change.

---

## 3. Judgement on today's change (per-fact discard)

**J1 — CONFORMANT (with a caveat). §14 does not specify the handling of a malformed extracted fact; the only extraction failure §14 and §7 stage 9 name is the extraction-vs-verifier contradiction (`ARCHITECTURE-V2.md:565`, `:277`).**

- Today's working-tree change turns a per-fact parse/validation problem into an `ExtractionDiscard` with a reason instead of failing the whole response (`ExtractedFact.cs:68-77`, `:143-165`; `IDramaExtractionClient.cs:34-44`; `DramaStepOrchestrator.cs:666-670`). A whole-response failure still goes through one repair re-ask and then `DRAMA-EXT-001` (`DramaExtractionClient.cs:59-98`). The discards are journaled in `DramaSteps.VerificationJson` (`{"extraction":{"discarded":[…]}}`, `DramaStepOrchestrator.cs:712-725`) and emitted as `DramaExtractionResult` (`DramaDebugEvents.cs:359-376`), with the fact type, agent and reason.
- **Journal.** 4b0f8da4 steps 6 and 8 carry non-empty `extraction.discarded` written by the new code; no session shows a malformed fact entering state.
- **Caveat (S3 comment defect).** The orchestrator comment claims "One bad fact must never fail the step" (`DramaStepOrchestrator.cs:666-668`). That is false when the malformed fact was the *only* confirmation of a check whose class is configured `RejectStep`: the check then reads `outcomeUnconfirmed` and the step fails at reconciliation. Under today's seeded policy (F3) such a step is accepted as a deviation, which is exactly why the claim looks true in the journal.
- **Caveat (S3 scope).** A response in which *every* fact is malformed now yields zero facts with no re-ask; the previous code asked once more. §14 does not require the re-ask, so this is a behaviour choice, not a violation.

---

## 4. CONFORMANT register (statements checked and found implemented)

### §13 Verification

| # | Statement | Evidence |
|---|---|---|
| C1 | Deterministic check: **channel format** | `DeterministicVerifier.cs:110-145` parses every render with `ChannelParser`, emits `VerificationClass.Format`; `RepairLoop.cs:247-254` skips the LLM call when a format violation exists. `RepairLoopTests.cs:25-63` covers format → repair → pass. |
| C2 | Deterministic check: **word band** | `DeterministicVerifier.cs:237-282` with tolerance from `VerifierPolicy.Deterministic.WordBandTolerancePercent` (`VerifierPolicy.cs:10-15`); applied to the **scene** when one exists (`:164`), to positions only on the no-scene path (`:201`). `SceneVerificationTests.cs` asserts the scene-not-position split. |
| C3 | Deterministic check: **covert-action leakage into public text** | `DeterministicVerifier.cs:284-398`: unknown covert action, covert text in public, private text in public, another position's covert text in public. |
| C4 | Deterministic check: **boundary lexicon** | `DeterministicVerifier.cs:530-561`; only `BoundaryKind.Lexicon` rules are checked here, which is exactly §13's "boundary lexicon". |
| C5 | LLM verifier is **batched per step** and covers must-include, must-not, stop, tempo, knowledge-outside-view | `DramaVerifierClient.cs:36-101` (one call per pass, over all positions and the scene); `VerifierPromptTemplate.cs:18-73` names all five duties; `VerifierPromptTemplate.cs:75-109` gives each position its `perceivedContext` for the knowledge check; `VerifierOutputParser.cs:86-173` validates the class/kind vocabulary and the agent ids and rejects an unknown answer (re-asked once, then `DRAMA-VER-001`). |
| C6 | Repair is a **re-render of the failing position with the violation feedback** | `RepairLoop.cs:466-495` rebuilds the prompt with `VerifierFeedback.BuildRepairMessage` (`VerifierFeedback.cs:16-56`, which quotes every violation with its evidence and forbids changing the decided outcome) and re-renders only positions that have violations (`RepairLoop.cs:617-663`); operator positions are never re-rendered (`:640-645`). |
| C7 | Repair limit is **K from config** | `RepairLoop.cs:229` (`Policy.MaxRepairs + 1`); payload `maxRepairs: 2`; `PayloadSchemaValidator.cs:513-530` validates it and requires all ten classes; behaviour covered by `RepairLoopTests.cs:66-120` (0, 1 and 2 repairs, reject and accept-with-deviation). |
| C8 | Per-class policy: **`RejectStep` or `AcceptWithDeviation`, no default** | `VerificationClasses.ActionFor` throws `DRAMA-CFG-002` when a class is missing (`VerificationRecord.cs:262-279`); `RepairLoop.DecideAsync` reads the action per remaining violation (`RepairLoop.cs:517-573`); `AcceptWithDeviation` journals one `DramaProseDeviation` per violation (`:576-599`). |
| C9 | A pass is an **empty violation list**, never an asserted flag | `VerificationRecord.From` derives `Pass` from the violations (`VerificationRecord.cs:169-182`); the verifier prompt has no `pass` field (`VerifierPromptTemplate.cs:32-67`). |
| C10 | The verifier's report is **persisted and inspectable** | `DramaSteps.VerificationJson` holds `attempts[]`, `extraction.discarded[]`, `reconciliation{violations,deviations,rejected}` (`DramaStepOrchestrator.cs:603,712-725`) and is written on failure too (`JournalFailureAsync`, `:1765-1812`); `DramaLlmCalls` holds every verifier/extraction request and response; debug events `DramaVerifierResult`, `DramaRepairAttempt`, `DramaProseDeviation`, `DramaExtractionResult` are emitted (§21 list, `DramaDebugEvents.cs:359-376`). Journal: session 4b0f8da4 has 12 `DramaVerifierResult`, 12 `DramaExtractionResult`, 8 `DramaProseDeviation` events. |

### §14 Extraction

| # | Statement | Evidence |
|---|---|---|
| C11 | **Global fact-type catalog, independent of themes** | One `FactType` kind, no theme id (`DramaCatalogEntries.Kind='FactType'`, 163 rows); active set 52 load-bearing + 22 texture. |
| C12 | Load-bearing types cover **all five outcome classes** and **presence changes** | DB: Crossing 22, Perception 13, Disclosure 10, Commitment 4, Presence 3; `moved`/`arrived`/`left` cover presence. |
| C13 | **Each type declares an args schema and CEL effects** | All 52 active load-bearing types have `args` (0 without); `FactType` payload carries `effects`/`influence` (e.g. `content/drama/FactType/forbidden-touch.md:17`). |
| C14 | **Synchronous extraction once per step**, with the **`StepPlan` as context** | One `ExtractAsync` per step with positions>0 (`DramaStepOrchestrator.cs:647-663`); the request carries the step index, clock, `ResolvedCheck` list, the pinned load-bearing fact types and the prologue aspects (`IDramaExtractionClient.cs:24-32`, `ExtractionPromptTemplate.cs:58-114`). |
| C15 | The extraction's **fact vocabulary is constrained to the pinned catalog** | `ExtractionOutputParser.FindFactType` accepts only a pinned **load-bearing** type (`ExtractedFact.cs:206-212,426-444`); channel, confidence, `plannedCheckId` and required args are validated (`:214-291`); undeclared arg **names** are rejected there (`:305-323`). |
| C16 | Fact args are **string or decimal only**, and an invalid one never enters state | `ExtractionFactArgs.Validate` at the commit gate (`ExtractedFact.cs:515-553`) and `FactArgs.RequireAll` inside the commit (`StateCommitter.cs:159-163`). |
| C17 | **Planned outcome not confirmed is a violation** of its own class | `FactReconciler.cs:128-143` (`outcomeUnconfirmed`, class from `VerificationClasses.FromOutcomeClass`, `VerificationRecord.cs:242-260`). |
| C18 | **Prose-originated fact follows the class policy** — accept with a journaled deviation, or reject with a violation | `FactReconciler.cs:110-126`; the deviation is emitted as `DramaProseDeviation` (`DramaStepOrchestrator.cs:690-701`). (The extra gates in F8 sit in front of this rule; the rule itself is implemented.) |
| C19 | **Extraction-vs-verifier contradiction rejects the step** (`DRAMA-EXT-001`) | `FactReconciler.cs:145-190`: a confirmed planned outcome plus a matching-class `mustIncludeMissing` violation throws `DRAMA-EXT-001`; `VerificationKinds.TrySplit` carries the kind (`VerificationRecord.cs:114-145`). Narrow but implemented. |
| C20 | **Texture extraction is async, after commit** — S3, out of scope for this slice | Not implemented; §19.1 places it in S3, so this is deferred by the spec, not a gap. |
| C21 | **Legacy semantic inference stays legacy-only** | `SemanticEventInferenceService` / `SemanticInteractionAnalysisJobHandler` are referenced by the legacy `RolePlayEngineService` only; no Drama file references them. |
| C22 | A discarded per-fact claim is **journaled with a reason**, not silently dropped | See J1. |

---

## 5. Operator questions (DESIGN GAPs)

**Q1 — Which verifier policy is authoritative for crossing, disclosure and perception?**
§13 says the seeded configuration recommends `RejectStep`; the shipped seed accepts them, and the code says that was your decision on 2026-11-06 but §2.3 does not record it.
*Options:* (a) restore §13's seed (per-class `RejectStep` for crossing/disclosure/perception) and accept that more steps will fail and be retried — the loop is more faithful, the player sees fewer silently-unrendered beats; (b) keep the permissive seed and amend §13 to say so, and fix the markdown description (F3) so the inspector does not lie; (c) split the difference: `RejectStep` only when the extraction *confirmed* a fact of that class and the verifier contradicted it, `AcceptWithDeviation` otherwise.

**Q2 — Is the prose-claim adjudicator part of the design?**
§14 says a prose-originated load-bearing fact follows the deviation policy; the code adds a grounding check and one model verdict per claim that discard it first (F8), and those calls are the bulk of the extraction cost (F9).
*Options:* (a) keep the gate and write it into §14 (with its call budget and its "discard = no state" rule); (b) remove it and let the per-class policy decide; (c) keep it but record a refusal as a rejected fact/deviation so the reader-visible event still has a state trace and the policy is not bypassed.

**Q3 — What exactly should the extraction read?**
F1/F2: it reads position renders (including the discarded `<public>`) and never the shared scene.
*Options:* (a) pass the scene as the Public channel and pass positions as Covert/Private only (faithful to §12.1a; the extraction then confirms what the reader saw); (b) pass both but mark the position public as non-extractable; (c) keep as is and amend §14 — the cost is that plan outcomes are effectively never confirmable.

**Q4 — Should the absent-name check run?**
§13 lists it; the seed disables it because it cannot tell "spoken about" from "present" (F12).
*Options:* (a) keep it off and amend §13's check list; (b) re-enable it with a narrower rule (flag an absent character *acting* — the code comment already proposes this); (c) re-enable as written and accept the false positives on affair prose.

**Q5 — Per-fact malformed extraction: discard, re-ask, or fail?**
Today: discard with a journaled reason (J1); §14 silent.
*Options:* (a) keep discard; (b) discard but re-ask once when *every* fact in the response was malformed; (c) fail the step with `DRAMA-EXT-001` if any fact was malformed (strict, but one bad claim ends the beat).

**Q6 — What may genesis write as backstory?**
F11: genesis writes fact types with names the catalog does not declare and aspect codes the scenario does not declare, and nothing validates either.
*Options:* (a) validate the args against the `FactType` schema in `GenesisValidator` (repair via `DramaGenesis`'s existing repair re-ask, or block acceptance with a named diagnostic); (b) give the genesis prompt the args schema and the declared aspect codes (and still validate); (c) restrict genesis backstory to argument-free or single-agent types and leave aspect coverage entirely to extraction.

**Q7 — Does §14's "with content" mean a new argument?**
F10: `told`/`lied`/`confessed` record who, not what.
*Options:* (a) add a `content` argument (Tag/Text) to those types and to the extraction schema, and make the influence believe the propositional form; (b) amend §14 to drop "with content" and accept who-only disclosure; (c) keep who-only and add a parallel "about" fact type for the subject.

---

## 6. Deferred / not reviewed in this area

- **Texture extraction (§14 last clause, S3).** Not implemented; §19.1 schedules it for S3. Not a gap in this slice.
- **§17 boundary content, §18 editors, §20 persistence, §21 inspector UI, §22 cutover** — out of the area scope per `CONFORMANCE-REVIEW-SCOPE.md`; only the §21 event kinds used by verification were checked.
- **The verifier's own model quality** (does the model find the violations it should) is not a code-conformance question; the journal shows it can report scene-level and position-level violations and that its answers parse.
- **Operator-position extraction/adjudication** (F8, I-14/A-29) could not be exercised: neither session contains an operator-controlled position (`PlanJson` has no `Operator`), so it is recorded as a code-path risk, not a journal finding.

---

## 7. How the evidence was obtained (read-only)

- `dotnet run --project DreamGenClone.DbQuery --no-build -- sql <file>` with one SELECT per file. Note: DbQuery's `sql` command opens its connection read-write by design (its comment: "read statements print their result rows; write statements execute transactionally"); only SELECT statements were submitted, so no row was written. No `git restore`, `checkout` or `stash` was run; the working tree's uncommitted change (today's per-fact discard) was read with `git diff` only.
- Statements used: `DramaSteps` (SessionId, StepIndex, Status, Kind, VerificationJson, FailureJson, PlanJson, RendersJson, ClockStart/End, CreatedUtc), `DramaLlmCalls` (Role, Purpose, RequestJson, ResponseText, ParsedJson, StepId), `DramaFacts` (StepIndex, FactTypeId, ArgsJson, Provenance, Channel, IsMilestone), `DramaCatalogEntries` (Kind, EntryId, Version, Status, Origin, PayloadJson) for `VerifierPolicy`, `FactType`, `ArcRecognizer`, `ScenarioSetup`, and `RolePlayDebugEvents` (EventKind, Summary, MetadataJson).
- Key journal anchors: 4b0f8da4 steps 2, 6, 8, and 0e20bdc6 step 0 (genesis facts) and step 1 (prologue-aspect from extraction); `DramaLlmCalls` call `170ae21a62604d5eb3fc8ab231392c73` (Ken's discarded public), the step-6 extraction request (27,718 chars, no `"scene"`), the step-6 verifier request (26,751 chars, `tempoId` at 4686, no clock), the 0e20bdc6 genesis request (8,320 chars, `knownFactTypes` at 6264, no `args`).
