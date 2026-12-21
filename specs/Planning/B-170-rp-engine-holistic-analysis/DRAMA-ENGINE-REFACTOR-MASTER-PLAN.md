# Drama Engine refactor — master implementation plan (D-527, lead-architect review)

**Status:** **PROPOSED — awaiting operator rulings on Decision Queue §10.** No runtime code, content, pack, migration,
database, publish, or configuration change is authorised by this document.
**Reviewed:** 2026-12-21 (lead-architect whole-engine review of the earlier D-527 draft, verified directly against the
`development` tree at commit `30770be4` / pack `drama-core@1.9.178`, 961 entries). `[code]`
**Tree note:** the previously dirty working tree referenced by the earlier draft (including D-500..D-526 and
`StateCommitter.cs`) was committed in `4fc35fa5` ("D-527 Plan"), merged via PR #1 (`b6c588a5`), and updated in
`30770be4`; the working tree at review time is clean on `development`. `[code: git status / git log]`

**Planning unit:** this is the **single, implementation-ready master architecture and execution plan for the whole Drama
Engine**, not only an encounter refactor and not only a multi-other-man feature. It covers all 14 architectural areas:
1. subsystem ownership; 2. actors/personas/genesis/state/dyads/beliefs/knowledge; 3. CEL/facts/deltas/RNG/journal/replay;
4. encounter identity/axes/participants/frame/budget/finish/resolve/return/post-encounter; 5. world/location/time/wardrobe/
watchers/display/facades/exposure/cover; 6. selector/policy/director/manager/phase/intent/scheduler/reservations;
7. advance/response/consent/compromise/defer/display-response; 8. dynamic binding & content/migration catalogs;
9. prompts/ActorView/memory/beliefs/speech/contract/staging/extraction; 10. verification/repair/reconciliation;
11. `StateCommitter` decomposition; 12. session creation/UI/editors/inspector/persistence/projection/images/DbQuery/headless;
13. test coverage, pre-existing reds/skips, and false-confidence remediation; 14. non-regression guarantees.

Every factual claim in this plan is tagged `[code]`, `[journal]`, or `[inference]` per `DECISIONS.md` D-001 and
`AGENTS.md`.

---

## 1. Authority order and contradictory-document audit

When documents disagree, follow this strict authority order rather than flattening superseded text into false consensus:

| Priority | Authority | Role |
|---:|---|---|
| 1 | [DRAMA-ENGINE-INTENT.md](./DRAMA-ENGINE-INTENT.md) | Canonical north star (genre, encounter goal, state-opened act menu, manager pick is law, gates are routes, display ≠ encounter act). |
| 2 | [DECISIONS.md](../../../DECISIONS.md) | Append-only operator rulings; newer D-nnn supersedes older D-nnn when marked (D-462/D-518 supersede ladder ordering; D-508/D-516/D-520 supersede D-447 display acceptance; D-513 supersedes D-446 linear band floors; D-525 amends D-512 speech; D-526 reverts watch-stance occlusion). |
| 3 | [drama-engine.instructions.md](../../../.github/instructions/drama-engine.instructions.md) & [roleplay-engine-no-fallback.instructions.md](../../../.github/instructions/roleplay-engine-no-fallback.instructions.md) | Binding invariants I-01..I-19, anti-drift P1..P9, strict no-fallback / UI-backed config contract. |
| 4 | [ARCHITECTURE-V2.md](./ARCHITECTURE-V2.md) & [DATA-MODEL.md](./DATA-MODEL.md) | Structural contracts (pure Domain, CEL, journal, ActorView, channel scoping, compatibility projection, guided editors, replay, genesis). Superseded on specific encounter mechanics only where later operator rulings in `DECISIONS.md` explicitly amend them. |
| 5 | **This plan (`DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md`, D-527)** + companion [ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md](./ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md) | **PROPOSED** target architecture; becomes binding only after operator rulings on §10 and an explicit per-phase **go**. |
| 6 | Current-code reference & active handoffs ([ENCOUNTER-ENGINE-REFERENCE.md](./ENCOUNTER-ENGINE-REFERENCE.md), [D500-PER-CHARACTER-MEMORY-HANDOFF.md](./D500-PER-CHARACTER-MEMORY-HANDOFF.md), [D514-BELIEF-EVIDENCE-PLAN.md](./D514-BELIEF-EVIDENCE-PLAN.md), [D446-ADVANCE-RESPONSE-PLAN.md](./D446-ADVANCE-RESPONSE-PLAN.md) §16–§22) | Current implementation truth until superseded by approved D-527 slices; a live session journal always beats a stale reference doc. |
| 7 | Index & ledgers ([HOLISTIC-STATE-2026-11-29.md](./HOLISTIC-STATE-2026-11-29.md), [DRAMA-BACKLOG.md](./DRAMA-BACKLOG.md), [ISSUES.md](./ISSUES.md), [VERIFICATION-LOG.md](./VERIFICATION-LOG.md)) | Indexes and audit records — never cited as specification or proof. |

### Contradictory / superseded documents that must NOT be treated as current consensus

| Document / Section | Conflict with current rulings or code | Status |
|---|---|---|
| [TARGET-MODEL.md](./TARGET-MODEL.md) §10/§12 | Calls for replacing storylets with a flat "situation library" and retiring pinned sessions; live engine pins catalog versions (`DramaSessions.PinnedCatalogJson`) and uses versioned `Storylet` catalogs (`ARCHITECTURE-V2`, `DATA-MODEL`). `[code: DramaStepCatalog.cs]` | Historical north-star draft; `DRAMA-ENGINE-INTENT.md` supersedes it as north star. |
| [ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md](./ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md) §2B.1 / §5.5 / §13.13 | §2B.1 specifies a session/scenario-authored `budgetPolicyId` selector, but code shipped static `ActBudgetPolicyPacket.DefaultSelector` `[code: ActBudgetPolicyTable.cs:148]`; §13.13 documents `StartRungRanking`, which D-462 deleted `[code: StoryletSelector.cs:1456]`; §2B.3 specifies live-kind `ActsLandedInKind` against frozen `frame.ActBudget`, which creates the live-vs-frozen disagreement proved in §3. | Historical for S1–S4; superseded by D-527 once approved. |
| [ENCOUNTER-ENGINE-REFERENCE.md](./ENCOUNTER-ENGINE-REFERENCE.md) §4–§5.5 | §5.2/§5.5 still describe `LadderPolicy` `ladder:down`/`ladder:repeat`/`ladder:at-top` and `StartRungRanking` (both removed by D-462), and §13 still mentions D-379 S2/S3/S4 as unstarted despite top-of-file override banners. `[code: LadderPolicy.cs; StoryletSelector.cs]` | Needs section-level refresh as D-527 phases land. |
| [SECOND-OTHER-MAN-DESIGN.md](./SECOND-OTHER-MAN-DESIGN.md) §1/§3/§6/§7 | Assumes "new opportunities limited to competition/rivalry" and "single-man families forbid two men in the room"; superseded by the operator's 2026-12-21 requirement supporting 1–N other men including **simultaneous shared encounters**. | Historical M1/M2 analysis; superseded by D-527 for shared encounters. |
| [D442-PRE-ENCOUNTER-REFACTOR.md](./D442-PRE-ENCOUNTER-REFACTOR.md) | Marked "back to discovery"; its universal A+B `PreEncounterGate` was deleted in D-447 and replaced by D-446/D-508/D-513 (`AcceptedAdvanceGate` + `AdvanceResponse` + `DisplayResponseState`). Its 1c–1g combined making-out beat granularity and shared `content:pre` group remain **unresolved open design items** (tracked separately, not silently merged into D-527). `[code: AcceptedAdvanceGate.cs]` | Discovery note; partial slices superseded by D-446/D-508/D-513. |
| [D446-ADVANCE-RESPONSE-PLAN.md](./D446-ADVANCE-RESPONSE-PLAN.md) §16 vs §21–§22 | §16 describes clamped willingness, linear `0.15`/band `BandStep`, and display acceptance; §21 (D-508) and §22 (D-513) supersede those with display-response debt, raw uncapped willingness, and `EngineSettings.advanceResponse.bands`. `[code: AdvanceResponse.cs:167-230]` | Read §21–§22 as authoritative. |
| [DATA-MODEL.md](./DATA-MODEL.md) §6.1 (`DramaState.arcs`) | Lists `arcs: ArcInstance[]` on `DramaState`; live `DramaState` removed `Arcs` and `StateCommitter.CommitCore` returns `[]` for `CommitResult.Arcs` `[code: DramaState.cs:35-48; StateCommitter.cs:1368]` (leaving 14 skipped arc-removal tests `[code: grep Skip =]`). | Drift documented in `ISSUES.md` (I-49); reconcile explicitly. |
| [HOLISTIC-STATE-2026-11-29.md](./HOLISTIC-STATE-2026-11-29.md) §1/§6/§7 | §1 still says "the act chain — the sex-ladder — has never worked" and §6.1 still validates "strictly increasing rung codes, no repeat" (superseded by D-462/D-518). Also contains UTF-8 mojibake in older paragraphs. | Snapshot index; re-stamped in §2 and D-527 addendum. |

---

## 2. Whole-engine current architecture and subsystem owner map `[code]`

The Drama Engine spans four application layers plus DbQuery, SessionHarness, and the 961-entry content pack
(`drama-core@1.9.178`, `content/drama/pack.json`): 254 Domain files, 12 Application ports, 84 Infrastructure files
(67 migration converters, 10 LLM adapters/templates, 5 SQLite stores, 1 pack format, 1 seeder), 61 Web C# services,
32 shared Razor components + 5 Drama Razor pages, and 421 test files. `[code: glob inventory]`

| Area | Current Owner(s) `[code]` | What Works Well (Preserve) | Structural Defects Found in Direct Code Audit |
|---|---|---|---|
| **1. Actors, Roles, Genesis & State** | `DramaState`, `SocialModels`, `DramaRoles`, `GenesisDraftBuilder`, `GenesisValidator`, `GenesisStateBuilder`, `GenesisPresetRanges`, `DramaGenesisService` | Pure immutable `DramaState`, `SortedDictionary` canonical serialization, `decimal`-only arithmetic, seeded `GenesisRng`, O-14/O-16 cast & hard-limit enforcement, per-actor dims/dyads/couples/wardrobe/speech pins. | `GenesisDraftBuilder.ValidateSetup` checks `CastFills` existence rather than pool cardinality (`GenesisDraftBuilder.cs:233`); no `maxOtherMen` limit anywhere; `DramaRoles.OtherBinding` privileges first pool slot; `SessionSettings` has no schema version or policy selector. |
| **2. CEL, Facts, Deltas, RNG & Replay** | `CelLexer/Parser/TypeChecker/Evaluator/Functions/Effects`, `FactArgs`, `StateDelta`, `DramaJournalDelta`, `StateHasher`, `RandomStreams`, `JournalReplay`, `DramaReplayer` | Pure deterministic CEL, strict string/decimal `FactArgs`, SplitMix64 counter streams, SHA-256 canonical hashing, byte-identical delta replay. | `CelFunctions.VisibleAlone`, `Unobservable`, `FinishUnobservable` (`CelFunctions.cs:225-360`) are strictly pair-shaped `(a, b)` — they treat a 2nd participating man or participating/known-watcher husband as a blocking outsider! `ConcealmentState.InForce` (`Concealment.cs:111-165`) is dyad-only (`a`, `b`), so two `cover` facts naming `wife` overwrite `byAgent[wife]`. `JournalReplay` only replays deltas; it does not verify seed-to-plan determinism (known gap, `AREA-1-PIPELINE-JOURNAL.md`). |
| **3. Encounter Identity, Axes, Frame, Budget & Policy** | `ActSituationDerivation`, `ActBudgetPolicyTable`, `ActBudgetPolicyPacket`, `EncounterFrame`, `EncounterFrameResolver`, `EncounterIdentity`, `DramaStepOrchestrator.SceneBudget` / `ActsLandedInKind`, `SituationTerms`, `EncounterIntentBuilder` | `EncounterFrame` sibling `encounter-frame` fact persistence (`0`/`1` numeric flags, append-only `Routed` successor), `EncounterIdentity.Epoch` round stability. | Four-kind `ActSituationKind` conflates Setting/Exposure/Company/Time; `ActBudgetPolicyTable.Resolve` hard-wires `packet.DefaultSelector`; all 8 policy cells have only 2 non-zero budgets (`2` or `3`) and differ by deleted `StartRungMode`; `SceneBudget` mixes frozen `frame.ActBudget` with live `ActsLandedInKind` at `scene-open.loc` (stale after route) and hard-codes `FirstOtherAgentId`; `SituationTerms` hard-codes `Brief`/`Covert` and mere 3-way co-location for `husbandInTheAct`, making `SituationResolver.Of` always emit `UnderHisNose` (or `Stag`/`Cuckold` when `Open`). |
| **4. World, Locations, Cover, Watchers, Display & Wardrobe** | `LocationMap`, `AffairPlacement`, `WorldAdvancer`, `ArenaSchedule`, `RoomGraph`, `FacadeCover`, `ExposureContextReader`, `ExposurePolicy`, `ExposureRisk`, `ExposureRoutePlanner`, `DisplayAudience`, `DisplayWitness`, `DisplayRisk`, `WatcherPov`, `WatcherReturn`, `WatcherTrailCue`, `WardrobeStateFold`, `WardrobeReDress` | D-134 single-author Asset Manager projection, D-135 wardrobe fold/re-dress, D-239 room graph, D-378 rendered watcher return, D-383/D-385 display vs encounter exposure separation, D-402 authored `ExposureRiskSettings.HardCeilings`. | **`RoomGraph.ReadFacadeForAudience` (`RoomGraph.cs:212-238`) evaluates each audience role independently instead of intersecting on ONE shared `CoverZone`!** `ExposureContextReader.Read` (`ExposureContext.cs:88-103`) treats any 3rd visible person (2nd participant / participating husband / known watcher) as `VisibleBystander`; `DisplayAudience.Safe` (`DisplayAudience.cs:20-48`) skips only `(wife, other, spouse)`; `FacadeCover.Effects` (`FacadeCover.cs:54-169`) binds `others[0]` and writes literal `b: other`; `ExposureRoutePlanner.IsRouteProducer` hard-codes 6 ID prefixes; `DisplayWitness` `thrills` branch writes no knowledge fact (`ACT-SITUATION §3`). |
| **5. Selection, Binding, Director, Manager & Scheduler** | `RoleBinder`, `StoryletSelector`, `AgentDirector`, `AgentPolicy`, `EncounterManager`, `EncounterPhasePolicy`, `TurnScheduler`, `SceneThread`, `ThemeIgnition`, `ThemeArc` | Seeded selection/tiebreak draws (D-458), D-508 single `TurnScheduler` (D-294 removed), D-363/D-382/D-386/D-397 reservation ordering, D-518/D-519/D-522 continuation preferences. | **Party GUID-sort inversion:** `StoryletSelector.TrySelect:1330` sorts `agents` by ordinal `AgentId` before passing them to `RoleBinder.Enumerate:39`, swapping Sam (`28d6...`) before Dean (`a9e0...`)! `StoryletSelector.Evaluate` emits only **one** `Evaluation` per storylet and runs `LadderGate`/`OpeningGate`/finish gates **before** `ChooseBinding`! `ContactAudienceRoles:3355` ignores an uninvolved principal 2nd other man as an outsider while treating a participating/known-watcher husband as an outsider! `AgentDirector.Decide:175` resolves initiator via `FirstOrDefault(a => a.Role == initiatorRole)` (ignoring `Bindings`, dropping `other2`!); `AgentGoals.ForRole:21` gives `other2` `HisAgenda`; `EncounterManager.Check:71` is a dead pass-through (`Allowed: true`); `ResolveExposureSelection:7498` replaces the manager's pick post-selection or falls back to raw `StoryletSelector`. |
| **6. Advance, Consent & Display Response** | `AcceptedAdvanceGate`, `AdvanceResponse`, `DisplayResponseState`, `PhysicalContact`, `Rebuff`, `SecretMeeting` | D-508/D-516/D-520 separation of display answer from contact consent, D-513 raw uncapped willingness + authored `EngineSettings.advanceResponse.bands`, `PhysicalContact` unified classifier. | Strictly single-pair `(wifeId, otherId)`; `AdvanceResponse.TargetRoleOf` handles only `"wife"`/`"other"`; `Willingness` embeds hardcoded behavioral weights + silent `0m` dyad fallback + `catch(DRAMA-CEL-003)` couple fallback (`AdvanceResponse.cs:167-350`); `AgentDirector.cs:242` broadcasts one pair's `DisplayResponse.Owed` to ALL agents with `Role == "other"`; `AcceptedAdvanceGate.Fail:79-85` (`IsImmediateBandOneAct`) is dead code when `state != null`; no multi-target or `join` advance contract. |
| **7. Finish, Resolve, Return & Post-Encounter** | `FinishMoveSelector`, `FinishSelectionPolicy`, `FinishTerminal`, `FinishVariation`, `FinishRefractory`, `DramaFinishMoveChooser`, `PostEncounterState`, `PostCrossing`, `SceneBoundary` | D-372 HER in-act vs HIS terminal finish split, D-465 wife-heat + model-chosen finish menu, D-504/D-510 hand-finish release semantics, D-466/D-478/D-482/D-517 per-encounter post-encounter cycle. | `FinishMoveSelector.ForState:157`, `FinishSelectionPolicy.WifeHeat:46`, `PostEncounterState.Of:87`, `DramaStepOrchestrator.EncounterPrincipalsForBrief:4764` all hard-code first other man! `SceneBoundary.GroupCloseReason:632` closes the whole group when **any** one participant leaves (`!AllTogether`), omits `PairNamesTerminalFinish`, and orphans `act-in-progress` for the 2nd man (`:524`)! `PostCrossing.Release` releases only one pair; `PostEncounterState.Build` hard-codes `Brief`/`Covert` and `MaxBeats = 10` / `WorldBeatsBeforeRealization = 2`; `FinishMoveSelector`/`FinishSelectionPolicy` hard-code 6 behavioral thresholds in C#. |
| **8. Prompts, ActorView, Memory, Beliefs, Speech & Staging** | `ViewBuilder`, `ActorMemoryBuilder`, `BeliefWriter`, `DramaPromptBuilder`, `DramaScenePromptBuilder`, `ContractBuilder`, `ActStaging`, `StagingGarments`, `DialoguePlanner`, `SpeechBands`, `WifeCharacterKnowledge`, `CharacterDescriptionBuilder`, `SexualTraitGuide` | Rule-7 `ActorView` isolation, D-500/D-501 writer `MEMORY`/`BELIEFS` vs structured verifier `ViewReference`, D-505/D-506 single open-act stop + wardrobe transitions + `State in words`, D-437/D-512/D-525 UI-backed 4-axis speech planner. | `WifeCharacterKnowledge.Build:20` hard-codes `other ??= agent` ("the two men"); `SpeechMode` is only drawn/written at `scene-open` (mid-scene joiner has no baseline); `Belief`/`BeliefView` lack `Evidence` (D-514 gap, so `discovered` stays suppressed); `ActorMemoryBuilder` first slice omits prior steps where an actor was present-but-not-rendering; `ContractBuilder.WatcherPovPosition` / `OtherManTargetClause` assume one other man in several clauses. |
| **9. Verification, Extraction, Repair & Retry** | `RepairLoop`, `DeterministicVerifier`, `DramaVerifierClient`, `ActDefiningClauses`, `MustNotDeviations`, `WardrobeContinuityFilter`, `DramaExtractionClient`, `FactReconciler`, `RungEarned`, `DramaStepOrchestrator.Retry` | D-379 S4 `ActDefining` hard reject before commit, deterministic-first channel/location/wardrobe/residue/hand-finish checks, D-455 check-outcome fact-type hints, `ProseDeviations` explicit taxonomy. | **Production deadlock:** `DramaStepOrchestrator.RetryStepAsync:695` acquires per-session `SemaphoreSlim` then `RetryStepCoreAsync:746` calls public `PlayStepAsync`, deadlocking forever! Six silent `catch (JsonException)` blocks in `DramaStepOrchestrator.cs` (`3704, 3940, 4173, 4211, 4243, 4466`); `DramaStepOrchestrator.cs:7899` passes `place?.UndressLimit ?? "full"`. |
| **10. `StateCommitter` & Journal Commit** | `StateCommitter`, `SceneBoundary`, `GroupPass`, `BetrayalPass`, `WatcherPass`, `WatcherReturn`, `HusbandAcceptancePass`, `AffairSuspicion`, `ArenaPass`, `BeatBookkeeping`, `Anticipation`, `PostCrossing`, `AwakeningDrift`, `DyadHistory`, `DayCycle` | Pure deterministic commit producing canonical `DramaJournalDelta` applied identically by `ApplyDelta` / `JournalReplay`. | 2,003-line monolith (`StateCommitter.cs`) with positional 19-arg `CommitInput`, raw CEL substring outcome inference (`:175-195, 385-397`), 4 unlogged extraction filters (`:195-235`), commit-time `WatcherPass.Decide` + un-evidenced `discovered` belief (`:748-845`), 4 redundant `BuildState` rebuilds, discarded `CommitResult.Arcs = []`, and 66 hardcoded numeric constants across `Journal/` passes. |
| **11. UI, Editors, Persistence, Projection, Images, DbQuery & Headless** | `DramaSessionCreation`, `DramaSessionOptions.razor`, `ScenarioDramaSetupCard.razor`, `StoryletEditor.razor`, `DramaCatalog*`, `DramaKindDescriptors`, `DramaSessionInspector.razor`, `DirectorPanelView`, `CompatibilityProjector`, `DramaSceneImageNarrativeContext`, `DramaSceneImageWardrobeContext`, `DramaJournalCommands`, `HeadlessSimulator` | Versioned SQLite catalog + session pinning, idempotent compatibility projection to `RolePlayTurn`/`RolePlayInteraction`, engine-neutral image explicitness & wardrobe ports, DbQuery journal/replay commands, guided editors. | **`HeadlessSimulator` bypasses almost the entire live operator pipeline** (no `AgentDirector`, `EncounterFrame`, `SceneBudget`, `ExposurePolicy`, `AdvanceResponse`, `DisplayWitness`, `DialoguePlanner`, `FacadeCover`, `DramaFinishMoveChooser`)! `StoryletEditor`/`ScenarioDramaSetupCard` lack participant-binding/cardinality and `maxOtherMen` pickers; `DirectorPanelView` models single `AdvanceResponse`/`DisplayResponse` only; `DramaSessionStore` has no explicit engine schema version column; `DramaSessionCreation` has no cast count-limit validation. |

---

## 3. Verification of the 15 specific claims (what we confirmed vs rejected/corrected from D-527)

Every claim from the lead-architect review brief was re-checked directly in code without trusting D-527's summaries:

| # | Specific Claim to Verify | Verdict | Verified Evidence & D-527 Critique |
|---:|---|---|---|
| 1 | Is `Setting / Exposure / Company / Time / Origin` the right complete decomposition? | **CONFIRMED WITH 3 CORRECTIONS** | Setting (`Private\|Public`), Public Exposure (`Covered\|Exposed`), Company, Time (`Brief\|Some\|Long`), Origin (`Spontaneous\|Planned`) cleanly replace the conflated 4-kind `ActSituationKind` `[code: ActSituationDerivation.cs:233-256]`. **Rejected from D-527/ACT-SITUATION drafts:** (a) `HiddenObservers` MUST NOT be listed inside `Company` — it is a strictly separate engine-only `ObserverContext` so it can never leak into `Setting` or actor views (D-317/D-526); (b) `Company` must be structured from `EncounterParticipantSet` (`OtherManCount`, `HusbandParticipation`, `ThirdParticipants`), not a 4-value enum; (c) `Origin` lacked an explicit committed-fact derivation table (specified in §5.3 below; D-441/D-442 pre-encounter gating remains an explicit separate ruling). |
| 2 | Is `ActBudgetPolicyPacket.DefaultSelector` dynamic or hard-wired? | **CONFIRMED HARD-WIRED (WORSE THAN D-527 NOTED)** | `ActBudgetPolicyTable.Resolve(ActSituationKind)` unconditionally resolves `_cells[packet.DefaultSelector]` `[code: ActBudgetPolicyTable.cs:148-181]`. Worse: all 3 Brief cells have `actBudget: 2` and all 3 Private cells have `actBudget: 3`; their only difference is `startRungMode`, whose consumer (`StartRungRanking`) was deleted in D-462 `[code: content/drama/ActBudgetPolicy/actbudget.*.md]`. |
| 3 | Can live `ActSituation` accounting and frozen `EncounterFrame` disagree? | **CONFIRMED (3-WAY DISAGREEMENT)** | `SceneBudget` computes live `situation` at `OpenSceneLocation` (`scene-open.loc`, NOT `frame.CurrentLocationId` after a route), counts `ActsLandedInKind` matching the **live** kind, and compares against the **frozen** `frame.ActBudget` while reading `OpenActCode` from `FirstOtherAgentId` `[code: DramaStepOrchestrator.cs:3648-3686, 4256-4345]`. |
| 4 | Does any legality/exposure decision happen after selection and replace the manager's pick? | **CONFIRMED (2 POST-PICK OVERRIDES)** | `AgentDirectedSelectionCore` runs with `RouteExposureBlockedActs = true`, then `ResolveExposureSelection` either replaces the manager's picked act with a pinned route OR runs a 16-iteration loop calling raw `StoryletSelector.TrySelect` — completely bypassing `AgentDirector`, `AgentPolicy`, `EncounterManager`, and `TurnScheduler` `[code: DramaStepOrchestrator.cs:7489-7577]`. |
| 5 | Are `SituationTerms` derived or partly hard-coded? | **CONFIRMED MOSTLY HARD-CODED / DEAD** | `DramaStepOrchestrator.cs:7791-7818` and `PostEncounterState.cs:225-241` hard-code `SituationDuration.Brief` and `SituationVisibility.Covert`, omit `Nearby`/`Alibi`, compute `husbandInTheAct` from mere 3-way co-location (`:7796`), and `SituationResolver.Of` (`SituationTerms.cs:66-92`) never returns `Threesome`, `Awakening`, `Competition`, or `Collection`. In practice, non-`Open` beats always produce `UnderHisNose`. |
| 6 | Does `StateCommitter` contain outcome/policy logic belonging in planning or a narrower commit context? | **CONFIRMED** | `StateCommitter.CommitCore` parses raw CEL substrings (`Contains("intimacy-step")`, `Contains("fact('advance-refused'")`) to infer `authoredAct`/`landedAct` and suppress refusals (`:175-195, 385-397`), silently filters 4 extraction fact classes before logging (`:195-235`), runs `WatcherPass.Decide` and writes un-evidenced `discovered` beliefs (`:748-845`), and rebuilds `DramaState` 4 times (`:1011, 1029, 1043, 1358`). `[code: StateCommitter.cs]` |
| 7 | Do behavior constants, defaults, catches and fallbacks violate the RP no-fallback contract? | **CONFIRMED — TAXONOMY REQUIRED** | D-527 deferred this inventory to Phase 0; direct code audit found **123 hardcoded `public const` behavioral values** across `Director/` (57) and `Journal/` (66), silent dimension/dyad/couple fallbacks in `AgentPolicy.cs:277-302` and `AdvanceResponse.cs:337-350`, a dead `"full"` fallback at `DramaStepOrchestrator.cs:7899`, and **6 silent `catch (JsonException)`** journal swallows in `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466`. Distinct from legitimate infrastructure/validator/summary-timeout catches and structural invariants (full taxonomy in §5.12). `[code]` |
| 8 | Does D-527's participant model handle 1–N other men in separate AND shared encounters? | **INCOMPLETE IN D-527 — 9 MISSED CODE CONSUMERS ADDED** | D-527's `EncounterParticipants` sketch omitted 9 verified blockers: (1) GUID-sort vs cast-order inversion (`StoryletSelector.cs:1330` vs `RoleBinder.cs:39`); (2) 1-evaluation-per-storylet & pre-binding `LadderGate`/`OpeningGate` (`StoryletSelector.cs:5709, 6168`); (3) `AgentDirector.Decide:175` ignoring `Bindings` and dropping `other2`; (4) `AgentGoals.ForRole:21` giving `other2` `HisAgenda`; (5) pair-only `VisibleAlone`/`Unobservable`/`FinishUnobservable`/`DisplayAudience`/`ExposureContextReader`/`ContactAudienceRoles`/`ConcealmentState`; (6) `SceneBoundary.GroupCloseReason` closing on any 1 departure and skipping terminal finish; (7) `FirstOtherAgentId`/`other ??= agent` in `FinishMoveSelector`, `FinishSelectionPolicy`, `PostEncounterState`, `FacadeCover`, `SceneBudget`, `WifeCharacterKnowledge`; (8) single active `SceneSelectionContext` blocking concurrent separate encounters; (9) mid-scene joiner missing `SpeechMode`. All 9 are explicitly resolved in §5 and §6. `[code]` |
| 9 | Can Public+Covered/facade work with 2 other men without unsafe contact or per-man duplication? | **YES — AFTER FIXING 2 HIDDEN COVER BUGS** | Confirmed feasible with zero per-man/per-combination duplication, **provided** we fix two real bugs D-527 missed: (a) `RoomGraph.ReadFacadeForAudience` (`RoomGraph.cs:212-238`) must intersect all visible outsiders (including uninvolved principal men!) on **one shared `CoverZone`** rather than allowing Zone A for husband + Zone B for guests; (b) `ConcealmentState.InForce` (`Concealment.cs:111-165`) must support participant-set `cover` facts rather than overwriting `byAgent[wife]` on a second dyad cover. `[code]` |
| 10 | Is one encounter frame/budget with participant-scoped state right for shared scenes? | **CONFIRMED (WITH RELEASE/FINISH NUANCE)** | One shared `EncounterId`/`SceneNumber`, `EncounterFrame` chain, `EncounterPolicy`, and `ActBudget` with per-participant `AgentRuntime`, `DyadRuntime`, `advance-answered`, `display-answered`, `intimacy-step`, `act-in-progress`, `finish`, `crossed`, `speech-mode`, and `ActorView`. **Correction to D-527:** `PostCrossing.Release` must split **per-finisher release** (the finishing man cools immediately) from **encounter-end release** (wife/husband full release runs only when the encounter's `FinishPolicy` closes the scene, so Man A finishing doesn't drop her arousal `-30` while Man B is still active). `[code: PostCrossing.cs; StateCommitter.cs:1190]` |
| 11 | Does every joining actor get an independent advance/response, and is display mistaken for consent? | **CURRENTLY BROKEN FOR 2+ MEN** | D-508/D-516/D-520 fixed display-as-consent for one pair, **but** for 2+ men: (a) `AgentDirector.cs:242` broadcasts one pair's `DisplayResponse.Owed` to ALL `Role == "other"` agents; (b) `DisplayResponseState.Read` is invoked for only one selected pair; (c) `AdvanceResponse.Resolve` supports only one `(initiator, target)` and has no `join` or multi-target contract. Fixed by `AdvanceMatrix` + per-viewer `DisplayResponseMap` in §5.6. `[code]` |
| 12 | Are per-man storylets, per-combination storylets, cast-order binding, and synthetic "other" avoided without breaking existing content? | **YES — VIA SEMANTIC POOL BINDING OVER EXISTING ROLE NAMES** | **Refinement over D-527:** keep `other` and `other2` as **semantic pool slot names** in the 503 existing storylets (avoiding breaking CEL rewrites) while replacing `RoleBinder`'s cast-index binding with `EncounterBinder` enumerating distinct eligible pool men and emitting one candidate evaluation per `(Storylet, Binding)`. Existing one-man storylets automatically bind any eligible man (Dean, Sam, Man 3..N) without per-man copies; two-man storylets bind any distinct pair `(A, B)` (with `symmetric: true` avoiding `(A,B)/(B,A)` duplicates); N-man group storylets declare `ParticipantBindingSpec` cardinality (`Exact`/`AtLeast`/`AllCurrent`). `[code]` |
| 13 | Can old group/competition content migrate to semantic bindings rather than an N-fold library? | **CONFIRMED YES (REQUIRES 3 CONTENT FIXES)** | `compete.*`/`rival.*` become symmetric across any pair of suitors once `other`/`other2` are dynamic pool slots. `group.*` (8 files, e.g. `group.takes-two.md`) requires 3 explicit content migrations D-527 missed: (a) replace `exposureTier: "None"` / `publicContact: "Open"` with honest exposure metadata; (b) replace stag-only `offer-answered` gate with general participant-consent/join gate (keeping stag as one join path); (c) map `group-2a`/`group-2b` to standard act-family metadata so `AdvanceResponse`/`ExposurePolicy`/`RoomGraph`/`FinishMoveSelector` work uniformly. `[code: content/drama/Storylet/group.takes-two.md; compete.chooses.md]` |
| 14 | Do budget, finish, resolve, return, and post-encounter really work for a participant set? | **YES — ONCE 5 LIFECYCLE GAPS ARE SPECIFIED** | D-527 left finish/resolve/release/return/post-encounter underspecified for N men. §5.8 specifies all 5: authored `budgetCost` per landed step, authored `FinishPolicy` (`SingleFinishEnds | AllActiveMenMustFinish | MinFinishes`), per-finisher vs encounter-end `PostCrossing.Release`, per-finish/combined `finish-resolved` + multi-finish `FinishMemory` for `WatcherReturn`/`finishresolve.return`, and participant-set `OtherMenAway` in `PostEncounterState`. `[code]` |
| 15 | Is the old-session config/migration/replay strategy possible without silently rebinding history? | **CONFIRMED POSSIBLE — REQUIRES EXPLICIT SCHEMA VERSION** | `DramaReplayer.ReplayToAsync` + `JournalReplay.Apply` only invoke `StateCommitter.ApplyDelta` + `AppendJournaledFacts` + `StateHasher.Compute`, never re-running selection/binding/commit `[code: DramaReplayer.cs:40-125; JournalReplay.cs:42-135]`. Using additive `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` state fields + `DramaSessions.EngineSchemaVersion` (v1 vs v2), old sessions stay **100% byte-identically replayable and inspectable** while `PlayStepAsync`/`RetryStepAsync` fail fast with `DRAMA-MIG-001` instead of silently rebinding v1 history. |

---

## 4. Keep / Refine / Replace / Retire matrix (whole engine)

| Disposition | Subsystems / Components `[code]` | Rationale |
|---|---|---|
| **KEEP (Preserve intact)** | `CelLexer/Parser/TypeChecker/Evaluator/Effects`, `FactArgs`, `DramaState` immutable canonical JSON + `StateHasher`, `RandomStreams` SplitMix64, `JournalReplay` / `DramaReplayer` / `StateCommitter.ApplyDelta`, `DramaCatalogEntries` immutable version pinning + scope inheritance, `DramaContentSeeder`, `GenesisRng` / `GenesisValidator` (O-14/O-16 hard-limit & cast rules), `ActorView` + channel separation (`Public`/`Covert`/`Private`/`Backstory`), `ActorMemory` / `ActorMemoryBuilder` (D-500), `DialoguePlanner` / `SpeechBands` / 4-axis speech (D-437/D-512/D-525), `WardrobeStateFold` / `WardrobeReDress` (D-135), `RepairLoop` / `ActDefiningClauses` / `DeterministicVerifier` (D-379 S4), `CompatibilityProjector`, `DramaSceneImageNarrativeContext` / `DramaSceneImageWardrobeContext`, `DramaJournalCommands` (DbQuery), `TurnScheduler` (D-508 single scheduler). | Proven, pure, deterministic foundations aligned with `ARCHITECTURE-V2` and `DRAMA-ENGINE-INTENT`. |
| **REFINE (Extend cleanly)** | `DramaRoles` (pool helpers + role normalization, never source of truth for bindings); `ConcealmentState` (participant-set `cover` groups, not dyad-only); `CelFunctions` (`visible_alone`/`unobservable`/`finish_unobservable` inner-circle aware + new `encounter_*` helpers); `RoomGraph` (shared-zone `ReadFacadeForAudience` + multi-body cover capacity + pool vantage normalization); `ExposureContextReader` / `ExposurePolicy` / `ExposureRisk` (participant-set inner circle vs visible outsiders); `ExposureRoutePlanner` (data-driven `content:route` tag instead of 6 hardcoded prefixes, projecting whole participant set); `DisplayAudience` / `DisplayWitness` / `DisplayRisk` / `DisplayResponseState` (per-viewer map + fix `thrills` knowledge gap); `StoryletSelector` (per-binding `Evaluation`, post-binding gates, multi-encounter context, pre-pick exposure/route legality); `AgentDirector` / `AgentPolicy` (resolve initiator from `candidate.Bindings`, pool-aware `AgentGoals`, per-man display debt, UI-backed utility config); `SceneBoundary` (participant-set open/join/leave/finish-policy close); `FinishMoveSelector` / `FinishSelectionPolicy` (explicit finishing-man `AgentId` + UI-backed thresholds); `PostCrossing` (per-finisher vs encounter-end release); `PostEncounterState` (participant-set `OtherMenAway` + UI-backed window config); `WatcherReturn` / `FinishMemory` / `ContractBuilder` / `WifeCharacterKnowledge` (all encounter participants & all finishes); `Belief` / `BeliefUpdate` / `BeliefView` / `BeliefWriter` (D-514 creation-side `Evidence`); `DramaStepOrchestrator.Retry` (fix `RetryStepCoreAsync` semaphore deadlock); `HeadlessSimulator` (wire full operator-path pipeline); `StoryletEditor` / `ScenarioDramaSetupCard` / `DirectorPanelView` / `DramaKindDescriptors` (guided pickers for participant specs, `maxOtherMen`, `EncounterPolicy`, `EngineSettings` subsections). | Preserves working mechanics while removing every pair-only, cast-order, and hardcoded-constant defect. |
| **REPLACE (New owner replaces old)** | `ActSituationDerivation` (4-kind) → **`EncounterAxesDerivation`** (5 axes + separate `ObserverContext`); `ActBudgetPolicyTable` (`DefaultSelector`) → **`EncounterPolicyResolver`** over authored `EncounterPolicy` rules; `RoleBinder` (cast-order index) → **`EncounterBinder`** (dynamic semantic participant binder); `AcceptedAdvanceGate` (pair) + `AdvanceResponse` (single target) → **`AdvanceMatrix`** + multi-target **`AdvanceResponseResolver`**; `EncounterFrame` (v1 pair-less) → **`EncounterFrame` v2** (participant-aware, versioned); `DramaStepOrchestrator.ResolveExposureSelection` (post-pick override) + split selector/manager checks → single pre-pick **`EncounterLegalityEvaluator`**; `StateCommitter.CommitCore` (2,003-line monolith) + positional 19-arg `CommitInput` → 9 named pure commit passes + versioned **`CommitContext`**; `DramaStepOrchestrator.SceneBudget` / `ActsLandedInKind` (live-vs-frozen split) → **`EncounterBudgetAccountant`** (encounter-id anchored). | Eliminates root architectural conflations, duplicate decision paths, and post-selection pick replacement. |
| **RETIRE (Delete after migration & proof)** | `ActSituationKind` as runtime policy key (kept read-only only for v1 journal inspection); `ActBudgetPolicyPacket.DefaultSelector`; dead `StartRungMode` selection fields (already unused after D-462); dead `EncounterManager.Check(candidate, intent, placeUndressLimit, coLocated)` pass-through; `SituationTerms` / `SituationResolver` (hardcoded `UnderHisNose` stub replaced by `EncounterIntentBuilder.Build(axes, participants, knowledge, post)`); `DramaStepOrchestrator.FirstOtherAgentId`; `DramaStepOrchestrator.ResolveExposureSelection` post-pick replacement loop; `AcceptedAdvanceGate.IsImmediateBandOneAct` dead branch; stale `StoryletSelector.EscalationReservationEveryBeats`; 6 silent `catch (JsonException)` journal swallows; dead `"full"` fallback at `DramaStepOrchestrator.cs:7899`; `FinishMoveSelector.Select`/`TrySelect` legacy tier-draw methods (once legacy tests are retired/updated with approval); 94 dead D-132/arc-removal/D-146 skipped tests (only with explicit operator approval per test rules). | Removes dead code, parallel paths, and false-confidence traps cleanly forward-only. |

---

## 5. Target architecture — whole Drama Engine

### 5.1 Ownership and single active decision path per behavior

Every runtime behavior has **exactly one owner**, **one persisted configuration source**, and **zero fallback branches**:

| Behavior | Single Owner | Persisted Config Source | Missing/Invalid Behavior |
|---|---|---|---|
| Cast size & pool ceiling | `ScenarioCastValidator` (called at catalog validation, session creation, genesis) | `ScenarioSetup.maxOtherMen` (required integer `1..EngineSettings.cast.maxOtherMenCeiling`) | `DRAMA-CFG-002` listing offending agent IDs & count; never truncates. |
| Participant set of an encounter | `EncounterParticipantDeriver` (pure fold over `encounter-frame`, `encounter-joined`, `encounter-left`, `finish`, `concealed`) | Committed journal facts only | Missing open frame → `DRAMA-CFG-003`. |
| Five encounter axes + hidden observers | `EncounterAxesDerivation.Derive` | `LocationDefinition`, `ScenarioEnvironment`, `RoomGraph`, committed facts | Missing place affordance/environment/privacy → `DRAMA-CFG-002`. |
| Dynamic encounter policy (budget, finish policy, route policy, allowed contact modes) | `EncounterPolicyResolver.Resolve` | Pinned `EncounterPolicy` catalog entries (axis + optional CEL match rules, explicit priority) | 0 matching rules or ambiguous equal-priority tie → `DRAMA-CFG-002` naming axes and matched IDs; no default cell. |
| Storylet ↔ participant binding | `EncounterBinder.Enumerate` | `Storylet.participantSpec` (required authored payload) + live cast/encounter state | Unfillable roles → ineligible candidate with named `role:<slot>` failure; never substitutes cast index 0. |
| Advance, consent, joining & display debt | `AdvanceMatrix` + `AdvanceResponseResolver` + `DisplayResponseMap` | `EngineSettings.advanceResponse` (bands + authored willingness weights/formula + deferral minutes) | Missing band/weight/dimension → `DRAMA-CFG-002`. |
| Pre-pick legality, cover & route eligibility | `EncounterLegalityEvaluator` (calls `ExposurePolicy`, `RoomGraph.ReadFacadeForAudience`, `ExposureRoutePlanner`) | `EngineSettings.exposureRisk`, `LocationDefinition` (`RoomGraph`, affordances), `Storylet.exposureTier`/`publicContact`, `EncounterFrame` | Missing config → `DRAMA-CFG-002`; un-hostable act with legal route promotes route candidate before manager pick; no route → named exposure failure. |
| Agent proposal, intent & cross-agent scheduling | `EncounterIntentBuilder` + `EncounterPhasePolicy` + `AgentDirector` + `AgentPolicy` + `TurnScheduler` | `EngineSettings.director` (goal alignments, thresholds, continuity multipliers, round/display rules) | Missing setting/tiebreak draw → `DRAMA-CFG-002`; manager's pick is never replaced post-selection. |
| Encounter budget accounting | `EncounterBudgetAccountant` | Frozen `EncounterFrame.ActBudget` + `Storylet.budgetCost` + committed encounter `intimacy-step` facts | Missing frame → `DRAMA-CFG-003`; never re-filtered by live legacy `ActKind`. |
| Finish menu & landing choice | `FinishMoveSelector` + `FinishSelectionPolicy` + `IFinishMoveChooser` | `Vocabulary` (`finish-locations`/`finish-her-locations`) + `EngineSettings.finish` (heat threshold, dominance/override/facial thresholds) | Missing move/vocab/threshold or invalid chooser key → `DRAMA-FINISH-001` / `DRAMA-CFG-002`. |
| Per-actor prompt views, memory, beliefs & speech | `ViewBuilder`, `ActorMemoryBuilder`, `BeliefWriter`, `DialoguePlanner`, `WifeCharacterKnowledge` | `TimeframeProfile.historyWindow.memory`, `EngineSettings.speech`, `CharacterDefinition.speechProfile`, `Belief.Evidence` | Missing required config/unknown belief type → `DRAMA-CFG-002`; strict Rule-7 isolation. |
| Verification, repair & reconciliation | `RepairLoop`, `DeterministicVerifier`, `FactReconciler`, `RungEarned` | `VerifierPolicy.perClass` (explicit policy for every `VerificationClass`), `ActDefiningClauses` | Missing class policy → `DRAMA-CFG-002`; rejected `ActDefining` never reaches commit. |
| State commit & replay | 9 pure commit passes behind `StateCommitter.Commit` + `StateCommitter.ApplyDelta` / `JournalReplay` | `EngineSettings.commit` (post-crossing release, bookkeeping, acceptance, watcher thresholds, post-encounter window) + `PlanCommitDirective` | Hash mismatch or unreadable journal JSON → `DRAMA-JRN-001`. |

### 5.2 Actor, cast pool, and encounter participant model

Every character remains a first-class `AgentRuntime` in `DramaState.Agents` with independent persona, dimensions,
wardrobe, dyads, beliefs, memory, intentions, and speech profile. Men are **never** merged into a synthetic `"other"`
actor.

```text
ScenarioSetup (persisted, UI-edited)
  MaxOtherMen: int                      // required, 1 <= MaxOtherMen <= EngineSettings.Cast.MaxOtherMenCeiling (single-digit, e.g. 9)
  Cast: CastMember[]                    // unique AgentIds; count(DramaRoles.IsOtherMan(role)) <= MaxOtherMen; no truncation

EncounterParticipantSet (derived pure value + snapshotted on EncounterFrame v2)
  EncounterId: string                   // stable id: "enc:<sceneNumber>" (1-based global ordinal)
  SceneNumber: int
  WifeAgentId: string                   // explicit agent id, never inferred from cast order
  Husband: HusbandParticipation         // { AgentId?, Role: Absent | Outsider | KnownWatcher | Participant }
  OtherMen: OtherManParticipant[]       // ordinal-sorted by AgentId; 1..MaxOtherMen active/departed/finished members
  ThirdParticipants: ThirdParticipant[] // future/non-other-man inner-circle members (e.g. non-husband third participant)

OtherManParticipant
  AgentId: string                       // concrete agent id (e.g. Dean's GUID, Sam's GUID)
  Membership: Active | Finished | Departed | Invited | Declined
  JoinedAtStep: int
  LeftAtStep: int?
  FinishedAtStep: int?
  JoinPath: Opening | Invited | SpontaneousJoin | StagArranged | WitnessedJoin
  OpenActCode: string?                  // derived from latest open act-in-progress naming (wife, this man)
  OpenActRegister: string?              // derived from latest act-register for (wife, this man)

ObserverContext (ENGINE-ONLY — NEVER inside EncounterParticipantSet, Company, or ActorView of the pair)
  HiddenObservers: HiddenObserver[]     // { AgentId, LocationId, Cover, PerceivesParticipantIds[] }
```

