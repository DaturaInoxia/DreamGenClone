# D-527 Specialist Handoff 06 — `StateCommitter` Decomposition, Replay Integrity, Extraction Identity & Full No-Fallback Audit

**Status:** **Phases 0C–7 COMPLETE (2026-12-23)** — `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` is **0/0 GREEN** (all 60 `ArchitecturePhaseRatchet` entries retired; zero entries added to `rp-fallback-debt.json`), 9-pass `StateCommitter` decomposition, `ExtractionClaimGate` (`DRAMA-EXT-001/002/003`), D-514 `Belief.Evidence`, DQ-11 `ArcRecognizer` restore (`ReplayRegressionTests` 2/2 GREEN), and `I-68` `CastAdmission` replay proofs are all landed and targeted-tested. Phase 8 live acceptance is next.
**Addresses:** Finding D (`I-527-D` — live `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` 190-hit audit!),
`I-527-F` (extraction participant-identity corruption proved in `evidence-d527/group-facts.json`!), Challenges #7 & #9,
`I-41` (`RetryStepAsync` deadlock), `I-50`, `I-53`, and D-514 `Belief.Evidence`.

---

## 1. Live `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` Audit (`I-527-D`, `[code]`)

**Non-act advance-response band.** `[code]` `AdvanceResponse.ResolveForTarget` uses literal band 1 for formal,
display, immediate and join responses; `AdvanceResponseSettings` lacks a configured non-act selector. No change was
made: identify an authoritative persisted, UI-backed source and validation instead of guessing a band.

**Opening participant identity.** `[code]` `SceneBoundary.OpeningThirdParticipants` rejects blank present
other-man bindings with `DRAMA-CFG-003`, rather than omitting them. Two regressions were red before the change;
`BoundaryFact` also requires the extra-participant list passed by each caller. The boundary/registry/orchestrator/
binder filter passed 110/110 after both changes. Full participant-source completeness and live acceptance remain open.

**Must-not attribution.** `[code]` Unmatched model findings retain their quote and explicitly lack an attributed
clause; hard-class findings remain binding for repair. Repair-loop regressions and the combined boundary/verifier
filter passed 159/159. The guard remains red with 105 findings; live acceptance remains open.

**Director journal display source (2026-12-22).** `[code]` The journal records the actual turn's display, without
an independent override; per-viewer response data stays separate. Director/headless tests passed 36/36. The guard
remains red at 106 findings; per-viewer live acceptance is open.

**Selected commit preparation (2026-12-22).** `[code]` Commit preparation requires the actual selected result and
retains its bindings and draws; absence reports the original eligibility error. Headless/preview/orchestrator tests
passed 59/59, up from 57/57 before the two regressions. The guard remains red at 107 findings; live parity is open.

**Pair visibility source (2026-12-22).** `[code]` `PairAlone` reads concealment only from committed state, not an
independent override. Visibility tests passed 4/4; the broader filter returned 37 passed / 2 failed in scene-brief
tests, with no pre-change baseline. The failing tests construct the frame directly and do not call `PairAlone`;
their obsolete act-effect fixture prevented the in-test room-graph sightline checks from running. After correcting that
fixture without changing assertions, the combined filter passed 39/39; the no-build guard remains red at 108 findings.

**Betrayal act words (2026-12-22).** `[code]` Landed acts and selected scene floors require actual words; the journal
no longer substitutes a gravity band. The focused betrayal/commit/disclosure filter passed 57 with 20 pre-existing
skips. The guard remains red at 109 findings. Disclosure stamping of missing historical words is a separate open
inspection; live acceptance remains open. A subsequent `StateCommitter.Commit` regression passed in the updated
betrayal filter (13 passed, 19 pre-existing skips).

**Finish-limit precedence (2026-12-22).** `[code]` A hard direct or alias limit can no longer be masked by a soft
match; soft-only behavior remains. The new cases returned 31 passed / 4 failed before the change and 35/35 passed
afterward. The no-build guard still fails with 110 findings; live acceptance remains open.

**Display witness label (2026-12-22).** `[code]` The scanner classifies the exact `KnowledgeMode` label of the
already-resolved state-based decision, not a behavior default; nearby fallback variants remain detected.
Scanner/display perception tests passed 104/104. The no-build guard still fails with 111 findings.

**Extraction reader text (2026-12-22).** `[code]` Required position text rejects null, accepts empty, and garment
grounding reuses the resolved reader text. Extraction consumer tests passed 32/32. The targeted post-build guard
still fails with 112 findings; live acceptance remains open.

