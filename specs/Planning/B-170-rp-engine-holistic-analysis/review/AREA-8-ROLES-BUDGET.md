# AREA 8 — LLM ROLES AND BUDGET

**Spec:** `ARCHITECTURE-V2.md` §19 (19.1 roles, 19.2 budget comparison, 19.3 harness), plus §7 (stage order/failure
behaviour), §12.1a/§12.3 (what the scene render and a position render may see and write), §13/§14 (what the verifier and
extraction decide and what happens to their output), §18 (pinning) and the invariants those sections cite.

**Method.** Spec read line by line; every role traced from its `AppFunction` row through
`IModelResolutionService` to the journal row it writes. Journal evidence is the dev database read through
`DreamGenClone.DbQuery -- sql` (read-only SELECTs; no source, test, content or DB file was modified). Two live sessions
were profiled call by call — `4b0f8da4-51d2-4cd6-bd8c-8a6944590221` (12 played steps, 2026-11-10) and
`0e20bdc6-70a8-424e-b918-5eeaabca1a8b` (30 played steps, 2026-11-08) — plus older sessions where a specific claim
needed them. Character counts are the *actual prompt*, `length(json_extract(RequestJson,'$.system')) +
length(json_extract(RequestJson,'$.user'))`; raw `RequestJson` length is 15–25 % larger because JSON escaping doubles
quotes and newlines, and is quoted only where the review method asks for it.

**Verdict counts:** 1 S1, 5 S2, 7 S3. 13 findings, 16 CONFORMANT statements, 5 operator questions.

---

## 1. Findings