**Invariants:**
1. **Inner circle** = `{ WifeAgentId } ∪ { m.AgentId : m in OtherMen, m.Membership in (Active, Finished) } ∪ { Husband.AgentId if Husband.Role in (Participant, KnownWatcher) } ∪ ThirdParticipants`.
2. **Visible outsiders** = all agents at `SceneLocationId` who are **NOT** in the inner circle AND **NOT** in `ConcealmentState.InForce` (`!IsConcealed`). An uninvolved principal 2nd other man (e.g. Sam sitting across the living room while Becky and Dean touch behind the couch) IS a **visible outsider**; a concealed husband behind the curtain is in `ObserverContext.HiddenObservers`, **NOT** a visible outsider (D-317/D-526).
3. **Knowledge boundary (Rule 7):** sharing an `EncounterParticipantSet` NEVER leaks one actor's private channel, private beliefs, or unnoticed covert actions into another participant's `ActorView` or `ActorMemory`.
4. **Concurrent separate encounters:** `DramaState` facts may hold multiple simultaneously open encounters (each with its own `SceneNumber`, `EncounterFrame` v2, and `EncounterParticipantSet`, e.g. if a future cast has separate locations/pairs or sequential scenes in one night). `SceneSelectionContext` replaces singular `OtherAgentId`/`Frame` with `ActiveEncounters: IReadOnlyList<ActiveEncounterContext>` plus per-candidate encounter resolution by bound participants. (When the wife is the single shared principal, at most one encounter is co-located with her at a time, while an interrupted/separated or multi-female scenario stays structurally supported without singleton assumptions.)

### 5.3 Five-axis encounter model, derivation tables, and worked examples

#### Axis definitions