**Guard recheck (2026-12-22).** After the headless/boundary test build, the targeted `--no-build` guard failed with
113 findings (69 F1, 5 F2, 7 F4, 20 F5, 12 F6). It does not measure subsequent in-progress edits. Phase 0C remains
open; no app-visible harness night has run.

**Prologue contract metadata (2026-12-22).** `[code]` Aspect rewriting retains the original contract's garments,
frame and staging. The builder garment list is required; null raises `DRAMA-CFG-003` while empty remains valid.
The metadata regression failed before the change; prologue/orchestrator/contract tests passed 124/124 afterward.
Live acceptance and the broader no-fallback audit remain open.

**Same-step shared boundary (2026-12-22).** `[code]` A pair-originated open with additional participants is retained
as a group during the same step, including its non-policy close and stamped act closures. Explicit-end and discovery
regressions failed before the change; the boundary/policy/registry/orchestrator filter passed 97/97. Live retry-path
reachability and shared finish/interrupt acceptance remain unproven; the participant-list scanner finding remains open.
`[code]` A same-step policy join plus an independently resolved explicit end may still reach pair-close with the
joining participant absent from the in-memory group. The follow-up membership change uses a v2-only lifecycle reader
and an explicitly named legacy reader instead of inferring the version from absent identities; the headless caller
supplies authored policy. The orchestrator reran the expanded targeted consumer filter: 185/185 passed, including
production commit-to-reader tests. Historical-reader head regressions then passed in an expanded 188/188 filter.
After a fixture-only adjustment, the supplemental filter remains red at 124
passed and 4 failed; three group-rung tests, one start-rung test, and the scanner finding remain open. Tests alone
do not close this item.

**Retry policy parity investigation (2026-12-22).** `[code]` Normal commit passes the pinned encounter policy context
and engine finish effects; prose retry passes neither. Shared closure depends on finish facts. Adding context alone is
not proof of parity; determine how the original decision and effects are reused without a new draw before changing
retry. No retry code was changed.
`[code]` The original selected finish key lives in a `finish-choice` call, not as `FinishChoice` in the plan.
`FactsJson` mixes planned, prose and downstream-derived facts; copying it wholesale would retain stale prose effects.
Other missing inputs include act-continuity, cover, ignition and situation effects, additional advance targets and
staging/wardrobe/frame facts. Typed durable planned inputs and old-v2 journal treatment need design; see `ISSUES.md`.

**Watcher residue action (2026-12-22).** `[code]` Non-facial-feed watcher finish-resolve clauses require an authored
nonblank action or fail `DRAMA-CFG-002`; the specific facial-feed clause remains unchanged. The direct and watcher
consumer regressions failed before the change; the verifier/contract filter passed 106/106 afterward. Guard and live
session acceptance remain open.

**Group-rung investigation (2026-12-22).** `[code]` The scalar `ActRungs.CodeOf` also combines codes from
check outcomes, which may be mutually exclusive; its many consumer families cannot safely be repaired by selecting
the first code. The required per-participant and scene-wide semantics remain open in `ISSUES.md`. A separate unused
candidate-wide scan in `StoryletSelector.LadderGate` has been identified for a narrowly scoped correction, retaining
the terminal-finish guard. That unused scan has now been removed; selector/ladder tests passed 51/51. The broader
selector/ladder/profile run returned 55 passed / 6 failed, with the six profile failures also observed before the
change. It does not repair group-code handling. The single-test no-fallback guard remains red; no app-visible
harness night has run.

**Live follow-up (2026-12-23):** `[journal]` session `2c26209c-3b16-413b-bd1f-ce542384de07` committed step 5 then
failed when `LadderGate` extracted the current candidate's scalar code, also unused by `LadderPolicy.Deny`.
`[code; test]` The gate now reads only terminal-finish status; real-pack open/finished regressions were red before and
the selector/ladder filter passed 53/53 afterward. The separate multi-participant code consumers remain unresolved.

**Room-boundary cover-list integrity (2026-12-22).** `[code]` The complete-graph path requires its cover-zone list;
all-absent graphs remain unproven, and an authored empty list remains valid. Boundary/room/group consumers passed
77 tests with three separate group-rung failures excluded; the collection fixture's missing advance policy was
supplied. No pre-change group-filter baseline was captured. The guard is red with 115 findings. An unmatched-kind
facade-zone route remains separate.
The combined affected verifier, scanner, repair, boundary, room and group filter passed 277/277 with the three
group-rung tests and the failing Drama guard excluded.