| id | spec | verdict | evidence (spec / code / journal) | player-visible consequence | sev |
|---|---|---|---|---|---|
| A8-01 | §13, §14, I-03 | **IMPLEMENTATION BUG** | §13 "must-include satisfied…"; §14 "a planned outcome that is not confirmed is a violation"; I-03 "…handled by an explicit, configured per-class policy, and the deviation is journaled". Code: `FactReconciler.cs:128-147` emits unconfirmed-outcome violations with no `ProseDeviation`; `DramaStepOrchestrator.cs:703-737` keeps only `RejectStep` classes and silently drops the rest (no event, no journal entry); `StateCommitter.cs:140-148` then applies the planned outcome's effects unconditionally. Journal: `4b0f8da4` step 12 — `reconciliation.violations=[{Disclosure, outcomeUnconfirmed}]`, `deviations=[]`, `rejected=[]`, committed fact `f12:1 advance-refused` (Engine). 137 of 341 committed steps across the DB carry an unconfirmed planned outcome; 81 have an empty reconciliation-deviation list. | The reader gets a scene where the promised beat did not happen, while the next prompt and the state say it did (`advance-refused` committed) — prose and state disagree and nothing warns the operator. | **S1** |
| A8-02 | §13 | IMPLEMENTATION GAP | §13 "the seeded configuration recommends `RejectStep` for crossing, disclosure, and perception classes". Seed: `DramaCatalogEntries` `VerifierPolicy verifier.default` v5 = `Crossing/Disclosure/Perception/Presence: AcceptWithDeviation` (v4 and earlier had `RejectStep`). Journal: `4b0f8da4` step 5 verifier reported `mustIncludeMissing` Disclosure and the step committed; the same session produced 8 accepted deviations over 12 committed steps, including Crossing (step 6) and Disclosure (steps 5, 8); `DramaProseDeviation` events confirm they were accepted, not repaired. | A planned crossing or disclosure the prose never delivered still commits and moves state, so the story can skip exactly the beats the director decided. | S2 |
| A8-03 | §13 vs §17 | **DESIGN GAP** | §13 gives the LLM verifier must-include / must-not / stop / tempo / knowledge only; §17 says boundaries are applied "at verification (deterministic and LLM)". Code: `VerificationRecord.cs:92-103` lets the model return `Boundary`/`boundaryHit`; `VerifierOutputParser.cs:137-173` never requires a rule id; `RepairLoop.cs:517-573` maps it to `DRAMA-BND-001` and rejects; `RepairLoop.cs:891-908` returns a null rule id when the evidence names none. Journal: sessions `a6009d86` step 6 and `622b5da5` step 10 failed `DRAMA-BND-001` after 3 attempts on `boundaryHit: "Dean let his eyes linger…"` although the contract's rules are `boundary.deal-breaker.gay` / `boundary.no-same-sex`; 6 of 463 verifier calls returned `Boundary`, and none of the six names a rule id. | A wife/other-man beat is thrown away because the verifier judged a charged look a hard boundary; the operator gets a boundary failure that cites no rule and the player loses the step. | S2 |
| A8-04 | §19.1 (cf. §7 6a, §12.1a, §14) | IMPLEMENTATION GAP | §19.1: render = "positions (1-3) + repairs", extraction = "1 batched". Code adds two calls the table does not budget: one shared scene render per step (`RepairLoop.cs:417-444`, required by §12.1a/§7 6a) and one `DramaExtraction` call per prose-originated fact (`DramaExtractionClient.cs:163-227`, purpose `extraction-adjudication`). Journal: `4b0f8da4` 6.42 calls/step for 2.0 positions/step (declared 5); `0e20bdc6` 7.40 calls/step for 2.17 positions/step (declared 5.17) — +28 % and +43 %. | Every step costs one to two more calls than the declared budget, so the operator's cost model is 25–43 % low. | S2 |
| A8-05 | §19.2, §19.3 | IMPLEMENTATION GAP | §19.2 "W0 measures both (M11) and reports them"; §19.3 outputs include "call counts, latency, cost". Code: the `drama` report has no call/cost fields (`DramaRunner.cs:62-74`); `MetricsCalculator.EstimatedCost`/`PricingTable` have no production caller (only `MetricsCalculatorTests`); the most recent `legacy` run attributes the *host-wide* call list to every run (`LegacyRunner.cs:43-67`, `CallLog` never reset) so `harness/20261103-192247-legacy/report.json` repeats the same 65 call ids on all 3 runs; no `harness/*-drama` run exists. The legacy baseline ran on `zai-org/GLM-5.3-Flash` (report) while every Drama role ran on `deepseek-flash` (journal), so even that baseline is not like-for-like. | The operator cannot see the Drama engine's real cost per step or a like-for-like comparison against legacy; cost control is blind. | S2 |
| A8-06 | §18, §15, §13 | IMPLEMENTATION GAP | §18 "Entries are immutable per version; sessions pin versions"; §15 "Catalog versions are pinned per session". Code: `GenesisCatalogBuilder.cs:137-150` pins 13 kinds and omits `VerifierPolicy`, `BoundaryRule`, `WritingStyle`, `IntensityRung`, `TempoBounds`, `DriftRule`, `TendencyBundle`; `DramaStepCatalog.cs:356-364` returns silently when a kind is absent from the pin map, then loads whatever version is active (`DramaStepCatalog.cs:150-152`). Journal: both sessions' `PinnedCatalogJson` contains 0 occurrences of those seven kinds (7,139 and 7,211 chars). | The judging strictness that decides whether a beat is repaired, rejected or accepted (and which hard boundaries apply) can change under a running session with no operator re-pin, and the journal cannot say which policy judged a step. | S2 |
| A8-07 | §12.1a | IMPLEMENTATION GAP (acknowledged workaround) | §12.1a "A rendering position writes Covert and Private only". Code: `DramaPromptBuilder.cs:805-822` requires exactly one `<public>` from a position "structurally required. THIS SEGMENT IS IGNORED"; `RepairLoop.cs:699-700` overwrites it with the scene. Journal: 137 render calls in the two sessions, each spending output characters on a channel that is discarded. | None for the reader directly; every position render pays tokens to write a channel no one reads, and the prompt teaches the model to produce throw-away text. | S3 |
| A8-08 | §19.2/§19.3 | IMPLEMENTATION GAP | The journal cannot separate the scene render from a position render: `DramaRenderClient.cs:26` writes `Purpose = "render"` for both; the scene's agent id `"scene"` exists only inside `RenderRecord`/debug events and the scene call is on no record. Journal: to compute A8-04 I had to infer "first render per step = scene". | Internal only: the published budget cannot be decomposed into "one scene + N positions" from the journal. | S3 |
| A8-09 | §19.3 | IMPLEMENTATION GAP | §19.3 lists "LLM-judge rubric scores" as a harness output. `--judge-temperature` is parsed (`HarnessCommandLine.cs:100, 122`) and never used by `RunLegacyAsync` or `RunV1Async` (`HarnessCommands.cs:22-59, 61-108`); the judge exists only in the V1 command. | Internal: a knob that does nothing, and no judged quality signal for Drama runs. | S3 |
| A8-10 | §19.3 (A-44) | IMPLEMENTATION GAP | §19.3 headless mode "reports … tendency-on versus tendency-off differences". `HeadlessSimulator`/`HeadlessBatchReport` (`HeadlessSimulator.cs:49-84`) has milestone orders, basins, stalls and never-reached, but no tendency toggle; `HeadlessRunConfig` only carries one `TendencyInfluenceCap`. The test file's `NS5`/`NS6`/`NS7` assert determinism / report stability / source purity, not EXECUTION-PLAN §3.1's milestone-order, every-tendency-off and one-tendency-on-vs-off checks (`NoScriptChecksTests.cs:349-445`). | Internal: the gate that proves tendencies bias rather than script cannot be reported or enforced. | S3 |
| A8-11 | §19.3 (M15) | IMPLEMENTATION GAP | §19.3 lists "per-role model qualification reports"; no qualification, refusal-rate or format-compliance report exists in `DreamGenClone.SessionHarness` (grep: no `qualif*` producer; only latency percentiles and the V1 rubric). | Internal: no evidence the seeded model per role is qualified for that role. | S3 |
| A8-12 | §19.1 (Genesis) | IMPLEMENTATION GAP | §19.1: genesis = "1 per setup". Code: `RerollSectionAsync` (`DramaGenesisService.cs:215-271`) calls the full `ProposeAsync` and `GenesisSectionReroll.Apply` keeps one section. Journal: a genesis call is ~5,500 prompt chars. | Internal/operator cost: rerolling one section pays for a whole proposal whose other sections are discarded. | S3 |
| A8-13 | §19.1 | IMPLEMENTATION GAP (deferred by slice) | §19.1 rows "Texture extraction (S3)", "Outline (S4)", "Interrogation (S7)". No `TextureExtraction` producer exists (only tests reject texture fact types); `AppFunction.cs:49-80` has no `DramaOutline`/`DramaInterrogation`. | Texture never forms (the reader sees no texture-level state change), outline is absent (optional), interrogation is absent (S7). Expected for the S2 slice; recorded so the role table is not assumed complete. | S3 |