| Axis | Type / Values | Derivation Inputs (all committed state / authored place data) |
|---|---|---|
| **Setting** | `Private \| Public` | `Private` iff `VisibleOutsiders(location, innerCircle, concealment).Count == 0` AND `place.Privacy >= EngineSettings.Encounter.PrivatePrivacyFloor` (or authored closed-circle privacy rule — see Decision DQ-10). `Public` iff `VisibleOutsiders.Count > 0` OR place is below private floor in an open/trafficked public area without closed-circle isolation. **Never** reads `HiddenObservers` and **never** uses `HusbandPresent` as the switch! |
| **Exposure** | `None` (when `Private`) \| `Covered` \| `Exposed` (when `Public`) | For `Private`: `None` (not applicable — no visible outsiders). For `Public`: `Covered` when the encounter/beat uses room cover (`RoomGraph` shared `CoverZone` hiding contact from **all** visible outsiders) OR an active participant-set `cover` fact; `Exposed` when the act/encounter has no cover hiding it from visible outsiders (exhibitionism, e.g. sex on a public beach — permitted by model, gated by act's own `publicContact == Open` + actor willingness). |
| **Company** | Structured summary of `EncounterParticipantSet`: `OtherManCount` (`1..N`), `HusbandRole` (`Absent \| Outsider \| KnownWatcher \| Participant`), `HasAdditionalParticipants` (`bool`) | Derived strictly from `EncounterParticipantSet` + visible presence. **Hidden observers are excluded** (held in `ObserverContext`). |
| **Time** | `Brief \| Some \| Long` | Derived from authored `ScenarioEnvironment.Opportunity` + `LocationDefinition.Opportunity` (combining the narrower of environment & place via explicit authored `EngineSettings.Encounter.TimeBandMatrix`, NOT hardcoded precedence; e.g. `brief` place in `long` party = `Brief`, `long` bedroom in `house-asleep` (`open`) = `Long`, `some` garden in `party-winding-down` = `Some`) + live shrinking-window facts (`dyad.opportunity` / `frame.window.shrinks` if authored in policy CEL). `slipped-away` / `cover` no longer force `Brief` by themselves unless they also carry an authored short-window signal or `Time` rule. |
| **Origin** | `Spontaneous \| Planned` | `Planned` iff the encounter was preceded for its participants by an engine-authored planning/relocation/arrangement fact since the previous encounter close (`secret-meeting`, `world.commit.a-private-room` committed move, `brief.slip-away` committed move, `offer-answered {answer: 'accepted'}`, or formal `advance-answered {kind: 'formal', verdict: 'accept'}` followed by a route). `Spontaneous` iff the encounter opens directly from co-located state (`kind: 'act'`/`'immediate'`/`'join'` or unrouted co-location) with no prior planned rendezvous/route. |

#### Worked derivation examples

| # | Scenario | Inner Circle | Visible Outsiders | Hidden Observers | Setting | Exposure | Company | Time | Origin |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Hotel room: Becky + Dean, booked ahead (`secret-meeting`) | Becky, Dean | none | none | `Private` | `None` | `1 OM, Husband=Absent` | `Long` | `Planned` |
| 2 | Party bunkie: Becky + Dean slipped away briefly during active party | Becky, Dean | none | none | `Private` | `None` | `1 OM, Husband=Absent` | `Brief` | `Planned` |
| 3 | Hot tub: Becky + Sam happen to end up alone (`party-winding-down`, garden/tub `some`) | Becky, Sam | none | none | `Private` | `None` | `1 OM, Husband=Absent` | `Some` | `Spontaneous` |
| 4 | Guest room: Becky + Dean, Ken joins as participant | Becky, Dean, Ken | none | none | `Private` | `None` | `1 OM, Husband=Participant` | `Long` | `Planned` |
| 5 | Guest room: Becky + Dean, Ken is known watcher (open/stag) | Becky, Dean, Ken | none | none | `Private` | `None` | `1 OM, Husband=KnownWatcher` | `Long` | `Planned` |
| 6 | Guest room: Becky + Dean + Sam, Ken downstairs | Becky, Dean, Sam | none | none | `Private` | `None` | `2 OM, Husband=Absent` | `Long` | `Planned` |
| 7 | Garden: Becky + Dean alone in their belief; Ken concealed behind bamboo | Becky, Dean | none | Ken (hidden) | `Private` | `None` | `1 OM, Husband=Absent` | `Some` | `Planned` |
| 8 | Living room couch-back: Becky + Dean touching behind sofa while Ken + Priya + Sam are in room (Sam NOT participating) | Becky, Dean | Ken, Priya, Sam | none | `Public` | `Covered` | `1 OM, Husband=Outsider` | `Brief` | `Spontaneous` |
| 9 | **Operator worked case — Living room / booth: Becky + Dean + Sam (BOTH accepted & joined) touching under shared cover while Ken + Priya are visible** | Becky, Dean, Sam | Ken, Priya | none | `Public` | `Covered` | `2 OM, Husband=Outsider` | `Brief` | `Spontaneous` / `Planned` |
| 10 | Living room table: Becky + Dean + Sam with NO shared cover hiding a face-level kiss from Ken + Priya | Becky, Dean, Sam | Ken, Priya | none | `Public` | `Exposed` (if beat were exposed) → **kiss blocked (`cover:no-shared-zone`)**, routed or lower lap-covered contact chosen | `2 OM, Husband=Outsider` | `Brief` | `Spontaneous` |
| 11 | Public beach: Becky + Dean (or + Sam) having visible exhibitionist sex (future `publicContact: Open` act) | Becky, Dean | beachgoers | none | `Public` | `Exposed` | `1 OM, Husband=Absent` | `Some` | `Spontaneous` |

**Crucial Public+Covered with 2 other men guarantee (Worked Example #9):**
1. Cover is checked **per contact beat**, against **every visible outsider** (`Ken` at hearth/chair vantage, `Priya` at dining/entry vantage, plus any uninvolved 3rd man), requiring **ONE shared `CoverZone`** whose `Covers` hides the act's required contact parts (`warm-up` vs `warm-up-face` vs `manual`/`oral`/`penetrative`) AND whose capacity supports the inner circle's covered body count (fixing `RoomGraph.ReadFacadeForAudience` `[code: RoomGraph.cs:212-238]`).
2. `ConcealmentState` stores `cover` as a **participant-set group** (`participants: [becky, dean, sam]` or `encounter: N`), so Becky+Dean+Sam share one cover group without overwriting `byAgent[becky]` (`[code: Concealment.cs:111-165]`).
3. If the cover cannot hide a chosen act (e.g. a kiss or oral), `EncounterLegalityEvaluator` blocks that act with `cover:no-shared-zone` BEFORE `AgentDirector` proposes, and promotes an eligible route producer (`brief.slip-away` / `world.commit.a-private-room`) that moves the **whole active participant set** `[becky, dean, sam]` to a destination whose exposure gate passes for all three! The act NEVER silently degrades to `Public+Exposed`.

### 5.4 Dynamic `EncounterPolicy` catalog and `EncounterPolicyResolver`

Replaces `ActSituation` (4 fixed cells) and `ActBudgetPolicyPacket.DefaultSelector` (hard-wired 1:1 lookup) with one
authored, UI-edited catalog kind **`EncounterPolicy`** (`content/drama/EncounterPolicy/*.md`), resolved dynamically at
encounter open and on material axis/participant changes.

#### `EncounterPolicy` payload schema

```json
{
  "id": "policy.private.long.multi-man",
  "priority": 100,
  "match": {
    "setting": ["Private"],
    "exposure": ["None"],
    "time": ["Long"],
    "origin": ["Spontaneous", "Planned"],
    "otherManCountMin": 2,
    "otherManCountMax": 9,
    "husbandRoles": ["Absent", "KnownWatcher", "Participant"],
    "when": "true"
  },
  "actBudget": 5,
  "defaultActBudgetCost": 1,
  "finishPolicy": "AllActiveMenMustFinish",
  "minFinishesRequired": null,
  "finishAllowed": true,
  "allowedContactModes": ["SingleMan", "Sequential", "Simultaneous"],
  "routePolicy": "RouteIfNeeded",
  "privacyFloor": 67,
  "maxExposureTier": "Undressed",
  "allowMidEncounterJoin": true,
  "allowPartialDepartureContinuation": true,
  "reResolveOnMaterialChange": true
}
```

#### Resolution algorithm (pure, deterministic, zero fallback)

1. Filter all pinned `Active` `EncounterPolicy` entries whose `match` axes match the derived `(Setting, Exposure, Time, Origin, Company.OtherManCount, Company.HusbandRole)` AND whose optional `match.when` CEL expression evaluates to `true` over `(state, participantBindings)`.
2. Select the highest `priority` among matching policies (with optional deterministic specificity tie-break **only** if explicitly ordered by priority — **recommended: strict unique highest `priority`**, so two equal-priority matches fail loudly!).
3. **Failure modes (NO fallback, NO default policy):**
   - `0` matching policies → throw `DRAMA-CFG-002` naming the exact derived 5-axis tuple and `Company` counts.
   - `> 1` matching policies tied at the highest `priority` → throw `DRAMA-CFG-002` naming all tied policy IDs and the derived axes.
4. **Catalog validator rule (V-015):** static coverage lint warns/errors at pack validation if any reachable `(Setting, Exposure, Time)` combination with `otherManCount = 1..maxOtherMen` has no covering policy or has overlapping equal-priority rules.
5. **Initial seeded policy matrix (exact parity for 1-man + clean dynamic scaling for Time & 2..N men):**

| Policy ID | Setting | Exposure | Time | OtherMen | Priority | Budget | FinishAllowed | FinishPolicy | RoutePolicy | PrivacyFloor |
|---|---|---|---|---|---:|---:|---|---|---|---|
| `policy.private.brief.one` | Private | None | Brief | 1 | 100 | 2 | true | `SingleFinishEnds` | `RouteIfNeeded` | 50 |
| `policy.private.some.one` | Private | None | Some | 1 | 100 | 3 | true | `SingleFinishEnds` | `RouteIfNeeded` | 67 |
| `policy.private.long.one` | Private | None | Long | 1 | 100 | 5 | true | `SingleFinishEnds` | `RouteRequired` | 67 |
| `policy.private.brief.shared` | Private | None | Brief | 2..9 | 110 | 3 | true | `SingleFinishEnds` | `RouteIfNeeded` | 50 |
| `policy.private.some.shared` | Private | None | Some | 2..9 | 110 | 4 | true | `AllActiveMenMustFinish` | `RouteIfNeeded` | 67 |
| `policy.private.long.shared` | Private | None | Long | 2..9 | 110 | 6 | true | `AllActiveMenMustFinish` | `RouteRequired` | 67 |
| `policy.public.covered.brief` | Public | Covered | Brief | 1..9 | 100 | 2 | true | `SingleFinishEnds` | `RouteIfNeeded` | 0 |
| `policy.public.covered.some-long` | Public | Covered | Some,Long | 1..9 | 100 | 3 | true | `SingleFinishEnds` | `RouteIfNeeded` | 0 |
| `policy.public.exposed.any` | Public | Exposed | Brief,Some,Long | 1..9 | 100 | 2 | true | `SingleFinishEnds` | `CurrentOnly` | 0 |

*(All budgets, finish policies, and floors above are **proposed initial seeded values** editable in the guided `EncounterPolicy` editor; exact starting numbers and `FinishPolicy` defaults are surfaced in Decision Queue §10 DQ-2/DQ-3.)*

### 5.5 Dynamic `EncounterBinder` and storylet binding contracts

Replaces cast-order `RoleBinder` indexing (`RoleBinder.cs:36-47, 112-143`) and fixes the `StoryletSelector.cs:1330`
GUID-sort bug permanently.

#### `Storylet.ParticipantSpec` payload (required on every Storylet via migration; validated by `PayloadSchemaValidator`)

```json
{
  "otherMen": {
    "mode": "None | Exact | AtLeast | AllCurrent",
    "min": 1,
    "max": 1,
    "scope": "AnyEligiblePool | CurrentEncounterOnly | OutsideCurrentEncounter",
    "symmetricSlots": false,
    "requiresJoinConsent": false
  },
  "husband": "Optional | RequiredAbsent | RequiredOutsider | RequiredKnownWatcher | RequiredParticipant | RequiredPresent",
  "allowInSharedEncounter": true,
  "budgetCost": 1
}
```

#### Exact binding rules by cardinality

1. **Zero other men (`mode: None`):** world, husband-wife, solo beats. Bound identically to today.
2. **One other man (`mode: Exact, min: 1, max: 1`, role name `other`):**
   - **Pre-scene (`scope: AnyEligiblePool`):** `EncounterBinder` enumerates **every** cast agent with `DramaRoles.IsOtherMan(agent.Role)` whose role eligibility CEL holds. Each eligible man produces a **distinct `Evaluation` candidate `(StoryletId, BindingKey)`** — so `display.kneel` can be proposed for Dean AND for Sam, `om.flirt` can be proposed by Dean AND by Sam, and `act.touch.clothed` binds whichever man is with her!
   - **Open encounter (`scope: CurrentEncounterOnly`, `allowInSharedEncounter: true`):** binds **only** `Active` men in the current encounter's `EncounterParticipantSet` (so an in-encounter one-man act can focus on Dean OR Sam inside a shared encounter without opening a second encounter, and can NEVER pull in an uninvited 3rd man!).
   - **Joining beat (`scope: OutsideCurrentEncounter`, `requiresJoinConsent: true`):** binds a co-located/eligible man NOT yet in the open encounter's `EncounterParticipantSet`, explicitly staging the join advance/response!
   - **Zero CEL rewrites needed on existing ~470 single-man storylets:** `bindings["other"]` simply holds the bound man's concrete `AgentId` (Dean, Sam, or Man 3..N)!
3. **Two other men (`mode: Exact, min: 2, max: 2`, role names `other`, `other2`):**
   - `EncounterBinder` enumerates all **distinct** pairs `(A, B)` (`A != B`) from the allowed scope (sorted deterministically by ordinal `AgentId`).
   - When `symmetricSlots: true` (e.g. a symmetric two-man group act where `other` and `other2` play equivalent parts), only canonical pairs `AgentId(A) < AgentId(B)` are emitted — preventing `2x` duplicate evaluations while still covering all `C(N, 2)` combinations!
   - When `symmetricSlots: false` (e.g. `compete.chooses` where `other = chosen`, `other2 = unchosen`, or `rival.one-ups` where `other2 = acting rival`, `other = leader`), ordered pairs `(A, B)` and `(B, A)` are BOTH emitted — **fixing `SECOND-OTHER-MAN-DESIGN.md §2.3` so Sam can win `compete.chooses` just as easily as Dean!**
4. **3..N other men (`mode: AtLeast` or `AllCurrent`):**
   - `AllCurrent` binds all `Active` men in the open encounter (requiring count >= `min`, <= `max` if set) as `other`, `other2`, `other3`, ... PLUS a structured `BoundOtherManIds: IReadOnlyList<string>` on `StepPlan`!
   - `ContractBuilder` renders explicit per-man naming clauses from `BoundOtherManIds` (every man named individually with his own position/action; never "the other men" as one merged body; retaining `OtherManBindingProhibition` and per-act contact/no-contact rules).
   - `StoryletSelector.TrySelect` **stops** passing an `AgentId`-sorted list to cast-index logic; `EncounterBinder` uses deterministic ordinal `AgentId` enumeration for reproducibility AND never uses cast index as identity.
   - **Bounded candidate explosion:** with single-digit `MaxOtherMen <= 9` (typically 1–3 cast, and at most 2–4 co-located in one room), `Exact(1)` emits `<= N` candidates, `Exact(2)` symmetric emits `<= C(k, 2)` where `k` is co-located/active men (for `k=3`, only 3 candidates; for `k=4`, only 6), and `AllCurrent` emits `1` candidate!

### 5.6 Unified advance, consent, joining, and display response matrix

Replaces single-pair `AcceptedAdvanceGate` + `AdvanceResponse` + singleton `DisplayResponse` with participant-scoped
`AdvanceMatrix`, `AdvanceResponseResolver`, and `DisplayResponseMap`:

| Action / Beat Kind | Initiator → Target(s) | Engine Resolution | Facts Written | Effect on Contact / Join Legality |
|---|---|---|---|---|
| **Display** (`content:display`) | `wife` → 1 or more visible viewers (`other`, or `other`+`other2` in multi-viewer display) | **Independent** `AdvanceResponse` per viewer (`accept`/`refuse`); husband witness stays on separate `DisplayWitness` seam. | Per viewer: `displayed {a: wife, b: viewer, ...}`, `advance-answered {a: wife, b: viewer, kind: 'display', verdict}`, `display-answered {a: wife, b: viewer, how: 'taken'\|'refused'}`. | **NEVER blanket contact consent.** For each viewer with `how: 'taken'`, sets `DisplayResponseMap[(wife, viewer)].Owed = true` for **that viewer ONLY** until THAT viewer commits `advance-started {a: viewer, b: wife}`. Does NOT block a different un-indebted man! |
| **Display-clearing overture** (`om.flirt`, `om.leading-question`, `om.proposition`) | `viewer` → `wife` | Standard storylet check or formal response. | `advance-started {a: viewer, b: wife, kind: 'overture'\|'formal', beat}`. | Clears `DisplayResponseMap[(wife, viewer)].Owed` for THAT viewer only. Still NOT blanket consent to contact; later act checks current willingness. |
| **Formal proposition** (`advance:formal`) | `A` → `B` (or `A` → `[B1, B2]` group proposition) | Independent target-state `AdvanceResponse` per target (`accept \| compromise \| defer \| refuse`). | Per target: `advance-answered {a: A, b: target, kind: 'formal', verdict, score}` (+ `desire-spoken` on accept, `advance-refused` on refuse, `secret-meeting` on defer). | Each accepting target has `HasAccepted(A, target) = true`. Any refusing/deferring target is **blocked** (`advance:refused:<id>` / `advance:deferred:<id>`) and NEVER bypassed by another target's yes! |
| **Spontaneous / In-Encounter Act** (`PhysicalContact.IsContact`) | `initiator` → `target(s)` (for 1-man act: partner; for multi-man act: EVERY non-initiator participant) | Evaluated **at selection time** by `AdvanceMatrix` using raw uncapped willingness against authored `EngineSettings.advanceResponse.bands[band]`. | On selected beat commit: `advance-answered {a: initiator, b: target, kind: 'act', beat, verdict: 'accept', score}` per target. | **Every** target must return `accept` for the act to be eligible! Non-accept makes that `(storylet, binding)` ineligible (`opening:response-<verdict>:<targetId>`); compromise ceiling applies per-target so lower counter-acts remain selectable. |
| **Mid-Encounter Join** (`advance:join`, e.g. `group.invite-join`, `om.ask-to-join`) | `initiator` (wife or existing man or outside man) → `joiner` (+ existing participants per DQ-4) | Independent `AdvanceResponse` for the joining man AND (if mutual-join ruled) for the wife / existing active man(s). | `advance-answered {..., kind: 'join', encounter: N, verdict}` + on unanimous accept: `encounter-joined {encounter: N, agent: joinerId, by: initiatorId, path}` + successor `encounter-frame` + new `speech-mode` baseline for joiner! | Joiner transitions `Outside → Active` in `EncounterParticipantSet`. A new man can **NEVER** silently appear in a shared act without `encounter-joined` (or an opening multi-man beat where all targets answered `accept`). |
| **Departure / Refusal mid-encounter** | `leavingMan` leaves or refuses | Storylet effect / `advance-refused` / `boundary-asserted` / movement out of room. | `encounter-left {encounter: N, agent: leavingMan, reason: 'departed'\|'refused'\|'finished-left'}` + successor `encounter-frame`. | Transitions that man to `Departed` (or `Declined`). Remaining active participants continue if `policy.AllowPartialDepartureContinuation && remainingActiveMen >= 1`; otherwise encounter closes! |

**Critical bug fix baked into §5.6:**
- `AgentDirector.Decide` checks `DisplayResponseMap.IsOwedFor(wifeId, agentId)` per **specific agent ID**, NOT `agent.Role == "other"` (`[code: AgentDirector.cs:242]`).
- `AdvanceResponseResolver.Willingness` moves all hardcoded formula weights (`0.45/0.35/0.20`, `0.40/0.25/0.20/0.15`, role terms, `DeferralMinutes`) into persisted UI-backed `EngineSettings.advanceResponse` (or authored CEL) and removes the silent `0m` dyad fallback and `catch(DRAMA-CEL-003)` couple fallback! (If a pair genuinely has no couple — e.g. unmarried cast — use explicit `state.SpouseOf(targetId) is not null` before reading `CoupleItem`, never `catch(DRAMA-CEL-003)`!)

### 5.7 Director, manager, scheduler, and single pre-pick legality/routing pipeline

Replaces the split between `StoryletSelector` (`RouteExposureBlockedActs = true`), dead `EncounterManager.Check`, and
post-pick `ResolveExposureSelection` (`[code: DramaStepOrchestrator.cs:7498; EncounterManager.cs:71]`) with **one**
ordered pre-pick pipeline where the manager's pick is never replaced afterwards:

```text
Step 0: Load head state, pinned catalog, active encounters, ObserverContext (engine-only)
Step 1: WorldAdvancer + DriftApplier + IntentionCalculator (unchanged pure core)
Step 2: EncounterBinder.Enumerate -> candidate list of (StoryletEntry, BindingMap, BoundOtherManIds, TargetEncounter?)
        (NOTE: binding happens BEFORE encounter/act/finish/exposure/advance gates!)
Step 3: Hard Pre-Selection Filter (one pure EncounterLegalityEvaluator per candidate):
        3a. Hard BoundaryRules (filters, never weights — I-08)
        3b. Cooldowns & Role/Location presence (declared moves/arrivals)
        3c. Authored CEL Preconditions (evaluated with candidate's concrete bindings)
        3d. EncounterPhasePolicy & PostEncounter phase rules (using participant-set OtherMenAway)
        3e. AdvanceMatrix & DisplayResponseMap (per-target consent + per-viewer display debt)
        3f. ExposurePolicy & RoomGraph.ReadFacadeForAudience (shared single CoverZone against ALL visible outsiders)
        3g. FinishMoveSelector + FinishSelectionPolicy (keyed to THIS candidate's bound finishing man, not FirstOther)
        3h. Route-Promotion Check (PRE-PICK, ONCE):
            - If a candidate is blocked ONLY by Exposure/Cover/FrameFloor (3f), AND the encounter frame/policy permits
              a route not yet used, AND ExposureRoutePlanner finds an eligible `content:route` producer whose
              destination passes 3f for the FULL active participant set:
              * mark the blocked act `exposure:needs-route(<producerId>)` (NOT directly drawable here)
              * annotate/admit the eligible route producer as `RouteServesAct = true` (eligible to propose/reserve)
            - If no legal route exists, the blocked act stays ineligible with its exact exposure/cover failure.
Step 4: Selector Reservations & Salience Passes (preserving verified order:
        WatcherTrail -> OpenActOwnership -> WatcherFollow/WatchResponse -> FinishReservation -> FinishResolve ->
        WatcherReturn -> FinishReturn -> ReturnSettle -> PrivateRoute -> SceneExit -> Thread -> PostEncounter ->
        ThemeReservation -> FinishableLastAct -> BudgetAllocation -> CompromiseCeiling -> PlanNeeded ->
        EnforceOpenEncounterHasAction)
Step 5: If beat is reserved, opening arrival, or operator-picked -> select directly (one path).
        Otherwise -> AgentDirector.Decide:
        5a. Derive EncounterIntent directly from (EncounterAxes, EncounterParticipantSet, SituationKnowledge, PostEncounter)
            (retires broken SituationTerms/SituationResolver and dead EncounterManager pass-through).
        5b. File each drawable candidate (Eligible && Salience > 0) to its CONCRETE bound initiator
            (`candidate.Bindings[initiatorRole]`, NEVER `agents.FirstOrDefault(a => a.Role == initiatorRole)`!).
        5c. Apply per-agent DisplayResponseMap debt (`MayAnswerDisplayResponse` only for the specific man who owes it).
        5d. AgentPolicy.Propose per agent using UI-backed `EngineSettings.director` weights + seeded `director.agent-tiebreak`.
        5e. TurnScheduler.Next(proposals, roundActed) with full-round reset (single scheduler; D-294 stays retired).
Step 6: Manager's pick is LAW -> pinned directly to StepPlan with ZERO post-selection substitution or fallback loop!
        (`ResolveExposureSelection` is DELETED.)
```

**Why this resolves both invariants simultaneously:**
- "The gates are routes, not vetoes" holds because an exposure/cover-blocked act with a valid route surfaces its named route producer **before** `AgentDirector` proposes (and reserves it via `ApplyPrivateRouteReservation`/`ApplyPlanNeededReservation` when no legal act remains).
- "The manager decides; the pick is the law" holds because `AgentDirector` only ever sees legal beats and legal routes — no post-pick wrapper can ever silently replace its decision or bypass `TurnScheduler`!

### 5.8 Participant-aware `EncounterFrame` v2, budget, finish, and lifecycle rules

#### `EncounterFrame` v2 (persisted via `encounter-frame` fact with `schemaVersion: 2`)

```text
EncounterFrame (v2)
  SchemaVersion: 2                      // canonical decimal 2; v1 facts lack this arg (read-only/replay-only)
  EncounterId: string                   // "enc:<sceneNumber>"
  SceneNumber: int
  MaterialChangeSeq: int                // 0 on open; increments on each append-only successor frame
  WifeAgentId: string
  HusbandRole: Absent | Outsider | KnownWatcher | Participant
  HusbandAgentId: string?
  ParticipantIdsCsv: string             // canonical ordinal-sorted active+finished other-man IDs (string for FactArgs!)
  Setting: Private | Public
  Exposure: None | Covered | Exposed
  TimeBand: Brief | Some | Long
  Origin: Spontaneous | Planned
  PolicyId: string
  PolicyVersion: int
  ActBudget: int
  FinishAllowed: bool
  FinishPolicy: SingleFinishEnds | AllActiveMenMustFinish | MinFinishes
  MinFinishesRequired: int?
  BudgetReason: string
  LocationPolicy: CurrentOnly | RouteIfNeeded | RouteRequired
  RouteRequired: bool
  MayRouteToPrivate: bool
  PrivacyFloor: decimal
  OpenSceneLocationId: string
  CurrentLocationId: string
  RouteDestinationId: string?
  RouteCompletedAtStep: int?
```

*(Note on `FactArgs`: per `DATA-MODEL §6.3` and `[code: FactArgs.cs:20]`, every fact argument MUST be a `string` or
`decimal`. Booleans stay `0m`/`1m`; participant ID sets serialize as a deterministic canonical delimiter-joined string
— e.g. sorted GUIDs joined by `";"` validated not to contain `";"` — paired with explicit per-actor `encounter-joined`
and `encounter-left` facts!)*

#### Lifecycle & successor-frame rules

1. **Opening:** resolved ONCE on the opening intimate act via `EncounterAxesDerivation` + `EncounterPolicyResolver`, written by `SceneLifecyclePass` beside `scene-open` and per-participant `speech-mode` facts.
2. **Material change → append-only successor frame:** when an explicit event materially changes the encounter (`RouteApplied`, `encounter-joined`, `encounter-left`, or an in-scene axis change such as a visible outsider entering a Private room → `Public`, or a cover breaking, or `TimeBand` shifting), `SceneLifecyclePass` appends a successor `encounter-frame` with `MaterialChangeSeq + 1`:
   - `EncounterId` and `SceneNumber` **NEVER change** (same encounter identity).
   - `ActsLanded` is **NEVER reset** — `EncounterBudgetAccountant` counts distinct committed `StepIndex` values with Engine `intimacy-step` facts stamped with `scene: SceneNumber`, weighted by each beat's `budgetCost`, regardless of earlier frame revisions!
   - Remaining budget = `Math.Max(0, successorFrame.ActBudget - actsLanded)`. If a material change shrinks budget below `actsLanded` and `FinishAllowed` is true, `FinishPending` becomes true immediately; if `FinishAllowed` becomes false (e.g., cover lost in plain sight), the encounter routes out or closes by interruption.
3. **Joining (`encounter-joined`):** requires unanimous accept from `AdvanceResponseResolver` (`kind: 'join'`). Writes `encounter-joined {encounter, scene, agent, by, path}`, appends successor `encounter-frame` with the expanded `ParticipantIdsCsv` (and re-resolved policy if `OtherManCount` crossed a policy rule boundary!), AND draws/commits a `speech-mode` fact for the newly joined man! Does NOT open a second scene or reset `ActsLanded`.
4. **Leaving (`encounter-left`):** when one other man leaves the location, refuses, or departs after finishing:
   - Writes `encounter-left {encounter, scene, agent, reason}` and closes ONLY `(wife, leavingMan)`'s `act-in-progress` (`how: 'separated' | 'refused'`).
   - If `policy.AllowPartialDepartureContinuation` is true AND at least one `Active` other man remains co-located with the wife, the encounter **continues** with a successor `encounter-frame` (removing `leavingMan` from active participants); otherwise the encounter closes (`separation` / `declared`).
   - Fixes `[code: SceneBoundary.cs:632]` (`GroupCloseReason`'s `!AllTogether` premature close)!
5. **Finish (`finish`):**
   - `FinishMoveSelector.ForState` and `FinishSelectionPolicy.WifeHeat` take the **specific bound finishing man's `AgentId`** (never `FirstOtherAgentId`).
   - `FinishPending` is derived cleanly from `(frame.FinishAllowed && frame.ActBudget > 0 && actsLanded >= frame.ActBudget && !FinishPolicySatisfied(frame, facts))`.
   - When Man A commits a terminal HIS `finish`:
     - **Per-finisher release (`PostCrossing.ReleaseFinisher`):** Man A's arousal/tension release immediately; Man A transitions `Active → Finished`.
     - **FinishPolicy check:**
       - `SingleFinishEnds`: policy satisfied → `scene-close {reason: 'satiety'}` + **encounter-end release** (wife & husband).
       - `AllActiveMenMustFinish`: satisfied iff every active other man in `EncounterParticipantSet` has a terminal `finish` in `SceneNumber` (or departed). While Man B is still `Active`, the encounter stays open, Man A is marked `Finished` (cannot finish again this scene; may stay/watch/depart), wife's arousal does **NOT** receive full encounter-end drop yet, and `FinishPending` stays true for Man B!
       - `MinFinishes`: satisfied iff distinct finishing men >= `MinFinishesRequired` (or all active men finished).
     - On `scene-close`, `SceneLifecyclePass` closes `act-in-progress` for **EVERY** participant in `EncounterParticipantSet` (fixing `[code: SceneBoundary.cs:524]`).
6. **Resolve (`finish-resolved`):**
   - `FinishUnresolved` checks whether any terminal HIS `finish` in the closed encounter lacks a subsequent `finish-resolved` for that encounter (`scene: SceneNumber`). One resolve beat can resolve a single finish or combined residue for the encounter (carrying `scene: SceneNumber` and all finishers' residue in `FinishMemory`!).
7. **Watcher Return (`conceal.watcher.return`) & Wife Return (`finishresolve.return`):**
   - Unchanged D-378 strict ordering: `WatcherReturnPending` holds `FinishReturnPending` until `watcher-returned` commits.
   - `FinishMemory` collects **all** terminal finishes and resolves of `SceneNumber` (naming each man and his landing/residue cleanly in her return private and in a watching husband's `PrivateDirectives`, never only `FirstOtherAgentId`!).
8. **Post-Encounter (`PostEncounterState`):**
   - Scoped to the closed encounter's `OtherManIds` (`OtherMenAway`), read from `SceneNumber`'s `EncounterFrame` (or `scene-open` participants), NOT `FirstOtherAgentId`!
   - `MaxBeats` and `WorldBeatsBeforeRealization` move into UI-backed `EngineSettings.postEncounter` (replacing C# constants `[code: PostEncounterState.cs:64-71]`).

### 5.9 Exact fact/argument shapes, payload classes, CEL paths, validation, and diagnostic codes

#### New / updated canonical facts (strict `string | decimal` args per `FactArgs`)

| FactTypeId | Channel | Provenance | Args (`string \| decimal` only) | Semantics |
|---|---|---|---|---|
| `encounter-frame` (v2) | `Private` | `Engine` | `schemaVersion: 2`, `encounter`, `scene`, `seq`, `wife`, `husbandRole`, (`husband`?), `participants` (sorted `";"`-joined OM IDs), `setting`, `exposure`, `timeBand`, `origin`, `policyId`, `policyVersion`, `actBudget`, `finishAllowed` (0/1), `finishPolicy`, (`minFinishes`?), `budgetReason`, `locationPolicy`, `routeRequired` (0/1), `mayRouteToPrivate` (0/1), `privacyFloor`, `openSceneLocationId`, `currentLocationId`, (`routeDestinationId`?), (`routeCompletedAtStep`?) | Authoritative encounter frame; append-only on route or material change; latest by `seq`/journal order wins. |
| `encounter-joined` | `Private` | `Engine` | `encounter`, `scene`, `agent`, `by`, `path` | Records explicit consented entry of an additional participant into an open encounter. |
| `encounter-left` | `Private` | `Engine` | `encounter`, `scene`, `agent`, `reason` | Records one participant leaving/refusing without necessarily closing the encounter for remaining participants. |
| `cover` (participant-aware) | `Private` | `Engine` | Existing `a`, `b`, `kind`, (`scope`?) PLUS optional `participants` (`";"`-joined IDs) & `scene` | `ConcealmentState.InForce` reads `participants` when present (else `a`, `b`), uniting all covered members in one `ConcealmentRecord` group without overwriting `byAgent[wife]`. |
| `advance-answered` (extended) | `Private` | `Engine` | `a` (initiator), `b` (target), `kind` (`formal\|display\|act\|immediate\|join`), `beat`, `verdict`, `score`, (`encounter`?) | One row per target answered; `join` carries `encounter`. |
| `display-answered` (unchanged shape, multi-viewer safe) | `Private` | `Engine` | `a` (wife), `b` (viewerId), `what`, `how` (`taken\|refused`) | One row per viewer; `DisplayResponseMap` indexes per `(wifeId, viewerId)`. |
| `scene-open` / `scene-close` | `Public` | `Engine` | Existing `a`, `b`, `scene`, `loc`, `reason`, (`c`, `d`...) PLUS `participants` (`";"`-joined all inner-circle IDs) | Preserves backward readability while removing positional-char identity fragility. |

#### New / extended CEL paths & functions (pure, `decimal`/`bool`, registered in `CelTypeChecker` + `CelFunctions`)

| Function / Path | Signature | Meaning |
|---|---|---|
| `visible_alone(a, b)` (refined) | `(Agent, Agent) -> Bool` | Refined **only via explicit inner-circle rule** or kept strictly 2-person while adding `circle_private(a, b)` / `no_visible_outsiders(a)`: **RECOMMENDED — keep `alone(a, b)` strictly 2-person, add `no_visible_outsiders(x)` (checks no non-concealed outsider outside the active encounter's inner circle is at `x`'s location), and add `encounter_participants_count()` (`decimal`), `in_encounter(x)` (`bool`), `encounter_setting()` (`string`), `encounter_exposure()` (`string`), `encounter_time()` (`string`), `participant_finished(x)` (`bool`)!** Keeping `alone(a,b)` untouched and explicitly auditing every caller of `visible_alone`/`unobservable`/`finish_unobservable` obeys the shared-primitive rule (`AGENTS.md`). |
| `unobservable(a, b)` & `finish_unobservable(a, b)` (refined with consumer proof) | `(Agent, Agent) -> Bool` | Ignores agents who are **co-participants inside the same open `EncounterParticipantSet`** (and for `finish_unobservable`, also ignores concealed observers). A visible **outsider** still makes both `false`! |

#### Validation rules & diagnostic codes

| Code | When Raised | Fail-Fast Details Required |
|---|---|---|
| `DRAMA-CFG-001` | Missing pinned catalog entry or version drift | Kind, EntryId, SessionId, pinned vs found version. |
| `DRAMA-CFG-002` | Missing/invalid config, over-limit cast (`otherMen.Count > setup.MaxOtherMen` or `> EngineSettings.Cast.MaxOtherMenCeiling`), duplicate `AgentId`s, 0 or ambiguous tied `EncounterPolicy` matches, missing `EngineSettings` subsection/band/threshold, unknown belief template, invalid `ParticipantSpec`, invalid `CoverZone` capacity | Kind/Subsystem, EntryId, field name, exact offending IDs / derived axes / tied policy IDs. |
| `DRAMA-CFG-003` | Missing/corrupt required runtime fact (`encounter-frame` on open scene, `speech-mode`, missing `content:watcher-return` storylet) | FactType, FactId, missing/bad argument key. |
| `DRAMA-SEL-001` / `DRAMA-SEL-002` | No selectable storylet / open encounter has no legal act, finish, or reserved route | Full `EligibilityReport` listing every `(StoryletId, Binding)` and failed clauses. |
| `DRAMA-FINISH-001` | Finish menu empty or chooser returned key outside permitted menu | Finishing man ID, open act, permitted keys, chosen key. |
| `DRAMA-JRN-001` | Hash mismatch, missing step delta, or **corrupt `PlanJson`/`RendersJson`/`FactsJson`** (replacing the 6 silent `catch (JsonException)` swallows!) | SessionId, StepIndex, column name, expected vs recomputed hash. |
| `DRAMA-MIG-001` *(new)* | Attempt to `PlayStepAsync` or `RetryStepAsync` on a v1 pre-refactor session under v2 runtime | SessionId, stored `EngineSchemaVersion` (1), required version (2), explicit guidance: session is replay/inspect-only; start a new session. |
| `GEN-001`..`GEN-011` | Existing genesis validation + cardinality check on pool roles & `maxOtherMen` | Exact agent IDs / pair IDs / role slots. |

### 5.10 Prompts, ActorView, memory (D-500), belief evidence (D-514), speech, wardrobe, verification & repair

- **`ActorView` & `ViewBuilder`:** keep strict Rule-7 isolation (`Public` at scene, `Covert` own + noticed, `Private` own named args only, `Backstory` excluded). Extend `BeliefView` with optional `Evidence: string?` (D-514).
- **`Belief` / `BeliefUpdate` / `BeliefEvidence` / `BeliefWriter` (D-514 integrated into Phase 6):**
  - Add `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Evidence = null` as trailing optional parameter on `Belief` and `BeliefUpdate` — **old snapshots/deltas serialize byte-identically (hashes unchanged!)**.
  - Pure `BeliefEvidence.Extract(fact)` projects writer-safe `what` from perceived `discovered` / `evidence-found` / `confessed` facts (and from watched act/finish facts for watcher pretence beliefs), never leaking IDs, confidence, level, pretence, or gravity.
  - `BeliefWriter` renders concrete `discovered` when `Evidence != null` and keeps D-506 suppression when `Evidence == null`!
- **`WifeCharacterKnowledge`:** extend from hardcoded "the two men" (`other ??= agent` `[code: WifeCharacterKnowledge.cs:36]`) to **all cast other men** (plus husband): husband always full `Text`; each other man full `Text` + `SexualTraitGuide.Pair` **if and only if** `PostCrossing.HasCrossed(state.Facts, wifeId, man.AgentId)`, else `AppearanceText` + "has not yet been with `<name>`"!
- **`DialoguePlanner` & `SpeechMode` (D-437/D-512/D-525):** unchanged 4-axis model; extend `SceneLifecyclePass` so a man joining an open encounter via `encounter-joined` receives his seeded `speech-mode` baseline on the join step, and `SpeechBands` renders per bound speaker (works for 2, 3, or N speakers; validate `sectionBudgets.speech` for 3–4 speakers in targeted tests!).
- **`ContractBuilder` & `ActStaging`:** generalize `OtherManTargetClause`, `FinishMemory`, `WatcherPovPosition`, and `ContractRequest` from singular `OtherAgentId` to `BoundOtherManIds` + full `EncounterParticipantSet` + multi-finish memory!
- **`DramaStepOrchestrator.Retry` (Bug Fix in Phase 6 / Phase 1):** fix the production semaphore deadlock (`[code: DramaStepOrchestrator.Retry.cs:695, 746]`) by having `RetryStepCoreAsync` call an internal `PlayStepCoreAsync` (already inside the session gate) instead of re-entering public `PlayStepAsync`!

### 5.11 `StateCommitter` decomposition into 9 pure deterministic passes

`StateCommitter.cs` (currently 2,003 lines `[code: StateCommitter.cs]`) is NOT deleted — its deterministic delta
composition (`Compose` / `ApplyDelta`) is preserved intact so `JournalReplay` stays 100% compatible. Instead,
`CommitCore` is decomposed into **9 narrow, independently testable pure passes** consuming a versioned **`CommitContext`**
(replacing the 19-argument positional `CommitInput`) and an explicit **`PlanCommitDirective`** built during planning (so
commit stops parsing CEL effect strings with `.Contains(...)`!):

```text
CommitContext (versioned record; replaces 19-arg positional CommitInput)
  SchemaVersion: int
  State: DramaState
  Plan: StepPlan                        // carries PlanCommitDirective (IsAuthoritativeAct, PlannedRungCode,
                                        // AdvanceResponses[], VerifiedRungEarned, RouteApplied, PendingFrame,
                                        // PendingSpeechModes, PendingJoin/Leave)
  Storylet: StoryletEntry
  Catalog: CommitCatalogSlice           // FactTypes, Recognizers, Storylets, Timeframe, Locations, LocationPrivacy, CommitSettings
  Session: SessionSettings
  Runtime: CommitRuntimeSlice           // Noticing, Recent, LiveArenas, NightSkipMinutes, WithheldOutcomeCheckIds, SceneSatiety
  NextFactId: Func<string>
```

#### Exact 9-pass execution order (preserving verified stage dependencies)

| Pass | File / Owner | Exact Responsibility | What It Eliminates from Old `StateCommitter.cs` |
|---:|---|---|---|
| **1** | `ExtractionClaimGate` | Filters/validates reconciled extraction facts (withheld interpretive keys, unknown agent args, D-124 stance regression, authoritative-act refusal/rung protection via `PlanCommitDirective.IsAuthoritativeAct` — NOT `.Contains("intimacy-step")`). **Every dropped claim is logged in `FactRejections` + `CommitStep`!** | Removes silent unlogged filtering (`StateCommitter.cs:195-235`) and CEL substring outcome inference (`:175-195`). |
| **2** | `EffectComposer` | Stage 0 declared relocation/arena arrivals + Stage 1 storylet/outcome/engine `ExtraEffects` (honoring `PlanCommitDirective.VerifiedRungEarned` & `WithheldOutcomeCheckIds`) + Stage 2a `FactType.Effects` + `FactArgs` normalization. | Removes raw string check for contradictory engine refusal (`:385-397`) — planning never emits an act-contradicting refusal when `AcceptedAdvanceGate` runs pre-pick (and `PlanCommitDirective` guards any legacy replay/retry). |
| **3** | `PresenceIntegrityPass` | Runs `PresenceResolver`, `GatheredIntegrity`, `PairPlacementIntegrity` (generalized to `ParticipantPlacementIntegrity`), updating `workingLocations` and emitting `moves` + `PresenceRejections`. | Isolates all location/movement integrity in one testable pass (`:455-555`). |
| **4** | `PerceptionAndBeliefPass` | Stage 2b fact influence (`Perceivers`, `Belief` updates before influence effects), **D-514 `BeliefEvidence` stamping** (`WithEvidence`), and Stage 2c `SightingWriter` using participant-aware `ConcealmentState`. | Adds D-514 evidence cleanly; isolates perception from commit bookkeeping (`:595-745, 1563-1738`). |
| **5** | `WatcherAndKnowledgePass` | Stage 2d `WatcherPass` (consuming pre-planned/pure watcher verdict with D-514 concrete watched-act evidence for pretence belief!), Stage 2e-bis `AffairSuspicion`, Stage 2e `HusbandAcceptancePass`, Stage 2b-ter `PostCrossing.Apply` (per-pair crossing), Stage 2b-bis `BetrayalPass` (per bound participant). | Separates knowledge/watcher/betrayal projections and removes un-evidenced `discovered(...)` belief construction (`:748-920`). |
| **6** | `WorldProjectionPass` | Stage 2f `ArenaPass`, Stage 2g `GroupPass` (upgraded to participant-set facts), Stage 3 `Storylet.Milestones`, Stage 5 `Cooldowns`, Stage 4 `ArcRecognizer` (either cleanly returning recognized `Arcs` or explicitly reconciled with `DATA-MODEL §6.1` per DQ-11!). | Ends the 4 redundant `BuildState` calls (`:1011-1045`) via a lightweight `WorkingStateView` overlay! |
| **7** | `SceneLifecyclePass` | Stage 6 `SceneBoundary.Apply` (participant-set open, `encounter-joined`, `encounter-left`, per-participant `act-in-progress` open/close, `EncounterFrame` v2 initial + successor writes, mid-scene joiner `speech-mode`, `FinishPolicy`-governed close, `climax-event`) + Stage 6a-prelude `WatcherReturn.Decide`. | Fixes `GroupCloseReason` premature close, missing terminal-finish close, and orphaned 2nd-man `act-in-progress` (`SceneBoundary.cs:524, 632`). |
| **8** | `PostEncounterAndBookkeepingPass` | Stage 6a `PostCrossing.Release` (split into per-finisher release vs encounter-end release!), Stage 6a-bis `PostCrossing.MarkUnfinished`, Stage 6b `AwakeningDrift`, `BeatBookkeeping`, `Anticipation`, Stage 6c `DyadHistory`, Stage 6d `DayCycle` — all reading UI-backed `EngineSettings.commit` instead of C# constants! | Moves 50+ journal constants out of C# into persisted config; fixes multi-man finish release. |
| **9** | `StateComposer` | Single final `Compose(...)` + `StateCommitter.ApplyDelta(...)` (EXACT same canonical delta/RNG/belief/fact/cooldown composition). | Single `BuildState` call at end of commit; guarantees 100% `JournalReplay` & `StateHasher` parity! |

**Equivalence rule:** before extracting each pass in Phase 6, write a byte-identical `StateHash` + `CommitStep` order
equivalence test comparing pre-split and post-split commits on recorded multi-step fixtures (single-man, watcher,
refusal, route, shared 2-man, day-end).

### 5.12 Persistence, schema versioning, old-session/replay policy, and UI-backed configuration

#### Persistence & schema versioning
- Add additive column `EngineSchemaVersion INTEGER NOT NULL DEFAULT 1` to `DramaSessions` (`SqlitePersistence.InitializeAsync` `ALTER TABLE` migration, exact same pattern as `ResolvedSetupJson` in `DATA-MODEL §2.3`). Existing rows automatically carry `1`; new sessions created under the refactored engine write `2`.
- Add `MaxOtherMen` to `ScenarioSetup` payload (validated required on v2 setups; v1 pinned setups remain readable for replay/inspection).
- Add new catalog kind `EncounterPolicy` (`DramaCatalogEntries`, `Kind = 'EncounterPolicy'`).
- Extend `EngineSettings` with required persisted subsections (all editable in the guided `EngineSettings` editor — **zero** behavior config in `appsettings*.json`!):
  - `cast`: `{ maxOtherMenCeiling }`
  - `encounter`: `{ privatePrivacyFloor, timeBandMatrix }`
  - `director`: `{ proposalThreshold, openActContinuation, registerContinuation, goalAlignments, displayAlignmentBase, displayAlignmentScale, feasibilityBase, feasibilityRiskDivisor }`
  - `advanceResponse`: existing `bands[]` PLUS `{ willingnessWeights, roleWeights, deferralMinutes }`
  - `finish`: `{ intenseWifeHeatThreshold, dominanceMargin, overrideArousal, overrideThrill, overrideSelfRegard, facialIntensity }`
  - `postEncounter`: `{ maxBeats, worldBeatsBeforeRealization }`
  - `commit`: `{ release, bookkeeping, awakening, acceptance, watcher, anticipation, suspicion, rebuff, dyadHistoryNightGapMinutes }`
  - `selector`: `{ sceneOrdinaryInterestCap, nearCatchAdjacencyBonus, finishAtCeilingMultiplier, budgetFinishBonus, alternationRun, husbandRotationBeats, recentRepeatWindow, minimumBeatsBeforeClosing, thread, themes }` *(reconciling D-209 cooldown/timer rules per operator ruling!)*

#### Complete behavior-constant vs infrastructure taxonomy (`[code]` verified)

| Category | Verified Sites `[code]` | Treatment |
|---|---|---|
| **A. Runtime behavioral controls (VIOLATIONS of no-fallback / UI-backed config)** | 123 `public const` params across `AgentPolicy`, `AdvanceResponse`, `FinishMoveSelector`, `FinishSelectionPolicy`, `PostEncounterState`, `CompletionCheck`, `StoryletSelector`, `SceneThread`, `ThemeArc`, `ThemeIgnition`, `DisplayRisk`, `DisplayWitness`, `FacadeCover`, `CrossingUtility`, `StopPointPolicy`, `SituationModifiers`, `WatcherPass`, `HusbandAcceptance`, `PostCrossing`, `BeatBookkeeping`, `AwakeningDrift`, `Anticipation`, `AffairSuspicion`, `Rebuff`, `SecretMeeting`, `DyadHistory`; silent dimension defaults (`0m`/`50m`) in `AgentPolicy.cs:277-302` & `AdvanceResponse.cs:337-350`; dead `"full"` fallback in `DramaStepOrchestrator.cs:7899`. | Move into persisted UI-backed `EngineSettings` subsections (or authored CEL where appropriate) with `PayloadSchemaValidator` checks and `DRAMA-CFG-002` fail-fast on absence. No code defaults! *(Staged cleanly across Phases 1, 3, 4, 5, 6 so each subsystem migrates its own config with its tests.)* |
| **B. Silent journal corruption swallows (BUGS)** | `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466` (`catch (JsonException) { return null/false; }`). | Replace with strict deserialization throwing `DRAMA-JRN-001` naming step index and column (identical to `ActorMemoryBuilder.cs:134` and `DramaReplayer.cs:137`). |
| **C. Legitimate infrastructure, structural invariants & test fixtures (KEEP — NOT violations)** | `DayCycle.MinutesPerDay = 1440`, `SceneBoundary.NoScene = 0m`, `DimensionBandLexicon.MidFloor = 34m / HighFloor = 67m`, `StoryletSelector.WorldIntentionStrength = 1m`; D-192 optional summary LLM timeout catches (`DramaStepOrchestrator.cs:2989-3011`); typed projection-lag catches (`CompatibilityProjector.cs:68`, `DramaStepOrchestrator.Projection.cs:79, 107`); diagnostic-enrichment re-throws (`CheckResolver.cs:187`, `ExposureRisk.cs:177`); validator/editor/replay exception-to-diagnostic converters (`CatalogValidator`, `PayloadSchemaValidator`, `DramaReplayer`, `JournalReplay`, `DirectorPanelView`); test-only fixture helpers inside `DreamGenClone.Tests`. | Keep intact; document explicitly in the architecture guard test so future audits never conflate them with behavior fallbacks. |

#### Old-session, old-journal, state-hash, and replay policy
- **Old sessions (`EngineSchemaVersion == 1`) are READ-ONLY / REPLAY-ONLY:**
  - `DramaReplayer.ReplayToAsync`, `JournalReplay.Apply`, `drama-replay`, `drama-state`, `drama-steps`, `DramaSessionInspector`, `DramaWorkspace` transcript reading, `DramaSceneImageNarrativeContext`, and `DramaSceneImageWardrobeContext` continue working **byte-identically** with zero hash drift (guaranteed by `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` on any additive state/belief field and read-only support for v1 `encounter-frame` facts in `DirectorPanelView`).
  - Attempting `PlayStepAsync`, `RetryStepAsync`, or `RetryProseAsync` on a v1 session under the v2 engine fails fast with **`DRAMA-MIG-001`** before touching the journal or calling any LLM — **never** silently rebinding v1 history or synthesizing v2 participant sets!
  - Existing v1 rows in `DramaCatalogEntries` stay immutable; v2 content ships as new pack versions (`drama-core@2.0.0`), preserving v1 pinned sessions' exact catalog lookups!

### 5.13 Content strategy, guided editors, headless parity, and compatibility consumers

- **Content strategy (zero combinatorial explosion):**
  - **No** `act.*.dean`, `act.*.sam`, `display.other2`, `group.dean-sam-man3` files.
  - Existing ~470 single-man storylets get `"participantSpec": { "otherMen": { "mode": "Exact", "min": 1, "max": 1, "scope": ... }, ... }` via one-time authoritative content migration (pack `2.0.0`, regenerated via `pack-manifest`, never hand-editing `pack.json`!).
  - Existing `compete.*` / `rival.*` become role-symmetric (`other` = active/winning suitor, `other2` = rival/unchosen; `symmetricSlots: false`), allowing ANY man to court, rival, or win!
  - Existing `group.*` (8 files) migrate `exposureTier`/`publicContact` from `"None"/"Open"` to real exposure tiers, add general participant-consent/join preconditions (retaining stag `offer-answered` as an allowed path), and carry standard act-family metadata so `AdvanceResponse`, `ExposurePolicy`, `RoomGraph`, and `FinishMoveSelector` work uniformly.
  - Author a minimal, high-value set of semantic multi-man beats (only what acceptance requires): `group.invite-join` (wife or active man invites co-located 2nd/3rd man to join — `advance:join`), `om.ask-to-join` (outside man asks to join — `advance:join`), `group.leave-early` (one man departs while encounter continues), `display.multi-viewer` (wife displays with 2+ men visible, independent per-viewer answers), and 1–2 `AllCurrent` 2..N-man shared contact/group acts (including a Public+Covered 2-man lap/under-table variant!).
- **Guided editors (I-16, no wireframes, `CommittedTextInput` for every text box):**
  - `StoryletEditor.razor`: add guided "Participants & Binding" card (mode/min/max/scope/symmetric/requiresJoinConsent/husband/allowInSharedEncounter/budgetCost pickers, live eligibility preview across 1/2/3 men).
  - `ScenarioDramaSetupCard.razor`: add required `MaxOtherMen` numeric field (bounded by `EngineSettings.cast.maxOtherMenCeiling`) + live cast-count validation banner + multi-other-man pair generator (automatically prompting/creating `(wife, man)` and `(husband, man)` pairs for every cast other man!).
  - New `EncounterPolicy` descriptor & guided editor (`DramaKindDescriptors.cs` + `DramaEntryEditor`): axis multi-select pickers, CEL `when` builder, priority, budget/finish/route pickers, and a **live coverage matrix preview** flagging uncovered or tied axis combinations!
  - `DramaKindDescriptors.cs`: add guided fields for all new `EngineSettings` subsections (zero raw JSON needed).
  - `DirectorPanelView.cs` / `DirectorPanel.razor`: display derived 5 axes, `EncounterParticipantSet` (with per-man membership/finish state), matched `EncounterPolicy` ID/priority, per-target `AdvanceResponse[]`, per-viewer `DisplayResponse[]`, and `ObserverContext` truth!
- **Headless Simulator parity (`HeadlessSimulator.cs`):**
  - Wire `HeadlessSimulator` through the **exact same pure Domain selection/policy/frame/exposure/advance/director pipeline** (`EncounterAxesDerivation`, `EncounterPolicyResolver`, `EncounterBinder`, `EncounterLegalityEvaluator`, `AgentDirector`, `AdvanceResponseResolver`, `DisplayWitness`, `FinishSelectionPolicy`), so `NoScriptChecksTests` and `HeadlessWhatIfPreview` stop testing a toy subset and actually exercise the operator path (P5)!
- **Compatibility consumers (zero regressions):**
  - `CompatibilityProjector` (already iterates `plan.Positions` dynamically — works cleanly for 3, 4, or N rendering positions!).
  - `DramaSceneImageNarrativeContext` & `DramaSceneImageWardrobeContext` (step-id and principal-list driven — automatically include every principal other man's wardrobe!).
  - `DramaJournalCommands` (`drama-steps`, `drama-state`, `drama-replay`, `drama-rebuild-projections` — continue reading `JournalReplay` cleanly; add `schemaVersion` display in `drama-state`).

---

## 6. Executable phased implementation plan (Phases 0–9)

Every phase below is bounded, forward-only, and directly executable without inventing architecture. No calendar
estimates. **Integration vs shippable** is stated honestly on every phase: integrated multi-man encounter behavior is
NOT claimed working until Phase 9 operator-session acceptance proves it end to end.

---

### Phase 0 — Governance, operator rulings, baseline lock, and schema-version gate

- **Objective & accepted scope:** Record operator rulings on §10 Decision Queue in `DECISIONS.md` (append-only); lock the v1→v2 session schema boundary (`EngineSchemaVersion` + `DRAMA-MIG-001` read-only gate for v1 sessions) and fix the live `RetryStepCoreAsync` semaphore deadlock (`DramaStepOrchestrator.Retry.cs:746`) before any refactor slice begins.
- **Prerequisites / dependencies:** Operator rulings on §10 (at minimum DQ-1 through DQ-12); explicit operator **go** for Phase 0 code (schema-version column + retry deadlock fix).
- **Exact files / types / members likely to change:**
  - `DreamGenClone.Infrastructure/Persistence/SqlitePersistence.cs` (`InitializeAsync`: additive `ALTER TABLE DramaSessions ADD COLUMN EngineSchemaVersion INTEGER NOT NULL DEFAULT 1`)
  - `DreamGenClone.Application/RolePlay/Drama/IDramaSessionStore.cs` (`DramaSessionRecord`: add `EngineSchemaVersion`)
  - `DreamGenClone.Infrastructure/RolePlay/Drama/Persistence/DramaSessionStore.cs` (read/write `EngineSchemaVersion`)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (guard `PlayStepAsync` on `EngineSchemaVersion`, extract `PlayStepCoreAsync`)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.Retry.cs` (`RetryStepCoreAsync:746` calls `PlayStepCoreAsync` instead of `PlayStepAsync`; guard v1 sessions with `DRAMA-MIG-001`; replace the 6 silent `catch (JsonException)` blocks in `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466` with `DRAMA-JRN-001`!)
  - `DreamGenClone.DbQuery/DramaJournalCommands.cs` (print `schemaVersion` in `RunStateAsync`)
- **Exact consumer list for shared primitives:** `DramaSessionStore` callers (`DramaSessionService`, `DramaSessionCreation`, `DramaStepOrchestrator`, `DramaGenesisService`, `DramaSceneImageNarrativeContext`, `DramaSceneImageWardrobeContext`, `DramaJournalCommands`, `DramaPersistenceTests`).
- **Data / schema / config changes & diagnostic codes:** Additive `DramaSessions.EngineSchemaVersion` (default `1` for existing rows; `1` remains active during Phases 0–7 until v2 cutover in Phase 8, OR feature-bumped to `2` at Phase 8 pack `2.0.0`); new code `DRAMA-MIG-001`; corrupt journal JSON now throws `DRAMA-JRN-001`.
- **Content & editor scope:** None.
- **Backward compatibility & migration behavior:** Existing dev DB sessions get `EngineSchemaVersion = 1` automatically via `DEFAULT 1`; zero snapshot/delta mutation; zero state-hash change.
- **Targeted tests to add / modify & production decision proven:**
  - `DramaRetryTests.RetryStep_DrawsNewValues_AndKeepsBothAttempts` — proves `RetryStepAsync` no longer deadlocks on the per-session semaphore (currently hangs!).
  - `DramaPersistenceTests` — proves `EngineSchemaVersion` persists and defaults to `1` for legacy rows.
  - `DramaStepOrchestratorTests` — proves mismatched schema version fails fast with `DRAMA-MIG-001` before any LLM call, and corrupt `PlanJson` throws `DRAMA-JRN-001` instead of returning `null`.
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~DramaRetryTests|FullyQualifiedName~DramaPersistenceTests|FullyQualifiedName~DramaStepOrchestratorTests"`
- **Docs to update in same pass:** `DECISIONS.md` (operator rulings only), `DATA-MODEL.md` §2.3 & §12 (`EngineSchemaVersion`, `DRAMA-MIG-001`), `ISSUES.md` (close retry deadlock + silent `JsonException` rows), `DRAMA-BACKLOG.md` & `HOLISTIC-STATE-2026-11-29.md` §2/§4, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** Low blast radius; `ALTER TABLE` is additive and idempotent (check `PRAGMA table_info` before adding). If a corrupt historical dev-DB row hits `DRAMA-JRN-001` in a test fixture, fix the fixture forward (never restore silent catch).
- **Exit evidence & shippable vs integration:** Independently shippable! Exit proof: `DramaRetryTests` finishes without hanging (all green), persistence/orchestrator targeted filter green, `DramaReplayer` replays an existing session byte-identically.
- **Needs explicit operator approval?** **YES** (rulings on §10 + explicit **go** for Phase 0).

---

### Phase 1 — Participant domain model, `maxOtherMen` validation, and shared-primitive groundwork

- **Objective & accepted scope:** Introduce pure Domain participant-set types, engine-only `ObserverContext`, `ScenarioSetup.MaxOtherMen` + `EngineSettings.Cast.MaxOtherMenCeiling` validation (no truncation), participant-set `ConcealmentState`, inner-circle-aware `RoomGraph.ReadFacadeForAudience` (shared single `CoverZone` fix!), and `CelFunctions` inner-circle helpers. **No change to live storylet selection order yet.**
- **Prerequisites / dependencies:** Phase 0 complete; DQ-1 (`maxOtherMen` ceiling) and DQ-9 (men-touching-each-other boundary vs content) ruled.
- **Exact files / types / members likely to change:**
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterParticipants.cs` (`EncounterParticipantSet`, `OtherManParticipant`, `HusbandParticipation`, `ParticipantMembership`, `JoinPath`, `ObserverContext`, `EncounterParticipantDeriver`)
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Catalog/ScenarioCastValidator.cs` (unique `AgentId`s, `otherMen <= setup.MaxOtherMen <= engine.Cast.MaxOtherMenCeiling`, pool cardinality check)
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs` (`MaxOtherMen`), `EngineSettings.cs` (`CastSettings`)
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs` & `CatalogValidator.cs` (validate `MaxOtherMen`, `CastSettings`, pool cardinality)
  - `DreamGenClone.Domain/RolePlay/Drama/Genesis/GenesisDraftBuilder.cs` (`ValidateSetup`: fix `CastFills` existence-only check to real pool cardinality!)
  - `DreamGenClone.Domain/RolePlay/Drama/State/Concealment.cs` (`InForce`: read `participants` arg on `cover` facts while preserving `(a, b)` v1 compatibility; never overwrite `byAgent[wife]` across shared members!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/RoomGraph.cs` (`ReadFacadeForAudience`: **intersect all visible audience roles on ONE shared `CoverZone`**, add `CoverZone.MaxCoveredParticipants` if ruled, normalize `other*` vantage role)
  - `DreamGenClone.Domain/RolePlay/Drama/Cel/CelFunctions.cs`, `CelTypeChecker.cs`, `CelEvaluator.cs` (add `no_visible_outsiders`, `encounter_participants_count`, `in_encounter`, `participant_finished`; extend `unobservable`/`finish_unobservable` to respect active `EncounterParticipantSet` co-participants!)
  - `DreamGenClone.Web/Application/RolePlay/Drama/DramaSessionCreation.cs` (invoke `ScenarioCastValidator` before session header creation)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`, `ScenarioDramaSetupCard.razor` (expose `maxOtherMen` and `EngineSettings.cast.maxOtherMenCeiling`)
- **Exact consumer list for shared primitives (mandatory grep + test per family):**
  - `ConcealmentState.InForce`: `CelFunctions` (`Together`, `VisibleAlone`, `Unobservable`, `FinishUnobservable`, `Sees`, `Hidden`), `ActSituationDerivation`, `ExposureContextReader`, `DisplayAudience`, `AffairPlacement`, `StoryletSelector.ApplyFacadeCover`, `SightingWriter`, `WatcherPov`, `WatcherPass`, `ViewBuilder`, `FacadeCover`.
  - `RoomGraph.ReadFacadeForAudience`: `StoryletSelector.ApplyFacadeCover`, `SceneBriefBuilder`, `DeterministicVerifier.CheckFacadeSightline`.
  - `CelFunctions.Unobservable` / `FinishUnobservable`: all storylet preconditions calling them (`act.*`, `finish.*`, `conceal.*`, `group.*`).
- **Data / schema / config changes & diagnostic codes:** `ScenarioSetup.maxOtherMen` (required int), `EngineSettings.cast.maxOtherMenCeiling` (required int, recommended `9`), optional `CoverZone.maxCoveredParticipants`; `DRAMA-CFG-002` for over-limit cast / duplicate IDs / missing setting.
- **Content & editor scope:** Add `cast.maxOtherMenCeiling` to `content/drama/EngineSettings/engine.md` and `maxOtherMen` to The Party & Campground `ScenarioSetup` entries; update `ScenarioDramaSetupCard.razor` and `DramaKindDescriptors.cs`.
- **Backward compatibility & migration behavior:** Old v1 `cover` facts (`a`, `b`, no `participants`) still parse identically in `ConcealmentState.InForce`; v1 `DramaState` replay unaffected.
- **Targeted tests to add / modify & production decision proven:**
  - `ScenarioCastValidatorTests` (1/2/3/9 men pass; 10 or `> maxOtherMen` fails `DRAMA-CFG-002` naming every cast ID; duplicate ID fails; no truncation).
  - `EncounterParticipantDeriverTests` (pure derivation from open/join/leave/finish facts; hidden observer excluded from inner circle).
  - `ConcealmentMultiParticipantTests` (3-person `cover` unites wife+Dean+Sam in one group; wife is not overwritten).
  - `RoomGraphTests` (**regression for the multi-zone bug:** Zone A hides from husband only + Zone B hides from guests only → `ReadFacadeForAudience` MUST return `null`! Single Zone C hiding from both → returns worst sightline on Zone C!).
  - `CelFunctionsInnerCircleTests` (co-participant Sam does NOT fail `unobservable`/`finish_unobservable` inside shared encounter, while uninvolved outsider Sam DOES fail them; `alone(a,b)` unchanged).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~ScenarioCastValidatorTests|FullyQualifiedName~EncounterParticipantDeriverTests|FullyQualifiedName~RoomGraphTests|FullyQualifiedName~FacadeCoverCapacityTests|FullyQualifiedName~TogetherConcealmentTests|FullyQualifiedName~OccupancyTests|FullyQualifiedName~PayloadSchemaValidatorTests"`
- **Docs to update in same pass:** `DATA-MODEL.md` (§3.2 `ScenarioSetup`/`EngineSettings`, §5.4 CEL functions), `ENCOUNTER-ENGINE-REFERENCE.md` (§4 cover/concealment), `ISSUES.md` (close `RoomGraph.ReadFacadeForAudience` & `ConcealmentState` bugs), `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** Medium blast radius because `ConcealmentState`, `RoomGraph`, and `CelFunctions` are shared primitives — mitigated by testing every listed consumer family. Note: fixing `ReadFacadeForAudience` may tighten Party room-graph sightlines if any room relied on split zones; verify against real `party.json` in `PartyRoomGraphContentTests`!
- **Exit evidence & shippable vs integration:** Independently shippable (bug fixes + additive validated domain layer). Exit proof: targeted filter green + `PartyRoomGraphContentTests` real living-room check green.
- **Needs explicit operator approval?** **YES** (first RP-engine runtime phase after Phase 0 rulings).

---

### Phase 2 — Dynamic `EncounterBinder` and per-binding candidate evaluation

- **Objective & accepted scope:** Replace cast-order `RoleBinder` pool indexing and fix the `StoryletSelector.TrySelect` GUID-sort inversion (`StoryletSelector.cs:1330`). Emit **one `Evaluation` per distinct `(Storylet, Binding)`**, move `LadderGate`/`OpeningGate`/finish-move checks **after** binding so every gate knows the concrete bound man(s), and fix `AgentDirector.Decide:175` and `AgentGoals.ForRole:21` so ANY other man (Dean, Sam, Man 3..N) can initiate, receive displays, pursue, act, compete, and win!
- **Prerequisites / dependencies:** Phase 1 complete; DQ-6 (initial content N scope) and DQ-8 (keeping `other`/`other2` as semantic pool slot names) ruled.
- **Exact files / types / members likely to change:**
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterBinder.cs` (semantic pool binding for `None`, `Exact(1)`, `Exact(2)` ordered/symmetric, `AtLeast`, `AllCurrent`)
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/Storylet.cs` (add `ParticipantSpec` payload record)
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs` & `CatalogValidator.cs` (validate `ParticipantSpec`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` (`TrySelect`: stop feeding AgentId-sorted cast into slot index; `Evaluate`: emit per-binding evaluations, move `LadderGate`/`OpeningGate`/finish checks AFTER binding using bound `other` ID, update `ContactAudienceRoles:3355` so uninvolved principal other men ARE visible outsiders and participating/known-watcher husband is NOT!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/AgentDirector.cs` (`Decide:175`: resolve initiator from `candidate.Bindings[initiatorRole]`, NEVER `FirstOrDefault(a => a.Role == initiatorRole)`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs` (`AgentGoals.ForRole:21`: `DramaRoles.IsOtherMan(role) => PursueSex`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterPhase.cs` (`BindsTheOtherMan`: check `DramaRoles.IsOtherMan`, and check bound agent IDs against `OtherMenAway`!)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (`AgentDirectedSelectionCore:7831-7870`: remove broken `bindings[initiator] = agents.FirstOrDefault(...)` overwrite and raw `approachCandidates` injection that bypasses `EncounterBinder`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/RoleBinder.cs` (narrowed to non-pool roles or retired into `EncounterBinder`)
- **Exact consumer list for shared primitives:** `RoleBinder.Enumerate` (`StoryletSelector.ChooseBinding`, `ArcRecognizer`), `StoryletSelector.ContactAudienceRoles` (`ApplyFacadeCover`, `SceneBriefBuilder`, `DeterministicVerifier`), `AgentGoals.ForRole` (`AgentDirector`, `AgentPolicy`), `EncounterPhasePolicy.BindsTheOtherMan` (`AgentDirector`, `StoryletSelector.ApplyPostEncounterPhase`).
- **Data / schema / config changes & diagnostic codes:** Required `Storylet.participantSpec` field (`mode`, `min`, `max`, `scope`, `symmetricSlots`, `requiresJoinConsent`, `husband`, `allowInSharedEncounter`, `budgetCost`); `EligibilityCandidate` gains `BindingKey` (for distinct `(StoryletId, Binding)` tracking in `EligibilityReport` and `AgentDirector`); `DRAMA-CFG-002` on missing/invalid `participantSpec`.
- **Content & editor scope:** Migrate existing 503 storylets to carry explicit `participantSpec` (deterministic script over `content/drama/Storylet/*.md`, pack manifest bumped via tool); update `StoryletEditor.razor` + `DramaKindDescriptors.cs` with guided participant-spec pickers.
- **Backward compatibility & migration behavior:** Old `MultiOtherMenCompleteTests.LevelProofB` (which pinned the superseded 2026-11-24 cast-order lock) must be updated **only with explicit operator approval** to prove dynamic pool binding instead; one-man scenarios produce identical bindings to before.
- **Targeted tests to add / modify & production decision proven:**
  - `EncounterBinderTests` (real Party GUIDs `"a9e0..."` Dean & `"28d6..."` Sam — **NO `"dean"`/`"sam"` string-ID cheat!** — proves: Sam-only room binds Sam on `display.kneel`/`act.touch.clothed`/`om.flirt`; Dean-only binds Dean; both-present produces two distinct candidates; `compete.chooses` produces both `(Dean, Sam)` and `(Sam, Dean)`; symmetric 2-man act with 3 men produces `C(3,2)=3` canonical bindings; never clones one agent into two slots; never silently falls back to cast index 0).
  - `AgentDirectorMultiManTests` (proves `other2`/Sam-initiated beat is filed to Sam, receives `PursueSex` goal, and is selectable through `TurnScheduler`!).
  - `ContactAudienceRolesTests` (proves uninvolved principal Sam IS treated as a visible outsider for Becky+Dean's facade cover; participating/known-watcher husband is NOT treated as an outsider).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~EncounterBinderTests|FullyQualifiedName~AgentDirectorTests|FullyQualifiedName~AgentPolicyTests|FullyQualifiedName~MultiOtherMenCompleteTests|FullyQualifiedName~FacadeCoverCapacityTests|FullyQualifiedName~StoryletSelectorTests"`
- **Docs to update in same pass:** `SECOND-OTHER-MAN-DESIGN.md` (mark M1/M2 fork resolved by D-527), `DATA-MODEL.md` (§3.2 `Storylet.participantSpec`), `ENCOUNTER-ENGINE-REFERENCE.md` (§3.1/§7), `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** High blast radius (touches `StoryletSelector`, `AgentDirector`, all 503 storylet payloads). Risk: candidate-list expansion when 3+ men are co-located could bias `StoryletSelector` raw draw toward multi-man storylets if salience isn't normalized — mitigated by `symmetricSlots: true` and `AgentDirector` proposing 1 top beat per agent. Forward-only fix if needed: tune `ParticipantSpec.Scope` per family.
- **Exit evidence & shippable vs integration:** **Integration step** (binding works, but frame/policy/advance/finish are still pair-scoped until Phases 3–5). Exit proof: all targeted filters green with real GUID casts + 1-man night tests unchanged.
- **Needs explicit operator approval?** **YES** (touches RP engine core + 503 content payloads + updates superseded `MultiOtherMenCompleteTests.LevelProofB`).

---

### Phase 3 — Five-axis `EncounterAxesDerivation`, dynamic `EncounterPolicyResolver`, and `EncounterFrame` v2

- **Objective & accepted scope:** Replace 4-kind `ActSituationDerivation` and hard-wired `ActBudgetPolicyPacket.DefaultSelector` with pure 5-axis `EncounterAxesDerivation`, dynamic `EncounterPolicyResolver`, participant-aware `EncounterFrame` v2, and `EncounterBudgetAccountant` (eliminating the live-vs-frozen `ActsLandedInKind` split and `FirstOtherAgentId` in `SceneBudget`!). Replace dead `SituationTerms`/`SituationResolver` with axis-derived `EncounterIntentBuilder`.
- **Prerequisites / dependencies:** Phase 2 complete; DQ-2 (budget unit & initial matrix), DQ-3 (`FinishPolicy`), DQ-5 (shared frame vs concurrent pair frames), DQ-10 (Private privacy floor / Time derivation) ruled.
- **Exact files / types / members likely to change:**
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterAxes.cs` & `EncounterAxesDerivation.cs` (`EncounterSetting`, `PublicExposure`, `EncounterCompany`, `EncounterTimeBand`, `EncounterOrigin`, `EncounterAxes`, `Derive`)
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EncounterPolicy.cs` & `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterPolicyResolver.cs`
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterBudgetAccountant.cs` (counts landed intimate-act steps for `EncounterId`/`SceneNumber` weighted by `budgetCost`, never re-filtered by legacy `ActKind`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterFrame.cs` (v2 schema, `schemaVersion: 2`, `MaterialChangeSeq`, participants, axes, `FinishPolicy`, `FromFact` supporting v2 active + v1 read-only inspection)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterFrameResolver.cs` (calls `EncounterPolicyResolver.Resolve`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterIntentBuilder.cs` (derive `EncounterIntent` directly from `EncounterAxes` + `EncounterParticipantSet` + `SituationKnowledge` + `PostEncounterState`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/SceneBrief.cs` & `SceneBriefBuilder.cs` (render 5 axes + participant set instead of 4-kind `ActSituationKind`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/FacadeCover.cs` (write participant-set `cover` fact for all active encounter participants, not `others[0]` / literal `b: other`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs` & `CatalogValidator.cs` (add `EncounterPolicy` schema + V-015 policy-coverage lint)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepCatalog.cs` (load `EncounterPolicy` table; keep `ActSituationTable` only for v1 read-only inspection)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (replace `SceneBudget` + `ActsLandedInKind` + `EncounterPrincipalsForBrief` + `SituationTerms` block at `:7791-7818` with `EncounterAxesDerivation` + `EncounterBudgetAccountant` + `ActiveEncounters`; read `frame.CurrentLocationId` instead of stale `OpenSceneLocation`!)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`, `DramaCatalogGroups.cs` (add `EncounterPolicy` guided editor + coverage preview)
  - *Retire:* `ActBudgetPolicyTable.cs` runtime calls (`DefaultSelector`), `SituationTerms.cs` / `SituationResolver` runtime calls, `FirstOtherAgentId` in `SceneBudget`.
- **Exact consumer list for shared primitives:** `ActSituationDerivation` (`DramaStepOrchestrator`, `SceneBriefBuilder`, `StoryletSelector.ApplyFacadeCover`/`ApplyShapeGate`, `D142ActSituationTests`), `EncounterFrame.LatestFor` (`DramaStepOrchestrator`, `SceneBoundary`, `StoryletSelector`, `DirectorPanelView`), `EncounterIntentBuilder` (`DramaStepOrchestrator`, `PostEncounterState`).
- **Data / schema / config changes & diagnostic codes:** New catalog kind `EncounterPolicy` (`content/drama/EncounterPolicy/*.md`); `EngineSettings.encounter` (`privatePrivacyFloor`, `timeBandMatrix`); `encounter-frame` v2 fact; `DRAMA-CFG-002` on 0-match or ambiguous tied-priority policy; `DRAMA-CFG-003` on missing/corrupt v2 frame.
- **Content & editor scope:** Seed initial `EncounterPolicy` entries (table in §5.4); retire `ActBudgetPolicyPacket`/`ActBudgetPolicy` runtime entries once replaced; add guided `EncounterPolicy` editor + coverage matrix preview.
- **Backward compatibility & migration behavior:** v1 `encounter-frame` facts remain readable by `DirectorPanelView` / `DramaReplayer`; live steps run on v2 frames only.
- **Targeted tests to add / modify & production decision proven:**
  - `EncounterAxesDerivationTests` (all 11 worked examples from §5.3, including Public+Covered with 2 other men, Private+husband participant/known watcher, Private+hidden observer stays Private, Spontaneous vs Planned origin, Time band matrix).
  - `EncounterPolicyResolverTests` (dynamic resolution across Setting/Exposure/Time/Company/CEL `when`; 0 matches → `DRAMA-CFG-002`; equal-priority tie → `DRAMA-CFG-002`; no fallback!).
  - `EncounterFrameV2Tests` (canonical string/decimal round-trip via `FactArgs`; append-only `MaterialChangeSeq` on route/join/leave/axis-change; `ActsLanded` NEVER resets when live axes change mid-scene!).
  - `EncounterBudgetAccountantTests` (shared 2/3-man encounter spends 1 unit per landed step, NOT 1 per man; custom `budgetCost` respected; world beat & watcher beat spend 0; routed scene reads `frame.CurrentLocationId`, not `scene-open.loc`!).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~EncounterAxesDerivationTests|FullyQualifiedName~EncounterPolicyResolverTests|FullyQualifiedName~EncounterFrame|FullyQualifiedName~EncounterBudgetAccountantTests|FullyQualifiedName~SceneActBudgetTests|FullyQualifiedName~SceneBriefBuilderTests|FullyQualifiedName~FacadeCoverTests"`
- **Docs to update in same pass:** `ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md` (mark implemented), `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` (mark superseded by D-527), `ENCOUNTER-ENGINE-REFERENCE.md` (§4), `DATA-MODEL.md` (§3.2 `EncounterPolicy`, §6.3 `encounter-frame` v2), `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** High blast radius across encounter framing and budget. Risk: missing a policy cell for an exotic `(Setting, Exposure, Time, Company)` combination will fail fast `DRAMA-CFG-002` — prevented statically by validator rule V-015 in `PackCatalogValidationTests`!
- **Exit evidence & shippable vs integration:** **Integration step** (axes, dynamic policy, and v2 frames live; advance/legality and shared finish still pending Phases 4–5). Exit proof: all targeted filters green + V-015 full-pack coverage validation green.
- **Needs explicit operator approval?** **YES**.

---

### Phase 4 — Unified `AdvanceMatrix`, per-viewer display response, and single pre-pick `EncounterLegalityEvaluator`

- **Objective & accepted scope:** Replace pair-only `AcceptedAdvanceGate`/`AdvanceResponse`/singleton `DisplayResponse` with participant-scoped `AdvanceMatrix`, multi-target `AdvanceResponseResolver` (with `kind: 'join'` and UI-backed willingness weights — removing C# weights and silent `0m`/`catch` defaults), and per-viewer `DisplayResponseMap` (fixing `AgentDirector.cs:242` cross-man debt broadcast and the `DisplayWitness` `thrills` knowledge gap!). Consolidate all exposure/cover/route legality into one pre-pick **`EncounterLegalityEvaluator`** and **DELETE** post-pick `ResolveExposureSelection` (`DramaStepOrchestrator.cs:7498`) and dead `EncounterManager.Check` (`EncounterManager.cs:71`)!
- **Prerequisites / dependencies:** Phase 3 complete; DQ-4 (joining consent rules) ruled.
- **Exact files / types / members likely to change:**
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/AdvanceMatrix.cs` (`HasAccepted(initiator, target)`, `EvaluateActConsent(storylet, bindings, state, policy)`, `EvaluateJoinConsent(...)`)
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterLegalityEvaluator.cs` (single pre-pick legality & route-promotion pass)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/AdvanceResponse.cs` (multi-target `ResolveAll`, `kind: 'join'`, read weights/deferral from `EngineSettings.advanceResponse`, remove `TryDyad -> 0m` and `catch(DRAMA-CEL-003)`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/DisplayResponseState.cs` (`DisplayResponseMap.ReadAll(facts, wifeId, otherManIds)`, `IsOwedFor(wifeId, viewerId)`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/DisplayWitness.cs` (fix `thrills` response to write explicit knowledge fact per `ACT-SITUATION §3`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/DisplayAudience.cs` (inner-circle / intended-viewers aware)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ExposureContext.cs`, `ExposurePolicy.cs`, `ExposureRisk.cs` (accept `EncounterParticipantSet` so active co-participants and participating/known-watcher husband are NOT counted as `VisibleBystander`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ExposureRoutePlanner.cs` (replace 6 hardcoded prefixes in `IsRouteProducer` with authored `content:route` tag; project the **entire active participant set** to destination, not only `[wifeId, otherId]`!)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` (invoke `EncounterLegalityEvaluator` pre-pick; remove `RouteExposureBlockedActs` skip mode; pass bound participant IDs to `AdvanceMatrix`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/AgentDirector.cs` & `AgentPolicy.cs` (per-agent `DisplayResponseMap.IsOwedFor`; move `AgentPolicy` weights/thresholds/defaults to `EngineSettings.director`; retire dead `EncounterManager.Check` pass-through!)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (**DELETE `ResolveExposureSelection`**, `EvaluateExposureGate`, `PlanExposureRoute`, `ProjectPairTo`, and dead `place?.UndressLimit ?? "full"` at `:7899`; journal `AdvanceResponse[]` array on `StepPlan`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs` (`StepPlan`: `IReadOnlyList<AdvanceResponseDecision> AdvanceResponses`, `DisplayResponseMap` snapshot)
- **Exact consumer list for shared primitives:** `AcceptedAdvanceGate.HasAccepted` (`StoryletSelector.ApplyPlanNeededReservation`, `SceneSelectionContext.MayPreferAct`), `DisplayResponseState.WritesAdvanceStarted` (`StoryletSelector.ApplyThread`, `AgentPolicy.Propose`), `ExposureContextReader.Read` (`ExposurePolicy.Evaluate`, `SceneBriefBuilder`), `ExposureRoutePlanner.Plan` (`EncounterLegalityEvaluator`, `StoryletSelector.ApplyPrivateRouteReservation`, `StoryletSelector.ApplySceneExitReservation`), `DisplayAudience.Safe` (`CelFunctions.DisplaySafeAudience`).
- **Data / schema / config changes & diagnostic codes:** Extend `EngineSettings.advanceResponse` with `willingnessWeights`, `roleWeights`, `deferralMinutes`; add `EngineSettings.director`; add `content:route` tag to the 6 route producer families; `DRAMA-CFG-002` on missing config/dimension/dyad.
- **Content & editor scope:** Tag route producers with `content:route`; add `EngineSettings.director` & extended `advanceResponse` fields in `engine.md` and `DramaKindDescriptors.cs`.
- **Backward compatibility & migration behavior:** `StepPlan` deserialization reads legacy single `advanceResponse` for v1 `DirectorPanelView` inspection alongside v2 `advanceResponses[]`.
- **Targeted tests to add / modify & production decision proven:**
  - `AdvanceMatrixTests` (multi-target formal & join advance: Dean accepts + Sam refuses → join blocked naming Sam; Dean's accept NEVER consents for Sam; compromise applies per-target; missing `advanceResponse` config → `DRAMA-CFG-002`).
  - `DisplayResponseMapTests` (Becky displays to Dean & Sam: Dean owes overture, Sam is NOT locked out of his own proposals; Dean's `taken` is NOT consent for Dean or Sam; `thrills` writes knowledge).
  - `EncounterLegalityEvaluatorTests` (exposure-blocked act with valid route promotes route producer **before** `AgentDirector` proposes; manager picks route directly; NO post-pick replacement; no-route excludes act before `AgentDirector` so manager picks next best legal beat through `TurnScheduler`!; 2-man Public+Covered lap contact behind shared couch hides from Ken+Priya while face-level kiss is blocked and routed for ALL 3 participants!).
  - `ExposureMultiParticipantTests` (Private room with wife+Dean+Sam or wife+Dean+Ken-participant does NOT trigger `VisibleBystanderCap = 0`, while uninvolved guest/outsider DOES!).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~AdvanceMatrixTests|FullyQualifiedName~AdvanceResponseTests|FullyQualifiedName~AcceptedAdvanceGateTests|FullyQualifiedName~DisplayResponse|FullyQualifiedName~EncounterLegalityEvaluatorTests|FullyQualifiedName~Exposure|FullyQualifiedName~PrivateRouteTests|FullyQualifiedName~EncounterRouteTests|FullyQualifiedName~AgentDirectorTests"`
- **Docs to update in same pass:** `ENCOUNTER-ENGINE-REFERENCE.md` (§3.2/§3.2A/§5.6/§7), `D446-ADVANCE-RESPONSE-PLAN.md` (add §23 multi-target/join addendum), `DATA-MODEL.md` (§3.2 `EngineSettings`), `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** High blast radius (replaces selection/legality wiring). Risk: removing `ResolveExposureSelection` means every route producer must be properly tagged `content:route` and evaluated pre-pick — verified by a pack lint test confirming every `StoryletRelocations.IsPrivatePolicy` / cover route carries `content:route`!
- **Exit evidence & shippable vs integration:** **Integration step** (pre-pick legality and multi-target consent live; shared lifecycle/finish/post-encounter completes in Phase 5). Exit proof: all targeted filters green; zero references to `ResolveExposureSelection` remain in codebase.
- **Needs explicit operator approval?** **YES**.

---

### Phase 5 — Shared encounter lifecycle, multi-man finish/resolve/return, post-encounter, and prompt parity

- **Objective & accepted scope:** Make the entire encounter lifecycle — open, mid-scene join, partial departure, per-man finish, `FinishPolicy` completion, per-finisher vs encounter-end `PostCrossing.Release`, multi-finish resolve/return/`WatcherReturn`, participant-set `PostEncounterState`, `WifeCharacterKnowledge`, `SpeechMode` on join, and multi-man contracts — work seamlessly for 1..N other men AND concurrent separate encounters! Move hardcoded finish & post-encounter thresholds into UI-backed `EngineSettings`.
- **Prerequisites / dependencies:** Phase 4 complete; DQ-3 (`FinishPolicy`), DQ-7 (uninvolved man during post-encounter window) ruled.
- **Exact files / types / members likely to change:**
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/SceneBoundary.cs` (participant-set open/join/leave; fix `GroupCloseReason` premature close on 1 departure; enforce `frame.FinishPolicy` on terminal HIS finishes; close `act-in-progress` for ALL participants on scene close; Stage 3b route updates successor frame for active encounter regardless of pool slot)
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/GroupPass.cs` (emit participant-set metadata instead of only char args `a/b/c/d`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/FinishMoveSelector.cs` & `FinishSelectionPolicy.cs` (accept explicit `finishingManId` instead of first cast other man; read thresholds from `EngineSettings.finish`)
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/PostCrossing.cs` (split `ReleaseFinisher` vs `ReleaseEncounterEnd`; read deltas from `EngineSettings.commit.release`)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/PostEncounterState.cs` (`OtherMenAway: IReadOnlySet<string>` from closed encounter participants; remove hardcoded `SituationTerms` & `MaxBeats`/`WorldBeatsBeforeRealization` constants -> `EngineSettings.postEncounter`)
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/WatcherReturn.cs` & `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherPov.cs` (multi-finish awareness; preserve D-378 ordering)
  - `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` (multi-man distinct-identity clauses, multi-finish `FinishMemory` for wife return & watcher return `PrivateDirectives`, remove singular `OtherMan` assumptions)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/WifeCharacterKnowledge.cs` (render husband + **every** cast other man with per-man `PostCrossing.HasCrossed` gating!)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (remove remaining `FirstOtherAgentId` call sites at `:1086, 1371, 1690, 2469, 5051, 5102`!; draw `SpeechMode` for mid-scene joiners; support `ActiveEncounters` list)
- **Exact consumer list for shared primitives:** `SceneBoundary.PairState` / `Apply` (`StoryletSelector`, `DramaStepOrchestrator`, `StateCommitter`, `SceneBoundaryTests`), `FinishMoveSelector.ForState` & `FinishSelectionPolicy.WifeHeat` (`StoryletSelector.Evaluate`, `DramaStepOrchestrator.BuildFinishChoice`, `FinishSystemS1Tests`), `PostCrossing.Release` (`StateCommitter`), `PostEncounterState.Of` (`StoryletSelector`, `WatcherTrailCue`, `DramaStepOrchestrator`), `WatcherReturn.AwaitingReturn` (`StoryletSelector`, `StateCommitter`).
- **Data / schema / config changes & diagnostic codes:** `EngineSettings.finish` & `EngineSettings.postEncounter`; `encounter-joined` & `encounter-left` FactTypes; `DRAMA-FINISH-001` / `DRAMA-CFG-002` on missing config.
- **Content & editor scope:** Add `encounter-joined.md` and `encounter-left.md` FactTypes; add `finish` & `postEncounter` sections to `engine.md` and `DramaKindDescriptors.cs`.
- **Backward compatibility & migration behavior:** 1-man sessions follow the exact same lifecycle (`SingleFinishEnds`, 1 participant in `OtherMenAway`, D-378 watcher-return order preserved).
- **Targeted tests to add / modify & production decision proven:**
  - `SharedEncounterLifecycleTests` (1-man scene → consented join of 2nd man → same `SceneNumber` + successor frame + joiner `speech-mode` → 2-man act spends 1 budget unit → Man A finishes under `AllActiveMenMustFinish` → Man A cools, scene stays open for Man B, wife does NOT drop `-30` arousal yet → Man B finishes → scene closes `satiety`, both `act-in-progress` closed → resolve → watcher return → wife return carries BOTH finishes in `FinishMemory` → post-encounter keeps both men away until `got-away`!).
  - `PartialDepartureTests` (3-man shared scene, Man C leaves → `encounter-left`, successor frame, scene continues with Becky+Dean+Sam; last man leaves → closes `separation`).
  - `ConcurrentSeparateEncountersTests` (separate frames/budgets for distinct encounters without cross-contamination).
  - `FinishPerManTests` (Sam finishing reads **Sam's** `assertiveness`/`ejaculationIntensity` and `(Becky, Sam)` heat, NOT Dean's!).
  - `WifeCharacterKnowledgeMultiManTests` (Becky crossed with Sam only → Sam's full bands shown, Dean stays appearance-only!).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~SharedEncounterLifecycleTests|FullyQualifiedName~SceneBoundaryTests|FullyQualifiedName~Finish|FullyQualifiedName~PostCrossing|FullyQualifiedName~PostEncounter|FullyQualifiedName~WatcherReturn|FullyQualifiedName~ReturnSettleTests|FullyQualifiedName~WifeCharacterKnowledgeTests"`
- **Docs to update in same pass:** `ENCOUNTER-ENGINE-REFERENCE.md` (§2/§3/§6/§9), `NIGHT-INVARIANTS.md`, `DATA-MODEL.md` (§3.2/§6.3), `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** High blast radius across finish, resolve, watcher return, and post-encounter. Risk: breaking the delicate D-378 watcher-return → wife-return ordering — mitigated by keeping `WatcherReturnTests`, `ReturnSettleTests`, and `WatcherTrailCueTests` in the mandatory targeted filter!
- **Exit evidence & shippable vs integration:** **Integration step** (end-to-end multi-man encounter engine complete in Domain/Web; `StateCommitter` decomposition, D-514 beliefs, content/editors, and headless parity follow in Phases 6–8). Exit proof: all targeted filters green + zero `FirstOtherAgentId` references in production code!
- **Needs explicit operator approval?** **YES**.

---

### Phase 6 — `StateCommitter` decomposition, D-514 belief evidence, and remaining C# behavior-constant migration

- **Objective & accepted scope:** Decompose the 2,003-line `StateCommitter.cs` into the 9 pure passes in §5.11 behind versioned `CommitContext` + `PlanCommitDirective` (zero CEL substring outcome inference, zero unlogged extraction filters, single final `StateComposer` call); land **D-514 creation-side `Belief.Evidence`** inside `PerceptionAndBeliefPass` & `WatcherAndKnowledgePass`; migrate remaining Category-A behavioral constants in `Journal/` and `Director/` (`EngineSettings.commit` & `EngineSettings.selector`) with full UI descriptors; resolve the `DramaState.Arcs` / `CommitResult.Arcs` drift per DQ-11!
- **Prerequisites / dependencies:** Phase 5 complete; DQ-11 (arc recognition fate) and DQ-12 (D-514 belief-evidence scope + `watch.confront` `what`) ruled.
- **Exact files / types / members likely to change:**
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Journal/CommitContext.cs` (`CommitContext`, `PlanCommitDirective`, `CommitCatalogSlice`, `CommitRuntimeSlice`)
  - *New:* `ExtractionClaimGate.cs`, `EffectComposer.cs`, `PresenceIntegrityPass.cs`, `PerceptionAndBeliefPass.cs`, `WatcherAndKnowledgePass.cs`, `WorldProjectionPass.cs`, `SceneLifecyclePass.cs`, `PostEncounterAndBookkeepingPass.cs`, `StateComposer.cs`
  - *New:* `DreamGenClone.Domain/RolePlay/Drama/Rendering/BeliefEvidence.cs` (D-514 pure writer-safe evidence projection)
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs` (thin deterministic orchestrator over the 9 passes + unchanged `ApplyDelta`!)
  - `DreamGenClone.Domain/RolePlay/Drama/State/SocialModels.cs` & `StateDelta.cs` (`Belief` & `BeliefUpdate` trailing optional `[JsonIgnore(WhenWritingNull)] string? Evidence = null`)
  - `DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs` (`BeliefView.Evidence`)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/BeliefWriter.cs` & `DramaPromptBuilder.cs` (render concrete `discovered` when `Evidence != null`, keep suppression when null; include `Evidence` in verifier `RawBeliefsBody`)
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/` passes (`WatcherPass`, `HusbandAcceptance`, `BeatBookkeeping`, `AwakeningDrift`, `Anticipation`, `AffairSuspicion`, `Rebuff`, `DyadHistory`, `PostCrossing`) & `Director/` (`SceneThread`, `ThemeArc`, `ThemeIgnition`, `CompletionCheck`, `DisplayRisk`, `DisplayWitness`, `CrossingUtility`, `StopPointPolicy`, `SituationModifiers`) — accept persisted `EngineSettings.commit`/`selector` instead of C# constants
  - `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` & `.Retry.cs`, `HeadlessSimulator.cs` (pass `CommitContext` + `PlanCommitDirective`)
- **Exact consumer list for shared primitives:** `StateCommitter.Commit` (`DramaStepOrchestrator.cs:2429`, `DramaStepOrchestrator.Retry.cs:491`, `HeadlessSimulator.cs:542`, 14 test files); `StateCommitter.ApplyDelta` (`JournalReplay.cs:90`, `DramaStepOrchestrator.cs:742`, `DramaStepOrchestrator.Retry.cs:804`, `HeadlessSimulator.cs:334`, replay tests); `Belief`/`BeliefUpdate` (`StateCommitter`, `DramaJournalStore`, `ViewBuilder`, `BeliefWriter`, `DramaPromptBuilder`, `StateHasher`).
- **Data / schema / config changes & diagnostic codes:** Additive optional `Evidence` on `Belief`/`BeliefUpdate` (`WhenWritingNull`, **zero hash change for existing snapshots/deltas!**); `EngineSettings.commit` & `EngineSettings.selector`; `DRAMA-CFG-002` on missing config.
- **Content & editor scope:** Add `commit` & `selector` blocks to `engine.md` and `DramaKindDescriptors.cs`; if DQ-12 approves content scope, author concrete `what` on `watch.confront.md` (and audit every `fact('discovered', ...)` in `content/drama/Storylet/*.md`).
- **Backward compatibility & migration behavior:** Byte-identical `StateHasher.Compute` on pre-D-514 snapshots and deltas without `Evidence`; `JournalReplay` unaffected.
- **Targeted tests to add / modify & production decision proven:**
  - `StateCommitterEquivalenceTests` (byte-identical `StateHash` + `CommitStep` order before/after pass extraction across single-man, watcher, refusal, route, shared-group, day-end cases!).
  - `ExtractionClaimGateTests` (every filtered claim emits explicit `FactRejection` + `CommitStep`; authoritative landed act uses `PlanCommitDirective`, not `.Contains("intimacy-step")`).
  - `BeliefEvidenceTests` + `BeliefWriterTests` + `D500WriterPromptTests` (concrete `discovered {what}` renders writer-safe sentence; null `Evidence` stays suppressed; watcher pretence belief carries watched-act evidence; old JSON without `Evidence` hashes byte-identically!).
  - `BehaviorConfigNoFallbackTests` (missing `EngineSettings.commit`/`selector`/`director`/`finish`/`postEncounter` fails `DRAMA-CFG-002`; zero Category-A `public const` behavior numbers remain in `Director/` or `Journal/`!).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~StateCommitter|FullyQualifiedName~ExtractionClaimGateTests|FullyQualifiedName~BeliefEvidenceTests|FullyQualifiedName~BeliefWriterTests|FullyQualifiedName~D500WriterPromptTests|FullyQualifiedName~DramaReplayerTests|FullyQualifiedName~ReplayRegressionTests|FullyQualifiedName~PresenceReplayAgreementTests"`
- **Docs to update in same pass:** `ENCOUNTER-ENGINE-REFERENCE.md` (§8.5 commit order), `D514-BELIEF-EVIDENCE-PLAN.md` (mark implemented), `D500-PER-CHARACTER-MEMORY-HANDOFF.md`, `CONTEXT-AND-MEMORY.md`, `DATA-MODEL.md` (§3.2/§4.3), `ARCHITECTURE-V2.md` (§12.2/§13), `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** Wide internal refactor, zero intended external regression. Mitigated by writing `StateCommitterEquivalenceTests` **first** and extracting one pass per commit/verification loop. Forward-only fix: if any pass order drift appears, compare `CommitStep` logs against the equivalence fixture.
- **Exit evidence & shippable vs integration:** Independently shippable! Exit proof: equivalence suite + D-514 + replay hash-identity tests all green.
- **Needs explicit operator approval?** **YES** (touches `StateCommitter` + D-514 content scope).

---

### Phase 7 — Semantic multi-man content migration, guided editors, inspector, and pack `drama-core@2.0.0`

- **Objective & accepted scope:** Migrate `group.*` (8 files) and `compete.*`/`rival.*` to semantic dynamic participant bindings with honest `exposureTier`/`publicContact` and act-family metadata; author the minimal semantic multi-man acceptance beats (`group.invite-join`, `om.ask-to-join`, `group.leave-early`, `display.multi-viewer`, 1–2 `AllCurrent`/2-man shared acts including Public+Covered); complete guided editors (`StoryletEditor`, `ScenarioDramaSetupCard`, `EncounterPolicy` editor, `EngineSettings` editors, `DirectorPanelView`/`DirectorPanel.razor`); regenerate `content/drama/pack.json` as `drama-core@2.0.0` through the approved `pack-manifest` tool (never hand-edited, P9!).
- **Prerequisites / dependencies:** Phase 6 complete; DQ-6, DQ-8, DQ-9 ruled.
- **Exact files / types / members likely to change:**
  - `content/drama/Storylet/group.*.md`, `compete.*.md`, `rival.*.md`, plus new semantic multi-man storylets & `content/drama/EncounterPolicy/*.md`
  - `content/drama/ScenarioSetup/*.md` (verify Party cast/pairs + Campground `maxOtherMen` + ensure multi-man pairs support 2–3 men)
  - `content/drama/pack.json` (regenerated ONLY via `pack-manifest`!)
  - `DreamGenClone.Web/Components/Shared/Drama/StoryletEditor.razor` (guided `ParticipantSpec` card, `CommittedTextInput` compliance check!)
  - `DreamGenClone.Web/Components/Shared/Drama/ScenarioDramaSetupCard.razor` (`maxOtherMen`, multi-man cast/pair helpers)
  - `DreamGenClone.Web/Components/Shared/Drama/DirectorPanel.razor` & `DreamGenClone.Web/Application/RolePlay/Drama/Journal/DirectorPanelView.cs` (5 axes, `EncounterParticipantSet`, matched `EncounterPolicy`, `AdvanceResponses[]`, `DisplayResponseMap`, `ObserverContext`)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`, `PurposeBuiltEditorLayout.cs`, `Previews/EligibleNowPreview.cs`, `Previews/SelectionSimulatorPreview.cs`
- **Exact consumer list for shared primitives:** `Storylet` payload (`CatalogValidator`, `PayloadSchemaValidator`, `PackValidityTests`, `PackCatalogValidationTests`, `PackMappingAuditTests`, `StoryletEditor`), `DirectorPanelView` (`DramaSessionInspector.razor`, `DramaSessionInspectorDirectorPanelTests`).
- **Data / schema / config changes & diagnostic codes:** Pack version `drama-core@2.0.0`; `V-015` policy coverage + `V-016` multi-man exposure/act-family hygiene lint; fix existing `PackMappingAuditTests` (2 pre-existing reds) and `PackCatalogValidationTests` V-014 (`budgetpacket.brief` retired/replaced) and mojibake in touched pack files!
- **Content & editor scope:** Full scope above; migration converters (`Infrastructure/RolePlay/Drama/Migration/`) remain **untouched** per D-002 unless operator explicitly authorises converter updates!
- **Backward compatibility & migration behavior:** `drama-seed` inserts/upgrades ContentPack entries as new immutable versions without overwriting operator-edited entries (R-5); any operator-edited `ScenarioSetup`/`CharacterDefinition` gets an explicit documented migration note/backup (same discipline as D-525 `char.becky`).
- **Targeted tests to add / modify & production decision proven:**
  - `PackValidityTests` & `PackCatalogValidationTests` (961+ entries valid, manifest hash matches, V-015 policy coverage passes, zero `group.*` with `exposureTier: "None"` on sex acts).
  - `GroupCollectionCompleteTests` & `MultiOtherMenCompleteTests` (Sam can win `compete.chooses`; `group.takes-two` works for any 2 of 3 men via join path without stag-only lock; Public+Covered 2-man act checks shared `CoverZone` against Ken+Priya!).
  - `DramaSessionInspectorDirectorPanelTests` & `DramaEditorChecklistTests` & `PurposeBuiltEditorWiringTests` (guided editors & inspector project all v2 fields without raw JSON or missing descriptors).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~PackValidityTests|FullyQualifiedName~PackCatalogValidationTests|FullyQualifiedName~GroupCollectionCompleteTests|FullyQualifiedName~MultiOtherMenCompleteTests|FullyQualifiedName~DramaSessionInspectorDirectorPanelTests|FullyQualifiedName~DramaKindDescriptorsTests|FullyQualifiedName~PurposeBuiltEditor"`
- **Docs to update in same pass:** `CONTENT-MIGRATION-PLAN.md`, `EDITORS-S2.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** Medium blast radius (pack + editors). Risk: `drama-seed` skipping an operator-edited `ScenarioSetup` missing `maxOtherMen` — mitigated by checking active operator-edited rows and documenting an explicit backed-up migration command before operator reseed.
- **Exit evidence & shippable vs integration:** **Integration step** (pack `2.0.0` + editors ready; headless parity & v2 cutover happen in Phase 8). Exit proof: `drama-seed --check` clean on `2.0.0` + all targeted pack/editor/content tests green.
- **Needs explicit operator approval?** **YES** (content pack changes + editor UI changes).

---

### Phase 8 — `HeadlessSimulator` operator-path parity, v2 session cutover, and test-hygiene cleanup

- **Objective & accepted scope:** Bring `HeadlessSimulator` into parity with the real operator pipeline (wiring `EncounterAxesDerivation`, `EncounterPolicyResolver`, `EncounterBinder`, `EncounterLegalityEvaluator`, `AgentDirector`, `AdvanceResponseResolver`, `DisplayWitness`, `FinishSelectionPolicy`), flip new sessions in `DramaSessionCreation` to `EngineSchemaVersion = 2`, and (only with explicit operator approval!) clean up the pre-existing stale/skipped tests listed in §9 so the targeted suites provide trustworthy signal instead of false confidence.
- **Prerequisites / dependencies:** Phase 7 complete; explicit operator approval for any test removals/rewrites (hard rule: never modify/remove pre-existing tests without approval).
- **Exact files / types / members likely to change:**
  - `DreamGenClone.Domain/RolePlay/Drama/Headless/HeadlessSimulator.cs` & `DreamGenClone.SessionHarness/Headless/HeadlessCatalogLoader.cs` (wire full v2 operator-path selection/director/frame/policy/advance/exposure/finish pipeline)
  - `DreamGenClone.Web/Application/RolePlay/Drama/DramaSessionCreation.cs` (stamp `EngineSchemaVersion = 2` on newly created sessions)
  - `DreamGenClone.Web/Application/RolePlay/Drama/Editors/Previews/HeadlessWhatIfPreview.cs` (supply v2 `HeadlessRunConfig`)
  - Approved stale test files from §9 (only those explicitly approved by operator)
- **Exact consumer list for shared primitives:** `HeadlessSimulator.Run` / `RunBatch` (`NoScriptChecksTests`, `HeadlessCommandTests`, `HeadlessWhatIfPreview`, `DramaSoakTests`, `HeadlessRunner`).
- **Data / schema / config changes & diagnostic codes:** New sessions write `EngineSchemaVersion = 2`; v1 sessions trigger `DRAMA-MIG-001` on `PlayStepAsync`/`RetryStepAsync` while staying 100% replayable/inspectable!
- **Content & editor scope:** Preview panel (`HeadlessWhatIfPreview`) runs on v2 headless pipeline.
- **Backward compatibility & migration behavior:** Explicit v1 read-only enforcement live; verified by replaying a recorded v1 session fixture byte-identically!
- **Targeted tests to add / modify & production decision proven:**
  - `NoScriptChecksTests` & `HeadlessCommandTests` & `DramaPreviewTests` (proves real operator-path headless runs reach 1-man, 2-man, and 3-man encounters, diverge on persona flips, and produce deterministic state hashes!).
  - `SchemaV1ReadOnlyTests` (proves v1 session replays byte-identically and `PlayStepAsync` fails fast with `DRAMA-MIG-001`).
  - `ImagePipelineContractTests` & `CompatibilityProjectorTests` (proves image explicitness, wardrobe context for N principal men, and transcript projection work with v2 multi-man steps!).
- **Exact targeted `dotnet test` filters:**
  `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~NoScriptChecksTests|FullyQualifiedName~HeadlessCommandTests|FullyQualifiedName~DramaPreviewTests|FullyQualifiedName~CompatibilityProjectorTests|FullyQualifiedName~ImagePipelineContractTests|FullyQualifiedName~SceneImageNarrativeContextTests|FullyQualifiedName~ProfileDrivenDivergenceTests"`
- **Docs to update in same pass:** `ARCHITECTURE-V2.md` (§19.3 headless parity), `ENCOUNTER-ENGINE-REFERENCE.md` (complete refresh), `NIGHT-INVARIANTS.md`, `ISSUES.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `VERIFICATION-LOG.md`.
- **Blast radius, risks & forward-only correction strategy:** Medium blast radius. Risk: bringing `HeadlessSimulator` onto the real pipeline may expose content dead-ends that the stripped-down simulator hid — that is a **valuable finding**, fixed forward in content/policy before Phase 9!
- **Exit evidence & shippable vs integration:** **Shippable release candidate** (all code, pack `2.0.0`, editors, headless parity, and targeted tests green; real operator session still required in Phase 9 before declaring D-527 `done done`).
- **Needs explicit operator approval?** **YES** (v2 cutover + any approved stale-test cleanup).

---

### Phase 9 — Operator-path acceptance (real app session, optional single-run harness only if explicitly asked)

- **Objective & accepted scope:** Validate the complete refactored engine end to end against every row of the §7 Acceptance Matrix. **No full unit-test suite.** **No SessionHarness unless the operator explicitly requests it, and if requested, strictly `--runs 1`.** Operator explicitly approves DB backup + reseed (`drama-seed` on `drama-core@2.0.0`) and `helpers/publish-and-run.ps1`, then runs fresh operator app sessions as final acceptance!
- **Prerequisites / dependencies:** Phase 8 complete; explicit operator approval for DB backup + reseed `drama-core@2.0.0` + app publish/restart (and separate approval if a single-run harness check is desired).
- **Exact files / types / members likely to change:** None (validation only; any defect observed opens a targeted forward-only fix tracked under the next free `D-nnn` without reverting prior phases).
- **Exact consumer list for shared primitives:** Live app (`DreamGenClone.Web`), `DreamGenClone.DbQuery` (`drama-seed`, `drama-steps`, `drama-state`, `drama-replay`), and opt-in `DreamGenClone.SessionHarness` (`--runs 1` only if requested).
- **Data / schema / config changes & diagnostic codes:** Reseed `dreamgenclone.dev.db` to `drama-core@2.0.0` (after backing up dev DB and migrating any operator-edited rows with explicit backup); verify `DRAMA-MIG-001` on an existing v1 session and `DRAMA-CFG-002` on an over-limit cast.
- **Content & editor scope:** Operator validates guided editors (`StoryletEditor`, `ScenarioDramaSetupCard`, `EncounterPolicy`, `EngineSettings`) and `DirectorPanel` in the live app.
- **Backward compatibility & migration behavior:** Confirm an existing v1 session opens read-only in workspace/inspector, replays byte-identically via `drama-replay`, and refuses `PlayStepAsync` with `DRAMA-MIG-001`; confirm new v2 sessions run cleanly.
- **Targeted tests to add / modify & production decision proven:** None new unless an observed night defect requires a targeted regression test (1 test per failing consumer family before fixing forward).
- **Exact targeted `dotnet test` filters:** Only the specific regression filter for any observed defect; never the full suite.
- **Docs to update in same pass:** `VERIFICATION-LOG.md` (verbatim session IDs, beat tables, and observations for every §7 row), `DRAMA-BACKLOG.md` (close D-527 only once all §7 rows are proven), `HOLISTIC-STATE-2026-11-29.md` §2/§4 re-stamp, `ISSUES.md` (close remaining verified rows).
- **Blast radius, risks & forward-only correction strategy:** Live dev-DB reseed & publish; mitigated by pre-seed SQLite backup (`artifacts/tmp/db-backup-d527-<timestamp>.db`) and forward-only follow-up fixes (never `git restore`).
- **Exit evidence & shippable vs integration:** **Final operator acceptance gate.** Real operator session IDs + verbatim beat/journal observations covering all 14 rows of §7. Only then may D-527 close as `done done` ("a defect closes only where observed", `AGENTS.md`).
- **Needs explicit operator approval?** **YES** (DB backup + reseed, publish/restart, and any opt-in `--runs 1` harness run).

---

## 7. Operator-path acceptance matrix

Every row below requires concrete evidence (`[test]` during Phases 0–8 + `[journal]` from a fresh operator app session
in Phase 9). Targeted tests only; no full suite; harness opt-in (`--runs 1` max) only on explicit request.

| # | Acceptance Scenario | Required Observable Proof |
|---:|---|---|
| 1 | **1 other man preserved** | Uninhibited wife + oblivious/observer husband + Dean → display → Dean's overture → acts → finish (model-chosen menu) → resolve → (watcher return if concealed) → wife return (duality/residue) → compose → 2 couple/world beats → realization → fresh pre-scene. Zero regressions vs D-525 baseline. |
| 2 | **Multiple cast men independent** | Cast with Dean + Sam (+ Man 3): independent Genesis presets, dims, dyads, wardrobe, speech profiles, beliefs, memory; flipping Sam's preset diverges Sam's proposals/consent/prose without altering Dean's identity. |
| 3 | **One-man encounters bind intended man (not cast order / GUID order)** | With Becky + Sam alone in a room while Dean is elsewhere (using real Party GUIDs!), `display.*`, `om.*`, `act.*`, `finish.him`, and `WifeCharacterKnowledge` bind **Sam** (using Sam's stats & `(Becky, Sam)` heat/crossing), never Dean! |
| 4 | **Separate concurrent / sequential encounters** | Encounter 1 with Dean (frame 1, budget 1) and separate Encounter 2 with Sam (frame 2, budget 2) keep independent frames, budgets, open-act records, finishes, and crossing states without cross-contamination. |
| 5 | **Shared encounters with 2 and 3+ other men** | After explicit join/consent, Becky + Dean + Sam (2 men) and Becky + 3 men act within **one** shared `EncounterId`/`EncounterFrame`/`ActBudget`; every man is named distinctly in contracts and facts; no merged synthetic `"other"`. |
| 6 | **Public+Covered / facade with 2 other men** | Becky + Dean + Sam in living room behind ONE shared `CoverZone` with Ken + Priya visible: lap-level contact legal when shared zone hides from EVERY visible outsider; face-level kiss/oral blocked (`cover:no-shared-zone`) BEFORE `AgentDirector` proposes and routed (moving all 3) rather than silently becoming Exposed; uninvolved principal outsider IS checked as audience! |
| 7 | **Joining, leaving, refusal, defer, compromise & individual consent** | Join requires independent target responses: Dean accepting NEVER consents for Sam; Sam refusing blocks Sam's join while Becky+Dean continue; compromise selects lower counter-act; defer schedules `secret-meeting`; one man leaving a 3-man scene writes `encounter-left` and lets the remaining pair continue per policy. |
| 8 | **Multiple display viewers without blanket consent** | Becky displays with Dean & Sam visible: independent `display-answered` per viewer; Dean's `taken` creates display debt for **Dean only** (does not lock Sam out, and grants contact consent to neither until each clears his own debt and passes current act willingness). |
| 9 | **Group act → finish → resolve → return → post-encounter** | Shared 2-man scene plays group act (1 budget unit) → executes authored `FinishPolicy` (e.g. Man A finishes & cools while scene continues for Man B, then Man B finishes & closes `satiety`) → resolve → watcher return (if concealed) → wife return carries **all** finishers' residue in `FinishMemory` → post-encounter keeps encounter's men away until `got-away`. |
| 10 | **Per-participant knowledge & hidden-observer isolation** | Concealed husband stays in `ObserverContext` (Setting stays `Private`, pair briefs never leak him, his `WatcherPov` sees all bound participants from vantage only); each man's `ActorView`/`ActorMemory`/`BELIEFS` (with D-514 concrete `Evidence`) carries zero leakage of another actor's private channel! |
| 11 | **Cast count limits without truncation** | Scenario casting `MaxOtherMen + 1` other men (or `> EngineSettings.cast.maxOtherMenCeiling`) fails fast `DRAMA-CFG-002` naming every cast ID & count at catalog validation, session creation, and genesis; never truncates to first N. |
| 12 | **Deterministic replay, state hash & old-session policy** | Same seed + journal replays byte-identically (`drama-replay`, matching SHA-256 `StateHash`); pre-refactor v1 sessions replay and inspect byte-identically while `PlayStepAsync`/`RetryStepAsync` fail fast with `DRAMA-MIG-001`. |
| 13 | **Non-encounter capabilities preserved** | Watcher trail/POV/return (D-316/D-378/D-487..D-491), 4-axis speech including mid-scene joiner & D-525 OM husband-reference, wardrobe fold/re-dress (D-135/D-412), D-500 memory + D-514 belief evidence, world/arenas/day-cycle/time-skips, `RetryStepAsync` (no deadlock!), `CompatibilityProjector`, and Scene Image explicitness/wardrobe ports all work with zero regression. |
| 14 | **Real operator session & UI/editor proof** | Guided editors (`StoryletEditor`, `ScenarioDramaSetupCard`, `EncounterPolicy`, `EngineSettings`) save & validate without raw JSON; `DirectorPanel` displays 5 axes, participants, policy, multi-target responses, and per-viewer display state; fresh operator app session completes the intended cycle cleanly. |

---

## 8. Existing functionality that must NOT regress

Implementers must verify preservation of these shipped capabilities on every phase that touches their seams:

1. **D-134 Asset Manager single-author places** (`DramaLocationsProjector`, `ResolvedSetupJson` snapshot).
2. **D-135 / D-412 Wardrobe continuity & re-dress** (`WardrobeStateFold`, `WardrobeReDress`, `WardrobeContinuityFilter`, `DramaSceneImageWardrobeContext`).
3. **D-316 / D-378 / D-463 / D-464 / D-487–D-491 Concealed watcher path** (trail, `WatcherPov` first-person covert, residue naming, rendered `conceal.watcher.return` before `finishresolve.return`, repeat-encounter catch-up).
4. **D-379 S4 Failed-act rejection** (`ActDefining` hard reject before commit; rejected wrong-act writes zero facts/acts/frames; `intimacy-attempt` is diagnostic only).
5. **D-383 / D-385 Display vs encounter exposure separation** (display never enters `ExposurePolicy` or encounter route; `DisplayWitness` owns husband display perception).
6. **D-437 / D-512 / D-525 Four-axis dialogue planner** (V/X climb + role-relative adoration + OM-only husband-reference axis + UI create/genesis pins).
7. **D-462 / D-518 / D-519 / D-522 State-opened act menu** (no ladder ordering/repeat ban/every-third-beat lock; continuity preference never overrides a better-aligned display).
8. **D-465 / D-504 / D-510 / D-511 Finish menu & hand-finish semantics** (model-chosen permitted menu, wife-heat gate, hand finish is release not landing target, `On Back` retired).
9. **D-466 / D-478 / D-482 / D-517 Post-encounter window** (per-encounter compose → 2 couple/world beats with probe & no solo wife escape → `got-away` realization → fresh pre-scene).
10. **D-500 / D-501 / D-503 / D-505 / D-506 Writer prompt & memory contract** (prose `MEMORY`, natural `BELIEFS`, separate raw verifier `ViewReference`, single open-act stop, wardrobe transitions, no closing-paragraph replay, same-staging continuation, `State in words`, rung-3 act-terms precedence).
11. **D-508 / D-513 / D-516 / D-520 Advance & display-response discipline** (raw uncapped willingness, authored per-band floor table, display debt blocks contact & route until overture, single `TurnScheduler`).
12. **Compatibility & tools** (`CompatibilityProjector`, `DramaSceneImageNarrativeContext`, `DramaSceneImageWardrobeContext`, `DbQuery` journal commands, `CommittedTextInput` caret safety in Razor forms).

---

## 9. Test coverage, pre-existing reds/skips, and false-confidence remediation `[code]`

### Current test debt verified in tree

1. **94 skipped tests across 17 files (`[code: grep Skip =]`):**
   - 78 skips labeled `D-132: retired-ladder fixture` (`RelocationTests` 25, `BetrayalGravityTests` 19, `PackSeedingTests` 12, `ArcBasinCompletionTests` 8, `ExclusivePairContractTests` 4, `LadderCrossingPropensityTests` 3, `SelectionVarietyTests` 3, `OtherManApproachTests` 2, `BeatChangesTheWorldTests` 1, `PlannedFactPairsTests` 1).
   - 14 skips labeled `arc removal` (`CompletionCheckTests` 8, `CompletionKindTests` 2, `StateCommitterTests` 1, `DepartureStarvationTests` 1, `ThemeReplayIdentityTests` 1, plus `ThemeDudReleaseOrchestratorTests` 1).
   - 2 skips labeled `D-146` (`D142EligibilityAuditTests` 2).
2. **Documented pre-existing failing tests (`[code / VERIFICATION-LOG.md / DECISIONS.md]` — NOT run here, reported from verified codebase & logs):**
   - `DramaRetryTests.RetryStep_DrawsNewValues_AndKeepsBothAttempts` — **real production deadlock** (`[code: DramaStepOrchestrator.Retry.cs:695, 746]`, fixed in Phase 0!).
   - `PartyRoomGraphContentTests.EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes` (expects 12 rooms, pack has 13).
   - `PackMappingAuditTests` (2: `conceal.watcher.return` relocation `believed-place`; `wife.realizes` unknown `thread-start`).
   - `PackCatalogValidationTests` V-014 (`budgetpacket.brief` source type `operator` — retired in Phase 3!).
   - `NoPackEntryCarriesMojibake` (mojibake in pack entries including `group.takes-two.md`, `compete.chooses.md`, `ScenarioSetup/a3f6e87d...md` `[code]`).
   - `PurposeBuiltEditorWiringTests.EngineCap...` (fixture `EngineSettings` omits D-513 `advanceResponse`), `DramaEditorChecklistTests` (4 descriptor gaps).
   - Stale expectation tests predating D-186/D-195/D-385/D-449/D-462/D-513: `StoryletSelectorTests` (2 pin/band), `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`, `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`, `EncounterPhaseTests` (2), `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`, `ActStagingTests` (3 undress/garment), `DisplayPerceptionDecisionTests` (2 using observer-mode `display.kneel`), `ExhibitionismCompleteTests` (1 D-340), `RefractoryTests`, `ProseContradictionRepairTests`, `DeterministicVerifierTests` (private-target wording), `DriftApplierTests` (3), `AgendaPropensityDerivationTests`, `ConsequenceWiringTests`, `ConcurrentArenasTests` / `BeatLocationTests` / `CloseRelocationTests`.
3. **False-confidence patterns to eliminate (P5):**
   - **`MultiOtherMenCompleteTests.cs`** `[code: :30-31]`: uses `"dean"`/`"sam"` IDs (`"dean" < "sam"`) instead of real Party GUIDs (`Sam "28d6..." < Dean "a9e0..."`), masking the GUID-sort inversion bug, and bypasses `AgentDirector`/`DramaStepOrchestrator`!
   - **`HeadlessSimulator.cs`** `[code: :350-550]`: bypasses `AgentDirector`, `EncounterFrame`, `SceneBudget`, `ExposurePolicy`, `AdvanceResponse`, `DisplayWitness`, `DialoguePlanner`, `FacadeCover`, and `FinishSelectionPolicy`! Fixed in Phase 8.
   - **Unit fixtures using `FakeCelState` / `DramaLlmDoubles` without real-pack orchestrator wiring:** every phase adds at least one **real-pack** test exercising `DramaStepCatalog` + `StoryletSelector` + `AgentDirector` + `StateCommitter` + `JournalReplay` together!

---

## 10. Decision queue requiring operator rulings (all OPEN — DESIGN GAPS)

No runtime implementation may assume any answer below. Present options with pros/cons and recommendations; record the
operator's rulings in `DECISIONS.md` (append-only) before starting Phase 0/1 code.

| ID | Decision Question | Options | Pros / Cons | Recommendation |
|---|---|---|---|---|
| **DQ-1** | **Maximum N (`maxOtherMen`) & scope** | **(A)** Required per-scenario `ScenarioSetup.maxOtherMen` validated `1..EngineSettings.cast.maxOtherMenCeiling` (seeded `9`), no code default; **(B)** Global-only ceiling in `EngineSettings`; **(C)** Fixed hard limit of `3`. | **(A)** Lets each scenario state its own intended cast cap while preventing unbounded combinatorics globally; zero code defaults. **(B)** Cannot warn when a 1-man scenario accidentally adds extra men. **(C)** Violates single-digit N extensibility. | **Option A** (`EngineSettings.cast.maxOtherMenCeiling = 9`, required `ScenarioSetup.maxOtherMen`, fail `DRAMA-CFG-002` with IDs, no truncation). |
| **DQ-2** | **Encounter budget unit & initial dynamic budget matrix** | **(A)** One landed intimate-act **step** spends `storylet.budgetCost` (authored `1` for normal acts, `>1` optional for rare multi-act beats), driven by `EncounterPolicy` over `(Setting, Exposure, Time, Company)`; **(B)** Count **all** scene beats (including world/watcher/flirt beats); **(C)** Multiply budget cost by participant count (`2` units for a 2-man act). | **(A)** Matches D-245 (world/watcher beats don't steal act budget) and keeps shared scenes flowing without artificial inflation. **(B)** Re-introduces the D-245 session `2f921cd8` bug. **(C)** Prematurely ends shared encounters after 1 beat. | **Option A** (landed intimate-act steps × authored `budgetCost`, driven by `EncounterPolicy`). |
| **DQ-3** | **Shared-encounter finish policy** | **(A)** Policy-controlled per `EncounterPolicy.FinishPolicy`: `SingleFinishEnds` (for Brief/Public+Covered), `AllActiveMenMustFinish` (for Private Some/Long shared), or `MinFinishes`; **(B)** Always `SingleFinishEnds`; **(C)** Always `AllActiveMenMustFinish` even in Brief/Public+Covered. | **(A)** Matches real genre flow (a quickie/facade ends on first finish; a long private threesome lets both men finish without premature wife arousal drop). **(B)** Cuts private threesomes short after Man 1. **(C)** Traps brief/facade scenes trying to finish a 2nd man with no time/cover. | **Option A** (authored `FinishPolicy` on `EncounterPolicy`, with per-finisher vs encounter-end `PostCrossing.Release`). |
| **DQ-4** | **Joining consent rule (who must accept a mid-encounter join?)** | **(A)** Unanimous target-state accept: the joining man AND the wife (and, if initiated by an outside man, the currently active man(s) too, or policy flag `requireExistingMenConsent`); **(B)** Only the joining man and the wife answer (existing active man never vetoes); **(C)** One group proposition binds all named men if the wife says yes (no per-man check). | **(A)** Zero blanket consent, every participant has genuine agency (including jealousy/rivalry!). **(B)** Simpler, works for wife-centered NTR where existing man tolerates a 2nd bull unless authored otherwise. **(C)** Violates per-actor agency & persona causality. | **Option A with authored policy flag** (`requireExistingMenConsent` on `EncounterPolicy` or storylet; ALWAYS require both wife & joining man to answer independently; NEVER Option C!). |
| **DQ-5** | **Shared encounter frame vs simultaneous pair frames** | **(A)** One shared `EncounterFrame` + `EncounterParticipantSet` + `ActBudget` for men in the same room/scene, with participant-scoped state/dyads/acts/finishes, while separate rooms/times get separate frames; **(B)** Separate simultaneous pair frames even in the same room. | **(A)** Single budget, coherent policy, clean group finish/resolve/return, matches `SceneBoundary` group precedent. **(B)** Conflicting budgets, premature pair closes, double-spent acts. | **Option A** (one shared frame per shared scene; independent frames for separate encounters). |
| **DQ-6** | **Initial multi-man content scope** | **(A)** Engine supports full 1..N from Phase 1; migrate `group.*` + `compete.*` + `rival.*` + author minimal semantic join/leave/multi-display/2..N-man beats validated for **1, 2, and 3 men**; **(B)** Engine + full new 3-man/4-man storylet libraries up front; **(C)** Engine 1..2 men only. | **(A)** Proves full N engine without combinatorial authoring bloat. **(B)** Massive unvalidated content churn before acceptance. **(C)** Fails the operator's `N >= 3` requirement. | **Option A**. |
| **DQ-7** | **Old sessions (`EngineSchemaVersion = 1`) & post-encounter uninvolved men** | *Part 1 (old sessions):* **(A)** Strictly read-only / replay-only (`DRAMA-MIG-001` on `PlayStep`/`RetryStep`); **(B)** Write a one-time DB migrator rewriting old session journals to v2. *Part 2 (post-encounter `OtherMenAway`):* **(1)** Only the men who participated in the finished encounter stay away during Settling/World; **(2)** All cast other men stay away during Settling/World. | *Part 1:* **(A)** Preserves 100% SHA-256 hash & journal truth with zero silent rebinding (matches D-512/D-525 precedent). **(B)** Risks corrupting historical journals & breaks replay hashes. *Part 2:* **(1)** An uninvolved 2nd man at the party can still exist in world beats (natural for a multi-man party); **(2)** Simpler couple-only window like D-478. | **Part 1: Option A** (replay-only + `DRAMA-MIG-001`). **Part 2: Option (1)** (encounter's participating men away; uninvolved men remain at the party — confirm if operator prefers couple-only Option 2!). |
| **DQ-8** | **Authored slot names (`other`, `other2`)** | **(A)** Keep `other` and `other2` as stable **semantic role names** in existing storylet CEL while `EncounterBinder` binds them dynamically from the pool (never cast index); **(B)** Rename every role in all 503 storylets to `manA`/`manB` / `participant[i]`. | **(A)** Preserves all 503 storylets' CEL expressions and avoids a risky 503-file CEL rewrite while eliminating 100% of cast-order coupling. **(B)** Huge churn and test breakage for purely cosmetic names. | **Option A**. |
| **DQ-9** | **Men-touching-each-other rule & Public+Covered multi-body zone capacity** | *Part 1 (no-contact between men):* **(A)** Authored per-storylet contract/boundary (`BoundaryRule` `boundary.no-same-sex` remains scenario-opt-in per I-18, plus content `mustNot` on hetero group acts); **(B)** Hard global engine ban. *Part 2 (cover zone capacity):* **(1)** Add required `maxCoveredParticipants` on `CoverZone` (so a small counter hides 2 while a wide couch/booth hides 3); **(2)** Any matching `CoverZone` hides any N participants. | *Part 1:* **(A)** Matches `ARCHITECTURE-V2 §17` and I-18 (boundaries are authored data, never hardcoded global engine rules). *Part 2:* **(1)** Prevents absurd "4 people hidden behind one barstool" scenes using real room geometry; **(2)** Less room-graph authoring up front. | **Part 1: Option A.** **Part 2: Option (1)** (required `maxCoveredParticipants` on `CoverZone`, seeded in `party.json` and Location Studio editor). |
| **DQ-10** | **Private setting floor, Time derivation & material-change re-resolution** | *Setting:* **(A)** `Private` requires `VisibleOutsiders == 0` AND `place.Privacy >= EngineSettings.encounter.privatePrivacyFloor` (seeded `50` or `67` — confirm); **(B)** `Private` = `VisibleOutsiders == 0` at ANY place (even an empty hallway or living room when everyone went to the den!). *Freeze/recompute:* **(1)** Freeze policy at open, append successor frame & re-resolve remaining budget/finish on material axis/participant change (preserving `ActsLanded`); **(2)** Never re-resolve mid-scene; **(3)** Recompute every beat without freezing. | *Setting:* **(B)** matches the operator's verbatim *"Private means they are alone (or think they are alone)"* while `ExposurePolicy` (`undressLimit`/`WalkIn`/traffic) still governs what acts are safe in an empty hallway! **(A)** treats an empty living room as Public even with zero outsiders. *Freeze:* **(1)** gives continuity AND adapts cleanly when a 2nd man joins or an outsider walks in! | **Setting: Option B** (pure closed-circle `VisibleOutsiders == 0`, with `ExposurePolicy` owning place safety/walk-in/undress limits — confirm!). **Freeze: Option (1)** (freeze at open + successor frame on material change, preserving `ActsLanded`). |
| **DQ-11** | **`ArcRecognizer` / `DramaState.Arcs` drift & D-209 cooldown timers** | *Arcs:* **(A)** Restore `ArcRecognizer` descriptive recognition into `CommitResult.Arcs` / inspector (matching `ARCHITECTURE-V2 A-38` & `DATA-MODEL §6.1`); **(B)** Formally retire `ArcRecognizer` and update `DATA-MODEL §6.1` + remove the 14 skipped arc-removal tests. *Cooldowns (D-209):* **(1)** Keep repetition-suppression `Storylet.Cooldown` (allowed by A-40) and move `ThemeIgnition.CooldownBeats`/`CompletionCheck.MinimumBeatsBeforeClosing` into `EngineSettings.selector` (or replace with stat/state predicates per D-209!). | Resolving both eliminates long-standing spec-vs-code drift (`ISSUES.md` I-49, `DECISIONS.md` D-209) and 14 skipped tests cleanly. | **Arcs: confirm A vs B** (recommend **B** if descriptive arcs are genuinely retired, or **A** if endings/basins are coming back — operator call!). **Cooldowns: Option (1)** — keep per-storylet repetition cooldowns (A-40), remove beat-count locks (`MinimumBeatsBeforeClosing` / `ThemeIgnition.CooldownBeats`) in favor of state/authored `EngineSettings` controls! |
| **DQ-12** | **D-514 Belief Evidence scope & D-442 pre-encounter relationship** | *D-514:* Approve Option A (creation-side optional `Evidence` on `Belief`/`BeliefUpdate`/`BeliefView`, `WhenWritingNull`) + authoritative `what` fix on `watch.confront.md` (and any other `fact('discovered', ...)` missing `what`) inside Phase 6, OR keep code-only suppression for `watch.confront`. *D-442 (1c–1g making-out merge & `content:pre`):* Confirm D-442 stays a **separate** content-granularity track outside D-527 (recommended) rather than expanding D-527's blast radius. | Including D-514 Option A inside Phase 6 solves Ken's generic `BELIEFS` cleanly during `PerceptionAndBeliefPass` with zero replay breakage; keeping D-442 separate prevents scope explosion. | **Approve D-514 Option A + `watch.confront` `what` in Phase 6; keep D-442 separate.** |

---

## 11. Immediate next step and remaining unknowns

### Immediate next step
1. **Operator reviews and rules on Decision Queue §10 (DQ-1..DQ-12).**
2. Append the operator's rulings to `DECISIONS.md` (do NOT invent or pre-write them).
3. Request an explicit **go** for **Phase 0** (schema-version column `EngineSchemaVersion`, `DRAMA-MIG-001` guard, `RetryStepCoreAsync` deadlock fix, and replacing the 6 silent `catch (JsonException)` blocks with `DRAMA-JRN-001`).

### Remaining unknowns (explicitly surfaced — never hidden)

1. **`PartyRoomGraphContentTests` & real `party.json` impact of the `ReadFacadeForAudience` shared-zone fix (`[inference]`):** fixing `RoomGraph.ReadFacadeForAudience` to intersect all visible outsiders on **one shared `CoverZone`** is undeniably more faithful to physical reality, but we have not yet audited every room in `content/drama/room-graph/party.json` to see whether any room (e.g. living room, kitchen, game room) currently lacks a single zone hiding lap contact from BOTH `husband` and `guests` simultaneously. Verify during Phase 1 before seeding!
2. **Active operator-edited catalog rows in `dreamgenclone.dev.db` (`[journal / inference]`):** recent seed reports show `skippedOperatorEdited=2` (one is `char.becky` v9 from D-525; the second is likely an operator-edited `ScenarioSetup` or `EngineSettings`). Before Phase 1/7 adds required fields (`maxOtherMen`, new `EngineSettings` subsections), inspect the operator-edited rows via `DbQuery` (read-only) and prepare an explicit backed-up migration plan so the operator's edits are never lost or broken!
3. **`DisplayWitness` `thrills` knowledge gap (`[journal: 4eec4d96; inference]`):** `ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md §3` notes that session `4eec4d96` had `displayWitness` resolve `thrills` without writing `hides-knows`/`watched`/`noticed`; the exact intended knowledge fact (`hides-knows` vs `knows-she-does-not` vs `watched`) should be confirmed against `DisplayWitness.cs` before Phase 4 modifies it.
4. **Non-rendered actor memory in `ActorMemoryBuilder` (`[code: ActorMemoryBuilder.cs:71-76]`):** D-500's simplified first slice omits prior steps where an actor was physically present in the room but did not have a rendering position. In a 2–3 man shared/party scene, if Sam is silently in the room during Becky+Dean's beat and joins next beat, Sam gets `BELIEFS` and `LOCATION` but no `MEMORY` prose of that earlier beat unless D-500's broader prior-`ActorView` slice is requested later.
5. **Pre-existing test failures in the working tree (`[inference]`):** because this is a planning-only pass, no `dotnet test` run was executed here; the §9 pre-existing-red list is compiled from `[code]` inspection and recent `VERIFICATION-LOG.md`/`DECISIONS.md` entries. Phase 0/1 must run each targeted filter before & after its edit to confirm exact baseline counts.
6. **Three-speaker / four-speaker `EngineSettings.sectionBudgets.speech` ceiling (`[inference]`):** D-494 raised `sectionBudgets.speech` to `4000` and verified 2- and 3-speaker sections (`[DECISIONS.md D-494]`). A 4-speaker shared encounter (wife + 3 other men, or wife + 2 other men + participating husband) may exceed `4000` characters (`DRAMA-BUD-001`) unless measured and tuned in Phase 5/7!
7. **D-442 pre-encounter granularity & D-441 opening trigger (`[spec: D-441, D-442]`):** still paused in discovery. D-527 preserves D-446/D-508/D-513/D-516/D-520's current advance/display-debt/response gates and generalizes them to 1–N men; merging 1c–1g into one making-out beat or introducing a `content:pre` family remains an independent follow-on decision.