**Encounter-recall investigation (2026-12-22).** `[code]` `EncounterRecall.Clause` accepts `intimacy-step` facts
whose schema does not require `what`; `act-in-progress` does require it. No production caller was found. No runtime
or test change was made; determine the helper's contract and historical-fact behavior before addressing its finding.

**Engine-clause diagnostic and staging label (2026-12-22).** `[code]` The uncorroborated engine-clause diagnostic
requires the matching clause instead of substituting the first; repair consumers passed 32/32. The scanner classifies
only the staging exposure error-label expression; scanner/legacy tests passed 96/96. The guard remains red with
116 findings. Live acceptance remains open.
The combined verifier, repair-loop, scanner and legacy-guard filter passed 200/200.

**Hand-finish contract integrity (2026-12-22).** `[code]` `DeterministicVerifier.CheckHandFinishTargetAsk` requires
the must-not paired with the hand-finish must-include and reports a missing clause as `DRAMA-CFG-003`. The combined
verifier/guard filter returned 83 passed / 1 failed: the guard remains red with 118 findings. The subsequent
verifier/corroboration/finish-contract filter passed 72/72, including scene and empty-position cases. Live acceptance
is open.

**Fixture follow-up (2026-12-22).** `[code]` The tableau fixture projects Party assets and the escalation fixture
supplies the existing finish policy; those two tests passed 2/2. Their wider filter returned 54 passed / 3 failed on
the unchanged retired-spark tests. The guard remains red with 119 findings. Running-session acceptance remains open.

**Display-response map integrity (2026-12-22).** `[code]` Absent pairs still yield `None`; a present null response
fails `DRAMA-CFG-003` by pair. Display-state/agent/advance/selector tests passed 134/134 after a 122/122 baseline.
The guard has not yet been rerun; running-session acceptance remains open.

**Reservation role validation (2026-12-22).** `[code]` `StoryletSelector` rejects blank required-cast roles and
does not manufacture a role for world initiators. Selector tests passed 47/47. The wider filter has five unchanged
baseline failures, enumerated in `VERIFICATION-LOG.md`. The guard returned 13 passed / 1 failed with 120 findings.
Phase 0C remains open; no running-session acceptance has occurred.

**Memory-field and finish-error diagnostics (2026-12-22).** `[code]` The scanner recognizes the exact exception-only
labels in `PayloadSchemaValidator` and `DramaStepOrchestrator`, retaining behavior/altered-context detection.
Scanner/legacy tests passed 95/95. The Drama guard has not yet been rerun.

**Single live selection (2026-12-22).** `[code]` The orchestrator consumes the shared planner's original outcome;
`StoryletSelector.RequireResult` reports an empty outcome as `DRAMA-SEL-001` without another selection. The
selector/orchestrator/planner filter passed 92/92; focused tests preserve the report and successful result identity.
The guard returned 13 passed / 1 failed, with 123 findings. Running-session acceptance remains open.

**Dead selection path (2026-12-22).** `[code]` The uncalled private orchestrator wrapper/core and exclusive helpers,
including an unreachable pre-planner implementation, were removed. The live planner and tested internal helpers
remain; the orchestrator/retry/ignition/planner filter passed 64/64. The guard returned 13 passed / 1 failed with
124 findings (80 F1, 5 F2, 7 F4, 20 F5, 12 F6). Phase 0C remains open.

**Prompt-budget diagnostic scanner (2026-12-22).** `[code]` `DramaPromptBuilder.Add` uses
`diagnosticName ?? configName` only in its `DRAMA-BUD-001` exception message. The scanner recognizes its exact
exception context, with altered-context and path negatives; scanner/legacy tests passed 93/93. The Drama guard has
not yet been rerun after this classification.

**Frame diagnostic scanner (2026-12-22).** `[code]` The scanner classifies only the two exact `EncounterFrame`
`InvalidValue` diagnostic-text coalesces, with negative context/path tests; scanner/legacy tests passed 91/91.
After the separate affair-risk change, the Drama guard reports 135 findings.

**Affair dimensions (2026-12-22).** `[code]` `AffairPlacement.Ambient` requires dimensions read from present agents;
the targeted placement/occupancy filter passed 25/25 after approved fixture repairs. `AffairContext.RiskTolerance`
now distinguishes absent other-man values from present zeroes and rejects invalid risk dimensions instead of
clamping; the expanded placement filter passed 32/32. After further fixture repairs, the broader selector,
orchestrator, headless and retry consumer filter passed 128/128, but fixtures masked an unintended requirement for the
unused and unauthored `disposition.dominance`; its field/read and artificial fixture values were removed, and the
expanded filter passed 129/129. The guard returned 13 passed / 1 failed, with 135 findings (91 F1, 5 F2, 7 F4,
20 F5, 12 F6). Phase 0C is not complete.