### 1.1 Detail — A8-01, the S1

The verifier and the extraction are two independent observations of the same fact ("did the prose deliver the beat the
director decided?"). `RepairLoop` uses the verifier's copy: an unconfirmed `mustIncludeMissing` in an
`AcceptWithDeviation` class emits a `DramaProseDeviation` event and continues. `FactReconciler` produces a second copy
(`outcomeUnconfirmed`) and the orchestrator (`DramaStepOrchestrator.cs:703-737`) does not treat it as a deviation at all:

```csharp
var rejecting = new List<VerificationViolation>();
foreach (var violation in reconciliation.Violations)
{
    if (VerificationClasses.ActionFor(catalog.Policy, violation.Class) == VerifierAction.RejectStep)
        rejecting.Add(violation);
}
// ... if (rejecting.Count > 0) fail; otherwise commit
```

There is no `else` that journals the accepted violation, and `reconciliation.Deviations` is only ever populated by the
prose-originated-fact branch of `FactReconciler` (lines 117-126). `StateCommitter.cs:140-148` then commits the planned
outcome's effects regardless.

Concrete proof, `4b0f8da4` step 12 (verifier passed, extraction did not confirm):

```
VerificationJson: {"attempts":[…pass:true…],
  "reconciliation":{"violations":[{"agentId":"4a3e7417…","class":"Disclosure",
    "evidence":"outcomeUnconfirmed: the plan decided 'beat=falls-flat' (Disclosure) but the extraction did not
    confirm it in the rendered step."}],"deviations":[],"rejected":[]}}
FactsJson: [{"factId":"f12:1","factTypeId":"advance-refused",…,"provenance":"Engine",…}]
DramaProseDeviation events for step 12: only "accepted a Tempo deviation".
```

The state records that her advance was refused while the prose showed a warm reconciliation. The same shape appears at
scale: 137 of 341 committed steps have an `outcomeUnconfirmed` violation; 81 of those have an empty
`reconciliation.deviations`.

A8-02 is the enabling configuration (all three recommended-RejectStep classes set to AcceptWithDeviation) and A8-06 is
why the policy cannot even be proven stable within a session. Fixing A8-02 alone would turn most of these 137 steps into
failures instead of silent commits; fixing A8-01 alone would journal them. Both are needed before the operator can see
which beats the engine thinks it delivered.

### 1.2 Detail — A8-03, the verifier as content judge

The verifier prompt does say "boundaryHit: the prose violates a hard boundary rule id listed in the contract"
(`VerifierPromptTemplate.cs:59`), but nothing checks that a rule id was named, and the class is RejectStep. Two steps in
sessions `a6009d86` / `622b5da5` died with `DRAMA-BND-001` on evidence that names no rule and describes a look, not the
same-sex content the rules cover. `RepairLoop.BoundaryRuleId` already returns null when the model names none — the
inspector shows the failure without a rule, but the step is still rejected.

This is a genuine spec conflict (§13 does not give the model boundary judgement; §17 does), so it is a design gap, but
the current code chooses the harshest reading without validating the claim. Options in §4 (Q1).

### 1.3 Detail — A8-04/A8-05, the measured budget

See §2. Summary: the declared per-step budget omits the scene render (one `DramaRender` call every step since
2026-11-07) and the per-fact adjudication (0.42–0.87 `DramaExtraction` calls per step), and the harness that §19.2
requires to report both sides has never produced a Drama-side measurement and cannot report cost at all.

### 1.4 Detail — A8-06, unpinned judging

`GenesisCatalogBuilder.BuildPinned` pins `ScenarioSetup, CharacterDefinition, CharacterPreset, OriginType, GenesisRule,
CompatibilityRule, FactType, RoleDefinition, ReasonDefinition, Storylet, ArcRecognizer, TimeframeProfile, EngineSettings`.
`DramaStepCatalogBuilder` then asks `RequirePinned` for `VerifierPolicy`, `BoundaryRule`, `WritingStyle`,
`IntensityRung`, `TempoBounds`, `DriftRule` and `TendencyBundle`, and `RequirePinned` returns without doing anything when
the kind is not in the map. Both live sessions' pin maps omit all seven, so their verifier policy was whatever was
active at each step — v5 today, v4 before it, and v4 differs on exactly the class table that decides reject vs accept.
This is also why A8-02 cannot be tied to a pinned version in the journal.

---

## 2. Measured budget versus §19.2

### 2.1 Declared (ARCHITECTURE-V2 §19.1) versus measured

| per step | §19.1 declares | `4b0f8da4` (12 steps, 2.0 positions/step) | `0e20bdc6` (30 steps, 2.17 positions/step) |
|---|---|---|---|
| `DramaRender` — scene | **not listed** | 1.00 | 1.00 |
| `DramaRender` — positions | 1–3 (+ repairs) | 2.00 (+0.00 repairs) | 2.17 (+0.20 repairs) |
| `DramaNarrativeClose` | 1 | 1.00 | 1.00 |
| `DramaVerifier` | 1 batched (+ repairs) | 1.00 (+0.00) | 1.17 (+0.17 internal repairs) |
| `DramaExtraction` — batched | 1 | 1.00 | 1.00 |
| `DramaExtraction` — adjudication | **not listed** | 0.42 | 0.87 |
| **total calls / step** | **5** (2 positions) | **6.42 (+28 %)** | **7.40 (+43 % vs 5.17)** |
| **prompt chars / step** | — | **103,818** | **113,741** |
| **latency / step** | — | **21.7 s** (260,686 ms / 12) | **21.9 s** (656,699 ms / 30) |
| response chars / step | — | 6,843 | 7,370 |

### 2.2 Per-role prompt spend (actual prompt characters)

`4b0f8da4` — 12 steps, 77 step-role calls, 1,245,819 prompt chars (genesis excluded from the per-step columns):

| purpose | calls | chars/call | chars/step | share of prompt | response chars | mean ms |
|---|---|---|---|---|---|---|
| render (scene) | 12 | 10,911 | 10,911 | 10.5 % | — | — |
| render (positions) | 24 | 17,087 | 34,174 | 32.9 % | 65,557 | 5,321 † |
| verifier | 12 | 26,836 | 26,836 | 25.8 % | 806 | 1,056 |
| extraction | 12 | 18,522 | 18,522 | 17.8 % | 3,591 | 1,305 |
| close | 12 | 12,328 | 12,328 | 11.9 % | 9,234 | 2,544 |
| extraction-adjudication | 5 | 2,515 | 1,048 | 1.0 % | 677 | 955 |
| genesis (once) | 1 | 5,488 | — | — | 2,253 | 5,493 |

`0e20bdc6` — 30 steps, 222 step-role calls, 3,412,231 prompt chars (genesis excluded):

| purpose | calls | chars/call | chars/step | share of prompt | response chars | mean ms |
|---|---|---|---|---|---|---|
| render (scene) | 30 | 12,944 | 12,944 | 11.4 % | — | — |
| render (positions) | 71 | 15,603 | 36,927 | 32.5 % | 177,532 | 4,604 † |
| verifier | 35 | 25,500 | 29,750 | 26.2 % | 1,655 | 1,093 |
| extraction | 30 | 18,492 | 18,492 | 16.3 % | 10,846 | 1,391 |
| close | 30 | 13,414 | 13,414 | 11.8 % | 25,038 | 2,647 |
| extraction-adjudication | 26 | 2,554 | 2,214 | 1.9 % | 3,556 | 1,049 |
| genesis (once) | 1 | 5,460 | — | — | 2,495 | 5,028 |

† the render mean latency is over all render calls (36 in `4b0f`, 101 in `0e20`); the journal does not split scene from
position duration (A8-08).

**Where the prompt is actually spent:** the two judging roles consume 43.7 % / 42.5 % of all prompt characters
(verifier alone is the largest single call at ~26k chars, larger than any prose call), the prose renderer 43.4 % /
43.9 %, the close ~12 %, and the unbudgeted adjudication 1–2 %. The extraction prompt is nearly constant per step
(25.9k–30.8k raw `RequestJson`; ~18.5k actual prompt) because it carries the whole load-bearing fact-type catalog and
the plan's checks.

### 2.3 The legacy side of §19.2 (the only baseline in the repo)

`harness/20261103-192247-legacy/report.json` (`legacy --runs 3 --max-steps 3`, 2026-11-03, main machine):

| | measured |
|---|---|
| calls | 65 total across 3 runs × 3 turns (the report repeats the same 65 ids on every run; `CallLog` is never reset) = 21.7 calls/run = **7.22 calls/turn** |
| prompt chars | 970,430 total = **107,826 chars/turn** (system+user, same measure as §2.2) |
| roles fired | `RolePlayGeneration` 17, `RolePlaySemanticAnalysis` 16, `RolePlayActorSelection` 9, `RolePlayLocationDetection` 9, `RolePlaySteering` 8, `RolePlayEncounterDetection` 6 |
| model | `zai-org/GLM-5.3-Flash` (TogetherAI) — **not** the `deepseek-flash` the Drama side used |
| latency p50 per role | Generation 24.8 s, SemanticAnalysis 3.9 s, Steering 5.5 s, LocationDetection 3.1 s, ActorSelection 1.2 s, EncounterDetection 1.2 s |

**Comparison, with its caveats:** Drama costs about the same number of calls per step as the legacy engine
(6.4–7.4 vs 7.2) and 0–6 % more prompt characters per step (103.8k–113.7k vs 107.8k), not the reduction §19.2's
framing suggests. Caveats: the legacy run is a 3-turn smoke run on another model whose per-run call attribution is
broken, and a legacy "turn" and a Drama "beat" are not the same unit of story. The honest conclusion is that **§19.2's
comparison has never been measured and cannot be read from the current harness output** (A8-05); the numbers above are
this review's own measurement.

---

## 3. CONFORMANT statements

| # | statement | citation |
|---|---|---|
| C1 | The five S2 roles exist as five distinct `AppFunction`s: `DramaRender`, `DramaNarrativeClose`, `DramaVerifier`, `DramaExtraction`, `DramaGenesis`. | `AppFunction.cs:49-74`; `DramaServiceCollectionExtensions.cs:43,60-64` |
| C2 | Every role resolves its model through `IModelResolutionService` with its own function and fails fast (`DRAMA-CFG-003`) when the Model Manager row is missing. | `DramaRenderClient.cs:123-134`, `DramaCloseClient.cs:88-99`, `DramaVerifierClient.cs:103-115`, `DramaExtractionClient.cs:137-149`, `DramaGenesisClient.cs:100-111`; `ModelResolutionService.cs:107-132` |
| C3 | Every role is seeded as an explicit Model Manager row copied from `RolePlayGeneration`, and the value matches O-5 (DeepSeek flash). | `DramaContentSeeder.cs:148-222`; DB `FunctionModelDefaults`: all five rows `deepseek-flash` / DeepSeek |
| C4 | The executed calls match the resolved rows: every one of the 301 calls in the two sessions is `deepseek-flash` / DeepSeek, with no unattributed role. | `DramaLlmCalls` group by Role/Model/Provider |
| C5 | The four step roles are called once per played step in §7 order: scene → positions → verifier → close → extraction. | journal `CreatedUtc` per step (e.g. `4b0f` step 1: 3 renders 00:50:21-34, verifier :35, close :37, extraction :40) |
| C6 | The verifier is one batched call over the scene and every position, plus one internal repair only when the answer is unparseable. | `DramaVerifierClient.cs:63-100`; `RepairLoop.cs:249-254`; `4b0f` 12 calls / 12 steps, `0e20` 35 / 30 |
| C7 | The verifier is limited to contract checks and is told not to decide outcomes. | `VerifierPromptTemplate.cs:19-72` ("You do not … judge the story's outcome") |
| C8 | Extraction proposes only; nothing it returns is committed without reconciliation and `StateCommitter`. | `DramaExtractionClient.cs:41-98`; `FactReconciler.cs:53-148`; `DramaStepOrchestrator.cs:744-759,1266-1295` |
| C9 | The scene render writes `<public>` only and positions write covert/private, as §12.1a requires. | `DramaScenePromptBuilder.cs:233-238`; `DramaPromptBuilder.cs:805-822`; `RepairLoop.cs:699-700` |
| C10 | No LLM call exists in the deterministic layers (stages 0–5, 10): no `ICompletionClient` is referenced anywhere in `DreamGenClone.Web/Application/RolePlay/Drama`, and only the five role clients exist in Infrastructure. | grep `ICompletionClient` under `Web/Application/RolePlay/Drama` → 0; `Infrastructure/RolePlay/Drama/Llm` → 5 clients |
| C11 | Genesis runs at every session start: one call per session, plus one repair when the proposal is invalid. | `DramaGenesisClient.cs:35-97`; `DramaLlmCalls` `genesis` 1 per session (older sessions show `genesis-repair` once) |
| C12 | Prompt sections are budgeted and overflow fails fast naming the section (A-18), including the scene prompt. | `DramaScenePromptBuilder.cs:157-177`; observed failure `0e20` step 18: `DRAMA-BUD-001` "prompt section 'system' is 8201 characters, over its budget of 8000" |
| C13 | Every LLM output is journaled with role, purpose, model, provider, request, response, duration; one journal entry per step. | `DramaJournalStore.cs:774`; `DramaLlmCalls` 301 rows for the two sessions; `DramaSteps` 45 rows (44 committed, 1 failed) |
| C14 | The harness runs against a copy of the database (read-only source, SQLite online backup) and hosts the real web container in-process (option (a)). | `WorkingDatabase.cs:12-41`; `HarnessHostFactory.cs:24,73-124` |
| C15 | A no-LLM headless mode exists and a fixed-seed subset runs in the default test suite. | `HeadlessRunner.cs`; `HeadlessSimulator.RunBatch`; `NoScriptChecksTests.cs:349-404` |
| C16 | The close is used: it reaches the reader transcript and the step's prose payload. | `DramaTranscriptBuilder.cs:167-174`; `DramaStepOrchestrator.cs:636,886` |

---

## 4. Operator questions (design gaps / decisions)

**Q1 — May the LLM verifier reject a step on a hard boundary that names no rule?** (§13 vs §17; A8-03)
Options: (a) discard any `boundaryHit` whose evidence does not name a rule id present in the contract, and log a debug
event — protects beats from model false positives, but a real boundary the lexicon missed passes; (b) keep the current
behaviour — safest content-wise, but two live steps were lost to a look; (c) treat model boundary reports as
`AcceptWithDeviation` and journal them — the story continues, and the prose may cross a boundary the operator set.
Consequence of each: (a) more prose ships, more risk; (b) beats are thrown away on a judgement; (c) boundaries become
advisory for the model's own reports.

**Q2 — Is `verifier.default` v5 (Crossing/Disclosure/Perception/Presence = `AcceptWithDeviation`) the intended seed, or
should §13's `RejectStep` recommendation be restored?** (A8-02)
If v5 is intended, §13 must be amended and A8-01 fixed so an unconfirmed planned outcome is at least journaled as a
deviation; if §13 stands, the seed and every existing unpinned session's behaviour change (more steps will fail and be
retried). Consequence: how often the story skips a decided beat versus how often a step fails.