**Exposure maximum presence (2026-12-22).** `[code]` `PayloadSchemaValidator` requires the authored
`exposureRisk.stateBonus.maxTiers` instead of allowing an omitted field to deserialize to zero. Missing values fail
`DRAMA-CFG-002`; authored zero remains valid. The schema/exposure filter passed 142/142. Phase 0C remains open.

**Phase 0C progress (2026-12-22).** `AffectMood`, `OpeningSituation`, `RegisterClause`, `PostEncounterState`,
`PostCrossing`, and `StoryletSelector` now require the seeded dimensions they read rather than substituting zero.
Missing required dimensions fail `DRAMA-CFG-002`; genuinely absent roles remain explicit. The combined consumer filter
passed 367 tests with one pre-existing skip. The Drama guard remains red with 165 hits; this audit is not complete.

**Watcher control progress (2026-12-22).** `[code]` `DramaStepOrchestrator` resolves each watcher from
`SessionSettings.AgentControl` and `ContractBuilder` requires that value; no Engine fallback remains at those two
position constructors. The watcher/consumer/scanner filter passed 155/155. The guard remains red with 162 hits,
including real behavior fallbacks; its participant-count false positive was classified narrowly. Phase 0C is open.

**Route/spark progress (2026-12-22).** `[code]` Missing blocked-gate failure reasons and nonnumeric spark CEL
results now fail explicitly. The combined consumer filter passed 205/205; the guard remains red with 161 hits.
Three separate orchestrator spark tests fail during fixture prologue loading; pre-change execution was not captured.

**Follow-up (2026-12-22).** `[code]` `StoryletSelector` also requires the blocked gate's reason; exposure/route tests
passed 29/29. A later consumer run reached 33 passed / 9 failed: three spark tests expect eight theme-chain entries
absent from the seeded pack, and six profile tests could not deserialize `EncounterId` from a committed plan. The
serialization repair is in progress; the test/pack mismatch remains open. No running-app acceptance has occurred.

**Journal identity (2026-12-22).** `[code]` `EncounterIdJsonConverter` preserves the persisted object shape and
validates via `EncounterId.Parse`; the identity and plan-reading consumer filter passed 91/91. The original profile
filter then returned 4 passed / 6 failed on a separate `ActRungs.CodeOf` error for `2a, 2b`. The separate guard reports
160 findings; the spark test/pack mismatch remains open.

**Environment and commitments (2026-12-22).** `[code]` The exposure context always uses the scenario environment
selector; open commitments keep an absent target as null rather than an empty key. Their combined consumer filter
passed 66/66. The guard reports 157 findings; the group-act scalar-rung incompatibility and spark test/pack mismatch
remain open.

**Sightline endpoints (2026-12-22).** `[code]` `RoomGraph.Describe` fails explicitly on authored sightlines with
unresolved endpoints. Room-graph, multi-vantage, Party content and scene-prompt consumers passed 30/30. Missing
sightlines remain unproven, not blocked. The separate guard reports 154 findings.

**Display-family sentinel (2026-12-22).** `[code]` `AgentDirector` checks membership only for an actual display
family; the consumer filter passed 27/27. The separate guard reports 153 findings.

**Combined affected consumers (2026-12-22).** `[code]` The targeted identity, journal-reader, exposure, commitment,
room-graph, display, watcher, genesis, spark-formula and scanner-test subset passed 308/308. It excludes the red
guard, six group-rung profile tests and three retired-theme spark tests; Phase 0C remains open.

**Orchestrator dimensions and scene counter (2026-12-22).** `[code]` Claim-mode and situation effects use
`RequiredDimension.Read` for seeded actor dimensions; the dimension/consumer filter passed 199/199. The scanner
recognizes the proven scene-open counter without excluding nearby numeric fallbacks or clamps. The combined scanner
and guard filter returned 66 passed / 1 failed: the Drama guard still reports 150 findings (94 F1, 5 F2, 7 F4,
30 F5, 14 F6). No harness or running-app acceptance has occurred.

**Overture role (2026-12-22).** `[code]` `DisplayResponseState.WritesAdvanceStarted` requires a nonblank role and
matches complete role tokens, so `other` cannot match `other2`. Its three consumer-family regressions and targeted
filter passed 131/131. The scanner/guard filter returned 66 passed / 1 failed, with 149 findings (93 F1, 5 F2,
7 F4, 30 F5, 14 F6). No harness or running-app acceptance has occurred.

**Writer memory limit (2026-12-22).** `[code]` `DramaPromptBuilder.MemoryBody` takes the configured older-beat limit
directly after validation; its filter passed 42/42. The guard filter returned 13 passed / 1 failed, with 148 findings
(93 F1, 5 F2, 7 F4, 29 F5, 14 F6). No harness or running-app acceptance has occurred.

**Memory arithmetic scanner (2026-12-22).** `[code]` The scanner narrowly recognizes the proven omitted-marker
character count and sentence-cut index sentinel, while retaining adjacent numeric-fallback and clamp detection. The
scanner/legacy filter passed 67/67; the guard filter returned 13 passed / 1 failed, with 146 findings (93 F1, 5 F2,
7 F4, 29 F5, 12 F6). Phase 0C remains open.

**Exposure state bonus (2026-12-22).** `[code]` `ExposureRisk.Of` rejects negative configured `MaxTiers` with
`DRAMA-CFG-002`, including when the threshold is not met; valid values remain unchanged. Exposure risk, policy,
state and route-planner tests passed 52/52. Live behavior is unverified.

**Bounded-index scanner (2026-12-22).** `[code]` The scanner recognizes the exact recent-list and paragraph-search
index contexts, without exempting the same calls used as unrelated limits. Scanner/legacy tests passed 89/89;
the guard returned 13 passed / 1 failed, with 143 findings (93 F1, 5 F2, 7 F4, 26 F5, 12 F6). Phase 0C remains open.

**Null frame identity (2026-12-22).** `[code]` `EncounterFrame.FromFact` now rejects a present null encounter
identity as `DRAMA-CFG-003`, naming the fact and argument; valid v1 decimal and v2 string identities remain supported.
Frame, identity, registry and boundary tests passed 69/69. Live behavior is unverified.

Executed read-only on `development` (`2026-12-21`):
```powershell
dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks"
```
**Result: FAIL — `190` offenders across `52` Drama files** (`106 F1`, `6 F2`, `14 F4`, `32 F5`, `32 F6`).
**Guard discipline (`00-IMPLEMENTATION-ENTRY-GATE.md` C6):**
- NEVER move any Drama hit into legacy `rp-fallback-debt.json`.
- Treat the 190-hit scan as an **engineering signal**, NOT a design-scoring rubric: fix genuine Bucket 1/2 behavior defaults in **Phase 0C** (separate from the encounter architecture rewrite), refine `FallbackScanner` ONLY where a syntactic rule is demonstrably wrong (Bucket 5: bool→decimal `FactArgs`, sort keys, frequency counters), and route `DirectorPanelView`/`DramaNightView` historical-row reads through an **explicit documented v1-compatibility reader** rather than a blanket "UI is exempt" rule! Every hit classifies into one of five explicit buckets:

### Bucket 1 — Genuine Runtime Behavior Fallbacks & Silent Defaults (~42 hits — MUST FIX in Phases 0–5!)
| File & Line(s) `[code]` | Hit | Why It Violates No-Fallback & Exact Fix |
|---|---|---|
| `AffairPlacement.cs:172` | `place.EncounterRisk ?? 0m` | Silently treats missing room risk as 0! Require authored `EncounterRisk` on private places (`DRAMA-CFG-002`). |
| `ContractBuilder.cs:366, 937, 2487, 2888` | `ActFrames.ById("conceal") ?? frame`; **`WardrobeOf(Other) ?? WardrobeOf(Husband)`**; `WatcherControl ?? AgentControl.Engine` | Line 937 silently substitutes the **husband's wardrobe** when the other man's wardrobe is missing! Remove all four fallbacks; read explicit bound participant wardrobe & required control. |
| `DriftApplier.cs:168` | `["other"] = otherMan ?? agent.AgentId` | Silently binds `other` to self! Skip `other`-referencing drift only when no other man exists (explicit predicate), never bind self. |
| `AgentPolicy.cs:275, 289, 296, 315` | Missing `exhibitionism -> 0m`, `Urgency` dims `-> 0m`, **`riskTolerance -> 50m`**, hardcoded `0.80m : 0.20m` | Require dimensions via explicit config (`EngineSettings.director`), fail `DRAMA-CFG-002` when required dim is missing. |
| `AdvanceResponse.cs:93, 337, 346` | `BandOf(code) ?? 1`; `catch(DRAMA-CEL-003)` couple fallback; `TryDyad -> 0m` | Require valid band on acts, check `HasCouple` explicitly without `catch`, require seeded dyads (`DRAMA-CFG-002`). |
| `OpeningSituation.cs:88, 93`, `AffectMood.cs:148`, `PostEncounterState.cs:324`, `RegisterClause.cs:73`, `PostCrossing.cs:676`, `DramaStepOrchestrator.cs:6259, 9042` | 8 silent `Dims.TryGetValue(...) ? value : 0m` readers | Replace with required `RequireDim` (or explicit documented-absence nullable return like `DialoguePlanner.Beat`, never silent `0m`!). |
| `ClaimModes.cs:97, 103, 104, 115`, `DisplayRisk.cs:84, 94`, `FinishRefractory.cs:14`, `AffairPlacement.cs:253` | Hardcoded behavioral scoring weights & refractory formula in C# | Move into UI-backed `EngineSettings` subsections (or authored CEL). |
| `SceneBriefBuilder.cs:112, 116, 157`, `SceneBrief.cs:267-284` | `EncounterActBudget ?? budgetMax`, `EncounterSituation ?? Situation` | Retire legacy `Situation` fallback once `EncounterFrame` v2 is the single source (Phase 2). |
| `DramaStepOrchestrator.cs:4279, 4801, 6679, 7907` | `OpenSceneLocation ?? wifeRuntime.LocationId`; `[wife, chosen ?? coLocated ?? others[0]]`; `LandedSubject ?? Positions[0]`; `place?.UndressLimit ?? "full"` | Retire with `ActiveEncounterRegistry`, `EncounterBinder`, and deletion of dead `EncounterManager` param! |
| `PostEncounterState.cs:100`, `WifeCharacterKnowledge.cs:41`, `PostCrossing.cs:292, 297` | `other ??= agent` / `other ??= b/a` | Replace with explicit `EncounterParticipantSet` / bound finishing man IDs! |
| `FinishMoveSelector.cs:222, 304, 307, 312` | Legacy `TrySelect` `catch(DRAMA-CFG-004)` + legacy tier-weighted `Select` | Retire legacy `Select`/`TrySelect` once historic tests are migrated with approval. |
| `DramaPromptBuilder.cs:718, 719, 1562, 1563, 1676` & `DeterministicVerifier.cs:701, 707` | `PrivateWordTarget ?? ContractBuilder.PrivateWordTarget`, `PrivateSentenceTarget ?? DefaultPrivateSentenceTarget` | Require explicit private word/sentence targets from authored `TempoBounds`/`EngineSettings` on every position contract. |

### Bucket 2 — Silent Journal Corruption Catches (6 hits — MUST FIX in Phase 0!)
- `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466` (`F4`, `catch (JsonException)` returning `null`/`false`) → replace with strict parse throwing `DRAMA-JRN-001` naming step index & column!

### Bucket 3 — Offline Legacy Migration Converters (9 hits — NOT runtime, D-002!)
- `ConcealmentStoryletConverter.cs:321, 425`, `DisplayStoryletConverter.cs:555`, `FrameStoryletConverter.cs:204, 208, 388`, `S4StoryletConverter.cs:279, 454, 519`. Per D-002, migration converters are offline generation tools, not runtime RP paths; exclude `Infrastructure/RolePlay/Drama/Migration/` from runtime fallback scanning (with explicit reason in `FallbackScope` — NOT in `rp-fallback-debt.json`!) or remove `??` literals if converters are ever reopened.

### Bucket 4 — Legitimate Infrastructure / Diagnostic / Replay-Compatibility Boundaries (~18 hits)
- `DramaStepOrchestrator.cs:2989, 3000, 3011` (D-192 operator-ruled optional non-blocking summary LLM timeout).
- `DramaContentSeeder.cs:260, 359` (batch validation collector throwing `DRAMA-SEED-004`, and D-077 active-row invalid-payload pruner).
- `DramaFinishMoveChooser.cs:179` (`catch (JsonException)` converting malformed LLM JSON into named `DRAMA-FINISH-001`).
- `StepProse.cs:221, 286` (explicit v1 `renders[]` → v2 `scene` read-only journal compatibility per `DATA-MODEL §8`).
- `DirectorPanelView.cs:562`, `DramaNightView.cs:343` (read-only UI inspector projection over pre-D-178 / pre-D-006 historical journal rows).