**Q3 — Should §19.1's budget table declare the scene render and the per-fact adjudication?** (A8-04)
Options: (a) amend the table to "positions 1–3 + 1 scene + repairs" and add an extraction-adjudication row (0–N per
step) — the declared budget then matches measured reality; (b) merge the scene render into the render row's meaning and
record adjudication as a sub-call of extraction — same numbers, different accounting; (c) remove the adjudication and
rely on deterministic grounding only — cheaper, but more unreliable prose facts commit. Consequence: the operator's cost
per step is 6.4–7.4 calls, not 5.

**Q4 — Should the verifier policy and the six other unpinned runtime kinds be pinned per session (and existing sessions
re-pinned)?** (A8-06)
Options: (a) add them to `BuildPinned` and require a pin for every kind a step reads — sessions become reproducible,
existing sessions must be re-pinned (an explicit operator action) or refused; (b) pin them and grandfather existing
sessions with a debug warning — no re-pin, but old sessions stay unaccountable; (c) declare these kinds "live
configuration" in §18 and remove the pin requirement — simplest, but drops §15's replay guarantee for judging.
Consequence: whether a session's rule set can change mid-story.

**Q5 — Should Drama roles follow `RolePlayGeneration` when it is repointed?** `RolePlayGeneration` is now
`zai-org/GLM-5.3-Flash` while all five Drama rows remain `deepseek-flash` (seeded by copy, once). §19.1 says "the model
currently assigned to `RolePlayGeneration`". Options: (a) keep a one-time copy and amend the sentence to "the model
assigned at seed time" — per-role rows are independently tunable; (b) re-copy on every seeding run — Drama follows the
generation model, and a role can silently change under a session; (c) add an explicit "follow" flag per role.
Consequence: whether the engine's prose model can change without an operator touching Model Manager.