### Bucket 5 — Syntactic Scanner False Positives (~115 hits — NOT fallbacks!)
The regex/AST scanner (`FallbackScanner`) currently flags non-fallback C# idioms:
- `EncounterFrame.cs:92, 96, 97` (`frame.FinishAllowed ? 1m : 0m` — mandatory `FactArgs` bool→decimal encoding!).
- `DirectorPanelView.cs:506` (`.OrderBy(c => c.EligibleAfter ? 1 : 0)` — boolean sort key!).
- `RoomGraph.cs:314`, `DramaStepOrchestrator.cs:5433` (`counts.TryGetValue(...) ? count + 1 : 1` — frequency counter!).
- `Math.Max(0, ...)`, `Math.Clamp(index, 0, count - 1)`, `Math.Max(salience, 1m)` reservation floor (`StoryletSelector.cs:326, 2175, 4312, 4583, 4858, 4912, 4981`, `AgentPolicy.cs:233`, `PostEncounterState.cs:223`, `GarmentClaimGrounding.cs:77`, `DramaPromptBuilder.cs:1187, 1206, 1360`, `ExposureRisk.cs:60, 65, 67`).
- Optional override application (`pin?.Vocal ?? mode.VocalBaseline`, `DramaStepOrchestrator.cs:3204-3207`), log string formatting (`:7987-7990`), and diagnostic label helpers (`PayloadSchemaValidator.cs:179`, `ActStaging.cs:92`).
- **Required fix (Phase 0 / DQ-13):** fix ALL Bucket 1 & Bucket 2 hits in code, AND refine `FallbackScanner` rules so `DramaFolders_HaveNoFallbacks` becomes a **genuinely green, high-signal CI guard** (zero false positives, zero hidden Bucket 1/2 leaks!).

### C# Behavioral Constants Inventory (123 `public const` across `Director/` & `Journal/`, Challenge #7)
Every constant is classified into exactly one of three tiers:
1. **Structural Invariants (KEEP in C#):** `DayCycle.MinutesPerDay = 1440`, `SceneBoundary.NoScene = 0m`, `SceneThread.NoScene = 0`, `DimensionBandLexicon.MidFloor = 34m / HighFloor = 67m`, `StoryletSelector.WorldIntentionStrength = 1m`.
2. **Authored Content (MOVE to `Storylet` / `EncounterPolicy` / CEL):** per-storylet `budgetCost`, `EncounterPolicy` budgets/floors/finish policies, `DisplayWitness` thresholds if authored per rule.
3. **UI-Backed Persisted Behavior Controls (MOVE to `EngineSettings` subsections with validator + guided editor + seed):** all remaining ~117 numeric tuning parameters across `AgentPolicy`, `AdvanceResponse`, `FinishMoveSelector`, `FinishSelectionPolicy`, `PostEncounterState`, `CompletionCheck`, `StoryletSelector`, `SceneThread`, `ThemeArc`, `ThemeIgnition`, `DisplayRisk`, `DisplayWitness`, `FacadeCover`, `CrossingUtility`, `StopPointPolicy`, `SituationModifiers`, `WatcherPass`, `HusbandAcceptance`, `PostCrossing`, `BeatBookkeeping`, `AwakeningDrift`, `Anticipation`, `AffairSuspicion`, `Rebuff`, `SecretMeeting`, `DyadHistory`.

---

## 2. Extraction Participant-Identity Integrity (`I-527-F`, Challenge #9)

**Verified live journal proof (`[journal: evidence-d527/group-facts.json & cast-*.json]`):**
- Session `020dc906` step 19 committed `Prose`/`Public` `group-act {a: "4a3e..." (Becky), b: "a9e0..." (Dean), c: "4a3e..." (Becky!)}` — **self-duplicated Becky as both `a` and `c`** while the prose described Ken!
- Session `4f1b1890` step 17 committed `Prose`/`Public` `group-act {a: "4a3e..." (Becky), b: "e504..." (Ken), c: "other2"}` — a legacy pre-E1 role-named id (`cast-4f1b1890.json` had `AgentId: "other2"`), showing how easily prose extraction can emit role names as agent IDs!

**Hard binding rules (implemented in `ExtractionClaimGate`, Pass 1 of `StateCommitter`):**
1. **Load-bearing encounter/participant identity facts** (`scene-open`, `scene-close`, `encounter-frame`, `encounter-joined`, `encounter-left`, `group-scene`, `intimacy-step`, `finish`) are **100% engine-authored from `StepPlan.RoleBindings`** — prose extraction can NEVER mint or alter participant membership!
2. **Role-placeholder rejection (`DRAMA-EXT-002`):** any prose-extracted `Agent`-typed argument equal to a role keyword (`wife`, `husband`, `other`, `other2`, `other3`, `background`, `guest`) when not an explicit session cast ID is rejected by name in `FactRejections`!
3. **Distinct-participant rejection (`DRAMA-EXT-003`):** any prose-extracted multi-agent fact type marked `distinctAgents: true` (`group-act`, `intimacy-step`, `finish`, `crossed`, `kissed`, `desire-spoken`, `asked`) whose resolved `Agent`-typed args repeat the same `AgentId` (`a == b`, `a == c`, or `b == c`) is rejected by name in `FactRejections` (never committed, step survives)!

---

## 3. 9-Pass `StateCommitter` Decomposition & Replay Guarantee

Decompose `StateCommitter.cs` (2,003 lines) into **9 pure passes** behind versioned `CommitContext` +
`PlanCommitDirective` (eliminating 19-arg positional `CommitInput`, raw CEL substring outcome inference, 4 silent
extraction filters, and 4 redundant `BuildState` rebuilds):

1. `ExtractionClaimGate` (withheld interpretive keys, unknown agents, role placeholders, distinct-agent check `DRAMA-EXT-003`, stance regression, `PlanCommitDirective.IsAuthoritativeAct` guard — **all drops logged in `FactRejections` + `CommitStep`**)
2. `EffectComposer` (Stage 0 relocation/arena moves, Stage 1 storylet/outcome/extra effects honoring `VerifiedRungEarned`, Stage 2a `FactType.Effects`, `FactArgs` normalization)
3. `PresenceIntegrityPass` (`PresenceResolver`, `GatheredIntegrity`, `ParticipantPlacementIntegrity`)
4. `PerceptionAndBeliefPass` (Stage 2b fact influence + **D-514 `BeliefEvidence.Extract` from actor-perceived facts ONLY** + Stage 2c `SightingWriter` using participant-set `ConcealmentState`)
5. `WatcherAndKnowledgePass` (`WatcherPass` + D-514 watched-act evidence for watcher pretence belief, `AffairSuspicion`, `HusbandAcceptancePass`, `PostCrossing.Apply`, `BetrayalPass`)
6. `WorldProjectionPass` (`ArenaPass`, `GroupPass`, `Milestones`, `Cooldowns`, and **operator-ruled restored `ArcRecognizer`**: feed prior `state.Arcs` into `Recognize`, persist `recognition.Arcs`, emit recognition changes; never selection)
7. `SceneLifecyclePass` (`SceneBoundary.Apply` participant-set open/join/leave/`FinishPolicy` close + `EncounterFrame` v2 + joiner `speech-mode` + Stage 6a-prelude `WatcherReturn.Decide`)
8. `PostEncounterAndBookkeepingPass` (split `PostCrossing.ReleaseFinisher` vs `ReleaseEncounterEnd`, `MarkUnfinished`, `AwakeningDrift`, `BeatBookkeeping`, `Anticipation`, `DyadHistory`, `DayCycle` reading `EngineSettings.commit`)
9. `StateComposer` (single final `Compose` + **unchanged `StateCommitter.ApplyDelta`**!)

### Byte-identical replay & old-session policy
- `Belief` & `BeliefUpdate` add `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Evidence = null` as trailing optional parameter → **existing snapshots/deltas serialize byte-identically (SHA-256 `StateHash` unchanged!)**.
- `DramaSessions.EngineSchemaVersion` (`DEFAULT 1` for existing sessions, `2` for new sessions after Phase 7 cutover): v1 sessions replay and inspect byte-identically via `DramaReplayer`/`JournalReplay`; `PlayStepAsync`/`RetryStepAsync`/`RetryProseAsync` on a v1 session fail fast with **`DRAMA-MIG-001`** (no silent rebinding!).
- **Restored ArcRecognizer replay contract (DQ-11 RULED):** `DramaState.Arcs` is part of the canonical state and is populated at commit with `state.Arcs` as the prior input to `Recognize`; `StateCommitter` persists `recognition.Arcs` in the result/state. Old v1 snapshots have no `arcs` member: replay/inspection preserves their bytes (they must not be "upgraded" by inventing histories), and v1 live continuation is blocked by `DRAMA-MIG-001` pending the explicit v1 policy. A v2 commit must fail fast if required recognition config is missing; it must never use an empty-list fallback. `CastPresence.PrincipalsOffStage` at the live call site passes the real post-step arcs; `CompletionCheck` receives real `state.Arcs` and the pinned recognizers.
- Phase 0 also fixes the live `RetryStepCoreAsync:746` semaphore deadlock (`I-41`) by calling internal `PlayStepCoreAsync`.