---

## 5. UNDETERMINED / not established

- **G2-2 (10 auto-play runs reach `Completed` through the `drama` harness)**: no `harness/*-drama` output exists and the
  drama harness command has left no journaled session on this machine (its working copy is disposable). The two live
  sessions prove the orchestrator runs 12 and 30 committed steps, not that the harness's 10-run loop completes. Evidence
  missing: one `drama --runs 10` report.
- **Whether the extraction adjudicator improves or degrades step quality**: no A/B evidence exists; of the 5 adjudication
  calls in `4b0f8da4`, one refused a `suspected` claim that the deterministic grounding had accepted (step 8) — the rest
  confirmed their claims.
- **Legacy per-role call attribution**: cannot be reconstructed from the report (cumulative list), only from a fresh
  legacy run with a per-run call log.

---

## 6. Notes for synthesis (cross-area)

- A8-01 and A8-02 overlap area 6 (verification/extraction); A8-06 overlaps area 1 (§7/§15 pinning). They are recorded
  here because they determine what the verifier's and extraction's output is allowed to do.
- Area 5 owns why the verifier prompt is the most expensive call; area 8 records only the cost.
- The extraction prompt's near-constant ~18.5k chars is mostly the 49-entry load-bearing fact-type catalog and the plan's
  checks — a static cost per step worth knowing before the catalog grows.
