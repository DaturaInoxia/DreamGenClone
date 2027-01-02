> **Note (2026-11-26):** the running beat-by-beat record for session `a0be8977-df7d-4a8c-a98a-929337854a2f`
> (Pass 4) now lives in **`SESSION-a0be8977-PASS4.md`**. This file keeps the earlier passes and the corrections
> made during Pass 4; where they disagree, the session file is authoritative for Pass 4.
# DRAMA â€” VERIFICATION LOG

## D-628 approved live-regression repair - 2027-01-02; targeted-tested, not night-accepted

Operator: **"Go ahead with all three repairs and targeted verification."** Direct implementation, no delegation.
Original evidence remains session `c477a2ba-8ea0-4924-a64e-090eb0168454`, especially cover 7, hearing/trail 8/9,
eligible contact displaced by watchful 12, and encounter/private routing 16/17.

- [code] Active scoped pair cover is a prerequisite alternative in all eight `act.touch.clothed*` entries, not
  consent or an opener. Existing per-act response rejects refusal and released cover.
- [code] `DramaStepPlanner` uses `SceneBoundary.HasActiveIndependentRoutePosition`; `AgentDirector` intersects
  concrete positioned partners with drawable contact, filters redundant pair display/flirt/passive-watch, and feeds
  the existing `MayPreferActByOther` policy. Single scheduler, manager, actual interrupt and other-man isolation remain.
- [code] `HusbandWitness`/`ContractBuilder` supply valid in-scene public-surface private prose under cover, including
  missed meaning, and merge existing husband positions. Concealed `WatcherPov` includes non-encounter preludes,
  retaining perception limits. `StateCommitter` keeps passive-watch concealment, not actual open-action concealment.
- [code] `StoryletSelector` grounds hearing through `ActContinuity.Open` and
  `DiscoveryObservation.HasAudibleActPath`; invalid required sound fails `DRAMA-CFG-002`. Content and both trail
  consumers agree on a concrete pair/husband `kind:'encounter'` cue. Public pair cover excludes trailing; private
  departure and watcher-return/non-finish paths remain.
- Build: `dotnet build DreamGenClone.sln --no-restore --nologo --verbosity quiet`: **0 errors / 13 warnings**.
- Final gate: `dotnet test DreamGenClone.Tests --no-restore --nologo --filter "<D-628 handoff approved-repair class union>"`
  with console minimal logger: **382 passed / 0 failed / 0 skipped**, 12 seconds. The handoff lists the exact 21
  `FullyQualifiedName~` class selectors, joined by `|`.
- Added consumer proofs include concrete readiness/no bleed, all eight contact variants/refusal/release, observer
  contracts and concealed prelude, invalid/quiet/carrying sound, public-cover rejection in both trail consumers.
  Final consumer review found `content:facilitate` rows also tagged watchful; the director and committer now share
  `HusbandWitness.IsPassiveObservation`, exempting actual facilitator/interrupt/confrontation actions. Seven added
  action-family cases cover three real director rows and four commit cleanup cases, including covert arrangement.
  This supersedes the intermediate 375/375 run, not its historical observation.
  Existing private return, post-encounter, multi-man, route-budget and orchestration tests are in the union.
  One older tactile-knowledge fixture was corrected to use the actual wife-initiated act; the other-initiated
  act correctly does not give her that private tactile directive. No weakened assertion or skip.
- Manifest-only command:
  `dotnet run --no-build --project DreamGenClone.SessionHarness -- pack-manifest --dir content\drama --version 2.0.56`.
  **988 entries**, hash `9be535518b4e01dc0a44b8b0276fc809a032b450b995a29742fb4cff75f72599`;
  `PackValidityTests` confirms the manifest matches the files. This did not run a session or seed a database.

No DB mutation/seed, publish/restart, live night or harness night. Existing ImageSharp advisories/SSL feed warnings
are not repaired here. The seven broader fixture failures and existing 19-entry fallback-guard debt from the earlier
crash-pass audits remain separate unresolved observations; no full-suite-green claim.
Updated handoff, route plan, intent, component reference, selection spec, night invariants, backlog and holistic index.
Next: authorized deployment/seed and an operator-run **new session** for actual progression, continued bounded observer
prose, no fabricated hearing/trail and independent private/declined/non-finish acceptance.

## D-604 - public-prose / knowledge boundary investigation (2026-12-29, session `9aed5daa`, follow-up to D-603)

- [journal] Session `9aed5daa` step 12 committed `finish` on the Public channel with `a=Dean`, `b=Becky`, `place=On Tits`, `act=grinding`; step 13 committed `finish-resolved` on the Private channel with `how=leave`. The residue and choice are already in state.
- [code] `ExtractionPromptTemplate` sets `channel` to where the prose states it and requires a Public fact to quote the shared scene (`ExtractionPromptTemplate.cs:68-71`); `ViewBuilder.Perceives` treats a Public fact as perceived by any agent at the **current** scene location (`ViewBuilder.cs:577-581`); `Fact` persists no location/observer scope (`DramaState.cs:20-31`); `ExtractionRequest` has no narration-authority field (`IDramaExtractionClient.cs:66-103`).
- [journal] Step 14 attempt 4 verifier call `d9448e2583cb47b3a01276887c39c21f`: the husband's perceivedContext contains the step-12 bunkie facts (`On Tits`, `finish`, `orgasm`, `wet-pussy`, `desire-spoken`, `mutual-engagement`). His writer prompt `147cb613b67f4cb6abf74d43e0e3d02f` does not contain `On Tits`.
- [code] The writer gets `MEMORY`/`BELIEFS` only (`DramaPromptBuilder.cs:390-394`); actor memory skips non-rendering steps and omits facts (`ActorMemoryBuilder.cs:19-24,76-81,119-121`); the verifier gets raw perceived facts (`DramaPromptBuilder.cs:420-447`). The two knowledge models disagree.
- [code] D-603's verifier no-violation path leaves permitted interiority in extraction; advisory blanking covers only marked findings (`DramaStepOrchestrator.cs:7739-7744`, `DramaExtractionClient.cs:62-65`, `ExtractionPromptTemplate.cs:74-76`).
- [code] The storylet `finishresolve.return` clause and generated must-not (`ContractBuilder.cs:4875-4907`) are prose guards, not knowledge guards; the existing finish leak occurs with or without them.
- **No engine code changed and no tests run in this pass.** Plan and open operator questions: `D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`. Do not remove the contract clauses until workstreams A-C land.

## D-603 - scene interiority leak: prose-first narration authority permits a listed present participant's own interiority and residue (2026-12-29, session `9aed5daa` step 14)

- [code] `VerifierPromptTemplate.cs`: under narration authority (`scene.narration.participantStates`) the scene may state a listed present participant's own thoughts, decisions, cravings, feelings and residue; the verifier reports no violation for it (not `privateInPublic`, `covertInPublic`, `knowledgeOutsideView`, `participantInteriority`). Outsider interiority and no-authority scenes still leak; `participantInteriority` is no longer emitted.
- [code] `DramaScenePromptBuilder.ParticipantNarrationRule`: invites stated residue/decision/craving in coherent sentences; keeps no-invented-consent/decision/discovery/disclosure/off-screen/completed-act, narrator-access-is-not-character-knowledge and outsiders-stay-outside guards. Strict's `ExternalNarrationRule` unchanged.
- [code] `ProseFirstAdvisory.Classify`: a still-over-reported scene `privateInPublic`/`covertInPublic` Leak is advisory only when prose-first narration is enabled, the scene carries narration authority, and the subject is a listed present participant's unique render quote. Outsider, unattributed finding, Strict and no-authority stay blocking.
- [code; journal] Evidence: `9aed5daa...:step:14:4` failed with 2 blocking `privateInPublic` findings and the double-report on attempt 1; `DramaLlmCalls` `b835ed84e38f4fd982ab5db2d0380e33` shows the scene contract still says "the room's words never name the act, the finish or the residue" and "her private thought or interiority in the shared scene" - a remaining content/contract contradiction outside D-603, recorded in the plan section 7 and backlog.
- [test] `ProseFirstVerificationTests.OverReportedSceneInteriority_IsAdvisoryOnlyForAListedPresentParticipant` (5 cases), `ProseFirstVerificationTests.ProseFirst_OverReportedSceneInteriority_CommitsAsAdvisoryWithoutRepair`, `DramaScenePromptBuilderTests.ParticipantNarrationRule_InvitesStatedInteriorityAndResidue_AndKeepsTheGuards`, `DramaVerifierClientTests.SystemPrompt_PermitsPresentParticipantInteriorityUnderNarrationAuthority_AndStillLeaksOutsiders`.
- Targeted runs: `ProseFirstVerificationTests` + `DramaScenePromptBuilderTests` + `DramaVerifierClientTests` **103/103**; `DirectedSelectionIgnitionTests` + `ProseFirstPolicyResolutionTests` + `DramaKindDescriptorsTests` + `RepairLoopTests` **45/45**; build **0 errors**. No content/pack/DB change; no publish/restart; no paid call or night. Acceptance: new session or retry of step 14 with `verifier.prose-first`.

## D-601 - facade cover discover-risk, act cover classification, single-move zone pinning, clean take-cover contracts, and live facade discovery risk (2026-12-29, session `227283c1`)

- [journal] Session `227283c1-4353-437a-9c53-f5027c820e1f`: step 5 `cover.pair.take` wrote hardcoded `kind: 'table'`
  with `FacadeSightline == null` and staged the pair in the chimney-breast alcove; step 6 `act.breast` (`2d`) fell
  through `RoomGraph.FacadeFamily` to `WarmUpFamily` and moved them a second time behind `living-room.couch-back-hearth`
  (floor-hide); step 7 `act.grind.her` (`4c`) passed behind the couch-back via `"grinding" => ["lap", "standing-grope"]`;
  same-room covered facade short-circuited `DiscoveryObservation` (`Perceives == false`).
- [code] Implemented Workstreams A–D + `cover.pair.take` / `frame.cover.take` overhaul:
  - Required `CoverZone.DiscoverRisk` (0–100) + `DiscoverRiskNote`, `EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk` (`60`),
    strict `PayloadSchemaValidator`, `LocationStudio.razor` editor UI, `DramaKindDescriptors`, and all 44 `party.json`
    zones analysed/authored (added viable standing `living-room.drinks-sideboard` risk 25; `couch-back-hearth` 85 ruled out).
  - `RoomGraph.ReadFacadeForAudience` filters by `maxDiscoverRisk`, prefers lower risk on ties, and honors `pinnedZoneId`;
    `RoomGraph.HasViableCoverZone` + `LocationMap` (`relocation: "covered"`) stays only when origin has viable cover and
    relocates otherwise (empty room derives `Private` via `EncounterAxesDerivation`).
  - `RoomGraph.FacadeFamily` / `FacadeFamilyForCode` / `HidingPartsOf`: `2a`/`2d` → `UpperBodyActFamily` (`upper-body`/`whole-body`),
    `2b` and all grinding (`1g`/`2e`/`4c`) → `FullBodyActFamily` (`whole-body`).
  - `SceneBriefBuilder` resolves `FacadeSightline` on `cover.pair.take` / `frame.cover.take`; `ContractBuilder.FacadeTakeCoverClause`
    names the exact zone; `StateCommitter` stamps real `kind`/`zoneId`/`scope` onto `cover`/`cover-change`; `EncounterFrame.CoverZoneId`
    pins subsequent acts; `ContractBuilder.FacadeCoverClause(..., alreadyAtCover: true)` + `ActStaging.FacadeCoverContinuationClause`
    + cover-compatible upright `ActStaging` (`Standing Close` for `3a` behind standing covers) eliminate the second move.
  - Cleaned `cover.pair.take.md` and `frame.cover.take.md` contracts; added `facade.near-catch.md` + spatially grounded
    `DiscoveryObservation` → `AwarenessPass` for same-room covered facades.
- [code] Build `DreamGenClone.sln`: **0 errors**. Rebuilt targeted 20-class union (`FacadeCoverD601Tests` + `RoomGraph`
  + `FacadeCover` + `EncounterLegality` + `SceneBriefBuilder` + `ActStaging` + `ContractBuilder` + `SceneFrameContent`
  + `ConcealmentContent` + `DiscoveryObservation` + `AwarenessAndDiscovery` + `PackValidity` + `FacadeSightline` +
  `EncounterAxes` + `EncounterFrame` + `DramaLocationsProjector` + `SceneAssetServiceDramaAuthoring` + `StateCommitter`
  + `EscalationIsNeverExcluded` + `DramaStepPlanner`): **481/481 passed, 0 failed, 0 skipped**.
- [code] `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks`: **0 new findings** from D-601 (6 pre-existing
  untouched worktree findings reported separately).
- [code] Pack & dev DB: `pack-manifest --dir content\drama --version 2.0.37` → **986 entries**, hash
  `905b73c31ff4b9211171ad40c9bfbd90e907463dfbd761b0ea4848d5357606ff`; `drama-seed --check` passed;
  `drama-room-graph --force` wrote 12 Party rooms (1 already current, backup `artifacts\tmp\db-backup-room-graph-20261229-063043.db`);
  `drama-seed` applied (`inserted=1`, `upgraded=5`, `skippedOperatorEdited=3`, `unchanged=977`).
- **Open acceptance:** separately approved app publish/restart, then a new operator session verifying a covered facade
  with one cover move, no floor-hide, only cover-supported acts, and live risk.

## D-600 - open-encounter alternative guard in `ApplyAlternation` and `ApplyStatedIntention` (2026-12-28, session `1c4895ea` step 8)

- [journal] Session `1c4895ea-bade-4696-beae-2e480a3ce098`: step 5 `cover.pair.take`, step 6 attempt 2 `act.manual.her`
  (`intimacy-step` `3b`), step 7 `act.grind.her` (`intimacy-attempt` `4c`, because attempt 2 had pre-existing `Tempo`
  `stopOverrun` + `Commitment` `'his orgasm'` matching `wife-orgasm`, with no D-599 advisory violation on attempt 2).
  Last `thread-start` was step 4 (`escalation`), expiring at step 8 (`8 - 4 >= MaxBeats`).
- [code] Pre-fix reproduction in `SelectionAlternationTests`:
  - `Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter` failed with exact `DRAMA-SEL-002`
    (`act '3b', scene 1, kind 'facade', budget 1/2`, `'act.bare-skin' failed [budget:must-end-finishable];
    'act.manual.him' failed [alternation:escalation]; 'cover.pair.slip' failed []`).
  - `StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter` failed with sister `DRAMA-SEL-002`
    (`'act.gaze' failed [intention:due]; 'closing.arc.affair.feelings' failed []`).
  - Both positive alternation controls passed before and after.
- [code] Fix: `StoryletSelector.ApplyAlternation` and `ApplyStatedIntention` now require
  `(!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request))` for their alternative test, matching
  `ApplyHusbandRotation`, `ApplyRecentRepeatExclusion`, and `EnforceOpenEncounterHasAction`.
- [code] Post-fix rebuilt targeted filter:
  `Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter|Alternation_StillAlternatesInAnOpenEncounter_WhenAnAdmissibleActionOfAnotherKindExists|Alternation_StillAlternatesOutsideAnOpenEncounter|StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter|HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter|FinishReservationTests|EncounterRouteTests|EscalationIsNeverExcludedTests|FinishableLastActTests`
  passed **33/33**, plus `ConcealmentContentTests` **21/21** (**54/54**, 0 failed, 0 skipped).
- [code] Pre-existing reds reported separately (untouched): 3 known `SelectionAlternationTests` fixture reds (D-590f:
  missing `AdvanceResponsePolicy` on old `Select` helper) and 4 unrelated `StoryletSelectorTests` reds (3 `ClosedPair_*`
  and `AllActiveMenMustFinish_AfterDeanFinishes_SamFinishRemainsEligibleWhileDeanIsDeniedClosedByFinish`).
- **Open acceptance:** separately approved app publish/restart, then a live operator session verifying continuation
  without `DRAMA-SEL-002`. No content/pack change, DB mutation, app restart, paid call or harness night.

## D-599 - session-level prose-first verification: profile, shared settings form, advisory classifier (2026-12-28, plan `GROK-PROSE-FIRST-VERIFICATION-PLAN.md`)

### Approved section 12 implementation - prompt alignment and state-safe narration

- [code] Source/policy/UI/parser/repair/extraction changes and old-pin compatibility are recorded in plan section 12.6.
  One explicit optional narration extension; no auto-repin/model override. Shared active-participant supplied-state
  authority reaches writer and verifier on primary/retry. Unsupported or consequential findings stay blocking.
- [code] Replayed/public emotional passages retain their exact journaled evidence and reader-visible text, but cannot
  confirm public facts/checks. Initial/repaired extraction and the orchestrator admission boundary journal
  `DRAMA-EXT-004` discards. Independent covert/private evidence and new events remain eligible.
- [code] Pre-change baseline **183/183**. Final rebuilt targeted filter:
  `ProseFirstVerificationTests|RepairLoopTests|DramaScenePromptBuilderTests|DramaPromptBuilderTests|DramaVerifierClientTests|CheckOutcomeExtractionPromptTests|DramaExtractionClientTests|ProseFirstPolicyResolutionTests|PayloadSchemaValidatorTests|DramaKindDescriptorsTests|DramaSessionSettingsFormTests|StateCommitterTests|PromptPreambleTests|FactReconcilerTests|VerifierOutputParserTests|DramaRetryTests|SettingAndTimeOrchestrationTests|DramaSessionSettingsServiceTests`
  passed **483/483**, zero failed/skipped, using
  `dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-restore --nologo --filter "<FullyQualifiedName~ selector for each listed class, joined with |>" --verbosity minimal`.
  Additional `--filter "FullyQualifiedName~PackValidityTests"` rebuilt and passed **15/15** after the real-profile
  narration assertion. No full suite run; no failing selected tests remain.
- [code] Final evidence review additionally requires all advisory-pass public claims, including planned checks,
  to pass existing `ProseClaimGrounding` against the remaining scene. Removed/invented evidence is discarded with
  `DRAMA-EXT-004` on initial/repaired answers and at the orchestrator boundary. No-exclusion passes are unchanged.
  The final combined rebuilt filter (the above classes plus `PackValidityTests`) passed **498/498**, zero failed/skipped.
- [code] Concrete regressions: `ProseFirst_QuotedContractBeforeRenderedQuote_IsAdvisory`,
  `ParticipantInteriority_RequiresOwnSuppliedStateAndLiteraryClass`,
  `NarrationExtension_IsExplicit_AndMissingItsFlagFailsValidation`,
  `PrimaryAndRetry_UseTheSamePinnedNarrationAuthority`,
  `Extract_ReplayedActionCannotConfirmCheck_ButNewActionStillCan` (initial and malformed-answer repair),
  `LiterarySceneEvidence_DoesNotDiscardIndependentCovertEvidence`,
  `Commit_LiteraryReplayWithholdsOldCheckEffects_WhileFreshEvidenceStillApplies`,
  `TheSharedForm_AdvertisesParticipantNarrationOnlyWhenExplicitlyEnabled`.
  Intermediate new-fixture failures corrected forward; existing unrelated package/compiler/analyzer warnings remain.
- [code] `pack-manifest --dir content\drama --version 2.0.36` validated **985** entries;
  hash `a59aa1162d6aefde5376a5a527ac0f6eead8e8796555d192132f7083978e6afc`.
  **No DB seed/mutation, app publish/restart, paid call or harness night.**
- **Open acceptance:** separately approved content publication + app deployment, then a new operator session using
  the updated pinned Prose-first entry. Old sessions keep old profile semantics; journals were not rewritten.
  No measured Grok compliance/cost improvement yet.

### Live failure correction - `df82e9a6` step `4:2`

- [journal] Stored verification confirms `verifier.prose-first`, revision 1; final findings: private
  `wordBandMissed` (91 over 80 words) and the previous page's closing sentence replayed verbatim.
  The quoted sentence is in step 3's committed scene.
- [code] Root: quote extraction required `the prose instead:` while the actual finding used
  `replaying ... verbatim: "..."`. Corrected paired straight/typographic double-quote extraction without changing
  configured acceptance. Place/frame guards remain binding, including the engine place-clause form.
- [code] Rejection summaries now use the existing effective action to exclude non-blocking warnings.
  The private length warning was already non-blocking; all attempt findings remain journaled.
- [code] Baseline command:
  `dotnet test DreamGenClone.Tests\DreamGenClone.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~ProseFirstVerificationTests|FullyQualifiedName~RepairLoopTests" --verbosity minimal`
  passed **36/36**. Five new cases failed before implementation correction. The same affected-class command
  rebuilt and passed **41/41**, zero failed/skipped, after correction. It includes exact replay wording,
  parenthesized/typographic quote variants, replay plus actual 91-word private text, and blocker-only summaries.
  Existing Strict, hard-defect, and budget tests remain green. Pre-existing package and compiler/analyzer warnings
  are unrelated; no dependencies were changed.
- **Open acceptance:** operator loads the rebuilt app and explicitly retries or starts a new session.
  No app publish/restart, paid calls, harness execution, or DB mutation performed.

- [code] `VerifierPolicy` gains the optional `ProseFirst` block (`ProseFirstSettings(advisoryReplay, advisoryRecap)`; absent = Strict); `PayloadSchemaValidator.ValidateVerifierPolicy` requires both flags when the block is present; the guided editor (`DramaKindDescriptors.VerifierPolicy`) exposes both. New content entry `content/drama/VerifierPolicy/verifier.prose-first.md` (`maxRepairs: 1`, the default per-class map, both advisory flags on). Pack rebuilt to `drama-core@2.0.35` (985 entries, hash `17d5e3e839010cf25f3d142d2a796d9186fd69749b01b13f27bd8f779fcc1760`); `drama-seed` inserted=1, upgraded=0, skippedOperatorEdited=3, unchanged=981, pruned=0.
- [code] `SessionSettings` gains `VerificationProfileId` (default `verifier.default`) and `SettingsRevision`. `DramaStepCatalogBuilder` resolves the session's profile through ONE path (empty -> `DRAMA-CFG-002`; unknown entry -> `DRAMA-CFG-001`; a session pinning VerifierPolicy must pin its selected profile -> `DRAMA-CFG-001`) and carries `PolicyProfileId`/`SettingsRevision` on the step catalog. `GenesisCatalogBuilder` now pins every VerifierPolicy entry. `RepairRequest.PreviousPageText` carries the previous committed page on the primary and retry paths.
- [code] `RepairLoop` + new `ProseFirstAdvisory`: under a Prose-first profile a Continuity finding whose quoted prose is already-played material from the previous page (whitespace-normalised containment), not a place/frame violation, is marked `advisory(prose-first):` - a journaled warning (one `DramaProseDeviation` event where it is found) that commits without a rewrite and never spends the repair budget; everything else stays blocking. Every step's `VerificationJson` carries `verificationProfile` + `settingsRevision` (commit, retry, failure paths).
- [code] UI: shared `DramaSessionSettingsForm` (profile select + the selected profile's repair budget, blocking/accepted classes, never-relaxed boundaries, advisory flags) rendered by `DramaSessionOptions.razor` (Strict initial) and the `DramaWorkspace.razor` "Session settings" popup (loads saved settings; saves through the new `DramaSessionSettingsService` - header-only `UpsertSessionAsync`, revision +1, no journal step, no model call, no retry; Cancel changes nothing; errors stay visible). `DramaSessionCreation.BuildSettings` persists the choice; `DramaSessionCreationRequest` carries it.
- [test] New `ProseFirstVerificationTests` **12/12**; `ProseFirstPolicyResolutionTests` **6/6**; `DramaSessionSettingsServiceTests` **6/6**; `DramaSessionSettingsFormTests` **4/4**; extended `DramaSessionCreationTests` +3, `PayloadSchemaValidatorTests` +1 case, `PackValidityTests` +1, `DramaKindDescriptorsTests` +1 - the combined new/affected filter **258/258**. Affected consumer families: RepairLoop/Workspace/Options/Editors/PackSeeding/S4/ProseContradiction/SessionSurvival/Orchestrator **131 passed / 0 failed / 12 pre-existing skips**; Genesis/Harness/CastAdmission **349 passed / 1 failed / 3 skipped** - the one red is `ConvertRunner_CopiesTheDatabase_AndWritesValidEntriesWithProvenance`, verified pre-existing at HEAD in a clean worktree (the migration converter's `char.sam` fixture mismatch, unrelated).
- **Open / acceptance:** rebuild + a new operator session: creation selects Strict; the popup switches the session to Prose-first mid-session; a replayed closing commits as a visible warning without a rewrite; hard boundaries/wrong acts/format failures still block; the journal names the profile and revision per step. Open rulings not decided by this pass: the §6 extraction-attribution remedy and the §5 soft-deviation acceptance action. Backlog D-599; DECISIONS D-599; HOLISTIC-STATE re-stamped. No app publish/restart, no harness run.

## D-587 - word-band misses never block or spend a repair; a brief previous-closing bridge is not a Continue: rewind (2026-12-26, session `3ebc5a58` step 10:2)

- [journal] Session `3ebc5a58-8a31-4898-b72c-1bf30b30c450` step 10 `...:step:10:2` (`act.penetrative.behind`) failed `DRAMA-VER-001` after 3 attempts with `[Style] e5043e83-e414-4ced-9f79-239623df0ab3: wordBandMissed: the covert is 521 words, over its 180-340 ceiling` and `[Continuity] scene: mustIncludeMissing: Continue: ... not a restart of the moment`. Verification attempt 1 had only the covert Style word-band miss (594 words); attempt 2 added the wardrobe-transition Commitment miss; attempts 2-3 added the Continuity finding on the scene opening.
- [journal] Step 9's committed scene ended "...The fountain splashed on, its water catching faint light while the party's murmur swelled briefly with laughter from the living room, the sound carrying clearly into the garden and heightening the meaningful restraint of their gestures. Dean's hand remained cupped over her breast...". Step 10:2's scene opened with that fountain sentence and then continued new action ("as Dean's fingers tightened once more..." / "as Dean's hand slid from Becky's breast and she turned on the stone bench"). The encounter was continuing; the verifier treated the one-sentence bridge as a restart.
- [code] Root cause of the three attempts: `RepairLoop.RepairAsyncCandidates` enumerated every position violation without excluding `IsLengthViolation`; attempt 1 was length-only, so the loop re-rendered the watcher position and spent a pass instead of accepting the deviation (D-059/D-068). `EffectiveAction` also now returns `AcceptWithDeviation` for every length violation regardless of the Style/Tempo policy. `VerifierPromptTemplate` REWIND now treats a brief bridge that recalls the previous closing then immediately advances as a continuation, not a restart; it reports only the previous moment played out again.
- [test] `RepairLoopTests.Run_PositionWordBandMiss_IsAcceptedWithDeviationAndNeverRerendered`, `Run_PositionWordBandMiss_NeverBlocksEvenWhenStyleIsConfiguredRejectStep`, `DramaVerifierClientTests.ThePrompt_DoesNotTreatABriefClosingRecapAsARestart`; targeted `RepairLoopTests` + `DramaVerifierClientTests` **40/40**, build **0 errors**. No content/pack change.
- **Open / acceptance:** rebuild; a new session (or retry) where a position covert over its band commits as a deviation and a bridge-then-advance page does not fail as a `Continue:` restart. Session `3ebc5a58` remains evidence (step 10 failed). Backlog D-587; DECISIONS D-587; `ARCHITECTURE-V2.md` §13 and `ENCOUNTER-ENGINE-REFERENCE.md` updated.

## Contract contradiction audit - D-576/577/578/579 fixed at source (code + content + pack 2.0.11, 2026-12-26)

- [code; test] `ContractBuilder` skips `FacadeSharedSpaceProhibition` on `content:route`/`content:relocation` beats (D-576); `IsClothedTouchOfHim` requires the wife initiator (D-578); `ContractContradictionGuard` (`DRAMA-CFG-006`) rejects the route/prohibition, other-touch/palm, other-grind/wife-rhythm and old "takes the act" pairs; `ActStaging` stages the other-initiated grind with "He sets the rhythm"; `AdvanceResponse.Clauses` says "accepts the act"; `EscalatedContinuityClauseBody` says "moves" (D-462/D-518 menu; the `how: escalated` value is a legacy replacement marker).
- [content; test; pack] 12 `act.grind.*.other*` storylets are other-active (`grinding her on him` / `grinding naked against her` / `grinding against her clothed`; through-cloth body/contract "his hips pushing into hers"); `FactType/overheard` extractionHint names the owner of a spoken name; `FactType/act-closed` source description says "a different act replaced it". Pack `drama-core@2.0.11` hash `3d35552f5f60f4c07f79122631aa7573b90f2deb55d6eb40f4e7f989213bcaf7`; seed 981 `upgraded=13` `skippedOperatorEdited=2` `unchanged=966`; the 12 grind acts + `overheard` have 2.0.11 catalog rows with the corrections; the operator-edited `act-closed` 2.0.11 row is absent (1.7.0 remains).
- [test] Build 0 errors (the first whole-solution build was blocked only by the other agent's live `DreamGenClone.SessionHarness` PID 33444 locking its own output; `dotnet build DreamGenClone.Tests --no-dependencies` 0 errors). Targeted `ContractBuilderTests`, `ActStagingTests`, `ActAgencyContentTests`, `ClothedTouchEndowmentTests`, `AdvanceResponseTests`: **153/153**. Pack/content (`PackValidityTests`, `PackMappingAuditTests`, `ClothedTouchEndowmentTests`, `ActAgencyContentTests`): **44/45**, the one red pre-existing `PackMappingAuditTests.EveryFactTypeAndDimension_AStoryletNames_Exists` (`wife.realizes` names `thread-start`, unrelated); a separate `D142ActSituationTests` run **19/20**, the pre-existing red `ActSituation_IsRefusedWhenARuleIsBroken` (`actBudget:7` not refused; modified `PayloadSchemaValidator`/ActSituation schema, not the contract composer). The pre-existing `ActAgencyContentTests` one-other counterpart policy now skips `content:group` group acts (`act.group.shared-intimacy` is multi-participant).
- [trail] [CONTRACT-CONTRADICTION-AUDIT.md](CONTRACT-CONTRADICTION-AUDIT.md); DECISIONS D-576/577/578/579; backlog items fixed at source; `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` and `ENCOUNTER-ENGINE-REFERENCE.md` addenda; HOLISTIC re-stamp; session notes. No app publish/restart, no harness run. **Acceptance owed:** a new session on the republished build + pack 2.0.11 (slip-away pair leaving together; other-touch wife private without the palm claim; `act.grind.her` → `act.grind.her.other.hungry` with him moving first and no replay; finish as its own beat). Still open: D-575, D-568 watcher-hearing-facade acceptance, D-574 option A, the pre-existing PackMappingAuditTests red, operator-edited `act-closed` description.

## D-573 option A + D-574 option C review (content/code + targeted tests + pack/seed, 2026-12-25/26)

- [journal; code] Session `827f0dcc` step 29 render: the page DID show the observable reaction (hand flat on him, breath shallow, fingers spread, palm pressing) and the wife's private carried the want ("I want the cloth gone and the whole of him bare in my hand"); the verifier missed only the inward "want to see it and touch it bare" demanded by the storylet must-include, and `rungEarned=false` cleared the prospective encounter (`intimacy-attempt` only). Basis for D-573 option A.
- [journal; code] Step 35 failure detail contains the injected early appointment clause verbatim ("The appointment is still coming: Dean promised Becky - \"come to me in the back hall by the coats\"..."), so the D-574 `detail.Contains(clause)` exemption matches the live shape.
- [code; content; pack] D-573 option A: the four wife-initiated `act.touch.clothed*` scene must-includes reworded to the observable hand/breath reaction; the want stays in the D-475 private clause and `mechanics.response`. D-574 option C: `InjectedCommitmentClauses` exemption in `FactReconciler.EnsureNoContradiction`; `OpenCommitmentClauses` shared by the primary step and `RetryProseCoreAsync` (the retry passes the recomputed list, not an empty one). Pack `drama-core@2.0.10` (981, hash `a9253d0cfcd51c54dbcb2a88119c59c137e5687c87601145e1604c6b2d8d5557`); `drama-seed --check` 981; `drama-seed` upgraded=4 (the four storylets), unchanged=975, skippedOperatorEdited=2, pruned=0.
- [test] Build 0 errors. Targeted `ClothedTouchEndowmentTests`, `FactReconcilerTests`, `RungEarnedTests`, `AppointmentClauseTests`, `PackValidityTests`: **65 passed / 0 failed / 0 skipped** (VSTest testhost cannot open its parent process here, so the same xUnit methods were invoked by a local reflection runner; no test was edited to make it pass). `ClothedTouchEndowmentTests` pins the observable clause and the absence of the inward want from the gate; `AppointmentClauseTests.OpenCommitmentClauses_SurfacesTheEarlyReminderOnThePromisersOwnBeat` pins the step-35 shape; `FactReconcilerTests` pins the injected-clause exemption and the authored-clause throw.
- [test/blocker] `DramaRetryTests`/`ReplayTests` could not run: the working tree carries an unrelated uncommitted TEMP DIAGNOSTIC in `SqlitePersistence.InitializeAsync` (D-568 live-mode probe) that queries `Sessions` before the schema is created and fails every fresh-DB setup with "no such table: Sessions". Not part of these fixes; remove it before those classes can run.
- **Acceptance owed:** rebuild/restart + one new session (operator acceptance); no publish/restart performed. Open: D-573 option B (structural rung rule), D-574 options A/B (stale appointment collapse/settle), D-575 unchanged; the stale step-27 appointment is not collapsed or settled by option C. Session `827f0dcc` remains evidence (head 34).

## D-574 — injected appointment reminder no longer throws `DRAMA-EXT-001` (code + targeted test, 2026-12-25)

- [journal; code] Session `827f0dcc` step 35 (`om.asks-again`) failed `DRAMA-EXT-001`: extraction confirmed `answer=lands`, the verifier missed the injected D-161 early appointment clause for Dean's step-27 `planned` (back hall), while the page stated a new small-room appointment. The step-34 `planned` (wife->other) does not collapse the older promise (`OpenCommitments` collapses per `(declarer, aimed-at)`, D-179); the session stayed at head 34. Notes: `artifacts/analysis/827f0dcc-beat-by-beat-notes.md`.
- [code; test] `ReconciliationRequest` gains `InjectedCommitmentClauses`; `FactReconciler.EnsureNoContradiction` skips a `mustIncludeMissing` violation whose detail quotes an injected D-161 appointment clause. Authored clauses still throw. `DramaStepOrchestrator` passes the same `commitmentClauses` list used by `RungOwnedClauses` through `RunProseGateAsync`. New `FactReconcilerTests.ExtractionConfirmingABeat_WithAMissedInjectedCommitmentClause_DoesNotThrow`; targeted **`FactReconcilerTests` 27 passed / 0 failed / 0 skipped**; build **0 errors**. `ARCHITECTURE-V2.md` §14 updated. No content/pack/seed change. **Acceptance:** rebuild/restart, retry step 35 or a new session (the missed reminder should journal as a deviation and the beat commit). D-573 (step-29 rung) and D-575 (display/facade) remain open; option A (pair-level collapse of a newer appointment across directions) is a follow-up.

## D-527 Phase 8 — post-`e4c6bf44` 4-fix pass (unit + code-review verified, awaiting next live night, 2026-12-24)

- [journal; code] **Operator audit of `e4c6bf44` steps 11–20** flagged getting stuck behind the living-room sofa in repeated Facade encounters and Dean continuing to be chosen over Sam immediately after Dean's release. Four targeted code fixes implemented + verified (code + unit tests only per operator directive; no live harness run started):
  1. **Multi-man finish resolve/return & per-man refractory (`StoryletSelector.cs`):** `SceneSelectionContext.ForCore` inspects all `others` (prioritizing unresolved finishes over return-pending, gated by `!ReturnedAfter`, before `StepIndex`/ordinal `AgentId`); `ApplyFinishResolveReservation` restricts `content:finish-resolve` to `other == request.Scene.OtherAgentId`; `OpeningGate` evaluates refractory per concrete bound other man (including `other2` on group openings, deferring unconstrained pre-binding checks in multi-man casts, using concrete `(wife, targetOther)` co-location).
  2. **Release active encounter `cover` on `scene-close` (`SceneBoundary.cs`):** `ReleaseEncounterCovers` emits Engine `Private` `cover(kind: "none")` for active `cover` facts belonging to the closing encounter/participants (preserving watcher `concealed` and other encounters' same-step covers); `CoverFact` returns `null` on `kind: "none"` so `RoomInterruption` never misreads released cover.
  3. **Wife-initiated per-partner candidate emission & partner-arousal preference (`StoryletSelector.cs`, `DramaStepPlanner.cs`, `AgentDirector.cs`, `AgentPolicy.cs`):** per-partner candidate emission for wife-initiated single-`other` storylets, `PickedPartnerAgentId` pinning/verification in `PlanStep`, and bounded `[0.96, 1.00]` `PartnerArousal` weighting (preserving D-522/D-458, failing fast with `DRAMA-CFG-002` on missing multi-man partner or mixed missing arousal).
  4. **Whole-body cover for full-body/standing acts (`RoomGraph.cs`, `SceneBriefBuilder.cs`):** added `RoomGraph.FullBodyActFamily` (`["whole-body"]`) and shared `RoomGraph.FacadeFamilyForCode` so `6a` mutual oral and non-seated penetrative acts (`6b`/`7a`/`7b`/`8a`–`8e`/`8g`) require `whole-body` cover (never waist-high sofa/card-table cover) while seated lap (`8f`), manual, grinding, warm-ups, and `5a`/`5b` oral keep their existing cover rules.
- [code] **Verification:** Independent read-only `code-review` caught 7 defects (1 Critical multi-man `finishresolve.*` softlock, 3 High pre-binding `OpeningGate`/`other2`/co-location + `CoverFact` `"none"` + `ReleaseEncounterCovers` cross-encounter overlap, 3 Medium `other2`/missing-partner/`SceneBriefBuilder.OpenActFamily`); all fixed forward with regression tests.
  - Combined targeted unit filter (`StoryletSelectorTests`, `DramaStepPlannerTests`, `RoleBinderRealGuidTests`, `AgentPolicyTests`, `AgentDirectorTests`, `AgentDirectorMultiManTests`, `SceneBoundaryTests`, `RoomGraphTests`, `FacadeCoverTests`, `FacadeCoverCapacityTests`, `PartyRoomGraphContentTests`, `SceneBriefBuilderTests`, `FinishReservationTests`, `PostEncounterTests`, `ReplayRegressionTests` **2/2**, `EncounterLegalityEvaluatorTests`, `ActStagingTests`, `HeadlessSimulatorTests`, `RolePlayNoFallbackGuardTests` **0/0**): **390 passed, 0 failed, 0 skipped** (1 s).
  - Multi-man real-pack orchestrator verification on final build (`ProfileDrivenDivergenceTests.E4_OneOtherManVsTwo_PlayDifferentNights`): **1/1 passed** (`TwoProfiles_SameScenarioAndSeed_DivergeEarly` and `SecondOtherManDivergence_HisOwnBeatsDiverge` also passed on pre-review build).
  - **Live acceptance remains open** (operator requested code + unit tests only, no live run yet).

## D-527 Phase 8 - live 2-man fresh-genesis 20-beat validation & live-discovered fixes (2026-12-23/24)

- [journal; code] **5 live-discovered defects fixed forward and verified with targeted tests (keeping `RolePlayNoFallbackGuardTests` 0/0 GREEN):**
  1. `VerifierPromptTemplate.SystemPrompt` (`16570289` step 7): added explicit `"scene": null` per-position judging rule + `DramaCreateRunner` crash `StepsPlayed` reporting (**61/61**).
  2. `StateCommitter.ApplySceneLifecycle` + `DramaStepOrchestrator` + `EncounterId.IsOpenedAtStep` (`dc84ca9c` step 4): cleared prospective opening `EncounterId` when an opening act fails to earn its rung / triggers no opening fact (**160/160**).
  3. `AgentPolicy` + `EngineSettings.director.maxOpenActContinuationBeats = 1` + authored `Interest` act scaling (`8d1dc945` steps 4–11): broke infinite 8-kiss continuation lock while preserving D-518/D-522/D-458; fixed false 2-man `forbidden-touch` must-not match on `ContractBuilder.OtherManBindingProhibition` + `FactReconciler`; preserved `Budget` in `DramaStepPlanner.PreserveDecision` (**337/337**, `pack.json` `006b627b...`, `drama-seed upgraded=1`).
  4. `AcceptedAdvanceGate.HasAccepted` (`I-64`, `8d1dc945` step 3): scoped `HasAccepted` to live post-close accepted advances (`StepIndex > lastCloseStep`), stopping step-0 Genesis `lovers-before`/`crossed` backstory from firing `plan:needed` on beat 3 (**98/98**).
  5. `FrameBands` + `ActStaging.ChooseForAct` (`f17bcda1` step 8): added staging-only `"On Her Back (Oral)"` (`HostedCodes: ["5a"]`, `FinishPosition: false`) so `act.oral.her` matches its own body mechanics instead of contradicting with `"Face-Sitting"` (**71/71**).
- [journal] **Final 20-beat uninterrupted 2-man fresh-genesis live validation (`e4c6bf44-d618-44a3-9f75-2e1e9b8af928`, `/drama/session/e4c6bf44-d618-44a3-9f75-2e1e9b8af928`, stopped at operator's 20-beat mark):**
  - Cast: Wife (`wife.uninhibited`/`sexself.high-libido`), Husband (`husband.oblivious`), Dean `other:1` (`om.experienced`/`sexself.high-libido`), per-session added Sam `other:2` (`char.sam`, `om.dominant`/`sexself.balanced`, `origin.wife-friend`, `living-room`) — passed 5-part `GenesisValidationGate` cleanly.
  - Beats 1–20: `drama.prologue` → `world.join-the-party` → `display.kneel.daring` (Becky) → `act.hand-brush.other.hungry` (Sam) → `om.flirt` (Dean) → `om.read-the-room` (Sam) → `om.proposition` (Sam, `advance-answered: accept`) → `display.unaware` (Becky) → `husband.watchful` (Ken) → `om.leading-question` (Dean) → `act.grind.through-cloth.other` (`enc:11:1`, `1g`) → `act.oral.him` (`enc:11:1`, successor `encounter-frame` `materialChangeSeq: 1` `sofa`, `5b`) → `finish.him` (`enc:11:1`, `In Mouth Swallow`, `scene-close: satiety`) → `publicfacade.slip-aside` → `act.grind.her` (`enc:15:2`, `4c`) → `act.penetrative.bent-over` (`enc:15:2`, `7a`, `scene-close: interruption`) → `om.opportunity` (Sam) → `om.pursue.patient` (Sam) → `act.hand-brush.other.performative` (Dean) → `act.oral.mutual` (`enc:20:3`, `6a`).
  - Proof: `EngineSchemaVersion = 2`, `HeadStepIndex = ProjectionStepIndex = 20`, `DbQuery drama-replay --session e4c6bf44-d618-44a3-9f75-2e1e9b8af928 --to 20` matched **21/21** hash links (`f7966acc164fd90c0ef9c2b86b9a6c969203cdb4b29aec5b90d60d39d77db318`), `13` `DramaArcRecognized` events, **0** boundary violations, **0** isolation leaks. Ready for operator app publish/restart and UI acceptance.

## D-527 Phase 7 - closed (2026-12-23)

- [code] Slice 7A: per-initiator multi-man candidate binding + `PickedInitiatorAgentId` (`StoryletSelector`,
  `DramaStepPlanner`), once-only route reservation fix, deterministic seeded finish chooser (`DramaStepPlanner` +
  `HeadlessSimulator`), stale `ImagePipelineContractTests` `IntensityRung` fixture fix, and **all 5 final `Phase7`
  entries removed from `ArchitecturePhaseRatchet` → `DramaFolders_HaveNoFallbacks` 0/0 GREEN** (zero entries added to
  `rp-fallback-debt.json`). All 3 previously red `ProfileDrivenDivergenceTests` (`SecondOtherManDivergence_HisOwnBeatsDiverge`,
  `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`, `E4_OneOtherManVsTwo_PlayDifferentNights`) passed
  **3/3**; `DramaStepPlannerTests` **5/5**.
- [code] Slice 7B (**127/127**): `SceneImageTurnResolver` `"Summary"` support (`ImagePipelineContractTests` 100% green),
  `I-66` fresh-genesis app-visible live mode (`--live-fresh-genesis`), 5-part `GenesisValidationGate`, concrete
  per-`AgentId`/slot `--actor-preset` / `--add-other` / `--remove-other` / `--introduce-other` targeting, 9-profile
  non-scripted `SituationHarnessEvaluator` (`drama-situation`), and `DramaComparisonRunner` (`drama-compare`, `DQ-17=A`).
- [code] Code-review caught 6 defects (`LadderGateForInitiator` blocking Man 2 finish under `AllActiveMenMustFinish`,
  per-finisher `ActContinuity.Open` + fail-fast `HeadlessSimulator` finish request, `--scripted` safety enforcement,
  `BuildSessionCastEdits` `removeFirst` order, speech-only `DramaComparisonRunner` verdict guard, and
  `EvaluateGroupTwoMenStart` `scene-open` + `satiety`-only scoping); all 6 fixed forward (**175/175**,
  `RolePlayNoFallbackGuardTests` **0/0 GREEN**).

## D-527 Phase 6 - closed (2026-12-23)

- [code] Slice 6A (**137/137**, 0 skipped): raised `sectionBudgets.self` to `15000` in `engine.md`, made
  `group.takes-two*` (base/`.bold`/`.swept`) emit symmetric `'2a'` `intimacy-step` codes, authored the 2 missing
  `party.json` sightlines (`70 -> 72`), refreshed `pack.json` (`979` entries, `4a71cd78...`), added
  `ScenarioDramaSetupCard` `maxOtherMen` + live validator, `EncounterPolicyCoverageCard` V-015 `132/132` preview, and
  D-527 `DirectorPanel`.
- [code] Slice 6B (**67/67**, `I-67`): pure `SessionCastBuilder`, `DramaSessionCreation` `DQ-14=A`/`DQ-15=B`/`DQ-18=A`
  candidate pool & per-session `ResolvedSetupJson` isolation (catalog `ScenarioSetup` untouched), and dynamic
  per-`AgentId` preset/4-axis speech pickers in `DramaSessionOptions.razor`.
- [code] Slice 6C (**97/97**, `I-68`): `DramaCastAdmissionService`, `DramaStepCatalogBuilder` `EffectiveSetupAt` step
  scoping (`< m` vs `>= m`), `GenesisProposal` open-pair deduplication, and `DramaWorkspace.razor` mid-session
  "Introduce Other Man" drawer.
- [code] Code-review caught 6 defects (single-transaction SQLite commit via `AppendCommittedStepAndUpdateSessionAsync`,
  `AddedPinKeys` rollback on `RetryStepAsync`, full catalog pin-drift validation + `FactType/cast-admitted` pin,
  canonical single `PairDefinition` per partner + `ApplyHusbandOriginRanges` guard, final-cast persona check in
  `ApplyCastEditsAsync`, and `CloseAdmissionDrawer()` in `DramaWorkspace.LoadAsync`); all 6 fixed forward (**92/92**,
  `RolePlayNoFallbackGuardTests` 100% green at 5 ratchet entries).

## D-527 Phase 5 - closed (2026-12-23)

- [code] Slice 5A (**146/146**, 0 skipped — all 9 DQ-11 arc tests unskipped & green): `ExtractionClaimGate`
  (`DRAMA-EXT-001/002/003`), D-514 `Belief.Evidence` (`WhenWritingNull`) + `BeliefWriter`, DQ-11 restored
  `ArcRecognizer` (`DramaState.Arcs`), and 9-pass `StateCommitter` decomposition.
- [code] Slice 5B (**86/86**): `I-68` `CastAdmissionBuilder`, `DramaStepKind.CastAdmission`, `CastAdmissionDelta`
  (`WhenWritingNull`), `DramaStepPlanner.EffectiveSetupAt`, `content/drama/FactType/cast-admitted.md` + `pack.json`
  (979 entries), replay/truncation/encounter-isolation proofs.
- [code] Slice 5C (**412/412**): `EncounterRecall` (explicit `what` or `code`, fail-fast `DRAMA-CFG-003`), persisted
  `PrivateTargetSettings` (`engine.md`, `PayloadSchemaValidator`, `DramaKindDescriptors`, `ContractBuilder`,
  `DramaPromptBuilder`, `DeterministicVerifier`), all **8 `Phase5`** ratchet hits retired (**13 → 5**).
- [code] Code-review caught 5 items (`RetryProseCoreAsync` missing `finalState.Arcs`, `DramaState.Arcs` JSON property
  order, `StateCommitter` pass order, `CastAdmissionBuilder` standing speech bounds + `AddedSpeechPins`, and
  `HeadlessSimulator` `PrivateTarget` wiring); all 5 fixed forward (**115/115**, including previously red
  `ReplayRegressionTests` **2/2 GREEN untouched**!). Pre-existing `ObservabilityGateTests.ProseOriginatedInterpretiveFact_Commits_WithDeviationAndNoStateChangeFromIt`
  scripted-prose mismatch reported separately.

## D-527 Phase 4 - closed (2026-12-23)

- [journal] **Phase 4 3-beat live smoke checkpoint (`0300c897-0c4a-4a3e-9dd8-63cf38bdc202`):** harness startup
  seeded the Phase 1–4 pack (`drama-core@2.0.0`, `upgraded=2` for `EngineSettings/engine` and `FactType/cover`,
  hash `77d8934d...`) and repinned the session to the active catalog. Across 3 live post-genesis beats (`committedSteps: 4`,
  `turns: 3`, `interactions: 6`), the run recorded `crashed: false`, `boundaryViolations: 0`, `leaks: 0`,
  `deviations: 2`, `transcriptProjected: true`, and `replayMatches: true` (`29666791...` matching across all 4 steps).
- [code] Slice 4A (**291/291**): persisted `FinishSettings` refractory bounds + `PostEncounterSettings` (`engine.md`,
  `pack.json`, `PayloadSchemaValidator`, `DramaKindDescriptors`), wired `FinishRefractory.BeatsOf`, cleaned up
  `FinishMoveSelector`, implemented split `PostCrossing.ReleaseFinisher` vs `ReleaseEncounterEnd`, and implemented
  DQ-7b participating-men-only `PostEncounterState.OtherMenAway`.
- [code] Slice 4B (**577 passed**, 5 pre-existing skips, 2 pre-existing baseline content/fixture failures unrelated to
  Phase 4: `RefractoryTests.EveryHisFinishStorylet_CarriesTheRefractory_AndNoHerFinishDoes` and
  `SceneThreadTests.Finish_CanWinOnceTheLadderIsAtTheBandCeiling`): multi-man `WifeCharacterKnowledge` (3 all-crossed
  verbose definitions measure 12,485 chars vs current `sectionBudgets.self = 11000` — flagged for Phase 6 tuning),
  multi-finish `FinishMemory` + `ContractBuilder`, joiner `SpeechMode` on `encounter-joined`, deleted
  `DramaStepOrchestrator.FirstOtherAgentId`, and retired all **16 `Phase4`** + 1 `Phase7` ratchet hits (**30 → 13**).
- [code] Code-review caught 4 bugs (`SceneBoundary.Count` stale `ParticipantsEver` on reopen, optional
  `PostEncounterState.Of` settings leaving `WatcherTrailCue` unwired, `EncounterPrincipalsForBrief` ignoring
  `bindings`, and `PostCrossing` multi-man `SingleFinishEnds`/departed/joined tension+`came`/multi-finisher bindings);
  all 4 fixed forward with regression tests (**221/221**, `RolePlayNoFallbackGuardTests` 100% green at 13).

## D-527 Phase 3 - closed (2026-12-23)

- [code] Persisted UI-backed `EngineSettings` subsections added (`advanceResponse.nonActBand`, `director`, `claimModes`,
  `displayRisk`, `placement`) across `EngineSettings.cs`, `PayloadSchemaValidator.cs` (with raw-JSON `maxTierDelta`
  presence check and `exposureRisk` sub-object null guards), `content/drama/EngineSettings/engine.md` (`pack.json`
  `8dd864a96666768152dced30581a9305bd5e77ef25582010e573b7fd8f16db88`), and `DramaKindDescriptors.cs` (Slice 3A **148/148**).
- [code] Wired all 6 runtime readers (`AdvanceResponse`, `AgentPolicy`/`AgentDirector`, `ClaimModes`,
  `DisplayRisk`/`DisplayWitness`, `ExposureRisk`, `AffairPlacement`/`LocationMap`) plus `DramaPreviewSnapshot` /
  UI previews / `HeadlessRunner` / `PreconditionWindow`; added `EncounterLegalityEvaluator`; deleted dead
  `EncounterManager.Check` overloads; retired all **17 `Phase3`** entries from `ArchitecturePhaseRatchet` (**47 → 30**).
- [code] Targeted Phase 3 filter **356/356**, orchestrator/headless **78/78**, and post-review preview/headless/
  PreconditionWindow/schema filter **185/185** (0 failed, 0 skipped); `RolePlayNoFallbackGuardTests` 100% green at 30.

## D-527 Phase 2 - closed (2026-12-23)

- [code] Pure `EncounterBudgetAccountant` (DQ-2) implemented and wired through `ActiveEncounterRegistry`,
  `SceneBoundary` (stamping `budgetCost` only when `Storylet.ParticipantSpec` is present, keeping legacy facts
  byte-identical), `StateCommitter`, `DramaStepPlanner.SceneBudget`, and `DramaStepOrchestrator.LegacySceneBudget`,
  filtering strictly to Engine-provenance `intimacy-step` facts.
- [code] All 13 `Phase2` entries retired from `ArchitecturePhaseRatchet` (**60 → 47**): `ActiveEncounterRegistry`
  requires `frame.Axes` in v2 `ValidateCommittedState`; `SceneBrief` retires legacy opportunity-band `ActBudget`
  fallback; `DramaStepOrchestrator.SpeechBandsFor` requires `encounterId` + explicit opener/continuation branching;
  `BuildSceneBrief` enforces `pair.IsOpen == (openEncounter is not null)`.
- [code] Code-review caught 4 items (unweighted `SceneBudget`, Engine-only provenance, byte-identical legacy JSON,
  genuine fail-fast checks); all 4 fixed forward. Combined Phase 2 filter passed **291/291** (0 failed, 1 pre-existing
  skip in `StateCommitterTests`); `RolePlayNoFallbackGuardTests` 100% green at 47 ratchet entries.

## D-527 Phase 1 - closed (2026-12-23)

- [code] Participant-set concealment & facade cover (`Concealment.cs`, `FacadeCover.cs`, `content/drama/FactType/cover.md`
  with optional `participants`, pack `drama-core@2.0.0` hash `8a312bcba11357ff2d0a9ade2fb8b24ace05d5c8d37d5417df2a4e4a05534f00`):
  3-person cover unites all participants in one group, `kind: "none"` releases all named participants without resurrecting
  released agents, legacy `(a, b)` dyad behavior preserved.
- [code] Inner-circle CEL helpers (`no_visible_outsiders`, `encounter_participants_count`, `in_encounter`,
  `participant_finished` matching canonical finisher `a` only) and `unobservable`/`finish_unobservable` active
  co-participant handling (`CelFunctions.cs`, `CelEvaluator.cs`, `CelTypeChecker.cs`), keeping `alone`/`together`
  unchanged (D-340/D-349 guard). `PayloadSchemaValidator.ValidateEncounterPolicy` defers upper budget ceiling solely to
  persisted `EngineSettings.encounter.maxActBudget` (C1).
- [code] Code-review caught 3 items (`participant_finished` `b`-partner match, hardcoded `ActBudgetCeiling` on
  `EncounterPolicy`, stale `pack.json`); all 3 fixed forward. Combined Phase 1 + `PackValidityTests` + guard filter
  passed **406/406** (0 failed, 0 skipped).

## D-527 Phase 0C - closed (2026-12-23, operator ratchet ruling)

- [code] Standalone cleanups (`CharacterDefinition.ResolvedFemaleGenitalia`, `CharacterDescriptionBuilder`,
  `SexualTraitGuide`, `DramaScenePromptBuilder`, `ContractBuilder`, `AgentDirector`, `StoryletSelector.DeferredSinceStep`,
  `DramaStepOrchestrator`) passed **237/237** targeted tests, reducing remaining scanner hits from 105 to 94.
- [code] `FallbackScanner` added tight Drama-only Bucket 4 (10) & Bucket 5 (24) classifications;
  `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` now enforces exact equality against the 60-entry
  `ArchitecturePhaseRatchet` (`Phase2: 13`, `Phase3: 17`, `Phase4: 16`, `Phase5: 8`, `Phase7: 6`) with zero entries
  added to `rp-fallback-debt.json`. Guard/scanner filter passed **177/177**.
- [code] Combined Phase 0C filter passed **450/450** (0 failed, 0 skipped); read-only `code-review` returned LGTM.

## D-527 Phase 0C - focused live harness attempt

- [code] A fresh `DramaFolders_HaveNoFallbacks` run failed with 105 findings: 60 F1, 5 F2, 8 F4, 20 F5, 12 F6.
  `AdvanceResponse.ResolveForTarget` uses a literal non-act band; `AdvanceResponseSettings` has no non-act band
  selector. No code change or test run was made for that investigated finding.
- [journal] Live session `dcb606d3-5c50-4e16-a53e-588828313ffc` initially produced no post-genesis beats.
  OpenRouter returned HTTP 402 at render. After the provider's 120-second retry interval, the same session reached
  verification but received another HTTP 402 at extraction. The requested two-beat proof and replay remain open;
  this does not explain earlier failures or establish an engine defect. The run used `--no-build`; harness binary
  parity with the current source was not verified. A subsequent `dotnet build DreamGenClone.SessionHarness
  --no-restore --nologo` succeeded with six package vulnerability warnings.
- [inference] Restore sufficient provider in-flight budget, then resume this same session for two beats and inspect
  the resulting journal and replay. Do not change the model or its settings as a workaround.
- [journal] After the operator confirmed provider readiness, the built harness resumed the same session for two beats:
  no crash, three committed steps including genesis, projected transcript, matching replay and six journaled deviations.
  At the two-beat limit the session was not complete and neither outcome check passed. The deviations and
  participant-source completeness have not been independently reviewed; this is not final acceptance.

## D-527 Phase 0C - blank opening participant

- [code] `SceneBoundary.OpeningThirdParticipants` silently skipped blank present other-man role bindings. The
  `PairOpening_RejectsBlankBoundAdditionalParticipant` regression returned 0 passed / 2 failed before the change.
- [code] The reader now throws `DRAMA-CFG-003` naming the role. The `SceneBoundaryTests|ActiveEncounterRegistryTests|
  DramaStepOrchestratorTests|RoleBinderRealGuidTests` filter passed 110/110. `BoundaryFact` now requires its caller's
  explicit list instead of substituting an empty list; the same filter again passed 110/110. Participant-source
  completeness and live acceptance remain open.

## D-527 Phase 0C - must-not attribution

- [code] `MustNotDeviations` no longer assigns an unmatched model quote to the first must-not clause. An unattributed
  claim retains its original quote; hard-class findings still reach repair and deviation handling.
- [code] `RepairLoopTests.Run_UnmatchedMustNotClaim_IsJournaledWithoutAttributingAnUnrelatedClause` and
  `Run_HardMustNotSemanticFinding_IsRepairedAndCommittedWithoutClauseMisattribution` exercise the production consumer.
  The verifier-specific filter passed 49/49; the combined boundary/verifier filter passed 159/159.
- [code] The expanded must-not/verifier filter initially returned 124 passed / 1 failed / 1 skipped: the observability
  fixture omitted its required Living room location. No pre-slice run established its baseline. Adding the location to
  that scripted scene without changing its assertions produced 125 passed / 1 skipped; the skipped existing test is
  `ExclusivePairContractTests.LadderContract_SplitsTheDeclarationAcrossMustIncludeAndMustNot`.
- [code] `DramaFolders_HaveNoFallbacks` remains red with 105 findings (107 before this slice); no debt entries or
  scanner exemptions were added. Running-session acceptance remains open.

## I-527-C - shared planner candidate binding

- [code] `DramaStepPlanner.Direct` passed candidates to `AgentDirector.Decide` after replacing the initiator binding
  with the first matching cast role. It now passes `outcome.Report.Candidates` unchanged. The director's existing
  `MissingBoundInitiator_ThrowsConfigurationDiagnostic` test checks `DRAMA-CFG-002`.
- [code] `RoleBinderRealGuidTests.SharedPlanner_SamBoundAsOther_AttributesProposalToSam` failed before the change:
  the proposal was Dean rather than Sam. The `RoleBinderRealGuidTests|AgentDirectorMultiManTests|HeadlessSimulatorTests`
  filter passed 21/21 afterward. A production-path harness check and the profile-divergence failures remain open.
- [code] `HarnessHostFactory` starts the web host against the development DB; `Program.cs` runs startup schema,
  backfill and seeding work. The operator superseded the no-seeding restriction and requires the same initialization.
  No new harness session was created before that clarification.
- [code] The combined binder/director/headless/profile filter passed 28 and failed 3 of 31. The three profile failures
  are `SecondOtherManDivergence_HisOwnBeatsDiverge`, `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`,
  and `E4_OneOtherManVsTwo_PlayDifferentNights`; these same three failed in the pre-change profile run. Their resolution
  and production-path acceptance remain open.
- [code] `LiveHost_UsesProductionServicesAndHostedWorkers` failed before removing the three live-host exclusions.
  The combined harness test build then failed because the ongoing focused run held `DreamGenClone.SessionHarness.exe`
  (PID 3088) open. After the run exited, `HarnessHostSmokeTests|HarnessCommandLineTests|DramaCommandTests` passed
  56/56. Live session
  `ae78ef3e-ab3a-4b7a-9c70-324141b873b7` started before the host correction and therefore cannot prove hosted-service
  parity. Its report records two beats, genesis plus two committed steps, projected transcript and matching replay;
  it remained Running at the requested limit, without a crash. Completion/outcome checks did not pass at that short
  limit.
- [journal; code] Corrected-host session `0672a3a4-1723-4c03-9fbb-97bbb902c9d1` ran normal web initialization and
  logged durable startup recovery. It reached the one-beat limit without crashing, projected its transcript, recorded
  two deviations and matched replay; completion/outcome checks did not pass at this short limit. The running app
  displayed the session's transcript and head/projected step 1. The running app's binary parity is not established.
- [code] A fresh `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` run still fails with 107 findings;
  no finding was added to the debt list or exempted in this pass.

## I-60 - app-visible harness, source and fixture verification

- [code] `CreateLiveSessionAsync` creates a distinct header, pins accepted genesis, uses `RepinAsync`, and rejects a
  mismatch with the source runtime catalog before play. At this earlier verification, `HarnessHostFactory` retained
  production RP services but removed three hosted services; the later startup-parity ruling above supersedes that removal.
- [code] `dotnet test DreamGenClone.Tests --no-restore --nologo --filter
  "FullyQualifiedName~HarnessCommandLineTests|FullyQualifiedName~HarnessHostSmokeTests|FullyQualifiedName~DramaCommandTests"`
  passed **51/51**. The live-session test uses a temporary database and verifies profile preservation, source
  immutability, runtime re-pin parity, and mismatch rejection. It does not prove a live app session.
- [journal] Source `ff03136f-f533-4bc2-946f-85e7bd8a8577` has runtime v2 and genesis v1 for
  `group.invite-join`, `om.ask-to-join`, and `group.leave-early`. The current repin resolutions match the source runtime
  pins in the read-only comparison; all 815 resolved entries are active. Live session
  `2c26209c-3b16-413b-bd1f-ce542384de07` has matching genesis agents and an app header. Its published app URL
  returned HTTP 200. The operator confirmed this session has no private data and authorized OpenRouter.
- [journal] The live run stopped with `JsonReaderException` before step 2 committed: genesis and step 1 are committed,
  session head and projection are 1, and its status remains Running. The harness crash report incorrectly says Genesis
  and zero committed steps. The first extraction answer at the failure was empty after the model reached its token limit;
  the next call used a continuation before the exception. The crash report captured no stack trace or failed call record.
- [inference] Before the fix, `ExtractionOutputParser.Parse` was a likely throw site: its `TryParseValue` path lacked
  a malformed-JSON exception handler. The live failure cannot be attributed conclusively without its stack trace.
- [code; test] The two `Extract_MalformedJson*` regressions reproduced `JsonReaderException` from
  `ExtractionOutputParser.Parse` before the fix and pass after it; that proves the defect, not the live throw site.
  The extraction/parser-consumer and harness targeted filter passed 105/105, including crash progress and resume guards.
  The same live session was resumed from head 1 for at most 39 further beats; its result must be checked separately.
- [code; test] `DramaFolders_HaveNoFallbacks` still fails: 107 findings versus the prior 106. The added F4 finding
  identifies the parser's `JsonException` conversion into a diagnostic parse failure; no scanner exclusion or debt
  entry was added. Resolve the guard/design conflict without disguising a behavior fallback before closing Phase 0C.
- [journal] The resumed session has committed step 2 (`Moment`); no assertion about step 3 or encounter lifecycle yet.
- [journal] The resumed run stopped with `DRAMA-VER-001` on step 3 attempt 1; steps 0, 1 and 2 are committed and
  the head and projection are 2. The report now records three committed journal steps and the exception stack.
  The verifier and its repair both returned empty content with `finish_reason=length`; replay was not attempted
  after this crash, so the report's `replayMatches: false` is not a replay result.
- [code; inference] Both verifier and extraction function rows specify 16000 tokens and disabled thinking, but the
  model row says thinking control is unsupported, so `CompletionClient` sends no thinking toggle. OpenRouter's public
  metadata advertises optional reasoning for the model. Provider-specific control and its effectiveness remain unproven;
  no model row was changed and the required verifier was not bypassed.
- [code] `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` was rerun on the current build and failed; Phase 0C
  is not complete.
- [journal; code] On step 3 attempt 1, `DramaVerifierResult` recorded 1,817 identical `CH-004` format violations;
  `DramaRepairAttempt` carried 310,708 characters of violation data. `ChannelParser.Parse` creates one identical
  error per non-whitespace character outside tags, and `DeterministicVerifier.Verify` forwards each. I-63 is open;
  the later empty verifier response has not been causally attributed to this repair. Next: preserve rejection while
  de-duplicating this diagnostic, test parser and its consumers, then retry the existing session.
- [code; test] Four parser/render/verifier/repair regressions failed before the I-63 change. The targeted
  `ChannelParserTests|DramaRenderClientTests|DeterministicVerifierTests|RepairLoopTests|V1VerdictTests` filter then passed
  **105/105**. `ChannelParser.Parse` now emits one `CH-004` per render without accepting it or suppressing other error
  types. A retry of the same live session has been started; its result and the I-62 causal link remain unproven.
- [journal] The retry committed session `2c26209c-3b16-413b-bd1f-ce542384de07` step 3 attempt 2. Attempt 1 remains
  failed and the run is continuing; this does not establish that the earlier empty verifier verdict was caused by I-63
  or that the selected opening meets the operator's expectation.
- [journal; code] I-64: session `2c26209c-3b16-413b-bd1f-ce542384de07` step 3 attempt 1 selected
  `brief.slip-away.hungry`; `om.flirt`, `om.proposition`, `display.kneel` and `display.reach-up` show `plan:needed`.
  Genesis carries `crossed` and `lovers-before` for the same bound pair. `AcceptedAdvanceGate.Established` recognizes
  both; `StoryletSelector.ApplyPlanNeededReservation` excludes the other eligible candidates when its route applies.
  The operator says this is too early. Trace the full selection and source genesis before changing its behavior.
- [journal; code; test] The live retry committed steps 3–5 and then failed during the next selection:
  `ActRungs.CodeOf` rejected the two `group.takes-two` codes from `LadderGate`. The gate passed that scalar to
  `LadderPolicy.Deny`, which ignores it. Two new real-pack gate cases failed before the change; removing that unused
  read while preserving the terminal-finish boundary passed the `StoryletSelectorTests|LadderPolicyTests` filter
  **53/53**. The multi-participant scalar problem remains unresolved elsewhere; the same session is being retried.

## D-527 Phase 0C baseline - 2026-12-22

**Director journal display source.** The orchestrator reran
`AgentDirectorTests|AgentDirectorMultiManTests|HeadlessSimulatorTests`: **36 passed / 0 failed / 0 skipped**.
The journal retains the turn's display, including absence, and separate per-viewer response data. The no-build guard
remains red at **106 findings** (62 F1, 5 F2, 7 F4, 20 F5, 12 F6). Per-viewer live acceptance remains open.

**Selected commit preparation.** Before the two regressions the affected filter passed **57/57**; afterward the
orchestrator reran `HeadlessSimulatorTests|DramaPreviewParityTests|DramaStepOrchestratorTests`: **59/59 passed**.
No-selection preserves the original `DRAMA-SEL-001` report; success preserves selected bindings and draws. The no-build
guard remains red at **107 findings** (63 F1, 5 F2, 7 F4, 20 F5, 12 F6). Live parity remains unverified.

**Pair visibility source.** `WatcherVisibilityTests` passed **4/4** independently. The agent's
`WatcherVisibilityTests|SceneBriefBuilderTests` filter returned **37 passed / 2 failed**:
`TheGuestsVantage_IsReadInTheFacadeSightline_WhenTheyArePresent` and
`TheRoomGraph_TurnsAFacadeBeatFromSeenToGlimpsed_AndPrintsTheSightline`. No pre-change baseline was captured for
these failures; their cause remains under investigation. The no-build guard remains red at **108 findings**
(64 F1, 5 F2, 7 F4, 20 F5, 12 F6). No live acceptance is claimed.
`[code]` Both failing tests construct a `SceneFrame` directly without calling `PairAlone` and use an in-test room
graph, not the Party content graph. Their act fixture uses an `add(...)` effect that the current
`PhysicalContact.WritesIntimacyStep` does not recognize, so neither reached its authored sightline checks. The
fixture now uses the current fact effect without changing assertions. The orchestrator reran the combined filter:
**39 passed / 0 failed / 0 skipped**. No pre-change execution established when the original failures began.

**Betrayal act words.** `BetrayalGravityTests` reported **12 passed / 19 pre-existing skipped**. The orchestrator's
`BetrayalGravityTests|StateCommitterTests|ConfessionGroundingTests|DisclosureBindingTests` filter reported **57 passed /
20 pre-existing skipped / 0 failed**. Missing authored/staged words and selected floor words fail explicitly; historical
inspection remains unchanged. The no-build guard remains red at **109 findings** (65 F1, 5 F2, 7 F4, 20 F5, 12 F6).
No live acceptance is claimed.
The subsequent production `StateCommitter.Commit` regression verifies that the missing-authored-words diagnostic
propagates through commit; the updated `BetrayalGravityTests` filter passed **13**, with **19 pre-existing skips**.

**Finish-limit precedence.** The new hard-limit cases returned **31 passed / 4 failed** before the correction.
The orchestrator reran `FinishMoveSelectorTests|FinishOutcomeSpaceTests`: **35/35 passed**. Direct and alias matches,
including duplicate normalized tags, honor any hard limit; soft-only behavior is retained. The no-build guard remains
red at **110 findings** (66 F1, 5 F2, 7 F4, 20 F5, 12 F6); no live acceptance is claimed.

**Display witness label.** `FallbackScannerTests|DisplayPerceptionDecisionTests` passed **104/104**. The scanner
classifies only the persisted label of the already-resolved state-based witness decision; nearby fallback variants
remain detected. The no-build guard remains red at **111 findings** (67 F1, 5 F2, 7 F4, 20 F5, 12 F6).

**Extraction reader text.** The orchestrator ran the
`DramaExtractionClientTests|WardrobeExtractionPromptTests|ExtractionAgentArgumentTests` filter: **32/32 passed**.
`DramaExtractionClient` rejects null required position text, preserves valid empty text, and uses the resolved
garment reader text without retrying. The post-build no-fallback guard remains red at **112 findings** (68 F1,
5 F2, 7 F4, 20 F5, 12 F6). No harness or running-app acceptance occurred.

**Guard recheck.** `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` failed with **113 findings**:
69 F1, 5 F2, 7 F4, 20 F5 and 12 F6. The test used `--no-build`, so it reflects the existing compiled binaries only.
Phase 0C and running-app acceptance remain open.

**Group/profile recheck.** The `--no-build` `GroupCollectionCompleteTests|ProfileDrivenDivergenceTests` filter
returned **10 passed / 9 failed**: three group-collection tests and six profile-divergence tests. This uses the
existing compiled binaries; a pre-change baseline was not captured for the three group tests.

**Boundary/headless consumer recheck.** The orchestrator ran the
`SceneBoundaryTests|EncounterPolicyResolverTests|ActiveEncounterRegistryTests|DramaStepOrchestratorTests|`
`StoryletSelectorTests|SceneActBudgetTests|HeadlessSimulatorTests|HeadlessWhatIfPreviewTests` filter with build:
**185 passed / 0 failed / 0 skipped**. After a fixture-only adjustment, the wider supplemental filter returned
**124 passed / 4 failed**: three group-rung tests and one start-rung test. A separate orchestrator-run
`NoScriptChecksTests|HeadlessSimulatorTests|DramaPreviewTests|DramaPreviewParityTests` filter passed **33/33**.
Phase 0C is not complete.
Read-only inspection of committed baseline `479d1c52` found the start-rung test expects `Low`/`State` while
`DramaStepOrchestrator` returns null under D-462. That is source evidence, not a pre-change test run. The two
eligibility failures shared fixture inputs that produced a compromise; the fixture correction preserved assertions
and the production consent guard.

**Historical pair projection.** `LegacyPairState_HistoricalHeadExcludesFutureBoundariesAndActs` had three failing
cases before the change and passed afterward. The boundary/headless filter passed **188/188**. This verifies the
requested head in the projection, not a running session.

**Prologue contract metadata.** `[code]` `PrologueAspectProgress.ForStep` preserves the input contract metadata;
the orchestrator rejects a null builder garment list as `DRAMA-CFG-003` and accepts empty. The metadata regression
failed before the change (121 passed / 1 failed); `PrologueTests|DramaStepOrchestratorTests|ContractBuilderTests`
passed **124/124** afterward. No live session was run.

**Same-step shared boundary.** `[code]` Pair-originated opens that record additional participants now stay in the
group map in the opening step; a same-step non-policy close carries the group and closes acts against stamped step
facts. Two explicit-end/discovery regression cases failed before the change (24 passed / 2 failed) and passed afterward.
The `SceneBoundaryTests|EncounterPolicyResolverTests|ActiveEncounterRegistryTests|DramaStepOrchestratorTests` filter
passed **97/97**. Retry-path live reachability, shared finish/interrupt behavior and the scanner finding remain open.

**Watcher residue action.** `[code]` `ContractBuilder.WatcherResidueCoverClauseFor` now requires an authored
nonblank must-include action for a non-facial-feed watcher finish-resolve, reporting missing content as
`DRAMA-CFG-002`. The direct and `WatcherPovPosition` consumer regressions failed before the change. The
`DeterministicVerifierTests|ContractBuilderTests` filter passed **106/106** afterward, including authored action and
facial-feed cases. No live session was run.

**Unused candidate scan.** `[code]` `StoryletSelector.LadderGate` no longer reads every candidate to build a set
that `LadderPolicy.Deny` never consumed; the existing terminal-finish call is unchanged. An initial isolated
regression failed before the change and passed afterward; it was then replaced with a candidate-read test that
does not lock in the group-code error. The replacement passed after the change but was not run against the old
implementation. The orchestrator's selector/ladder filter passed **51/51**. The
agent's selector/ladder/profile filter returned **55 passed / 6 failed**, the same six profile failures seen before
this change. The selector still evaluates each candidate and group-code semantics remain unresolved. The separate
no-fallback guard remains red; no app-visible harness night has run.

**Room-boundary cover-list integrity.** `[code]` `RoomInterruption` checks `RoomGraph.IsComplete` before
`PairCoverZone` reads the authored zone list; the latter now rejects an impossible null list as `DRAMA-CFG-003`
instead of substituting an empty list. No graph remains unproven, not blocked; an authored empty list remains valid.
The boundary/room/group consumer filter returned **76 passed / 4 failed**: three `GroupCollectionCompleteTests`
fail in `ActRungs.CodeOf` on `2a, 2b` before the boundary path; the fourth lacked an advance-response fixture.
No pre-change group-filter baseline was captured. Supplying the existing policy fixture made the fourth pass
**1/1**. The wider filter then passed **77/77** with the three named group-rung cases excluded:
`LevelProofA_AThreePrincipalBeatRendersAllThree_AndItsContractNamesAllThree`,
`LevelProofD_TheHusbandCanBeAParticipantAnExcludedObserverOrAbsent_ByState`, and
`TheGroupSceneBoundary_OpensOneEncounterForTheGroup_NotOnePerPair`. The separate guard returned **13 passed /
1 failed**, with **115 findings** (71 F1, 5 F2, 7 F4, 20 F5, 12 F6). The unmatched cover-kind route remains a
separate issue. No harness or running-app acceptance occurred.
The combined affected verifier, repair-loop, scanner, legacy-guard, boundary, room and group-consumer filter passed
**277/277**, excluding the same three group-rung tests and the failing Drama guard.

**Encounter-recall investigation.** `[code]` `EncounterRecall.Clause` can select an `intimacy-step` fact whose
schema does not require `what`, unlike `act-in-progress`. The helper has test callers but no production caller found.
No code or tests were changed in this investigation; its guard finding remains open pending an explicit contract.

**Engine-clause diagnostic.** `[code]` The production `RepairLoop` asks for uncorroborated evidence only after a
matched engine clause is overruled. `EngineClauseCorroboration.UncorroboratedEvidence` now rejects an unmatched
request with `DRAMA-CFG-003` instead of naming the first clause. The new unmatched regression failed before the
change (**5 passed / 1 failed**); `EngineClauseCorroborationTests|RepairLoopTests|ProseContradictionRepairTests|
SessionSurvivalDeviationTests` passed **32/32** afterward. The exact `ActStaging` exposure diagnostic-label scanner
classification and legacy guard filter passed **96/96**, with altered-context and path negatives. The latest
`RolePlayNoFallbackGuardTests` run returned **13 passed / 1 failed**, with **116 findings** (72 F1, 5 F2, 7 F4,
20 F5, 12 F6). No harness or running-app acceptance has occurred.
The combined verifier, repair-loop, scanner and legacy-guard filter subsequently passed **200/200**.

**Hand-finish contract integrity.** `[code]` `ContractBuilder.Build` writes the must-include and must-not together;
`DeterministicVerifier.CheckHandFinishTargetAsk` now reports a missing must-not as `DRAMA-CFG-003` rather than
synthesizing it. The targeted
`DeterministicVerifierTests|MustNotCorroborationTests|FinishContractDirectnessTests|RolePlayNoFallbackGuardTests`
filter returned **83 passed / 1 failed**, none skipped. The failure is the existing Drama guard, now reporting
**118 findings** (74 F1, 5 F2, 7 F4, 20 F5, 12 F6). After adding separate scene and empty-position regressions,
the verifier/corroboration/finish-contract filter passed **72/72**. No harness or running-app acceptance has occurred.

**Two fixture repairs.** `[code]` The tableau test now projects Party location assets and the escalation test supplies
the existing finish policy; their two-test filter passed **2/2**, none skipped. The wider selector/escalation/facade
filter returned **54 passed / 3 failed**; the three unchanged failures require the retired
`theme.public-facade.spark` file. No assertions were weakened. The separate guard returned **13 passed / 1 failed**
with **119** findings (75 F1, 5 F2, 7 F4, 20 F5, 12 F6).

**Display-response map integrity.** `[code]` A missing pair still yields `None`; a matching null response now raises
`DRAMA-CFG-003` with the pair rather than suppressing display debt. Display-state, `AgentDirector`, advance-response
and selector tests passed **134/134**, none skipped; their baseline passed 122/122 and four new corruption cases
failed before the change. The guard has not yet been rerun. No harness or running-app acceptance has occurred.

**Reservation role validation.** `[code]` `StoryletSelector.TrySelect` rejects null/blank required-role entries and
the reservation checks only an actual initiator role. `StoryletSelectorTests` passed **47/47**, none skipped. The
wider selector/escalation/facade filter returned **46 passed / 5 failed** before the new validation tests and
**52 passed / 5 failed** afterward. The same five failures occurred both times:
`FacadeTableauTests.TheConcealedAct_IsEligibleAtTheTable_AndTheDominantsReservationSelectsIt`,
`TheAdjacentMode_NeedsNoTableau_AndIsReachableWithTheHusbandOneRoomAway`, and
`AStalledLiveTheme_JournalsWhichClausesKeptItsActsOffTheBeat` lack `theme.public-facade.spark.md`;
`FacadeTableauTests.TheTableauBeat_IsReachableAtHalfPastMidnight_InATableRoom_AndRefusedInTheKitchenBySurface`
fails the tableau-eligibility assertion; and
`EscalationIsNeverExcludedTests.AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` lacks required
`EngineSettings.finish`. These are baseline failures for this slice. The guard returned **13 passed / 1 failed**,
with **120** findings (76 F1, 5 F2, 7 F4, 20 F5, 12 F6). No harness or running-app acceptance has occurred.

**Further exception diagnostics.** `[code]` The scanner classifies the exact exception-only memory-field label in
`PayloadSchemaValidator` and finish-chooser error label in `DramaStepOrchestrator`. Changed codes, paths, behavioral
uses and adjacent fallbacks remain findings. Scanner/legacy tests passed **95/95**, none skipped. The Drama guard was
not rerun after these classifications.

**Single live selection.** `[code]` The orchestrator now converts the shared planner's original outcome to a result
using `StoryletSelector.RequireResult`; an empty outcome raises `DRAMA-SEL-001` with its original report rather than
reselecting. Selector/orchestrator/planner tests passed **92/92**, none skipped; focused selector tests cover both
failure and unchanged result identity. The guard returned **13 passed / 1 failed**, with **123** findings (79 F1,
5 F2, 7 F4, 20 F5, 12 F6). No harness or running-app acceptance has occurred.

**Dead selection path.** `[code]` The uncalled private `DramaStepOrchestrator.AgentDirectedSelection` wrapper, its
core with unreachable pre-planner implementation, and three private helpers exclusive to that block were removed.
The live planner and separately tested internal helpers remain. The orchestrator/retry/ignition/planner filter passed
**64/64**, none skipped. The guard returned **13 passed / 1 failed**, with **124** findings (80 F1, 5 F2, 7 F4,
20 F5, 12 F6). No harness or running-app acceptance has occurred.

**Prompt-budget diagnostic scanner.** `[code]` The scanner classifies `diagnosticName ?? configName` only in
`DramaPromptBuilder.Add`'s exact over-budget exception context; altered exception codes, paths and behavioral uses
remain findings. `FallbackScannerTests|RolePlayNoFallbackGuardTests.Legacy` passed **93/93**, none skipped. The Drama
guard was not rerun after this classification.

**Frame diagnostic scanner.** `[code]` Only the two exact `EncounterFrame.InvalidValue` diagnostic coalesces are
classified; altered paths, contexts and nearby behavior fallbacks remain detected. `FallbackScannerTests|
RolePlayNoFallbackGuardTests.Legacy` passed **91/91**, none skipped. After the affair-risk change, the Drama guard
reported **135** findings.

**Affair dimensions.** `[code]` Present agents now require their dimensions; newly added missing/zero/
absent-role cases pass. The `AffairPlacementTests|OccupancyTests|LocationMapTests|PrivateRouteTests` filter returned
**19 passed / 6 failed**, none skipped. The six `OccupancyTests` fixtures lack wife's `disposition.dominance`. These
are change-exposed failures, not established pre-existing reds. The operator approved fixture repairs; after explicitly
supplying that dimension, the filter returned **21 passed / 4 failed** because fixture locations lack required
`EncounterRisk`. Their pre-change status was not measured.
With approved fixture-location values the same filter passed **25/25**, none skipped. The separate
zero-versus-absent other-man risk calculation now uses explicit absence, validates risk inputs, and preserves present
zeroes; the expanded filter passed **32/32**, none skipped. The guard returned **13 passed / 1 failed** with **135**
findings (91 F1, 5 F2, 7 F4, 20 F5, 12 F6). No live session was run.

**Affair placement broader consumers.** `[code]` The targeted placement, occupancy, location-map,
private-route, selector, orchestrator and headless filter returned **108 passed / 15 failed**, none skipped. The
orchestrator cases encounter missing fixture `disposition.dominance`; these are change-exposed, not established
pre-existing reds. After explicit zero was supplied in the affected fixtures, the same filter expanded to include
`DramaRetryTests` passed **128/128**, none skipped. **Invalid acceptance:** subsequent source inspection found that
the fixture supplied a `disposition.dominance` dimension not authored in the Drama dimension catalog, and the field
is unused. The unused field/read and artificial dominance fixture values were removed; a real-shaped fixture explicitly
tests its absence. The expanded consumer/retry filter then passed **129/129**, none skipped. This is not live-session
acceptance; no live session was run.

**Exposure maximum presence.** `[code]` `PayloadSchemaValidatorTests.EngineSettings_MissingExposureStateBonusField_FailsCfg002`
proves omission fails explicitly; `EngineSettings_AuthoredExposureMaxTiers_PreservesValue` covers zero and positive
values. The `PayloadSchemaValidatorTests|ExposureRiskTests|ExposurePolicyTests|ExposureStateTests|ExposureRoutePlannerTests`
filter passed **142/142**, none skipped. No live session was run.

**Null encounter-frame identity.** `[code]` A present null identity now raises `DRAMA-CFG-003` naming the fact and
argument; historical decimal and canonical v2 string forms remain valid. The
`EncounterFrameTests|EncounterIdentityTests|ActiveEncounterRegistryTests|SceneBoundaryTests` filter passed **69/69**,
none skipped. No live session was run.

**Bounded-index scanner.** `[code]` Only the exact recent-window and paragraph-search line contexts are classified
as index arithmetic; tests retain detection for the same calls used as limits. The scanner/legacy filter passed
**89/89**. The separate guard filter returned **13 passed / 1 failed**, with **143** findings (93 F1, 5 F2, 7 F4,
26 F5, 12 F6). No live session was run.

**Exposure state bonus.** `[code]` `ExposureRisk.Of` validates `stateBonus.maxTiers` before scoring and uses valid
values unchanged. The `ExposureRiskTests|ExposurePolicyTests|ExposureStateTests|ExposureRoutePlannerTests` filter
passed **52/52**, none skipped. No live session was run.

**Memory arithmetic scanner.** `[code]` The scanner recognizes the exact omitted-marker character count and
sentence-cut index sentinel in `DramaPromptBuilder`; neighboring numeric fallbacks and clamps remain detected.
`FallbackScannerTests|RolePlayNoFallbackGuardTests.Legacy` passed **67/67**. The separate guard filter returned
**13 passed / 1 failed**, with **146** findings (93 F1, 5 F2, 7 F4, 29 F5, 12 F6). No live session was run.

**Writer memory limit.** `[code]` The validated `TimeframeProfile.historyWindow.memory.excerptOlderBeats` now flows
directly into the excerpt selection; negative input fails and zero remains valid. `dotnet test DreamGenClone.Tests
--nologo --no-restore --filter "FullyQualifiedName~DramaPromptBuilderTests"` passed **42/42**. The targeted
`RolePlayNoFallbackGuardTests` rerun returned **13 passed / 1 failed** with **148** findings (93 F1, 5 F2,
7 F4, 29 F5, 14 F6). No live session was run.

**Overture initiator role.** `[code]` `DisplayResponseState.WritesAdvanceStarted` requires a nonblank explicit role,
rejects missing input with `DRAMA-CFG-002` and matches the complete token. Regressions are
`DisplayDebtOwed_AnotherViewersOvertureIsNotAProposal` (`AgentPolicy`),
`DisplayDebt_AnotherViewersOvertureDoesNotClearContactForOther` (`AdvanceMatrix`), and
`LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane` (`StoryletSelector`); each was red with the old matcher.
The targeted consumer filter passed **131/131**, none skipped. A separate scanner/guard rerun returned
**66 passed / 1 failed** with **149** findings (93 F1, 5 F2, 7 F4, 30 F5, 14 F6). No live session was run.

```powershell
dotnet test DreamGenClone.Tests --nologo --no-restore --filter "FullyQualifiedName~DisplayResponseStateTests|FullyQualifiedName~DisplayResponseSelectionTests|FullyQualifiedName~AgentDirectorTests|FullyQualifiedName~AdvanceResponseTests|FullyQualifiedName~StoryletSelectorTests|FullyQualifiedName~AdvanceMatrixTests|FullyQualifiedName~DisplayOvertureContentTests"
```

**Orchestrator dimensions and scanner.** `[code]` `ClaimModeReadings` requires the wife binding, seeded agent and
six dimensions; situation effects require dimensions of present actors. Missing values fail `DRAMA-CFG-002`, a
configured zero remains valid and an absent optional husband remains absent. The prescribed dimension/consumer filter
passed **199/199**. The targeted `FallbackScannerTests|RolePlayNoFallbackGuardTests` filter returned **66 passed /
1 failed**: `DramaFolders_HaveNoFallbacks` reported **150** findings (94 F1, 5 F2, 7 F4, 30 F5, 14 F6). The new
scene-open counter recognition retains tests for nearby fallbacks and clamps. This is not phase or live acceptance.

```powershell
dotnet test DreamGenClone.Tests --nologo --no-restore --filter "FullyQualifiedName~DramaStepOrchestratorTests|FullyQualifiedName~ClaimModesTests|FullyQualifiedName~SituationModifierTests|FullyQualifiedName~GenesisProfileRederivationTests|FullyQualifiedName~AffectMoodTests|FullyQualifiedName~OpeningSituationTests|FullyQualifiedName~PostEncounterTests|FullyQualifiedName~RegisterClauseTests|FullyQualifiedName~PostCrossingFactsTests|FullyQualifiedName~StoryletSelectorTests"
```

**Exposure and journal follow-up.** `[code]` `StoryletSelector.ApplyExposureRequirement` now requires the blocked
gate's reason, like `ExposureRoutePlanner.Plan`. `ExposureStateTests|PrivateRouteTests` passed **29/29**. A four-class
consumer filter returned **33 passed / 9 failed**: three `OrchestratorEmergentSelectionTests` observed a null ignition
report; six `ProfileDrivenDivergenceTests` failed deserializing `EncounterId` in a committed plan. The test pack has
no theme-chain entries for the three spark tests, which expect eight; a pre-change run was not captured. The
encounter-id serialization repair is in progress. Neither failure group is considered resolved.

**Encounter-id serialization.** `[code]` `EncounterIdJsonConverter` keeps the existing object shape and validates
through `EncounterId.Parse`. The identity, memory, image context, projection, retry, night view and transcript
consumer filter passed **91/91**; the retry case uses its plan parser directly. The original profile tests are being
rerun. The Drama guard separately reports **160** findings (100 F1, 6 F2, 7 F4, 30 F5, 17 F6).

**Profile rerun.** `[code]` `ProfileDrivenDivergenceTests` returned **4 passed / 6 failed** after the identity repair.
All six now reach `ActRungs.CodeOf` through `StoryletSelector.LadderGate` and fail `DRAMA-CFG-002` for distinct codes
`2a, 2b`. `[code]` `group.takes-two*` writes one code per man as approved in handoff 07 §3, but `CodeOf` permits only
one; the selector scans all candidates and `ActStaging.FamilyOf` is another consumer. The earlier failure was masked by
the identity deserialization error; no pre-change execution established when this failure first appeared.

**Profile rerun after I-65.** `[code]` The same `ProfileDrivenDivergenceTests` filter returned **7 passed / 3 failed**:
`SecondOtherManDivergence_HisOwnBeatsDiverge`, `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`, and
`E4_OneOtherManVsTwo_PlayDifferentNights`. A focused rerun of the first failed because neither run had the second man
initiate a beat within 20 beats. Focused reruns show the mid-scene test still reaches the group-code exception,
now through `AdvanceResponse.BandOf` / `AdvanceMatrix.ActFailures`; the one-versus-two test throws
`DRAMA-CFG-003` in `SceneBoundary.ValidateRouteRequest` because `enc:6:1` already completed its route at step 11.
No pre-change baseline was captured for these exact outcomes; attribution remains open.

**Live run ordering.** `[journal]` Session `2c26209c-3b16-413b-bd1f-ce542384de07` committed through step 17.
The operator clarified that the 40-beat run belongs after implementation and before the operator run, so the active
harness process was stopped. This interrupted run is diagnostic evidence, not final acceptance. Next: finish the
remaining implementation and targeted checks before scheduling the final run.

**Environment and commitments.** `[code]` `ExposureContextReader` always calls the scenario environment selector;
`OpenCommitments` retains a nullable target key. `ExposureStateTests|ExposureRouteWiringTests|DramaStepOrchestratorTests|
OpenCommitmentsTests` passed **66/66**. The guard separately reports **157** findings (98 F1, 5 F2, 7 F4, 30 F5,
17 F6). No harness or running-app acceptance has occurred.

**Sightline endpoints.** `[code]` `RoomGraph.Describe` requires configured source/destination references instead of
substituting ids; the no-sightline/unproven-cover rule is unchanged. `RoomGraphTests`, `RoomGraphMultiVantageTests`,
`PartyRoomGraphContentTests` and the scene-prompt room-graph test passed **30/30**. The guard separately reports
**154** findings (95 F1, 5 F2, 7 F4, 30 F5, 17 F6).

**Display-family sentinel.** `[code]` `AgentDirector.Decide` checks for an actual family before consumed-set
membership. `AgentDirectorTests|DisplayResponseSelectionTests|DisplayFamiliesTests` passed **27/27**, including two
new no-family cases. The guard separately reports **153** findings (94 F1, 5 F2, 7 F4, 30 F5, 17 F6).

**Combined affected consumers.** `[code]` The identity, memory, image, projection, retry, transcript, exposure,
commitment, room-graph, display, watcher, genesis, spark-formula and scanner-test filter passed **308/308**. This filter
does not include the separately red fallback guard, the six group-rung profile failures or the three retired-theme
spark failures; it is not a full Phase 0C pass or running-app acceptance.

**Watcher control and guard classification.** `[code]` `DramaStepOrchestrator.ResolveWatcherPositions` reads each
watcher's `SessionSettings.AgentControl`; `ContractBuilder` no longer substitutes Engine. Missing or invalid control
fails `DRAMA-CFG-002`; the existing operator-hidden suppression remains. `GenesisCatalogBuilder.ApplySessionControls`
also rejects invalid controls. The watcher/fixture-consumer/scanner filter passed **155/155**. A separate combined run
returned **168 passed / 1 failed**, the existing `DramaFolders_HaveNoFallbacks` guard, which reported **162** hits
(102 F1, 6 F2, 7 F4, 30 F5, 17 F6). `FallbackScanner` now recognizes the proven boolean participant-count expression
in `EncounterAxes`; its negative tests retain behavior fallbacks. No Drama debt exemption was added. Neither a harness
session nor app acceptance has occurred.

**Route and spark input validation.** `[code]` `ExposureRoutePlanner.Plan` requires a blocked gate's reason;
`SparkFormulas.Evaluate` requires a numeric CEL result. The combined watcher, route, selector, spark, genesis and
scanner filter passed **205/205**; the separate Drama guard remains red with **161** findings (101 F1, 6 F2,
7 F4, 30 F5, 17 F6). A broader filter returned **205 passed / 3 failed**: all three
`OrchestratorEmergentSelectionTests` failed in unchanged `PrologueBuilder.Build` on missing fixture locations,
before reaching the changed behavior; no pre-change test run was captured. A separate `DisplayEaseTests` count
assertion expected 19 displays and found 20 before invoking spark formulas; its test and storylet files match HEAD.
Neither failure was changed or hidden. No harness session or app acceptance has occurred.

**Dimension slice.** `AffectMoodTests`, `D137MoodVoiceTests`, `OpeningSituationTests`, `RegisterClauseTests`,
`ContractBuilderTests`, the named mood-rendering prompt test, `DramaStepOrchestratorTests`, the inspector, video
trigger and legacy guard filter passed **140/140**. An initial broader filter returned **154 passed / 3 failed**:
three unrelated `DramaScenePromptBuilderTests` text assertions contain mojibake in expected strings. Their test and
prompt-builder files were unchanged, and the affected tests supply prebuilt mood strings rather than calling the
changed readers; a before-change run was not captured. The full Drama fallback guard remains red.

**Shared fixture consumers.** Before correcting the fixture's live-session schema, the selected 15-family filter
returned **23 passed / 34 failed**, all 34 failures at the schema-v1 live-play gate. The fixture now creates a v2
session; the explicit v1 gate test still sets v1 itself. The same filter returned **43 passed / 14 failed**: the
remaining tests reach verification/assertion failures previously masked by the gate. They are open and are not
counted as passing. A read-only review of the initial fixture/dimension slice reported no significant findings.
After aligning the scripted inputs and prompt assertions with the current contracts, the combined targeted filter
returned **221 passed / 1 failed**. The remaining `CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation`
expects summary relocation validation, contrary to `DRAMA-ENGINE-INTENT.md` ("no extraction, verifier, boundary or
relocation check"); the same test is recorded red at HEAD in `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.11.
The operator approved aligning that test with D-192: it now asserts the summary is stored without a close-relocation
deviation. `CloseRelocationTests` plus `SummaryIsNotExtractedTests` passed **17/17**.
The combined affected fixture, prompt, dimension, replay and consumer filter subsequently passed **238/238**.
The separate Drama fallback guard remains red; no harness or running-app session has been executed.
The next post-encounter, crossing, consent-selector and consumer baseline returned **137 passed / 1 pre-existing
skipped** (`StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`).
After the approved changes, the combined affected-consumer filter returned **367 passed / 1 pre-existing skipped**;
read-only review found no significant issues. The Phase 0C guard/contract/drift/inspector filter remains **100/101**:
the Drama guard reports 165 hits (104 F1, 6 F2, 7 F4, 30 F5, 18 F6).

The planned guard/contract/drift/inspector filter returned **96 passed / 5 failed**. Three
`DramaSessionInspectorDirectorPanelTests` fail during catalog validation with missing required
`EngineSettings.finish` (`DRAMA-SEED-001`), before the I-59 route path. `LegacyFolders_MatchTheDebtList` reports
an existing `SceneVideoPromptTriggers.cs` fallback; `DramaFolders_HaveNoFallbacks` reports Drama hits. These are
separate from the green I-59 filter. After the approved fixture and legacy input fixes, the same filter returned
**100 passed / 1 failed**: only `DramaFolders_HaveNoFallbacks` remains red. After the dimension slice its scan reports
167 hits (104 F1, 6 F2, 7 F4, 30 F5, 20 F6). The combined inspector, orchestrator,
scene-video trigger and legacy-guard filter passed **47/47**. No fallback debt entries were added. Phase 0C remains open.

## I-59 pre-encounter movement - 2026-12-22

**Evidence `[journal]`.** Session `ff03136f-f533-4bc2-946f-85e7bd8a8577` committed steps 1-2; step 3 selected
`brief.slip-away.hungry` but did not commit. The operator reported `DRAMA-CFG-003` for a policy route without an id.

**Correction `[code]`.** `DramaStepOrchestrator` classifies private movement as a route only for an opening or open
encounter, based on scene state, not id presence. `SceneBoundary.ValidateRouteRequest` retains its required-id and
repeated-route diagnostics.

**Targeted tests `[test]`.** `PrivateRouteFrameTests|SceneBoundaryTests|EncounterPolicyResolverTests|DramaStepOrchestratorTests`
passed **62/62**, including pre-encounter movement, open-encounter successor-frame persistence, and missing-id and
repeated-route rejection. Live-session acceptance is pending. Headless route parity is separate outstanding work.

**I-58 current catalog `[journal]`.** Read-only DbQuery on the same session found head 2/schema 2 and its three
previously affected storylets pinned to active global v2 rows with their approved agenda tags; v1 rows are retired.
This supersedes earlier statements that this session still pins v1. The query made no database changes.

## D-527 integrated pack + focused regression filter - 2026-12-22

**Pack [content].** The integrated `drama-core@2.0.0` manifest contains **978 entries**, SHA-256
`d64261cb590f5a7353303be70a7f172afb85ac5a318e8edd9e1731d7a3d939cb`; the ten authored `EncounterPolicy` entries
are included. The earlier 968-entry hash documented for Phase 6 remains a historical pre-policy snapshot.

**Fixture [code].** `DramaStepOrchestratorTests` loads the authored `EngineSettings.encounter` configuration and all
authored `EncounterPolicy` payloads into its in-memory catalog, so coverage validation exercises the configured source
and does not substitute a default policy.

**Targeted tests [test].** The focused D-527 regression filter covering encounter registry/boundary, role binding,
selection, payload schemas, editors, encounter policy resolution, pack validity, and orchestration passed **231/231**
with zero failures. No full test suite, SessionHarness, DB mutation, app publish/restart, commit, or push was performed.
Operator-session/live-night acceptance remains open.

## D-527 shared encounter lifecycle slice - 2026-12-22

**Scope.** Approved lifecycle implementation and direct regression tests only. No DB/dev-DB mutation, app
publish/restart, SessionHarness, or `rp-fallback-debt` update.

**Implementation [code].** `SceneBoundary` opens/joins/closes under one durable `EncounterId` and participant set;
partial departures append `encounter-left` and a sequential successor `encounter-frame`; finish-driven close waits for
all active other men to terminally finish; close writes `act-closed` for every open participant pair.
`ActiveEncounterRegistry` reconstructs and validates membership and frame revisions. `PostCrossing` and
`StateCommitter` separate each finisher's release from wife/husband release at encounter end.

**Targeted tests [test].** The approved filter
(`SceneBoundaryTests|ActiveEncounterRegistryTests|PostEncounterTests|FinishReservationTests|FinishMoveSelectorTests|EncounterIdentityGapTests`)
passed **64/64** on the rebuilt test project. The additional `PostCrossingFactsTests` focused run passed **30/30**.
Regressions cover join/partial leave/close, revision sequencing, first-finisher non-closure, all-participant act
closure, and immediate per-finisher versus gated encounter-end release.

**Status.** The targeted implementation proof is green. No live-night acceptance was run; broader D-527 Phase 4 work
and live-night validation remain open.

## D-527 Window 1 - 2026-12-21

- **Policy-resolution slice:** `[code]` `dotnet build DreamGenClone.Tests --no-restore --nologo -v:q` succeeded;
  `dotnet test DreamGenClone.Tests --no-build --nologo --filter
  "FullyQualifiedName~EncounterPolicyResolverTests|FullyQualifiedName~EncounterAxesDerivationTests|FullyQualifiedName~EncounterFrameTests|FullyQualifiedName~SceneBoundaryTests|FullyQualifiedName~ActiveEncounterRegistryTests"`
  passed **48/48**. Before this slice the same filter passed **38/38**.
- `[code]` Production axes: **132 reachable / 156 impossible**; V-015 checks all reachable cells. The ten real
  content rows match exact table budgets, finish policy, routing and floors. Missing policies fail CFG-002;
  highest-priority ties fail CFG-003, with tuple and IDs in diagnostics.
- `[code]` Boundary/registry proof covers shared terminal finishes, a later joined-man finish, partial departure,
  audience change, committed route, canonical membership, frame round-trip and missing persisted policy axes.
  Ordinary unchanged state retains the existing frame. No DB mutation, publish/restart, harness, debt movement
  or real-night acceptance; weighted `storylet.budgetCost` remains outside this implemented slice.

- **Phase 0B combined proof:** 142/142 passed; post-review rerun remained 142/142. `[test]`
- **Phase 0B coverage:** binding 6/6, shared cover 71/71, retry/schema 23/23 or 53/53 slices, raw `party.json` 43/43 cover capacities. `[code; test]`
- **Pre-existing baselines:** Replay Legacy Step 15 remains separately red (`5560b9ed` vs `b1577e`); `EncounterIdentityGapTests` remains red until Phase 2. Missing party sightlines remain Phase 6 content. `[code; test]`
- **Phase 0C:** drift and arousal guard focused tests passed; full no-fallback guard remains red and no hit was moved to `rp-fallback-debt.json`. `[test]`
- **Phase 1:** participant derivation 13/13; available cast/payload/cover/occupancy union 110/110; orchestration/binding/drift union 46/46. Live participant registry/transport remains open. `[code; test]`
- **Production cast-order proof:** sorted-state `Sam,Dean` input is reordered by scenario cast to `Dean,Sam` before selection; real-GUID, orchestrator, and agent-director union passed 29/29. `[code; test]`
- **Seeded-slot proof:** seeded `other2=Sam` does not reverse `other=Dean`; live cast-ordered input plus binder/orchestrator proof passed 26/26. `[code; test]`
- **Approved Phase 3 slice:** join, per-act and finish consent are separate; per-target act/join failures and viewer-specific display debt are applied before selection; `DisplayWitness` writes the husband's known-but-hidden fact. Advance-response formula/bands/deferral are required `EngineSettings.advanceResponse` values. Exposure routing is pre-pick and the post-pick resolver is absent. The prescribed filter plus `AgentDirectorTests` passed **184/184**. `[code; test]`
- **Still open:** no real-night acceptance. `EncounterManager.Check` is still used by `AgentDirector` for encounter-intent evaluation, so only its post-pick exposure role is retired. `[code; test]`
- **Phase 4 existing-schema binder compatibility:** `[code]` `EncounterBinder` projects existing role/group declarations to `None`, `Exact1`, ordered `Exact2`, and `AllCurrent`; ordered tuple traversal follows scenario cast order and Exact(>2) fails `DRAMA-CFG-002`. `AllCurrent` binds only active encounter members, with no inactive-member substitution. `EncounterBinderTests`, `RoleBinderRealGuidTests`, and couple/world selector compatibility tests passed **19/19**; unchanged-content `PackValidityTests` passed **9/9**. `[test]` The requested combined filter returned **46 passed / 5 failed**; the five red cases are the existing `StoryletSelectorTests` interest tests, failing in `AdvanceResponse.BandOf` because their synthetic ladder entries have no `intimacy-step` code. No content, DB, app, harness, or debt work.

## D-379 correction verification - 2026-12-15 (session 1e56d413 failed acceptance)

**Scope.** Source + targeted tests only; no publish/restart/reseed/harness/new session. The night itself is recorded in
`artifacts/analysis/1e56d413-beat-by-beat-notes.md`; it is a failed D-379 acceptance (head 15, step 16 failed).
Corrections: S4 open-act/new-act ActDefining and must-not promotion; `VerificationRecord.DiscardedMustNots` audit; 2a/2d
window arm + `ExposurePolicy.RequiredCap` cap 2; `ActBudgetPolicy`/`ActBudgetPolicyPacket` pinned in genesis and required
on a non-empty step pin; pack `drama-core@1.9.132`.

**Build.** `dotnet build DreamGenClone.Tests --no-restore` (from the .NET 9 SDK selection) -> **0 errors**; warnings are
the repository's existing set. No `--no-build` run against stale binaries. `[test]`

**Requested targeted union (new tests + `S4FailedActConsistencyTests`, `ExposureStateTests`,
`StartRungPreferenceTests`, `D142ActSituationTests`, `RungEarnedTests`, `StateCommitterTests`, `SceneBoundaryTests`,
`SceneActBudgetTests`, `FinishReservationTests`, `RepairLoopTests`, `DeterministicVerifierTests`,
`DramaKindDescriptorsTests`, `VerifierOutputParserTests`, `DramaGenesisServiceTests`, `PrivateRouteTests`,
`PrivateRouteFrameTests`, `PrivateRouteContentTests`, `OccupancyTests`).** **223 tests: 221 passed, 1 failed, 1 skipped.**
The failed test is the pre-existing
`DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget`; the skip is
`StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. `[test]`

**New/changed tests that pass.**
- `S4FailedActConsistencyTests` **13/13**: the original ten plus
  `NewActMustNot_OnFinish_PromotesToActDefiningBeforeMustNotCorroboration`,
  `ValidOralOpenActFinish_IsNotRejectedByTheActDefiningGuard`,
  `UncorroboratedNonActMustNot_IsPersistedOnTheAttempt`.
- `ExposureStateTests` **11/11**: the original seven plus
  `Every2aAnd2dStoryletRow_HasTheCanonicalWindowArm_AndNoBareSlippedAwayGate`,
  `PublicLivingRoom_WithVisiblePeople_MakesBareSkinAndBreastIneligible`,
  `PrivatePlace_AdmitsBareSkinAndBreast_WhileFullUndressStaysStricter`,
  `ConcealedWatcher_DoesNotBreakTheBareSkinAndBreastWindow`.
- `DramaGenesisServiceTests.AcceptedSessionPin_ContainsBudgetPoliciesAndPackets_WithOneSelectedCellPerKind`.
- `PrivateRouteTests.D284_DoesNotTreatAHealthyPrivateEncounter_AsUnfinishable` now places the pair in the frame's live
  place; the fixture previously put them in the living room under a Garden frame, which the new frame-floor/exposure
  gate correctly rejected. `[test]`

**Additional finish/must-not checks.** `FinishMoveSelectorTests`, `FinishOutcomeSpaceTests`,
`MustNotCorroborationTests`: **25/25 passed**; the existing D-220 mouth/face reachability remains.
`DramaDebugEventsTests` (the VerificationRecord serialization surface): **23/23 passed**. `[test]`

**Content checks and pre-existing reds (kept separate).**
- `EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` passes after the D-379 exposure-edit expectation was named
  in the test (the converter table is historical and not edited).
- `Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact` remains a pre-existing red
  (already recorded in the S3/S2 consumer set).
- `PackValidityTests` and `PackCelSyntaxTests` pass.
- `PackCatalogValidationTests` has two pre-existing reds: `ActBudgetPolicyPacket` `source[0].type` is `operator`, which
  the current cross-entry validator does not allow (`V-014`). Not introduced by this pass; no policy content was edited.
  `[test]`

**Status.** D-379 remains **not accepted** and no S5 closure was run. Republish + reseed and ONE fresh non-harness night
remain owed. `[operator]`

## D-379 S4 verification - 2026-12-15 (failed-act consistency)

**Scope.** The S4 handoff's targeted proofs on rebuilt binaries (`dotnet build DreamGenClone.Tests` -> 0 errors).
Source + targeted tests only; no publish/restart/seed/harness/night. Full evidence and the implementation record:
`ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.14.

| # | question | evidence | result |
|---|---|---|---|
| 1 | a ladder wrong-act mechanics omission rejects even when Commitment is AcceptWithDeviation | `S4FailedActConsistencyTests.LadderWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation` (real `act.bare-skin`, real defining + physical clause, `Commitment = AcceptWithDeviation`, maxRepairs 0) | pass - `RepairOutcome.Rejected`, `DRAMA-VER-001`, remaining class `ActDefining`, `[ActDefining]` in the message |
| 2 | a finish wrong-act omission rejects even when Commitment is AcceptWithDeviation | `S4FailedActConsistencyTests.FinishWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation` (real `finish.him`) | pass - `RepairOutcome.Rejected`, `DRAMA-VER-001`, `ActDefining` |
| 3 | rejection writes no act-in-progress / intimacy-step / finish fact | `S4FailedActConsistencyTests.Rejection_WritesNoActInProgressOrIntimacyStepOrFinishFact` (end-to-end harness, real `act.gaze`, permissive Commitment policy) | pass - step Failed, zero committed steps, replay state has no act-in-progress/intimacy-step/finish/scene-close |
| 4 | rejection does not close the previously open act or advance ladder history | `S4FailedActConsistencyTests.Rejection_DoesNotCloseThePreviouslyOpenActOrAdvanceLadderHistory` (open scene + act-in-progress 1a + intimacy-step 1a; wrong `act.bare-skin` render) | pass - previously open 1a remains open, no act-closed, no 2a intimacy-step, no committed step |
| 5 | attempts are diagnostics only and do not count as landed acts | `S4FailedActConsistencyTests.Attempts_AreDiagnosticsOnly_AndDoNotCountAsLandedActs` | pass - attempt-only state: `ActsLandedInKind` 0, `ActContinuity.Open` null, selector does not refuse a lower-band or same-code act as `ladder:down`/`ladder:repeat` |
| 6 | ordinary non-act Commitment AcceptWithDeviation behavior is unchanged | `S4FailedActConsistencyTests.OrdinaryNonActBeat_CommitmentAcceptWithDeviation_BehaviorUnchanged` (real `wife.seek-attention`, empty defining list) | pass - AcceptedWithDeviation, violation stays Commitment, policy AcceptWithDeviation |
| 7 | D-367: a real act-clause Commitment miss still rejects the rung | `S4FailedActConsistencyTests.D367_CommitmentClauseMiss_StillRejectsTheRungCorrectly` (real `act.gaze`) | pass - `RungEarned.Of` / `ActStaged` false |
| 8 | D-161: an injected open-commitment clause does not veto the rung or become ActDefining | `S4FailedActConsistencyTests.D161_InjectedOpenCommitmentClause_DoesNotVetoRung` | pass - `RungOwnedClauses` exclusion still yields the rung; the injected clause is not in the defining list; repair loop accepts with deviation |
| 9 | D-382: the promoted finish still owns the spent Brief when act-defining clauses are present | `S4FailedActConsistencyTests.D382_PromotedFinish_StillOwnsSpentBrief_WhenActDefiningClausesArePresent` | pass - finish selected, `Budget.FinishPromoted` true; the real finish defining clause is in the defining list |
| 10 | a genuine boundary/limit/consent rejection remains a rejection | `S4FailedActConsistencyTests.GenuineBoundaryLimitConsent_RemainsARejection` | pass - `DRAMA-BND-001`, Boundary violation retained, no ActDefining softening |
| 11 | affected targeted verification | `RungEarnedTests`, `D142ActRecordIntegrationTests`, `StateCommitterTests`, `SceneBoundaryTests`, `SceneActBudgetTests`, `FinishReservationTests`, `RepairLoopTests`, `DeterministicVerifierTests`, `VerifierOutputParserTests`, `DramaKindDescriptorsTests`, `D142ActSituationTests` | **166 passed / 2 failed / 1 skipped** - the two failures are pre-existing baselines: `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` (the private-text Style red already recorded) and `D142ActRecordIntegrationTests.AnActThatLands_WritesTheRecord_AndTheNextActClosesItAsEscalated` (prologue opens at 'hallway' not declared by the content setup); the skip is the existing `StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing` |
| 12 | the S3 targeted union is not regressed by the shared verifier/repair change | the S3 union classes | **90 passed / 1 pre-existing red** (`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`, unchanged) |

**Totals on rebuilt binaries:** new S4 class **10 passed / 0 failed**; affected targeted union **166 passed / 2
pre-existing reds / 1 pre-existing skip**; S3 targeted union unchanged **90 passed / 1 pre-existing red**. Build **0
errors**. No content pack change in S4 (`drama-core@1.9.131` remains the pack). No publish, restart, seed, harness, or
night. **The operator's one fresh non-harness session with an actual wrong-act render is the acceptance and is still
owed.**

## D-379 S3 verification - 2026-12-15 (start-rung preference and state-aware exposure)

**Scope.** The S3 handoff's targeted proofs on rebuilt binaries (`dotnet build DreamGenClone.Tests` -> 0 errors).
Source + targeted tests only; no publish/restart/seed/harness/night. Full evidence and the implementation record:
`ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.13.

| # | question | evidence | result |
|---|---|---|---|
| 1 | the four StartRungMode semantics rank differently and are a preference, not a gate | `StartRungPreferenceTests.StartRung_Any_State_Low_High_RankTheEligibleBandsDifferently`, `DirectorPolicy_ReadsTheFramesStartRungPreference`, `StartRungMode_DoesNotBypassStateLegality` | pass - Any neutral; State prefers the state-opened band; Low lower; High higher; all factors >= 1; the selector and director share the one helper |
| 2 | a Brief high start preserves the budget and finish permission | `StartRungPreferenceTests.Brief_HighStart_PreservesBudgetAndFinish` | pass - budget 2, finish allowed true, unspent |
| 3 | a Private low start builds gradually | `StartRungPreferenceTests.Private_LowStart_BuildsGradually` | pass - low band outranks high under Low |
| 4 | a high start still reaches the terminal finish, incl. the D-382 regression | `StartRungPreferenceTests.HighStart_StillReachesTerminalFinish_AndIncludesTheD382Regression` | pass - a spent Brief under High promotes/keeps the finish; the lateral act carries `finish:reserved-for-the-encounter` |
| 5 | a world beat never re-resolves the frame or its start rung | `S3StartRungFrameTests.WorldBeat_DoesNotReResolveFrameOrStartRung`, `OpeningBeat_ResolvesTheProspectivePacketCellsStartRung` | pass - the frozen High survives (Brief default is State); the opening beat reads the prospective cell's mode |
| 6 | act.undress is ineligible in an open public place even with a slipped-away fact | `ExposureStateTests.Undress_PublicOpenPlace_IsIneligible_EvenWithSlippedAway` | pass - the public living room fails preconditions; a high-privacy open garden fails `exposure:full-undress-not-allowed-here` (partial cap) |
| 7 | a completed private route makes undress eligible | `ExposureStateTests.Undress_WithCompletedPrivateRoute_IsEligible` | pass - Brief frame routed to the garden; the successor frame carries the route; live place is private |
| 8 | a private place without a route makes undress eligible | `ExposureStateTests.Undress_PrivatePlaceWithoutRoute_IsEligible` | pass - Private frame, no route completed, current place meets floor/cap |
| 9 | post-undress bare-skin has no removed-clothing clause | `ExposureStateTests.PostUndress_BareSkin_HasNoRemovedClothingClause` | pass - no top/shirt/pushed-up/anything-off when both are recorded removed; a worn garment's clause survives |
| 10 | undress mechanics reflect the current exposure state, not the storylet defaults | `ExposureStateTests.UndressMechanics_ReflectCurrentExposureState_NotStoryletDefaults` | pass - buttons/belt/clothes/zip/undress-her/one-garment are gone when the wardrobe records nothing on; both already removed declares no further transition; a dressed pair declares both characters' removals |
| 11 | public route/cover transitions do not produce a naked ladder | `ExposureStateTests.Public_RouteOrCoverTransitions_DoNotProduceANakedLadder` | pass - a slip fact alone admits neither undress nor the exposed act; a partial (table) cover in a none-limit public room cannot make full undress legal |
| 12 | a world beat preserves the frame while exposure follows the live place/wardrobe state | `ExposureStateTests.WorldBeats_PreserveFrame_WhileExposureFollowsLivePlaceAndWardrobeState` | pass - the frame still records the garden/budget/StartRung; exposure judges the live public living room and rejects; post-undress clothing clauses stay absent |
| 13 | the operator's required union is green apart from the documented baseline | `D142ActSituationTests`, `SceneActBudgetTests`, `EncounterFrameTests`, `PrivateRouteTests`, `PrivateRouteFrameTests`, `OccupancyTests`, `PrivateRouteContentTests`, `FinishReservationTests`, `EscalationIsNeverExcludedTests` + the three S3 classes | **90 passed / 1 failed** - the one is the documented pre-existing `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct` (`facade:no-cover, theme:reserved:public-facade`) |
| 14 | the touched content/director consumers report their reds separately | `ActCycleTests`, `ActStagingTests`, `GarmentClausesTests`, `PreconditionWindowTests`, `ActRelocationTests`, `Phase3FinalBatchTests`, `WardrobeExposureTests`, `PackValidityTests`, `AgentDirectorTests`, `AgentPolicyTests` | **77 passed / 5 pre-existing reds** - the three stale `AgentPolicyTests` expectations (hard-veto/om price), `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`, and the S2-listed `Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact`; the act/frame/mechanic classes and pack validity pass |

**Totals on rebuilt binaries:** new S3 classes **15 passed / 0 failed** (`StartRungPreferenceTests` 6,
`ExposureStateTests` 7, `S3StartRungFrameTests` 2); the S3 + operator's required union **90 passed / 1 pre-existing
red**; touched content/director consumers **77 passed / 5 pre-existing reds**. Build **0 errors**. Pack
`drama-core@1.9.131` (893 entries, hash
`66d8931c0c1be02d17ceb79ba234b9b5a3357e90c5696d53bdc28e7b5df909c9`) re-manifested by the approved tool. No publish,
restart, seed, harness, or night. **The fresh non-harness night is the acceptance and is still owed.**

## D-379 S2 verification — 2026-12-15 (the private route once)

**Scope.** The S2 handoff's targeted proofs, on rebuilt binaries (`dotnet build DreamGenClone.Tests` -> 0 errors;
no `--no-build` against stale output). Full evidence and the implementation record:
`ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.11.

| # | question | evidence | result |
|---|---|---|---|
| 1 | the reachability sequence for a public-start Private intent | `PrivateRouteTests.ReachabilityProbe_MapsTheLegalOpeningTransitions` (real pack: the Private packet's selector cell, the commitment's state-only preconditions, the derivation's floor rows, the frame at the routed room, the pack's route-producer scan) | proven — Path A; the `RouteRequired` flag is the policy record, the executable triggers are the policy branch and the stuck branch |
| 2 | the required frame reserves its named producer, and only it | `PrivateRouteTests.RequiredPrivateFrame_ReservesTheNamedProducer_Only` | pass — `world.commit.a-private-room` selected, the rest carry `route:private-reserved` |
| 3 | the route runs once; a completed frame never routes again | `PrivateRouteTests.StuckBriefEncounter_ReservesTheSlip_Once` (+ the completed-frame failure by name) | pass |
| 4 | the route never beats the finish / D-284 stays terminal | `PrivateRouteTests.TheRoute_DoesNotBeatTheFinishReservation`, `D284_DoesNotTreatAHealthyPrivateEncounter_AsUnfinishable` | pass |
| 5 | a committed route writes ONE successor frame with the S1 fields copied; a failed route writes none | `PrivateRouteFrameTests` 4/4 (the successor latest-wins, the failed route, the pre-scene route, the commit's move + successor agreement) | pass |
| 6 | concealed vs visible occupancy | `OccupancyTests` 8/8 (stay/route with a hidden husband, the visible block, all-occupied = null + `presence:scene`, kind/POV unchanged, pair cover ≠ self concealment, the hidden-husband reason) | pass |
| 7 | content: no act carries the private policy; the undress gate reads the place | `PrivateRouteContentTests` 8/8 (`Content_AllActRows_NoLongerCarryPrivateIfNeeded_ExceptExplicitRouteProducers`, the undress matrix, `ContinuationAct_NoLongerResolvesPrivateRouteOnItsOwn`) | pass |
| 8 | pre-existing reds are not this change's reds | HEAD worktree runs of the same filters (`AffairPlacementTests`/`RelocationTests`/`BeatLocationTests`/`ConcurrentArenasTests` families: 10 identical names; the act/theme families: 35 identical rows; `Phase3FinalBatchTests.TheSmallFamilyRegisters_…` and the in-flight `D142ActSituationTests.OpenAct_AfterBudgetSpent_…` fail identically) | identical at HEAD — pre-existing, separately reported |

**Totals on rebuilt binaries:** the S2 union (`PrivateRouteTests` + `PrivateRouteFrameTests` + `OccupancyTests` +
`PrivateRouteContentTests` + `ActRelocationTests` + `SceneActBudgetTests` + `SceneBoundaryTests` +
`EncounterRouteTests` + `ActBudgetPolicyTableTests` + `EncounterFrameTests`) — **90 passed / 0 failed**; the wider
consumer union (content/act/frame families) — **138 passed / 1 pre-existing red**. Pack `drama-core@1.9.130`
(893 entries, `bf02696c351af5a6ba19f02eed8b9ca94707227c27f2b35768e9f828f5362dd4`) re-manifested by the approved
tool. **A fresh non-harness night is the acceptance and is still owed.**

## D-382 - the promoted finish survives the open-act ownership pass (2026-12-15)

- Evidence: `c4d1f1fe-8970-4e84-964c-b23b4d8c119e` steps 10-18. `[journal]`
- Root cause: `StoryletSelector.ApplyLadderOwnsTheOpenAct` matched the promoted finish into `IsLadderBeat`'s zero-salience branch before its preserve branch, so `ApplyFinishReservation`/`ApplyFinishAtBudget` saw 0 and the lateral acts stayed drawable. `[code]`
- Fix: finish-first ordering in `ApplyLadderOwnsTheOpenAct`; unpromoted finishes still zero, promoted finishes stay drawable. `[code]`
- `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat` -> **1 passed / 0 failed** (isolated runner, real production projects); full D-142 class -> **19 passed / 0 failed**. `[test]`
- Production `DreamGenClone.Web` build -> **0 errors**. `[test]`
- Normal test project build blocked by concurrent S2 `SceneActBudgetTests.cs:254` `DramaStepCatalog` constructor mismatch; not introduced or modified here. `[code/test]`
- No publish/restart/seed/harness/night. Acceptance is a fresh non-harness session after republish: budget spent -> his finish -> resolve -> return -> watcher return. `[inference]`

## Current-tree verification index - 2026-12-15 (D-378/reference)

**This is the current rebuilt-binary result; it supersedes the earlier D-378 `113/0/1` figure where the two differ.**

- Build: `dotnet build DreamGenClone.Tests --nologo --verbosity:minimal` -> **0 errors**.
- D-378 core filter (`WatcherReturnTests`, `ReturnSettleTests`, `StateCommitterTests`, `WatcherPovContractTests`,
  `DramaPromptBuilderTests`) -> **91 passed / 0 failed / 1 pre-existing skip**.
- Extended watcher/finish filter (`WatcherPovTests`, `WatcherVisibilityTests`, `WatcherPovFactsTests`,
  `WatcherFollowReservationTests`, `WatcherResponseReservationTests`, `WatcherTrailTests`, `WatcherContractTests`,
  `ConcealmentContentTests`, `NonTerminalFinishTests`, `SceneBoundaryTests`, `ReturnToTheHusbandTests`,
  `FinishReservationTests`, `FinishSystemS1Tests`, `FinishMoveSelectorTests`) -> **107 passed / 0 failed**.
- The earlier `113/0/1` was produced with `--no-build` after a test fixture had changed, so it ran stale binaries.
  It is retained below only as history. The rebuilt results above are the proof for the current tree. [test]
- `WatcherContractTests` now supplies `SceneLocationLabel: "Garden"` for the three `conceal.watcher.follow*` contracts,
  whose authored clauses use `{place}`. That was a test-fixture correction, not a production change. [code/test]
- **Not proven:** a fresh app session. No publish/restart, reseed, harness, or new session was run. The running app
  may predate this source; the pack is `drama-core@1.9.128` (880 entries) but is not newly seeded. Acceptance remains:
  finish + resolve POV -> rendered `conceal.watcher.return` -> `finishresolve.return`, with both privates aware of the
  same finish/residue and the wife never learning he watched. [code/inference]
## D-372 — HER in-act climax no longer ends the encounter (2026-12-14)

**The journal.** `a83efe65` step 10 committed `act.grind.her` with `finish {a: Becky, b: Dean, act: grinding,
in-act:1}`. `DeltasJson` shows the terminal release on that step: Becky `affect.arousal 47.31 -> 32.96`, Dean
`35.73 -> 7.00`. Step 11's eligibility report has every lower rung `ladder:down`, `4c` `ladder:repeat`, the higher
acts `preconditions`, `finish.him` `intention`, and `world.movement.husband-cards` eligible; step 12 played `om.flirt`.

**The fix.** `PostCrossing.Release` now filters `FinishTerminal.IsInAct(fact)` before selecting the release pair, so
her in-act climax writes no release moves. Terminal releases remain unchanged. `StoryletSelector` adds
`EnforceOpenEncounterHasAction`: a non-social ladder act or finish must be available, or an already-reserved D-284
route / D-315 watcher transition must own the beat; otherwise selection throws `DRAMA-SEL-002` instead of admitting a
world/social beat. Watcher-family eligibility alone is explicitly not sufficient.

**Real-content proof.** `AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` builds the real act/finish
catalog and the preserved post-`4c` state (Becky 47.31, Dean 35.73). It proves `finish.him` is eligible; with the old
release, his 7.00 is below the authored intention gate and the open ladder collapses. This is the dynamic act/finish
choice, not a forced beat. `PostCrossingFactsTests.TheRelease_IgnoresHerInActClimax_SoTheOpenEncounterDoesNotCollapse`
proves the release writes nothing; `TheRelease_StillReleasesOnATerminalFinish` preserves the terminal path.
`AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly` proves a world/social beat cannot fill the gap;
D-284's route suite stays green.

**Verification.** Focused tests **10 passed / 0 failed**. Affected lifecycle union **68 passed / 1 failed / 0
skipped**; the one failure is the pre-existing `ALiveThemeReservation_NeverExcludesAnEligibleAct` theme baseline.
The missing `watch.watch.md` fixture is the separately recorded stale test for the storylet retired by D-316/P5 W12.
No publish/restart, harness, or new session. Acceptance is a republished non-harness session showing HER in-act
climax, an intact next act/finish, no world beat in the open encounter, then terminal finish -> resolve/return and
watcher release only at `scene-close`. `[code/journal/test]`

## D-369 - the untagged scene that made every position replay the prior beat (2026-12-14)

Session `4237d9ec-8d1f-4fe9-818d-17401fb03372` step 9 (`act.hand-brush`) had a valid open encounter and a complete
scene response in `DramaLlmCalls` call `96f4456c...`: "The laugh stayed in the room… Becky turned… her fingertips
trailed along his forearm…". But `RendersJson.scene` was `null`. `[journal]`

The response had no `<public>` wrapper. `ChannelParser` returned CH-004 (text outside tags) + CH-001 (no public), so
the client returned `RenderCallResult.ParseFailed`. D-259's plain-prose fallback was inside the `Rendered` branch and
could not see it; `RenderSceneAsync` returned `string.Empty`. The position calls therefore received no scene-so-far
and wrote the earlier wine-glass beat, which explains the commitment/continuity failures. `[code/journal]`

**Fix.** `RepairLoop.UntaggedSceneText` reads only `ParseFailed` errors that are exactly CH-001/CH-004 with no `<` in
the raw reply and restores that reply as the shared scene. Any other parser error keeps the existing empty-scene path.
The recovered scene is passed to positions before they render. Tests:
`RepairLoopTests.Run_UntaggedSceneProse_IsKeptAndGivenToPositions`,
`Run_SceneWithMalformedTags_StaysEmpty`,
`Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone`. `[code/test]`

**Verification.** Build succeeded; focused union passed **65 / 0 / 0** (repair loop, scene prompts, scene-act budget,
D-142 situations). **No republish or new session was run** - the fix is source-only; `4237d9ec` is evidence only and
acceptance starts a fresh non-harness session. `[test]`

## D-371 — a model format verdict cannot reject a parseable render, and a silent act gets no dialogue instruction (2026-12-14)

Session `a83efe65-622b-4614-b4b9-a626eb56e5b2` step 8 (`act.gaze`) produced:

- `[Commitment] scene: mustIncludeMissing: missed clause: Stop at: before either of them speaks` — **valid**. The prose
  spoke twice: "You've got a way of listening that makes a man want to keep talking" and "I'm not going to rush this".
- `[Format] scene: format: '"Dean said, ""You've got a way of listening...' — malformed, doubled quotation marks` —
  **invalid**. The response had exactly one `<public>` segment and the parser accepted it. `[journal]`

**Why the step died after one attempt.** `RepairLoop` invokes the model verifier only inside
`if (!CarriesFormatViolation(violations))`, i.e. after deterministic channel parsing has passed. A model `Format`
verdict at that point cannot be a channel error. It was still added to `violations`; `SceneRepairInstructions` skips
`VerificationClass.Format`; the policy marks Format `RejectStep`; the result was `DRAMA-FMT-001` before the valid
`Commitment` miss could be repaired. `[code]`

**Fix 1.** The model-format claim is now discarded before repair/policy processing, with a
`DramaProseDeviation` event recording that `ChannelParser` accepted the channels. Genuine unparseable renders still
return through the deterministic path as `DRAMA-FMT-001` (the model is not called). `VerifierPromptTemplate` defines
`format` as channel structure only and excludes dialogue punctuation/prose typos. Tests:
`RepairLoopTests.Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected`,
`Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender`,
`DramaVerifierClientTests.ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat`. `[code/test]`

**Fix 2.** The generic scene prompt required dialogue while `act.gaze` required silence. `StopClauseForbidsSpeech`
reads the composed `Stop at:` line; when it names the no-speech boundary, `INTERACTION_RULE`, `ATTRIBUTION_RULE`,
the CONTRACT format line and the STYLE attribution line all switch to a no-dialogue rule. The act's own stop remains
the authority: no content was edited. Tests:
`DramaScenePromptBuilderTests.Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules`,
`Build_RequiresSpeakerAttributionAndAContinuationOpeningClause`. `[code/test]`

**Verification.** Targeted prompt/repair/scene-budget union **99 passed / 0 failed**.
**No publish, restart, harness, or new session was run.** `a83efe65` is evidence only. `[test]`

## D-370 — the verifier denied a hidden vantage it had itself been given (2026-12-14)

Session `90ce0319-9a58-48ad-8d78-d7c0510e5678` step 7 (`conceal.watcher.trail`) failed four attempts on
`[Perception] knowledgeOutsideView`: "the utility-room water-heater access panel and the baseboard gap are not in this
position's perceivedContext". `[journal]`

**The journal says the opposite.** The position prompt (call `0a2ea1a7...`) and the verifier's own
`positions[0].perceivedContext` (call `e1e986c5...`) both contain:

> In the utility room, the water-heater access panel comes off with four turn-latches. Crouched in the wall cavity with
> the insulation pushed aside, a quarter-inch gap under the den's baseboard gives a floor-level strip of the room…

The render uses that route, and the room graph authors it on the den as `den.utility` (`position: the wall cavity`,
`facing: the gap under the den's baseboard`). The bare label `Your hidden vantage:` against `Location: den` let the
model read the utility room as a separate, unknown place. `[journal/code]`

**Fix.** `DramaPromptBuilder.LocationBody` now says **"Hidden vantage OF THIS ROOM"** and explicitly frames the route
and sightline as reachable/visible from here, entered during rather than already occupied. `VerifierPromptTemplate`
says that a supplied hidden-vantage paragraph is inside the position's view; only details absent from
`perceivedContext` are `knowledgeOutsideView`. Tests:
`DramaPromptBuilderTests.Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage`,
`DramaVerifierClientTests.ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView`. `[code/test]`

**Verification.** Prompt/verifier/parser/watcher union **124 passed / 0 failed**. No republish or new session. The
old `90ce0319` failed row is evidence; a fresh session after republish is the acceptance. `[test]`

## D-368 — one encounter frame for budget/kind, and D-367 rung ownership (2026-12-14)

Session `668beaf9-51ef-47c7-be80-202e06ba02d9` step 16 was a husband-only world beat in the living-room while the
den encounter was still open at step 15. The plan kept scene 1 but changed `actBudget 8 → 2`, `beatsRemaining 7 → 1`, and
every plan carried `budget: null`. The separate steps 8-13 wrote `intimacy-attempt` with no `scene-open`, because an
injected D-161 appointment clause vetoed `RungEarned`. `[journal]`

**Code.** `DramaStepOrchestrator.SceneBudget` resolves the open scene's `loc` and derives kind, active budget and act
count from it; the same context is passed to `BuildSceneBrief`, which attaches `SceneBrief.EncounterActBudget` and
`EncounterSituation`. `SceneBriefBuilder` uses that budget for `BudgetMax` and `BeatsRemaining` and fails if only one
encounter field is supplied. `RungOwnedClauses` excludes injected commitment clauses; `StoryletSelector.ApplyEscalationShare`
reports a budget record on every open-scene beat and only sets `Spent`/emits the spend event at the transition.
`[code]`

**Tests.**
- `SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation` — a living-room world beat keeps the
  den's `brief`/8, act count 1, `BeatsRemaining` 7, and its own `PlaceLabel` "Living room".
- `SceneBriefBuilderTests.AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace`.
- `RungEarnedTests.AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes`.
- `D142ActSituationTests.AnUnspentBudget_IsStillRecordedOnThePlan`.

**Verification.** Build 0 errors. The focused union (`DramaExtractionClientTests`,
`WardrobeContinuityPromptTests`, `WardrobeStateFoldTests`, `SceneActBudgetTests`, `SceneBriefBuilderTests`,
`RungEarnedTests`, `D142ActSituationTests`, `DirectedSelectionIgnitionTests`, `WatcherFollowReservationTests`,
`WatcherResponseReservationTests`, `FinishReservationTests`, `StateCommitterTests`, `NonTerminalFinishTests`) is
**162 passed / 0 failed / 1 pre-existing skip**. No publish/restart, harness, or new session was run.

**Acceptance owed.** Publish, then a fresh non-harness session from the beginning: slip → (watcher trail if enabled) →
real acts across world beats → terminal finish → resolve → watcher release on `scene-close` → wife return; the same
non-watcher path. The existing session `31de2d03` is a wardrobe blocker, diagnosed separately below.

## D-135 regression — the extractor removed a dress from earring prose (2026-12-14)

Session `31de2d03-b0de-4093-a5ed-080144f408e0` could not get past step 2. The prologue's extraction reported
`garment-removed {article: dress}` with evidence span **"she began to take off her earrings"**. The old path accepted it:
the prose-grounding gate only proved the quote existed, and `AdjudicationPromptTemplate` did not send the claimed
article to the adjudicator. The fold then marked the Evening Dress Removed, and all three step-2 attempts failed
`WardrobeContinuity` because the prose put the dress back on with no recorded dressing transition. `[journal]`

**Fix.** `GarmentClaimGrounding.IsGrounded` runs before prose grounding/adjudication and requires the evidence to name the
claimed canonical article or its descriptive `garment` name. `AdjudicationPromptTemplate` now includes `article` and
`garment` in the claim. This is deterministic; no fallback or model judgement decides whether an earring sentence is a
dress removal. Test: `DramaExtractionClientTests.Extract_GarmentRemovalClaim_MustNameTheRemovedArticle` — the exact
earring claim is discarded before the verdict call, a real "drew the dress over her head" removal is retained. `[code/test]`

**Verification.** Included in the 162/0/1 targeted union above. The old session is evidence only; a new session requires
the republish.

## Encounter lifecycle correction 3 — the encounter identity survives world beats (2026-12-14)

Session `020dc906-5aa8-4be5-a722-7e280fb41821` showed **5 real acts** (step 8 `1a`, step 10 `6a`, step 11 `8f`,
step 12 `8g`) and the active budget defined below, then step 13 `world.movement.stays-in-conversation` reset the plan
to `sceneNumber:0`, `beatNumber:1`, `sceneOpen:false` with **no `scene-close` fact through step 19**. The finish and
return never appeared. `[journal]`

**Root cause.** `BuildSceneBrief` derived its `PairState` inputs from the *selected storylet's* bound roles. A world
beat binds only `husband`, so the pair became `("", "<husband>")`; `PairState` rightly returned closed and the plan
erased the open encounter. `[code]`

**Fix.** `DramaStepOrchestrator.EncounterPrincipalsForBrief(state, headStepIndex)` now resolves the wife plus the
other man who owns an open pair scene (or the co-located/first other man when no scene is open), independent of the
selected beat's cast. `BuildSceneBrief` uses that pair for identity while the selected storylet still supplies its cast.
Regression: `SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget` — open scene 1, four act steps,
world beat next, assert `IsOpen`, scene 1, principals `[becky, dean]`, and `ActBeatsInScene = 4`. `[test]`

**Why `actBudget: 8` is correct, not a fallback.** `SceneBudget` calls `OpportunityActBudget` first. For this session
`[journal]`:
- place `den.opportunity = "long"`
- default environment `party.opportunity = "long"`
- pair/other dyad `opportunity = 50`, which `FrameBands.Opportunity` maps to **Long**
- `FrameBands.Narrower(Long, Long) = Long`
- `FrameBands.ActBudget(Long) = 8`

The `brief.situation.actBudget: 2` is the authored `ActSituation` row; the top-level `brief.actBudget: 8` is the active
budget and is what `FinishPending` uses (`actsLanded >= actBudget`). No fallback is active.

**Verification.** `dotnet build DreamGenClone.Tests`: **0 errors**. Scene identity + lifecycle union:
**155 passed / 1 failed / 1 pre-existing skip**. The only failure is the documented
`ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline; the skip is the pre-existing
`Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. New world-beat regression passes 1/1.

**Not changed:** no content/pack edit, no publish/restart, no harness, no new session. **Acceptance owed:** publish, then
one fresh non-harness session: slip → (watcher trail to declared vantage) → real acts across any world beat → terminal
finish → resolve → watcher release at scene-close → wife return, plus the non-watcher chain.

## Encounter lifecycle correction 2 — open-act ownership through manager re-selection (2026-12-14)

Session `6064da8e-69e9-4ee9-bace-cbdf8b8c4b1a` did not meet the shared encounter contract: step 8 opened
`act.gaze`/`1a`; step 9 committed `conceal.watcher.follow` while `act.kiss` was rejected
`watcher:follow-reserved`; `PlanJson.budget` was null; and the watcher's authored `move_to('husband','wife')` was
journalled while the committed location became `hallway`/`garden`. `[journal]`

| # | claim | code / test evidence | status |
|---|---|---|---|
| 1 | A real eligible ladder act owns the beat before watcher trail/follow/response reservations | `StoryletSelector.ApplyLadderOwnsTheOpenAct`; `WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`; D-315 no-act cases still pass | landed, targeted |
| 2 | Watcher and not-yet-promoted finish candidates stay report-eligible but cannot draw while a real act owns the beat; the manager sees only drawable (`Eligible && Salience > 0`) candidates | `StoryletSelector` zero-salience handling; `AgentDirector.Decide`; `AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen` | landed, targeted |
| 3 | Manager re-selection preserves the budget record | `DramaStepOrchestrator.WithIgnition` (`resolved.Budget ?? baseline.Budget`); `DirectedSelectionIgnitionTests.AReSelection_KeepsTheBaselinesBudgetRecord` | landed, targeted |
| 4 | An authored move is in the working map before prose integrity, so prose cannot strand the watcher away from the planned place | `StateCommitter.Absorb`; `StateCommitterTests.Commit_AnAuthoredMoveToIsInTheWorkingMap_BeforeProsePlacementIntegrity` | landed, targeted |
| 5 | One planned act spends one budget unit even with engine + prose rungs | `StateCommitter` extraction filter; distinct `StepIndex` count in `SceneBoundary.PairState` and `DramaStepOrchestrator.ActsLandedInKind`; distinct-step `SceneActBudgetTests` | landed, targeted |
| 6 | The affected build and focused suite are verified | `dotnet build DreamGenClone.Tests`: **0 errors**; lifecycle union: **84 passed / 1 failed / 1 pre-existing skip**. The failure is the documented `ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline; the skip is the pre-existing `Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. The new manager test passes 1/1. Broad pre-existing `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` and `EncounterPhaseTests` reds are reported separately, not hidden. | green except baseline |

**Not changed:** no content/pack edit, no publish/restart, no harness, no new session. **Acceptance owed:** publish,
then one fresh non-harness session: slip → (watcher trail to declared vantage) → real acts → terminal finish →
resolve → watcher release at scene-close → wife return, plus the same non-watcher chain.

## Night invariants — the six-invariant contract (2026-12-13)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The night's sequence is one testable contract with a code site, targeted test and night status per invariant | `NIGHT-INVARIANTS.md`; `D142-ACT-IN-PROGRESS-SPEC.md` header corrected; D-363 added to the backlog and holistic state | landed (docs) |
| 2 | The open encounter owns the beat through one general rule, not another per-family patch | `StoryletSelector.ApplyLadderOwnsTheOpenAct`; `EscalationIsNeverExcludedTests` (display + ordinary excluded, watcher family kept, no open act, no eligible ladder) | landed (targeted) |
| 3 | The invariant-targeted set is green | `dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~AnOpenAct_|FullyQualifiedName~NoOpenAct_|FullyQualifiedName~SceneActBudgetTests|FullyQualifiedName~D142ActSituationTests|FullyQualifiedName~FinishReservationTests|FullyQualifiedName~WatcherReturnTests|FullyQualifiedName~NonTerminalFinishTests|FullyQualifiedName~FinishSystemS1Tests"` — **52 passed / 0 failed** | green |
| 4 | Existing separate failures are not hidden by the green targeted set | `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct` still fails (`facade:no-cover` + `theme:reserved:public-facade` in its fixture); the class is **5 passed / 1 failed**. The separate real-pack `D142ActRecordIntegrationTests` fails before its assertions on the undeclared `hallway` prologue location | baseline, reported |
| 5 | No production behavior or session data changed in this pass | no RP-engine production files edited; no harness run; no publish/restart | scope |

**Acceptance still owed:** one opt-in night (`--runs 1`) exercising all six rows of `NIGHT-INVARIANTS.md`, including
`scene-close`-only watcher release. A row becomes night-proven only with a session id and beat observations.

## Encounter lifecycle correction — in-act finish / open-act bounds / budget unit / watcher order (2026-12-13)

Session `093d0854-5fc5-4d79-8230-1b003cecd83e` exposed four faults. Evidence in `[journal]`:

| # | claim | code/fix | evidence/status |
|---|---|---|---|
| 1 | HER in-act finish must not close the encounter | `SceneBoundary.PairNamesTerminalFinish` rejects `FinishTerminal.IsInAct`; `AnInActFinish_DoesNotCloseTheScene_ButATerminalFinishDoes` | landed (targeted) |
| 2 | An explicit close must not be resurrected by the rung fallback | `ActContinuity.CurrentOpenScene` + scene-bounded fallback; `AnExplicitClose_IsNotResurrectedByTheRungFallback` | landed (targeted) |
| 3 | One planned act spends one budget unit even with engine+prose rungs | `DramaStepOrchestrator.ActsLandedInKind` uses distinct `StepIndex`; `ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs` | landed (targeted) |
| 4 | The watcher cannot return until the boundary has written `scene-close`; D-378 further requires the rendered return marker | `StateCommitter` Stage 6a-prelude runs after the boundary; `TheResolveStep_WaitsForTheRenderedWatcherReturn` and `AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn` | landed (targeted) |
| 5 | The affected suite is green | `SceneBoundaryTests|D142ActSituationTests|SceneActBudgetTests|StateCommitterTests|WatcherReturnTests|NonTerminalFinishTests|FinishReservationTests` = **78 passed / 0 failed / 1 pre-existing skip** | green |
| 6 | Pre-existing unrelated failures are not hidden | `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct` still fails (`facade:no-cover` + theme reservation); `D142ActRecordIntegrationTests` still fails on the fixture's `hallway` location | baseline |

No harness run; no publish/restart. **Acceptance owed:** one opt-in night on the new build, for both the non-watcher
path and the watcher path, proving the exact order terminal finish → resolve → (watcher return) → wife return.

## D-192 / D-193 — the summary, the staging, the closing (2026-12-06)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The summary is stored as `StepProse.Summary`, displayed as its own actor line after the positions, and never appended to the narrative | `StepProseTests.Build_SceneAndSummary_RendersTheSceneThenPositionsThenTheSummaryLine`; `DramaTranscriptBuilder`; `DramaSessionInspector` "Summary" block | fixed (unit) |
| 2 | The summary is not validated or extracted | `SummaryIsNotExtractedTests` 3/3 (scene fact only; close-extraction answer not consumed; failed close; timed-out close); the close extraction, boundary and relocation checks are removed | fixed (unit) |
| 3 | A failed or timed-out summary never fails the step | `SummaryIsNotExtractedTests.AFailedSummary_DoesNotFailTheStep`, `ATimedOutSummary_DoesNotFailTheStep`; `DramaClosePolicy` 45s | fixed (unit) |
| 4 | D-192: the act id reaches `ChooseForAct`; a bare act's wardrobe cap is `garment-adjusted`; the page may undress further (the extractor records the removal); the cast clause is suppressed without a staged husband | `ActStagingTests.TheLapAct_IsStagedInALap_NotOnHerBack`; `ActStagingTests.TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder`; `WardrobeContinuityPromptTests.TheVerifier_AllowsARemovalTheStagingDidNotForbid`; `SceneFrameContentTests.Contract_AnExcludedHusband_IsNotNamedWhenTheBeatStagesOnlyThePair` | fixed (unit) |
| 5 | The measured verifier false positive (session `abb4649d` step 33) is dropped | `DramaVerifierClientTests.Verify_ConsistentWardrobeAdjustmentNote_IsDropped`; `WardrobeContinuityFilter` | fixed (unit) |
| 6 | The `pretends` closing now forbids the knowledge being stated aloud and a sex act | `ClosingStoryletConverter.MustNot`; `content/drama/Storylet/closing.arc.discovery.pretends.md`; pack `drama-core@1.9.44` (872 entries, hash `a6575c49…`), seed `upgraded=1` | fixed (content; new session owed) |
| 7 | The targeted set is green | `dotnet test --filter "StepProseTests|WardrobeContinuityPromptTests|ActStagingTests|SceneFrameContentTests|DramaPromptBuilderTests|DramaScenePromptBuilderTests|CompatibilityProjectorTests|SummaryIsNotExtractedTests|PackValidityTests|DramaVerifierClientTests|DramaThemeReportTests|DramaStepOrchestratorTests|DramaProjectionDrainTests"` — **153 pass / 0 fail** | fixed (tests) |
| 8 | The wider Drama suite is not clean | pre-existing failures remain (`FirstRun` 30-minute clock; `drive.pursuit`/gather content; prologue `hallway` location), outside the changed paths | baseline |

## D-108 part 1 — the cast is not the tableau (landed 2026-12-04)

Operator ruling: *"don't ignite unless the family's required cast is in the room"* (option A, over holding the window).

| # | claim | evidence | status |
|---|---|---|---|
| 1 | A spark whose family needs a bound role in another room is refused `no-act-available`, and the slot stays free | `ThemeCastGateTests.FacadeSpark_IsRefusedNoActAvailable_WhenTheHusbandIsInAnotherRoom` — husband in the kitchen: `Blocked == no-act-available`, `IgnitedTheme == null`, **no** `theme-ignited` effect, and the roll would have caught (`Roll < Probability`). The control at the same beat with the husband in the room ignites. The test was RED before the fix (`Blocked == null`, the theme ignited) and GREEN after. `FlingSpark_IsRefusedNoActAvailable_WhenTheOtherManIsInAnotherRoom` pins the original D-108 shape | fixed (unit) |
| 2 | The rule is per-act, not the union, so the Fling stays content-correct | `ThemeCastGateTests.FlingSpark_StillIgnites_WhenTheHusbandIsAway_BecauseItsActsBindOnlyWifeAndOther` — the husband in the kitchen, wife + other in the room, `theme-ignited {theme:'fling'}` commits. THEME-MODEL §2 #4: the husband is "present, absent, or indifferent". `FacadeSpark_StillIgnitesViaTheAdjacentMode_WhenTheHusbandIsOneRoomAwayButItsActIsPlayable` — the adjacent `slip-aside` opens at attentiveness 30, so the facade family is not refused just because he is one room away | fixed (unit) |
| 3 | The tableau leg is unchanged: the facade still ignites as `Expected` when the only unmet condition is the cover/table | `ThemeSecondaryActsTests.AThemeWhoseOnlyUnmetConditionIsTheTableau_IgnitesAndActs_AndTheJournalSaysWhy`; `ThemeLivenessTests` 5/5; `ThemeFocusActTests`, `ThemeLifeTests`, `ThemeIgnitionTests`, `SparkEmergenceTests`, `EntryActReachabilityTests`, `ThemeCastGateTests` — focused **94/94** | fixed (unit) |
| 4 | The ignition-beat act wrinkle is **not** fixed | The capability probe answers `Now`, but the act's `exists(fact('theme-ignited'))` precondition is assessed before the fact commits, so the ignition beat still cannot use its own act; the reservation is armed from ignition and honours on the next beat (D-108's "within two beats" holds). Deliberately separate: using the probe for selection must be paired with the D-130 destination gate (which today drops the ignition when the destination loses the witness) | open (named) |
| 5 | The night | not run — no live Party session on this build | untestable |
| 6 | No capability/theme test outside the pre-existing drift set moved | full `FullyQualifiedName~RolePlay.Drama` group after the change: **2 368 pass / 78 fail / 81 skip**; the 78 are the drift set below (prologue `hallway`/`guest-room`, `GEN-011` Sam id, Party-setup ids, the missing `finish.penetrative.her.md`, pack clause drift). The focused capability/theme set is 94/94; the new class is 4/4 | fixed (evidence) |

**Baseline observed in the same runs (not this change).** `ThemeIgnitionAcceptanceTests`, `ThemeDudReleaseOrchestratorTests`,
`ConcurrentArenasTests` and `OrchestratorEmergentSelectionTests` fail before any assertion with
`DRAMA-CFG-002: Prologue ... declares no such location`; `FacadeTableauTests` / `AffairFlingCompleteTests` read a Party
setup whose location ids are empty (`living-room` not found); `DisabledThemeTests` still finds `wife-reawakening`
weighted; `ThemePresenceStarvationSweepTests` fails GEN-009 on the missing open pair; `AwakeningCompleteTests` /
`StagCompleteTests` read the removed `finish.penetrative.her.md`. These are the worktree's pack 1.9.40 /
scenario / dev-DB drift and reproduce without this change (e.g. `FacadeTableauTests.TheTableauBeat_...` runs no spark at
all and still fails on the missing location privacy).


## D-135 â€” Character wardrobe as session state (implemented 2026-12-03)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The garment fact family is in the pack and schema-valid | `content/drama/FactType/garment-{worn,adjusted,removed,changed}.md` (852 entries, pack 1.9.27); `PayloadSchemaValidatorTests` + pack-hash test pass for these entries | fixed (unit) |
| 2 | The worn state folds correctly (order, removal, changeover, no invention) | `WardrobeStateFoldTests` 12/12 | fixed (unit) |
| 3 | The outfit chooser ranks hint â†’ lean â†’ link order, tracks base layers, and never invents an outfit | `WardrobeStateFoldTests` (`StartResolver_*`, `NeedsReDress_*`) | fixed (unit) |
| 4 | Genesis records the resolved outfit as step-0 facts | `WardrobeStateFoldTests.Genesis_StepZeroFacts_RecordTheResolvedOutfit_AsWornFacts`; `DramaGenesisService` passes the same lean list to state + facts | fixed (unit) |
| 5 | A prose garment not recorded is rejectable | `VerificationClass.WardrobeContinuity` + `namedNotWorn`/`wardrobeStateRegression` are model kinds mapped from `OutcomeClass.Wardrobe`; seeded policy `RejectStep` (`WardrobeStateFoldTests`; `VerificationClass` mapping test) | fixed (night - see the wardrobe acceptance note below) |
| 6 | The studio reads the session's tracked state | `ISceneImageWardrobeContext` router + `DramaSceneImageWardrobeContext` (journal replay fold) + beat-analysis `tracked wardrobe:` line | wired, unproven on a night |
| 7 | The location-arrival trigger (A3) fires | hints now authored on the Asset Manager `SceneAssets` row (`DramaGarmentHints`) and projected by `DramaLocationsProjector.ParseGarmentHints`; dev DB backfilled (`hot-tub`, `beach`, `beach-change-rooms` â†’ `Swimwear`) via `drama-garment-hints` | wired, unproven on a night |
| 8 | No new failure beyond the pre-existing baseline | HEAD `e39ec408` = 93 failures; the one failure outside that baseline (`DoseResponse_MidScene`) reproduces in a clean worktree with only the pre-existing dirty content copied in | fixed (evidence) |

**Closing pass (2026-12-03) â€” plan Â§11.5:**

| # | claim | evidence | status |
|---|---|---|---|
| 9 | A place's garment hints reach `LocationDefinition.GarmentHints`, and a malformed hint fails by name | `DramaLocationsProjectorTests` (hints projected; malformed hint refused); column `DramaGarmentHints` at index 66 of `AssetSelectColumns`; `B168LocationNodePersistenceTests` round-trip passes | fixed (unit) |
| 10 | The hints are authored where a Drama place is authored (Asset Manager), not invented in content | `SceneAsset.DramaGarmentHints` + Location Studio field; dev DB backfilled by `dotnet run --project DreamGenClone.DbQuery -- drama-garment-hints` for `hot-tub`, `beach`, `beach-change-rooms` â†’ `Swimwear` | fixed (data) |
| 11 | The studio binds the garment worn at the beat's step, not the profile's static wardrobe | `WardrobeProductionBindingTests` (assembler prefers `WardrobeAssetIdByProfileKey`; explicit null = nothing bindable); `SceneBeatProductionSnapshotBuilder.BuildAsync` grounds on the beat's `n0` evidence interaction through `ISceneImageWardrobeContext` | fixed (unit), unproven on a night |
| 12 | Beat analysis cannot describe a garment the session recorded as removed | `SceneMomentEnrichmentParserTests` (`Parse_RejectsAGarmentTheSessionRecordsAsRemoved`, two negated forms accepted, no-wardrobe path unchanged); 27/27 in the file | fixed (unit) |
| 13 | The closing pass adds no failure beyond the baseline | full suite 7 931: **7 735 pass / 94 fail / 102 skipped**; failing test names set-diffed identical to the pre-pass run, and +8 passing tests. The 94 = the 93-failure HEAD `e39ec408` baseline + the proven-pre-existing `DoseResponse_MidScene` | fixed (evidence) |
| 14 | The architecture guards are no worse than HEAD, and the new wardrobe code adds no fallback | `DramaIsolationTests`: the router was moved to `Drama/Images/SceneImageWardrobeContext.cs` (narrative-sibling shape); the two offenders still reported (`DbQuery/DramaSeed.cs`, `LocationStudio.razor` line 5) exist at HEAD (`git show HEAD:` proof). `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks`: no wardrobe file remains in the offender list (the four `??` sites were rewritten â€” explicit `detail` argument, `is string` branch, `HasValue` mask checks) | fixed (evidence) |
| 15 | The acceptance night | not run â€” requires live sessions (`d135-night`) | untestable |

### D-164 â€” seeder prune deleted an entry's active version (fixed 2026-12-03)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The outage was caused by the 1.9.27 apply, not by a pin mismatch | log 2026-12-03 08:43:15 `Drama content seed pruned a removed pack entry: VerifierPolicy:verifier.default`; the session's `PinnedCatalogJson` has **no** `VerifierPolicy` key; `SELECT COUNT(*) â€¦ WHERE Kind='VerifierPolicy'` = 0 | fixed (evidence) |
| 2 | A retired-but-unreadable version no longer removes the active entry | regression test `DramaContentSeederTests.AnUnreadableRetiredVersion_DoesNotTakeTheActiveEntryDown` (seed â†’ upgrade to v2 â†’ make v1 unreadable â†’ re-seed â†’ v2 still Active) | fixed (unit) |
| 3 | An unreadable ACTIVE row is still pruned (D-077 preserved) | `DramaContentSeederTests.ARowWhosePayloadNoLongerValidates_IsPrunedOnTheNextSeed` still passes; seeder file 6/6 | fixed (unit) |
| 4 | No other test moved | full suite after the fix: **7 932 total â†’ 7 736 pass / 94 fail / 102 skipped**; the previous run was 7 931 with 7 735 pass / 94 fail, i.e. exactly **+1 test and +1 pass** (this regression test) and an unchanged failure count â€” no test flipped to failing | fixed (evidence) |

### D-165 â€” wardrobe catalogue never pinned on the UI create path (fixed 2026-12-03)

Audit of session `b94d09b1-1c52-4ecd-a77f-6d23ccbdab46` (The Party, 19 steps).

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The read path works (state reaches the prompts and the prose obeys it) | render requests at steps 9â€“18 carry `You are wearing (state of dressâ€¦)` and `## WHAT EVERYONE IS WEARING`; the block is presence-scoped (Dean absent at 9â€“10 and 18, and `left` facts put him elsewhere); prose s9 `her jeans buttoned`, s15 `the denim pulled tight`, s17 `gravel warm through her jeans` | works (night) |
| 2 | The write path never started: no catalogue, no genesis outfit | `ResolvedSetupJson.cast[*]` has no `wardrobe` property; **0** `garment-*` facts at step 0; step-1 extraction request carries `"wardrobe": null`; only 4 garment facts in 19 steps (s6â€“s8) | fixed (unit) |
| 3 | Root cause: the resolver had one caller, the SessionHarness | `DramaWardrobeResolver.ResolveCatalogueAsync` referenced only at `DramaCreateRunner.cs:975`; `DramaSessionOptions.razor` went voyeur â†’ location projection â†’ serialize | fixed (unit) |
| 4 | The UI create path now pins the catalogue | `DramaSessionOptions.razor` injects `ICharacterWardrobeReadinessResolver` and calls the resolver before the projection; guard `WardrobeUiContractTests.DramaSessionCreation_PinsTheWardrobeCatalogue` | fixed (unit) |
| 5 | The wearer, not the actor, is recorded | extraction rule now names the wearer explicitly; s6 of the audited session recorded `garment-adjusted` on Becky for `her hands found the front of his shirt` | fixed (prompt) |
| 6 | Not an id-namespace problem | scenario character `4a3e7417â€¦` (Becky) has `TemplateId = de351eb3â€¦`, which owns the 11 `CharacterWardrobeLinks` rows â€” the existing resolver resolves correctly when called | fixed (evidence) |
| 7 | A new session is required, and the night is the proof | the wardrobe is snapshotted into `ResolvedSetupJson` at creation; re-pinning moves catalog versions only | untestable (needs a new session) |
| 8 | No other test moved | full suite after the fix: **7 933 total â†’ 7 737 pass / 94 fail / 102 skipped** (previous run 7 932 / 7 736 pass / 94 fail) â€” exactly +1 test and +1 pass (the new UI contract guard), unchanged failure count | fixed (evidence) |

### D-166 â€” the wardrobe lean never matched; no starting occasion (fixed 2026-12-03)

Audit of session `ada39f9f-5d07-4af7-b0ff-b394a43960dc`; operator expected the Evening Dress for a dinner-party opening.

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The wrong garment was arithmetic, not taste | `guest-room` authors no garment hints; every seeded lean rule missed (`rule.StatName="Exhibitionism"` vs the seed's `disposition.exhibitionism`); the 11 garments tied and Blue Sundress won on **link order** (item 0) | fixed (unit) |
| 2 | The lean now matches the Drama state | `WardrobeLeanStatMapTests` (alias exposure, the seeded `Exhibitionism â‰¥ 50` rule matching through the map, `Desire` deliberately not invented); `GenesisStateBuilder` builds the lean state through the map | fixed (unit) |
| 3 | Articles are matched as words | `WardrobeStateFoldTests.ArticleFromText_MatchesWholeWordsOnly` â€” the Red Lingerie prose that filed a bodysuit under "hat" now yields no article; `swimsuit`/`t-shirt`/`skirt` still resolve | fixed (unit) |
| 4 | The opening occasion outranks the room, at the start only | `StartResolver_UsesTheStartingOccasion_NotTheRoomTheyDressIn`; `StartResolver_TheOccasionOutranksThePlaceHints_ForTheStartOnly` (arrival re-dress still reads the place) | fixed (unit) |
| 5 | Underwear follows the lean (operator ruling) | `StartResolver_SkipsABaseLayerTheLeanRulesOut` (Modest set skipped, Revealing set worn); `StartResolver_WearsUntaggedBaseLayersOnlyWhenNoLeanIsActive` | fixed (unit) |
| 6 | The occasion is authorable | `ScenarioSetup.StartingGarmentHints` (`startingGarmentHints`) + guided editor section "Opening wardrobe" in `DramaKindDescriptors` | fixed (unit) |
| 7 | The Evening Dress actually opening a new session | needs the operator's data: The Party â†’ Starting occasion = Formal, and Yellow Sundress loses `Formal` (it ties at tier 0 and wins on link order) | untestable (needs data + a session) |
| 8 | No other test moved | full suite: **7 944 total â†’ 7 748 pass / 94 fail / 102 skipped** (previous 7 933 / 7 737 / 94) â€” **+11 tests, +11 passes**, same 94 failures and the same 80 distinct failing names | fixed (evidence) |


Running record of post-implementation verification passes. One section per session. Every line names the
evidence (JSON field, prose quote, or night-report number). Status vocabulary:

- **fixed** â€” the original failure is gone, at the level where it was observed
- **partial** â€” some of the mechanism changed, the observable failure remains
- **not fixed** â€” unchanged
- **untestable** â€” the session did not exercise it
- **regressed** â€” worse than before

---

## Pass 4 â€” session `a0be8977-df7d-4a8c-a98a-929337854a2f` (2026-11-26, post-D-063/D-064)

**Genesis â€” D-064 part 1 verified in a real session:**

| | presets | arousal | tension | thrill | libido | boundary | conscience |
|---|---|---|---|---|---|---|---|
| Becky | uninhibited + high-libido | **64.8** | 39.2 | 41.7 | 81.2 | 13.2 | 81.1 |
| Dean | dominant + high-libido | 64.9 | 40.7 | 14.9 | 87.5 | 37.3 | 20.0 |
| Ken | oblivious + low-libido | **12.0** | 40.5 | 7.6 | 28.8 | 68.2 | 44.2 |

Marriage: love 92.5 / 82.0 Â· trust 62.3 Â· resentment 13.7 / 7.0 Â· commitment 78.3 / 82.7. The warmest marriage
audited so far â€” and the affect is derived, ordered and plausible.

### Prologue â€” good prose, seven attempts, committed failing

`attempts=7, pass=false`, `Status = Committed`, 4,857 chars (~880 words).

| item | status | evidence |
|---|---|---|
| **A2 / D-015** | fixed | no `encounter`, no `Possible here`, no `Undress limit` |
| **A5 / D-025** | fixed | no belief/company line at all |
| **A4 / D-040** | **still broken** | seven attempts, all failed, committed anyway |
| **D-059** length policy | **not implemented** | band still printed as `1050-3354; 1050 is a floor (target 1500-2580, tolerance 30%)`; length still retried |
| **D-068** two word targets | **new, and the cause** | contract `wordTarget = {min: 750, max: 1250}` while the printed/enforced band is 1050â€“3354; every attempt wrote 759â€“802 words, i.e. inside its own contract |
| **B11** positional clause | still present, still unenforced | *"IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned"*; the prose opens with *"Becky shifted her overnight bagâ€¦"* and passed |
| **B7 / D-022** | **working** | `prologue-aspect:relationship` and `:wants` carry detail; both wants are spoken: hers *"one evening where he's the one who comes looking"*, his *"I'll be in the corner by the snacks by nine"* |
| **Part 5** words not numbers | **working** | *"under her coat she was already warm, the drive and the anticipation of it settling low in her"* â€” arousal 64.8 shown, not stated |
| extraction | minor | `relationship` and `wants` share the same detail string (one quote reused for two aspects) |

**The prose itself is the best prologue yet for *this* marriage** â€” warm, teasing, and specific:

> *"You know I'm going to be the one working the room while you find a wall, and I'll be hungrier for the night
> than you'll ever be for the snacks."*
> *"I'll be in the corner by the snacks by nine and you'll have to come pry me out."*
> *"You could be more interesting than the coffee. It's not a high bar. The coffee here is terrible."*

She put her tongue ring in; he puts his hand over hers. The gap is stated as a joke, both wants are audible, and
the warmth of a high-love marriage is on the page.

**Assessment:** content and state are now doing what they should. The failure is purely mechanical â€” two word
counts that disagree and a repair loop that retries length seven times instead of accepting a good short scene.

---
### Beat 2 â€” `world.join-the-party` (living room, 17â€“28)

`attempts=1, pass=true`, 5,705 chars, bound **Becky, Ken and Dean**. Facts: `arrived` Ã—4, `gathered`, `moved`,
`theme-ignited` (**fling**, dominant), `seen` Ã—30.

- **Continuity is clean**: *"Grahamâ€¦ 'I was starting to think you'd driven past the house and kept going.' / 'We
  stopped for the bags'"* â€” picks up the prologue; the party's interior matches the prologue's description.
- The three principals are on stage and the room has a life of its own (Priya, Dana, Graham banter).
- **Observation:** no `intention` facts at all in this session, where the previous build's join beat produced two
  ("give her the one dance"; "go to the garden and see whether Dean follows us out"). Either those came from prose
  claims the extractor no longer catches, or the content no longer states them. Worth a check, not yet an item.

### Beat 3 â€” `fling.approach` (living room, 28â€“41)

`attempts=1, pass=true`, 4,098 chars, bound **Becky + Dean**. Facts: `desire-spoken`, `asked`, `courted`,
`thread-start`, `theme-window`.

**The act is mostly delivered**: Dean's private confirms the crossing â€” *"She picked me out of this whole room and
walked over"* â€” she asks a leading question (*"You said you were good at remembering. What elseâ€¦"*), Ken's
shoulder turns to the window, and the room keeps going around the two of them.

**But the commitment has no object.** The close reads:

> *â€¦she was the stone now, and the fire was hot on her cheek, and she leaned the half-inch closer and **said the
> where**.*

No place is named anywhere in the beat (the only "garden" is Graham talking about the lights). So the beat commits
her to *something* a reader cannot hold, and the journal records `asked`/`courted` but no place either. **New item:
D-069.**

**Assessment of the two beats:** the night is now behaving like a story â€” arrival, a room with people, the other
man's attention, the wife crossing to him. The remaining problems are objects and counts, not behaviour.

## Pass 3 â€” session `be1a52d0-919e-4408-aaf1-255865750db7` (2026-11-26, new build)

**Shape:** 7 steps â€” prologue, `world.join-the-party`, `reawaken.attention-lands`, `display.kneel`,
`world.movement.stays-in-conversation`, `reawaken.detail-remembered`. Clock 0 â†’ 77. Status `Running`.

Night report:

```
beats             : 7
silent beats      : 0
longest family run: 1
husband-bound     : 4 of 7
beats failing     : 1        â† beat 3 (reawaken.attention-lands) committed with pass=0
```

### Genesis

| | preset | libido | attentiveness | compersion |
|---
### Beat 4 â€” `om.leading-question` (living room, 41â€“55) â€” the new act fires, and its wiring is broken

`attempts=2, pass=false`, `Status = Committed`, 3,329 chars, bound Becky + Dean. (The step also survived a
**360-second hung verifier call** â€” provider stall, cancelled by timeout, then retried.)

**The prose delivers the idea.** Dean, plainly: *"You've been thinking about something all evening."* She
answers in her own words: *"I've been thinking about how I never do thisâ€¦ I don't want to be that tonight."* Then
he turns it into a proposition â€” *"I want you to come upstairs with me tonight"* â€” which the act forbids.

| item | status | evidence |
|---|---|---|
| **D-071** check/fact mismatch | **new, P0** | the Disclosure check is `subjectRole: other`, but its lands-fact is `desire-spoken{a: wife}` â†’ `proseContradiction: the check is bound to Dean, but the confirming fact was authored from Becky`, on **every** attempt |
| **D-070** register vs clause | **new, P1** | the clause demands *"He asks ONE questionâ€¦ His question is not a proposition and names no act"* while the register adds *"declarative: he says the thing plainlyâ€¦ no question mark where a statement belongs."* The writer obeyed the register â€” no question, and a named act â€” and the verifier failed the question |
| **A4 / D-040** | still broken | committed with `pass=false` after two attempts |
| **D-056** the new act exists | **working** | `om.leading-question` was selected and its clause is the one we designed |
| the prose | good until it overreaches | her disclosure is real; the "come upstairs" proposition is the drift the register invites |

**Assessment:** the act is a real improvement in vocabulary and its failure is mechanical â€” a check bound to the
wrong speaker and a register that tells the writer *not* to ask the question the act requires. Both are small,
local fixes; neither is a behaviour problem.

|---
### Beat 5 â€” `ladder.1a` (living room, 55â€“68) â€” the rung is broken, recorded, and published

`attempts=1, pass=false`, `Status = Committed`, 4,342 chars, bound Becky + Dean. Facts: `intimacy-step`,
`forbidden-touch{a: Dean, b: Becky}`, `boundary-asserted{a: Becky, b: Ken}`, `courted`, `activity-skipped`.

**What the prose does well.** Ken reaches for her collar; she catches his wrist and puts his hand back down â€”
*"I'm not cold, I'm just not done with my coat yet"* â€” and he laughs and drifts off to the story about the
lights. That is `boundary-asserted{a: Becky, b: Ken}`, extracted correctly, and the oblivious husband used well.

**And what breaks the rung.** The beat's clause is *"Bodies close without touching â€” the charged air between
them"*, and the prose gives the opposite:

> *Deanâ€¦ came back with two glasses and gave her one, and his fingers were around the glass below hers when she
> took it, so that for a moment their ha[ndsâ€¦]*

The extraction writes `forbidden-touch{a: Dean, b: Becky}` â€” so the engine **saw** the contact. It committed
anyway. The verifier's only complaint was the *missing* clause:

> `mustIncludeMissing: Noticing each other's breathing, proximity, warmth â€” the prose instead: 'their hands were
> on the same cold piece of glass' with no rendering of breathing or warmth`

| item | status | evidence |
|---|---|---|
| **A4 / D-040** | still broken | `pass=false`, committed |
| **B13** must-not enforcement | **recurring** | a `forbidden-touch` fact at a no-touch rung is recorded and published; the verifier flagged the missing must-include instead |
| **D-001** rung vs page | **recurring** | the plan said "no touching", the page touched, the journal kept both |
| extraction | working | both the contact and the boundary are recorded accurately |
| prose | strong | the glass hand-off is a genuinely good beat â€” which is the problem: it is the right scene for a later rung |

**Assessment (corrected).** This passage is **not wrong**. Ken's hand toward her collar, her easy deflection
(*"I'm not cold, I'm just not done with my coat yet"*), his laugh and drift to the lights â€” that is an
affectionate, oblivious husband being handled gently. Dean's glass hand-off â€” *"his fingers were around the glass
below hersâ€¦ and did not move her hand, and he did not move his, and the ice knocked once"* â€” is the most deniable
contact possible: object-mediated, unreadable as intent, in plain sight. And Ken then removes himself to fetch
towels, which is the husband handing them the opportunity out of his own character rather than a contrivance, while
Dana plants the hot tub.

The failures are the checkers', not the prose's:

1. `forbidden-touch` fired for an **object-mediated brush**. The fact model needs `incidental-contact` (a hand-off,
   a steadying hand, a shared glass) separate from `intimate-contact` (holding, caress, skin). Only the second
   belongs at a no-touch rung.
2. The must-include failed on a **word list** (*breathing, proximity, warmth*) although the prose renders nearness
   and stillness better than stating them. The clause should accept evidence â€” breath, heat, stillness, the
   deliberate effort not to move â€” rather than require specific nouns.

Pacing note, not a rule: if 1a wants "no touching" as a hard line, the first **intimate** touch must be reserved for
1b. Object-mediated contact should count as proximity, so this scene stays legal at 1a and 1b still has its
milestone.

|---
### Beat 6 â€” `world.movement.stays-in-conversation` (living room â†’ garden, 68â€“104) â€” the husband gets a real interior

`attempts=1, pass=true`, 4,028 chars, bound **Ken alone**. Facts: `joined-activity`, `moved` Ã—4 (Becky, Dean, Dana,
**and Ken** â†’ garden), `courted`, `overheard`, `activity-skipped`, `gathered`.

**The contract is now only the act's own clause** â€” *"The husband stays where he is, held by the conversation he is
in"* â€” and the arrival replay of B2 is gone. The prose obeys it: Ken stands at the garden door with a towel,
arguing about the hot-tub lid and the timer while Becky and Dean slip past him into the garden. **And the towel is
a callback**: at the end of beat 5 he said *"There's a stack of them in the room upstairsâ€¦ I'll bring the lot
down"*, and here he is holding one. That is the tightest continuity of any beat in the audit.

**The close is the best husband writing so far:**

> *He thought how she used to look at him like that at parties, years ago, before the talking about lids and timers
> had become the whole of what he had to offer. He wanted to say something that wasn't about the filter. The words
> were there, somewhere under the noise he'd been making all nightâ€¦*

and his private: *"I want her to look at me the way she just looked at the garden â€” like there's nowhere else she'd
rather be. I don't know how to ask for that without sounding like I'm keeping score."*

| item | status | evidence |
|---|---|---|
| **B2 / D-033** arrival replay | **stays fixed** | one clause; no bag, no "you made it" |
| **D-049** husband rotation | **working** | Ken bound alone; first time since beat 2 |
| continuity | **excellent** | the towel from beat 5; Dana brings the towels she was asked for |
| the act | delivered | he stays; the room moves around him; he follows only in the close |
| minor | 36-minute span | a "moment" covering 68â€“104 minutes of clock |

**Assessment:** the strongest beat of this session. The husband stops being furniture: he has a want, a regret and
a thing he cannot say, and the act that gave him the beat was *staying still*.

|---
### Beat 7 â€” `wife.keep-distance.witnessed` (garden, 104â€“124) â€” the erosion is on the page

`attempts=1, pass=true`, 5,806 chars, bound **Becky, Dean and Ken**. Facts: `tension-spike`, `moved` Ã—2,
`intention` Ã—2 (**intentions are back**), `arrived`, `seen` Ã—2, `both-absent`.

**The contract is the eroded version of the old gate:**

> *"She chooses to close the distance without letting Ken see it: she wants him, the reasons she keeps away have
> gone quiet, and nothing shows."*

**And the prose renders that erosion almost verbatim** â€” the thing D-064 was built for:

> *â€¦the reasons she kept her distance had gone quiet, all of them, one after another, like a radio turned down in
> another room.*

Then she steps in and puts her hand flat on his chest, over the coat, feels his heart going; Dean says her name;
she says *"Don't"* â€” and the witness **acts**:

> *From the deck past the bamboo, Ken's voice came clear: "Becky, the water's perfect, get in here."*
> *Becky's hand slid down Dean's coat and away, and she stepped backâ€¦ "Coming," â€¦ and then, to Dean, in a voice
> that was even and ordinary, "You too."*

| item | status | evidence |
|---|---|---|
| **D-064** erosion / transient resistance | **visible in the prose** | "the reasons she kept her distance had gone quietâ€¦ like a radio turned down" |
| the act | delivered exactly | she closes the distance, the husband is present, nothing shows, and she withdraws when he calls |
| **B10** intentions | **recording again** | two `intention` facts this beat, absent in beats 2â€“3 |
| **D-049** rotation | working | three bound roles, husband included |
| continuity | strong | the towels, the lid, Dana already in the water |

**Assessment:** the best *construction* of the session â€” the act's meaning, the character's state and the
husband's presence all land in one scene, and the concealment is tested by the witness speaking rather than
merely existing.

|---
### Beat 8 â€” `ladder.1b` (hot tub, 124â€“141) â€” three attempts, and the contract is hotter than the step

`attempts=3, pass=false`, `Status = Committed`, 7,861 chars. Bound Becky + Dean. Facts: `intimacy-step`
(code **1b**), `forbidden-touch`, `seduction-push`, `desire-spoken`, `missed`, `betrayal-act{gravity: 10,
what: "a touch through clothes"}`, `self-justified`, `left` Ã—2.

**Every attempt failed on the same thing â€” length:**

```
A1  stopOverrun: 1268 words against the band 280-1144
A2  stopOverrun: 1309 words
A3  stopOverrun: 1280 words  (+ a missed must-include)
```

while the plan's own `contract.wordTarget` is **{min: 200, max: 400}**. That is the D-068 pattern again, with a
different pair of numbers: the plan says 200â€“400, the verifier enforces 280â€“1144, the writer produces ~1,280.

**And the contract is a rung ahead of the step (new item D-072).** `ladder.1b`'s per-rung map is:

```
"1"/"2": deliberate hand brush Â· cupping the face Â· tension of the first intentional touch through fabric
"3":     hands on bare skin Â· breath against a throat Â· his weight pressing her back Â· buttons, straps and
         hooks giving way
```

The plan recorded **`rung = 3`**, so the writer was given the hot set â€” on a beat whose `intimacy-step` fact says
**1b** and whose `betrayal-act` says *"a touch through clothes", gravity 10*. The prose duly delivered more than
1b: *"Becky's pulse beat in her throat where his mouth had been"* â€” a mouth at her throat â€” while the journal
recorded a clothed touch.

| item | status | evidence |
|---|---|---|
| **D-072** intensity rung vs ladder step | **new, P0** | `rung=3` selects the hot clause set for a `1b` beat; journal records the mild act |
| **D-068** two word targets | **recurrence** | plan 200â€“400 vs band 280â€“1144 |
| **A4 / D-040** | still broken | three failed attempts, committed |
| prose | strong | the tub geometry (Ken on her left pouring wine, Dean opposite) and *"his eyes came around â€” a brief, level look that had nothing of the heat in it and everything of a question answered"* |

**Assessment:** the scene is well written and well staged, but the engine cannot say how far it went: the contract
asked for undressing, the page delivered a mouth at her throat, and the journal recorded a touch through clothes.
That is the D-001 family at its most concrete â€” three different answers to "what happened in this beat".
**Corrections to the above (2026-11-26, operator review).**

1. **POV error, missed by me â€” new item D-073.** Dean's private panel at beat 8 reads:

   > *"**He** pulled back so fast it stung, and now **he** sits there like a stranger while Ken pours wine six
   > feet away. I want **him** to look at me once, just onceâ€¦"*

   That is **Becky's interior filed under Dean's agent id**. I read the scene prose, the facts and the checks each
   beat, but I was skimming the private panels for content rather than checking whose head they were in. From now
   on every panel is read for POV agreement: the panel must be in the agent's own voice, must not refer to the
   agent in the third person, and its object pronouns must fit the other participant.

2. **Length is overruled â€” the beat was in bounds.** The operator's reading: the prose *"read well, it used what
   it needed"* â€” Dean asserting the moment it was clear, Becky not saying no, the interruption, the awkwardness
   after, and the sense it would have escalated had Ken not come back. A 1,280-word scene against a 280â€“1144 band
   is not a defect of the writing; it is the model's natural length and the band's problem. **D-059 stands as
   written:** length never causes a rejection.

3. **D-072 withdrawn â€” the journal was right.** Nothing went under clothes and nothing came off: his hand on her
   chest **over the coat**, her hand on his chest **over the coat**, a kiss at her throat. `betrayal-act{gravity:
   10, what: "a touch through clothes"}` describes exactly that. My "the record lags the page" reading was wrong;
   the only remaining beat-8 defects are the POV swap (D-073) and the length rejection (overruled).

|
| Becky | `wife.uninhibited` + `high-libido` | 86.1 | 60.0 | 55.9 |
| Dean | `om.experienced` + `high-libido` | 76.1 | 78.2 | 52.0 |
| Ken | `husband.oblivious` + `low-libido` | **17.9** | **7.7** | 0.4 |

Marriage: love **25.8 / 21.6**, trust 23.2, resentment 20.6 / 22.5, commitment 70.4 / 62.6. Origins `null`.

Trust is seeded and symmetric (D-018/D-019 hold). The **love is low** for a marriage with high commitment â€” a
new slant this cast brings and the prologue would have to state.

### Beat 1 â€” the prologue (4 attempts, passes on the 4th)

| item | status | evidence |
|---

### Beat 9 â€” `ladder.1c` (hot tub, 141â€“175) â€” the contract asks for what the verifier rejects

`attempts=3, pass=false`, **`rung = 4`** with an act labelled **`1c`**, committed, 6,472 chars. Bound Becky + Dean.
Facts: `theme-ignited`, `forbidden-touch`, `boundary-asserted`, `seduction-push`, **`near-discovery`**,
`backed-off`, `intention`, **`husband-arousal`**, `wife-desire-other`, `scene-close`.

**The staging is good.** Ken pours, hands out glasses and leaves for the game room â€” *"Don't be long"* â€” and the
beat's own best line is the near-miss: *"That was close." / "Very close."* The kiss is held *"a breath away, barely
touchingâ€¦ questioning"*, Dean says *"Tell me,"* against her mouth. Both private panels are in the **right POV**
this time (D-073 clean).

**And the checks fight each other.**

| attempt | check | what it said |
|---|---|---|
| 1 | `ladderRungOutrun` | *the prose landed rung '5a' on a beat whose own rung is '1c'* â€” because his fingers reached the edge of her suit |
| 2 | `mustIncludeMissing` | *"What the act is, in plain words â€” his hand between her legs, the wet of her"* â€” because the prose had not gone far enough |
| 3 | same | same |

The contract itself contains the intensity-4 clauses (*"his hand between her legs"*, *"her fingers closed round the
hard length of him"*, *"no fade and no cut away"*) â€” so attempt 1 is failed **for obeying the contract**, and
attempts 2â€“3 are failed for a *different* clause the same contract contains. No draft can satisfy both.

**New item: D-074** â€” the contract text is chosen by the plan's intensity (`rung = 4`) while the verifier judges
against the act's ladder code (`1c`). One source of truth is needed; the acceptance is that a beat's contract can
never contain a clause its own verifier rejects.

**Assessment:** the prose is in bounds and well staged; the engine's two rungs make the beat impossible. This is
the clearest case in the whole audit of a beat failing for the engine's contradiction rather than the writing.
**Operator review of beats 8â€“9 (the repetition).**

The two beats are the same beat. Same place (hot tub), same pair, same shape â€” the husband nearby, the two of them
close because they are alone, the husband returning or almost returning â€” and the clock gives them **17 + 34 = 51
minutes** for a conversation, a near-kiss and a kiss. It reads as five minutes, and the second beat feels like the
first.

The prose itself says so: Dean's private at beat 9 â€” *"Ken's gone twice now and come back twice, and the third
time he won't."* A character is commenting on a repetition the engine produced.

Logged as **D-075**: a place/scene budget (no two consecutive beats in the same place with the same pair and the
same interruption), beat duration derived from the prose (D-006), and no consecutive near-misses.

Also found while checking: at beat 9 the facts record `moved{Dean â†’ game-room}` and `moved{Becky â†’ garden}` while
the close has them both still in the tub â€” *"Not here," she said, and her handâ€¦ found him hard under the water*.
D-029/D-001 recurrence.
|---

### Beat 10 â€” `world.movement.wife-garden` (garden, 175â€“200) â€” the breath beat

`attempts=1, pass=true`, 2,350 chars (**~250 words**), bound **Becky alone**. Facts: `joined-activity`,
`left-activity`, `scene-beat`, `theme-window`, `moved`.

**The contract is delivered exactly:** *"She leaves the room she was in and goes out into the garden for the air:
show the leaving and the cold outside, and that nobody follows her out at once."* She crosses the flagstones in a
towel, the cold hits the wet of her shoulders, the garden door stays shut, and the footsteps go *away* toward the
house. The solo private is in the right POV and is the best line of the beat:

> *"I came out here to be followed, and nobody came. That should sting more than it does â€” but the cold on my skin
> is honest, and I want one more minute of it before I have to decide what kind of night this is."*

| item | status | evidence |
|---|---|---|
| the act | delivered | leaving, cold, nobody follows; a genuine breath after the near-miss |
| **D-073** POV | clean | one panel, Becky's own voice |
| rotation | working | solo beat, no pair, no husband â€” the cast breathes |
| **length** | **passes** | ~250 words inside its own target 200â€“400, accepted on attempt 1 â€” the short path is not punished |
| **D-006** time | **worse evidence** | **25 minutes** of clock for a walk to a fountain and three minutes of standing still |

**Assessment:** a good, quiet beat that does what a movement act should â€” changes the room, gives the character a
private moment, and lets the night breathe. It also sharpens D-006: this is the clearest case of an advance with
nothing to justify it (the prose stages perhaps three minutes; the clock gives twenty-five).
**Continuity check against beats 8â€“9 (operator prompt â€” my earlier read was in isolation).**

The beat satisfies its own contract but **contradicts the previous beat's close**, which I had not checked:

| beat | last line / fact |
|---|---|
| 9 close | *"â€¦she turned and went along the boards toward the far gate with her towel clutched against herâ€¦ and she did not look back to see if he followed, because the water running off her legs and the gravel under her feet and **the sound of his steps behind her on the boards** told her everything she needed."* |
| 9 facts | `moved{Dean â†’ game-room}`, `moved{Becky â†’ garden}` â€” **the journal says Dean went to the game room**, while the close has him following her out |
| 10 opening | *"Behind her the garden door stayed shut. **Nobody came out after her.**"* |
| 10 facts | `moved{Becky â†’ garden}`; the footsteps at the end go *away* toward the house |

So the reader is told in one beat that he is behind her, and in the next that nobody followed â€” with no bridge. Either
he followed as far as the trellis and stopped, or she told him not to, and the beat must say so. **D-076** is the
guard for this: a beat must reconcile with the previous beat's close (who was where, who was following whom), and
the journal's movement facts must agree with the close they came from (D-029 recurrence at beat 9).
|---|
| **A4 / D-040** never publish a failed opening | **FIXED for this beat** | `attempts=4, pass=1`; the beat committed only when it passed. (Beat 3 still committed with `pass=0` â€” see below.) |
| **A3 / D-017** band | **working** | attempts 1â€“3 missed the floor (785, ~820, 831 words); attempt 4 passed. The repair **grew** the prose instead of shrinking it â€” the opposite of the old behaviour |
| **A1 / D-016** | **FIXED** | no belief header |
| **A2 / D-015** | **FIXED** | no `encounter`, no `Possible here`, no `Undress limit` |
| **B7 / D-022** | **FIXED, and detail is now recorded** | the slant is spoken as a joke in the first sentence â€” *"You'll be asleep by elevenâ€¦ and I'll be the one still hungry for a party"* â€” and the facts now carry it: `prologue-aspect:relationship:"You're sure about staying over? You're not just doing it because I said yes."` plus `wants` for both (*"I want to danceâ€¦"*, *"I'll find the quiet end of the room"*) |
| **B11 / B11a** | **NOT applied â€” and the clause is looser than it reads** | the contract still carries *"IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned"*, yet the committed opening mentions **"her overnight bag" in its first sentence** and still passed. The verifier does not enforce the ordering it prints; my earlier "unsatisfiable" reading was too strong â€” it is a clause that is **ignored** rather than impossible |
| the opening image | slightly bent | the scene now opens with dialogue and the bags arrive inside sentence one; the authored arrival image is still delivered, just subordinated |

**Assessment of the prologue:** the strongest one yet, and the first that both **passes** and **records the
marriage**. Two residuals: the `B11` clause is printed but not enforced, and the slant is euphemised (hungry for
a *party*) rather than stated in the marriage's own terms.

**Already visible in the rest of the run:** beat 3 (`reawaken.attention-lands`) committed with `pass=0`, so A4 is
not universal yet; the other five beats pass, bound the husband 4 times, and there are no silent beats.

### Beat 2 â€” `world.join-the-party` (living room, clock 17â€“33)

`attempts=1, pass=true`, 5,090 chars, bound **Becky, Ken and Dean**.

| item | status | evidence |
|---|---|---|
| **B10 / D-049** stated intention | **FIXED and working** | two `intention` facts with **concrete text**: `Ken â†’ Becky: "give her the one dance and try to keep up"`, `Becky â†’ Dean: "go to the garden and see whether Dean follows us out"`. The privates then read them: Dean's â€” *"Ken's still holding the line about one dance, and she's already looking for the door. I could take the garden and let them follow"* |
| continuity | **excellent** | *"came through the living room door together, still hand in hand"*; *"Bags are on the stairs"*; *"He said yes" / "I said yes"* picks up the prologue's *"say yes once more than usual"*; the dance intention comes from the prologue's `wants` |
| theme | `wife-reawakening` (dominant) ignites | plausible for this cast |
| **D-003** `arrived` duplicate | still present | 4 `arrived` facts for 2 people |
| **D-060** invented name | **observed** | *"You're staying, **Paul** said you're staying," Dana said.* â€” the cast is Becky, Dean, Ken, Priya, Marcus, Dana, Graham. There is no Paul, and no check noticed |

**Assessment:** the strongest structured beat yet â€” the night now has stated intentions that the next beat's
privates actually read, which is what the old sessions could not do. The one blemish is a name from nowhere.

### Beat 3 â€” `reawaken.attention-lands` (living room, clock 33â€“49) â€” a good beat failed by two false positives

`attempts=1, pass=false`, committed anyway, 4,463 chars. Facts include `attention-taken` (the act landed),
`asked`, `milestone`, `thread-start`, `theme-window` Ã—2.

**The prose does exactly what the beat is for:**

> *Dean set his bottle downâ€¦ and his whole face came round to Beckyâ€¦ his eyes came back to her over the bottle,
> and he did not look at the room, and he did not look at Kenâ€¦*
> *"It's a thing if you go out to it," Becky saidâ€¦ her body turned away from the window and toward him.*

**And it was failed on this clause:**

> *"â€¦she is drawn to HIMâ€¦ Anyone else in the room is background â€” present, not a party â€” and takes no part in it."*

The background "taking part" the verifier found was:

- *"Somewhere behind them Dana's laugh went up and Priya turned toward the kitchenâ€¦"*
- *"he was not looking at Graham at the fireplace"*

That is background colour, not participation. **False positive 1.**

**And a second, stranger one** â€” the reconciliation records:

> `DRAMA-STG-021 closeRelocation: the close stages the moment in 'Kitchen' (kitchen) while the beat is in
> 'living-room'`

The close does not move to the kitchen. *"Priya turned toward the kitchen"* is a background guest heading for a
door, not the scene. **False positive 2.**

| item | status | evidence |
|---|---|---|
| **D-061** background colour as participation / relocation | **observed twice on one beat** | the two quotes above |
| **A4 / D-040** | **still breached** | committed with `pass=false`; the deviation model accepted a beat whose clause was judged missed |
| the prose | fine | the act's own fact (`attention-taken`) was written, so the engine and the verifier disagreed about the same beat |

**Assessment:** the beat is good and the checks are wrong. Worse, both checks would cause a *withhold and
regenerate* once A4 is strict â€” so fixing A4 before tightening these two would burn the money the length policy
just saved.

### Beat 4 â€” `display.kneel` (living room, clock 49â€“58) â€” the best display beat of any pass

`attempts=2, pass=true` on the second, 4,381 chars. Facts: `displayed{a: Becky, b: Dean, what: 'kneel',
deniability: 'plain', aim: 'direct'}`, `left`, `intention`, `milestone`, `thread-start`, `seen` Ã—20.

**Attempt 1 failed on `Tempo / stopOverrun`** â€” the scene ran past *"stop once she has made the move and he has
answered it"* (Dean picked up his bottle, walked to the door, went out). The committed version still ends with
him leaving, so the retry did not remove the overrun; it just passed.

**The display now has all three parts the audit asked for:**

> *She folded to her knees on the rug beside himâ€¦ the neckline of her top dropped away from her collarbone as she
> leaned and the hem of her skirt rode up along her thigh where it pressed the rug, and it was nothing, it was
> only the way a person kneels to talk to someone who has gone low, **and it was aimed at him**. She did not
> touch him.*

Reveal (neckline, hem on thigh) Â· innocent reading (*"it was nothing"*) Â· target (*"aimed at him"*) Â· no contact.

**And the husband is handled better than in any previous pass:**

> *Ken stood at Becky's shoulder with his glass and did not look down at the two of them on the rug. He looked at
> the window, and at the dark drive in it, and he drank, and he said nothing.*

| item | status | evidence |
|---|---|---|
| **D-030** display contract | **fixed and delivered** | the three parts above |
| must-not "the husband does not look" | **honoured on the page** | Ken looks at the window, says nothing |
| **B10** intention | carried forward | Dean's private: *"I'll stand by the fire like she taught me and see who comes out to dance"* â€” a hook the next beat can take |
| **A4 / D-040** | clean this beat | failed attempt 1, passed attempt 2, committed on the pass |
| Tempo stop-overrun | **not actually repaired** | both versions end with Dean leaving; the retry passed without changing that |

**Assessment:** the strongest beat in the whole verification. The display is deniable, aimed, untouched; the
husband is present and deliberately not looking; and the beat leaves a live intention for the next one.

### Beat 5 â€” `world.movement.stays-in-conversation` (living room, clock 58â€“65) â€” the arrival replay is gone

`attempts=2, pass=true` on the second, 3,741 chars. Facts: `joined-activity{Ken}`, `left{Becky, garden}`,
`moved{Dana, kitchen}`, `moved{Graham, kitchen}`.

**The contradiction is fixed.** The contract now carries **only** the act's own clause:

> *"The husband stays where he is, held by the conversation he is in: show him not moving while the room moves
> around him."*

The old second clause â€” *"Ken arrives in this scene during the beat: show the approach and the moment of
arriving, not Ken already in place"* â€” is **gone**, and the prohibition on a second party arrival holds: the
prose has **no** bag, no *"you made it"*, no arrival. Ken stays; the room empties around him:

> *Ken stood at the window with his glass while the party moved around himâ€¦ The room emptied toward the back in a
> slow driftâ€¦ Ken stayed at the window. Becky stayed at his shoulder.*
> *"I'm going to go and see about the garden," Becky said. "You coming?" / "In a minute," Ken said.*
> *â€¦and she went out, and the door swung shut, and the latch caughtâ€¦ and he did not move.*

| item | status | evidence |
|---|---|---|
| **B2 / D-033** arrival clause + replay | **FIXED** | one clause only; no arrival staged; the party arrival happened once, in the prologue |
| **B10** intention | honoured and *declined* | Ken's private: *"She asked and I said in a minute, and now the minute's here and I'm still standing"* â€” the stated intention is abandoned on the page, which is exactly what B10 asks for |
| **A4 / D-040** | clean | failed attempt 1, passed attempt 2 |
| the attempt-1 failure | **cost with no benefit** | `stopOverrun: 650 words runs past the tolerated band 140-624` â€” a **4%** overrun bought a full extra render. Under the new D-059 wide band this beat passes first time |

**Assessment:** the best *structural* beat of the run â€” the husband is the beat, he stays, everyone else moves,
and his private makes the staying cost him something. The only waste is the 4% overrun.

### Beat 6 â€” `reawaken.detail-remembered` (garden, clock 65â€“77)

`attempts=1, pass=true`, 4,007 chars, bound **Becky + Dean**. Facts: `admired-detail`, `courted`, `noticed`,
`thread-start`, **`thread-resolve`**, `milestone`, `theme-window` Ã—2, `seen` Ã—2.

**The detail is concrete and it characterises her** (the thing the audit's beat 13 failed to record):

> *"The Christmas do, two years ago. Somebody said the bar was round the corner and everyone went round the
> corner, and you went the other way first, down the corridor, because you wanted to know what was down it."*
> *"I remember you came back and told everyone there was a coat room and a fire door and no bar."*
> *"I don't know what to do with being seen like that."*

And the privates close the loop:

- Dean: *"She's opened a door without meaning toâ€¦ Don't rush it â€” let her sit with being seen."*
- Becky: *"He kept a thing I said two years ago like it was worth somethingâ€¦ I don't want to look at him too long
  in case he sees how much that lands."*

| item | status | evidence |
|---|---|---|
| **D-001 / D-039** state follows the page | **working** | the beat's own act fact (`admired-detail`) is written from prose that shows it, and `thread-resolve` records that a thread closed |
| **B10** intention | paid off | Dean went out in beat 4 (*"see who comes out to dance"*), she followed in beat 5, and here they are both in the garden |
| continuity | clean | garden, the man who went out first, the husband who stayed at the window |
| **A4** | clean | one attempt, passed |

**Session summary (6 story beats, clock 0 â†’ 77):**

| beat | storylet | attempts | result |
|---|---|---|---|
| 1 | prologue | 4 | pass â€” A1/A2 fixed, B7 fixed with detail |
| 2 | join-the-party | 1 | pass â€” three principals, intentions recorded |
| 3 | attention-lands | 1 | **pass=false, committed** â€” two false positives (D-061) |
| 4 | display.kneel | 2 | pass â€” D-030 delivered in full |
| 5 | stays-in-conversation | 2 | pass â€” B2/D-033 fixed, no arrival replay |
| 6 | detail-remembered | 1 | pass â€” admired-detail + thread-resolve |

No silent beats. No cast substitution. No boundary breach. No invented-name commit. The night reads as a
continuous story across all six beats â€” the first session in the whole audit of which that is true.

### Beats 7â€“12 (clock 77 â†’ 156, 20:17 â†’ 21:36) â€” six more beats, one bad

| beat | storylet | scene | attempts | pass | bound |
|---|---|---|---|---|---|
| 7 | `wife.socialize` | garden | 2 | yes | Becky + Dean |
| 8 | `om.opportunity` | kitchen | 1 | yes | Dean + Becky |
| 9 | `om.claim` | den | 1 | yes | Dean + Becky |
| 10 | `wife.keep-distance` | hallway | 1 | yes | Becky + Dean |
| 11 | `world.movement.wife-garden` | garden | 2 | yes | Becky |
| 12 | `publicfacade.slip-aside` | garden â†’ den | 2 | yes | Becky + Dean |

**Beat 7 â€” the previous scene is copied verbatim (D-062, new).**

The first **2,553 characters** of beat 7's scene are exactly beat 6's scene (2,555 chars), then new material
follows. Cause, from the prompt itself:

```
## WHAT HAS ALREADY HAPPENED (continue from this â€” do not re-describe what it already establishes; do not open in the same way):
Becky stood at the edge of the flagstonesâ€¦
```

The instruction is right there and the writer pasted the block in anyway; nothing checks for it. Attempt 1 had
also raced the clock to midnight (`stopOverrun`), and the retry produced the copy. This is the most visible
defect of the six and the cheapest to catch â€” a word-run overlap against the previous scene, no model call.

**Beat 8 â€” `om.opportunity`, the callback works.** Dean comes in from the garden and says *"your face is the one
you use when someone's telling you the bar's round the corner"* â€” beat 6's remembered detail reused, which is
what continuity should look like. Facts: `arrived`, `courted`, `seduction-push`, `decided`,
`wife-desire-other`.

**Beat 9 â€” `om.claim` is now the strategy beat the redesign asked for.** Dean's demand:

> *"Give me tonight. Decide now, and don't take it back at breakfast. We go out to the tub, we stay out there an
> hour, we come back in and go up to your room, and Ken hears it from you before the coffee's on. That's the whole
> of it. Say yes and it's tonight. Say no and we go back out thereâ€¦"*

Demand Â· consequence Â· what happens on no Â· her answer follows in beat 10 Â· `decided` recorded. **D-055 is
fixed.**

**Beat 10 â€” `wife.keep-distance`: yes, with a reason.** Her answer:

> *"You asked me in there and I said yes, and I meant itâ€¦ But you stand this close to me in a hallway and I have
> to remember what I said about the tellingâ€¦ I want to close the distance. I could. You know I could. And then
> it's not the tub and the hour and Ken hearing it from me beforeâ€¦"*

`advance-refused` + `backed-off`, both earned.

**Beat 11 â€” the promise is honoured by him.** Becky alone in the garden; Dean at the fountain:

> *"No," Dean said. "I'm not coming over there. You said you'd stand where you said you'd stand, and I heard youâ€¦
> I'll wait for the hour same as you."*

`boundary-asserted` (prose) + `backed-off`. He is present and acting on a beat bound to the wife alone â€” worth
noting, not a violation (presence and binding are separate), but it means the beat's cast is wider than its
binding.

**Beat 12 â€” `publicfacade.slip-aside`: the tub plan quietly becomes the den.**

> *"There's a den through thereâ€¦ we could hear the party just as well from in there and not freeze doing it."*

Reasonable in story, but the stated commitment was *"the tubâ€¦ an hourâ€¦ then your room"*, and nobody acknowledges
changing it. And the fact still writes the placeholder: `facade-stepped-aside{where: "the next room"}` â€”
**D-038 persists**.

**Also this run:** `activity-skipped{cards, game-room, "nobody is there for it (missing husband, other)"}` â€” the
chooser correctly skipped an empty activity. And **the husband has not been bound since beat 5** â€” seven beats
without Ken, so D-049's rotation is not holding on this stretch.

---

## Pass 2 â€” session `f04216cc-fb5e-4275-b6a0-2acb7fd03c26` (2026-11-26)

**Shape:** 4 steps when first read â€” `Genesis`, `Opening` (prologue), `world.join-the-party`, `fling.approach`.
Clock 0 â†’ 40. Status `Running`.

Night report:

```
beats             : 4      (genesis + 3)
silent beats      : 0
longest family run: 1
husband-bound     : 2 of 4
finish facts      : 0
beats failing     : 2      â† both published
last storylet     : fling.approach
```

### Genesis

| | preset | libido | attentiveness | compersion | assertiveness |
|---|---|---|---|---|---|
| Becky | `wife.uninhibited` + `sexself.high-libido` | **81.0** | 40.8 | 62.9 | 39.8 |
| Dean | `om.experienced` + `sexself.high-libido` | 77.4 | 72.6 | 48.9 | 76.5 |
| Ken | `husband.oblivious` + `sexself.low-libido` | **12.1** | **0.8** | 6.7 | 56.6 |

Marriage: love 61.9 / 54.0 Â· **trust 27.3 / 27.3** Â· resentment 38.3 / 41.5 Â· commitment 53.5 / 67.6.
Backstory: `otherman-charmer`, `otherman-confidante`, `husband-neglect-felt`, `wife-desire-other`.
Dyad origins: **null** (no `originTypeId` on any pair).

| item | status | evidence |
|---|---|---|
| **D-018 / D-024** trust seeded | **FIXED** | trust 27.3, non-zero, on both marriage vectors |
| **D-019** dyad symmetry | **FIXED for trust** | 27.3 = 27.3; love and resentment remain per-agent as documented |
| **D-020** origin fits the scenario | **changed, not fixed** | origins are now **null** â€” nothing frames how they know Dean at all |
| cast for the slant | **excellent** | libido 81 vs 12.1 and attentiveness 0.8 is the strongest drive/attention mismatch of any session so far |

### Beat 1 â€” the prologue

`attempts=2, pass=false` â€” **published anyway** (6,632 chars of prose). Two failures:

```
attempt 1  Style:       wordBandMissed â€” 850 words below 1050 (target 1500-2580)
attempt 2  Commitment:  mustIncludeMissing â€” the gap line "in the first two sentences, before the bags"
```

| item | status | evidence |
|---|---|---|
| **A1 / D-016** belief header | **FIXED** | the header is gone; the frame opens at *"The scene: beat 1 (Normal)"* â€” no solitude claim at all |
| **A2 / D-015** encounter wording | **FIXED** | no `encounter` anywhere; the block now reads *"This beat opens nothing between them yet: no private moment is open."* |
| **A3 / D-017, D-023** prologue band | **improved, still failing once** | band is now `1050-3354` (target 1500-2580), close to the operator's brief; attempt 1 wrote **850** and failed; attempt 2 was inside the band |
| **A4 / D-040** never publish a failed beat | **NOT FIXED** | two attempts, both `pass=false`, committed; the night report already reads `beats failing: 2` at beat 3 of the run |
| **B7 / D-022** prologue states the couple's situation | **content FIXED, contract unsatisfiable** | see below |
| facts | 3 aspects only | `prologue-aspect:relationship`, `:wants` Ã—2, `seen` Ã—2 â€” the aspect set is now relationship+wants by design (arrival/situation are covered by other clauses) |

**B7 â€” the slant is on the page.** The new clause is state-shaped (*"she is hungrier than he asks for, or he is
quieter than she needs"*) and the prose delivers it, spoken:

> *"What do you want out of tonight? And don't say 'a good time,' because that's not an answer, that's a shrug
> in a shirt."*
> *"I want to stand in a corner with a drink and watch you be the best-liked person in the room. That's
> genuinely what I want."*
> *"I always want you," Becky said, and then she made a face at herselfâ€¦ "That came out heavier than I meant
> it."*
> *"I want to say yes to things I'd normally say no to, just once, just for the shape of itâ€¦ Say yes once more
> than usual tonight."*
> *"Yes," he said. "To whatever it is."*

That is the libido/attention mismatch (81 vs 12.1, attentiveness 0.8) dramatised without either number being
stated, with an ordinary surface (the good shirt, the hot tub, the host). **This is the first prologue in the
whole audit that has a marriage in it.**

**But the contract cannot be satisfied.** Two must-includes are mutually exclusive:

1. *"Establish the situation exactly as the scenario's authored opening 'Arrival' does: â€¦ in the hall with their
   bags, coats still onâ€¦"*
2. *"IN THE FIRST TWO SENTENCES, **before the bags or the party are mentioned**: one of them SAYS a line that
   states the gap out loudâ€¦"*

The writer opened with the gap line (*"I could have stayed home and been bored there for free"*) **and** the bags,
so it failed clause 2 â€” and there was never a version that satisfies both. The verifier is right; the contract is
wrong. **New item: B11 â€” mutually exclusive must-includes.**

**Assessment of beat 1:** the two frame fixes (A1, A2) are real and visible; the prologue content is the best in
the audit; the band is close. What breaks it is (a) a self-contradicting contract and (b) A4, which published the
failure and therefore hides both.

### Beat 2 â€” `world.join-the-party` (living room, clock 11â€“29)

`attempts=1, **pass=true**`, 4,577 chars. Bound: **Becky, Ken and Dean** â€” all three principals.

| item | status | evidence |
|---|---|---|
| **A5 / D-025** company line | **moot / fixed by removal** | the belief header is gone from the prompt; `## PRESENT` lists all six present agents |
| band | fine | `420-1664` for a moment; the prose is ~760 words |
| **D-049** rotation / three-hander | **working this beat** | three bound roles, three private panels |
| continuity | **excellent** | the prologue's *"Say yes once more than usual"* comes back in Ken's private: *"I want to be the man who says yes tonight, not the one who negotiates"*; Graham's *"I was starting to think you'd got lost in the hall"* picks up the hall |
| theme | `fling` ignites (dominant) at beat 2 | plausible for this cast (experienced other man, high-libido wife); one sample cannot judge calibration |
| **duplicate `arrived`** | still present | 4 `arrived` facts for 2 people again |
| **B1 / D-057** role integrity | clean here | the prose's actors are the bound ones |

**Assessment:** the best beat of either verification pass so far â€” three principals on stage, the marriage's
spoken promise carried into the privates, and the other man given a concrete move (*"Come here and tell your
husband he's allowed to enjoy himself"*).

### Beat 3 â€” `fling.approach` (living room, clock 29â€“40) â€” FAILED, and the retries made it worse

`attempts=3, pass=false`, **`Status = Failed`**, `FactsJson` empty â€” but `RendersJson` holds 5,304 chars of prose.

The must-include, which all three attempts missed:

> *"She goes to a man she has never had and makes the first move â€” the decision first, then the crossing of the
> room, then the words that commit herâ€¦ she is the one who starts it."*

**What the three attempts actually wrote:**

| attempt | opening line | verdict |
|---|---|---|
| 1 | *"The game room, the door, the two of them in the better light."* â†’ *"The game room door clicked shutâ€¦"* | closest: she takes him somewhere private, but never says the words |
| 2 | **50 words** â€” `wordBandMissed` (band 168â€“754) | degenerate retry |
| 3 | *"Ken, Becky, Dean, Priya, Dana and Graham stood in the living roomâ€¦"* â†’ Becky goes to the **kitchen and talks to Priya** | lost the beat entirely |

| item | status | evidence |
|---|---|---|
| **A4 / D-040** never publish a failed beat | **partially fixed** | normal beats now end `Status = Failed` instead of `Committed` (step 3) â€” but the **prologue still commits with `pass=false`**, and a failed step still writes `RendersJson` (5,304 chars) with `FactsJson` empty |
| repair loop | **degrades** | attempt 1 is the best of the three; attempt 2 is 50 words; attempt 3 abandons the target and the man. The retry does not re-anchor on the beat's premise, and may return less prose than the attempt it replaces |
| **new â€” B12** retry drift | **observed** | three attempts, three different scenes; the last is not the storylet at all |
| facts | correct to be empty | a failed step writes no facts (good), but the prose in `RendersJson` is a trap for anything that reads the transcript |
| session state | **stuck** | last step is the failed one; the night cannot continue past it |

**Assessment:** the pipeline now *knows* the beat failed â€” which is real progress â€” but everything around that
knowledge is wrong: the opening commits anyway, the repair shrinks and wanders, and the failed prose is still
stored. A user reaching beat 3 sees the night stop.

### Beat 3, redo (a second `DramaSteps` row, `Attempt=2`, same plan) â€” WORSE, and it breaches a boundary

`attempts=3, pass=false`, yet **`Status = Committed`** with 9 fact types written (11,209 chars of facts) and
4,564 chars of prose. The engine failed the beat three times and then committed it.

**What the redone prose staged.** Becky crosses the living room to **Dana** â€” a background woman â€” and the beat
becomes an intimate exchange between them:

> *"Then come and be warm over here, where I can hear youâ€¦"*
> *"Ask me properly, and I'll answer properly."*
> *Dana's hand came up and rested light on Becky's forearm, just above the wrist, and stayedâ€¦*
> *"Then I'll save the answer for you," Becky said, and she did not move her arm, and Dana did not move her hand.*

Mentions: **Dana 17, Dean 10, Ken 6, Marcus 0.**

The beat's own contract carries:

```
boundaryRuleIds: ["boundary.deal-breaker.gay", "boundary.no-same-sex"]
```

**And the facts are split between two different men and one woman:**

```
desire-spoken{a: Becky, b: Dean}        â† the desire was spoken to Dana
intention{a: Becky, b: Dean}            â† the intention was to cross to Dana
courted{a: guest-3, b: Becky}           â† guest-3 is Dana
asked{a: guest-3, b: Becky}
forbidden-touch{a: guest-3, b: Becky}   â† the same-sex touch, recorded, and published anyway
husband-attentive{a: Ken, b: Becky}     â† Ken watching (the close)
```

| item | status | evidence |
|---|---|---|
| **A4 / D-040** | **NOT FIXED** | three failed attempts, `Status = Committed`, facts written |
| **B1 / D-057** role substitution | **worse** | the bound other man is replaced by a background **woman**; `desire-spoken`/`intention` still go to Dean, `courted`/`asked`/`forbidden-touch` go to guest-3 |
| **same-sex boundary** | **BREACHED and published** | charged Becky/Dana touch with `boundary.no-same-sex` in the contract; the verifier raised only a Disclosure contradiction, not the boundary |
| scene vs private | **contradictory** | her private: *"Dean. Not Dana's husband, not some stranger â€” Deanâ€¦ I'm going to cross this room"* â€” while the scene has her crossing to Dana |
| **B12** repair drift | confirmed | the redo is a different scene again; attempt 1 was 796 words (band max 754), the redo 4,564 chars |
| prose quality | irrelevant | the writing is competent; the beat is not the beat |

**Assessment:** this is the most serious failure in either verification pass. The repair produced a scene that
(a) is not the storylet, (b) is not the bound pair, (c) breaches an explicit boundary, and (d) was committed with
facts. It is worse than the failure it was meant to fix, and it is the clearest possible evidence that the
orchestrator must refuse to commit a beat whose participants or boundary checks fail.

---

## Pass 1 â€” session `4b579265-5bd1-4195-aa75-3453d2e7696e` (2026-11-25)

**Shape:** 3 steps total â€” `Genesis`, `Opening` (prologue), `world.join-the-party`. Status `Running`, clock
0 â†’ 29. Nothing after beat 2, so this pass can only speak to the first two beats.

Night report:

```
beats             : 3      (genesis + 2)
silent beats      : 0
longest family run: 1
husband-bound     : 2 of 3
finish facts      : 0
gravity           : (none)
beats failing     : 1
closing/end fact  : False
```

| item | status | evidence |
|---|---|---|
| **D-015** encounter frame on a prologue | **partial** | `Possible here` and `Undress limit` are gone; `The scene: beat 1 (Normal)` no longer says "2 beats to reach the finish". Still present: *"Cover as much of the encounter as fits in this beat; the encounter keeps its own story time"*, two lines above *"This beat is not an encounter"* â€” self-contradictory |
| **D-016** "alone" contradicts PRESENT | **not fixed** | PRESENT = `Becky (wife)`, `Ken (husband)`; frame = *"You believe no one else is in this room."* |
| **D-017** prologue word band unreachable | **not fixed** | `Words: 935-1932`; model wrote **682** words; `wordBandMissed` again |
| **D-023** prologue should allow a longer scene | **not fixed** | band ceiling unchanged (1932); the failure is a *floor* miss, not a ceiling |
| **D-040** failed verification still publishes | **not fixed** | beat 1: `attempts=1, lastpass=0`, committed with `wordBandMissed` + `stopOverrun` |
| **D-022** prologue establishes the couple's sexual situation | **partial** | `prologue-aspect:relationship` and `:wants` exist; the *scene* says nothing about their sex life or the drive mismatch (privates carry the desire only) |
| **D-003** per-beat presence recorded | **not fixed** | beat 2 `arrivedAgentIds = []` while the facts record both arrivals |
| **D-001** state follows the page | **improved** | prologue now writes 4 aspects + `moved` Ã—2 + `gathered`; beat 2 writes `arrived`, `gathered`, `moved`, `seen` Ã—30 |
| **D-034 / D-045** close extracted; scene closes resolved | **untested** | no scene closed in 2 beats |
| **D-046 / D-051** gradient read, monotonic | **untested** | no `betrayal-act` at all |
| **D-047 / D-052** finish recorded; night ends | **untested** | 2 beats |
| **D-048 / D-049** alternation; husband rotation | **untested** | 2 beats |
| **D-044** consent is a decision | **untested** | no participation yet |
| **D-032** pretence reachable | **untested** | â€” |

**New observations (log, not yet items):**

1. **Duplicate `arrived` facts.** Beat 2 writes each arrival twice â€” once without `loc`
   (`arrived{a}`, `arrived{b}`) and once with (`arrived{a, loc: living-room}`). Four facts for two people.
2. **Theme ignition moved.** Beat 2 ignites `stag-vixen` (dominant) where the previous session ignited
   `exhibitionism` at the same beat, same cast presets. One sample cannot tell calibration from noise.
3. **Prose quality holds.** Beat 1 (682 words) and beat 2 (5,002 chars) read well; beat 2's arrival and the
   closing tableau are clean. The regression here is structural, not stylistic.

### Step 3 â€” `display.kneel` (living-room â†’ game room, clock 29â€“39)

Passes verification (`attempts=1, pass=true`), 7,493 chars, band 510â€“1472. Facts: `displayed`, `milestone`,
`theme-window`, `thread-start`, `moved` Ã—3, `left`, `arrived`, `seen` Ã—6, `both-absent`.

| item | status | evidence |
|---|---|---|
| **D-030** display must specify the reveal and keep an innocent reading | **improved** | she kneels for a fallen box of chalk â€” *"she reached for the little box of chalk that had fallen there, and she stayed downâ€¦ and she turned her head and looked up at Dean"* â€” *"She let him look."* Innocent reading present, offer present, no touch. Still no concrete reveal (thigh/underwear); the clause says "close enough to be looked at" |
| **D-015** encounter frame | **partial (unchanged)** | still *"Cover as much of the encounter as fits in this beat"* immediately above *"This beat is not an encounter"* |
| **D-025** company line names the principals | **not fixed** | *"You believe you are not alone: Priya, Dana, Graham are here with you."* â€” Becky, Dean and Ken are present and unlisted |
| **D-029** prose relocates the scene | **recurrence** | plan scene = `living-room`; the prose moves all three to the **game room**, then Ken to the hall. `moved` Ã—3 and `both-absent{a: Becky, b: Ken}` record the drift |
| **D-026 / D-028** role attribution | **recurrence, but caught** | extractor proposed `husband-attentive` **for Dean**; the adjudicator discarded it. The check works; the extractor still mislabels |
| **D-003** presence recorded | **not fixed** | `arrivedAgentIds = []` on a beat with three people in it |
| **D-032** pretence reachable | **not exercised** | Ken is written out with a phone call â€” a clean way to honour "the husband must not see", but not the pretence path |

**Good sign:** the scene clears the husband naturally (Ken takes a call and steps into the hall) instead of
staging him present and forbidding him to look. That is the shape the design wants.

### Step 4 â€” `display.upskirt` (game room, clock 39â€“49)

Passes (`attempts=1, pass=true`), 5,256 chars. Facts: `displayed`, `milestone`, `theme-window`,
`thread-continue`, `seen` Ã—12. No discards.

| item | status | evidence |
|---|---|---|
| **D-030** display must specify the reveal, keep the innocent reading, name who it is for | **FIXED** | The clause now reads: *"She shifts and her skirt rides up so the other man can see between her legs; it could have been the way she sat, and the husband does not look."* The prose delivers all three: *"the hem riding high, and she did not pull it downâ€¦ the shadow of the table's edge fell across her knees and the pale inside of her thigh"*; Ken *"did not look up"* with his back half-turned; Dean's single glance *"and his cue knocked against the leg of the table"* |
| **stranger watching** (from D-030's scope) | **handled in prose** | Marcus is in the room and the writer turns him to the window: *"he did not look away from the window for a while, and when he did look back it was at the table and nowhere else"* |
| **D-025** company line names the principals | **not fixed** | PRESENT = Becky, Dean, Ken, Marcus; line = *"You believe you are not alone: Marcus is here with you."* |
| **D-003** presence recorded | **not fixed** | `arrivedAgentIds = []` |
| **D-026 / D-028** role attribution | **clean this beat** | no discarded claims |
| **D-029** scene relocation | **clean this beat** | plan `game-room` matches the prose (the step-3 drift resolved in the next plan) |

**Assessment (corrected after checking the whole family).** The display *family* was rewritten, not just this act:
all twelve display.* contracts now carry the same three-part shape â€” a concrete reveal, a deniable/innocent
reading, and who it is for / who must not see it. Eleven of the twelve do; **display.kneel is the outlier**
(*"kneels near him, close enough to be looked at"* â€” no concrete reveal), which is why the backlog still lists D-030
as open. The prose at step 4 honours all three parts. DisplayContentTests guards the family's *structure* (tags,
Private channel, deniability chain, no-touch clause) but **not the specificity of the reveal**, so a future content
edit could quietly regress it.

### Step 5 â€” `display.flash.ass` (game room, clock 49â€“61) â€” FAILED AND PUBLISHED

`attempts=1, pass=false`, 5,983 chars, verdict Skip. Two violations: `Commitment` (missed must-include) and
`Tempo`.

**What the prose did.** Becky bends to pick up her glass â€” *"the dress pulled up and the room's small gold light
lay along the back of her and the pale tops of her thighs"* â€” holding it *"a moment longer than the glass
needed"*. Then:

- **Dean did not look**: *"Dean was at the far end of the table with his back half-turned, chalking his cue, and he
  did not look up."*
- Ken did not look: at the bar, watching the window.
- **Marcus saw it**: *"Marcus stood at the corner of the tableâ€¦ and he had seen it, and he did not moveâ€¦ his eyes
  came up to her face and stayed there."*

| item | status | evidence |
|---|---|---|
| **D-030** flash.ass clause | **clause right, prose missed it** | the clause demands *"so the other man sees her bare ass; it is aimed at him and the husband does not see it"*; the target never looked, and "bare ass" became "the pale tops of her thighs" |
| **a stranger watching** (must-not) | **violated, NOT flagged** | Marcus saw it; the verifier raised only the missed must-include. A must-not breach went unnoticed |
| **D-040** published after failure | **still open** | `attempts=1, pass=false`, committed anyway (implementer's status is `in-progress`) |
| **D-001 / D-046** state follows the page | **state contradicted the page** | fact written: `displayed{a: Becky, b: Dean, aim: 'direct', what: 'flash.ass'}` â€” the state now believes Dean saw a display he explicitly did not look at |
| **D-026** discards | one, arguably right | `suspected` for Ken discarded (he is not suspicious in the prose) |
| **D-003** presence | **not fixed** | `arrivedAgentIds = []` |

**Assessment:** the contract now says the right thing; the writer staged the display for a man who wasn't looking,
a bystander saw it, and the beat published with the fact claiming the target saw. This is the clearest remaining
case of page and state disagreeing, and of a must-not breach going unflagged.

### Step 6 â€” `world.movement.stays-in-conversation` (living room, clock 61â€“69) â€” the arrival is replayed

`attempts=1, pass=true`, 3,943 chars, husband bound. Facts: `joined-activity`, `scene-beat`, `theme-window`,
`arrived`, `moved` Ã—3, `left`, `seen` Ã—2.

**The contract still contains both clauses**, unchanged from the audit (D-033):

> *"The husband stays where he is, held by the conversation he is in: show him not moving while the room moves
> around him."*
> *"Ken arrives in this scene during the beat: show the approach and the moment of arriving, not Ken already in
> place."*

**The prose obeyed the second one and replayed the opening:**

> *Ken stood at the mouth of the living room with his bag still in his hand, the front door not yet shut behind
> himâ€¦*
> *Priya came through the crowd toward himâ€¦ "You made it. I was starting to think you'd driven past the house
> twice."*
> *"Two hours," Ken said. "And a wrong turn."*

At **20:01**, an hour after the prologue, Ken arrives at the party again â€” with his bag, greeted as newly
arrived, telling Priya about the drive. "bag" appears 7 times in the beat.

| item | status | evidence |
|---|---|---|
| **D-033** arrival clause contradicts the act | **still present, now producing a visible break** | both clauses quoted above; the writer followed the arrival one |
| continuity | **broken** | the prologue (beat 1) already staged this exact arrival; beat 6 stages it again |
| verification | **did not catch it** | `pass=true`, no violations; nothing compares the beat's staged event with facts already held (`arrived`) |
| **D-025** company line | **defensible here, wrong elsewhere** | PRESENT = Ken + 3 guests; line = *"Priya, Dana, Graham are here with you"*. Correct if "you" is the bound husband; the same builder lists only background in multi-principal scenes (beats 2â€“4), which is where it is wrong |
| **D-003** presence | `["e5043e83â€¦"]` â€” populated (husband only), while 3 guests are in the prose |

**Assessment:** this is the worst continuity failure in the new session so far, and it happens on an ordinary
movement beat, not a display. The engine holds an `arrived` fact for Ken from beat 2 and still accepted a beat in
which he arrives.

### Step 7 â€” `wife.get-air` (game room, clock 69â€“85)

`attempts=1, pass=true`, 4,581 chars, verdict Play. Facts: `advance-refused`, `theme-window`, `seen` Ã—6.

**What the prose did.** Becky plays pool with Dean; Marcus is at the bar. The "air" arrives only at the end â€”
*"Becky went to the window and opened it a hand's width and the night air came in coolâ€¦ and she took a breath of
it, deep"*. She never leaves the room; the garden is talked about (*"She'll have him in the garden by the
roses"*) but not entered.

| item | status | evidence |
|---|---|---|
| **D-029** scene relocation | **clean** | plan `game-room` matches the prose |
| **D-026** discards | **recurrence** | `courted` for Becky refused by the adjudicator, on prose where Dean is unmistakably working on her (*"You look better than fineâ€¦ I'm a generous winner"*) |
| **facts vs page** | **`advance-refused` without a refusal** | the recorded refusal is a moment where their palms press and let go â€” no advance is made and refused that a reader could point at |
| **continuity** | **the replayed arrival propagates** | *"I'm still in my travelling clothes"*, *"I drove here and lost a wrong turn"* â€” at 20:09 she is still dressed from the journey, because beat 6 replayed the arrival |
| **D-040** | clean this beat | one attempt, passed |

**Assessment:** a competent scene on its own, but it inherits the arrival replay and records a refusal the page
does not show. Two acts in a row now have facts that overstate what happened.

### Step 8 â€” `om.claim` (game room, clock 85â€“95) â€” the best beat of this session

`attempts=1, pass=true`, 4,234 chars, verdict **Deviate** with a correct reason (*"the activity's missing people
are together in game-room, not in kitchen; the reroute is accepted"*). Facts: `stepped-out`, `asked`,
`thread-start`, `left`, `seen` Ã—6.

**What the prose did.** Dean puts down the rack and makes her choose:

> *"So choose one thing tonight that isn't on anybody's schedule, and I'll get out of the way of itâ€¦ Not the
> polite thing. The thing you'd pick if the night belonged to you and not to the drive and the bags and the being
> good."*

And then the move that matters for the whole engine:

> *"And while you're choosing â€” push him. Whoever's got him out there by the roses. Push him at something. He'll
> say yes to you before he says yes to anybody in this house."*

Her private: *"first I want to see Ken's face when I put a dare in his hands and watch him decide whether he's
brave enough to take it."* She leaves to find her husband.

| item | status | evidence |
|---|---|---|
| **D-049** husband rotation | **working in prose** | the other man's agenda sends her to the husband; the next beat should be Ken's. If it is not, the rotation is still cosmetic |
| **D-026** discards | **recurrence (third this session)** | `husband-attentive` for **Dean** refused again â€” the extractor keeps offering a husband fact for the other man |
| **continuity** | **arrival replay still echoing** | *"not to the drive and the bags"* |
| **verification** | clean | one attempt, passed |

**Assessment:** the strongest beat of the new session â€” a decision, a strategy, and a hand-off to the third
principal. It is the first evidence that the loop can be broken by content rather than by a cap.

### Step 9 â€” `om.more-time` (game room â†’ garden, clock 95â€“114) â€” the bound man is replaced by a bystander

`attempts=1, pass=true`, 3,869 chars, verdict Deviate (reroute reason correct). Bound: **Dean + Becky**. Facts:
`stepped-out`, `asked` Ã—2, `thread-continue`, `moved` Ã—3, `courted`, `seduction-push`, `forbidden-touch`,
`arrived` Ã—2, `noticed`, `seen` Ã—6.

**The prose is about Marcus, not Dean.** Marcus picks her up at the door, walks her to the garden, and gets the
proposition:

> *"There she is," Marcus saidâ€¦ "Come on. I'll walk you out to the gardenâ€¦"*
> *"He asked me to pick somethingâ€¦ And then he told me to come push you at something, so here I am, pushing."*
> *Marcus laughedâ€¦ "He's a clever one. He knows I'd say yes to you." â€¦ his shoulder brushed hersâ€¦*
> *"Come back to the game room with meâ€¦ and when the night's done being polite, we go upstairs."*

Mentions: **Marcus 9, Dean 4, Ken 0.**

**And every fact is written to the bound pair anyway:**

```
asked{a: Dean, b: Becky} Ã—2 Â· courted{a: Dean, b: Becky} Â· seduction-push{a: Dean, b: Becky}
forbidden-touch{a: Dean, b: Becky}  â† the shoulder that brushed hers was Marcus's
noticed{a: Becky, b: Dean}
```

| item | status | evidence |
|---|---|---|
| **D-057** role substitution (new, P0) | **observed** | bound Dean, prose Marcus; facts written to Dean; verifier passed |
| **D-049** husband rotation | **not working** | beat 8 sent her to find Ken; beat 9 has **0** mentions of Ken and never binds him |
| continuity | **broken twice** | (a) "push **him**â€¦ whoever's got him out there by the roses" (Ken) became "push **you**" (Marcus); (b) the promise of a Ken beat is dropped |
| **om.more-time** object | **wrong object** | the act is "suggest they see each other again"; the prose propositions Marcus for tonight ("we go upstairs") |
| verification | **failed to notice** | `pass=true`, no violations, on a beat whose bound man is off-page |

**Assessment:** the most serious state-integrity failure of the new session. The engine recorded Dean courting,
asking and touching his wife in the garden, none of which Dean did â€” and a beat that should have brought the
husband back instead handed his role to a bystander.



**What this pass cannot answer:** everything that needs a ladder, a close, a finish, a long run, or a third
principal. Those require a full night (20+ beats, ideally to breakfast).

---

## Pass 2 â€” *(pending: same session extended, or a new full night)*

To be filled with: session id, night report, per-beat findings, and the item statuses above re-scored.

---

## D-142 (spec v2) â€” built, tested, and one real night (2026-11-29)

**Session ids:** `368f2886-64bc-4c7d-9952-2dfbc1d0131b` (night 1, unpinned, 40 beats, seed 51, The Party,
wife.uninhibited + sexself.exhibitionist, husband.oblivious). Failed pinned attempts: `7c1d437e-f998-4d9c-93db-635da21666ec`,
`artifacts/analysis/d142-night-brief2`, `artifacts/analysis/d142-night-cover`.

| item | status | evidence |
|---|---|---|
| the scene kind is derived per beat and all four kinds occur | **fixed / working** | night 1: facade 17, brief 4, private 8, open 6 of 40 beats; each beat's plan carries `brief.actKind` and `brief.actBudget` (private 3, brief 2, facade/open 0) |
| an act's own "one act per beat" rule is replaced while an act is open | **working (unit + orchestrator)** | `OpenAct_SuppressesTheOneActClause_AndReplacesIt`; `D142ActRecordIntegrationTests` on the real pack â€” `act.kiss` then `act.neck` gives `act-in-progress 1d` after `act-closed 1c how=escalated`, and the second contract has no one-act clause and carries the continuity clause naming "a kiss" |
| the husband's position never receives the act's name | **working (unit)** | `HusbandPosition_NeverReceivesTheNamedAct` |
| the act budget promotes the matching finish | **working (unit)** | `BudgetSpent_PromotesTheMatchingFinish`: the eligible finish keeps 10 Ã— 3 Ã— 1.5 = 45 and outranks the rung, below the ceiling |
| the exemption is once per scene | **working (unit)** | `BudgetFinishExemption_IsOncePerScene` |
| a budget-spent beat with no eligible finish promotes nothing | **working (unit)** | `BudgetSpent_NoEligibleFinish_ClosesWithTheReturn` |
| Â§11 brief acceptance (1â€“2 acts, then a finish) | **untestable in a night on this build** | night 1 selected **zero acts** in 40 beats; three pinned attempts to force one failed on `presence:other` (twice) and on the public-facade spark (once). Act selection is D-139/D-140/D-141 |
| Â§11 private acceptance (3â€“6 acts then a finish) | **untestable, same cause** | night 1's 8 private beats played display/om/fling prose, no `intimacy-step` |
| Â§11 facade acceptance (no finish, husband present) | **passes by construction** | night 1's 17 facade beats: zero acts, zero finishes |
| Â§11 open acceptance (contact only, no finish) | **passes by construction** | night 1's 6 open beats: zero acts, zero finishes |

**Honest reading of the night:** the new machinery is correct where it can be exercised (unit and orchestrator on the real
pack), and the derivation is visible on every beat of a real night. The one thing the night cannot show is the thing the
spec's acceptance is about â€” an act actually being played â€” because on this build the selector still does not choose one.
That claim is unchanged by D-142 and remains the P0 the backlog already carries.

---

## D-142, second pass â€” the act chain starts (2026-11-29)

**Sessions:** `368f2886-64bc-4c7d-9952-2dfbc1d0131b` (before), `75af4199-185d-4eb5-beb6-bd05984ebdd0` (6 beats, act drawn),
`316170b2-3ad9-4529-ad45-16a602355592` (40 beats, chain running), `0a8b2607-ffa7-42ec-b87c-8d7fdb07941c` (40 beats, final build).

| claim | status | evidence |
|---|---|---|
| an unpinned night draws no act | **observed (before)** | `368f2886`: 29 act candidates on every beat, eligible on 1, **drawable on 0**; `thread:exposure` (step 6), `theme:reserved:public-facade` on all 11 entry acts (step 8) |
| the thread may not exclude the ladder with no scene open | **fixed** | `EscalationIsNeverExcludedTests.ALiveSceneThread_NeverExcludesAnEligibleAct`; in-scene Stage 2 behaviour unchanged |
| a live theme may not exclude the ladder with no scene open | **fixed** | `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`; `ThemeLivenessTests` in-scene precedence unchanged; both theme sweeps green |
| acts are drawn and played in a real night | **fixed, observed** | `316170b2`: 15 act/finish beats, 12 rungs, 3 finishes; `0a8b2607` (final build): 8 act beats, 5 rungs, 2 finishes |
| the act record follows the rung | **fixed** | `act-in-progress`/`act-closed` emitted at the commit, gated on `rungEarned` (night `75af4199` had shown `scene=0` on a beat with no rung) |
| a finish inside an act closes it `finished` | **fixed (unit)** | `SceneBoundary` reads the step's own `finish` fact first; not re-nighted yet |
| every act beat earns its rung | **not fixed** | 3 of 8 act beats in `0a8b2607` and 3 of 15 in `316170b2` earned none; `ladderRungOutrun` and the Commitment clause miss are D-122 change 3 |
| the scene kind ends its brief window | **content gap** | `0a8b2607`: `slipped-away` was never superseded, so the kind stayed `brief` for 22 beats |

**Honest reading:** the act chain now starts, climbs and finishes in a real night on the shipped build. Two things remain
named rather than fixed: the over-performing prose (the page goes further than the recorded rung, so some beats take 7
attempts and some earn no rung â€” D-122 change 3), and the return beat not being reachable after a long brief (content).

---

## The operator's session 8df71e24 â€” acts fire, then fail on a walk they never needed (2026-11-29)

**Session:** `8df71e24-d0af-4d33-a698-ed8bd1361054` (9 beats at the time of reading; its plans carry `brief.actKind`, so it
is on the D-142 build). It contains **one act beat**: step 3, `act.touch.clothed` (kind `private`, plan place `den`).

**Why it did not read as an act.** The beat committed with `attempts=1, pass=false` on one violation:
`mustIncludeMissing: "Becky leaves where this beat started and goes to The Den â€” Other Man's Overnight Room during it: show the leaving, the walk and the moment of arriving there"`.
No `intimacy-step` and no `act-in-progress` fact exists for the session, so the rung was withheld (D-122 change 4) and no
scene opened â€” the night played on as non-act beats. The clause came from the act's authored
`relocation: private-if-needed`: a **clothed touch** relocated the pair from the living room to the den, and the contract
then required the writer to stage the walk.

**Cause, and the rule that fixes it:** an act must relocate **if and only if its own precondition needs the window**
(`cover` / `slipped-away` / `privacy >= 50`). The 3x+ acts carry that arm â€” relocating them is how a private act becomes
legal â€” but six warm-ups carried `relocation: private-if-needed` with no window arm: `act.bare-skin`, `act.breast`,
`act.grind.clothed`, `act.grind.naked`, `act.touch.clothed`, `act.undress`. Their relocation is removed; the 3x+ acts keep
theirs. Pack `drama-core@1.7.1`, hash `09492271â€¦`, 6 entries upgraded.

**Tests:** `ActRelocationTests` 2/2 (relocation <=> the act's own window arm; the six warm-ups stay in the room and the
private acts still relocate), `FinishFollowsTheActTests` 3/3 (the finish family is restricted to the finish that ends the
OPEN act), `PackValidityTests` 4/4 â€” 9/9.

**Not yet observed:** a night on 1.7.1. The operator runs it.

---

## She refused, the encounter ends â€” the lock at session 25b8846b (2026-11-29)

**Session:** `25b8846b-25e6-47c6-9943-fedf925ec472` (18 beats). The act chain worked (1d â†’ 1e â†’ 1f, three scenes' worth of
records), then at step 11 a `boundary-asserted` fact landed and **every act became ineligible for the rest of the night**:
from step 11 to 18, all 29 act candidates failed `preconditions`, so no act could open the next encounter. The night only
restarted when `fling.first-time` (not a ladder act) happened to write a rung at step 15 and bump `world.scene.number`.

**Cause.** The acts' guard is `not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))`, and
`world.scene.number` is the count of scene OPENS. Closing the encounter does not advance that number, so the assertion from
the closed scene kept matching every later beat â€” and acts are the only thing that can open a new scene. A closed loop.

**Fix (operator's ruling: "she refused, the encounter ends"):**

1. `SceneBoundary.CloseReason` now closes the pair's encounter as `declared` when the step commits a `boundary-asserted`
   or an `advance-refused` naming that pair â€” the refusal ends the encounter in the same step (and ends the open act record
   `how: scene-closed`).
2. The 41 `boundary-asserted` guards and the 12 `advance-refused` guards in the pack are now scoped to an OPEN encounter:
   `(count(scene-open{pair}) <= count(scene-close{pair}) or not exists(...))`. The refusal bites inside the scene she
   refused; once that scene is closed it is spent, so the next act may open the next encounter.

Pack `drama-core@1.7.2`, hash `5c374d0bâ€¦`, 41 entries upgraded.

**Tests (targeted):** `SceneBoundaryTests` 18/18 (`ABoundaryAssertion_ClosesTheEncounterAsDeclared`: a boundary assertion
and a refused advance each close with reason `declared`, and the open act record closes `scene-closed`),
`RefusalEndsTheEncounterTests` 2/2 on the real pack's own preconditions (the act is blocked while the encounter is open and
legal again once it is closed; the same for a finish with `advance-refused`), `PackValidityTests` 4/4.

**Not yet observed:** a night on 1.7.2. Expected: after a refusal the next beat can draw an act again, and the encounter
that follows is a NEW scene (number advanced), so its ladder may open at any code.

### 11. FIFTH PASS (2026-11-29) â€” the display now has an answer (`act.show.him`), the ladder lets it play, and a display costs her something

Operator directions, implemented:

1. **`act.show.him`, a rung at `2c`** â€” the empty slot between her bare skin (2a) and her breasts (2d). Initiated by the
   other man, gated on `exists(fact(displayed, {a: wife, b: other, what: flash.pussy}))` â€” only the pussy flash â€” and it
   writes `intimacy-step 2c` plus `displayed{a: other, b: wife, what: cock}`. Content: he takes it out, strokes it, she
   watches / touches herself / puts her hand or mouth to him. No relocation: it plays where they are.
2. **A display costs her something.** All nine `display.*` acts now write `wife-desire-others{a: wife, b: other}` as an
   engine effect, so the fact's own drift (`libido +2, conscience âˆ’2, selfRegard âˆ’2`) lands deterministically instead of
   being withheld as a prose-decided interpretation. (The extraction rule is unchanged: prose still cannot decide a reading;
   the engine now decides it because the engine chose the display.)
3. **No private room, no scene-close for a display** â€” dropped, per the operator: the place is fine, the encounter begins
   where they are.
4. **The ladder exception**: a rung tagged `display-answer` may play from ANY anchor while the display it answers is in
   force (`LadderPolicy.Deny(..., displayAnswer: true)`), because a display is not a rung and the answer would otherwise
   have to wait for the code order. A scene a finish closed still refuses it.

Pack `drama-core@1.7.3`, hash `d604f3d3â€¦`, 682 entries (`inserted=1`, `upgraded=9`).

**Tests (targeted):** `DisplayAnswerTests` 3/3 (`act.show.him` exists at 2c with the tag and reads only the flash; the
ladder allows it from any anchor but never after a finish; the selector offers it only when she has flashed him),
`PackValidityTests` 4/4, `PackCatalogValidationTests` 4/4, `LadderPolicyTests` + `RefusalEndsTheEncounterTests` green â€” 21/21.

**Named for the next pass:** after `act.show.him` (2c) the ladder continues to 2d/2e/3a, so "she goes down on him" still
needs those codes first; if the operator wants the hand/mouth directly from the answer, the next step is a second
display-answer rung (e.g. 3c or 5b) conditioned on `displayed{what: cock}`.

---

## THE LADDER IS A GUIDE, NOT A SCRIPT (2026-11-29, operator clarification)

**What the operator said:** the ladder was never a strict flow to be followed by every sex scene. It is a guide so the
writers have the full picture of a typical scene (so models do not all write the same thing), with links to stats so an
inhibited character does not jump into acts she is not comfortable with.

**What the engine did:** `LadderPolicy` required exactly the NEXT implemented code in a scene, no skips (D-122 change 5 /
D-139). That is how his display (`2c`) was answered by "his mouth on your breast" (`2d`) instead of "your hand on his
cock" (`3a`): the natural answer was not the next code.

**What changed:** the code order now ORDERS a scene instead of dictating it.

| rule | before | now |
|---|---|---|
| skip forward | refused (`ladder:not-next (anchor 1e, expected 1f)`) | **allowed** (`2c` â†’ `3a`, `1c` â†’ `5b`) â€” the act's own arousal/boundary gate is the comfort rule |
| jump back | refused | refused (`ladder:backwards (anchor 2a)`) â€” going back reads as a reset (session 65f7ef4d) |
| same code twice | refused | refused (`ladder:repeat (anchor 2a)`) |
| finish closes the ladder | yes | yes |
| any act opens a scene | yes | yes |

The strict signature (`Deny(..., implementedCodes)`) is kept as a delegating overload so callers/tests need no churn; the
implemented set is no longer consulted. The `display-answer` special case added an hour earlier is deleted â€” a forward skip
is now legal for every act, which is the same rule without the exception.

**Tests (targeted):** `LadderPolicyTests` 8/8 (skips legal, backwards/repeat refused, anchor is the deepest code, finish
closes, holes no longer matter), `DisplayAnswerTests` 3/3, orchestrator suite green, `PackValidityTests` 4/4 â€” 74/74 in the
targeted set. The one red in the wider targeted run is the pre-existing `ActCycleTests.APublicPlace_AllowsTheActsOnlyInsideAWindow`
(content drift, unrelated).

**Risk to watch in a night:** with skips legal and D-140's `+ tier*8` interest term, the deepest eligible act can win early,
which could make scenes jump to penetration and become samey in a new way. If a night shows that, the tuning knob is a
next-rung interest preference (e.g. the next code keeps Ã—1.0 and a skip Ã—0.75) â€” a guide that guides the draw, not a gate.

## D-134 / operator ruling B â€” the Asset Manager is the single author of a Drama place (2026-11-30)

**The change:** `DramaLocationsProjector` reads the six place affordances and the owner role from the asset row (one
shared rule set, `PayloadSchemaValidator.ValidatePlaceAffordanceSet`, fail-fast `DRAMA-CFG-002` naming the node); the
`AuthoredLocation` lookup and the S2-19 authored-place gate are deleted (sub-rooms project like linked places);
`SceneAssets` gained `DramaSurfacesJson`/`DramaUndressLimit`/`DramaFacilitiesJson`/`DramaSound`/`DramaWalkIn`/
`DramaOpportunity`/`DramaOwnerRole` with Location Studio editors; the pack's `locations[]` is drama-only only (both
shipped setups `[]`) and the arena/presence place checks moved into the projection; a one-time idempotent
`drama-location-affordances` DbQuery command valued the 18 linked rows (15 sub-rooms inherited their nearest complete
ancestor; backup taken; re-run verified 0 changes); the pack regenerated with a new `pack-manifest` command that
rebuilds `pack.json` from the directory (the pack is converter output plus 55 authored entries; the 1.8.1 manifest had
been hand-maintained) â€” `drama-core@1.9.0`.

**Verified:** `DramaLocationsProjectorTests` 9/9 (asset-sourced affordances; sub-room projection without setup
authoring â€” fails on the pre-ruling code; named failures for a missing surface and an activity naming an unknown
place; drama-only retention; privacy derivation; owner from the asset row). `ScenarioSetupConverterTests` asserts the
empty locations. `B168LocationNodePersistenceTests` round-trips all seven columns and survives an ordinary upsert.
Solution build 0 errors. Dev DB inspection: all 12 Party rows and 9 Campground rows carry values; the bunkies inherit
`none`/`full`/`[lock]`/`muffled`/`long`; the one unvalued Drama-included row is unlinked and inert. Targeted suite
(projector, converter, validator, catalog, B168, pack seeding, session creation): 134/134.

**Not proven / open:** (1) the content-test migration â€” ~35 real-pack test files read the pack setup directly or create
snapshot-less sessions; under B they must run the projection the app runs (`DramaPartyAssets` helper built; ~40 such
failures in the 2026-11-30 full run, alongside the concurrent D-146 session's own in-flight reds and its mid-flight
`SceneBriefBuilder` test migration, which briefly broke the test build and then cleared); a night on the new build is
still due (the running app is on the pre-ruling build until the operator's next `publish-and-run`). (2) The in-session
set-dressing decision (D-134 fix part 3) is an operator call, not implemented. (3) The dev DB's active catalog still
seeds pack 1.6.27; the 1.9.0 pack reaches it at the app's next restart (deliberately not force-seeded, so the running
old app is not broken mid-session).
## D-147 - the brief-family slip-away becomes an engine-authored move (2026-11-30, operator ruling "do 1")

**What changed:** `brief.slip-away` declares `relocation: "private-if-needed"`; the must-include drops
"the corridor (or stair, or garden)" for "the place she stops in is quiet and empty". `ActSpec` gained a `Relocation`
field in `ThemeFocusActConverter` (null for every other focus act - `return-composed` and `hide-mark` intentionally
unchanged: they gate on co-presence with the husband and order no departure). No engine code changed - the placement,
suppressed-relocation gather, arrival and contract-relocation machinery is the ladder's existing tested path.

**Verified:** the regenerated pack entry carries `"relocation":"private-if-needed"` and the reworded must-include;
`ThemeFocusActTests.SlipAway_IsAnEngineAuthoredMove_PrivateIfNeededAndNoInventedArchitecture` pins the policy, the
absent `location` and the must-include's freedom from corridor/stair/door; the ThemeFocusAct table and the
`RelocationTests` suite green (54/54 targeted, 0 failed). Pack `drama-core@1.9.1` seeded into the dev catalog
(`upgraded=1, unchanged=703, pruned=0`) - new sessions from the running build get the new payload without a restart,
because the relocation machinery it exercises already ships in that build.

**Still due:** a night - the acceptance is that a new session's slip-away carries the engine-authored destination in
its plan (arrival recorded) and the prose invents no door, lock or partition. The original defect was measured in
session `5e926fee` step 4, whose prose wrote a living-room door the place record does not have.
---

## G1 â€” the four-flip acceptance table (recorded 2026-12-01, deterministic runs)

**What this is.** The program's completion criterion: one scenario, four reruns, each flipping exactly ONE thing, with the
four divergence columns recorded. The table below is the **deterministic** evidence (the divergence instrument suite,
seed `20261118`, the real pack `drama-core@1.9.8`); the **night** â€” the same four flips played with a live model so the
prose can be read â€” is the one step still owed to the operator, and it is called out per row.

| flip | what changed | measured column | red / green | evidence |
|---|---|---|---|---|
| **W â€” the wife's preset** | `wife.uninhibited`+`sexself.high-libido` vs `wife.curious`+`sexself.balanced` vs `wife.reserved`+`sexself.low-libido` (same seed, same scenario) | opening: stat distance 0 / 509.5 / 1099.5; end-state 0 / **616.9** / **1188.46**; changed beats 0 â†’ **5/6** â†’ **5/6**. Mid-scene: 0 / **458.6** / **993.42**; changed 0 â†’ **4/4** â†’ **4/4** | **GREEN** (monotone; trajectory moves) | `ProfileDrivenDivergenceTests.TwoProfiles_SameScenarioAndSeed_DivergeEarly`, `DoseResponse_*` |
| **H â€” the husband's preset** | `husband.oblivious`+low-libido vs `husband.observer`+low-libido, same seed, noticing beat pinned | `husband.watchful` propensity **0.1000 â†’ 0.8500**; at draw 0.4422 the branch is **`falls-flat` vs `lands`** (`husband.games` 0.1833 â†’ 0.7000) | **GREEN** (the drama/knowledge moves) | `HusbandDivergence_MeasuresTheNoticingChannel`, `HusbandDivergence_NoticingOutcomesDiverge` |
| **OM â€” the other man's preset** | `om.nice-guy` vs `om.dominant` (Dean, balanced libido held), same seed | mechanism: `om.flirt`/`om.pursue` **0.4818 â†’ 0.2901**, `om.claim` **0.60 â†’ 0.925**; **sequence identical** on the acceptance seed (the +1 pool means the acting man can change) | **MECHANISM GREEN / SEQUENCE RED** (B3; the red is the +1 lever E2's pool content addresses) | `OtherManDivergence_MeasuresHisChannel`, `OtherManDivergence_HisOwnBeatsDiverge` |
| **+1 â€” the topology** | one other man vs two (Dean + Sam, both proper Party characters) | with one man the `other2`-bound acts (`compete.compare`) are **ineligible by name**; with two the same act is reachable. Flipping **Sam's** own preset changes the beats **he** initiates | **GREEN at unit level**; the night-level same-seed comparison still needs the one-suitor session harness | `MultiOtherMenCompleteTests.E4_OneOtherManCannotReachTheOther2Acts_AndTwoCan`, `SecondOtherManDivergence_HisOwnBeatsDiverge` |

**Reading the table.** Three of the four columns are green as measured, and the fourth (OM) is green on its mechanism
with its *sequence* red for a cause the +1 flip itself explains: with two suitors the man who acts can change, so the
pair-level sequence is not the right unit. The night claim â€” the prose each flip produces â€” is not in this table and
cannot be: it needs live sessions and the operator's read, exactly as the plan's G1 says.


## D-153 / D-154 implementation pass (2026-12-01, session analysis `882f9755`, pack `drama-core@1.9.10`)

**What was verified, and where:**

| change | verification | status | evidence |
|---|---|---|---|
| both claim beats retire once the arrangement is accepted (`om.claim` v7, `claim.test-him` v2) | static pack test reads the ACTIVE payloads and asserts the `not exists(fact('accepted', {a: husband, b: wife}))` gate on both | **fixed** (unit; night pending) | `PackValidityTests.Pack_ClaimBeats_RetireOnceTheArrangementIsAccepted`; `drama-seed` `upgraded=5 pack=drama-core@1.9.10` |
| `om.claim` declares the husband (non-rendering; the placement gate requires him in the beat's room) | the D-152 role-name guard walks every CEL field of every storylet against its declared roles | **fixed** (unit) | `Pack_StoryletExpressions_NameOnlyTheRolesTheStoryletDeclares` green with the new binding; active payload roles `[other, wife, husband(renders:false)]` |
| the claim-mode live-theme flags read the journal (`theme-ignited {theme}` via `ClaimModes.ThemeLive`) | table-driven unit tests over journaled facts; the old `theme.`-dot scan is deleted, so one decision path remains | **fixed** (unit) | `ClaimModesTests.ThemeLive_ReadsTheJournaledIgnitionFact`, `ThemeLive_MatchesTheFamilyNotThePresenceOfAnyThemeFact` |
| the extraction states the every-walker relocation rule (system + user prompt + `moved`/`following`/`arrived` hints) | prompt-shape test asserts the rule text in both messages; the pack validates and reseeded | **fixed** (prompt; night pending) | `PresenceLocationVocabularyTests.ExtractionPrompt_RelocationRuleNamesEveryWalker`; `drama-seed --check` `707 entries` |
| pack/manifest integrity after the hand-patched entries | the manifest/round-trip/hash tests over all 707 entries | **fixed** | `Pack_ManifestAndEntryFiles_Agree`, `Pack_ManifestHash_MatchesTheEntryPayloads`; `pack.json` `1.9.10` hash `e8f69429...` |

**Targeted suite:** 33/33 green (PackValidity + ClaimModes + PresenceLocationVocabulary), re-run after the one
line-wrap assertion fix in the relocation test.

**Full suite:** 94 pre-existing failures, all attributed to other in-flight work and NONE to this change - the
`char.sam`/GEN-011 family (the documented E1 removal, D-150), the operator's dev-DB setup opening at `hallway`
against the pack's declared locations, the missing `finish.penetrative.her.md` (D-146's finish rework),
`rival-status` fact type added without its observability row, and the `DramaNightView`/`FinishMoveSelector`/drift
edits of the parallel cast-parity sessions. No failure message names any file or entry this pass touched, and the
one blast-radius family (`DisclosureSubjectRoleTests`) fails on `om.brag`/`om.pursue`/`theme.wife-reawakening.*`
- `om.claim` writes `asked`, which that test's confirming set does not even read.

**Night owed:** one real session on the re-pinned/new catalog: after a group walk-out the next beat's map must hold
every walker in the new place with `stag.joins`/`stag.watches`/`facilitate.arrange-to-watch`/`group.husband-joins`
eligible; and once `accepted` is journaled no `om.claim`/`claim.test-him` may draw.


## D-156 implementation pass (2026-12-01, the sanctioned ask; pack `drama-core@1.9.11`)

| change | verification | status | evidence |
|---|---|---|---|
| the two offer acts exist and ask HIM once the couple has accepted | pack payloads parsed through the schema validator; the D-152 role-name guard walks their CEL | **fixed** (unit) | `StagOfferTests.TheOfferActs_Exist_AndAskHimOnceTheCoupleHasAccepted` |
| his answer is the decided uncertainty, from HIS numbers | the check's subject/class/propensity and both branch facts asserted on the real payloads | **fixed** (unit) | `StagOfferTests.HisAnswer_IsDecidedFromHisOwnNumbers` |
| the ask is reachable from the accepted state, before any intimacy, and only once | real-CEL eligibility before/after the knowledge pair and after each answer | **fixed** (unit) | `StagOfferTests.TheAsk_IsReachableFromTheAcceptedState_AndOnlyOnce` |
| the four sanctioned modes wait for his yes | a real before/after over the pack's CEL: refused with everything else in place and no answer; live with one journaled yes (watch and join proved in their own mutually-exclusive bands) | **fixed** (unit) | `StagOfferTests.TheSanctionedModes_WaitForHisYes` |
| his decline closes the family without breaking anything | every mode stays refused on the declined answer | **fixed** (unit) | `StagOfferTests.HisDecline_ClosesTheFamilyWithoutBreakingAnything` |
| the family's existing proofs stay honest | `StagCompleteTests.GateState`/`StagFacts` and `GroupCollectionCompleteTests.StageState` carry the answered proposition by default; no assertion weakened | **fixed** | `StagCompleteTests` 37/38 (the 1 red is the pre-existing `TheActsAreReachableInThePartysArenas` arena failure, same message as the 94-baseline); `GroupCollectionCompleteTests` green |
| pack/manifest integrity with the 3 new entries | manifest round-trip/hash over all 678 kind-folder entries; `drama-seed --check` 678; dev DB at 1.9.11 with the new rows Active | **fixed** | `Pack_ManifestAndEntryFiles_Agree`, `Pack_ManifestHash_MatchesTheEntryPayloads`; `drama-seed` unchanged=677 pack 1.9.11 |

**Full suite:** 96 failures vs the 94-baseline. The delta is the two `ProfileDrivenDivergenceTests.DoseResponse_*`
instruments, both newly pinned at `@s0b1`/"scene 0 beat 1 (facade)" repeating - the scene-identity symptom of the
parallel session's D-157/D-158 `SceneBriefBuilder` work that landed between the two runs (attribution evidence and the
residual caveat are recorded in the cast-parity program's SESSION LOG). No failure names any file, entry, or beat this
pass touched; the offer acts are ineligible in those nights (no `accepted`, no live stag theme) and `om.claim`'s pool
eligibility in the party room is unchanged.

**Night owed:** after `stag.propose`/`stag.ask-her` accept, the offer act must draw and say the ask plainly; his
journaled answer must open (or close) `stag.watches`/`stag.joins`/`facilitate.arrange-to-watch`/`group.husband-joins`;
and no `om.claim` may fire once `accepted` exists (D-154). Existing sessions must re-pin or be recreated to see 1.9.11.

## D-147 closed done-done (2026-12-02, operator ruling)

The operator closed D-147 without a further night: the reproduction (session `5e926fee` step 4 - the invented
living-room door) remains the observed evidence, the pin test and the seeded `drama-core@1.9.1` payload are the
recorded proof, and the relocation machinery the beat now exercises is the ladder`s own tested path. Reopen only on NEW
night evidence of invented architecture.

**Wardrobe acceptance observed (2026-12-03, session `5f370443-2cf2-488a-a515-58623bf62882`)** — the D-135 mechanism on a
live session, and the strongest evidence so far:

- Genesis wrote the outfit from the LINKED wardrobe, chosen by the authored occasion (`startingGarmentHints = Formal`) and
  the stat lean: Becky `dress: Evening Dress` + `underwear: Lacy Underwear` (asset ids recorded); Dean `dress: Sleek Semi
  Formal` from his own linked catalogue.
- Every render from step 1 carried `You are wearing …` and `## WHAT EVERYONE IS WEARING`, presence-scoped (Dean appears
  only while he is in the room).
- **The verifier caught a real wardrobe contradiction.** Step 1 attempt 1 failed `WardrobeContinuity / namedNotWorn`:
  *"The dress was a deep green, the one that came in at the waist and fell to just below the knee — wardrobe records
  Becky's Evening Dress as a semi-formal black dress"*. The re-render is correct: *"The dress was the black one,
  semi-formal…"*. That is the D-135 acceptance criterion, observed (not inferred).
- Continuity held across steps 1-6: the same `dress` slot, step 3/4 adjustments accumulating as its detail, underwear
  unchanged.
- **Open degradation (fix proposed, not approved):** step 1's extraction re-reported the already-worn dress and underwear
  as `garment-worn` WITHOUT `assetId`, which replaces the slot record — so from step 2 the prompt loses the authored
  wardrobe prose (`A semi-formal black dress …`) and the studio's per-beat binding has no asset id to bind (this session
  generated no beats, so the studio leg is unexercised here). Fix: the fold keeps the existing `assetId` when a
  `garment-worn` for an active slot omits it, plus an extraction-prompt rule not to re-report a garment the wardrobe
  already records as worn.

**D-167 (fixed the same day).** Both halves of that fix are in: `WardrobeStateFold.SetWorn` keeps the recorded `assetId`
(and re-resolves the authored prose) when a `garment-worn` for an already-active slot omits one, while a
`garment-changed` changeover does NOT inherit; and the extraction prompt no longer asks for a `garment-worn` restating a
garment the wardrobe already records as worn in that slot. Evidence: `WardrobeStateFoldTests.ARewearWithoutAnAssetId_KeepsTheRecordedWardrobeLink`,
`AChangeoverWithoutAnAssetId_DoesNotInheritTheReplacedGarmentsLink`; wardrobe + enrichment suites 78/78. Still unexercised:
a studio beat on a new session (this one generated none).
Full suite after the fix: **7 946 total → 7 750 pass / 94 fail / 102 skipped** (previous 7 944 / 7 748 / 94) — +2 tests,
+2 passes, the same 94 failures and the same 80 distinct failing names.

**Live confirmation (session `b6253f77-0af1-44c1-b1eb-5156813b155e`, 7 steps, same day).** The wardrobe ran clean:
- step 0: Becky `dress: Evening Dress` + `underwear: Lacy Underwear`, Dean `dress: Sleek Semi Formal` — all with asset ids;
- steps 1-6: `## WHAT EVERYONE IS WEARING` in every render, presence-scoped; `You are wearing` carries the authored prose;
- step 1 attempt 1 **rejected** `WardrobeContinuity` (*"Her dress was a deep blue that went well with the evening"*) and the
  accepted render describes the black dress — the second live proof of the class;
- step 4 extraction re-reported the dress as `garment-worn` with NO assetId, and steps 5-6 still read
  `dress: her evening dress - A semi-formal black dress ... (changed for the night into her evening dress)`: D-167 holds,
  the asset and its prose survive the re-wear;
- steps 4-6 committed with `Commitment`/`Tempo` deviations (accepted-with-deviation classes), no wardrobe deviation after
  step 1;
- the studio still has 0 beats for this session, so the wardrobe-to-render binding remains the one unexercised leg.

**D-179 — the step-18 contract could not be satisfied (landed 2026-12-04).** Session `c8bc01b4` step 18 failed five
clauses; read against the journal, three were the engine contradicting itself. Evidence and fix:
- **The destination.** The plan moved the pair to `bunkie-one` while Ken stood in it (snapshot 17 `agents[husband].locationId
  = bunkie-one`; step 14 `arrived {a: husband, loc: bunkie-one}`), and the same contract carried "goes to Bunkie One" and
  "he is somewhere else in the house" (`ActFrames.cs:92`, `ContractBuilder.cs:2703`). Cause: `AffairPlacement.Score` prices
  a place by privacy + owner and penalises a nearby husband only for a `husband-wife` room, so `bunkie-one` (`owner=none`,
  privacy 90 → 100) won while `PresenceFor` computed `CoPresent` and nothing read it. Fixed by `OccupiedByHusband` +
  nullable `Choose`/`ChooseRoom` (nowhere ⇒ `presence:scene`).
- **The promise.** Two `planned` facts (steps 8 and 10) named one appointment in different words; `OpenCommitments.For`
  treated them as two open commitments and both surfaced. Fixed: one per (declarer, aimed-at), newest supersedes, after
  settlement consumption.
- **The garments.** `act.manual.her`'s mechanics says "her skirt up" while step 15 recorded the dress removed; the
  verifier checks the mechanics as a must-include. Fixed by `GarmentClauses.Neutralise` at compose time (fragment dropped,
  empty wardrobe unchanged).
- **Two of the five were the writer's**: the walk was cut, and "the length of him" is the exact euphemism the staging clause
  forbids. **One is data, not changed:** genesis recorded Dean's outfit as `article: dress`
  (`WardrobeStartResolver.DefaultArticleFor(Formal)` returns "dress" for every character), so a jacket is unrecorded and
  the `WardrobeContinuity` refusal is right for a wrong record.
- **Tests.** `AffairPlacementTests` + `OpenCommitmentsTests` + `GarmentClausesTests` 14/14 (new); Director+World 438/442
  (the 4 reds are the pre-existing Party-setup `locations: []` migration reds); orchestration 61/61;
  relocation/staging/arc/commitment 117/118 (the same empty-setup throw); prompts/verification/journal 284/284. Content
  suite 661/820 with the worktree's pre-existing reds (baseline 94 failing tests / 80 names); no failing stack names the
  changed code.
- **Orchestrator evidence.** A scripted harness step on a copy of the dev DB re-planned step 18 on the fixed build: walk
  `bunkie-one` → **`bunkie-three`**, one appointment clause instead of two, conceal clause true, committed
  `intimacy-step 3c`. The live app still runs the old build; a live night is the remaining acceptance.

**D-179 continuation — Dean's article and the echoed euphemism (landed 2026-12-04, operator "do 1 and 2").**
- **Dean's outfit.** `WardrobeStartResolver.DefaultArticleFor(hints, role)` is role-aware: a male role's fallback article
  is a his slot (`formal`/`sleepwear`/default → `trousers`, `athletic` → `shorts`) instead of `dress`; the wife's slots are
  unchanged; a role that declares no sex keeps the old fallback. `ArticleOf(item, role)` still prefers the name, then the
  prose, then the fallback, and `Resolve` passes `member.Role`. Acceptance: `WardrobeArticleByRoleTests` 5/5. **Scope:** a
  session created before this keeps its committed step-0 `article: dress`; only a new session gets `trousers`.
- **The euphemism.** `ActStaging.Clause`'s bare/undressed sentence dropped the quotable anti-example ("a drag, a seam or a
  length of him") that the writer had echoed verbatim; it is now positive only: "Name what is touching what: his cock, her
  pussy, the hand, the mouth — the body's own word for it." Acceptance:
  `ActStagingTests.TheBareClause_NamesTheBodies_WithoutAQuotableAntiExample`.
- **Suites.** State/Director/Genesis/Orchestration/Wardrobe **695/695**; the new tests **6/6**; a re-planned step 18 on a
  DB copy carries the new sentence and no "length of him", still walking to `bunkie-three` with one appointment clause.
- **Still owed:** a live night (the running app is on the old build).

**D-182 — the wife proposes her own display (landed 2026-12-04, operator: "Becky should be proposing the Display in this
situation").** `AgentPolicy.Alignment` for `OwnPleasure` gave a display a flat 0.70 while every ladder act had 0.90+; on
`9726c493` her policy therefore proposed `act.gaze` on steps 3, 4 and 5 and the manager vetoed it each time, leaving the
display to the fallback. The display now aligns `0.70 + 0.30 x exhibitionism/100` (0.70 at 0, 1.00 at 100, crossing the
ladder at the engine's HIGH edge 67); a missing dimension keeps the base. Evidence:
`AgentPolicyTests.TheExhibitionistWife_ProposesHerDisplay_OverTheLadderAct` (exh 99 -> `display.kneel` over `act.gaze`),
`TheReservedWife_ProposesTheLadderAct_OverTheDisplay` (exh 20 -> the gaze); Director + Orchestration **442/442**. One
proposal per agent is by design and the ranked-out candidates are not journaled (recorded in D-182's Open).

**D-184 — a directed re-selection dropped the ignition's effects (landed 2026-12-04).** Session `3027399c` steps 3, 4 and 7
journal `ignited: exhibitionism` / `fling` / `exhibitionism` but hold no `theme-ignited` fact; step 5 (`public-facade`)
does. Cause: `AgentDirectedSelection`'s pinned re-selection does not roll ignition, so its `IgnitionEffects` is an empty
list (not null) and `WithIgnition`'s `??` kept the empty list over the baseline's `theme-ignited`/`theme-window`, while
inheriting the report. Fixed: the merge keeps the baseline's effects when the resolved list is empty; `WithIgnition` is
internal for the test. Evidence: `DirectedSelectionIgnitionTests` 2/2; orchestration + director **444/444**.

**D-185 — the fallback can no longer play a manager-blocked beat (landed 2026-12-04).** Session `3027399c` step 5 journaled
`act.hold@privacy` (and four `@cast-exclusive`) yet committed `act.hold`: with no proposal, `AgentDirectedSelection`
returned the first pass. `ManagerBlockedIds` now collects the blocked ids and both fallback paths re-select with them
excluded; with no act surviving, `ApplyThread`'s `survivors == 0` escape hatch releases the story/world beats, and if the
re-selection has nothing either the ordinary `DRAMA-SEL-001` is thrown instead of publishing a vetoed beat. Evidence:
`DirectedSelectionIgnitionTests` 3/3; orchestration + director **445/445**. Owed: a night showing the fallback drawing a
story beat (the escape hatch has no direct test yet).

**D-187 — cast exclusivity now reads the act's band (landed 2026-12-04).** `EncounterManager.Check` vetoed every ladder act
when >2 agents were co-located (session `3027399c` step 5: `act.gaze`/`act.hand-brush`/`act.kiss`/`act.neck`
`@cast-exclusive`, all band 1-2). The condition now applies only when `IntensityBand.Max > 2`: a band 1-2 act is legal in
company (the public-facade tier), band 3+ still needs the room. Evidence:
`AgentPolicyTests.TheManager_AllowsALowBandAct_InCompany`; Director + Orchestration **446/446**. Composes with D-185: legal
acts play, illegal ones fall to a story beat.

**D-183 corrected — the other man's family maps to `escalation`, not kindless (2026-12-04).** `agenda:pursue` /
`agenda:opportunity` / `agenda:claim` are in `SceneThread.TagRules` (the AWAKENING COMPLETE rows) and map to
`escalation`; the earlier "kindless" read came from printing the tag table without its tail. The operator's ruling was
still implemented as one table edit: an exposure thread is now interruptible — `[Escalation] = [Social, Exposure]` (her
display is the offer, his pursuit the acceptance), `[Watch] = [Exposure]`, `[Conflict] = [Conceal, Exposure]`. Evidence:
`SceneThreadTests.AnExposureThread_CanBeInterruptedByAPursuit_AConfrontation_OrAWatch`, 47/47. Still open: WHY `om.pursue`
was ineligible in `9726c493` step 3 (the step's eligibility report says `eligible=0`; the failing clause is not yet
extracted).

**D-186 — the eight idle beats shipped (pack `drama-core@1.9.42`, 2026-12-04).** Added `husband.look-for-wife` (Watch),
`husband.settle-in` / `husband.drifts-off` (Social), `husband.hears-something` (Watch, `overheard`), `om.read-the-room` /
`om.follow-her` (Escalation), `ambient.time-pass` and `world.activity-moves` (world/ambient time beats). No new fact types.
Dropped as duplicates: `om.back-off` (exists), `om.wait-for-her` (`om.pursue.patient`), `world.room-shift` (`world.movement.*`).
Evidence: pack validity + mapping audit 14/14; `SceneThreadTests` 54/54 (kinds pinned); `drama-seed` inserted=8, pack
1.9.42 hash 3f32df1b…; eight rows Active v1 in `DramaCatalogEntries`. **Risk:** hand-authored — a `convert` run must gain
an `IdleStoryletConverter` first or the entries are pruned (D-156/D-164 shape).

**D-186 defect fixed — `husband.hears-something`'s CEL apostrophe (pack 1.9.43, 2026-12-04).** Session `3e77521e` died with
`DRAMA-CEL-001 expected '}' at line 1, column 75`: the `overheard` effect had `what: '... a man's voice ...'` and the raw
apostrophe closed the CEL string. The pack validator and mapping audit only regex-scan, so nothing parsed it. Fixed the
clause (pack 1.9.43, 874 entries, hash a728939c…); added `PackCelSyntaxTests`, which parses every storylet expression
(preconditions, interest, intention, effects, check propensities, outcome effects). Evidence: `PackCelSyntaxTests` 1/1;
pack validity + audit + thread 69/69; seed upgraded=1. Sessions pinned to 1.9.42 keep the broken row.
**D-219 — the finish outcome space (pack 1.9.55, 2026-12-07).** `Pull-out` reads `Acts: penetrative | Requires:
penetration` [content/drama/Vocabulary/finish-locations.md]; `FinishMoveSelector.Select` draws a tier-weighted landing
over the permitted set instead of taking the highest tier; the facial gate reads the pre-finish `sex.ejaculationIntensity`
(never `memory.lastFinishIntensity`), the dominance line and her hard limit; the resolves follow the recorded place.
Evidence: `FinishOutcomeSpaceTests` 8/8 (`PullOut_IsAPenetrationOnlyLanding`,
`ANonPenetrativeFinish_LandsOnlyOnAPlaceItsOwnFamilyLists`, `ANoCreampieLimit_TurnsThePenetrativeFinishIntoAPullOut`,
`TheBodyTheMouthAndTheFace_AreAllReachable`, `TheFacial_IsOfferedOnlyWhenTheStateAdmitsIt`,
`TheFacialGate_ReadsThePreFinishIntensity_NotTheFinishMemory`, `TheSameState_LandsDifferentPlacesAcrossDraws`,
`TheDraw_IsWeightedByTier_...`); `FinishResolvePreconditionTests` 22 cases (incl. the 16-landing resolve coverage);
`FinishMoveSelectorTests` 7/7 adapted to the draw — **37/37** in the one targeted run. Pack `drama-core@1.9.55` (874,
hash `9af79096...`); `drama-seed` `upgraded=1 skippedOperatorEdited=1 unchanged=872`, `--check` 874, `finish-locations` v2
Active. Harness round 5 (seed 110, 3 runs, 20 steps): grinding finishes land On Stomach / On Thighs / On Pussy, no
`Pull-out`, no penetration page, each with its body resolve (sessions `bba7e43b`, `8ccb497f`; run `58eabfe5` crashed on a
malformed model JSON). Round 5b (seed 120, the wife's assertiveness pinned to 40 / selfRegard 55) lands **On Ass** with
`willingness: comply` / `receptivity: Reluctant` (dominance line: his 58.96 vs 40 + 15) and On Pussy/On Stomach with
`will` — the line routes the landing on a night; a mouth landing and the facial still need a night whose open act is
manual or oral (the facial's `Acts:` list). Pre-existing reds untouched: the Drama namespace's 166 failures (the retired per-act finish files,
the prologue-locations fixture, GEN-011's Sam id, the deleted ArcRecognizer, NS-1/NS-7) — none names the finish selection.
**D-221 — the mouth and the face are not position-specific (pack 1.9.56, 2026-12-07).** Every landing's `Acts` carries
`manual, oral, penetrative, grinding` (the penetration-born `Creampie`/`In Ass`/`Pull-out` stay bound); `Requires: oral` is
gone from the mouth. The registers reach the page: `WillingRegister` uses the whole scale including `Begging` (>= 85);
`DramaStepCatalog.BuildRegister` loads `finish-control`/`finish-receptivity`; `ContractBuilder` composes "His control at the
finish (X)" and "How she takes it (Y)" from the level's own words. Evidence: `FinishOutcomeSpaceTests` 10/10 (the parity
fact, the whole-scale register fact, the contract fact), `FinishMoveSelectorTests` 7/7 (two adapted),
`FinishResolvePreconditionTests` 22/22 — **39/39** targeted. Pack `drama-core@1.9.56` (874, hash `174ec7b7...`); seed
`upgraded=2`, `--check` 874. Harness round 6 (seed 150, 3 runs, 24 steps): **In Mouth Swallow after a grinding act** in
sessions `70c80076` and `cab4b997`, each with `finishresolve.mouth.swallow`; session `4b0bfd67` landed On Thighs; the facial
was permitted in two of them but not drawn. All three failed a later step on pre-existing staging/wardrobe or disclosure
defects, not on the finish.
**D-222 — the submission landings are offered to every man; the line sets the register; she can ask (2026-12-07).** The
`Submission` flag no longer gates the offer: `On Face` (+ aliases), `In Mouth No Swallow`, `On Ass`, `Pearl Necklace` are
offered to any man; the dominance line records `comply`+Leads/Commands (taken) or `will`+Asks (given), and a `Begging`
register records `willingness: 'ask'` + `control: 'her'` (her initiative, which wins over the taken reading). Her HARD
limit stays absolute; a SOFT limit still needs the line. The contract says "Who asks for it: SHE does …" on an ask. No
pack change (`willingness`/`control` are free Text args), pack stays `drama-core@1.9.56`. Evidence:
`FinishOutcomeSpaceTests` 12/12 (`TheWifeCanAskForIt`, `TheFinishContract_SaysWhenSheAsks`, the offered-without-the-line
facts), `FinishMoveSelectorTests` 7/7, `FinishResolvePreconditionTests` 22/22 — **41/41** targeted. Acceptance: a new
session (harness opt-in; no night run).
**D-258 - three verifier/contract defects refused a correctly staged lap act (2026-12-08; session `a68df937` step 16).**
`[journal, a68df937 step:16:1]` the night's first act of a new encounter (`act.penetrative.lap`, Bunkie One) failed
`DRAMA-VER-001` 3x with: (1) `mustNotPresent "he comes"` on "If he comes back"; (2) `[Staging] mustIncludeMissing` of the
whole `Staged:` clause although the model's own evidence said "the move is rendered" (it was flagging the body naming);
(3) `mustIncludeMissing` of the relocation walk ("already in Bunkie One; no leaving, walk, or arrival"). Code fixes:
`DeterministicVerifier` treats a short pronoun+verb clause as a complete predicate (a following motion particle does not
fire; "he comes on her" still does); `ActStaging.Clauses` splits the staging so only the short `Staged: <position>` clause
is the hard `Staging` class; `RelocationClause` names "where the previous page left them"; the brief says "not a replay
of the last encounter"; a scene-opening encounter act drops `INTERACTION HISTORY`. Tests: `MustNotPhraseTests` 10/10 (5
new: `HeComesBack_IsNotTheClimax`, `HeComesToHer_IsNotTheClimax`, `HeComesAtTheEndOfItsClause_IsStillCaught`,
`HeComesOnHer_IsStillCaught`, `ANounPhrase_IsNotChangedByThePredicateRule`); `ActStagingTests` (the split fact);
`VerifierOutputParserTests.ABodyNamingMiss_IsNotPromotedToStaging`; `SceneFrameContentTests` (the new sentence + the
adapted cloth fact); the contract/prompt/orchestrator set **142/142**, the core four **53/53**. Separate reds in the same
wider run: `CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation` (close journaling) and four
`ProseContradictionRepairTests` that count scene requests through `StartsWith(SceneTemplate)` - `DramaLlmDoubles`' own
comment says the substituted scene system does not start with the template, and the must-not repair in the test still
made its two attempts; both are outside this change's path and are not claimed as passes. Pack unchanged 1.9.74; code
only. **Acceptance:** a new session's first act of a new encounter commits on attempt 1 and the page shows the walk to
the private place.

**D-262 - the display is an exchange: his answer to the display (2026-12-08).** Operator: item 2 of the facilitator
handoff - the display must get the other man's answer, one answer per display, and the display repeats per family
(D-261). New fact type `display-answered` (a=wife, b=other, what=the display family she showed, how=taken|refused) and
`om.touch` becomes the answer: its gate now reads `count(fact('displayed', {a: wife, b: other})) >
count(fact('display-answered', {a: wife, b: other}))` - it opens only while there is a display he has not answered, and a
NEW display reopens it (the per-family repeat). The `lands` outcome writes `display-answered {how: taken}` beside the
`facade-cover-touch` and the `intimacy-step 1f`; `falls-flat` writes `display-answered {how: refused}` beside the
`advance-refused` and ends the encounter. Evidence: `DisplayAnswerChainTests` 2/2 (flagged, unanswered, answered,
new-display), `OmTouchReactionTests` 6/6 (the two answer facts + the gate), the pack/display/ease/round set 34/34. Pack
**`drama-core@1.9.76`** (`3763f995...`, 876 entries), `drama-seed` `inserted=1 upgraded=1`. Known wider reds in
the same run, NOT caused by this change: `StoryletSelectorTests` 2 (the pick-is-law/band, pre-existing), the
`AgentDirectorTests` manager-veto fact (pre-existing, reproduced with the old gate), and the three
`PublicFacadeCompleteTests` fixture gaps (FakeCelState missing `ken|disposition.perceptiveness`, D-242 slice 4's own
record). **Acceptance:** a session on the republished app + 1.9.76 - the display lands, the other man answers (his hand
or a refusal), and the answer is in the journal as `display-answered`. **Open:** the refactored app republish.

## D-283 - the post-crossing state (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The first genital contact writes `sexual-contact {what}` + `crossed`, per pair, whether or not the encounter finishes | `PostCrossingFactsTests.TheWritePoint_IsTheFirstGenitalContact_NotTheRelease`, `TheContactOfACode_IsAHandAMouthOrPenetration_AndNothingElse`, `APairIsCrossedOnce_AndTheSecondManIsNot`, `TheCommit_WritesTheCrossingAtTheLandedRung`, `TheCommit_DoesNotCrossOnARungThatWasNotVerified`; night `5763a182` step 12 (oral contact + crossed) | fixed (unit + night) |
| 2 | The release moves the actors by the plan's numbers, names the man the finish named, and writes no cooldown/counter/timer | `PostCrossingFactsTests.TheRelease_MovesTheActors_ByThePlansNumbers`, `TheRelease_LeavesHerHighWhenSheDidNotCome...`, `TheRelease_MovesTheManTheFinishNamed_NotTheFirstOtherMan`, `TheRelease_IsStatsOnly...`; night `5763a182` step 20/24 deltas (her 92.90 -> 67.75; the man 55.48 -> 20.76 arousal, 30.78 -> 19.06 tension; the husband +2 attentiveness exactly) | fixed (unit + night) |
| 3 | An encounter interrupted before the release writes `unfinished` for that scene - and only when the scene had its own genital act | `PostCrossingFactsTests.AnInterruptedEncounter_LeavesOneUnfinishedForThatScene` (the interrupted case, the finished case, the no-act case, the genesis-history and gaze-only refusals) and `TheCommit_WritesUnfinished_WhenTheSceneSeparatesBeforeTheRelease` (two real commits: the act opens and crosses, the wife leaves and the scene closes unfinished); night `5763a182` step 14 `unfinished {scene: 2}`; the over-broad first version was caught on night `55779a03` scene 1 and fixed | fixed (unit + night) |
| 4 | The crossing changes the actors, not the rules: courtship x0.35, direct/invitation x1.5, nothing excluded | `CrossingUtilityShiftTests` 3/3 (all candidates stay in the report; per-pair; the neutral beat untouched); night `1906a2ac` steps 4/5/16 commit the new beats | fixed (unit + night) |
| 5 | The return plays her composure then his read; the reveal/secret are his state; the watcher family stops at a reveal | `CrossingContentTests.TheReturn_PlaysHerComposureThenHisRead`, `TheRevealAndTheSecret_AreHisState_NotAPlayerChoice`, `TheWatcherFamily_RequiresTheSecretKnowledge_AndStopsWhenHeHasRevealed`; `wife.composes` falls-flat -> `noticed`, `husband.reads` lands -> `noticed` + stance `suspects` | fixed (unit) |
| 6 | The catch writes `mutual-pretense`, which opens the pretence display | `CrossingContentTests.TheCatch_IsTheKnowledgeRegister_AndOpensThePretence`; `SituationKnowledge` derives `mutual` from the fact (its existing derivation) | fixed (unit) |
| 7 | A genesis history starts the pair already crossed, and another man in the same cast stays uncrossed | `PostCrossingFactsTests.Genesis_StartsAlreadyCrossed_ForTheHistoryManOnly`, `TheGenesisStepZero_SeedsTheCrossingAndTheScenarioLine`; night `05916abc` step 0 (`crossed`+`sexual-contact` for the old flame only) | fixed (unit + night) |
| 8 | `cheatingLine` is the scenario's story (default manual), read only by the handjob rationalisation, never by a gate | `PostCrossingFactsTests.TheCheatingLine_DefaultsToManual_AndNeverGates`, `CrossingContentTests.TheHandjobRationalisation_ReadsTheContactAndALineItDoesNotReach`; every other storylet is checked to not read it | fixed (unit); a night at line > contact is owed (the dev setup defaults to manual) |
| 9 | The pack and the broader audits are consistent with the additions | `PackValidityTests` 6/6, `PackMappingAuditTests` 8/8, `ObservabilityCatalogueTests` 3/3 (173 fact types, `mutual-pretense` interpretive), the `ConsequenceWiringTests` husband guard 15/19 | fixed (tests) |
| 10 | The seeded run could be pinned to the history preset (the harness gap) | `DramaCreateRunner.ApplyProfileAsync` now applies `--other-personality`; night `05916abc` step 0 proves it | fixed (harness) |

## D-284 - the scene that cannot end must let the pair leave (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | A facade scene whose cover admits only non-finishable acts locks the ladder (the journal: 18 `facade:no-cover`, `finish:no-permitted-move`/`unobservable`, slip `thread:escalation`, private room `scene-continuity`) | session `9e544698` step 16 eligibility + facts; the beat ledger in `artifacts/analysis/9e544698-beat-by-beat-notes.md` | observed (pre-capability) |
| 2 | The pair's relocation is the escalation continuing, not a competing thread | `content:relocation` on the four entries; `SceneThread.KindOf` -> Escalation; `EncounterRouteTests.TheRouteEntries_CarryTheTag_AndAreTheEscalationsContinuation` | fixed (unit) |
| 3 | A scene with no finish and no finishable act reserves the route; a finish/finishable act keeps the beat | `EncounterRouteTests.ASceneWithNoFinishableAct_ReservesTheRoute...`, `AFacadeWhoseCoverAdmitsNoFinishableAct...`, `AFinishableAct_KeepsTheBeat...`, `AnEligibleHisFinish_KeepsTheBeat...` | fixed (unit) |
| 4 | The manager does not block the route as `phase:not-the-encounter`; an ordinary non-act still does not serve | `EncounterRouteTests.TheRoute_ServesThePhase...`; `EncounterPhaseTests` unchanged (its 2 reds are D-195's approach expectation) | fixed (unit) |
| 5 | A live watch does not stop the pair leaving | `EncounterRouteTests.AWatchedScene_StillLetsThePairLeave` | fixed (unit) |
| 6 | The fix does not regress the selector/thread/manager paths | the targeted batch 134 passed / 8 pre-existing reds (`EncounterPhaseTests` 2, `EscalationIsNeverExcludedTests` 1, `SceneThreadTests` 3, `StoryletSelectorTests` 2, `AgentDirectorTests` 1) | verified (tests) |
| 7 | The pack and seed carry the tag | pack `drama-core@1.9.96` (876, `477625c8...`), `drama-seed` `upgraded=4` | fixed (pack) |

## D-285 - the staging must offer every position the act names (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | `act.manual.her`'s body names two positions ("on her back or braced against him"); the staging only offered the first, and the writer's bench version failed the hard Staged: clause 3 times | session `a3290526` step 9 (the failure text + the act payload) | observed |
| 2 | On a bench the manual act stages the braced variant; on a bed it keeps on-her-back | `ActStagingTests.TheManualAct_OnABench_StagesTheBracedVariantTheActNames`, `TheManualAct_OnABed_KeepsTheOnHerBackVariant` | fixed (unit) |
| 3 | The body-words clause names the act's own contact, not a generic organ list | `ActStagingTests.TheBodyWords_NameTheActsOwnContact_NotAGenericOrganList` (manual: her pussy/her clit, no his cock; penetration: his cock/her pussy; oral: his mouth/her pussy) | fixed (unit) |
| 4 | No silent contract change for a caller that does not derive the naming | the generic list remains when `ContactNaming` is null (`TheBareClause_NamesTheBodies...` still passes; `ActStagingTests` 23/23) | verified (tests) |
| 5 | The staging/prompt paths are not regressed | the batch 108 passed; the 2 failures are pre-existing (`FinishContractDirectnessTests`, `D137MoodVoiceTests.RealStep`) | verified (tests) |

## D-286 - the follow's contract is a direction, not a house chase (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The follow clause assumed a house chase while the beat moves him to her current place, and its authored "Staged:" prefix made the miss a hard Staging refusal | session `a3290526` step 22 (failure + raw verifier) and the act's `move_to(other, wife)` | observed |
| 2 | The clause is place-agnostic, direction-explicit, and not a hard staging clause | `FollowHerContractTests.TheFollowContract_IsPlaceAgnostic_AndNotAHardStagedClause` | fixed (content) |
| 3 | The effect still moves him to her and records the follow | `FollowHerContractTests.TheFollowStillMovesHimToHer_AndRecordsTheFollow` | verified (content) |
| 4 | The pack carries the change | `drama-core@1.9.97` (876, `56bdaef6...`), `drama-seed upgraded=1`, `PackValidityTests` 6/6 | fixed (pack) |
| 5 | The crossing state is live in the same session | `a3290526` step 9 `sexual-contact {what: manual}` + `crossed`, step 11 finish, step 16-17 a second encounter | verified (journal) |

## D-287 - `finishresolve.mouth.show` is the show of the swallow (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The old resolve offered swallow / spit into her hand / hold, and the page took the spit | session `a3290526` step 12 prose; the pre-fix contract | observed |
| 2 | The contract is show -> swallow -> show, with the hand-spit and the hold-back named as must-nots | `MouthShowResolveTests.TheMouthShow_IsShowSwallowShow_NotASpit` | fixed (content) |
| 3 | The beat still resolves the `In Mouth No Swallow` finish with `finish-resolved how: 'show'` | `MouthShowResolveTests.TheMouthShow_StillResolvesTheInMouthNoSwallowFinish` | verified (content) |
| 4 | The pack carries the change | `drama-core@1.9.98` (876, `528df42e...`), `drama-seed upgraded=1`, `PackValidityTests` 6/6 | fixed (pack) |

## D-288/D-289/D-290 - the assessment of session a3290526 (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | "In Mouth No Swallow" recorded `swallow: yes` because of a substring test | `a3290526` step 11 fact; `FinishMoveSelector` `Key.Contains("Swallow")` | fixed (D-288) |
| 2 | The swallow flag is false for In Mouth No Swallow and true for In Mouth Swallow | `FinishMoveSelectorTests.InMouthNoSwallow_DoesNotRecordASwallow` | verified (test) |
| 3 | The return happened but the composure/read did not: `om.follow-her` took the next beat | `a3290526` steps 13-14; `aftermath {kind:'return'}` | observed |
| 4 | The settle owns the beat before a pursuit, and the two entries carry the tag | `ReturnSettleTests` 3/3 | fixed (D-289) |
| 5 | Her orgasms were recorded (11, 33, 34, shared 36) but no `finish.her` beat ever played; every ending was his | `a3290526` facts/beats | observed (D-290 OPEN) |
| 6 | Ken's attentiveness was 15.28 at the return, below the read's 45 gate | `a3290526` state snapshot step 13; `husband.reads` precondition | observed - his read is a separate condition |
| 7 | The pack carries the settle tags | `drama-core@1.9.99` (876, `1760359f...`), `drama-seed upgraded=2`, `PackValidityTests` 6/6 | fixed (pack) |

## D-291 - the return ends the slip (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The slip was cleared only by `returned-composed`, written by a beat that can be skipped; the return at step 13 did not clear it | `a3290526` step 13 `aftermath {kind:'return'}`; `SceneSituationFacts` loop; the composure never played | observed |
| 2 | The hot-tub and bunkie scenes derived `brief` because the slip stayed live | `a3290526` scene kinds/plans 22-34; the derivation's brief precedence | observed |
| 3 | The return aftermath or the composure ends the slip; a later slip re-opens it | `D142ActSituationTests.TheReturn_EndsTheSlip_EvenWithoutTheComposure` | fixed (unit) |
| 4 | The orchestrator reads the rule from one tested place | `DramaStepOrchestrator.SceneSituationFacts` calls `ActSituationDerivation.SlipIsLive`; build 0 errors | fixed (code) |
| 5 | The D142 suite and the return/settle/pack tests stay green | 24/24 | verified (tests) |

## D-292 - the discovery chain is one-way (2026-12-09)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | Step 11 found her in the den and the extraction wrote `discovered` + `husband-stance confronts`; step 12 replayed `discovery.near-catch` ("nothing seen", Ken at the door calling) | session `6dfc7865` steps 11-12 (plans, renders, verification) | observed |
| 2 | The near-catch's precondition did not exclude `discovered` | the entry's precondition before the fix; the chain of `someone-notices`/`evidence-appears` | observed |
| 3 | The near-catch is now ineligible after the discovery; the first two chain members were already one-way | `DiscoveryChainTests` 2/2 (eligible without, ineligible with, `preconditions`; the chain strings) | fixed (content) |
| 4 | The pack carries the change | `drama-core@1.9.100` (876, `2a00f40a...`), `drama-seed upgraded=1`, `PackValidityTests` 6/6 | fixed (pack) |
| 5 | The class remains | the `husband.look-for-wife` mustInclude "he comes upon her" vs its mustNot "a discovery of the affair"; the discovery-without-an-act knowledge state | OPEN (discussion doc F5) |

## D-297 - mutual oral was staged one-way; the conceal frame assumed a room (2026-12-10)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | Step 18 of `b7ed8b7b` failed after 3 attempts on `[Staging]` "seated and braced …, him in front of her between her knees" while the act's body says "both of them on their sides" | session `b7ed8b7b` step 18 plan (both positions' contracts), verification records, `act.oral.mutual` payload | observed |
| 2 | The table chose a one-way position for a mutual act because the filter read only the family "oral" | `ActStaging.Select` before the fix; `FrameBands.Positions` (`Seated Braced`/`Face-Sitting` list oral, `69` is mutual) | observed |
| 3 | 6a now stages `69 (Mutual Oral)`; 5b gets no staging line rather than a receiving position | `ActStagingTests.TheMutualOralAct_IsStagedMutual_NotInAOneWayPosition`, `TheOralOnHim_IsNotStagedInAReceivingPosition` | fixed (unit) |
| 4 | The conceal clause is place-agnostic (no "room she is in") | `SceneFrameContentTests.TheConcealFrame_IsPlaceAgnostic_NotBoundToARoom` | fixed (unit) |
| 5 | The table pin covers the pack's 25 finish positions and allows a staging-only row only with codes | `SceneFrameContentTests.FramePositions_EveryPackFinishPositionHasASurfaceReading_AndTheActsMatchThePack`; `FrameBands.Positions` 26 rows (25 finish + `Seated Braced`) | fixed (test) |
| 6 | The staging/contract/prompt paths are not regressed | the batch **179 passed / 0 failed**; build 0 errors | verified (tests) |
| 7 | The step's contract now stages mutual oral; a retry is the acceptance | the plan's place has `floor`, so `69` is hostable; the conceal clause no longer names a room | pending (night) |

## D-298 - the finish-pending place override moved a world beat off its own place (2026-12-10)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | Step 8 of `6b17084d` failed `DRAMA-CFG-002` because its only engine position (`guest-1`) was not at the scene location | the failure message; `drama-state` head 7 (wife/other/husband at `game-room`, `guest-1` at `living-room`); the `DramaContractIssued` event for `guest-1` | observed |
| 2 | The scene kind was facade, the budget was spent and the finish was pending but unpromoted | `DramaBudgetSpent` event (`actKind facade`, `actBudget 2`, `actsLanded 2`, `finishPromoted false`); the eligibility report's `finish:no-permitted-move` | observed |
| 3 | The finish-place override moved the selected world beat to the wife's game room | the pre-fix `DramaStepOrchestrator` override ran on `finishPending` alone; the world beat is `world.misses-the-couple` bound to `guest-1` | observed |
| 4 | The override now applies only to a `finish`-tagged beat; a world beat keeps its own place | `FinishBeatPlaceTests.OnlyAFinishBeat_TakesTheFinishOverridesPlace` | fixed (unit) |
| 5 | The prose-presence exemption is likewise finish-only | the gate at the prose gate's `ignoreProsePresenceMoves` argument; orchestrator batch 21/21 | fixed (code) |
| 6 | The orchestrator/finish/scene-loop paths stay green | `DramaStepOrchestratorTests` + `FinishReservationTests` + `SceneLoopTests` **21/21**; build 0 errors | verified (tests) |
| 7 | The retry is the acceptance | republish, retry step 8: the guest notices the couple in the living room, no `DRAMA-CFG-002` | pending (night) |

## D-299 - a scene kind's act budget counted another kind's acts (2026-12-10)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The two acts at steps 4/5 landed under the `Open` kind, not `Facade` | steps 4/5 plans (`SituationKind Open`, budget 0); steps 4/5 `intimacy-step` facts (`act.gaze` 1a, `act.bare-skin` 2a, `scene:1`) | observed |
| 2 | The facade kind first appears at step 7 and its act budget was already reported spent | step 7 plan (`Facade`, budget 2); step 8 `DramaBudgetSpent` (`actsLanded 2`, `FinishPending true`) | observed |
| 3 | `SceneBudget` counted every `intimacy-step` in the scene, not the current kind's acts | the pre-fix count loop (`scene == scene.Encounter.Number`, no kind) | observed |
| 4 | The count is now kind-aware; a step with no recorded kind keeps the old count | `SceneActBudgetTests.AFacadeBudget_DoesNotSpendTheOpenKindsActs` | fixed (unit) |
| 5 | The place override stays finish-only (D-298) | `FinishBeatPlaceTests.OnlyAFinishBeat_TakesTheFinishOverridesPlace` | fixed (unit) |
| 6 | The orchestrator/finish/scene-loop paths stay green | the batch **23/23**; build 0 errors | verified (tests) |
| 7 | The retry is the acceptance | republish, retry step 8: no false finish, the living room beat renders | pending (night) |

## D-313 - the watcher contract names the bound husband (2026-12-10)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | Step 11's watcher contract used "he" and never named the bound husband | session `6b17084d` step 11 plan, both positions' must-include; the storylet's `Contract.MustInclude` | observed |
| 2 | The page gave the watch to Marcus (background) and sent Ken to the hall | step 11 scene/summary; Ken's private; the `moved {Ken, hallway}` fact | observed |
| 3 | The engine recorded the watcher as Ken anyway | `concealed {agent: Ken, cover: dark}` (Engine), `thread-start watch`; step 11 passed verification | observed |
| 4 | The husband's position now names the bound husband and forbids the background substitute | `ContractBuilderTests.AHusbandWatcher_NamesTheBoundHusband_AndForbidsABackgroundSubstitute` | fixed (unit) |
| 5 | The wife/other positions do not receive the naming clause | the same test (the wife's must-include does not name the watcher) | verified (unit) |
| 6 | The contract builder class stays green | `ContractBuilderTests` **47/47**; build 0 errors | verified (tests) |
| 7 | A new session with the watcher and a background guest is the acceptance | the page stages Ken hidden and watching; the `concealed` fact and the page agree | pending (night) |

## D-314 - the stop-at-act prose finish is recorded when the extractor misses it (2026-12-10)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | Step 12's scene says "He finished inside her" on a stop-at-act beat | step 12 committed scene; the plan's must-not "Do NOT write his orgasm"; the final verifier `{"violations":[]}` | observed |
| 2 | The extraction returned no finish; the facts have no finish | step 12 extraction response (only moved/husband-neglect-felt); the facts (`intimacy-step 8f`, `act-in-progress 8f`) | observed |
| 3 | A completed his-inside-her prose finish on a penetrative stop-at-act beat is now recovered as a finish fact | `ProseFinishScanTests.ACompletedHisFinishInsideHer_IsRecoveredAsANonTerminalFinish` | fixed (unit) |
| 4 | Hypotheticals, other places, other families and missing bindings do not scan | `ProseFinishScanTests.Hypotheticals_OtherPlaces_AndOtherFamilies_DoNotScan` | fixed (unit) |
| 5 | The ladder path stamps it in-act and journals the ladderClimax deviation | the existing `FinishTerminal`/ladder path (unchanged) receives the scanned fact; the wire is in `RunProseGateAsync` | fixed (code) |
| 6 | The scan/non-terminal/orchestrator paths stay green | `ProseFinishScanTests` + `NonTerminalFinishTests` + `DramaStepOrchestratorTests` **17/17**; build 0 errors | verified (tests) |
| 7 | A new session with a stop-at-act penetrative beat whose scene says "He finished inside her" | the `finish` fact commits `in-act: 1`, the `ladderClimax` deviation is journaled, the act stays open | pending (night) |

## D-315 - the watcher husband path (first slice, 2026-12-11)

| # | claim | evidence | status |
|---|---|---|---|
| 1 | The watcher is left behind by the pair's private relocation: `concealed(Ken)` in the hallway, the pair in the garden, so `WatcherPass.Witnesses` (co-location) sees no witness and no `watch-response`/`watch.*` ever plays | session `6b17084d` steps 11-14; `drama-state`/facts (`concealed {Ken}`, `moved {Ken, hallway}`, no `watch-response`); `WatcherPass.Witnesses` requires co-location | observed |
| 2 | The follow is only eligible after the pair move, and the finish reservation used to exclude it, so it played after the finish | the `conceal.watcher.follow` precondition (`hidden`, `not together`); the old `ApplyFinishReservation` order; step 14 | observed |
| 3 | The follow now reserves the beat before the finish and the finish waits one beat | `WatcherFollowReservationTests.AFollowEligibleAfterThePairsMove_ReservesTheBeatBeforeTheFinish`; the follow's salience floor | fixed (unit) |
| 4 | The watcher lane survives the pair's escalation/conflict thread (D-241 in both directions) | `WatcherFollowReservationTests.AFollowEligibleAfterThePairsMove_IsNotExcludedByTheEscalationThread`; `SceneThread.IsWatcherLane` | fixed (unit) |
| 5 | All six `conceal.watcher.*` contracts name the bound husband and forbid the background substitute | `WatcherContractTests` 6/6 (`take`, `take.reluctant`, `take.predatory`, `follow`, `follow.ashamed`, `follow.hunting`) | fixed (unit) |
| 6 | A `husband-stance` fact about another man is discarded, not committed as the husband's | `HusbandStanceBindingTests` 2/2; `RunProseGateAsync` wiring | fixed (unit) |
| 7 | The selector/thread/finish and orchestrator/S4/finish paths stay green | **44/44**; the wider selector batch **130/124 passed**, the 6 reds pre-existing (`SceneThreadTests` 3, `StoryletSelectorTests` 2, the known 1) | verified (tests) |
| 8 | The full watcher path (follow -> witness -> `watch-response` -> `watch.*` while the ladder continues) is the acceptance | a new session on the republished build; the watcher is co-located, witnessed, a `watch-response` is written and a `watch.*` beat renders | pending (night) |
| 9 | A `watch-response` fact on the head step reserves the matching `watch.*` beat before the pair's next act/finish (one-shot) | `WatcherResponseReservationTests.APendingWatchResponse_ReservesTheResponseBeatBeforeTheFinish`; `StoryletSelector.ApplyWatchResponseReservation`; `SelectionRequest.WatchResponsePending` | fixed (unit) |
| 10 | The orchestrator sets the flag only for the step after the response fact | `DramaStepOrchestrator` (`WatcherPass.ResponseFactType` at `journal.StepIndex - 1`); the watcher/finish/S4/orchestrator batch 66/66 | fixed (code) |
| 11 | A prose `discovered`/`found-out` fact violates the watcher's "a discovery of the affair" by FACT FAMILY even when its evidence is only the sighting | `FactReconcilerTests.AProseDiscoveredFact_ViolatesTheWatchersMustNot_EvenWhenTheEvidenceIsOnlyTheSighting`; `MustNotFactFamilies`; `FactReconciler.ViolatedMustNotClause` | fixed (unit) |
| 12 | A close recap that says "Ken walked in on…" is discarded when the beat forbids a discovery, and the next beat's scene memory never receives it; `watch.confront`'s own discovery is exempt | `SummaryGuardTests` 4/4; `SummaryGuard.Forbidden`; `DramaStepOrchestrator` close path (`summary:forbidden-discovery`) | fixed (unit + code) |
| 13 | A concealed-watcher scene that stages the discovery in the writer's own sighting words ("stopped cold", "walked in on") draws the `mustNotPresent` violation; the `watch.confront` qualified clause does not | `DeterministicVerifierTests.AConcealedWatcherSceneThatStoppedColdAtTheSight_IsAMustNotDiscoveryViolation` + the confront negative; `DiscoveryProse`; the verifier/reconciler batch 53/53 | fixed (unit) |
| 14 | If both the follow and a fresh `watch-response` are pending, the follow takes the beat and the response waits; after the follow the response takes the next beat | `WatcherFollowReservationTests.WhenTheFollowIsEligible_TheFollowTakesTheBeat_AndTheResponseWaits` + `AfterTheFollow_ThePendingResponseTakesTheNextBeat`; `WatcherFollowReservationTests` 4/4 | fixed (unit) |
| 15 | The follow's contract and the arrival clause are place-agnostic (the pair may be in the garden), and the location check accepts the movement's departure without a `locationDrift`; the `52b3225c` step-17 garden follow becomes viable | `DeterministicVerifierTests.AMovementBeat_MayOpenAtItsDeparture_WithoutALocationDrift`; `DeterministicVerifyRequest.DepartureLocationIds`; `ContractBuilder.ArrivalClause`; `conceal.watcher.follow*.md`; verifier/reconciler/contract batch **54/54** | fixed (unit) |
| 16 | A watcher-only beat does not carry another man's pending appointment; a Removed-shown-worn claim whose quoted prose does not name the removed garment is dropped | `WardrobeContinuityPromptTests.ARemovedShownWornClaim_TheProseDoesNotCorroborate_IsDropped`; the orchestrator's promiser-renders guard; `WardrobeContinuityPromptTests` 6/6; the commitment/orchestrator batch 34/35 (the 1 red is the known `ConcurrentArenasTests` no-private-room) | fixed (unit) |
| 17 | Two concurrent `PlayStepAsync` calls on one session serialize and produce two distinct consecutive steps (no duplicate-insert `DRAMA-STEPS` unique crash) | `DramaStepOrchestratorTests.TwoConcurrentPlaySteps_AreSerialized_AndDoNotDuplicateTheStep`; the `WithSessionStepGateAsync` gate; `DramaStepOrchestratorTests` **13/13** | fixed (unit + code) |
| 18 | The page's opening place is the **first named place** (not any label in the first 320 chars), with the plan's alias ("living room" = "Living and Dining Room"); a background/approach mention is not a drift; the display's stop is one reaction line/look, no bottle/flirt exchange; pack `1.9.109` | `DeterministicVerifierTests` **27/27** (the step-3 scene → no drift; a page opening "The kitchen…" → drift; the alias → no drift); `pack-manifest --version 1.9.109`; `drama-seed --check` 877 entries; the seeded `DramaCatalogEntries.display.kneel` 1.9.109 | fixed (unit + content) |

## 2026-12-13 - the watcher night (D-337..D-351)

| item | claim | proof | status |
|---|---|---|---|
| D-337 | The page's rung is the record: a prose `intimacy-step` above the plan's is kept, the chain advances, the deviation journals `DRAMA-EXT-015 proseRung` | extraction/rung/reconciliation **125 passed, 1 skipped** | fixed (unit); night pending |
| D-338 | A prose movement may not walk a principal out of the staged place (`DRAMA-PLACE-002`); off-stage departures and background agents untouched | `PairPlacementIntegrityTests` 4 | fixed (unit) |
| D-339 | The watcher's vantage is a `vantage` fact, written by take/trail and stated first in the POV contract | `WatcherPovContractTests.TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`; trail/pack 24/24 | fixed (unit) |
| D-340 | `together` = co-location AND mutual perception; a dyad under its own cover still perceives itself | `TogetherConcealmentTests` 3; concealment/presence/CEL batch (known pre-existing reds only) | fixed (unit) |
| D-341 | A clause asking for the body's own words attaches `EuphemismProhibition` to the contract | `EuphemismProhibitionTests` 2; contract builder 49/49 | fixed (unit) |
| D-343 | The scene's contract states its place (stationary: opens and stays; movement: the move ends there) | `ScenePlaceClauseTests` 2 | fixed (unit) |
| D-344 | Content names the destination with `{place}`; a placeholder on a beat with no label is `DRAMA-CFG-002` | `ScenePlaceClauseTests` 4 | fixed (unit) |
| D-345 | The drift scan reads the first sentence outside quotes (the 125-drift audit) | `DeterministicVerifierTests` 39/39 | fixed (unit) |
| D-346 | A movement beat is not judged by its opening place; the departure list includes the storylet's own movers | `DeterministicVerifierTests.AMovementBeat_IsNotJudgedByItsOpeningPlace`; 40/40 | fixed (unit) |
| D-347 | A watcher move moves the watcher: per-agent movers; the follow family names its destination | `PairPlacementIntegrityTests` 5; verifier 40/40 | fixed (unit) |
| D-348 | The scene prompt prints the garment's authored description (the wardrobe check's own fact) | `TheSceneWardrobe_PrintsTheGarmentsAuthoredDescription`; prompts 26/26 | fixed (unit) |
| D-349 | The follow's catch-up gate is the PLACE (`colocated`), not visibility: the family fires once, not every beat | `AConcealedHusbandAtHerPlace_IsStillCoLocated`; `PackCelSyntaxTests`; CEL/verifier/pack 50/50 | fixed (unit); the operator's night caught the repetition first |
| D-350 | The conceal-watcher family renders his covert prose: the husband's position is `WatcherPov` + covert target | `AConcealWatcherFamilyBeat_RendersTheWatchersCovertProse`; watcher batch 28/28 | fixed (unit) |
| D-351 | `sees` is one-way perception (the D-340 consumer audit): the concealed husband sees the pair, the pair cannot see him | `SeesIsOneWay_TheConcealedHusbandSeesHer_AndSheDoesNotSeeHim`; CEL/verifier/watcher 61/61 | fixed (unit) |

**Acceptance for all of the above:** one new session on the republished build - the acts open the scene, the watcher follows once and renders his covert, no display or "hears something" interleaves, and the pair stay in the staged room.
| D-355 | A storylet whose must-include is under 15 words cannot ship unless it is on the known-fragment debt list; the list equals the detected set | `PackFragmentContractTests.NoNewStorylet_MayShipAFragmentContract` (1/1, fails on a new fragment); debt 54 | fixed (build guard) |
| 19 | The D-135 garment gate grounds the article/descriptive garment in the reader-visible paragraph; a pronoun-quoted dress/underwear removal commits; the following beat folds it Removed; the earring claim still rejected | `DramaExtractionClientTests` **21/21** (the pronoun dress; the pronoun underwear + `garment:panties`; the earring negative); the `garment-removed`/`garment-adjusted` FactTypes with `garment`; `pack-manifest --version 1.9.127`; `drama-seed --check` 878; seed upgraded=2 | fixed (unit + content) |

## 2026-12-14 - D-374 dynamic/lateral ladder + D-375 watcher sightline

| item | claim | proof | status |
|---|---|---|---|
| D-374 | Same band is lateral; higher band legal under D-226; lower band refused; the authored top rung `8g` promotes the finish even with budget left | `LadderPolicyTests` (lateral oral/penetrative, higher, lower, top rung); `SceneActBudgetTests.ATopRung_PromotesTheFinish_EvenWhenTheBudgetHasUnitsLeft`; `EscalationIsNeverExcludedTests.AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes` (real content) | fixed (unit + content) |
| D-374 | A concealed watcher does not block the terminal finish; a visible third party still does | `FinishWillingGateTests` (concealed watcher allowed, visible observer blocked); `finish_unobservable` CEL | fixed (unit + content) |
| D-375 | The shared scene is event continuity, not sensory evidence for the watcher; the hidden vantage alone bounds sight/hearing | `DramaPromptBuilderTests.TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`; `TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`; the two ordinary-position negatives; `WatcherPovContractTests.TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`; `DeterministicVerifierTests.AWatcherCovert_UnderItsFloor_IsAStyleDeviation` | fixed (unit) |
| D-374/D-375 | Combined targeted union, excluding the pre-existing ALiveThemeReservation baseline | build 0 errors; **145 passed / 0 failed**; full union 145/1 (the baseline) | verified (tests + baseline reported); night/republish owed |

## 2026-12-14 - D-376 watcher finish/resolve POV and release timing

| item | claim | proof | status |
|---|---|---|---|
| D-376 | The watcher gets a POV on the terminal finish and the resolve, but not `finishresolve.return` | `WatcherPovTests.ARealFinishRenderer_IsAnEncounterBeat_EvenThoughTheEngineWritesTheFinishFact`; `AFinishResolveBeat_IsAnEncounterBeat_ButTheReturnBeatIsNot` | fixed (unit) |
| D-376 | The finish step does not release the watcher; the resolve step prepares the return | `WatcherReturnTests.TheFinishStep_DoesNotReleaseTheWatcher_BeforeTheResolve`, `TheResolveStep_DoesNotReleaseHim_UntilTheRenderedReturn`; `StateCommitterTests` finish/resolve lifecycle cases | fixed (unit; release moved to rendered return by D-378) |
| D-376 | Her in-act finish cannot release; no-sighting skip stays | `WatcherReturnTests.AnInActFinish_WithoutATerminalFinishOrResolve_DoesNotReturn`, `WithoutASightingTheEngineDoesNotInventAPlace` | fixed (unit) |
| D-376 | Targeted lifecycle union | **89 passed / 0 failed / 1 pre-existing skip**; broader **187 passed / 1 failed / 1 skip** (known `ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline) | verified (tests + baseline reported); night/republish owed |

## D-378 - the watcher return is a rendered beat and the husband knows it (2026-12-15)

**Journal.** `a0ea005b` step 15 `finishresolve.pussy.hold` writes `finish-resolved {how: hold}` and `concealed
{cover:none}`; step 16 `finishresolve.return` contains only wife + husband Scene positions and starts with Ken already
on the living-room couch. The step-16 plan includes `He knows what she was doing ... he saw her do it` and
`What he has already watched tonight ...`, but the nine stored render requests for that step contain neither clause.
The husband private reads "like I've walked in on something I wasn't meant to see", not deliberate concealment. The
watched list ends `finish.him; finishresolve.pussy.hold`, so the finish/resolve memory is only ids. [journal]

**Fix.** `WatcherReturn.AwaitingReturn` (terminal finish, same-step scene-close, resolve, concealment, no marker)
feeds `WatcherReturnPending`; the selector reserves `conceal.watcher.return`, and `FinishReturnPending` is held false
until its `watcher-returned` marker. The storylet relocates only the husband to the wife's latest `seen` place and the
release requires the marker. `PrivateDirectives` carries the husband's knowledge/memory/pretence independently of
D-179; `FinishMemory` feeds both return privates from the same finish/resolve facts; `WatchedActsFor` stops turning
finish/resolve ids into acts. [code]

**Verification.** Build **0 errors**. Targeted union **113 passed / 0 failed / 1 pre-existing skip**, including:
`WatcherReturnTests` 7/7; `ReturnSettleTests` (pending vs marker ordering); `StateCommitterTests`
`TheResolveStep_WaitsForTheRenderedWatcherReturn` and the no-sighting case; `WatcherPovContractTests`;
`DramaPromptBuilderTests`; watcher/POV/content tests. Pack manifest **880 entries**, `drama-core@1.9.128`, hash
`41ad41179cdb0ec620ff666f49055f95010ec5d863a833de61d11778c98a70fe`. No seed, publish/restart, harness, or new
session. Acceptance is a fresh non-harness session: rendered watcher return between resolve and return, then both
privates knowing the same finish/residue. [test]

**Current rebuilt result (2026-12-15, supersedes the earlier 113 figure above).** A `--no-build` run had used stale
test binaries after `ReturnSettleTests` changed. After building the test assembly, the D-378 core filter is
**91 passed / 0 failed / 1 pre-existing skip** and the extended watcher/finish filter is **107 passed / 0 failed**.
`WatcherContractTests` had a separate stale-fixture issue: the follow contracts use `{place}`, so its builder now
supplies `SceneLocationLabel: "Garden"`. The follow suite is 6/6 in the rebuilt extended run. [test]

**Final targeted run after the last placement/content assertions (same D-378 scope).** `ReturnSettleTests` now also
proves the selected return starts in `DramaFixtures.Garden`, resolves `SceneLocationId = living-room`, and carries
`ArrivedAgentIds = [husband]` only. The historical `TheWatcherReturnContentCarriesOneMarker_NotASecondActOrResolve`
assertion from the earlier pass no longer exists in the current test tree and is **not** part of the 91/107 proof.
The Web build is **0 errors**. Pack hash is
`41ad41179cdb0ec620ff666f49055f95010ec5d863a833de61d11778c98a70fe`. [test/code]
| 20 | A background/modifier place ("the deck light", "the party in the living room", "the light from the deck") is not the page's opening place; the 2x act family names its own contact (2a/2b/2d) and the undress's 2b early-return carries it | `DeterministicVerifierTests` (the deck light, the deck-open drift, the party room; 67/68 with the pre-existing private-text red); `ActStagingTests.TheBodyWords_NameTheActsOwnContact_NotAGenericOrganList` (the 2b clause); `BeatLocationTests` are pre-existing reds (D-319 + the newer contract clauses) | fixed (unit + code) |
| 21 | A direction/preposition word in a multiword location label ("Across" from "Across the Hall") is not a probe; the ordinary "sat across from each other" is not the opening place; the full label still probes | Tests added in `DeterministicVerifierTests` (`ADirectionWordInALocationLabel_IsNotAProbe`, `APageThatOpensAcrossTheHall_IsStillADrift`); Domain/Web build 0 errors; **the test project does not compile** (`SceneActBudgetTests.cs:254` `DramaStepCatalog` missing the required `Locations` argument — pre-existing), so the new tests have not run | fixed (code; test run blocked) |
| 22 | The recorded wardrobe is a baseline, not an allow-list: a new garment the actor introduces (swim trunks at the tub) is recorded as garment-worn, not namedNotWorn; a recorded wear replaced by different clothes with no shown/logical explanation is a wardrobeStateRegression and the D-239 removal filter keeps it | Prompt/filter/extraction tests added (`WardrobeContinuityPromptTests` +2; `DramaExtractionClientTests` new garment); Domain/Web build 0 errors; **test project does not compile** (`SceneActBudgetTests.cs:254` `DramaStepCatalog` missing `Locations` — pre-existing), so the new tests have not run | fixed (code; test run blocked) |

## 2026-12-15 - Display Slice 1 (D-383): display witness, sealed audience, retired `alone`

**Implemented.** The 19 display rows now split 16 optional-husband / 3 knowledge-husband; `DisplayWitness` resolves an openly nearby husband and writes `display-response` + bounded affect (`hides-knows` on pretence); `DisplayRisk` reads only `BelievedPresenceBuilder` + the known husband personality; `DisplayAudience`/`display_safe_audience` is the display-only explicit-nudity bound; `SoftAlone`/`EncounterManager.Alone` are removed; the panel separates the original pick, played storylet and route reason. Pack `drama-core@1.9.133` (894 entries, hash `79e9051b...`). No publish/reseed/harness/new session.

**Targeted tests.**

- `dotnet test DreamGenClone.Tests --filter "FullyQualifiedName~Display"`: **99 passed / 2 failed / 0 skipped**. The two reds are pre-existing and outside this change: `DisplayAnswerTests.TheLadder_AllowsADisplayAnswerFromAnyLowerAnchor...` (`LadderPolicy.Deny("1c", ["2c"])` returns `ladder:down`) and `ConcurrentArenasTests.WithACastThatCanDisplay...` (the prologue opens at `hallway`, which the fixture's scenario does not declare).
- `dotnet test DreamGenClone.Tests --filter "FullyQualifiedName~AgentPolicyTests|...AgentDirectorTests|...EncounterPhaseTests|...PackValidityTests|...DramaSessionInspectorDirectorPanelTests"`: **38 passed / 6 failed / 0 skipped**. The six reds are pre-existing stale expectations: the manager hard-veto tests (`AgentPolicyTests.TheManager_VetoesAPublicAct_ButAllowsTheSlipAway`, `.TheManager_AllowsALowBandAct_InCompany`), the non-act serving tests (`EncounterPhaseTests.ANonAct_DoesNotServe_WhenAnActIsLegal_AndDoesWhenNoActIs`, `.TheManager_ReportsThePropositionAsNotServing_WhenTheActIsLegal`), `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`, and `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`. Their assertions predate the D-186 soft-unmet / D-017 approach-serving behavior.
- New `DisplayRiskTests`, `DisplayAudienceTests`, `DisplayExposureSeparationTests`, `DisplaySightlineTests`, `DisplayPerceptionDecisionTests`; updated `DisplayContentTests`, `DisplayEaseTests`, `ExhibitionismCompleteTests`, `ComposedPromptMatrixTests`, `EntryActReachabilityTests`, `DirectedSelectionIgnitionTests`, `DramaSessionInspectorDirectorPanelTests`. The targeted display filter includes all of these.

**Build.** Domain/Infrastructure/Web build **0 errors** after the changes. No full suite run.

**Extra orchestrator check.** `dotnet test DreamGenClone.Tests --no-build --filter "FullyQualifiedName~DramaStepOrchestratorTests"`: **12 passed / 1 failed**. The red is pre-existing and unrelated to the display slice: `PlayStep_ExtractionWithOneInvalidFact_CommitsTheRestAndJournalsTheDiscard` expects a `saw` fact to commit, but `content/drama/FactType/saw.md` does not exist in this pack. No display/encounter-exposure code is involved in that test's failing assertion.

## 2026-12-15 - Display Slice 2 (D-385): encounter exposure metadata, live gate, actor risk; PARTIAL

**Implemented (source/content/tests, no publish/reseed).** `Storylet.exposureTier`/`publicContact` on every encounter
act and forbidden on `display.*`/non-encounter rows; one `ActExposure` reader; `ExposureContextReader` (place, environment
via `SceneBriefBuilder.SelectEnvironment`, clock/traffic, visible occupancy, `WalkIn` + existing `Facilities` `"lock"`,
cover/concealment, pair/frame); `ExposureRisk` (wife willingness + bounded state/other-man + believed husband and known
personality; `SituationKnowledge.Open` only; secret stance not read); `ExposurePolicy.Evaluate` (place/actor/visible/entry/
traffic ceilings + frame floor; `display.*` excluded); required `EngineSettings.exposureRisk` schema/editor with the
operator-approved values; `ExposureRoutePlanner` wired for the selected exposure-blocked act on the agent-directed path.
Pack `drama-core@1.9.134` (894 entries, hash
`88a5a55e821a93d1219da6f9229ddea3e15f12205c43e2b7b9d81a830bd9ac2f`). **Pending:** D-189 manager-unmet route and
`RoutingCandidateOrNull`/`IsRoutingBeat`, S2/D-284 caller migration, `NoUndressBand`/`SoftPrivacy`/`SoftCast` retirement,
full `SceneBriefBuilder` context consumption. Slice 2 is PARTIAL, not night-proven.

**Targeted tests.**
- Exposure core (`ExposureRiskTests|ExposureRoutePlannerTests|ExposureStateTests|EncounterExposureMetadataTests|DisplayExposureSeparationTests|ExposureEditorDescriptorTests`): **35 passed / 0 failed**.
- Pack + display (`PackValidityTests|Display`): **106 passed / 2 pre-existing reds / 0 skipped** (108 total). The two reds are the D-383 pre-existing `DisplayAnswerTests.TheLadder...` and `ConcurrentArenasTests.WithACastThatCanDisplay...`.
- `DramaStepOrchestratorTests`: **12 passed / 1 pre-existing red** (13) — the missing `saw` FactType.
- Manager/phase/ignition/panel filter (`AgentPolicyTests|AgentDirectorTests|EncounterPhaseTests|DirectedSelectionIgnitionTests|DramaSessionInspectorDirectorPanelTests`): **40 passed / 6 pre-existing reds** (46) — the same stale expectations recorded under D-383; the panel route reason now also covers the planner note (`Panel_ShowsThePlannerRouteReason_WhenTheManagerUnmetListIsEmpty`).
- `PayloadSchemaValidatorTests|ExposureEditorDescriptorTests`: **62 passed / 0 failed**.
- Domain/Infrastructure/Web builds: **0 errors**. No full suite.

**Pre-existing/unrelated reds observed in wider filters (not this change).** `PurposeBuiltEditorWiringTests` 5 reds at the
pre-existing missing `ArcRecognizer` descriptor; `CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation`
verification prose. The new `ExposureEditorDescriptorTests` proves the `exposureRisk` EngineSettings descriptor field
independently.

## 2026-12-15 - Display Slice 2 completion + D-386 facade budget loop

**Slice 2 completion.** D-189 manager-unmet routing, `RoutingCandidateOrNull`, `IsRoutingBeat`, `NoUndressBand`,
`SoftPrivacy` and `SoftCast` are retired; S2/D-284 call the shared `ExposureRoutePlanner`; `SceneBriefBuilder` consumes
the live `ExposureContext`; the panel reads the planner route note. No publish/reseed.

**D-386 (session `64fcc280`).** [journal] Steps 3-18 loop `act.gaze`/`act.grind.through-cloth`; step 19 plan has
`actKind=facade`, `actBudget=2`, `finishAllowed=true`, `beatsRemaining=0`; step 19 `EligibilityJson` has only the clothed
1g eligible, `act.gaze` `ladder:repeat`, high acts `fact:cover`/`location(wife).privacy`, low acts
`budget:must-end-finishable`, and all relocation producers `encounter:the-open-act-owns-the-beat`. [code]
`SceneExitRouteNeeded` is shared; `ApplyLadderOwnsTheOpenAct` preserves the `content:relocation` producers when the scene
needs D-284's route; no move catalog means no D-284 route. [code]

**Targeted tests after completion.**
- Exposure/schema/editor filter: **96 passed / 0 failed**.
- `SceneBrief|SceneFrame`: **94 passed / 0 failed**.
- Manager/facade/private/route/ignition/brief filter: **141 passed / 1 pre-existing red** (142).
- `DramaStepOrchestratorTests|PackValidityTests|Display`: **118 passed / 3 pre-existing reds** (121).
- Manager/phase/ignition/panel filter: **42 passed / 4 pre-existing reds** (46).
- `EncounterRouteTests` **9/9** (including the new spent-budget clothed-act loop regression); `PrivateRouteTests|EncounterRouteTests` **17/17**.
- Domain/Infrastructure/Web builds **0 errors**. No full suite.

**Pre-existing reds:** display ladder/prologue two; missing `saw` FactType; `AgentPolicyTests.TheOtherMan...`; the two
`EncounterPhaseTests` non-act/proposition expectations; `AgentDirectorTests.TheDirector_DoesNotPropose...`. The two
manager soft-unmet tests were updated for the D-385 retirement.

**Status.** D-385 is implemented in source/content/tests; D-386 is fixed in source. Both need a fresh non-harness session
after publish/reseed; the existing session `64fcc280` is evidence, not the test bed. No publish/restart/reseed/harness/new
session was run.

## 2026-12-15 - D-387: the writer SELF no longer prints the selector's storylet-intention table

**Evidence [journal: 1e56d413-5ff9-46ff-9032-90eddc425299 step 1 render call].** Request length 23,632; `Intentions:`
begins at 11,196. [code: `DramaPromptBuilder.SelfBody`] The selector and journal already read/journal the snapshot; the
writer was its only model-facing renderer.

**Change.** Removed the `Intentions:` block from `SelfBody`; the snapshot remains on the actor and in the journal; the
writer keeps Desires/Fantasies/Attractions/state/limits/self-description. No replacement storylet list; the top-intention
plain-language line is not added. The 11,000 SELF budget is unchanged. [code]

**Tests.** `DramaPromptBuilderTests` **34 passed / 0 failed**, including the new
`Build_SelfSection_DoesNotCarryTheSelectorsStoryletIntentionsTable` (view retains two intentions; writer SELF contains no
`Intentions:`, storylet id, agenda tag or strength). Web build **0 errors**. No pack/content change; no
publish/restart/reseed/harness/new session. **Night owed.**

## 2026-12-16 - D-388: the pinned/reserved/arrival early return no longer needs a direction journal

**Report.** `DRAMA-CFG-002 Exposure route: the agent-directed selection returned no direction journal; the route
decision has no record to extend.` [operator report] The current dev DB had no `FailureJson` row for the string at the
time of the query. [journal: query]

**Cause/fix [code].** `AgentDirectedSelectionCore` returns reserved/pinned/opening-arrival beats without an
`AgentDirection`; `ResolveExposureSelection` required a direction before checking `ExposurePolicy.RequiredCap`. It now
checks the exposure requirement first; a non-exposure beat returns untouched. A routed pinned/reserved exposure beat gets
the existing journal extended or a minimal `AgentTurnJournal` naming the chosen beat and the planner reason; no invented
proposal/verdict/intent. [code: `DramaStepOrchestrator.ResolveExposureSelection`/`DirectionWithNote`]

**Tests.** New `ExposureRouteWiringTests` 2/2:
`ResolveExposureSelection_DoesNotRequireADirection_ForANonExposureBeat` and
`DirectionWithNote_CreatesAMinimalRouteRecord_WhenThereIsNoDirection`; orchestrator/route/private/exposure set 48/49 (the
one red is the pre-existing missing `saw` FactType). Web build 0 errors. No publish/restart/reseed/harness/new session.

## 2026-12-16 - D-390: the frame start-rung preference must not suppress a legal display entry

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f, steps 3-4].** Step 3 `act.gaze`, step 4 `act.hand-brush`;
the operator expected a Display. Step 3 facade, scene not open, `encounter-frame.startRungMode=State`; `display.kneel` /
`display.reach-up` salience 2129.66 vs band-1 acts 2095.03; wife exhibitionism 88.59, risk 78.72, arousal 40.29, climax
75.56; wife proposes `act.gaze` utility 2.03294; other `compete.courted` 0.85. Step 4 `act.hand-brush` with the scene
open. [journal]

**Cause [code].** `AgentPolicy.Propose` applied the 2.5x State start-rung factor to `act.gaze`; the legal display's
D-182 alignment 0.9658 lost to the boosted act. The selector baseline also drew `act.gaze`; the proposal stage is the
first point the expected display was lost. D-386's spent-budget route is not this state.

**Fix [code: AgentPolicy.cs].** When the agent's candidate list contains a legal `content:display` beat, the start-rung
multiplier is not applied to that agent's candidates; D-182 alignment decides. With manager urgency 1 the display utility
is 0.9658, above the other's 0.85 and the unboosted act 0.614. The preference resumes when no display is offered.

**Tests.** New `TheExhibitionistWife_WithTheFramesStateStartRung_StillProposesHerDisplay` (display proposed; utility >
0.85) and `TheReservedWife_WithTheFramesStateStartRung_StillProposesTheLadderAct`; `AgentPolicyTests|StartRungPreferenceTests`
16 passed / 1 pre-existing red (the unrelated `TheOtherMan_ProposesTheAct_WhenItIsAvailable`). Web build 0 errors. No
pack/content change; no publish/restart/reseed/harness/new session. **Night acceptance owed.**

## 2026-12-16 - D-387 additional proof: the opening SELF budget failure in 8ea8c5b2

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f step 1 attempt 1].** `DRAMA-BUD-001` — "prompt section
'self' is 19017 characters, over its budget of 11000 characters" — the storylet-level `Intentions:` table. Attempt 2
committed. The D-387 source fix removes that table from `DramaPromptBuilder.SelfBody`; its targeted tests are 34/34
(`DramaPromptBuilderTests`) and 86/86 (Drama prompt namespace). No publish/restart/new session; the opening acceptance
after republish remains owed. [journal; code]

## 2026-12-16 - D-391: the exposure no-route fallback must turn the direct gate on

**Evidence [operator error; journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f, head 7].** The session's step 6 routed to the
hot-tub; step 7 `act.gaze`; the next beat threw `DRAMA-CFG-002 Exposure route: sixteen re-selections did not resolve the
selected act's exposure requirement`. The failed beat was not persisted; the only committed failure row is the step-1
D-387 budget failure. [journal/operator]

**Cause/fix [code: DramaStepOrchestrator.ResolveExposureSelection].** The no-route fallback kept
`RouteExposureBlockedActs=true`, so the selector's `ApplyExposureRequirement` skipped the whole exposure pool and the
loop excluded one blocked act at a time until the sixteen guard threw. The fallback and `afterAll` now set the flag false,
so the ordinary exposure gate excludes the blocked acts before the open-act ownership; a legal shallower act or the
D-284 route can take the beat. The fallback also clears `PickedStoryletId`, so a blocked pinned act cannot keep
reselecting itself. [code]

**Tests.** New
`ExposureRouteWiringTests.ResolveExposureSelection_WhenNoRouteExists_ReSelectsWithTheDirectGate_NotSeventeenBlockedActs`
(17 blocked bare acts + legal hand-brush; returns hand-brush); class 3/3. Route/private/exposure/orchestrator 49/50 (one
pre-existing missing `saw` FactType). Web build 0 errors. No pack change; no publish/restart/reseed/harness/new session.
**Night acceptance owed.**

## 2026-12-16 - D-393: display witness knowledge must not become encounter watch memory

**Evidence [journal: 644e1335-0153-43b8-9ade-f9289465bf33 step 13].** The step-3 display witness made Ken Secret; the
step-11/12 garden finish had Ken alone in the living room (isolation diagnostic); the step-13 return contract for Ken
claimed "he saw her do it" and "the finish he watched: Pearl Necklace, during grinding." No WatcherPov was committed for
the encounter. The summary named Graham as the watcher while Ken's private named Ken; the extraction added
`secret-voyeur-watch(a=Graham)` as a proseAddition. The D-322/D-325/D-378 clauses keyed only on generic Secret knowledge.

**Fix.** `DramaStepOrchestrator.WatchedEncounterFor` requires a committed WatcherPov plan for the husband;
`ContractRequest.WatchedEncounter` carries it; ContractBuilder gates the husband return/finish clauses and finish memory
on watch evidence. The display-witness Secret alone no longer supplies them. The wife's residue still applies.

**Tests.** New `WatcherPovContractTests.ADisplayWitnessSecret_WithoutWatcherPovMemory_DoesNotClaimTheHusbandSawTheFinish`
and `WatcherMemoryTests.ADisplayWitnessWithoutWatcherPov_IsNotWatchedEncounterMemory`; the two classes 21/21; harness
build 0 errors. No pack change; iteration 2 pending. The unplanned Graham watcher is a separate follow-up if it persists.

## 2026-12-16 - D-394: VerifierPolicy must cover every VerificationClass

**Evidence [journal: 77baef36-eaa6-4764-a823-c1442e126862 iteration 2].** The run crashed at 0 steps with
`DRAMA-CFG-002 ... no policy is configured for class 'Continuity'`. The engine has Staging/Continuity/ActDefining beyond
the pack's earlier eleven classes.

**Fix [content].** `verifier.default` now adds Staging, Continuity and ActDefining as RejectStep; pack re-manifested
`drama-core@1.9.135` (894 entries, hash `1edd7b89bc9d64288e8c9e05412b4ef855eb8fda99256cb06048e0c902261bd8`). New
`PackValidityTests.Pack_VerifierPolicy_HasAnExplicitPolicyForEveryVerificationClass`; class 7/7. Source DB remains 1.9.134;
harness seeds 1.9.135. No publish. Iteration 3 (D-393 + 1.9.135) pending.

## 2026-12-16 - D-395: the place-label em dash separator was mojibake

**Evidence [journal: 24a5a4a7-5b58-49b9-8f84-1fd57259c208 step 6].** The verifier said the living-room page opened in
'Floor' because the label "The Den — Lower Floor" was not shortened; the code's `ShortPlaceLabel` separators were
mojibake strings instead of the real em/en dash. The page's first sentence mentions the floor as a surface; no den. The
false Continuity (RejectStep after D-394) blocked the step after three attempts; the Tempo stopOverrun was an
AcceptWithDeviation.

**Fix.** `ShortPlaceLabel` uses `\u2014`/`\u2013` plus ASCII hyphen; verifier test labels corrected to real em dashes. New
`TheDenLowerFloor_DoesNotProbeTheCommonWordFloor_InTheLivingRoom`; class 45/46 with one pre-existing private-sentence-test
red. No pack change; no publish; iteration 7 pending.

## 2026-12-16 - f093d9bb operator night, D-396/D-397, open D-398/D-399/D-392

**Session.** `f093d9bb-d7e1-4fa6-a8ee-9a7ac85bacf2`, head 27, pack `drama-core@1.9.135`, 28 DramaSteps rows. The
operator accepted display.kneel/om.flirt/keep-distance/ambient; D-390 confirmed; step 17 finishreturn clean (D-393
negative path); no locationDrift in the session (D-395). [journal]

**Step 10.** Proposals act.gaze 2.055 (wife own-pleasure) vs om.proposition 0.85; all eligible; selector salience ranks
om.pursue 3189 / om.proposition 2880 / act.gaze 2808. D-294 chooses the serving act; not a scoring bug. Operator prefers
the proposition; open question D-399; no change. [journal; code]

**Step 11.** ActKind=facade, sightline couch back; the pair contract carried the D-316 conceal "husband elsewhere" plus
witness, not the cover; prose at the long table with "nobody turned around." Fixed D-396: facade frame states the room's
cover and the risk that he turns. Tests:
`SceneFrameContentTests.AFacadeContactAct_StatesTheRoomsCover_NotThatTheHusbandIsElsewhere`; facade/watcher/contract set
**43/43**, open-act/contract **81/82** (pre-existing `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludes
AnEligibleAct`). [code/test]

**Steps 13-14.** Manager picks act.penetrative.lap and act.manual.her failed `exposure:hard-ceiling`; garden
undressLimit=full but party environment high traffic; fallback kiss/grind. D-392 open; no change. [journal]

**Watcher.** Step 12 slipped-away; step 13 conceal.watcher.trail eligible but D-363/D-365 open-act ownership skipped it;
fired at step 24 after the step 22 finish. Fixed D-397: trail reservation before open-act ownership; no-act guard
recognizes it. Test: `WatcherTrailTests.ASlippedAwayPair_WithAnOpenAct_StillGetsTheTrail`; trail/follow/response and
facade set **43/43**. Night acceptance owed. [code/test]

**Finish.** Step 15 finish act grinding place On Back; step 22 act grinding place Facial Open Mouth; operator ruled the
finish needs a separate situational design. D-398 open; no code changed. [journal]

**Pack/app.** No content-pack change; no publish/restart; app remains pack 1.9.135 with D-396/D-397 not live. New
session is acceptance for D-396/D-397; f093d9bb is evidence.

## 2026-12-16 follow-up — D-294 reasoning, D-396 confirmation, D-392 vs D-384, D-397/D-400

- **D-294**: 2026-12-09 Q1 ruling; session 6dfc7865 one-selection miss; `AgentDirector.ServingAct` applies while a
  serving escalation act is eligible and ServesIntent; current code does not separately test pair-covered. D-399 open.
- **D-396**: code + `SceneFrameContentTests.AFacadeContactAct_StatesTheRoomsCover_NotThatTheHusbandIsElsewhere`;
  facade/watcher/contract 43/43; not published. [code/test]
- **Steps 13-14**: all manual/oral variants + lap failed `exposure:hard-ceiling`; kiss/grind legal. Not a fallback
  skip; D-392/D-401. [journal]
- **D-384**: spec/plan read; PLAN, reconciled, not approved, nothing implemented; §5A keeps ExposurePolicy; §5B does not
  select act; proposed garden privacy 45; D-392 separate. No code. [code: plan/spec]
- **D-397/D-400**: D-397 immediate catch-up is source/test only; operator prefers a late-arrival suspicion outcome;
  D-400 open; late path must not write watched/WatchedEncounter; no code changed. [code; journal]

## 2026-12-16 - A (D-402), B.2 (D-403), D-400 deferred

- **D-402 code/content/data:** `ExposurePolicy` reads authored `HardCeilings` (EngineSettings highTraffic 3/nearby 3;
  visible/walkin 0); `publicContact` gate for covered/private under pair cover; garden `DramaUndressLimit` full→partial
  (source DB, backup `artifacts/tmp/db-backup-garden-undress-20261216-131500.db`); venue-fit spec garden partial.
  `ExposureStateTests` 19/19; `PackValidityTests` 30/30; source DB backup. No publish.
- **B.2:** act descriptions fixed; `agenda:pursue`→`agenda:intimacy` on 120 act files; `content:om` other-man subject;
  `ContractBuilder` consumer + test; pack 1.9.136 seed `upgraded=121`; new guard test. [code/content/test]
- **B.1/B.3:** `artifacts/analysis/serving-intent-and-act-priority-evidence.md`; no code; D-294/utility unchanged.
- **D-400:** deferred by operator; D-397 held source/test only. [operator]
- Remaining: publicContact staging/contract/verifier; actual-nearby occupancy; D-384 docs only/unapproved; D-392
  venue layer; B.1/B.3 ruling; new session after restart.

## 2026-12-16 A/B.2 harness validation (3 runs, 12-step cap)

- D-404/D-405: `356c6a3d` failed at step 6; watch frame over-application (D-404) and hand-brush direction (D-405);
  fixed, pack 1.9.137; `6accd664` and `47412068` 12 steps clean; step 6 contracts 3 positions/watch clause/correct
  hand-brush. `PackValidityTests|SceneFrameContentTests|WatcherPovContractTests|OtherManTargetClauseTests|
  ExposureStateTests` 72/72.
- D-402: `6accd664` garden partial; act.manual.her eligible at step 10, lap at 11; no hard ceiling at high traffic;
  `47412068` hot-tub same manual/lap. D-403: gaze -> hand-brush -> grind; D-397: trail at step 9 in both.
- No publish. D-402 act.oral not picked; publicContact pair-cover unit-only; G2-2 false at cap, G2-3 0/0; D-400
  deferred; D-384/B.1/B.3 no code. [journal/test]

## 2026-12-16 D-406 WatcherPov no-speech contract (bb709d9d step 9)

- Session bb709d9d step 9 `act.hand-brush` failed: watcher contract had the unconditional speech clause and "the
  mouths" while the act's sound says neither says anything; the covert invented speech/mouths; Perception
  `knowledgeOutsideView`; `[Style] wordBandMissed` 342 vs 180-340.
- D-406 code: `WatcherPovPosition` reads the act's `Mechanics.Sound`; no-speech acts use the no-speech sight/no-speech
  clause, speech acts keep the speech clause; generic sight no longer hardcodes bamboo/fountain. New
  `WatcherPovContractTests` tests; targeted 65/65. No pack change; no publish; new app session owed.
- D-407 open: speech clause still default for acts without explicit no-speech sound; 342/340 style overshoot separate.

## 2026-12-16 D-408 restoration - agenda:pursue on all 120 acts

- Content: 120 `act.*` tags now include `agenda:pursue` + `agenda:intimacy` + `ladder` + `content:om`; all 120 verified.
  Pack 1.9.138 (`bb7ba87b93a179404a6d7577bcddecb0223401926502301ff1bf4e0fa5526a2d`), source DB seeded `upgraded=120`;
  backup `artifacts/tmp/db-backup-agenda-pursue-20261216-1945.db`.
- Tests: targeted 62/64 (known pre-existing EncounterPhase 2); director/policy 28/32 (known pre-existing 4). No new red.
  No harness/publish; same-seed/app acceptance owed.

## 2026-12-16 D-409 - ea3607e2 step 9 hot-tub locationDrift valid; no code

- Session ea3607e2 step 9 act.penetrative.lap at garden/brief: page "The steam ... at the overlook ... low cedar bench
  beside the tub" is the Hot Tub Deck, not the garden (stone bench, overlooks the hot tub). The locationDrift is valid.
- A trial own-full-label probe fix was reverted; it would mask garden->hot-tub drift. The covert 167 under 180-340 is
  a writer miss (D-407/D-319), not D-406. Verifier correct on both. No code/publish; short/primary place anchor proposed.

## 2026-12-16 D-409 labels renamed

- `SceneAssets`: `garden` "Secluded Garden"; `hot-tub` "Hot Tub"; both verified. No code/pack/seed/publish.
- The two locations keep separate voyeur descriptions and the strict locationDrift verifier. New sessions get the
  short labels; ea3607e2 keeps its pinned old label and failed step. D-407/D-319 covert underlength separate.

## 2026-12-16 D-410 - Hot Tub legs-up bed/sheets contradiction (206801de step 10)

- `act.penetrative.legs-up` at Hot Tub (surfaces water/ledge/floor) carries bed/sheets mechanics; the writer relocated
  to a guest room and abandoned the open act; the five verifier violations are valid. 32 act files (8 families) name
  bed/sheets. Same ActStaging contradiction class as the potting-shed note. No code/publish; content/engine/exclusion
  options pending ruling.

## 2026-12-16 D-410 resolution - act posture and furniture neutralisation (content, pack 1.9.139)

- Operator ruling: *"no, just make all the appropriate posture and removal of furniture/objects."* Option 1, content only;
  no `ActStaging`, no inheritance, no verifier weakening.
- All 32 D-410 act files (behind, bent-over, lap, legs-up, missionary, pounding, prone, spoon; four registers each) drop
  bed/sheets/desk/chair/furniture/headboard words from mechanics and contract. Posture is explicit: missionary, legs-up
  and prone say "lying..."; prone says "lying face down"; pounding says "in any position except her on top, he is the one
  driving into her". The other position acts keep hands-and-knees / on-her-feet / in-his-lap / on-their-sides.
- Guard `ActMechanicsTests.EveryAct_NamesNoFurniture_AndThePositionActsNameTheirPosture` forbids furniture nouns in every
  act mechanics/contract. Targeted guard + manifest/hash tests 3/3. Broader ActMechanics+PackValidity run 14 passed / 2
  pre-existing reds (both read the untracked `finish.penetrative.her.md`).
- Pack `drama-core@1.9.139`
  (`80ab7cfb368b74c627fbc2ed64cfae0b33205cdc8ce8cf3020e1756afada78e8`, 894 entries); source DB seeded
  `inserted=0 upgraded=32 skippedOperatorEdited=1 unchanged=861`; backup `artifacts/tmp/db-backup-d410-20261216-2150.db`.
- App/night acceptance still owed. Wall/floor posts in `standing`/`wall`/`neck` remain (those acts' position, not
  removable furniture).

## 2026-12-16 D-412–D-414 - gear replacement, inside-finish staging, private first person (session beb2e274)

- **D-412 gear re-dress [journal/code/test].** Beat 7's prompt said everyone was dressed for Hot Tub while its worn block
  listed the black dress, Blue Swimsuit and red lingerie at once; step 15 still listed the swimsuit (`pushed up`) and
  lingerie (`pulled aside`) beside the dress. New `WardrobeReDress.Plan` diffs worn -> outfit, emits removals and
  re-wears `Adjusted` articles; `BuildReDressFactsAsync` builds from it; the acknowledgement asks for what came off/on.
  The extraction prompt now treats a bundled/carried garment as off the body and a put-back-on garment as `garment-worn`.
  Tests: `WardrobeStateFoldTests.ReDressPlan_*` (3) + `WardrobeExtractionPromptTests` (1). The hot tub's replacement is
  engine-written; the living room authors no garment hint, so the return still relies on extraction — a new session is
  the acceptance. No pack/schema change.
- **D-413 finish staging [journal/code/test].** Beat 10 legs-up staged on her back; beat 11 `finish.him` reset to lap.
  Act plans now record `StagingPosition`; inside finishes read the open act's plan (new field or old-plan `Staged:`
  clause) and get a concrete `Staged:` + stay clause. Off-body finishes still reposition. Tests:
  `FinishContractDirectnessTests.AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot` + three
  `FinishStagingInheritanceTests`. D-411's pounding rule remains open.
- **D-414 private first person [journal/code/test].** Ken's beat-10 private was the only third-person one; the prompt now
  requires first-person (I/me/my), present-tense private in the system rule and OUTPUT FORMAT. The prompt assertion is in
  `DramaPromptBuilderTests.Build_PositionPrompt_SaysThePublicSegmentIsIgnored_AndPrivateIsWhereTheWritingCounts`.
- **Verification.** Build 0 errors. Combined class run (`WardrobeStateFoldTests`, `FinishStagingInheritanceTests`,
  `WardrobeExtractionPromptTests`, `DramaPromptBuilderTests`, `FinishContractDirectnessTests`): **73 passed / 1
  pre-existing red** (old `finish.him` phrase). New/changed path tests **9/9**. Related staging/finish/orchestrator
  union: **47 passed / 4 pre-existing reds** (3 `ActStagingTests` undress-limit states, 1 `DramaStepOrchestratorTests`
  location-clause fixture). No full suite, no pack, no publish/restart, no night. App/night acceptance owed.

## 2026-12-17 D-415-D-416 - previous-page handoff, verifier rewind rule, positive urgency prose (session 266e83dd step 10)

- **D-415 previous-page handoff [journal/code/test].** Step 9 ends in mutual oral; step 10 begins with step 9's opening
  image ("The kiss broke and...") and jumps to penetration. The step-10 prompt did carry the full previous page and the
  continuation clauses, but the previous page sat under a "continue from this" heading starting with its opening, and
  the verifier had `previousPage` with no rule to compare openings.
  - The context block is now `PREVIOUS PAGE - WHAT THE LAST PAGE ESTABLISHED`; its last paragraph is repeated under
    `CONTINUE FROM HERE` after the older `INTERACTION HISTORY` and all state blocks, immediately before the CONTRACT.
  - The scene STYLE drops the shared-style directives "Stay inside this character's perceptions" and "Move between
    locations"; the shared style and character renders are unchanged.
  - `VerifierPromptTemplate` adds the REWIND rule; it reports a replay as `mustIncludeMissing` for the `Continue:`
    clause, which the parser promotes to `Continuity`.
  - New/updated tests: `DramaScenePromptBuilderTests.TheContinuationHandoff_IsOnlyTheFinalParagraph_AndIsTheLastBlockBeforeTheContract`,
    `TheSceneStyle_DropsThePositionOnlyDirectives_FromTheSharedStyle`, the memory tests; and
    `DramaVerifierClientTests.ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause`.
- **D-416 positive urgency prose [code/test].** `QuickUrgencyStyle` replaces the "Urgency: this is a quickie ... Do not
  write it slow or leisurely" block with: "Urgency: this moment is urgent, rushed, frantic, animalistic, passionate,
  raw...". The prompt no longer uses the operator's shorthand or the negative instruction. Test:
  `DramaScenePromptBuilderTests.TheTwoBudgetEncounterStyle_IsUrgentProse_WithoutTheOperatorsShorthand`.
- **Verification.** Build 0 errors. New prompt/verifier tests **6/6**. Final targeted filter
  (`DramaScenePromptBuilderTests`, `DramaVerifierClientTests`, `VerifierOutputParserTests`, `RepairLoopTests`):
  **66 passed / 0 failed**. The separate first-run filter still has two `SceneContinuityTests` failures in
  `FirstRunFixture` with `DRAMA-SEED-001` EngineSettings `exposureRisk` required, before the changed prompt path. No
  publish/restart, no pack, no night. Fresh-session/night acceptance owed.
## 2026-12-17 D-417 - the watcher cover is first person and act-first (session 83105d9b steps 7-10)

- **Evidence [journal/code].** Step 10's shared scene has the finish; Ken's covert was mostly the gap/wisteria/fountain/
  gravel/path and never named the finish. The final verification has no Ken cover violation. Steps 8-9 opened on the
  hiding place; step 7 is the trail. Code put the vantage first, the sight second, and a hidden-cost clause fourth; the
  generic position system still said "not a retelling of the scene"; the verifier never judged a position's
  must-include. The operator ruled A, both channels first person, keeping the split.
- **Landed [code/test].** `ContractBuilder.WatcherPovPosition` order is sight, vantage limit, speech, private landing;
  the hidden-cost must-include moved into the private landing and its separate clause was removed. The sight clause is
  first-person and act-first, with the finish on a finish beat; the vantage clause is the limit and keeps the D-375
  guard. `DramaPromptBuilder.WatcherCoverRule` applies to contracts with the watcher cover target + `watch` (Scene-kind
  conceal family and WatcherPov): both channels first person and the generic "not a retelling" rule explicitly scoped to
  cast positions. The verifier's `WATCHER COVER` exception judges the sight clause on the covert and reports a
  hiding-place-only or third-person cover as `mustIncludeMissing`. Tests:
  `WatcherPovContractTests` (order, location text, first person, finish, private landing),
  `DramaPromptBuilderTests` (WatcherPov and Scene-kind watcher cover, cast no rule),
  `DramaVerifierClientTests` (watch cover exception).
- **Verification.** Build 0 errors; affected prompt/verifier/watcher/RepairLoop filter **87 passed / 0 failed**. Separately,
  `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` remains red: it
  expects "at most two sentences" while the current message says "at most 2 sentences" (pre-existing; not this path). No
  publish/restart, no pack, no night. New session on the republished build is the acceptance.
## 2026-12-17 D-418/D-419 - required resolved intensity and pair-only handoff (session 3ee657a6 steps 8-10)

- **D-418 required resolved intensity [journal/code/test].** The selected rung now has a binding resolved-intensity
  contract in the scene and every position system (`DramaPromptBuilder.ResolvedIntensityContract`): the rung's own
  description, floor-not-ceiling, and the explicit-rung body-own-words requirement. The position contract says
  `Required intensity`, not `Heat ceiling`; the watcher cover style is first person/present and drops
  `Move between locations`; the scene STYLE carries the rung rules of thumb. Tests:
  `DramaPromptBuilderTests.Build_CarriesTheRequiredResolvedIntensityContract_WithTheSelectedRung`,
  `DramaScenePromptBuilderTests.Build_CarriesTheSeededRungDirectiveTextForEveryHighRung`, and the watcher style assertions
  in `DramaPromptBuilderTests.AWatcherPosition_IsGivenItsPovClauses_AndItsOwnPrivateTarget` and
  `AConcealWatcherScenePosition_GetsTheWatcherCoverRule`.
- **D-419 pair-only handoff [journal/code/test].** `SceneMemory` carries the previous step's concealed watcher ids from
  the plan (`WatcherAgentIdsFromPlan` covers `WatcherPov` and the Scene `watch` cover). A pair scene after an absent
  watcher keeps the previous page's final moment as time context and places the pair's last shared action last before
  the contract; the continuation rule is same-moment for the present cast (superseding D-415's literal last-sentence
  lead; the rewind verifier remains). `PRESENT` and the scene band are unchanged. Tests:
  `DramaScenePromptBuilderTests.ThePairHandoff_AfterAnAbsentWatcher_AddsThePairActionLast`,
  `ThePairHandoff_IsNotAdded_WhenTheWatcherIsPresent`, and
  `WatcherMemoryTests.WatcherIdsFromPlan_CoversTheAppendedPovAndTheWatcherWatchScene`.
- **Verification.** Targeted prompt/scene/watcher-memory filter: **72 passed / 0 failed**. `SceneContinuityTests +
  RepairLoopTests`: 18 passed / 2 pre-existing reds in `FirstRunFixture` (`DRAMA-SEED-001: EngineSettings.exposureRisk`
  required). No publish/restart, no pack, no night. Fresh-session/night acceptance owed; the pair-anchor paragraph
  selection is name-based with a final-paragraph fallback.
## 2026-12-17 D-418/D-419 harness validation + D-419 correction

- **Harness iteration 1 (3 runs x 15 steps, pack drama-core@1.9.139).** `54f5e2e3` reached 15 steps without verification failure; `6cc1269b` failed step 15 `display.bend` (no handoff, continuation rewind); `f57a007b` failed step 10 `act.hold` (scene rewind + watcher covert 175/180). The `act.hold` rewind was caused by the global same-moment change: D-415's literal last-sentence lead was restored for normal continuations; only the watcher-only-final handoff uses the pair anchor/same-moment rule. After the correction: prompt/scene/watcher-memory tests **73 passed / 0 failed**.
- **Harness iteration 2 (3 runs x 15 steps, corrected).** `df78b7bc` reached 15 steps with no verification failure; `bef6942d` failed step 2 `world.join-the-party` (no handoff, continuation rewind); `324e2d46` failed step 6 `act.grind.through-cloth` (location drift to Garden while the plan is Living Room). The clean run's step 9 `conceal.watcher.trail` had an empty shared scene, so step 10 had no handoff; steps 10-15 stayed pair-only. The clean run validated the resolved-intensity contract and the rung-5 scenes/watcher covers; the special pair handoff is validated by tests and by `54f5e2e3` step 9.
- **Residual D-420.** No-handoff scene-opening rewinds, location drift, the empty watcher-trail shared scene, the watcher covert under its 180-word floor, and the no-handoff `act.hand-brush` pair-scene leak are logged in D-420; they are outside the D-418/D-419 prompt paths. No publish/restart; app remains the older build. Analysis trail: `artifacts/analysis/d418-d419-harness-validation.md` and the three final session notes.
## 2026-12-17 be784b31 - D-418 watcher prompt gap and D-421 watcher-return fact fix

- **Prompt comparison [journal].** `be784b31` step 9 watcher call `8479e9773ac7476ea30a5cd44abebf16` (system 7472) carried the generic resolved-intensity block, watcher style first/present, no `Move between locations`, and the rung-5 STYLE rules of thumb. It did not carry the tested candidate's watcher-specific sightline-anatomy paragraph; the body-word sentence was conditional. The tested candidate (`artifacts/prompt-experiments/3ee657a6-step10/watcher.contract.system.txt`) had the watcher paragraph and required body words. Actual watcher covers at steps 9-11 were 2/2/1 explicit body words (212/288/242 words); the tested candidate was 4 explicit terms in 330 words. D-419 did land at step 9 (pair anchor + pair handoff system rule).
- **Watcher return [journal/code].** Step 12 `finishresolve.body.clean` wrote `finish-resolved {a: other, b: wife}`. Step 13 eligibility for `conceal.watcher.return` failed on `fact:finish-resolved`; `finishresolve.return` was eligible/drawn. No `watcher-returned` fact exists; concealment from step 8 remains. The FactType (`content/drama/FactType/finish-resolved.md`) and all other finish-resolve beats use `a: wife`; only body.clean and body.leave used `a: other`. D-421 fixes both and adds a content test.
- **Tests.** Prompt+content targeted run: **56 passed / 0 failed**. ReturnSettle/WatcherReturn/FinishResolvePrecondition targeted run: **34 passed / 0 failed**. No publish/restart. Existing be784b31 step 13 cannot be retrofitted; a new session is needed to observe the restored watcher-return bridge.
## 2026-12-17 e34c84eb - watcher-trail continuation rewind

- **Evidence [journal].** Step 7 final "And she stayed..." was the exact `CONTINUE FROM HERE` paragraph in the step-8 prompt; system rule `CONTINUE FROM THE LAST SENTENCE`; no pair-anchor block. Both step-8 attempts failed the same D-415 Continuity rewind; attempt 2's scene opened "Dean took the last step..." after copying the final sentence. Rung 2, no watcher cover, no finish: the last-turn D-421/D-422 paths are not reached.
- **Fix/test.** `conceal.watcher.trail` now requires the page to start at the previous final moment with Ken's first new movement and the pair's earlier movement/exchange already history. `WatcherTrailTests.TheTrailStorylet_IsThePreActCatchUp` asserts it; targeted `WatcherTrailTests`: **4 passed / 0 failed**. Not published; existing attempts cannot be retrofitted.- **Consumer check.** `S4WatcherArcTests`: **29 passed / 0 failed** after the trail contract change.
## 2026-12-17 d87df4c5 - watcher current-staging and return-cover

- **Journal.** Step 9 lap in the water; step 10 legs-up on the tub bench, her cunt out of the water; the step-10 watcher cover still says "I can't see where they join under the surface" (lap geometry). Step 13 `conceal.watcher.return` had a 180-340 watch cover (759-char recap from the gap) and a 43-word private; its storylet declares `covertActions: []`. Step 14 finishresolve.return failed attempt 1 and committed attempt 2 (prose/dressing/perception).
- **Fixes.** D-424: exclude `conceal.watcher.return` from the watch-cover prefix; include it in `IsReturnBeat` so the D-378 80-180 return private carries the recall. D-425: add `WatcherCurrentStagingClause`; allow the shared scene's current pose while retaining the close-up visibility limit.
- **Tests.** `WatcherPovContractTests` + `DramaPromptBuilderTests` + `RepairLoopTests` + `WatcherTrailTests`: **80 passed / 0 failed**. `WatcherReturnTests` + `ReturnSettleTests` + `StateCommitterTests` + `WatcherPovTests`: **53 passed / 0 failed / 1 pre-existing skip**. Not published; existing d87 steps cannot be retrofitted.
## 2026-12-17 8adaf99c - prone mapping

- **Journal.** Step 9 `act.penetrative.prone` plan had `stagingPosition Missionary`; contract contained both "On her front, lying face down..." and "Staged: on her back, him over her or beside her." Verifier failed Staging (writer followed face-down) and Commitment (cock in pussy missing) after 3 attempts.
- **Code/test.** `Prone Bone` exists in `FrameBands` with surfaces bed/floor; `ActStaging.ChooseForAct` had no prone case. Added map; `ActStagingTests.TheProneAct_IsStagedProne_NotMissionary` passed individually. Three other `ActStagingTests` failures (undress/garment paths) are unrelated/pre-existing. Not published; existing step 9 failed.
## 2026-12-17 8adaf99c step 11 - finish watcher coverage + reaction

- **Journal.** Step 11 shared scene includes "I'm close... Come on my cock" / orgasm / "I want it on my face"; the watcher cover starts at the emission ("I see her... sitting back... him rise on his knees"). The watcher private is 55 words (two sentences) and the contract palette is arousal/jealousy/shame only.
- **Fix/test.** D-429 `WatcherFinishCoverClause` (whole finish beat from orgasm/request; appended when `request.Finish` is set); D-430 broadened `WatcherPovLandingClause` to the man's character/composition reaction (disbelief, pride, compersion, etc.). Reaction stays in the private, cover is sight/hearing. `WatcherPovContractTests` asserts both; watcher prompt/contract + repair + trail **80/0**.
- **Limit.** Not published; committed step 11 cannot be retrofitted. If the private still reads like a report, the watcher private output-format wording is the next place to change; the private is still D-316 40-160 words / two sentences.
## 2026-12-17 8adaf99c steps 11-12 - watcher cover handoff

- **Journal.** Step 11 (finish) and step 12 (finishresolve.facial.feed) both have watcher covers; step 12 starts "Through the gap..." and re-establishes the tub. Step 12's scene is a new scene (sceneOpen false; no scene handoff), but the watcher remains hidden; there was no watcher-cover handoff.
- **Fix/test.** D-431: `RenderPromptRequest.PreviousWatcherCover`; `DramaPromptBuilder` adds a previous-cover History section with the final paragraph + continue lead; `DramaStepOrchestrator.BuildPreviousWatcherCovers` reads previous committed watch cover and passes it in normal/retry paths. `DramaPromptBuilderTests.AWatcherPosition_GetsAHandoffFromItsPreviousCover` passes; watcher prompt/contract + repair + trail **81/0**.
- **Limit.** Not published; steps 11-12 already committed. The shared scene at step 12 remains a new opening; D-431 only continues the watcher cover. Reaction private stays per-beat.
## 2026-12-17 - D-432 first-watch reaction

- **Cause [code].** D-430's landing was the same on first and repeat watches; no first-encounter flag existed (`WatchedEncounterFor` only asks if any watch exists).
- **Fix/test [code].** `FirstWatchedEncounter` derived from prior WatcherPov plans in earlier encounter numbers; `FirstWatcherReactionClause`/`RepeatWatcherReactionClause` added to WatcherPov must-include and Scene conceal-watcher private directives; computed from the current encounter identity in `DramaStepOrchestrator`. Tests: `WatcherMemoryTests.OnlyAWatcherPovInAnEarlierEncounter_MakesThisWatchARepeat`; `WatcherPovContractTests.TheFirstWatchedEncounter_SwitchesThePrivateToAFirstTimeReaction_AndALaterOneToRecognition`; `AFirstTrailWatcher_GetsTheFirstTimeReactionInHisPrivateDirectives`; combined filter **70/0**.
- **Limit.** Per-run, not cross-session; applies to watcher private, cover stays sight; return retains its D-322 clauses; not published.
## 2026-12-17 - D-433 same-place continuation / closed-frame watcher take

- **Journal.** `342075a9` step 8, `conceal.watcher.take.reluctant`, plan `sceneOpen:false`, `sceneOpens:false`, same Living and Dining Room; prompt had no `## CONTINUE FROM HERE`; failure `[Continuity] scene: mustIncludeMissing: Continue`.
- **Fix/test [code].** `SceneOpeningPolicy` no longer rejects `!sceneOpen`; `SceneBrief.SceneOpen` remains for encounter-frame clauses. `SceneOpeningPolicyTests` covers closed-frame same-place continuation, place cut, arrival, opening, prologue. Combined policy/scene-prompt/watcher-trail/POV **68/0**.
- **Limit.** Source + tests only; not published; `342075a9` step 8 already failed. D-420 other residuals remain.
## 2026-12-17 - D-434 wife first-with-this-man / first-cheating private reactions

- **Request [operator].** The wife should know and react differently on the first time with this man and on the first time cheating.
- **Fix [code].** `ContractRequest.FirstTimeWithThisMan` / `FirstTimeCheating`; `ContractBuilder` adds first/repeat private directives for the wife. Orchestrator derives per encounter from `lovers-before` and earlier `intimacy-step` facts (`WifeHasBeenWithThisManBefore`, `WifeHasCheatedBefore`). `fling.first-time` / `affair.meets-again` content remains the first/repeat beat gate.
- **Tests [code].** `WatcherMemoryTests.TheWifesFirstWithThisMan_RespectsDyadHistory_AndFirstCheatingCountsEarlierOtherManIntimacy`; `WatcherPovContractTests.TheWifePrivate_SwitchesOnFirstWithThisManAndFirstCheating`; combined contract/memory/prompt/policy **76/0**.
- **Limit.** Per run; no cross-session first-affair memory; wife private only while an other man is bound; not published.
## 2026-12-17 - D-435/D-436 finish-resolve handoff and watcher residue cover

- **Journal.** `dc4505d7` step 12 (`finishresolve.facial.feed`) prompt had the previous pair/tub final paragraph plus the earlier towel pair action; the scene restarted the towel. The watcher contract had no residue clause and the watcher cover named only the aftermath.
- **Fix/test [code].** D-435: `PairLastParagraph` excludes only absent watcher names, not background guests; `DramaScenePromptBuilderTests.ThePairHandoff_UsesTheNormalLead_WhenThePairFinalAlsoNamesABackgroundGuest`. D-436: `WatcherResidueCoverClause` for `content:finish-resolve` watcher positions; `WatcherPovContractTests.AFinishResolveWatcher_GetsTheResidueActCoverClause`. Targeted scene-prompt/watcher/memory/prompt/policy **111/0**.
- **Limit.** Source only; not published; failed step terminal.
## 2026-12-17 - D-438 standing appointment clause on a non-promiser beat

- **Journal.** `241a8285` steps 17-18: handoff correct; step 18 discovery initiated by the husband carried the wife's pre-due appointment clause and replayed the previous appointment exchange.
- **Fix/test [code].** `PromiserIsTheInitiator`; the early copy of the appointment clause only surfaces on the promiser's own beat. Due/overdue clauses unchanged. `AppointmentClauseTests.TheEarlyAppointmentClauseOnlySurfacesOnThePromisersOwnBeat`; targeted appointment/prompt/scene/watcher-memory **79/0**.
- **Limit.** Source only; not published; failed step terminal.| 23 | `display.kneel`: the stopCondition accepts the other man's brief closing answer; the husband is the DisplayWitness observer (`display:knowledge-knows-she-does-not`) when the wife thinks he did not see and the display is not aimed at him; pack 1.9.142; DB storylet verified | `drama-seed --check` 898 entries; `drama-seed` upgraded=1 (display.kneel); content-only; new session needed (`c0b256e1` pinned 1.9.141) | fixed (content; new session) |
| 24 | D-450: the verifier REWIND fires only on a real `Continue:` must-include (never invents one; a new character's action after the previous page's end is a continuation), and `world.join-the-party` allows the couple to come in with Ken a moment later | `DramaVerifierClientTests` 14/14 (prompt guard test extended); `drama-seed --check` 898; pack 1.9.143 upgraded=1 (world.join-the-party); code change needs a republish; new session | fixed (code + content; new session) |
| 26 | D-452: "turned back toward the kitchen" is a background direction for the deterministic location check (not the page's opening place) | `DeterministicVerifierTests` 46/47 (new `ATurnedBackTowardTheKitchen_IsNotThePagesOpeningPlace` passes; 1 red is the pre-existing `PrivateTextOverThePrivateTarget` "at most two sentences"); code needs a republish; new session/retry | fixed (code; republish) |
| 27 | D-453: finish over an open penetration — a Facial landing withdraws by the mechanics' hand; the finish-specific open-act clause says so (same combination committed before in `f093d9bb` 22/30, `83105d9b` 20 attempt 3, `5144f2e1` 11 attempt 2) | `ContractBuilderTests.TheFinishOpenActClause_CarriesTheWithdrawalToANonInsideLanding` passes; selected run 59/61 (2 pre-existing `char.becky speechProfile` DRAMA-SEED-001 reds); pack 1.9.145 seed upgraded=1; code needs a republish; new session/retry | fixed (code + content; republish) |
| 28 | D-454: `finishresolve.facial.feed` — his cock collects/wipes the face cum into her mouth, she sucks the rest from it, and her hands/fingers feed the cum too; the vocal register follows her speech profile | pack 1.9.146; `drama-seed --check` 898; `drama-seed` upgraded=1 (finishresolve.facial.feed); content-only; new session | fixed (content) |
| 29 | D-455: `finishresolve.facial.feed` — no quoted stock lines; the words follow her speech profile/register and are generated by the model | pack 1.9.147; `drama-seed --check` 898; `drama-seed` upgraded=1 (finishresolve.facial.feed); content-only; new session | fixed (content) |

## 2026-12-18 - D-446 advance/response/optional plan (stages 2-5)

- **Code/content.** `AdvanceResponse` (Domain/Director) is the pure engine-side response: `Willingness`, `VerdictForScore`, `Resolve`; the new `advance-answered` FactType records `{a, b, kind, beat, verdict, score}`. `StepPlan.AdvanceResponse` carries the decision; `ContractBuilder` adds the verdict clauses; the orchestrator resolves once after selection and the retry re-commits the plan's effects. `AcceptedAdvanceGate` uses the latest engine verdict (accept/compromise pass; refuse/defer fail) and checks the target's state for a spontaneous band-1 offer (`opening:response-<verdict>`). `StoryletSelector` adds `ApplyAdvanceCompromiseCeiling` and `ApplyPlanNeededReservation` (the route is reserved when an accepted advance has no eligible act; an immediate act leaves it unforced). `om.proposition`/`wife.proposition` are tagged `advance:formal`, carry no checks and write only the `asked` offer; new `wife.leading-question`, `wife.pursue.patient`, `wife.opportunity`, `wife.read-the-room` mirror the other-man pre-advance menu. Inspect projects the advance answer and renders "Advance response". Pack `drama-core@1.9.148` (903 entries, hash `55012623...`); `drama-seed --check` 903.
- **Tests.** `AdvanceResponseTests` 12/12; `AdvancePlanTests` 4/4; `AcceptedAdvanceGateTests` 12/12; `PreEncounterContentTests` 26/26; `PackValidityTests` 9/9; inspector `Builder_ProjectsTheAdvanceResponsePath` and `Inspector_StillHostsTheDirectorPanelPerStep`; D-446 targeted union 66 passed / 0 failed. Wider director/selector/orchestrator union 67 passed / 16 failed, all pre-existing: 13 orchestrator `char.becky speechProfile` fixture `DRAMA-SEED-001` reds, 2 stale selector pin/band reds (`Select_ABandOutsideThePermittedWindowGetsZeroSalience`, `Select_APickedIneligibleStoryletFailsWithTheReport`), 1 pre-existing AgentPolicy/AgentDirector fixture red (`TheDirector_DoesNotProposeAnActTheManagerWouldVeto`). Content-count/orphan integrity families (`AgendaPropensityDerivationTests` expected 35 vs 67; `ConsequenceWiringTests` expected 425 vs 447; `WrittenFact_SatisfiesTheIntendedReader` missing `arc.affair`; `OrphanFactTypes` 13) were already red before this pass and remain separate.
- **Limits / next.** No publish, restart or new session; the operator's new session is the acceptance. A band-1 touch/kiss response is a gate check rather than a rendered response beat; higher acts keep their authored state gates as the current-willingness check (D-443 dependency); other-man-initiated touch/kiss acts remain D-443; the headless simulator path was not extended.

## 2026-12-18 - D-446 night validation. Session 673b3591 (head 6, pack 1.9.148)

- **Session [journal].** `673b3591-eca3-4c27-a75a-dfec500f4817`, Running, head 6, scenario The Party, pinned `drama-core@1.9.148` (hash `55012623...`, 903 entries; pinned catalog contains `advance-answered`, `wife.leading-question`, `wife.proposition` v2, `om.proposition` v7). Steps 0-6 all committed; no failed step; scene 1 opened at step 5; rungs 1c, 1e.
- **Validated [journal].** Step 3 `display.kneel`: plan `advanceResponse` accept (willingness 0.9148255), Engine `advance-answered` accept, `display-answered taken`, `displayed`, `display-response` (Ken sees/knows/thrills); the gate accepts the advance. Step 4 `om.flirt` (other man, wife round-acted). Step 5 `act.kiss` opened scene 1; step 6 `act.hold` continued. The wife's pre-advance beats are pinned and eligible; round/thread reports present; inspect "Advance response" section renders; no prose `asked`.
- **F1 [journal/journal/code].** Step 3 display contract conflict: response clause "The other man takes the display: his answer is visible on the page (a look back, a word, a step closer), and the display lands." vs display mustNot "the display acknowledged out loud between them". Page has "Coasters" spoken exchange. Raw verifier flagged `Commitment mustNotPresent` in attempts 1 and 2; stored attempt 2 `pass=true, violations=[]` with the finding under `discardedMustNots`; deterministic corroboration dropped it (`RepairLoop.cs` 457-479). Open; content/code fix; test with real `display.kneel` payload.
- **F2 [journal/code].** Step 5 `act.kiss` has `advanceResponse: null`, no `advance-answered` fact; `AcceptedAdvanceGate.Fail` returned on the latest step-3 accept before the band-1 target check (`AcceptedAdvanceGate.cs` 50-77). The kiss opened the scene; the other man's current willingness was not checked/journaled (state at snapshot 4: arousal 33.0, libido 75.65, directed other->wife attraction 85.12, stakes 83.72). Open; code/test.
- **Pre-existing/separate.** Extraction returned `intimacy-step 1a` on the 1c/1e kiss/hold beats; `StateCommitter` actLanded drops extracted rungs and commits the plan's 1c/1e, while the proseRung deviation says the page rung is kept. Step 2 `following` reversed; step 5 Prose `desire-spoken` other-first; step 6 `desire-spoken` grounding discard; `intention` horizon discards; `act.hold` proposed over higher-salience `act.neck` (AgentPolicy tie, not D-446).
- **Not run.** No publish/restart; no code/content change in the validation pass. Notes: `artifacts/analysis/673b3591-beat-by-beat-notes.md`; design record: `D446-ADVANCE-RESPONSE-PLAN.md` section 17; ledger: `DRAMA-BACKLOG.md` D-446 night-validation line.

## 2026-12-18 - D-460 facade contact visibility (session 673b3591 step 5) - FIXED in code/content; pack 1.9.149

- **Trigger [journal 673b3591 step 5].** `act.kiss` 1c in the living-room with the husband and the guests present; brief `facadeSightline` read only the husband (blocked by the couch back), no guest audience; `publicContact=Open`; kiss eligible. Operator rejected the kiss in plain sight and confirmed the hidden over-the-clothes crotch grab is legal; D-187 public-facade contact tier superseded.
- **Code [code].** `RoomGraph.FacadeFamily` (1c/1d -> `warm-up-face`; other warm-ups -> `warm-up`; higher acts -> finish family), `HidingPartsOf(warm-up-face)` = faces/whole-body, `ReadFacadeForAudience` requires a cover for every audience role and returns the least occluded reading; `StoryletSelector.ApplyFacadeCover` runs in facade/open with visible audience (husband + non-principal guests, concealed agents excluded) and emits `facade:no-cover`/`contact:no-cover`; `SceneBriefBuilder` and `DeterministicVerifier` use the audience/family reading.
- **Content [content].** `act.kiss`, `act.neck`, `act.hold`, `act.touch.clothed`, `act.grind.through-cloth` + `.hesitant/.hungry/.performative` (20 files): `publicContact` Open -> Covered. Pack `drama-core@1.9.149`, 903 entries, hash `0ea853d51412e8a737bf26f36e88468024ff70215b41a1f27d5daea5b4c047a2`; `drama-seed --check` 903.
- **Tests.** `FacadeCoverCapacityTests` 8/8 (hidden clothed crotch grab with husband+guests drawable; kiss behind lap cover not drawable; kiss behind face cover husband-only drawable; kiss behind face cover with guests' clear line not drawable; open/no husband guests `contact:no-cover`). Facade/room/brief/verifier union 60 passed / 1 pre-existing red (`PartyRoomGraphContentTests.EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes`: expected 12, content 13; no room-graph content changed). `PartyRoomGraphContentTests.TheLivingRoom_DoesNotHideAFaceLevelKiss_FromTheParty` 1/1; `PackValidityTests` + `EncounterExposureMetadataTests` + `PreEncounterContentTests` 37/37; `StoryletSelectorTests` 32/34 (the two pre-existing stale pin/band reds). Build 0 errors.
- **Status.** Not published/restarted/seeded. Session 673b3591 remains 1.9.148 and its step-5 kiss is the defect evidence. Acceptance: republish + new session on 1.9.149 showing the covered crotch grab with the company present and no plain-sight kiss; D-446 formal/refusal/compromise/defer and the hidden-act paths remain to test. D-446 F1/F2 open, separate. Trail: `DECISIONS.md` D-460; `DRAMA-BACKLOG.md` D-460; HOLISTIC re-stamp; `artifacts/analysis/673b3591-beat-by-beat-notes.md`.

## 2026-12-18 - D-461 watch-frame witness-address corroboration (session d55745e8 step 5) - FIXED in code

- **Trigger [journal d55745e8 step 5].** Contract (positions 0/1/2): "He is in the room and excluded from it: he watches, his hands do not touch her, and he is not spoken to"; the page has Dean address Ken: "Well. One person is. But he's not going to say anything, are you." Raw verifier: `Commitment mustNotPresent` — "Dean speaks to Ken, who the contract requires be 'not spoken to'"; stored attempt `pass=true, violations=[]`, finding in `discardedMustNots`.
- **Cause [code].** `MustNotDeviations.Corroborated` resolved only `plan.Positions[0].Contract.MustNot`; "not spoken to" is a negative must-include and the deterministic matcher cannot corroborate an absence, so the finding was dropped.
- **Fix [code].** `MustNotDeviations` accepts a model `mustNotPresent` finding when a plan must-include clause contains "not spoken to" and the detail contains it; `Resolve` uses that watch clause so `RepairInstruction` names it, not the first must-not.
- **Tests.** `MustNotCorroborationTests` + `HardMustNotTests` + `MustNotPhraseTests` + `RepairLoopTests` **41/41**; new `TheWatchFramesNotSpokenTo_ConfirmsTheModelFinding_AndRepairsAgainstTheWatchClause`; build 0 errors. Wider verification run: `S4FailedActConsistencyTests` 2 reds, both pre-existing `char.becky speechProfile` / `DRAMA-SEED-001` fixture failures.
- **Status.** Code-only; no content/pack change (pack 1.9.149); no publish/restart/seed. Session d55745e8 remains evidence; new session on the republished build must show the direct address repaired or journaled as a must-not deviation, never silently dropped. Ken watching is intended (resolved setup `voyeur:true`; watch frame/husband-stance watches); the direct address is the violation. Related open: Prose `husband-stance knownToWife:false` conflicts with Becky's private "Ken is watching…".

## 2026-12-18 - D-462 act-ladder removal from the choice; hold face-level; touch continuation (session d55745e8 step 6) - FIXED; pack 1.9.150

- **Trigger [journal d55745e8 step 6].** `act.hold` 1e chosen after `act.touch.clothed` 1f; eligibility: touch `ladder:repeat (last 1f)`, variants `ladder:same-rung`; `act.hold` and `act.grind.through-cloth` eligible; agent policy proposed only `act.hold`; the hold's facade cover was the lap-level warm-up. Operator: remove the act ladder; hold is like kissing; the touch should have continued/escalated (her touching him back, him rubbing harder). [operator]
- **Code.** `LadderPolicy.Deny` only closed-by-finish; `StoryletSelector` one-per-rung/start-rung removed; `AgentPolicy` rung/start-rung removed, open-act continuation 1.25; `AgentDirector`/orchestrator open-act code; `StartRungRanking` + tests removed; top-rung finish promotion removed; `RoomGraph.FacadeFamily` 1e face-level. Content: `act.touch.clothed` base+registers allow either hand, neutral betrayal text. Pack `drama-core@1.9.150` (903 entries, hash `9fe8fa09...`); `drama-seed --check` 903.
- **Tests.** D-462 targeted union 99 / 95 passed, 4 pre-existing reds (`Select_ABandOutsideThePermittedWindowGetsZeroSalience`, `Select_APickedIneligibleStoryletFailsWithTheReport`, `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`, `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`); new `LadderPolicyTests` no-order, `AgentPolicyTests.TheOpenAct_IsPreferred...`, `FacadeCoverCapacityTests.AHold_BehindALapCover_WithThePartyPresent_IsNotDrawable`, `SceneActBudgetTests.ATopRung_NoLongerPromotesTheFinish_WithBudgetUnitsLeft`; D-461 must-not/repair 41/41; facade/room/pack/content 56/56; build 0 errors. Pre-existing party-room count red (12 vs 13) remains. No publish/restart/seed.
- **Status.** Current session d55745e8 is on the D-460 build; step 6 hold is evidence. New session on 1.9.150 must show the open touch continuing/escalating (her hand on him or his stronger touch), the hold unavailable in front of the husband/guests, no rung repeat/down/at-top/start-rung block, and the finish from the act budget/finish gate. Rung codes remain act identity/finish/staging in this cut; full removal is the next cut.

## 2026-12-18 - D-463 trail -> act + garden pair cover; D-464 watcher residue names the selected residue (session 707bef99 steps 6 and 11) - FIXED; pack 1.9.151

- **D-463 trigger [journal 707bef99 step 6].** `conceal.watcher.trail` (step 5) wrote `concealed` + `vantage` and started a `watch` thread; step 6 selected `husband.watchful` 0.8 over `act.neck.performative` 0.780075; the watch thread continued the generic watch ×3; no WatcherPov; page no act. `conceal.watcher.take` failed `fact:intimacy-step`/`fact:concealed` (not the successor). Vantage fact indoor vs garden trellis/pergola; brief exposed/cover none vs page wisteria/dark bench; room graph garden.pergola/garden.bench, house-door->bench partial, path->bench clear. [journal; operator]
- **D-463 fix [code/content].** `StoryletSelector.ApplyThread` generic-watchful exclusion under live watch + concealed husband + eligible pair act; pair act + existing WatcherPov; `RoomGraph.ReadPairCover` + `ExposureContext.RoomCover` + `SceneBriefBuilder` + `FrameBands`/`frame-covers` `pergola` partial; neutral trail vantage. No D-462 policy/take change.
- **D-463 tests.** WatcherTrailTests 6/6 incl. exact regression; new RoomGraph/ExposureState/PartyRoomGraph garden tests; D-463 union 226 / 220 passed / 6 pre-existing reds (PartyRoomGraph 12 vs 13; DeterministicVerifier private-target wording; SceneThreadTests watch.watch missing, APreSceneAct presence:wife, two consent:none); build 0 errors.
- **D-464 trigger [journal 707bef99 step 11].** `finishresolve.facial.eat`; WatcherPov contract carried the D-436 feed-only residue clause; covert named hand/cheek/lips/fingers/tongue but not cum/taste/swallow; VerificationJson attempt 1 pass:false (scene cum named once; cheek/under-eye "it"/"the streak") with no watcher finding; step Committed (separate commit-path defect). [journal; operator]
- **D-464 fix [code/content].** `ContractBuilder.WatcherResidueCoverClauseFor` selected-residue clause; feed const kept for feed; `finishresolve.facial.eat` names his cum, cheek/lip/under-eye/chin, tastes/swallows; `DeterministicVerifier.CheckWatcherResidueNaming` (cum; taste/swallow when the clause has it); exact step-11 covert test.
- **D-464 tests.** WatcherPovContractTests eat/feed; DeterministicVerifier step-11 covert; finish-residue content 45/45; D-464 union 151 / 150 passed / 1 pre-existing red (DeterministicVerifier private-target wording); build 0 errors.
- **Pack.** `drama-core@1.9.151` (903 entries, hash `978d0104b0573efc09563b781e6215041a0032c76a025da605c293979df2ade3`); `drama-seed --check` 903. No seed/publish/restart.
- **Status.** New session on 1.9.151 owed; current 707bef99 on 1.9.150. D-462 unchanged; D-464 watcher fix included; step-11 commit path/step-10 finish location remain separate.
## 2026-12-18 - D-465 finish selection: permitted menu + wife heat + model chooser (session 707bef99 step 10) - IMPLEMENTED; pack 1.9.152

- **Trigger [operator; session 707bef99 step 10].** The wife is the scene's initiator; the finish landing must be a model/agent choice from the permitted menu with scene context, not the D-219 tier-weighted draw. The facial is an intense ending; a handjob should ordinarily land on her hand or in her mouth. Hand/ground landings were missing; the facial was reachable from manual/grinding.
- **Code.** `FinishSelectionPolicy` (0.65 threshold; wife-actor `WifeHeat` with recorded privacy; `PermittedMoves`; `ChoiceFor`); `FinishMoveSelector.Permitted`/`ChoiceFor`, legacy `Select` no longer used by the finish path; `FinishMove` content `Intense`/description; `IntensityExecutor.ReadContext` actor/partner/privacy overload; `IFinishMoveChooser`/`DramaFinishMoveChooser` over `DramaRender` with the first-time directive and journaled call; explicit DI; orchestrator async choice before the contract, same choice for contract/fact, `StoryletSelector` heat-gated eligibility; first-time block moved before the choice. [code]
- **Content.** `finish-locations`: facial/pearl only oral/penetrative, `Intense: yes`; On Hand/On Ground added (manual, non-submission, tier 1, Requires: nothing). `finishresolve.hand.wipe`, `finishresolve.ground.leave`. `finish.him` external-landing wording includes her hand/the ground. Pack `drama-core@1.9.152` (905 entries, hash `2cd36f8730a6f592957e924ddbd26118aa644a06fcf0944231eba940ab699e56`); `drama-seed --check` 905.
- **Tests.** Build 0 errors; D-465 target 78/78 (FinishMoveSelectorTests, FinishOutcomeSpaceTests, FinishSystemS1Tests, FinishResolvePreconditionTests, DramaFinishMoveChooserTests, FinishBeatPlaceTests, FinishStagingInheritanceTests); `FinishChoiceFirstTimeTests` 3/3; the two new `FinishContractDirectnessTests` hand/ground landing cases 2/2 (the file's stale "He drives into her..." expectation remains a pre-existing red); D-463 union 226/220/6 known reds; D-464 union 151/150/1 known red. The broad Finish-name filter has unrelated pre-existing reds and is not the proof. No seed/publish/restart; session 707bef99 stays on 1.9.150.
- **Status.** Implemented; new session on 1.9.152 is the acceptance. Step-11 pass:false Committed state is a separate commit-path defect; D-462/463/464 untouched.

## 2026-12-19 - D-466 post-encounter/re-entry first slice (session 707bef99; scope-corrected) - IMPLEMENTED; pack 1.9.154

- **Trigger [journal; operator].** Session 707bef99 head 19, pack 1.9.150: after the finish closed the encounter at step 10, steps 12-19 stayed in conceal/compose/world beats under the old encounter/other/finish/concealed intent; the other man made no proposal; the world lane 0.35x under the live conceal thread; wife.composes fell flat -> noticed and the return-settle kept repeating; no realization. Operator asked for the post-encounter phase (A+B): compose/regular life preserved, realization exit, next approach; then scope corrections: other man explicitly away for return/compose (temporary), realization stat-dependent/generic + next intents for all actors, card table optional/not forced, generic world events only, and no wife-reawakening arming (1.23 observation only).
- **Code.** `EncounterPhase.PostEncounter`; `PostEncounterState` (Active/Stage/ReturnStep/beats/Composed/Noticed/WorldWindow/GotAway/ModeArmed/Crossed/OtherManAway/actual Knowledge+Stance/stats/Terms/AftermathIntent/NextIntent/NextIntents); `StoryletSelector.ApplyPostEncounterPhase` serial (compose -> generic world -> realization) + realization reservation; `ApplyReturnSettleReservation` skipped in PostEncounter; `ApplyThread` world cap 1x and realization survival; `SceneThread` content:realization -> Social and `[Social]=[Conceal]` (D-188 exposure/social unchanged); `AgentDirector`/`AgentTurnInput.OtherManAway` + selector block with `post-encounter:other-man-away`; orchestrator Terms use real `SituationKnowledge`/`SituationStance`, post `aftermath` intent, next intent rebuilt; `ActorIntent`/`ActorIntentKinds` and `PostEncounterState.NextIntents` for wife/husband/other/guests-world (B-state only). [code]
- **Content.** `got-away` FactType; generic/stat-dependent `wife.realizes` (writes only got-away; no stat buffs; no mode arming; no at-table/card-table requirement; window = scene-beat/gathered/joined-activity/game-played); `wife.composes` adds `not exists(noticed)`; eight generic world/ambient events (ambient light/hour, weather; guest arrives/departs; background conversation/activity; regular-life message; interruption); temporary `a-card-table` removed; Party cards/game-room/publicfacade optional; no Party-specific engine branch. Pack `drama-core@1.9.154` (915 entries, hash `6605532f226f52456ff17af8f9c1884453adaa6a961f2f0be3c9c1bc05d5b7d9`); `drama-seed --check` 915. [code; content; pack]
- **Tests.** Build 0 errors. D-466 own 10/10: `PostEncounterTests` (return phase, realization exit, actual Secret/Watches, aftermath vs rebuilt next intent, phase allow-list/serial/realization, other-man-away selector + AgentDirector, world 1x under live conceal, per-actor next intents, mode not armed/1.23) and `PostEncounterContentTests` (generic/stat-dependent realization + exit fact, compose one-shot, generic world events/no forced card table, realization resolves Conceal/direct/invitation reopens, D-188 intact). Regression union (EncounterPhase/ReturnSettle/SceneThread/ArenaChooser/AftermathFamily/PartyRoomGraph/DisplayPretends/WatcherTrail/WatcherPovContract/DeterministicVerifier/D-465 finish classes) **292 / 279 passed / 13 pre-existing reds**: PartyRoomGraph 12 vs 13; DeterministicVerifier private-target wording; SceneThread watch.watch missing, APreSceneAct presence:wife, Selector_ThreadBias, Selector_NoThreadState (two consent); EncounterPhaseTests ANonAct/TheManager (approach-serves-in-pre-scene fixture expectations); ArenaChooserTests LevelProofA/B/C/F (prologue-locations fixture); FinishContractDirectness stale "He drives into her..." expectation. D-465 finish target passed; D-463/D-464 watcher tests pass except the known deterministic private-target; D-188 `AnExposureThread` passes again (the temporary `[Exposure]=[Social]` was removed). [code; journal]
- **Status.** Implemented; pack 1.9.154. No seed, publish, restart or new session. Session 707bef99 remains on 1.9.150; new session on 1.9.154 is the acceptance. Not night-accepted. D-462/D-463/D-464/D-465, step-11 pass:false commit path, finish selection, full situation/configuration model and wife-reawakening end-game untouched/out of scope. Open questions for the operator: ActorIntent schema (curiosity/satisfaction/one-time-ness), intent-to-selection wiring (current B-state only), guests/world actor shape, other man's away as phase rule vs physical absence, later wife-knows/threesome/open-watch + wife-reawakening end-game discussion.


## 2026-12-19 - D-467 post handoff, D-446 F1/F2 + act target response, D-443 partial, husband participant - IMPLEMENTED (partial D-443); pack 1.9.155

- **Trigger.** D-466 operator review: the `ActorIntent`/`NextIntents` projection has no decision job and must be retired; D-446 F1/F2 and band/higher-act target response were open; D-443's agency and D-405 action direction are requirements; the husband is a full participant; the north star stays (engine keeps trying; a soft no is a verdict).
- **Landed [code/content].** D-466 `ActorIntent`/`NextIntents`/`NextIntent` removed; after `got-away` the orchestrator uses normal `EncounterIntentBuilder`; active post uses `AftermathIntent`. F1 display accept/stop condition; F2 gate act-own target response before display/formal/crossed; `AdvanceResponse.KindOf` treats ladder acts as `Act`; target verdicts at the act band; higher-act/band-1 and non-accept tests; `AgentPolicy.PursueSex` prefers acts; `act.kiss.other` and `act.touch.clothed.other` other-initiated; `EncounterPhasePolicy.Serves` and `AgentPolicy.HisAgenda` align the husband's existing participant content.
- **Tests [code].** Build 0 errors. Main targeted 152/152; D-465 target 77/77; D-463 union 220/226 (6 known pre-existing); D-464 union 150/151 (1 known); PackValidity/`drama-seed --check` 917. Pre-existing reds: ActFamilyHygiene mojibake, ActMechanics missing `finish.penetrative.her`, SceneFrameContent key count 8/9, S4/D142 fixture `speechProfile`/`hallway`, StagComplete missing theme/arc, EncounterPhase ANonAct/TheManager, AgentDirector manager-veto, FinishContractDirectness, DeterministicVerifier private-target.
- **Unproven/remaining.** Full D-443 ladder act content/action-direction rewrite; higher-act/other-man parity; D-446 rendered band-1 response/headless; husband group/watch/threesome configurations; wife-reawakening end-game. No seed/publish/restart/new session; DB pack 1.9.153, session 6cdd3511 head 2; 707bef99 1.9.150 head 19; new 1.9.155 session is the acceptance.


## 2026-12-19 - D-468 full actor-owned ladder - IMPLEMENTED; D-443 closed; pack 1.9.156

- **Content.** All 30 original base acts and 90 registers have an actor-authored other-man-initiated form. New other bases + registers (grind.bare, grind.her, grind.through-cloth, manual.mutual, oral.mutual, penetrative.lap, penetrative.ride, gaze, hand-brush; 36 new files) and kiss.other/touch.clothed.other registers (6 files); 16 male-action base families/register files switched to other (64 files). Manual.him/oral.him paired with manual.her/oral.her; show.him other. D-405 hand-brush both directions.
- **Tests.** `ActAgencyContentTests` pack-wide coverage; `SiblingInterestLint` 11 new counterpart pivots; `ActFamilyHygiene` 108; `PackValidity` role-aware hand-brush. Requested main filter 108/109: only pre-existing `NoPackEntryCarriesMojibake` (new acts not listed). D-465 target 77/77; D-463 union 220/226 (6 known); D-464 union 150/151 (1 known); `drama-seed --check` 959. Test project build 0; full solution build blocked by unrelated modified Web Razor files `DramaWorkspace.razor`/`RolePlaySessionsList.razor`.
- **Pack/state.** `drama-core@1.9.156` (959, `61f29626c7f3d90e0f8eeee11d09b86e376b446a3aa098073e4138b84263a0fc`). No seed/publish/restart/night. DB pack 1.9.155 (session 000a9620 head 14; 707bef99 head 19; 6cdd3511 head 26); 1.9.156 not applied.
- **Remaining.** D-446 rendered band-1 response/headless; the wife has no mirrored male-action families (D-405 action owner); full configurations/wife-reawakening out of scope; pre-existing reds (mojibake, ActMechanics missing finish.penetrative.her, SceneFrameContent count, S4/D142 fixture, StagComplete missing theme/arc, EncounterPhase, AgentDirector, FinishContract, DeterministicVerifier).

### D-468 build-state note (same day, concurrent edits)

After the D-468 targeted run above, unrelated concurrent edits changed `DreamGenClone.Web/Components/Pages/DramaWorkspace.razor` and `RolePlaySessionsList.razor` (full build: `beatIndex` duplicate/unassigned; `EventCallback` conversion) and `DreamGenClone.Tests/RolePlay/Drama/Ui/DramaSessionInspectorDirectorPanelTests.cs` (missing `RolePlayTestDoubles`/`DramaStepCatalogBuilder`; fallback test build). No D-468 file is in those errors. The D-468 results above are from the last clean test assembly before those edits. The D-468 content pack and targeted results remain; the full solution/test compile is currently blocked by those unrelated edits.

## 2026-12-19 - D-469 watcher return ends the watch (session de368fa1) - IMPLEMENTED; no pack change

- Trigger `[journal; code]`: de368fa1 on 1.9.156; post boundary 13/14; step 15 `wife.composes` failed `thread:watch` (live Watch from 7, continued by `conceal.watcher.return`); world movements 15/16; compose 17; `wife.realizes` 18. The new acts and target response were live in steps 4/5/8/9/10; finish On Hand at 11.
- Fix `[code]`: `SceneThread.Read` ends a live Watch thread on `watcher-returned`; `SceneThread.WatcherReturnedFactType`; test `Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread`.
- Verification `[code]`: build 0; D-466 own 13/13; D-465 77/77; D-463 union 221/227 (6 known pre-existing); D-464 150/151 (1 known); D-468 108/109 (1 known). No pack change; 1.9.156. No seed/publish/restart; current runtime predates the fix.

## 2026-12-19 - harness validation series (D-465–D-469; up to 10 x 20 beats)

- Run 1 `acfb85e2` (default Party, seed 20261219) stopped at step 13 `conceal.watcher.trail`: D-059/D-068 length-only + watcher cover 174/180 + previous-page replay classed Continuity. [journal]
- Run 2 `52bf43ca` (wife.uninhibited/high-libido, husband.oblivious, seed 20261220) stopped at step 7 `brief.slip-away.hungry`: length-only 271/280 + a Worn-dress "falling back" wardrobe read. [journal]
- **D-470** verifier prompt clarifications (general previous-page clause = Commitment; a worn garment falling back = adjustment); `DramaVerifierClientTests` 15/15. [code]
- Run 3 `31c8b503` (same receptive profile, seed 20261221): 20 committed beats, no verification failure; actor-owned acts 4/6/7/15/16/18, D-466 compose→world→`wife.realizes`, next approach 15-20; finishes `On Tits`/`On Hand`. No watcher/D-469. [journal]
- Run 4 `3d42f879` (wife.uninhibited/high-libido, husband.observer, seed 20261222): step 7 `conceal.watcher.trail` committed; step 8 `act.touch.clothed.other.performative` failed on a wife-private name slip ("Ken" for Dean) after the clothing attempts; no finish, no D-469. [journal]
- Notes: `artifacts/analysis/acfb85e2-*`, `52bf43ca-*`, `31c8b503-*`, `3d42f879-*`. No seed/publish/restart; no night acceptance.

## 2026-12-19 - harness validation series continued (D-471–D-474)

- Run 5 `f756109b` (wife.uninhibited/observer, seed 20261223) stopped at step 6 brief.slip-away: black dress recorded Removed but shown "fell back into place"; true WardrobeContinuity positive (the D-470 verifier text distinguishes Worn). [journal]
- Run 6 `5ffea40b` (watchful, seed 20261224): 20 beats; watcher trail 7, finish 11, watcher-returned 13; D-469 watch end works; no realization because the D-466 content required `other`/`crossed`. [journal]
- Run 7 `8c252f23` (seed 20261225): 20 beats; watcher path; realization still blocked by husband role/gate; D-471. [journal]
- Run 8 `8f29d227` (seed 20261226): 20 beats; watcher path; realization/composes failed preconditions with no `crossed`; **D-473** removed the D-443 `crossed` gate from the D-466 compose/realization. [journal]
- Run 9 `2348bd2d` (seed 20261227): stopped at 14; `wife.realizes` selected after D-473 but failed a locationDrift ("The Den" vs Living and Dining Room) and had been offered on the return beat with no post-return world; **D-474** gates realization on `WorldWindow` and reserves world first. [journal]
- D-471/472/473 content changes in pack 1.9.157/158/159; D-474 phase code; PostEncounter tests 13/13; source copy `harness/d471-source` seeded; app dev DB and runtime untouched. Run 10 `d474-iter10` is the final validation session.

- **Run 10 `2371f599`** (watchful, seed 20261228), 20 committed beats, no verification failure: watcher trail 7 -> finish 14 (On Stomach, grinding) -> watcher-returned 16 -> finishresolve.return 17 -> world.movement.wife-garden 18 -> **wife.realizes 19** (`got-away` `{a, what}`) -> **wife.pursue.patient 20**. This closes the D-466/D-469 watcher post-encounter validation: the D-469 watch end no longer blocks the phase; D-471/472/473 remove the other/husband/`crossed` gates; D-474 enforces the world beat before the realization. No seed/publish/restart of the app; final pack `drama-core@1.9.159`, source copy `harness/d471-source/session.db`.

## 2026-12-19 - D-475 clothed-touch endowment perception and reaction (operator session c3bc9d81 step 4)

- **Trigger [journal].** c3bc9d81 step 4 `act.touch.clothed.other.performative`: Becky's palm on Dean's trousers; her private said "I don't know the shape of him yet"; Dean's CHARACTERS body is "a long, thick cock" (endowment 72/76), but the act contract asked for no endowment reaction and the wife's position BODIES (D-172) carried only her own body.
- **Fix [code/content].** All eight `act.touch.clothed` variants: scene must-include + mechanics.response for her reaction to the size/weight through the cloth and her want to see/touch it bare. `ContractBuilder.WifeClothedTouchEndowmentClause` adds the wife-only private directive with the target actor's own `sex.endowmentLength/Girth` bands (72/76 -> Long/Thick), the tangent of the cloth and the anticipation; D-172's tactile exception is only the endowment, the rest of the body remains sight-gated. Pack `drama-core@1.9.160`.
- **Tests [code/test].** `ClothedTouchEndowmentTests` 8/8, `WatcherPovContractTests` 39/39, `PackValidityTests` 9/9. No seed/publish/restart; the app session c3bc9d81 is pre-fix evidence; a new session is the acceptance.

## 2026-12-19 - D-476 open-act register continuity (c3bc9d81 step 6)

- [journal] Step 5 `act.touch.clothed.hungry` (wife) wrote act-register hungry but no intimacy-step (rung not verified); step 6 `act.touch.clothed.other.hesitant` (other) landed intimacy-step 1f. `.other.hungry` was eligible with equal utility; the D-462 open-act continuation matched only the code and the D-458 seed tiebreak picked hesitant. The suffix registers are tone variants, not a progression.
- [code] D-476: `ActRegisters.LatestKind`; `OpenActRegister` through `SceneSelectionContext`/`AgentTurnInput`/`AgentPolicyInput`; `AgentPolicy.RegisterContinuation` 1.10 preference for same code + same register; preference not exclusion; content/pack unchanged. `AgentPolicyTests` register test passes; two `AgentDirectorTests` reds are unrelated to this path. New-session acceptance owed after republish (D-475 pack 1.9.160 still needs seeding).

## 2026-12-19 - D-477 watcher-return must not reopen the watch (c3bc9d81 step 15)

- Docs D-466: post-encounter serial composure/read -> world/ambient/timetable -> realization. Step 15 played `world.movement.wife-garden`; `wife.composes` had failed `thread:watch`; step 16 realized. [docs; journal]
- Step 13 `conceal.watcher.return` wrote `watcher-returned` and a same-step `thread-start watch` scene 0; D-469 ended the old watch but the new same-step start re-opened it. [journal; code]
- D-477: `SceneThread.Read` ignores a watch start at or before the latest `watcher-returned` step. New test passes; the D-469 test passes; 4 known pre-existing SceneThread reds. No content/pack change; D-475 1.9.160/D-476 stand; republish + new session for acceptance.

## 2026-12-19 - D-478 post-encounter world beats plural and other man away through the World

- Operator: the docs require world/regular-life beats and the other man out for a few beats; the first slice was one world beat/return at the World and looped too fast into the next encounter. [docs; operator]
- D-478: `WorldBeatsBeforeRealization = 2`; `OtherManAway` true in Settling + World; `BindsTheOtherMan` any beat binding the other man (world included); he returns after the realization for the next approach. D-466 one-world/return-at-World superseded; ENCOUNTER-ENGINE-REFERENCE, TIME-AND-OCCASIONS, ENCOUNTER-STATE-MACHINE and DRAMA-ENGINE-INTENT updated.
- `PostEncounterTests`/`PostEncounterContentTests` 13/13 (the D-466 tests updated to two world beats and the other away). No pack change; D-475 pack 1.9.160; D-476/D-477/D-478 code; app not republished; new session owed.

## 2026-12-19 - D-479 regular-life couple-time in the D-478 window (run 4 c91c4c20)

- [journal] Run 4 step 12 `wife.composes` -> step 13 `husband.couple-time` -> step 14 `wife.realizes`; the couple-time writes `advance-refused` + `thread-start social`, not the generic world facts. The D-478 window allowed the realization after one regular-life beat. [journal: c91c4c20 steps 12-14]
- [code] D-479: `PostEncounterState.Of` counts `thread-start` `kind: social` as a D-478 world/regular-life step; the compose's `thread-start conceal` is excluded. New `PostEncounterTests.ThePostEncounterPhase_DoesNotRealizeAfterOneRegularLifeCoupleTime`; 14/14 with `PostEncounterContentTests`.
- D-478 world-movement path validated in run 3 (compose 14, world 15/16, realization 17); run 5 `e39f735e` failed at genesis GEN-007 (routine sex-life profile). No pack change; republish/new session owed.

## 2026-12-19 - D-480 D-479 phase proof

- [code] `PostEncounterTests.ThePostEncounterPhase_ReservesTheNextWorldBeat_InsteadOfRealizingAfterOneCoupleTime`: with the run-4 compose/couple-time fact shape, the phase excludes `wife.realizes` (`post-encounter:world-reserved`) and selects `world.regular`. `PostEncounterTests`/`PostEncounterContentTests` 15/15.
- The 5th harness session was GEN-007 at genesis (profile), so the 5x20 validation is incomplete; replacement needs operator authorization (a sixth invocation).

## 2026-12-19 - D-492 bent-over staging and the penetrative body-word clause (app session 933d9c50 step 27)

- [journal] App session `933d9c50` step 27 (`act.penetrative.bent-over`, pack 1.9.166) failed 3 attempts: the plan staged `Cowgirl`/`Missionary` while the act's own body says "she is on her feet, bent over, him behind her"; all attempts also failed the body-word clause because the prose used "cunt" against "her pussy" (the prompt allows "pussy/cunt").
- [code] `ActStaging.ChooseForAct` maps `bent-over` -> `Standing Rear Entry` -> `Over the Edge` -> `Standing` -> `Doggy Style`; the generic 6x-8x `ContactNaming` clause is "his cock, her pussy/cunt". Pack 1.9.166 unchanged.
- [test] New `ActStagingTests.TheBentOverAct_IsStagedBentOver_NotAstrideOrOnHerBack`; related staging/body-word tests 5/5. Pre-existing unrelated reds: three `ActStagingTests` undress/garment failures (D-427) and `SceneFrameContentTests.FrameCovers_TheVocabularyAndTheCodeAgreeOnEveryKeyAndLift` (pack 9 frame-covers vs code 8).
- The pair conceal frame and watcher covert first-person violations are writer/verifier compliance with clauses already in the contract; earlier watcher beats in the same session passed them. No app seed/publish/restart; acceptance is a rebuild plus a new session.
## 2026-12-19 - D-493 standing/ride/legs-up/pounding act-id staging maps (app session 933d9c50 step 39)

- [journal] App session `933d9c50` step 39 (`act.penetrative.standing.performative`, pack 1.9.166) failed 3 attempts: plan staged Cowgirl ("astride him, facing him", "She sets the rhythm") while the prose followed the act's lifted-against-the-wall body. Step 39's contract shows the D-492 "pussy/cunt" clause (D-492 build live); step 27's third attempt committed `act.oral.her.hungry`.
- [code] `ActStaging.ChooseForAct`: `ride` -> Cowgirl/Reverse Cowgirl/Amazon/Seated Lap; `standing` -> Suspended (Lifted)/Against the Wall/Standing; `legs-up` -> Butterfly (Legs Raised)/Piledriver/Missionary; `pounding` -> Doggy Style/Against the Wall/Standing/Prone Bone/Butterfly (Legs Raised)/Missionary (never her on top). Pack 1.9.166 unchanged.
- [test] New `TheStandingAct_IsStagedLifted_NotAstrideOrOnHerBack`, `TheRideAct_IsStagedOnTop_InEveryRegister`, `TheLegsUpAct_IsStagedLegsRaised_NotFlatOnHerBack`, `ThePoundingAct_IsNeverStagedWithHerOnTop`; new/related staging tests 9/9; build 0 errors. No app seed/publish/restart; running app needs a rebuild for D-493.
## 2026-12-19 - D-494 SPEECH prompt instruction rewrite (operator, app session 933d9c50)

- [journal] Step 38 prompt: "Becky speaks now - how much: unrestrained - sustained explicit demands, praise and claim; the words: suggestive, indirect; the husband: may be brought up, compared, or claimed against." Operator: incoherent, not proper prompt instructions; elaborate every setting; all modes; review the D-437 spec.
- [code] `SpeechBands` per-speaker Amount/voice (V0-V5, vocabulary left to X), Vocabulary (X0-X3), Husband (all modes; active Compare/Humiliate must compare/claim aloud in the spoken lines, not only private; Mention is a passing-fact allowance; None/inactive no reference); composition rule V5/X1 and V1/X3; names from the cast. `DramaScenePromptBuilder` prints the composition rule.
- [content] `EngineSettings.sectionBudgets.speech` 2000 -> 4000; pack `drama-core@1.9.167` (959 entries, hash `88c63d54186429197b72a6285ca74b810191feadc285a3b9ee651c6d2521440d`). The two-speaker section is 2136 chars.
- [test] New `SpeechBandsTests`; `DramaScenePromptBuilderTests` active Humiliate and two/three-speaker budget; prompt/pack union 162/162; build 0 errors. Prompt-only; no verifier must-include. No app seed/publish/restart; acceptance rebuild + reseed + new session.

## 2026-12-19 - D-495 all physical traits and the wife's two-men knowledge block (operator, app session 933d9c50)

- [journal] Step 38 CHARACTERS for Dean/Becky omitted sexual confidence, oral skill, clothing style, attractiveness and authored face/body fields; the wife's prompt had only her own BODIES; operator: all of Dean's/Ken's endowment + sexual-performance bands always (Ken always, Dean after Becky crosses), and all of Dean's/Becky's physical traits in the prompts.
- [code] `CharacterDescriptionBuilder.Text` emits every authored physical trait; `AppearanceText` is the observable-only split. New `WifeCharacterKnowledge.Build(catalog, state)` builds the two-men block; the husband's full Text always; the other man's full Text after `PostCrossing.HasCrossed`, appearance-only + note before. Shared scene gets "WHAT <wife> KNOWS OF THE TWO MEN"; the wife's position gets "WHAT YOU KNOW OF THE TWO MEN". Scene CHARACTERS and SELF use the full Text.
- [test] `CharacterDescriptionBuilderTests` (Dean/Becky/Party Becky, AppearanceText split), new `WifeCharacterKnowledgeTests` (before/after crossing), `DramaScenePromptBuilderTests` (wife-knowledge section), `DramaPromptBuilderTests` (known-characters section); prompt/pack union 162/162; build 0 errors. Known pre-existing red: `DramaStepOrchestratorTests.PlayStep_ExtractionWithOneInvalidFact...` (place clause vs scripted prose), not this change. No app seed/publish/restart; acceptance rebuild + reseed 1.9.167 + new session.
## 2026-12-19 - D-496 state guides, physical-trait directives, full PRESENT casting and the pair crossover

- [journal] The app prompt showed raw `STATE IN WORDS` keys, labels-only `CHARACTERS` bands, and a `PRESENT` with only the personality; the operator ruled the state needs a usable format, the physical bands are "concept and idea brainstorming not direct instructions", and the traits must show in all prose especially sex (Dean knows the tightness/wetness; she orgasms regularly with a skilled lover).
- [code] `DimensionBandWord` label/use; `dimension-bands` `use:` guides; `DimensionBandLexicon.Line` label + band + use; `DimensionBandPurpose` lead. `SexualTraitGuide.Summary` appended to `CharacterDescriptionBuilder.Text`; `SexualTraitGuide.Pair` in `WifeCharacterKnowledge` after the crossing; `PRESENT` prints every genesis layer plus voice, no preset id. `AppearanceText` unchanged observable-only. Pack `drama-core@1.9.168` (959, `9d3a6ac50e816339fcef7cfead85e8df0e9d4358108cec649580a3609e236c2e`).
- [test] `SexualTraitGuideTests` (4), updated `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests`, `DramaScenePromptBuilderTests`, `DimensionBandLexiconTests`, `PackMappingAuditTests`; prompt/state/guide 92/92; broader prompt/wiring/pack 124/126 (2 pre-existing pack-audit reds: `conceal.watcher.return` relocation, `wife.realizes` unknown `thread-start`); orchestrator 12/13 (known pre-existing place-clause red); the seeded FirstRunFixture fails at genesis load on its stored `char.becky` missing `speechProfile` (fixture/seed, not this code); build 0 errors.
- [open] No app seed/publish/restart; acceptance rebuild + reseed 1.9.168 + new session. The `STATE RIGHT NOW` AffectMood prose is unchanged; the pair line is in the scene and wife's prompt, not in Dean's private prompt.
## 2026-12-19 - D-497 the engine intent block is removed from the prose writer templates

- [code] `DramaScenePromptBuilder.SceneTemplate` and `DramaPromptBuilder.RendererTemplate` carried the `THE ENGINE'S INTENT (every call)` block (manager decides, gates route, warm-up ladder, no refusals). The operator ruled it is their intent to the engine/agents, not a writer instruction and does not help the prose.
- [code] Removed the block from both templates; the writer identity, hard constraint, priority legend and contract/style rules remain. `AGENTS.md` and `DRAMA-ENGINE-INTENT.md` updated to say the prose templates do not carry it; the intent page remains the engineering north star.
- [test] New `PromptPreambleTests.TheWriterPrompts_DoNotCarryTheEngineIntentBlock`; existing preamble tests pin identity/hard constraint/priority. Prompt preamble/builder tests **83/83**; build 0 errors. No content/pack change; no seed required for D-497. No app publish/restart; rebuild needed for acceptance (the combined tree also needs the D-496 pack 1.9.168 seed).
## 2026-12-19 - D-498 arousal drift b:self guard and AffectMood/D-169 band alignment

- [journal] Session `933d9c50` step 40.2 prompt: `STATE RIGHT NOW` Dean "not aroused yet" while `STATE IN WORDS` Dean `affect.arousal=warm and rising`; step 39 state 35.2; step 40.2 plan 444->457; step 39 intimacy-step `{a: Becky, b: Dean}`. The old guard checked only `a:self`, so the 13-minute -2/hour drift took Dean to ~34.77; AffectMood's 15/35/60/75 vs D-169's 34/67 puts 34.77 in the 34-35 gap.
- [content] `drift.affect.arousal.md` now requires both `a:self` and `b:self` intimacy-step guards >=60; pack `drama-core@1.9.169` (959, `ecd8c3b9679b2a976721631452bd51154012a50390fc997f3a595acdd6bc35a4`). [code] `AffectMood.Arousal` main bands 34/67; removed the 60 "already aroused" band and moved the top from 75 to 67; 15-33 and <15 remain low subdivisions. `AffectMoodTests` pins 33/34/66/67; new `ArousalDriftGuardTests` proves the participant guard and the guest contrast.
- [test] Changed mood/drift/pack set **19/19**; broader `45/51` with 6 pre-existing reds: 3 `DriftApplierTests.ArousalDrift_*` (superseded D-064 proportional rule; authored perHour -2/hour), 2 `PackMappingAuditTests` (`conceal.watcher.return` relocation; `wife.realizes` unknown thread-start), 1 `D137MoodVoiceTests.RealStep...` (seeded `char.becky` missing `speechProfile`). Build 0 errors.
- [open] No app seed/publish/restart; running app old build/1.9.166. Acceptance: rebuild + reseed 1.169 + new session; do not seed 1.169 into the old app build (pre-D-496 parser rejects the `use:` guides). D-498 supersedes D-496's 1.168 acceptance pack reference.
## 2026-12-19 - D-499 trait guide/pair completeness, conditional skill clause, mapping and article fixes

- [code] `SexualTraitGuide.Pair` now prints all authored traits both sides (his skill/drive/confidence/oral/cock/stamina/recovery/finish; her skill/drive/confidence/oral/cunt/sensitivity/lubrication/orgasms); the "with a lover this skilled" phrase is used only when his skill is top, and Multi-orgasmic also requires top stamina/recovery; non-top says "his skill is {value}" and "not more than he is bringing". Exact orgasm meanings (Above average no longer multi/easy), `DriveMeaning` full-prefix fix, `EndowmentPhrase` a/an shared with `CharacterDescriptionBuilder`'s raw Body line. `SexualTraitGuideTests` use fixed attribute overrides and add pair-field, average-skill, Very low/high drive, Above average orgasm and above-average endowment cases.
- [test] Guide/character/wife/scene/position prompt set **96/96**; D-498 mood/drift set **19/19**; wiring+orchestrator **14/15** (known pre-existing place-clause red). Existing reds: 3 `DriftApplierTests` (D-064 proportional rule), 2 `PackMappingAuditTests`, seeded `D137MoodVoiceTests.RealStep`. Build 0 errors.
- [open] No content pack change (1.169 remains); no app seed/publish/restart (old build/1.166). Guide wording and `PhysicalAttributesCatalog` options remain code; proposed content trait:option guide + content option lists to make meanings/new options data-only; new physical trait fields need schema/editor/code. Rebuild required for the code; seed 1.169 after the rebuild for D-496/D-498.
## 2026-12-19 - D-502 display.reach-up observer husband, brief-answer stop and wardrobe-agnostic reach (session 72718500 step 3)

- [journal] Session `72718500-a09a-4b56-afd0-1b77427aebec` step 3 (`display.reach-up`) failed `DRAMA-VER-001` after 4 attempts: `[Tempo] stopOverrun` (the page ran past the display into the next exchange) and `[Perception] knowledgeOutsideView` on Ken (`e5043e83-e414-4ced-9f79-239623df0ab3`). The plan's `displayWitness` for Ken was `knowledgeMode: auto`, `perception: misses`, `knowledge: miss`, `response: misses` (draw 0.8744 > propensity 0.8363), so the husband contract was "does not register the display" while the prose had him watching; the operator also ruled the reach must be generic over a dress/skirt/pants/shirt rather than assuming a top lifts to bare the midriff.
- [content] `content/drama/Storylet/display.reach-up.md`: add `display:knowledge-knows-she-does-not` (D-449 observer mode); stopCondition allows the other man's brief closing answer (a look, a lifted glass, a shift in how he watches, a step away) and forbids any exchange beyond it, a bottle handover or a new arrival; title/description/mustInclude now make the clothes give according to what she wears (shirt off the waist, dress/skirt hem up the thigh, top/bodice tight across the chest) and show bare skin fitting the outfit. Pack `drama-core@1.9.170` (959 entries, hash `0c1fdd121215d39f537600631c4fdd7aa0b4ffafa02f56ff1a2bc1b31ead5d74`); `drama-seed --check` validates 959; `drama-seed` upgraded the dev DB (`upgraded=1` display.reach-up, `skippedOperatorEdited=2`, `unchanged=956`; catalog `display.reach-up` v12 verified with the new tags/stop/text).
- [test] Updated `ExhibitionismCompleteTests.EveryDisplayAct_UsesTheWitnessSeam_AndOnlyTheKnowledgeAndObserverRowsCarryAKnowledgeTag` to admit the two observer-mode plain entries; `DisplayContentTests` + `PackValidityTests` + that test + `ComposedPromptMatrixTests` **30/30**; build 0 errors. Pre-existing reds separate: `DisplayPerceptionDecisionTests.AnInattentiveHusband_MissesTheDisplay` and `AnAwareHusband_WhoExplainsItAway_GetsTheExplainAwayResponse` still use `display.kneel` as an optional row, `ExhibitionismCompleteTests.TheEntryActsFireFromStateAndTheChainIsReachableEndToEnd` (D-340 `together`/concealed chain), 2 `PackMappingAuditTests` (`conceal.watcher.return` relocation, `wife.realizes` thread-start).
- [open] Content-only; converter still emits the generic display stop/tags and old reach-up text; dev DB seeded to 1.9.170; no app publish/restart; new session on `drama-core@1.9.170` is the acceptance.
## 2026-12-19 - D-503 scene handoff must not copy the previous page's closing paragraph (session 72718500 step 10)

- [journal] Session `72718500-a09a-4b56-afd0-1b77427aebec` step 10 attempt 3 (`act.grind.bare.other`) failed `DRAMA-VER-001` after 3 attempts: `[Continuity] mustIncludeMissing: Continue: ...` because the scene opened with step 9's closing paragraph verbatim ("“Not stopping,” Dean said, and his hips kept their quick time... and did not care."); attempt 2 also replayed the turn onto her back. The handoff block immediately before the contract read "Begin this page on the last sentence of this paragraph:" followed by that paragraph.
- [code] `DramaScenePromptBuilder.SceneHandoffLead` now says the paragraph is where the previous page ended, forbids repeating/quoting/paraphrasing it, and tells the page to open on the next action or sentence; `SceneContinuationRule`, `ScenePairContinuationRule`, `SceneWatcherHandoffLead`, STYLE continuation and the contract Format line say the same. `VerifierPromptTemplate` REWIND names the previous page's closing sentence or paragraph replay as a restart (the handoff paragraph is context, not a line to reproduce); D-450's literal `Continue:` guard remains.
- [test] Updated `DramaScenePromptBuilderTests.TheContinuationHandoff_IsOnlyTheFinalParagraph_AndIsTheLastBlockBeforeTheContract` and `DramaVerifierClientTests.ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause`; targeted prompt/verifier/parser/repair-loop **77/77**; build 0 errors. No content-pack change.
- [open] Code only; a republish/rebuild + retry/new session is the acceptance (the running app is the old build and step 10 is terminal). Open observation: attempt 2's turn-onto-her-back replay came from the generic act staging transition clause despite the previous page already being in `Missionary`; not changed in D-503.
## 2026-12-19 - D-504 the hand finish is the handjob's release, not a landing spot (session 72718500 step 11)

- [journal] Session `72718500-a09a-4b56-afd0-1b77427aebec` step 11 (`finish.him`, finish-choice `On Hand`) wrote the hand as a landing: "I want it on my hand, come on, give it to me", "Yes, on my hand, all over my hand", "Look at what you did to my hand", "I'm going to sit here with your cum on my hand". The contract had "The finish: he comes on her hand." and the storylet mustInclude listed her hand with the Facial/ground withdrawals.
- [code] `ContractBuilder` special-cases `On Hand`: "The finish: she brings him off with her hand - the handjob is the act that finishes him, not a landing he pulls out to aim at; she can ask for it and talk dirty, and the cum ends up in her hand as a consequence of her strokes." plus mustNot "a landing aim at her hand, or a line asking him to come on her hand - her hand is bringing him off, not taking a landing." `LandingPhrase` On Hand fallback is "in her hand"; On Ground remains a landing.
- [content] `finish-locations` On Hand description is now "She brings him off with her hand - the handjob is what finishes him, the cum ending up in her hand as a consequence; not a landing he pulls out to aim at."; `finish.him` mustInclude removes "her hand" from the off-body withdrawal list, adds the "not a landing" hand sentence and "Name the release..."; descriptions updated; `finishresolve.hand.wipe` says "After the handjob brings him off...". Pack `drama-core@1.9.171` (959, `2702336912bdde923b4a432461fa76f7b1aa5fe734af44535430393b5daeb750`); `drama-seed --check` 959; seed upgraded the dev DB to 1.9.171 (finish-locations v6, finish.him v10; `skippedOperatorEdited=2`; verified in DB).
- [test] New `FinishContractDirectnessTests.TheHandFinish_IsTheHandjobsRelease_NotALanding`, updated `TheManualFinish_HandIsTheHandjobsRelease_AndGroundIsALanding`, new `FinishSystemS1Tests.TheHandFinish_IsTheHandjobsRelease_NotALandingSpot`; focused hand finish/chooser/selector **21/21**; broader finish set **97/98** (1 pre-existing red: `TheFinishContract_NamesTheLandingAndTheRegister_WithoutTheMechanicsRambling` expects the superseded "He drives into her in fast, brutal strokes"). Build 0 errors (separate `artifacts\verify-build` output due to a concurrent testhost lock).
- [open] Code + content; the running app needs a rebuild to pick up the ContractBuilder clause; dev DB seeded to 1.9.171; a new session is the acceptance.
## 2026-12-19 - D-500 / D-501 writer MEMORY and natural BELIEFS replace the actor prompt's raw state tables (session 933d9c50 step 40.2)

- [journal] Session `933d9c50` step 40.2 Becky position render: `PERCEIVED HISTORY` carried extraction hints, argument values, channel tags, `(step 40 @ ...)` markers; `RELEVANT BELIEFS` carried proposition keys, `= true/false`, `confidence`, `level`, `pretence`, source fact ids and internal UUIDs.
- [code] New `ActorMemory` + `ActorMemoryBuilder` (pure newest-first memory from committed `StepProse`/plans; own public/private/covert + perceived shared scene; concealed watcher uses own watch covert/private, never the pair close-up; reader `Summary` and other actors' private/unnoticed covert never copied; no raw facts; non-rendered actor gets no prior-scene entry in this slice; no new journal table/state hash). `DramaPromptBuilder` writer sections are now `MEMORY` (full recent beats, deterministic older excerpts, `DRAMA-BUD-001` naming `memory` when full recent memory exceeds `sectionBudgets.history`, honest omission marker) and `BELIEFS` (`BeliefWriter`: strict parser, cast names, natural wording, presence rows suppressed, no confidence/level/pretence/source/proposition syntax, unknown type -> `DRAMA-CFG-002`); the location believed-presence line drops the confidence percentage from the writer surface. Verifier gets `PositionPrompt.ViewReference = DramaPromptBuilder.ViewSummary(RenderPromptRequest)` with the full raw fact segments and raw beliefs, not scraped from writer sections. `DramaStepOrchestrator`/`.Retry` pass per-position memory explicitly (missing object -> `DRAMA-CFG-002`, empty memory valid). D-501: `TimeframeProfile.historyWindow.memory` required (`fullRecentBeats/excerptOlderBeats/excerptSentences/excerptMaxChars` = `1/4/2/400` in both first-party timeframes and the converter seed shape); missing block/field -> `DRAMA-CFG-002` naming `TimeframeProfile`/entry/field; invalid values fail catalog validation; editor fields added with help. Pack `drama-core@1.9.171` (959, `2702336912bdde923b4a432461fa76f7b1aa5fe734af44535430393b5daeb750`, combined with D-503/D-504 content).
- [test] New `ActorMemoryBuilderTests` 9 + `BeliefWriterTests` 7 + `D500WriterPromptTests` 6 = **22/22**. Prompt/builder/verifier/presence set (`ActorMemoryBuilderTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `DramaPromptBuilderTests`, `ViewBuilderTests`, `RepairLoopTests`, `SettingAndTimePromptTests`, `PresenceBeliefTests`) **143/143**. `CatalogValidatorTests`+`PayloadSchemaValidatorTests` **83/83**; `DramaKindDescriptorsTests` 1/1; config/pack set **100 passed / 12 skipped / 2 pre-existing reds** (`PackCatalogValidationTests` V-014 `ActBudgetPolicyPacket budgetpacket.brief` source type `operator`, file unchanged by this pass). Orchestrator class **13 passed / 1 pre-existing red** (`PlayStep_ExtractionWithOneInvalidFact...`); retry prose **3 passed** including new `RetryProse_RendersWithTheSameCommittedMemoryInput`; pre-existing `RetryStep_DrawsNewValues_AndKeepsBothAttempts` hangs because `RetryStepCoreAsync` calls public `PlayStepAsync` while holding the per-session step gate (verified in HEAD; reported separately, not this change). Pre-existing `DramaEditorChecklistTests` reds (4, Storylet/ArcRecognizer descriptor gaps) separate. Build **0 errors**. No app publish/restart, no seed/reseed, no harness/night run.
- [test] Final consolidated rerun after the doc/comment edits: **229/229** passed (new memory/belief/prompt tests + DramaPromptBuilderTests, ViewBuilderTests, RepairLoopTests, SettingAndTimePromptTests, PresenceBeliefTests, CatalogValidatorTests, PayloadSchemaValidatorTests, the real-pack timeframe test, and the two new orchestrator/retry memory tests).
- [open] Rebuild + reseed `drama-core@1.9.171` + a new operator session is the acceptance: the position prompt shows prose `MEMORY`/natural `BELIEFS` with no state-table leakage while the verifier still receives the full structured view; D-500 is not done-done on unit tests alone.
## 2026-12-19 - D-505 a continuing act in the same staging must not be asked for the move that reaches it (session cfaf5d9f step 5)

- [journal] Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step 5 (`act.grind.through-cloth.hungry`) failed after 3 attempts: `[Continuity] Continue:` missed because the scene replayed step 4 (`act.grind.through-cloth.other.hungry`), which also had `stagingPosition: "Standing"`. Step 5's contract still carried "Get them into it from where the previous page left them: show the small move ... do not open already in this staging."; attempts 1-2 were flagged on that clause and replayed, attempt 3 satisfied it by replaying the page. The D-503 handoff lead was already live.
- [code] `ContractRequest.PreviousStagingPosition` + `DramaStepOrchestrator.PreviousStagingPosition(committedSteps)` + `ContractBuilder` comparison + `ActStaging.StagingEntryClause`/`StagingContinuationClause`: when an act is open and the previous page's staging equals this beat's, the contract says "They are already in this staging from the previous page: continue in it and do not replay the move that took them there." A different/unknown staging keeps the entry clause.
- [test] New `ActStagingTests.TheStagingClauses_ARepeatedActInTheSameStaging_ContinuesInsteadOfAskingForTheMove`, `ContractBuilderTests.Build_AContinuingActInTheSameStaging_ContinuesInIt_InsteadOfAskingForTheMove`, `FinishStagingInheritanceTests.PreviousStagingPosition_ReadsThePreviousPlansPosition_OrNull`; new 3/3; staging/contract/finish-staging set 82 passed / 3 pre-existing red (D-427 undress/garment); combined staging/finish set 179/183 with the 4 pre-existing reds (the 3 plus the stale `TheFinishContract_NamesTheLanding...`). Build 0 errors (separate `artifacts\verify-build`).
- [open] Code only; no pack change (1.9.171); the running app needs a rebuild and the existing `cfaf5d9f` step 5 is terminal, so a retry/new session is the acceptance.
## 2026-12-20 - D-510 the hand finish is the handjob's release, not a target to ask for (session cfaf5d9f step 10); D-511 On Back retired

- [journal] Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step 10 (`finish.him`, `On Hand`, pack 1.9.171 with D-504 live) committed Dean "Where do you want it?" and Becky "In my hand. Give it to me." The model verifier's attempt-1 mustNotPresent finding was discarded for lack of lexical corroboration; the contract still carried the generic control example "Tell me where you want it" from `finish-control` `Asks`. Operator: the hand finish must not read like the other body-part finishes, no "cum on my hand"/"I want you to come on my hand", although the cum on her hand as a consequence is allowed; the back finish should be ass.
- [code] `ContractBuilder`: `HandFinishClauseLead`, hand-specific ask/control clauses, `HandFinishTargetMustNot`; `finish.him` mustInclude/mustNot; `finish-locations` On Hand description; `DeterministicVerifier.CheckHandFinishTargetAsk` (deterministic mustNotPresent for "where do you want it", "want ... on/in my/her hand", "come/cum on/in my/her hand", or a quoted hand+ask line; consequence lines allowed).
- [content] D-511: removed `On Back` from `finish-locations` (17 entries), dropped it from `finishresolve.body.clean`/`body.leave` and `FrameBands.SkinFinishLocations`; `On Ass` is the rear-body finish; legacy On Back mappings kept for pinned sessions.
- [pack] `drama-core@1.9.172` (960 entries, hash `63b3c16d587f163652835d96c84a096d756afd65535a92c2350c216dbf4926cf`); `drama-seed --check` 960; seed inserted=1 upgraded=21 skippedOperatorEdited=2 (finish.him v12, finish-locations v7, finishresolve.body.clean/leave v8 verified). A CRLF / missing-newline fix on `advance-started.md` and the four `om.*` storylets (concurrent edits) was needed for PackValidity's round-trip.
- [test] Finish contract/system/move-selector/resolve/outcome-space/chooser + `DeterministicVerifierTests` + `MustNotCorroborationTests` + `ContractBuilderTests` + `PackValidityTests`: **203/203**; build 0 errors (separate `artifacts\verify-build`). `ActStagingTests.TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder` remains a separate pre-existing/concurrent red.
- [open] Code + content; rebuild the app and run a new session on 1.9.172.
## 2026-12-20 - D-512 the speech third axis is the role-relative adoration ladder (operator correction of D-437)

- [journal] Operator correction (review of D-437): "there was a misunderstanding around the husband compare scale, it was meant to be her cock adoration of the other man scale with one of the items was her comparing it to her husband naming him, what was created was all husband related, now i see it i I may want to combine or something, but I do want at level for her where she is verbally adoring his cock." Ruling after the review questions: one adoration ladder replaces the Husband allowance; wife None/Praise/Adore/Compare/Claim (Compare names her husband; Claim uses it against him); other man None/Praise/Adore (husband uses the male ladder); existing activation (per-encounter allowance from the arousal floor); existing profiles map mechanically; D-512 because D-506 is the prompt-contract corrective.
- [code] `SpeechAdoration` replaces `SpeechHusbandReference`; `SpeechProfile.Adoration` / `SpeechMode.Adoration` (fact arg `adoration`); `SpeechAdorationRules` role ceilings (over-ceiling fails `DRAMA-CFG-002`); `SpeechBands` Cock/Pussy adoration instructions; `EngineSettings.speech.adorationArousalFloor`; create-page/genesis/editor labels and pins; `CharacterDefinitionConverter` + content migrated; `SpeechProfile` properties `JsonRequired` so an old `husband` profile fails deserialization rather than silently becoming None.
- [content] 13 `content/drama/CharacterDefinition` profiles and speechOptions: both Beckys Praise, both Deans Adore, all other None; `engine.md` `adorationArousalFloor:45`.
- [pack/seed] `drama-core@1.9.172` (960 entries, `63b3c16d587f163652835d96c84a096d756afd65535a92c2350c216dbf4926cf`); `drama-seed --check` 960. The concurrent D-510/D-511 pass had already seeded 1.9.172 (21 upgrades); this pass's seed run reported `inserted=0 upgraded=0 skippedOperatorEdited=2 unchanged=958 pruned=0`. The operator-edited char.becky row was migrated from Operator v5 (`husband: Humiliate`, options Compare) to v6 (`adoration: Claim`, options Compare); backup/recovery in `artifacts/d512-becky-operator-migration-20261220/`. Active profiles verified: char.becky Claim, campground Becky Praise, both Deans Adore, all others None.
- [test] Target speech/pack/editor set: 230/230 passed (`SpeechBandsTests`, `SpeechAdorationRulesTests`, `DialoguePlannerTests`, `SpeechModeFactTests`, `DramaScenePromptBuilderTests.TheSpeechSection*`, `WatcherPovContractTests`, `GenesisSpeechProfileTests`, `DramaSessionCreationTests`, `DramaGenesisPresetChangeTests`, `CharacterDefinitionConverterTests`, `PayloadSchemaValidatorTests`, `PackValidityTests`, `DramaKindDescriptorsTests`, `PurposeBuiltEditorWiringTests`). Build 0 errors. Six unrelated `DramaScenePromptBuilderTests` reds from the concurrent D-499/D-506 prompt-contract work remain outside the speech section.
- [open] No publish/restart; rebuild the app and start a new session on the seeded 1.9.172. Old sessions with the old `speech-mode` fact (`husband` arg) or an old pinned `SpeechProfile` fail by name and need re-creation. The operator session is the acceptance.- [test] Final re-check after the CompositionRule wording tweak ("male speaker's pussy adoration"): side-output build 0 errors; `SpeechBandsTests`, `SpeechAdorationRulesTests`, `DramaScenePromptBuilderTests.TheSpeechSection*` **33/33** from `artifacts\verify-build`.
## 2026-12-20 - D-506 prompt-contract corrective (session cfaf5d9f step 9:2)

- [journal] Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step `9:2`: the open-act scene contract carried `Stop at: the moment he is close but not finished`, `This beat covers this act only... stop at its completion`, `the beat stops with the act still in progress` and `Stop when: the act is on the page and finished`; the position SELF printed `State: affect.arousal=65.48, ...`; the scene user message repeated the `SCENE` system template; Ken's BELIEFS printed `You believe that you learned what Becky was hiding.`; the watcher MEMORY repeated the previous cover also printed as `YOUR PREVIOUS HIDDEN COVER`; the previous page carried the `In summary:` recap; rung-3 STYLE said "avoid graphic anatomical detail" while an explicit act contract required body words.
- [code] D-506 alone (D-507 not approved): `ContractBuilder.OpenActStopClause` is the single open-act stop (`StopCondition` for ladder acts; finish beats keep their own; `PhysicalClause(includeStopLine: false)` drops the mechanics Stop at; `IsLegacyActStopClause` removes the authored one-act stop sentence before `ResolvePlace`); `StagingGarments.Clause` labels the wardrobe transition (`is/are moved to <dest> and is/are not removed` / `is/are taken off this beat - show ... coming off on the page`); `BeliefWriter.SuppressedFactTypes = { seen, present, discovered }` (generic `discovered` template removed); `ActorMemoryBuilder.Build(..., previousWatcherCover)` drops an exactly matching prior watcher covert; position SELF renders `State in words:` via `DimensionBandLexicon.Lines` (missing lexicon fails `DRAMA-CFG-002`; verifier `ViewSummary` keeps the raw self frame); `ScenePrompt.Text` excludes the System/SCENE section (`ScenePrompt.SystemText` added); `BuildSceneMemoryBody` omits `In summary:` when the scene text is present; `BuildSceneMemory`/`BuildInteractionHistory` share `PreviousSceneStepIndex`; `ActTermsStylePrecedence` is appended to rung-3 STYLE in scene and position prompts. No converter/content-pack edit; no publish/restart/reseed/harness/night.
- [test] Build `dotnet build DreamGenClone.Tests --no-restore` **0 errors** (warnings: NuGet audit NU190x/NU1900 only). D-506 targeted set + `DramaStepOrchestratorTests` (`ActStagingTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `ActorMemoryBuilderTests`, `DramaPromptBuilderTests`, `DramaScenePromptBuilderTests`, `ContractBuilderTests`, `D142ActSituationTests`, `SceneHistorySplitTests`, `SettingAndTimePromptTests`, `PresenceBeliefTests`, `DramaStepOrchestratorTests`): **273/273**. Related repair/verifier/finish set (`RepairLoopTests`, `WardrobeContinuityPromptTests`, `FinishContractDirectnessTests`, `RungEarnedTests`, `FinishSystemS1Tests`, `S4FailedActConsistencyTests`, `DramaVerifierClientTests`): **92/92**. Additional affected classes individually: `SceneActBudgetTests` 8/8, `S3StartRungFrameTests` 2/2, `DimensionBandPromptWiringTests` 2/2, `DimensionBandLexiconTests` 24/24, `FinishStagingInheritanceTests` 4/4; `DramaRetryTests` individual tests `RetryProse_KeepsThePlanAndDraws_AndOnlyReRendersTheProse` 1/1 and `RetryProse_GenesisStep_IsRejected` 1/1 pass.
- [pre-existing, reported separately] `DramaRetryTests.RetryStep_DrawsNewValues_AndKeepsBothAttempts` hangs (its public-retry path calls `PlayStepAsync` while holding the per-session step gate; already recorded in the D-500 verification entry and reproduced on this tree). A combined `DramaRetryTests` class run therefore hangs/aborts after passing the other tests; it is not caused by D-506.
- [open] Rebuild + one operator app session is the acceptance: an open manual act has no finish contradiction; a garment adjustment is shown as a transition and does not remove the wrong article; the watcher handoff appears once; BELIEFS is useful or absent; position SELF has no raw numeric state; scene system text and previous scene are not duplicated. D-507/configurable wardrobe-transition instruction remains unapproved/unimplemented. No app publish/restart/reseed, no harness/night run.

## 2026-12-20 - D-513 raw uncapped willingness and the authored per-band response table

- [journal] Session `4f9d522b-9bf2-41a7-b12e-8f43eb1446c6` step 12: `act.penetrative.standing` selected and committed, then `advance-answered verdict=refuse`, `advance-refused`, and `scene-close`; step 13 had no open act and failed the display/tempo/perception checks around explicit intercourse/finish/discovery. Step-12 eligibility had the act eligible because the open-scene ladder path skipped `AcceptedAdvanceGate`; `AdvanceResponse.Resolve` was post-selection. The step-11 exact state recomputes to raw **1.462995** (hot-tub privacy 85), which the old code clamped/journaled to 1 and then refused against the band-7 1.45 floor. The earlier 1.485995 estimate was incorrect; both clear the new band-8 1.25 floor.
- [code] `AdvanceResponse.Willingness` is raw/uncapped; `advance-answered.score` keeps the raw value. The landed-act suppression also requires the rung to be committed: `StateCommitter` subtracts outcomes in `WithheldOutcomeCheckIds` before treating a verified act as landed, so a withheld-outcome rung cannot suppress the real engine refusal. `EngineSettings.advanceResponse.bands` is required authored data, one row per band: band n accept/compromise/defer = `0.55/0.35/0.20 + 0.10*(n-1)` for n=1..8. `ForBand` and the schema validator require contiguous bands from 1, ordered and monotonic floors, and fail `DRAMA-CFG-002` by name; the linear `BandStep`/constants are gone. The open-scene ladder path calls the one `AcceptedAdvanceGate`, so non-accept target response makes the act ineligible during selection. Policy flows through orchestrator selection + plan + retry, headless (`HeadlessCatalog`/`HeadlessRunConfig`/`HeadlessSimulator`), and eligible-now/selection-simulator/headless-what-if previews. `StateCommitter` filters extracted refusal for any authored ladder act but suppresses the plan's own engine refusal only when the act is verified and lands; `SceneBoundary` ignores that refusal only with a same-step Engine `intimacy-step` for the pair. D-508 display-overture debt remains separate.
- [content/pack] `content/drama/EngineSettings/engine.md` authors all eight rows; `EngineContentConverter` emits the same table; `DramaKindDescriptors` exposes the JSON field. Pack `drama-core@1.9.173` (960 entries, hash `029114e5abcef0d4ba3c29e1b02c73eee71a0a6fcff5a16e9d6a1f1a096c8a9d`); `drama-seed --check` validates 960. The dev DB was not seeded in this pass.
- [test] Build 0 errors. `AdvanceResponseTests` (exact step-11 raw 1.462995, bands 7/8 accept, missing row fails), `AcceptedAdvanceGateTests`, `DisplayResponseSelectionTests` (open-scene non-accept act ineligible), `DisplayResponseStateTests`, `SceneBoundaryTests` (same-step Engine act + refusal stays open; genuine refusal closes), `StateCommitterTests` (verified landed act suppresses engine refusal; unverified act still cannot admit extracted rung; withheld outcome does not suppress), `ExposureStateTests`, `PrivateRouteTests`, schema/pack/editor/preview/headless targeted union: **252 passed / 1 pre-existing skipped** (253 total). No harness, no full suite, no publish/restart.
- [open] Rebuild, reseed 1.9.173, and run one new operator session. Verify a band-7/8 act accepted by the raw state renders without `advance-refused`; a non-accept act is not selected; a landed act's contradictory engine refusal does not close the scene. Unit/selector tests do not close the session-observed defect on their own.

- [review] D-513 suppression now skips WithheldOutcomeCheckIds: a verified ladder whose rung is only in a withheld outcome does not suppress the engine refusal. New Commit_AWithheldOutcome_DoesNotSuppressTheEngineRefusal; final targeted union **252 passed / 1 pre-existing skipped** (253 total); build 0 errors; drama-seed --check 960.

## 2026-12-20 - D-515 display.pretends targets the other man; brief-answer stop

- [journal] Session `9d5555aa-e1b0-43c8-a5dc-d8c3c45a7cd6` step 8:1 (`display.pretends`, v10, pack 1.9.173) failed with 4 violations: missed "The other man takes the display...", missed "She displays for the other man and for the room...", stopOverrun, and Ken's knowledgeOutsideView. The scene followed step 7's `world.activity-moves`, emptied the room and moved Ken to the stairs; the retry 8:2 committed with Priya/Dana and Ken still present. The plan's witness was `display:knowledge-pretends` sees/knows/pretends; precondition satisfied by step 3's plain display.reach-up + hides-knows.
- [code/content] `display.pretends`: mustInclude now targets the other man, not the room, with the room as the deniable surface; stopCondition allows the other man's brief answer (D-449/D-502 wording); mustNot adds "the husband leaving the room". Preconditions/tags unchanged (`present(husband)`, prior plain display, hides-knows/attentiveness, `display:knowledge-pretends`, `display:witness`); D-508 display-answer/debt untouched.
- [pack] `drama-core@1.9.175` (960 entries, hash `7c4a360778fde1a8838e815d983342f4f555b77fc0bf539b2d2ae7929cda93b5`); `drama-seed --check` 960; seed upgraded=1 (display.pretends v12); dev DB verified at 1.9.175.
- [test] New `DisplayContentTests.ThePretendsDisplay_TargetsTheOtherMan_AndAllowsHisBriefAnswer` and `DisplayPerceptionDecisionTests.ThePretendsContract_CarriesTheLatestStop_AndTargetsTheOtherMan`; targeted DisplayContentTests / DisplayPerceptionDecisionTests / ExhibitionismCompleteTests / DisplayPretendsTests / PackValidityTests **38/38**; build 0 errors (separate `artifacts\verify-build`). The test build was intermittently blocked by the concurrent `DisplayResponseSelectionTests`/`SelectionOutcome.Thread` in-flight change; it compiled and the union passed afterward. No app publish/restart, harness, or full suite.
- [open] Content only; a new session on 1.9.175 is the acceptance. The converter still generates the old stop/mustInclude; do not run `convert` without re-applying D-515.

## 2026-12-20 - D-518 the exact-act/register lock and every-third-beat reservation removed; the budget still ends on his finish

- [journal] Session `9dedd982-0180-47a7-a006-6f29d306fadf`: steps 6-7 landed `act.touch.clothed` 1f twice. Steps 10/12 had manual, oral and most penetrative acts eligible (target response accept; willingness 1.7036/1.3143) but the manager selected touch/grind. Step 13 forced `act.grind.bare` and excluded manual/oral/penetrative with `escalation:reserved`; step 14 promoted `finish.him` for the open grind. The frozen facade frame held budget 2. The authored party timeframe max rung 4 at minutes 120-480 (band-5 envelope fit 0.05) and budget 2 are unchanged.
- [code] `AgentPolicy.Propose` removes D-462 `OpenActContinuation = 1.25` and D-476 `RegisterContinuation = 1.10`; utility is alignment × urgency × feasibility × manager bias. Open act/register remain staging/continuity context; D-458's seeded tiebreak is the only equal-utility chooser. `StoryletSelector.ApplyEscalationShare` is replaced by `ApplyBudgetAllocation`: the budget record and finish promotion remain, while the every-third-beat forced rung and `escalation:reserved` exclusions are removed. `ApplyFinishableLastAct` remains: on the last allowed act beat, a non-finishable warm-up is withheld only if a legal finishable act exists; otherwise nothing is excluded. The terminal cycle is intact: frame budget → acts → `FinishPending` → `ApplyFinishAtBudget` / `ApplyFinishReservation` (`finish:reserved-for-the-encounter`) → his finish/scene close → resolve/return → watcher return if needed → compose → two world/regular-life beats → realization → fresh pre-scene. Her finish does not close the scene.
- [test] Focused D-518 suite **100/100**: `AgentPolicyTests` exact-code/register free-choice regressions, `SceneThreadTests` third-beat free menus and finish-at-ceiling, `D142ActSituationTests.BudgetSpent_PromotesTheFinish_WithoutExcludingTheActMenu`, `FinishableLastActTests` terminal protection. Affected union (advance/display/accepted/budget/finish/ladder/scene/post-encounter/return/private-route/thread/agent/D-142/D-168/D-446/D-462/D-476/D-513/D-516) **1209 passed, 0 failed, 21 pre-existing skipped**. Domain/Test builds 0 errors. Fixture repairs that omitted `AdvanceResponsePolicy` now use the authored pack policy, never a code default.
- [pack] No content change; `drama-seed --check` **961** on current pack `1.9.176`. No full suite, harness, publish/restart, or dev-DB mutation.
- [pre-existing, reported separately] `RefractoryTests.EveryHisFinishStorylet_CarriesTheRefractory_AndNoHerFinishDoes` expects the retired 8-his/4-her finish fan-out (current pack has one `finish.him` and one `finish.her`). `ProseContradictionRepairTests.SecondContradiction_AfterTheRepairBudget_FailsWithTheOriginalDramaExt001` expects `Committed` but the current step returns `Failed`; its orchestrator/repair path is untouched by D-518. They are excluded from the affected union, not silently ignored.
- [open] Superseded in part by D-519: no every-third-beat lock remains, but the D-462/D-476 open-act and register continuation preferences are restored as preferences (not a rung lock). Rebuild/reseed the current pack + new operator session.

## 2026-12-20 - D-519 act/register continuity restored without the rung lock

- [journal] Session `ae510186-7774-4817-98f5-013d9cb9eb02`: step 5 opened `1g`; step 6 committed `act.grind.through-cloth.hungry` with `act-register: hungry` but no `intimacy-step`; step 7 selected `act.grind.through-cloth.other.hungry` with budget still `1/2`, then failed verification in all 3 attempts. D-518 removed the continuation preferences that prevented this re-draw.
- [code] Restored `AgentPolicy.OpenActContinuation` (1.25) and `RegisterContinuation` (1.10) as preferences only. `ApplyBudgetAllocation` is unchanged; no every-third-beat reservation, start-rung ranking, rung order, repeat ban or forced act sequence restored. D-476's `LatestKind` semantics are unchanged; the unearned-tone question remains a separate design item.
- [test] `TheOpenAct_IsPreferred_OverADifferentAct_WithoutExcludingIt`, `TheOpenActRegister_IsPreferred_WithoutExcludingOtherTones`; directed/advance/display/budget/finish/route/thread/scene union **323passed / 0 failed / 0 skipped**; Domain/Test builds 0 errors. No content/pack change, harness or full suite.

## 2026-12-20 - D-520 display-response debt must be answered by the other man's actual response

- [journal] Session `0a0ccf43-32ff-47bd-99f8-182ba00187a3`: step 3 `display-answered: taken`; step 4 chose `om.pursue` (no `advance-started`; its fall-flat writes `advance-refused`), and steps 4-10 kept `displayResponse.owed=true`, `overtureStep=null`. No `advance-started`, no `intimacy-step`, no `act-in-progress`. The other man proposed `om.pursue`, `om.opportunity`, `act.gaze.other.hesitant`, `act.hand-brush.other.performative`, and `act.gaze.other` while `om.flirt`, `om.leading-question`, and `om.proposition` were eligible. `act.gaze`/`hand-brush` are pre-encounter `content:flirt`, not physical acts/openers. The visible loop is the unpaid display debt.
- [code] New shared `DisplayResponseState.WritesAdvanceStarted(StoryletEntry)` reads top-level and outcome-branch effects. `StoryletSelector.IsDisplayResponseOverture` consumes it. `AgentDirector` passes `MayAnswerDisplayResponse` only to the other man while `DisplayResponse.Owed`; `AgentPolicy` restricts his menu to eligible advance-started overtures, with no ordinary-pursuit fallback. This is not category precedence; the overture's own outcome remains a possible refusal/no-answer, and contact stays under its own gates.
- [test] `DisplayDebtOwed_TheOtherManProposesTheOverture_NotOrdinaryPursuit`, `DisplayDebtOwed_WhenNoOvertureIsEligible_TheOtherManDoesNotSubstituteOrdinaryPursuit`, `DisplayDebtOwed_WhenTheWifeHasActed_TheOtherManStillProposesTheOverture`; related union **202/202**; build 0 errors. No content/pack change, harness or full suite.

## 2026-12-20 - D-516 display debt blocks route reservation and the act preference

- [journal] Session `9d5555aa` step 9: `displayResponse.owed=true`, `overtureStep=null`; old formal accept from step 6; `ApplyPlanNeededReservation` reserved `brief.slip-away.hungry` and excluded `om.flirt`/`om.leading-question`/`om.proposition` as `plan:needed`. The wife had acted. Step 10 `ApplyWatcherTrailReservation` took `conceal.watcher.trail`; the new watch thread then excluded the overtures as `thread:watch`, while contact failed `opening:display-response-owed`.
- [code] `AcceptedAdvanceGate.HasAccepted` now returns false while `DisplayResponseState.Read` says owed, even for established pairs/old accepts; `SceneSelectionContext.MayPreferAct` and `ApplyPlanNeededReservation` consume that one predicate. `ApplyThread` protects only the exact debt-clearing `advance-started` overture under a live watch; not a blanket approach exemption, and no protection after the debt clears. `ApplyWatcherTrailReservation`, `SceneThread`, and content unchanged.
- [test] New `AnOlderAcceptedAdvance_DoesNotSatisfyALaterDisplayDebt`, `AcceptedFormalAdvance_LaterTakenDisplay_DoesNotReserveTheRouteWhileTheOvertureIsOwed`, `AcceptedFormalAdvance_LaterTakenDisplay_WhenTheWifeActed_TheManagerPicksTheOverture`, `TakenDisplay_UnderALiveWatch_TheRequiredOvertureSurvivesTheThread`, `TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact`. Repaired D-513 test fixtures that omitted `AdvanceResponsePolicy` (`AdvancePlanTests`, `EncounterRouteTests`, `EscalationIsNeverExcludedTests`) and maintained `SceneThreadTests` fixtures (accepted context, consent-frame id, non-contact stand-down trigger). Final targeted union **269/269**. Build 0 errors.
- [pack] No content change. `drama-seed --check`: **960 entries** (shared tree 1.9.175). No harness, full suite, publish/restart, or dev-DB mutation.
- [open] Rebuild + reseed current pack + one new operator session. Acceptance: old formal accept + taken display + wife already acted -> the other man's overture is drawable and proposed; no `plan:needed` slip; watch lane does not exclude the required overture; after `advance-started`, contact/route resumes and the watcher sequence is honest.

## 2026-12-20 - D-517 post-encounter world window: the wife probes her husband; the solo air beat is not a post-encounter beat

- [journal] Session `778a56ae-3ab5-4cb9-b3a3-78c8dc080b5c` step 23: the post-encounter world pick was `world.movement.wife-garden` (the only eligible world beat; `world.movement.husband-cards` was excluded by `post-encounter:world-reserved` with no failed clause). The beat moved Becky to the garden where Dean was; the prose brought Dean to her; the state at 23 had both in the garden. The phase's other-man-away check only tested binding. `wife.composes` is the return handling (`falls-flat` writes the husband's `noticed`), not the wife's probe; no wife-read beat existed. Operator ruling: one storylet `world.movement.wife-husband-probe`; `world.movement.wife-garden` should not be available in the post-encounter flow (option 1: excluded only inside the window), with a proper replacement, not a patch.
- [code/content] New `content/drama/Storylet/world.movement.wife-husband-probe.md` (one `content:world` storylet; wife + husband; `move_to('wife','husband')`; `joined-activity`; `scene-beat`; per-return window gate; no `got-away`/`noticed`; no other man; contract: she goes to where he is and does what he is doing, reads him for a sign he knows, he does not let on, she is still not sure she got away with it). `EncounterPhasePolicy`: `IsWorldMovement`, `BindsRole`, `IsSoloWifeWorldMovement`, `PostCounterWifeAloneFailure = post-encounter:wife-alone`; `ServesInPostEncounter` refuses solo wife world movement in PostEncounter only. `SceneSelectionContext.OtherAgentId`/`OtherManLocationId`; `StoryletSelector.ApplyPostEncounterPhase` excludes solo wife world movement (`post-encounter:wife-alone`) and, while `OtherManAway`, a `world.movement.*` candidate whose resolved place is the other man's location (same `post-encounter:other-man-away`). `wife.composes` unchanged; F2 remains open.
- [pack/seed] `drama-core@1.9.176` (961 entries, hash `1784fdb0371da36af62434735673e2127abef8600b5af6a387687cffd9529a84`); `drama-seed` report `inserted=1 upgraded=0 skippedOperatorEdited=2 unchanged=958 pruned=0 pack=drama-core@1.9.176`; dev DB `DramaContentPackState` 1.9.176. Session 778a56ae remains pinned to 1.9.175.
- [test] Build 0 errors (isolated source copy; the main-tree `obj` was locked by the running app/build). `PostEncounterTests` + `PostEncounterContentTests` **23/23** (solo-wife exclusion, other-man-location exclusion, probe selection with the other man away, per-return content gate, probe content/contract). Pack/phase/director union (`PackValidityTests`, `PackCatalogValidationTests`, `PackMappingAuditTests`, `EncounterPhaseTests`, `AgentDirectorTests`): **39 tests, 37 passed, 2 pre-existing reds** — `EveryRelocation_IsAPolicy_NotAPlace` (`conceal.watcher.return` `believed-place`) and `EveryFactTypeAndDimension_AStoryletNames_Exists` (`wife.realizes` `thread-start`); both name pre-existing content, not the new storylet. No harness/full suite/app publish/restart.
- [open] Rebuild the app, reseed 1.9.176 (done), and run one new operator session. Acceptance: after return/compose the world window chooses `world.movement.wife-husband-probe` (or another couple/regular-life beat), never the solo `world.movement.wife-garden`; the other man is not staged in the wife's world beats; the wife probes, he does not let on; `wife.realizes`/`got-away` follows after the two world beats. F2 `wife.composes` prose/contract contradiction remains open; the prose re-import guard for the other man remains a follow-up.
## 2026-12-21 - D-525 the other man's husband-reference ladder restored as a fourth speech axis

- [code] New `SpeechHusbandReference` (None/Mention/Compare/Claim) and required `SpeechProfile.HusbandReference`; `SpeechHusbandReferenceRules` gives the other-man pool the full ladder (ceiling Claim) and every other role None only (over-ceiling `DRAMA-CFG-002`). `SpeechMode.HusbandReference` + fact arg `husbandReference` (old facts fail `DRAMA-CFG-003`); `SpeechBeat` carries the allowance/permitted flag; `DialoguePlanner` copies the profile band into the mode and activates it from the shared authored content floor `speech.adorationArousalFloor` (not a climb, independent of adoration). `SpeechBands` emits the fourth "Husband reference" bullet for the other-man role only (Mention/Compare/Claim concept instructions, no phrase library) and the independent-axis composition rule; both content ladders are validated against the role at the prompt build.
- [code/ui] Character Definition editor descriptors add `speechProfile.husbandReference` and per-option `husbandReference`; the layout speech card help is corrected to the D-512/D-525 axes. `DramaSessionOptions.razor` adds the Husband reference select for other-man cast only (choices up to the standing allowance; `(Character's setting)` default), `_speechHusbandReference`, `OnSpeechHusbandReferenceChanged`, `HusbandReferenceChoices`, `BuildPresetOverrides` pin. `DramaGenesisReview.razor` shows the other man's effective band and its pin. `SessionPresetOverride.SpeechHusbandReference` / `AgentSeed.SpeechHusbandReference`, `DramaSessionCreation`, `DramaGenesisService` and `DramaStepOrchestrator` validate and carry the pin. `CharacterDefinitionConverter.SpeechProfiles` sets the charmer's Compare and others None.
- [content/journal] All 13 CharacterDefinition standing profiles and all speechOptions entries add `husbandReference`: both Deans `Compare`, every other character `None`. Dev DB operator-edited `char.becky` active row (Operator v8, adoration Compare) migrated to Operator v9 with `husbandReference: None` (payload hash `138f007fa483a8aecc04870491ea719926d0ddd444e5cc4d5c289cd52cadcc22`; old/new payload and SQL in `artifacts/d525-becky-operator-migration-20261221/`). Shared pack `drama-core@1.9.178` (961 entries, hash `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf`, including concurrent act/facade/touch content); `drama-seed --check` 961; seed `unchanged=959 skippedOperatorEdited=2` after the concurrent re-manifest. Active profiles verified: Deans Compare; all others None; char.becky v9 adoration Compare + husbandReference None.
- [test] Build 0 errors. New `SpeechHusbandReferenceRulesTests`; extended `SpeechBandsTests`, `DialoguePlannerTests`, `SpeechModeFactTests`, `DramaScenePromptBuilderTests.TheSpeechSection*` (other-man bullet, wife/husband absent, three-speaker budget with the other man's Claim active), `GenesisSpeechProfileTests` (other-man Compare accepted; wife band fails by name; old profile missing the field fails), `DramaSessionCreationTests` (offer/pin validation + UI source assertions), `PayloadSchemaValidatorTests` (missing/unknown `husbandReference`), `CharacterDefinitionConverterTests`, `DramaGenesisPresetChangeTests`, `DramaStepOrchestratorTests`, `WatcherPovContractTests`. Targeted union **170/170**; pack validity/catalog **12/12**; schema/editor union **96 passed / 1 pre-existing red** (including new `CharacterDefinition_OffersTheHusbandReferenceAxis_InTheSpeechProfileAndOptions` and `TheSpeechSection_CarriesEveryIndividualSpeechSettingIntoThePrompt`) (`PurposeBuiltEditorWiringTests.EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting`: fixture EngineSettings lacks D-513 `advanceResponse`, unrelated). No harness, publish/restart or full suite.
- [open] Rebuild/re-seed `drama-core@1.9.178` and start a new operator session (old sessions whose `speech-mode` fact lacks `husbandReference` fail by name). Acceptance: other man's active Compare/Claim emits the Husband reference bullet naming the cast; wife's line has no separate Husband-reference bullet; Character Definition editor shows the field in the Speech profile and speech-option cards; create page shows the Husband reference select for other-man cast only; genesis review shows the drawn band; Deans Compare; operator-edited Becky stays adoration Compare + husband-reference None.- [test] Wider known reds observed on the same build: `PackMappingAuditTests` **6/8** with the two pre-existing content reds (`conceal.watcher.return` relocation `believed-place`; `wife.realizes` unknown fact type `thread-start`); `PurposeBuiltEditorWiringTests.EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting` **1 pre-existing red** (fixture EngineSettings lacks D-513 `advanceResponse`). None touches the speech axis.

## 2026-12-21 - D-525 prompt validation, session 1077f996 step 6:1

- [journal] Session `1077f996-82f0-49e9-ac07-cab203457b37` (head 9) is on pack `drama-core@1.9.178` (hash `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf`); pinned character definitions are `char.becky` v9 (Operator; adoration Compare, husbandReference None) and `char.dean` v5 (adoration Adore, husbandReference Compare). The step-6:1 scene render call is a `DramaRender`/`render` request of 55,924 characters; the other three render calls are position prompts and carry no SPEECH section.
- [journal] Session-creation overrides: Becky vocal 3, explicit 2, adoration Adore, husbandReference null; Dean vocal 4, explicit 2, adoration Praise, husbandReference **None**; Ken no pins. The genesis seed carries Becky's standing profile (0-5, 0-3, Compare, None) and Dean's (2-5, 1-3, Adore, Compare) with those pins. The committed `speech-mode` facts at step 5 are Becky `{vocal:3, explicit:2, adoration:Adore, husbandReference:None}`, Dean `{vocal:4, explicit:2, adoration:Praise, husbandReference:None}` — the pins, not the standing bands.
- [journal/code] Pre-step state (snapshot 5): Becky arousal 35.83, Dean arousal 37.83. With the authored engine speech block (`arousalLow:30`, `arousalHigh:70`, `midClimb:1`, `adorationArousalFloor:45`), rung 5 ceiling X3, and the non-hesitant `performative` register, the planner yields climb 1: Becky V4/X3, Dean V5/X3; both content allowances are below their 45 floor and inactive. The actual SPEECH section sent in the scene render matches: Becky `V4 - explicit`/`X3 - crude and obscene`/`Cock adoration (Adore, inactive)`; Dean `V5 - unrestrained`/`X3`/`Pussy adoration (Praise, inactive)`/`Husband reference (None, inactive)`; no separate Husband-reference bullet for the wife; audibility line "They are loud: the words carry past the room plainly." No leak of the standing Dean Compare/Adore values into the prompt.
- [test] New `TheSpeechSection_CarriesEveryIndividualSpeechSettingIntoThePrompt` loops V0-V5, X0-X3, wife adoration None/Praise/Adore/Compare/Claim, other-man and husband adoration None/Praise/Adore, and other-man husband reference None/Mention/Compare/Claim through the real `DramaScenePromptBuilder` SPEECH section; passed. The D-525 speech/pack union is **182/182** (170 speech/planner/prompt/session/genesis/creation/converter/orchestrator/watcher + 12 pack validity/catalog); build 0 errors.
- [open] This live session pinned Dean's husband reference to None, so it does not exercise an active husband-reference instruction; to see Compare/Claim in a live prompt, create a session with that pin (or leave "(Character's setting)" for the standing Compare) and reach arousal >= 45. The step-6 prompt itself is consistent with its pins and state; no defect found in the prompt path.

## 2026-12-22 - D-527 Phase 3 join lifecycle and participant-aware exposure

- [code] `AdvanceMatrix` evaluates all bound non-initiators for per-act consent; join consent is limited to the wife and joining man. Accepted joins emit `encounter-joined` with durable encounter identity, concrete joining agent, wife, and authored `joinPath`. Non-accept answers retain their verdict effects without membership. Catalog/path/lifecycle validation fails explicitly (`DRAMA-CFG-002/003`).
- [code] `StoryletSelector` projects the encounter inner circle and bound act participants through exposure, whole-audience cover, and route destinations; `ContactAudienceRoles` excludes those participants and retains visible principal outsiders. Per-viewer display debt and `DisplayWitness` knowledge behavior remain unchanged and are covered by targeted tests.
- [pack] `pack-manifest --dir content/drama --version 1.9.180`: **972 entries**, hash `ebfb376c989a53db53317587824677b18e95cb722d346d693126e2049629db5e`; no DB seed/mutation.
- [test] Targeted Phase 3 filter (advance matrix/response, accepted gate, display response/perception, exposure, contact audience, private/encounter routes, catalog/schema, encounter identity, facade capacity, active registry, `PackValidityTests`, `PackCatalogValidationTests`): **279 passed / 0 failed / 0 skipped**. No full suite or harness run.
- [open] Unit/orchestrator tests are not operator-session acceptance. Run one operator session only when requested; do not run the SessionHarness by default.

## 2026-12-24 - D-528 writer memory history budget raised to 24000

- [journal] Session `9f3b8f38-a02b-42ee-bc63-fad1f6b6f696`: Step 1 Opening committed; Step 2 Moment failed
  `DRAMA-BUD-001` for prompt section `memory` at 12,153 chars over the 12,000 `EngineSettings.sectionBudgets.history`
  budget. Step-1 prologue scene was 11,835 chars (2,249 words), wife private 258, husband private 325. No Step-2 LLM
  call was made. Previous sessions on 12-21 used the same 12,000 budget with prologues of 5,546-7,720 chars and
  Step-2 MEMORY bodies of ~6,100-6,600 chars; those sessions ran DramaRender on `deepseek-flash`, while this session
  ran on `qwen4` (DramaRender FunctionModelDefaults updated 2026-12-23 02:46).
- [content] `content/drama/EngineSettings/engine.md` `sectionBudgets.history` 12000 -> 24000; `pack-manifest --dir
  content/drama --version 2.0.1` produced 979 entries, hash `ea8c5cfcda281aa6974fcb5f5328eb58a614b8fa778e902cd66e8820d13e0eec`.
  `drama-seed`: inserted=0 upgraded=1 skippedOperatorEdited=2 unchanged=976 pruned=0, pack `drama-core@2.0.1`;
  active EngineSettings now v14 (history 24000), active operator rows remain `char.becky` v9 and Party ScenarioSetup v26.
- [journal] Session `9f3b8f38` PinnedCatalogJson re-pinned EngineSettings engine v13 -> v14; the only active-version
  delta for the session. Backup of the old engine payload, pack state and pinned catalog is in
  `artifacts/tmp/db-backup-d528-history-budget-20261224/`.
- [open] No harness or app-step run. Acceptance is the operator continuing session `9f3b8f38` or starting a new session
  and letting Step 2 build and play.

## 2026-12-24 - D-529 local qwen4 render envelope (Basalt stop + final format check)

- [journal; probe] Basalt 0.10.0 at http://192.168.0.10:18730: /v1/models qwen4 has context_length 262144 and
  reasoning.supported_efforts xhigh/high/low/none with default high; /v1/status reports structured_output
  json_object/json_schema via grammar, constrained_decoding true; /openapi.json exposes stop, response_format,
  reasoning_effort, reasoning_budget_tokens, thinking/enable_thinking, top_k, min_p. Probe summary and OpenAPI copy:
  `artifacts/tmp/d529-basalt-qwen4-20261224/`.
- [journal] Step 3:1 Dean render with the pre-change prompt and high reasoning wrote 2,420 characters outside the
  channel tags after </private>. Stop semantics probe: prompt `AAA STOP BBB` with stop `STOP` returned `AAA ` (the
  matched stop text is omitted). The same Dean prompt with a final format reminder and stop `</private>` produced 0
  outside-tag characters; scene and position probes with high/low/none reasoning likewise produced 0 outside-tag
  characters once the reminder and stop were present. High reasoning produced the richest scene (29,254 reasoning
  chars, 6,378 content chars, 26.4 s) versus low (2,607/5,711/7.2 s) and none (0/6,089/5.4 s).
- [code] ICompletionClient stop-sequence overload; CompletionClient sends stop; RenderRequest.IsScene;
  DramaRenderClient final FORMAT CHECK after SCENE SO FAR, stop </private>/</public>, and restoration of the stripped
  closing tag before ChannelParser. No prompt content, sampling, model registration or reasoning-tier change.
- [test] `DramaRenderClientFormatEnvelopeTests` + `CompletionClientThinkingSuppressionTests` **7/7**; related
  prompt/orchestrator classes (`DramaPromptBuilderTests`, `DramaScenePromptBuilderTests`,
  `DramaStepOrchestratorTests`) **146/146**. No full suite, harness, or live session.
- [open] Rebuild/restart the app and play the next step; the running app still has the pre-change binary.

- [journal; operator rebuild] Session `9f3b8f38-a02b-42ee-bc63-fad1f6b6f696` step 3 attempt 2 **Committed**
  2026-12-24T16:04:47Z with `FORMAT CHECK` and stop `</private>`/`</public>` present in the render requests; verification
  attempt 2 `pass: true`; session head advanced to 3 (Running). The CH-004 message for `step:3:1` is the earlier
  13:53:10Z failed attempt, not the post-rebuild run. Refresh the session page to clear the stale failure panel.

## 2026-12-24 - D-530 PlayStep infrastructure error circuit survival

- [journal/log] Session `9f3b8f38-a02b-42ee-bc63-fad1f6b6f696` was at head 15; the next Play step died in the Blazor
  circuit. `dreamgenclone-20261224.log` lines 2188-2254 show a `DramaExtraction` call to `qwen4`/Basalt failing with
  `HttpRequestException` / `HttpIOException: The response ended prematurely (ResponseEnded)`, escaping
  `DramaWorkspace.PlayStepAsync` (only `DramaConfigurationException` was caught) to `Unhandled exception in circuit`.
  No step 16 row was journaled; session stayed Running at head 15. Basalt `/health` was ok and uptime unchanged after
  the drop (transient transport failure, not model/context).
- [code;test] `PlayStepAsync` and `EndStoryAsync` now catch non-cancellation infrastructure exceptions, reload and
  show `DRAMA-APP-001`; `DramaWorkspaceContractTests` pins both catch blocks. Targeted filter
  (`DramaWorkspaceContractTests` + `DramaRenderClientFormatEnvelopeTests`) **18/18**.
- [open] Rebuild/restart the app, reload the session, and retry the step. No provider retry policy was added.

## 2026-12-24 - D-531 Basalt host logs, RAM spill, qwen4 reasoning control

- [journal; host log] SSH read-only to WOOD-GAME-MAIN: `serve.cmd` launches Basalt with `--reasoning-effort high
  --min-free-vram-mib 12000 --lazy --idle-unload 600`; config qwen4 `max-context 262144`, `kv nvfp4`, one slot. Model
  load: 28.6-29.5 GiB total, cuda0 11.2-12.1 GiB, RAM 17.4 GiB; log line `ram-experts=17.2GB`. RAM spill confirmed.
- [journal; host log] The 12:33:36.880Z `DramaExtraction` failure (`ResponseEnded`, `HttpMs=0`) has no completed/error
  entry in the Basalt server log, no engine-log crash/OOM, and the server uptime/model load at 12:31:52 were stable.
  It is a transport/connection drop, not model/context/VRAM/RAM-spill failure.
- [journal; host log] Separate error line 11710: `prompt (263227 tokens) + max tokens (11984)` exceeds context
  262144, `s1 done pp=184598 ... end=error`, before the 12:31 reload; not the app's 12:33 request. The app's largest
  logged prompt is 148,758 chars. Check other qwen4 clients / keys.
- [DB; probe; journal] `SupportsThinkingControl` qwen4 0 -> 1; `DramaRender` ThinkingMode Disabled -> Default;
  `DramaExtraction`/`DramaVerifier` remain Disabled. Direct Basalt probe with `reasoning_effort: none` and
  `chat_template_kwargs` returned `OK` with `reasoning_tokens: 0`. Step 19 server log shows extraction/verifier/
  adjudication without `thinking budget 11984`, render still with it. Evidence:
  `artifacts/tmp/d531-basalt-provider-20261224/` and `artifacts/tmp/d531-qwen4-thinking-control-20261224/`.
- [open] No transport retry; D-530 code rebuild still pending.

## 2026-12-24 - D-532 qwen4 prose/context audit (open)

- [journal] Session 9f3b8f38 steps 16-19: qwen4 render prompts 59,845-65,440 chars; verifier prompts
  97,066-148,758 chars; largest logged app prompt 148,758 chars. qwen4 context 262,144; the 263,227-token
  Basalt overflow is external (D-531).
- [journal; probe] qwen4 render is contract-echo ("That's the residue. I dealt with it. I made the choice.").
  DS Flash session 1077f996 step 8 (same mouth.swallow storylet) is natural, verifier pass false (cum not named),
  committed under Commitment/AcceptWithDeviation; step 9 has the same private-thought scene clause and pass-false
  commit but keeps the private in the private. Direct A/B on the exact step-18 scene prompt: high 2,334 chars /
  5,530 reasoning tokens; low 2,143 / 1,712; none 3,537 / 0; high/low contract-echo, none violates the contract
  (new penetration, no cleanup/choice). No model/content/prompt change. Evidence:
  `artifacts/tmp/d532-qwen4-prose-ab-20261224/`, `artifacts/analysis/9f3b8f38-beat-by-beat-notes.md`.

## 2026-12-24 - D-533 completion transport retry

- [journal/log] `DRAMA-APP-001` at 14:11:28 was `HttpRequestException`/`HttpIOException: The response ended
  prematurely` at `HttpMs=0` on qwen4 `DramaExtraction`; same signature at 11:13:45, 11:58:11, 12:04:59, 12:33:36,
  13:24:55, 14:11:28. D-530 held the circuit; no new step was journaled for the 14:11 attempt; session head 19.
- [code] `CompletionClient.WithTransportRetryAsync` on the public Generate/GenerateWithReasoning paths, 3 attempts,
  250/500 ms backoff, only status-less HttpRequestException with IOException/SocketException inner. HTTP 4xx/5xx,
  cancellation and verifier/provider errors are not retried.
- [test] `CompletionClientTransportRetryTests` 3 + `CompletionClientThinkingSuppressionTests` 5 = **8/8**.
- [open] Rebuild/restart to load D-533; retry session step 20. The Basalt connection reset itself is not fixed.
  Evidence: `artifacts/tmp/d533-transport-retry-20261224/`.


## D-534..D-537 - session 9f3b8f38 covered facade, oral cover, axes mapping, exposed gate (2026-12-24)

- [code; test; journal] **Session 9f3b8f38 analysis.** Operator: "it seems to be getting stuck on living room facade
  even though the last fix was addressing this issue exactly" and "Facade the Husband should not be seeing the encounter
  but he is." The two encounters both stayed in the living-room facade (steps 5-7 `1f -> 5b oral -> finish`, steps 15-17
  `1g -> 5a oral -> finish`), no `slipped-away`/brief/private encounter. The post-`e4c6bf44` fix #4 left 5a/5b oral at
  `["lap","lower-body"]` cover; the opening frame was `Open/Exposed` (`policy.public.exposed.exhibition`, `CurrentOnly`)
  at steps 5/15 and flipped to `Covered/Facade` at 6/16; `EncounterAxesDerivation` passed raw `background` roles to
  `ReadFacadeForAudience`; the Exposed policy's `publicContact == Open` gate had no code. Full beat record and fix set:
  `artifacts/analysis/9f3b8f38-beat-by-beat-notes.md`.
- [code] **D-534.** `SceneStance.Hidden`; `SituationStance.Of(knowledge, husbandInScene, husbandInTheAct,
  husbandCanSeePair)`; `hidden` frame (no watcher POV, no `watched` fact); `ContractBuilder` hidden exclusive-pair
  clauses; `SceneBrief.ActKindPhrase("facade")` neutral; perception read in `DramaStepOrchestrator`,
  `DramaStepPlanner`, `PostEncounterState`.
- [code] **D-535.** `RoomGraph.FacadeFamily`/`FacadeFamilyForCode` map 5a/5b/6a to `FullBodyActFamily`;
  `ProducerForFrame(Facade) -> brief.slip-away`; `ApplyLadderOwnsTheOpenAct` preserves the route when the cover blocks
  an escalation; `ApplyPrivateRouteReservation` reserves it (`routeOwesCover`). `act.manual.*` stays lap-level (open).
- [code] **D-536.** `EncounterLegalityEvaluator.AudienceVantageRole` shared by `ContactAudienceRoles` and
  `EncounterAxesDerivation.Derive` (husband -> husband; principal -> other only when the room authors it; otherwise
  guests).
- [code] **D-537.** `StoryletSelector.ApplyExposedContactGate` excludes `ActExposure` contact acts whose `Contact !=
  PublicContact.Open` under an open frame with `Axes.Exposure == Exposed`; failure `exposure:exposed-contact`.
- [test] **Targeted filters.** 152 passed / 4 pre-existing skipped (`RoomGraphTests`, `FacadeCoverCapacityTests`,
  `EncounterRouteTests`, `ArcSliceOneCoreTests`, `SceneFrameContentTests`, `PostEncounterTests`,
  `EncounterPolicyResolverTests`, `SituationResolverTests`, `EncounterLegalityEvaluatorTests`,
  `ExclusivePairContractTests`); 246/246 (`StoryletSelectorTests`, `PrivateRouteTests`, `FinishReservationTests`,
  `FinishableLastActTests`, `EscalationIsNeverExcludedTests`, `DramaStepPlannerTests`, `WatcherPovContractTests`,
  `SceneBriefBuilderTests`, `DramaScenePromptBuilderTests`, `PartyRoomGraphContentTests`, `ReplayRegressionTests`,
  `RolePlayNoFallbackGuardTests`, `DirectedSelectionIgnitionTests`, `WatcherVisibilityTests`); 255/255
  (`DramaStepOrchestratorTests`, `FacadeCoverTests`, `FinishStagingInheritanceTests`, `SceneFrameStateTests`,
  `ContractBuilderTests`, `DramaPromptBuilderTests`, `SituationShapeTests`, `ActStagingTests`,
  `HeadlessSimulatorTests`).
- [test] **Pre-existing red, reported separately.** `ProfileDrivenDivergenceTests.
  DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` fails `DRAMA-SEL-001: no eligible storylet` on the
  current tree; the same failure reproduces with the D-534..D-537 production edits temporarily disabled (same seeds and
  failure list). It needs its own diagnosis and is not attributed to this pass.
- [status] No content/pack change. App rebuild/restart and a new operator session are the acceptance; old session
  `9f3b8f38` remains head 19 (step 20 failed `DRAMA-VER-001` at 13:27) and is evidence, not a test bed.

## D-538 - session 2df0e606 step 17 scene render Format failure (2026-12-24)

- [journal; code] **Session 2df0e606 step 17 analysis.** `finish.him`, head 16, pack `drama-core@2.0.1`, model `deepseek-flash`. The scene call `76f1373696614342ae18e87c29dc1078` returned the complete finish scene in `<p>...</p>`; `ChannelParser` reported `CH-002`/`CH-001`, `UntaggedSceneText` refused the `<` reply, and pre-fix `RenderSceneAsync` returned an empty scene with no violation. All three verifier requests carried `"scene":null`; the null-scene verifier exception judged the position `<public>` placeholders as the beat, and `DeterministicVerifier` ran the legacy no-scene word-band/clause checks. Attempts 2-3 rendered only positions (blind); attempt 3's open-act miss was promoted `ActDefining` and rejected with 6 violations. The discarded scene satisfied the finish contract; the watcher's facial/water-cloud finish was written without the scene. Full record: `artifacts/analysis/2df0e606-beat-by-beat-notes.md`.
- [code] **Fix.** `RepairLoop.RenderSceneAsync` returns `SceneRender` (text, raw, parse errors); a scene with no usable public is the scene's own `Format` violation; positions are not rendered blind; the scene is repaired with the parser error and the raw draft; after the budget the outcome is `DRAMA-FMT-001`. `SceneRepairInstructions` admits a scene-agent Format violation; position Format failures still repair the position. D-369's no-recovery rule is unchanged.
- [test] **Targeted.** `RepairLoopTests` **21/21** (`Run_SceneRenderDoesNotParse_RejectsWithDramaFmt001AndNeverJudgesThePositions`, `Run_SceneWithMalformedTags_RejectsWithDramaFmt001`, `Run_SceneWithUnknownTag_RepairsTheFormatAndPositionsAnswerTheRecoveredScene`); `DramaCreateRunnerTests` **10/10**; union RepairLoop + DramaStepOrchestrator + S4FailedActConsistency + SceneVerification **90/90**. Web build 0 errors (172 pre-existing warnings).
- [status] Source + targeted tests only; no content/pack change. The running app predates the fix; rebuild/restart and retry or a new session are the acceptance. Session `2df0e606` remains head 16, step 17 failed, and is evidence.

## D-541 - Model Manager per-function low reasoning effort (2026-12-24)

- [DB] Read-only query: Basalt row `5486a9f0-8d6b-4844-9dda-4eaaca1eb9b0` has `SupportsThinkingControl=1` and identifier `qwen4`; provider `ebfd7c84-c692-4b6c-93a6-0e15ea3e1703` is `http://192.168.0.10:18730`. Function rows: `DramaRender` DeepSeek `ThinkingMode=0`, `DramaExtraction` Basalt `ThinkingMode=2`, `DramaVerifier` DeepSeek `ThinkingMode=2`. No DB mutation.
- [code] `ThinkingMode.Low` added (existing integer column, no schema migration); `ModelManagerTransfer` accepts `Low`; Model Manager UI shows Low only for self-hosted providers with thinking control. `ModelResolutionService` and the analyzer/body-card resolvers reject unsupported Low; `CompletionClient` maps Low to `reasoning_effort: "low"` for self-hosted+controlled models and throws for hosted/uncontrolled Low; structured and multimodal clients map Low to low for self-hosted endpoints.
- [test] Targeted filter `CompletionClientThinkingSuppressionTests|MultimodalCompletionClientTests|StructuredTextCompletionClientTests|SceneBeatAnalyzerResolverTests|SceneBeatAnalyzerFunctionDefaultTests` **48/48**; Web build 0 errors (pre-existing package warnings); DbQuery build 0 errors.
- [open] Rebuild/restart the app. To use: assign `DramaRender` to Basalt, set Thinking / effort = Low and save; verify the prose request sends `reasoning_effort: "low"` while DSH/VS Code keep the Basalt server default high. No function assignments or CH-004 code were changed in this pass.

## D-540 - the facade cover is released when the pair route to the brief (2026-12-24, session 1be74b5d step 8)

- [journal] **Operator report.** "session 1be74b5d-f68a-417e-b13d-f02080f90e17 step 1be74b5d-f68a-417e-b13d-f02080f90e17:step:8:1 (step 8) Missing Husband Concealed watcher prose and private". Step 8's plan has only the wife/other positions; no husband `WatcherPov`/covert/private. Step 7 (`conceal.watcher.trail`) established `concealed {agent: husband, cover: dark}`, `moved {husband, garden}`, `vantage`; the state has all three in the garden. The pair were still under the step-5 facade `cover {kind: sofa, scope: facade}`; `ConcealmentState.Perceives(husband, wife/other)` was false, so `WatcherPov.AgentId` returned null and the step-8 contract used the `hidden` frame. Step 13's `WatcherPov` + `watched` appears only after step 12 released the cover.
- [code] **Fix.** `SceneBoundary` Stage 3b `ReleaseFacadeCoverOnRoute` appends a `cover` release (`kind: none`, encounter id) and a `cover-change` (`to: none`, `how: left`, `scope: facade`, scene/encounter) for the pair when a committed route leaves a facade-scoped cover; ordinary pair covers are untouched and the route successor frame is still written. `FacadeCover.LeftHow` is the new word. No content/pack change.
- [test] **Targeted.** `FacadeCoverTests.FacadeCover_IsReleasedWhenThePairRouteToTheBrief`; `WatcherPovTests.AReleasedFacadeCover_DoesNotHideThePairFromTheConcealedWatcher`; `FacadeCoverTests` + `WatcherPovTests` + `WatcherPovContractTests` + `PrivateRouteFrameTests` **64/64**; adding `SceneBoundaryTests` + `ConcealmentMultiParticipantTests` + `PrivateRouteTests` + `FacadeCoverCapacityTests` **147/147**; build 0 errors.
- [open] Rebuild/restart the running app (the 15:55 local build predates the fix). Acceptance is a new session: the facade cover is released on the slip to the brief; the husband trails; the brief acts (including step 8) carry the third `WatcherPov` position with his covert/private; the pair's contract uses the conceal frame; the old sofa cover is not in force in the garden. Session `1be74b5d` step 8 is committed and remains evidence, not a test bed. The separate step-8 content items (missing HJ and the slip-away page) are unchanged by D-540.

## D-542 - D-441/D-442 closed; D-447 accepted-advance path accepted; Phase 8 partial (2026-12-24)

- [journal] Session `1be74b5d` genesis: step 0 has `wife-desire-other`, `otherman-charmer`, `otherman-confidante`, `husband-neglect-felt`, `cheating-line {what: manual}`; no `lovers-before`/`crossed`; first `crossed` at step 9 (penetration, Engine Backstory); dyad origin `origin.husband-best-friend`. The pair were not already in a previous affair.
- [journal] Accepted-advance path accepted: step 3 display `display-answered {how: taken}` and `advance-answered {kind: display, verdict: accept}`; step 4 other-man `advance-started` overture (`om.leading-question`) and wife `desire-spoken`; step 5 band-1 `act.grind.through-cloth.other` `advance-answered {kind: act, verdict: accept}` opens `enc:5:1`. No formal `om.proposition`/`asked`, no pre-act plan; route at step 6 after the open. This is D-447's path-aware accepted advance.
- [docs] D-441 and D-442 marked CLOSED/SUPERSEDED by D-447/D-542 in their design docs, backlog, and master plan; D-447 remains the implemented rule; D-542 is the closure/acceptance decision. Master plan §7 carries the 18-row Phase 8 acceptance list.
- [acceptance] The accepted-advance / encounter-start path is accepted on session `1be74b5d` steps 3-5 (D-447/D-542). The full row 1 cycle and rows 2-18 of the 18-row matrix remain open; Phase 8 acceptance is not complete. The session's step-8 watcher miss and D-521/D-534/D-540 facade-cover issues are separate open acceptance items. No code/content/pack change in this pass.

## D-543 - first-encounter concealed-watcher POV integration proof (2026-12-24)

- [journal; code] **Defect confirmed.** Session `1be74b5d` steps 5-13: step 5 writes the facade `cover {kind: sofa, scope: facade}`; step 6's committed route writes the `policy.private.long.one` successor frame in the garden without releasing it; step 7 establishes `concealed {agent: husband, cover: dark}` + `moved {husband, garden}` + `vantage`; steps 8-12 have only wife/other positions and step 8's contract carries the `hidden` frame. The locationless cover keeps `ConcealmentState.Perceives(husband, wife/other)` false, so `WatcherPov.AgentId` is null; step 12's `cover {kind: none}` and step 13's `WatcherPov` + `watched` are the recovery. Root cause is the stale facade cover following the pair into the brief (D-540 route release).
- [test] **Integration regression test added.** `FacadeCoverTests.ReleasedFacadeCover_BindsTheConcealedWatcherOnTheNextBriefAct`: opening facade cover -> committed private route -> trail `concealed`/`vantage` -> `ConcealmentState.Perceives` true for the husband -> `WatcherPov.AgentId` returns the husband -> `ContractBuilder` frame is `conceal` -> positions are wife, other, husband `WatcherPov` with `covertActionIds: ["watch"]` -> pair contract has no `hidden` "cover hides them / he does not watch" clause. This is a targeted xUnit test, not a SessionHarness night.
- [test] **Targeted runs.** `FacadeCoverTests` **17/17** (includes the new test and the refactored route-release fixture); union of `FacadeCoverTests` + `WatcherPovTests` + `WatcherPovContractTests` + `PrivateRouteFrameTests` + `SceneBoundaryTests` + `ConcealmentMultiParticipantTests` + `PrivateRouteTests` + `FacadeCoverCapacityTests` **149/149**; build **0 errors**. No content/pack change.
- [status] D-543 backlog and handoff updated. Rebuild/restart + new session acceptance remains open; session `1be74b5d` is evidence, not a test bed. D-544 (opening facade public view) is fixed separately below (acceptance owed).
## D-544 - opening facade contact reads the room cover at contract time (2026-12-24)

- [journal; code] **Defect confirmed.** Session `1be74b5d` step 5 plan: `facadeSightline` sofa behind the couch (`heads above the back; the hands and lap behind it hidden`), `actKind: facade`, `contactAct: true`, `coverKind: none` at plan time; the step-5 contract carried the watch frame (no facade cover clause); the page had the dining table/front window/people on the floor/Ken watching; the commit wrote `cover {kind: sofa, scope: facade}`, `watched` and `husband-stance {stance: watches}` from the prose. Cause: the contract/stance read the committed concealment (empty before `FacadeCover.Effects` writes the cover) and `ContractBuilder` applied `FacadeCoverClause` only on the `conceal` frame.
- [code] **Fix.** `FacadeCover.RoomCoverHidesPair(SceneBrief)` and `RoomCoverHidesPair(LocationDefinition, StoryletEntry, IReadOnlyList<string>, int)` expose the same room-graph cover as the selector/brief. `DramaStepOrchestrator` computes `husbandCanSeePair` with `!RoomCoverHidesPair(sceneBrief)`, so the opening facade contact's stance is `Hidden` before the cover fact exists; `watcherId` null (no watch frame/watcher position/`watched`). `DramaStepPlanner.StanceForBeat`/`Direct` reads the same cover before committed concealment. `ContractBuilder` adds `FacadeCoverClause` beside the `hidden` frame clause for a facade contact act with an authored `FacadeSightline`; hidden exclusive-pair clauses apply. `FacadeCover.Effects` unchanged (still writes cover/cover-change/concealment at the opening commit). No content/pack change, no new preference rule.
- [test] **Targeted.** `SceneFrameContentTests.AnOpeningCoveredFacadeContact_UsesTheHiddenFrameAndTheRoomsCoverClause` (hidden frame, no `watched` write, facade cover clause/reveal, no watch clause, no watcher position) and `AnUncoveredFacadeContact_StillUsesTheWatchFrame`; `DramaStepPlannerTests.OpeningCoveredFacade_StanceReadsTheRoomCover_NotOnlyACommittedCoverFact`; `FacadeCoverCapacityTests.RoomCoverHidesTheOpeningFacadeAct_FromTheVisibleAudience`. Final targeted union (the five classes plus `ContractBuilderTests`, `ExclusivePairContractTests`, `SceneBriefBuilderTests`, `DramaStepOrchestratorTests`, `RolePlayNoFallbackGuardTests`) **252 passed / 4 pre-existing skipped / 0 failed**; build **0 errors**. No full suite/harness.
- [open] Rebuild/restart + new operator session acceptance. Session `1be74b5d` is evidence, not a test bed. Acceptance: the opening facade act is staged behind the room cover (hidden frame + facade clause, page matches the cover), no watch frame/`watched`/`husband-stance watches` from the frame. D-543 (brief watcher POV) and D-540 (route cover release) remain separate; D-447 accepted-advance and D-441/D-442 closure (D-542) unchanged.

## Phase 8 acceptance tracker — session `1be74b5d` and D-545 (2026-12-24)

- [journal] Session `1be74b5d` at head 32: second encounter `enc:21:2` step 21 opening at the card table uses the watch frame (3 positions; page shows Ken watching; `cover {kind: bar, scope: facade}` committed); step 22 uses the hidden frame (2 positions) while the page still places the pair at the card table with Ken present/speaking. The cover is the bar, not the act's location. Full row/evidence tracker: `PHASE8-ACCEPTANCE-1be74b5d.md`; D-545 handoff.
- [acceptance status] 18-row matrix at head 32: 2 pass (rows 3, 4), 3 fail/unproven (rows 1, 6, 10), 2 partial (rows 13, 15), 11 not exercised. Accepted-advance/encounter-start sub-part accepted (D-542); full Phase 8 not accepted. D-543/D-544 fixed at source + targeted tests with acceptance pending; D-545 open. No new code/content/pack change in this analysis pass.
## D-546 watcher keep-hiding design issue (2026-12-24)

- [journal] Session `1be74b5d` step 32 `conceal.watcher.take.predatory` (guest-room): Ken hides in the louvered closet and watches Becky/Dean; page ends "He did not move again." Facts `concealed {dark}`, `secret-voyeur-watch`, `thread-start {kind: watch}`, `seen` guest-room, `husband-stance watches`; state step 32 all in guest-room; facts also have `moved {agent: husband, loc: bunkie-one}` (does not match state/page; open question).
- [code; content] Current design requires the rendered watcher return after the encounter ends (D-322/D-356/D-378): `WatcherReturn.AwaitingReturn`, `StoryletSelector.WatcherReturnPending`, `finishresolve.return` held until `watcher-returned`; `conceal.watcher.return` is the bridge. Operator intent: the watcher should keep hiding; return not mandatory. Logged as OPEN DESIGN ISSUE D-546 (not a defect) with design questions; no code/content change. D-322/D-356/D-378 remain current pending the operator's ruling.
## Acceptance session `21984a4b` — D-544/D-540/D-543 accepted; D-545/D-546 open (2026-12-24)

- [journal] Session `21984a4b-eaa6-42d6-8e58-824f09414942`, Running, head 8, pack `drama-core@2.0.1` (applied 23:09:49Z), scenario `a3f6e87d-a6b-4161-9888-efec7db35039`. The fixed build is live.
- [journal] **D-544 accepted at step 5**: `act.touch.clothed.other` (living-room) plan 2 positions, pair contract hidden frame + long-couch `FacadeCoverClause`; page behind the long couch, Ken in the couch not watching; no `watched`/`husband-stance`. **D-540 accepted at step 6**: `cover {kind: none}` + `cover-change {to: none, how: left, scope: facade}`, pair moved to hot-tub. **D-543 accepted at step 8**: `act.penetrative.missionary` plan/render 3 positions, third husband `WatcherPov` with covert `watch` + private; pair contract on the conceal frame ("Nobody knows where she is..."; "a witness may be present and may watch"); state all three hot-tub; no stale cover.
- [journal] **D-545 not exercised** (this session's first facade is correctly covered behind the sofa; no card-table/bar case); **D-546 design issue not fixed** (no watcher take/return yet). Full 18-row Phase 8 matrix not accepted by this targeted session. Acceptance notes `artifacts/analysis/21984a4b-acceptance-notes.md`; decision D-547.

## D-545 — covered facade hidden frame places the pair at the cover (2026-12-24)

- [journal] Session `1be74b5d` step 21 opening `act.touch.clothed`: `cover {kind: bar, scope: facade}`, `cover-change {to: bar, how: taken, scope: facade}`, `encounter-frame policy.public.covered.extended` with `game-room.bar` in `materialContext`; step 22 `act.touch.clothed.other.hungry` has the hidden frame and no husband position. The page at steps 21/22 places the pair at the card table while the cover zone is `game-room.bar`. Session facts contain no `at-table` fact, so there is no sub-room place state to compare with the sightline (queried `DramaFacts` for `FactTypeId` `at-table`/`cover`; `at-table` absent).
- [code] **Fix.** `ContractBuilder.FacadeCoverClause` now requires the covered facade beat to place the pair at the authored cover: the pair are at the cover, `FacadeSightline.ZoneLabel` is where the act happens, and if the last page left them elsewhere this beat puts them behind it before the contact. The clause remains a must-include on every rendering position of a covered facade contact (hidden and D-396 conceal frames); uncovered facades keep the watch frame + `WatcherPov`. No state/fact/content/pack change.
- [test] `SceneFrameContentTests.ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone` (game-room card-table chair -> bar, hidden, two positions, no husband, cover/placement must-includes, no watch clause) **1/1**; `SceneFrameContentTests` + `FacadeCoverCapacityTests` + `DramaStepPlannerTests` + `DramaStepOrchestratorTests` **104/104**; adding `ContractBuilderTests` + `ExclusivePairContractTests` + `SceneBriefBuilderTests` + `FacadeCoverTests` + `WatcherPovTests` + `RolePlayNoFallbackGuardTests` **146 passed / 4 pre-existing skipped / 0 failed**; build **0 errors**. No full suite/harness.
- [status] D-545 handoff/backlog/decision updated; D-544/D-543 cross-references and Phase 8 tracker updated. **FIXED at source + targeted tests; rebuild/restart + a new operator session is the acceptance**; session `21984a4b` did not exercise D-545. Session `1be74b5d` remains evidence, not a test bed.
## Session `21984a4b` continued to head 17 — D-545 not exercised; D-546 forced-return evidence (2026-12-24)

- [journal] Steps 9-11: watcher POV present at the hot-tub (3 positions, husband `WatcherPov`); step 10 finish + scene-close; step 11 finish-resolved. D-543 remains accepted through the finish/resolve.
- [journal] Step 12: `conceal.watcher.return` — Ken leaves the bamboo, returns through the kitchen to the long couch, composes; facts `watcher-returned`, `concealed {cover: none}`, `moved` kitchen/living-room; step 13 wife return; steps 14-17 post-encounter. This is the current D-322/D-356/D-378 mandatory return and evidence for the open D-546 keep-hiding design issue.
- [journal] D-545 not exercised in steps 1-17: only covered facade is step 5 (pre-fix, sofa/Brief; plan lacks the new "The pair are at the cover..." clause); no game-room bar/card-table covered facade. D-545 remains FIXED with acceptance owed from a new covered-facade session. D-544/D-543/D-540 remain accepted on this session. No code/content/pack change.
## D-546 parked for dedicated design (D-548) (2026-12-24)

- Operator direction: "Do not look at this one, it needs to be designed, D-546 this is special situation." D-546 is not a defect, not a Phase 8 acceptance item, and not to be judged/implemented from session `21984a4b` (including step 12 `conceal.watcher.return`). It is PARKED for a dedicated design (D-548); handoff/backlog/tracker marked PARKED — DESIGN REQUIRED. D-543/D-544/D-540 acceptance unaffected. No code/content/pack change.
## Session `21984a4b` second arc to head 26 — D-549 old Open/0 vs Public+Covered; catch falls flat (2026-12-24)

- [journal] Steps 18-21: post-encounter cards; step 19 `wife.catches-him` check falls flat — no `mutual-pretense`, page stays in her view with no Ken; step 20 Ken notices the blue swimsuit strap/crimson lace; steps 21-23 party thins, display.pretends (displayed/answered/taken), om.leading-question (advance-started overture). Step 24 conceal.watcher.take.predatory is the parked D-546 special situation (not judged).
- [journal; code; content] Steps 25-26 `enc:25:2`: page is public view at the long dining table with the party at the cards/hearth ("Nobody turned", Dana passes close); plan is old `Open/0` (`actKind open`, `situation Open`, actBudget 0, finishAllowed false, no facadeSightline/cover); encounter frame is `policy.public.covered.brief` (Public/Covered/Absent/Brief/Spontaneous, actBudget 2, finish allowed, room-cover context); pair contract is the conceal frame; no cover fact. The old Open kind bypasses D-544/D-545; `policy.public.exposed.exhibition` is not selected. New open defect **D-549**; handoff `D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md`. D-545 remains not exercised; D-543/D-544/D-540 remain accepted. D-546 parked (D-548). No code/content/pack change.
## Session `21984a4b` final review to head 38 — second encounter finishes private-long; D-549 remains opening mismatch (2026-12-24)

- [journal] Steps 27-31: route to `bunkie-one`; successor frame `policy.private.long.one` (Private/None/Absent/Long, budget 5, finish allowed, routeCompletedAtStep 27); private kisses/oral; finish at 31 (In Mouth Swallow) + scene-close. The finish used private-long, not old Open/0; the old Open/0 did not block the finish after the route. Steps 32/34 watcher follow/return are the parked D-546 special, not judged. Step 35 wife return; 36-38 post; session Running at head 38.
- [outcome] D-549 remains the public opening plan/frame/page mismatch at steps 25-26 (old Open/0 plan vs `policy.public.covered.brief` vs public party page) and the old `actKind open` label on route 27 while the frame is private. D-545 not exercised; D-546 parked (D-548); D-543/D-544/D-540 accepted. This completes the review at the current head. No code/content/pack change.
## D-549 root-cause analysis and fix plan (2026-12-24 analysis pass; no code/content/pack change)

- [journal; code; content] Re-queried session `21984a4b` steps 23-28 in `DreamGenClone.Web/data/dreamgenclone.dev.db`: step 25 `brief.situation` `Open/0/false` vs `encounterFrame` `Facade`/`policy.public.covered.brief`/budget 2/finish true; step 26 `brief.actKind` `open`, `actBudget` 2 from the frame but `actFinishAllowed` false from the Open row; step 27 route plan `open` with successor frame `policy.private.long.one` (budget 5); step 28 plan Private row budget 3 vs `encounterActBudget` 5. Root cause: the frame uses D-527 axes/policy while the plan/selector use the old `ActSituationDerivation`; `SceneBudget` copies the old derivation's `ActKind`, `BuildSceneBrief` runs before the pending frame is resolved, and Open skips `FacadeSightline`/D-544/D-545/`FacadeCover.Effects`. Fix plan: make the frozen frame the one source for the Public+Covered v2 encounter plan's kind/budget/finish (opening beat included), resolve pending frame before the opening brief, align selector pre-pick kind, fail loudly on mismatch, retire old Open from the Public+Covered v2 path (legacy replay only). **Operator ruling (2026-12-24):** D-549 is the covered-facade fix only; Exhibitionism in Public is out of scope and is not to be enabled, tested, or made to work in this item. Details in `D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md` "Root-cause analysis". No code/test/content change.
## D-550 catch precondition fix and D-551 facade take-cover direction (2026-12-24)

- [journal] Session `21984a4b` step 19: post-encounter card game; first encounter closed at 12, watcher returned at 14, no scene open, husband at cards not hidden; old `hides-knows` persisted and let `wife.catches-him` fire. Operator correction: it should not fire; she must be in an active encounter with the husband secretly watching/behind cover; the catch leads to the she-knows-he-knows/both-pretend path.
- [content/test/pack] `wife.catches-him` preconditions add `count(fact('scene-open',{a:wife})) > count(fact('scene-close',{a:wife}))` and `hidden(husband)`. The catch check remains; lands writes `mutual-pretense`. New `CrossingContentTests.TheCatch_RequiresAnActiveEncounterAndAHiddenWatcher`; `CrossingContentTests` 8/8; pack `drama-core@2.0.2` (979 entries, hash `62c13265...`); `drama-seed` inserted=0 upgraded=1 skippedOperatorEdited=2 unchanged=976 pack 2.0.2. Session `21984a4b` remains pinned 2.0.1; new session is acceptance. No code change, no publish/restart.
- [design direction] D-551: the facade take-cover opening should be a wife/other move like a flirt; the other actor can follow. D-545's contract-placement fix did not block facade starts; second encounter 25-26 was old Open/0 (D-549); the missing piece is a pre-encounter take-cover move (`frame.cover.take` requires open scene; `cover.pair.take` requires intimacy-step). Flow confirmation pending; no implementation; D-545 acceptance remains owed.
## D-552 operator observations — notes only (2026-12-24)

- [journal; content] Session `21984a4b` first encounter: display step 3, formal proposition step 4, act step 5; no pre-encounter flirts/word events/low-rung facade covers. Post-first-encounter: display.pretends (deniable), om.leading-question overture, watcher take, second act; no formal proposition/facade-area follow test. Beat budget: current policy actBudget follows Time/one-shared count (private brief 2/some 3/long 5; public covered brief 2/extended 3; public exposed exhibition 2 all times), while operator expects high risk = short and lower discovery = higher.
- [notes only] Recorded as D-552; no code/content/pack change and no design resolution in this pass. D-551 (facade take-cover), D-549 (old Open), D-545 (acceptance owed) remain open; D-546 parked (D-548). Full note: `D552-PACING-DISPLAY-BUDGET-OBSERVATIONS.md`.
## D-549 covered-facade fix (2026-12-24)

- [code] Root cause fixed: `ActSituationFacts` gains the required `PublicCovered` reading; `ActSituationDerivation.Derive` treats it as `Facade` after Brief/Private precedence; `DramaStepPlanner.SceneSituationFacts` reads the frame's Public+Covered axes; `DramaStepOrchestrator` resolves the opening pending frame before the live kind/brief, passes it to the derivation and `BuildSceneBrief`, and the brief carries the frozen frame's budget/finish for both an open encounter and the opening pending frame; `SceneBriefBuilder` accepts encounter budget/situation on `OpensScene`. Missing pending frame on an opening beat throws `DRAMA-CFG-003`. No content/pack change, no exhibitionism wiring/content change, no selector pre-pick alignment (named follow-up).
- [test] New `D142ActSituationTests.APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband`, `SceneActBudgetTests.APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed`, `SceneActBudgetTests.AnOpeningPendingFrame_FeedsTheBriefBudgetAndFinish`; fixtures updated for the required reading and the opening-beat message. Build **0 errors** (.NET 9 SDK). Targeted union (D142ActSituationTests, WatcherVisibilityTests, SceneActBudgetTests, DramaStepOrchestratorTests, FacadeCoverCapacityTests, SceneFrameContentTests, SceneBriefBuilderTests, EncounterBudgetAccountantTests, DramaStepPlannerTests, ContractBuilderTests, FacadeCoverTests, ExclusivePairContractTests, RolePlayNoFallbackGuardTests, SceneFrameStateTests, EncounterFrameTests, ActBudgetPolicyTableTests, EncounterRouteTests, PrivateRouteTests) **382 passed / 4 pre-existing skipped / 1 pre-existing red** (`D142ActSituationTests.ActSituation_IsRefusedWhenARuleIsBroken`: budget 7 vs current `ActBudgetCeiling = 8`, unrelated). No full suite/harness.
- [status] FIXED at source + targeted tests; rebuild/restart + a new operator session is the acceptance. Acceptance: second Public+Covered encounter plan `Facade` with frame budget/finish, pair at the authored room cover, hidden frame/cover clause, no public-view page, no old `Open/0`; watcher POV remains (D-546 parked); D-545 acceptance still separate.
## D-549 acceptance session 27b5ca1e / D-553 flow defect (2026-12-24)

- [journal] Session `27b5ca1e-316c-4b06-bf90-2138ffbe56a3`; Running, head 21; active pack `drama-core@2.0.2`. Step 5 `act.touch.clothed.other` plus plan Facade/frame `policy.public.covered.brief` (Public/Covered/Outsider/Brief/Planned) and the page behind the long couch: the D-549 Public+Covered opening passes.
- [journal] Step 9 `act.penetrative.missionary.hesitant` carries a prose `near-discovery {a: husband, b: wife, how: saw, what: "Becky's eyes went over his shoulder and stopped at the stalks..."}` and `scene-close enc:5:1 reason: interruption`. The step-9 page still shows the act continuing. This is the D-546 special watcher near-discovery (parked; not judged).
- [journal] Steps 10-12: `display.upskirt.daring`, `frame.camera.plant`, `om.flirt` at the hot-tub (first encounter closed). Step 13: `act.penetrative.pounding` (rung 5) opens `enc:13:2`; plan Brief/3, frame `policy.private.some.one` Private/None/Absent/Some/Spontaneous budget 3; 3 positions. Steps 14-15 manual; step 16 finish.him; 17 resolve; 18 watcher return; 19 finishresolve.return; 20 wife.composes; 21 wife-husband-probe. In-act finish facts at 13/14 are the wife's orgasms; terminal finish at 16.
- [journal] Plan/frame: step 6 route plan Facade/2 vs successor frame Private/Some/3; steps 7-9 plan Brief/3 vs frame Private/Some/3; step 13 plan Brief/3 vs frame Private/Some/3.
- [decision] D-549 opening fix passes at step 5 but the flow fails; D-549 acceptance not met. The D-549 selector pre-pick follow-up ("the selected opening act is not shape-exclusive") is exposed; route/continuation/Private/Some plan/frame still not reconciled. D-553 open; no code/content/pack changes in this diagnosis pass; D-546 parked; D-545 acceptance owed; D-551 separate; D-552 notes-only.
## D-553 correction (2026-12-24) — beats 8-10 are continuous; near-discovery close at step 9 is unsupported

- [journal; operator correction] The preceding D-549/D-553 entry misread the flow. Session `27b5ca1e` beat 8 is `act.penetrative.missionary`; beat 9 is `act.penetrative.missionary.hesitant` and the page shows the act continuing ("Wait — Dean"; her eyes go to the bamboo/lit house; "Go on... I just needed a second to know I was doing it"); beat 10 is `display.upskirt.daring`, the woman's offer inside the same encounter. The step-9 `near-discovery` fact (`a: husband`, `b: wife`, `how: saw`, "one heartbeat certain of it...") is not supported by the page; Ken first appears at step 11. The `scene-close enc:5:1 reason: interruption` at step 9 is a premature/unsupported close. The new `enc:13:2` at step 13 is downstream; the earlier post-interruption/selector-primary framing is retracted.
- [status] D-549 opening at step 5 passes; D-553 primary is the unsupported near-discovery fact/SceneBoundary close; the step-10 display must stay inside the encounter. D-549 selector pre-pick/plan-frame follow-up remains separate; D-546 watcher/camera special parked and not judged; D-549 acceptance blocked by D-553. No code/content/pack changes.
## D-553 full-sequence check (2026-12-24) — steps 11-21

- [journal] Session `27b5ca1e`: step 11 `frame.camera.plant` (Ken comes out, speaks "It's only me. Came out for a bit of air", plants the camera, leaves; the pair stay); step 12 `om.flirt` (the pair talk/flirt in the tub; no scene break); steps 13-16 `act.penetrative.pounding`, `act.manual.mutual` (Becky's eyes on the taped phone), `act.manual.mutual.other.hesitant`, `finish.him` (terminal finish at 16); step 17 `finishresolve.hand.wipe`; step 18 `conceal.watcher.return`; step 19 `finishresolve.return`; step 20 `wife.composes`; step 21 `world.movement.wife-husband-probe`. The pages 8-16 are one continuous hot-tub encounter; 17-21 are its resolve/return/post. The engine's new `enc:13:2` at step 13 is downstream of the step-9 premature close.
- [status] D-553 primary remains the unsupported step-9 near-discovery fact/SceneBoundary close; D-549 opening at step 5 passes; D-549 selector pre-pick/plan-frame follow-up remains separate; D-546 watcher/camera special parked and not judged; D-549 acceptance blocked by D-553. No code/content/pack changes.
## D-553 interruption clarification (2026-12-24) — interruptions wanted; step-9 close did not properly end the encounter

- [operator] ":5:1 reason: interruption - interuptions are fine and something wanted in the system except this did not properly end the encounter wiith a interuption (i dont care what was recorded as fact it is not what was read on page)."
- [status] Interruptions stay enabled; do not suppress them. The defect is that the step-9 `enc:5:1` close is not a real, page-visible interruption/ending: the page continues one encounter through step 16 (display/offer, Ken's camera visit, flirt, pounding/manual/finish); the internal near-discovery fact is not authority. The fix must make an interruption close a real page-visible event that ends the encounter, or not close. D-553 reframed to interruption-ending integrity; D-549 opening at step 5 passes; D-549 selector/plan-frame follow-up separate; D-546 watcher/camera special parked; D-549 acceptance blocked by D-553; no code/content/pack changes.
## D-553 beat-sequence focus (2026-12-24) — interruptions/camera allowed; the beat flow is broken

- [journal; operator] "I dont know do not get off track... the sequence of this session is broken badly... they are supposed to flow one to next." Pre-first: 2 world.join-the-party → 3 display.kneel.unaware → 4 om.proposition → 5 act.touch.clothed.other (first encounter too soon; no additional flirts/words/low-rung facade covers). After the 9 interruption: 10 display.upskirt.daring (woman's offer) → 11 frame.camera.plant (allowed) → 12 om.flirt (wrong; should be proposition/move to facade) → 13 new encounter on rung-5 pounding (no build) → 14/15 manual → 16 finish. Beats 10→11→12→13 do not flow.
- [status] D-553 is the beat-sequence defect; the interruption at 9 and the camera at 11 are allowed, not the defect. D-549 opening at 5 passes; D-549 selector/plan-frame follow-up separate; D-546 parked; D-549 acceptance blocked; no code/content/pack changes.
## D-553 full-information correction (2026-12-24) — Covert watcher near-discovery close; D-552 future feature

- [journal/code] Step 9 page: act continues; watcher covert: "One heartbeat I am certain of it"; extraction writes near-discovery channel Covert, how=saw; SceneBoundary.NearDiscoverySeenAny checks names + how=saw and closes the pair scene; commit `scene-close enc:5:1 reason: interruption`; step 10 plan encounter.isOpen=false, acts fail scene-gap, display selected; page continues; new enc:13:2 at 13. The Covert fact is valid risk/knowledge; the pair do not know; the close is the bug. D-549 opening pass; D-549 selector/plan-frame follow-up separate; D-549 acceptance blocked; D-546 parked; no code/content/pack changes.
- [scope] D-552 is a future feature request, notes only, not implemented; not a current defect and not D-553. The earlier D-553 beat-sequence/D-552 framing is retracted. D-553 handoff/backlog corrected to this full mechanism and fix/acceptance requirements.
## D-553 fix (2026-12-24) - Covert/Private watcher near-discovery no longer closes the pair encounter

- [journal] Session `27b5ca1e` step 9 `DramaFacts`: `near-discovery {a: Ken, b: Becky, how: saw}`, `Provenance: Prose`, `Channel: Covert`; step 11 is a `Public` `near-discovery {how: heard}`. The step-9 page continues the act; the step-9 `scene-close enc:5:1 reason: interruption` was therefore triggered by a watcher risk/knowledge fact that the pair do not perceive.
- [code] Root cause: `SceneBoundary.NearDiscoverySeenAny` (called from `PolicyCloseReason` for pair/group) and `SceneBoundary.NearDiscoverySeen` (non-policy pair) closed on fact type + participant names + `how: saw` without checking the fact's channel. Fix: new `SceneBoundary.SharedPage` requires `FactChannels.Public`; both helpers now skip Covert/Private facts. The watcher near-discovery stays in the facts; genuine interruptions (Public saw near-discovery, `discovered`, clear-sightline room interruption) and all other close triggers are unchanged. No content/pack change.
- [test] `SceneBoundaryTests.ANearDiscovery_ClosesOnlyWhenItIsPublicAndRecordsThatTheyWereSeen` (Public saw closes; Covert and Private saw do not and the fact remains), `SceneBoundaryTests.AGroupNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting` (non-policy group, Covert/Private/Public), `EncounterPolicyResolverTests.PolicyNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting` (pair and shared/group policy paths, Covert/Private/Public). Targeted `SceneBoundaryTests|EncounterPolicyResolverTests`: **84 passed / 0 skipped / 0 failed**; build **0 errors**. No full suite/harness.
- [status] FIXED at source + targeted tests; **rebuild/restart + a new operator session is the acceptance** (step 9 act continues, no `scene-close`, step 10 open encounter, one encounter through step 16 finish, no new `enc:13:2`, D-549 opening still passes). D-553 handoff/backlog/HOLISTIC re-stamped; `ENCOUNTER-ENGINE-REFERENCE`, `ENCOUNTER-STATE-MACHINE-DESIGN`, `SCENE-FRAMING-DESIGN` D.10 and `IMPLEMENTATION-DECISIONS` S4-14 updated; DECISIONS.md D-553 entry appended. D-549 selector pre-pick/plan-frame follow-up separate; D-546 parked; D-552 notes-only; D-545 acceptance owed.

## D-554/D-555/D-556 implementation (2026-12-25) - pre-first-encounter pacing, live crossing fade, deliberate display escalation

- [content; test] D-554 gate applied to 151 storylets: `om.proposition`, `wife.proposition`, `om.touch`, and the 148 one-on-one ladder acts (`act.*` ladder except the two `act.group.*` rows). New `PreEncounterPacingContentTests` 4/4: gated/excluded list, truth table (flirt leg + `desire-spoken`, or `crossed`), unaware clause, display drive effects. Fixtures updated: `ExposureStateTests` (SelectActs), `DisplayAnswerTests` (also D-527 fixture: frame, durable id, maxOtherMen, Axes), `DisplayAnswerChainTests`, `PrivateRouteContentTests`, `RefusalEndsTheEncounterTests`.
- [code; test] D-555: `CrossingUtility` sets extended; `EligibilityCandidate.CrossingBias` (journaled like `ArenaBias`) -> `AgentCandidate` -> `AgentPolicy.Propose` utility; no display-debt exemption; display effects add `need.sexual`/`drive.pursuit` (+4/+2; +2/+1 facade; per viewer multi-viewer). New tests in `CrossingUtilityShiftTests` and `AgentPolicyTests`.
- [content; test] D-556: `(agent(wife).disposition.attentiveness <= 35 or agent(wife).affect.intoxication >= 30)` on the three wife-unaware variants; `display.unaware` untouched.
- [pack; journal] `drama-core@2.0.3` (979 entries, hash `216c100bbba10260f07f95be4badb52619af69437b54b9ca84d6133dbbdcd70d`); `drama-seed --check` 979; `drama-seed` upgraded=177 skippedOperatorEdited=2 unchanged=800.
- [test; status] Targeted union (PreEncounterPacingContentTests, CrossingUtilityShiftTests, AgentPolicyTests, ExposureStateTests, PrivateRouteContentTests, RefusalEndsTheEncounterTests, DisplayAnswerTests, DisplayAnswerChainTests, EntryActReachabilityTests, PackValidityTests, ConsequenceWiringTests, ActRelocationTests, ClothedTouchEndowmentTests, CrossingContentTests): **132 passed / 2 failed**; the 2 are pre-existing `PrivateRouteContentTests.ContinuationAct`/`SubsequentAct` reds (also red at HEAD baseline). Content-namespace sweep at HEAD baseline: 75 failed / 807 passed / 82 skipped / 964; after the change: 75 failed / 811 passed / 82 skipped / 968 — same 46 pre-existing failing methods, the 4 new tests pass. Build 0 errors. **Status:** IMPLEMENTED at source + tests; **rebuild/restart + new operator session is the acceptance**. No app publish/restart, no harness run.
## D-554/D-555/D-556 acceptance analysis (2026-12-25, session `5e1e9345-1604-4f16-9e27-cfcbe80e2cc0`, head 40 Running; session still advancing)

- [journal] Pack: served `drama-core@2.0.3` (hash `216c100b…`, 979 entries), applied 2026-12-25T17:56Z; session created 17:57Z. Cast `wife.uninhibited` / `om.experienced` high-libido / `husband.observer`.
- [journal] **D-554 PASSED.** Steps 3–5: `om.proposition`, `wife.proposition`, `act.touch.clothed`, `act.touch.clothed.other`, `om.touch` ineligible with failedClauses `fact:courted`/`fact:wife-desire-other`/`fact:desire-spoken`/`fact:crossed`; only the 16 non-ladder flirts eligible. Step 4 `om.leading-question` → `desire-spoken`; step 5 `om.flirt` → `courted`; step 6 gate open (48 act candidates eligible — the 16 non-ladder flirts plus 32 ladder acts — both formal offers eligible) and `act.touch.clothed` opens `enc:6:1`. Sequence display.reach-up (3, 0.96916) → om.leading-question (4) → om.flirt (5) → act (6). The man's act (0.905575) was round-excluded (he acted at 5); the wife's act (0.767115) opened.
- [journal] **D-555 implementation live.** Non-pinned reports show `crossingBias` 0.35 for `om.flirt`/`om.leading-question`/`om.proposition`/`wife.flirt`/`wife.proposition` and 1.5 for `om.assumes`/`om.asks-again`/`wife.invites`/`display.*` from step 11 onward; pinned reports (steps 3–6, 22, 32–33) journal bias 1 (D-190 pin report returns before `ApplyCrossingBias`; the director's baseline report is not persisted). `crossed` at step 9. Display drive verified: step 3 other `need.sexual` 50→54, `drive.pursuit` 46.69→48.69. No court move played post-crossed. **Positive half NOT met:** second encounter opens on the man's `act.touch.clothed.other` 0.905575 (step 21), third on the wife's `act.grind.through-cloth` 0.794115 (step 32); no direct move/invitation chosen. Cause: stale display-clearing `MayPreferAct` after the close (D-508 branch not scene-scoped) keeps the man's act 1.10, and the manager intent urgency floor 1.0 beats his raw urgency 0.54 (0.85 × 1.5 × 0.54 ≈ 0.6885 < 0.905575).
- [journal] **D-556 precondition live.** `display.kneel.unaware`/`display.bend.unaware`/`display.upskirt.unaware` ineligible at steps 3–4 with failedClauses `agent(wife).disposition.attentiveness`, `agent(wife).affect.intoxication` (wife attentive 45.59, sober 0). No unaware display played; positive branch unproven.
- [journal] **New items:** D-560 (stale display-clearing `MayPreferAct` / D-555 positive half), D-561 (Public `saw` near-discovery on the opening step did not close: step 6 `near-discovery` + `scene-open`, encounter ran to step 11), D-562 (`courted` direction/what inconsistency: step 2 prose a=wife,b=other; step 5 om.flirt a=other,b=wife without `what`).
- [notes] `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`. New analysis queries under `DreamGenClone.DbQuery/queries/` (drama-session-row, drama-session-pin, drama-session-dims-trace, drama-session-gate-trace, drama-session-eligibility-detail, drama-session-direction, drama-session-deltas). No code/content/pack change by this analysis.
## Section 2/4 addendum (2026-12-25) - operator observation: the second encounter jumps in directly (D-563)

**Observed [journal: 5e1e9345].** Steps 19-20 `watch` thread; step 21 resolves it and starts `escalation` with the act. At step 21 `om.flirt`/`om.leading-question`/`om.proposition`/`om.assumes`/`om.asks-again`/`wife.flirt`/`wife.invites`/`wife.meet-me`/`display.bend`/`display.kneel`/`display.upskirt` fail `thread:watch`; the flash family also fails `display_safe_audience`; the ladder acts stay eligible and `act.touch.clothed.other` 0.905575 opens `enc:21:2`. Same at step 31 -> 32 (`act.grind.through-cloth` 0.794115 opens `enc:32:3`). **Cause [code]:** `StoryletSelector.ApplyThread` excludes any beat of another kind from the live thread; the `watch` concurrent-lane exemption covers only `IsEscalation` (ladder/finish), `IsDisplayResponseOverture` while the debt is owed, and relocations - not the courtship/direct/invitation/display beats. Plus D-560 (stale display-clearing `MayPreferAct` keeps the man's act 1.10; direct move 0.85x1.5x0.54 = 0.6885 < 0.905575). **Open:** D-563 (watch-lane exemption for the pair's approach/display/invitation/direct beats), the flash `display_safe_audience` behind a watching husband, and D-560. Notes: `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`; backlog D-563.
## Section 2/4 addendum (2026-12-25) - camera-plant family disabled for now (operator; D-546)

Operator: "Camera Plant is not implemented properly. Can we somehow just Disable that Beat for now?" Done [content]: `frame.camera.plant`, `frame.camera.plant.proving`, `frame.camera.plant.watching` now end their precondition with `and false` (Description note added); pack `drama-core@2.0.4` (979 entries, hash `e0efdb422dfeba3d85df5af4981de61f2efc46882cb6cd34cb0b773d77f0f7d3`); `drama-seed` upgraded=3 skippedOperatorEdited=2 unchanged=974. Target tests: S4WatcherArcTests, Session04cd8e4cTests, SceneFrameStateTests, SiblingInterestLintTests, PackValidityTests, PreEncounterPacingContentTests, Phase3FinalBatchTests, WatcherMemoryTests, WatcherPovContractTests pass; the 2 WatcherTrailTests reds are the pre-existing D-513 `EngineSettings.advanceResponse` fixture gap. **Limit [journal: 5e1e9345]:** the `watch` thread at step 19 was started by `conceal.watcher.trail`; the camera plant only continued it at step 20. Disabling the camera plant alone does not remove the watch thread or the `thread:watch` exclusion of the pair's display/court/direct beats (D-563) - the next session may still jump in. `frame.camera.found*` stays (its `recorded` prerequisite is now never written).
## Section 2/4 addendum (2026-12-25) - D-563/D-560 consumer and risk assessment (operator: "are we going to break other things?")

**D-563 [code/tests].** Watch-lane exemption at `StoryletSelector.ApplyThread` 3628-3635; mismatch 3698-3700; watcher lane already survives at 3668-3674. Green tests affected: `DisplayResponseSelectionTests.TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact` (asserts the overture is `thread:watch` excluded after the debt clears; would become watch-lane eligible - update) and `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane` (constrains the exemption to pair-only beats; keep `other2` excluded). `EncounterRouteTests.AWatchedScene_StillLetsThePairLeave` unaffected. Pre-existing red consumer tests (D-513 `advanceResponse`/band fixtures): `WatcherTrailTests` 2/3, `SceneThreadTests.ALiveWatchThread_DoesNotExcludeTheLadder`, 4 other `SceneThreadTests`; D-563 should repair those fixtures so the consumer proof is green. Semantics: a pair display/approach under watch resolves the watch thread (as the act does) and the watcher's lane survives (D-241); document. Flash: still fails `display_safe_audience` because visible non-husband guests/host are present (spouse exempt) - separate question.

**D-560 [code/tests].** `MayPreferAct` computed in `StoryletSelector` 494-522, read by `DramaStepPlanner` 711-742 -> `AgentDirector` -> `AgentPolicy.Alignment` 395; selector draws do not read it. No green test pins the cross-close true case; `AdvancePlanTests` false case (debt owed) unaffected; `AgentPolicyTests`/`DisplayResponseSelectionTests` pass explicit values. New tests needed (in-scene true, after-close false, prior-scene answer + post-close overture true, debt owed false); scope on `OvertureStep > lastClose`; `LastCloseStep` is private (reuse/expose). Within an encounter `OpenActCode` still gives the man's act 1.10; only the opening after a close resets. With D-563 alone the woman's display (~1.45) leads; without an eligible display her act (0.767) still edges the man's direct move (~0.6885) - `om.assumes` leading needs the intent floor (D-560 option b). D-560 alone leaves the watch exclusion. Notes: `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`; backlog D-560/D-563.
## Section 2/4 addendum (2026-12-25) - D-563 + D-560 IMPLEMENTED (second encounter keeps the first encounter's lead-up)

Operator: "Second encounters need to just like the first ones except they have different lead up to them." Implemented [code+tests+docs]:
- **D-563** `StoryletSelector.ApplyThread` + `IsPairLeadUpBeat`: under a live `watch` thread the pair's own lead-up stays eligible (pair-only: exactly wife + primary other, initiated by wife/other: overtures/direct moves/displays/invitations/touches). Multi-other/group/watcher beats stay out (the `other2` overture still `thread:watch`); ladder D-241, watcher lane, relocation D-284, watch-yields-to-act D-463 unchanged. A pair lead-up that plays resolves the watch. Flash still needs `display_safe_audience` (visible non-husband guests/host block; spouse exempt).
- **D-560** `AcceptedAdvanceGate.HasDisplayClearingOvertureSinceClose` + `StoryletSelector` 494-495: display-clearing `MayPreferAct` scoped on the clearing overture (`OvertureStep > LastCloseStep`); within an encounter `OpenActCode` still 1.10; after a close the unaccepted man's act is 0.15.
- **Tests:** `DisplayResponseSelectionTests` 13/13 (new `LiveWatch_KeepsThePairsLeadUpBeats`, `DisplayClearingOverture_WithinTheScene_KeepsTheActPreference`, `SceneClose_ResetsTheDisplayClearingActPreference`, `OvertureAfterAClose_StillGrantsTheActPreference`; updated `TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact`); `WatcherTrailTests` 12/12 (fixtures: `AdvanceResponsePolicy` + `crossed`); `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane` green. Targeted watch/selector/planner run **309 passed / 5 failed** - the 5 are pre-existing `SceneThreadTests` D-513 fixture reds (four synthetic-ladder band gaps; `ALiveWatchThread_DoesNotExcludeTheLadder` band fixed, now missing its open-scene encounter frame). `DramaStepOrchestratorTests` 55/55; content/encounter regression 186/189 with the 2 pre-existing `PrivateRouteContentTests` + 1 pre-existing `SceneLoopTests`. No new reds.
- **Docs:** ENCOUNTER-ENGINE-REFERENCE §3.2A/§3.2C/§3.2D; DECISIONS D-563/D-560 + camera-plant disable; backlog D-560/D-563 IMPLEMENTED + D-546 follow-up; notes `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`.
- **Pack:** `drama-core@2.0.4` unchanged (code only); camera-plant family stays off. Rebuild/restart + one operator session = acceptance.
## Section 2/4 addendum (2026-12-25) - D-383 flash ruling: bare flash allowed in front of the party; `display_safe_audience` removed from the four explicit rows

Operator: "Do Flash = the bare offer, allowed in front of the party. Remove display_safe_audience." [content] Removed `display_safe_audience(wife, other)` from `display.flash.ass`, `display.flash.pussy`, `display.flash.tits`, `display.upskirt.showpussy` (Description note added); the `display:explicit-nudity` tag, `display:witness` seam, pair/place clauses, contract `mustNot` and display-only separation stay. Pack `drama-core@2.0.5` (979 entries, hash `00a28a01da70a48d532caeec5c2532a26673a03c1352acef3012e214a7a522fd`); `drama-seed` upgraded=4 skippedOperatorEdited=2 unchanged=973. [code/tests] `DisplayAudience`/`display_safe_audience` + `DisplayAudienceTests` remain in code but no storylet calls the function; the legacy `DisplayStoryletConverter.cs:611` still emits the gate if the migration is re-run (content pack is the source). `DisplayContentTests` updated + new `ExplicitDisplays_AreAllowedInFrontOfTheParty_AndCarryNoAudienceGate`; display run 38 passed / 2 failed (the 2 are the pre-existing 20-vs-19 `display.multi-viewer` count reds); `DisplayAudienceTests`, `DisplaySightlineTests`, `DisplayExposureSeparationTests`, `ExhibitionismCompleteTests`, `PreEncounterPacingContentTests`, `EntryActReachabilityTests` green. In session `5e1e9345` step 21 the living-room held `guest-1`, `guest-3`, `host` visibly plus the concealed husband; with this ruling + D-563 the flash is eligible there. Backlog D-383/D-563 updated; DECISIONS appended; notes `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`. Rebuild/restart + one operator session is the acceptance.
## Section 2/4 addendum (2026-12-25) - watcher review: concealed watcher still affects the pair's pre-encounter/encounter through the trail/follow/watcher-lane/return; D-564 OPEN REVIEW

Operator: "watcher should not have anything to do with how encounters start, or play out, concealed watcher the other man and wife do not know there is a watcher, the husband can hide before the encounters starts or follow them, should not have any affect on pre encounter or during encounter, just review this and review what is actually implemented now." Review only (no code): **D-564**.
- **Clean [journal/code]:** pair beliefs hold no watcher (`DramaBeliefs`: wife/other `seen` each other step 8, `suspected` each other 34/44, `seen` husband only pre-encounter 1/2); concealed watcher not a visible outsider (acts eligible through enc:6:1/21:2/32:3; D-527); display audience gate removed (D-383); D-563 keeps pair lead-up/acts watch-lane exempt; D-560 scene-scopes the stale act preference; D-553 (Covert/Private near-discovery no close); `watch-response` pretend (9/10/11) reserves nothing; camera plant off.
- **Still affected [journal+code]:** (1) `ApplyWatcherTrailReservation` (D-316/D-397) runs before the open-act ownership and excludes every other candidate -> trail took step 8 **inside `enc:6:1`** (6 act, 7 slip-away, 8 trail, 9 act, 10 act, 11 finish) and 19/31 before the second/third encounters; (2) `ApplyWatcherFollowReservation` (D-315) can take the beat from the finish (not observed in this session); (3) `IsWatcherLane` (D-241) can be drawn during the open encounter; (4) mandatory watcher return (D-378): `conceal.watcher.return` 13/25/36, pair `finishresolve.return` 14/26/37, wife's return waits for `watcher-returned` (D-546); (5) `<public>` prose shows Ken (6/8/10/21) and Public `near-discovery {a: wife, b: other, how: saw}` at 6/44 while pair beliefs stay clean (D-561 opening-step gap; 21/24 `heard` no close).
- **Decisions:** restrict trail to outside the open encounter; exclude watcher-lane beats inside; finish over follow; rule D-546 (no mandatory return gate); near-discovery/prose typing + D-561. Notes: `artifacts/analysis/5e1e9345-beat-by-beat-notes.md`; backlog D-564.
## 2026-12-25 - D-565 camera beats implemented at source; operator-session acceptance owed

- **Scope.** Camera = device (`camera-planted {holder, loc}`) -> engine capture (`CameraRecordingPass` writes `recorded` only after an actual intimacy at the device's place) -> separate view (`frame.camera.found*` requires `camera_here(husband)` and footage). Plant does not require/force an encounter and writes no recording; camera is not the watch thread. See `CAMERA-BEATS-DESIGN.md`.
- **Code/content.** `camera_plant` effect; `camera_here` predicate; `CameraRecordingPass` + `StateCommitter` hook; `camera-planted` FactType; `recorded` optional `loc`/`source`; six camera storylets (three plant variants re-enabled, three view variants); `content:camera` lane in `SceneThread`/`StoryletSelector`.
- **Pack/DB.** `drama-core@2.0.6` (980 entries, hash `7b852f1ccbf74520bdcebe218d4bb670be95aada50d77c8dcfd21ae76816cd80`); `drama-seed`: inserted=1 upgraded=7 skippedOperatorEdited=2 unchanged=970; `drama-seed --check` validates 980.
- **Tests.** Build 0 errors. Camera/CEL: **58 passed** (`CameraRecordingPassTests` 5, `CelEffectsTests` camera 2, `CelEvaluatorTests` camera_here 1, plus existing). S4/Phase 3/StateCommitter/SceneThread combined: **126 passed / 5 failed** — the five are the pre-existing `SceneThreadTests` D-513 fixture reds (ladder band/open-scene frame), not camera failures. Pack validation 19/19 after updating `ObservabilityCatalogueTests` (new Texture fact type + nine-entry pre-existing drift). `PackSeedingTests`/`PackCelSyntaxTests`/`SceneFrameStateTests`/`Session04cd8e4cTests`/`WatcherTrailTests`: 52 passed / 12 skipped.
- **Acceptance.** Rebuild/restart + one new operator session; plant before the encounter, no footage at plant, capture only at the camera's room, view only at the holder's camera with footage, no watch thread, pair page never names the camera. Deferred: generated media, discovery/leverage/confrontation, removal/custody, repeat viewing, named-pair target.
- **Final targeted verification (2026-12-25, after the D-565 ID correction).** Build 0 errors. Filtered union (camera/CEL, S4, Phase 3, StateCommitter, PackValidity, PackCatalogValidation, ObservabilityCatalogue, ConsequenceWiring, DramaStepOrchestrator, StoryletSelector): **258 passed / 0 failed**. `SceneThreadTests`: **59 passed / 5 failed** (the five pre-existing D-513 fixture gaps; the new `ALiveWatchThread_DoesNotExcludeTheCameraLane` passed). `PackSeedingTests`/`PackCelSyntaxTests`/`SceneFrameStateTests`/`Session04cd8e4cTests`/`WatcherTrailTests`: **52 passed / 12 skipped**. `PackMappingAuditTests`: **9 passed / 2 pre-existing reds** (`conceal.watcher.return` relocation `believed-place`; `wife.realizes` unknown `thread-start`) - unrelated to the camera. `drama-seed --check` validates 980 entries.
## Section 2/4 addendum (2026-12-25) - session f476c460: display confirmed; second encounter deferred by a prose appointment; trail step 23 stale-history; time-jump reconciler bug D-566 FIXED

- **D-566 FIXED [code/tests]:** `TimeJump.Fold` (D-302) and `Rebuff.Fold` (D-299) write Engine-provenance Texture facts (`time-jump`, `advance-refused`); the Web orchestrator passed `catalog.LoadBearingFactTypes` to `FactReconciler.Reconcile`, so `RequireFactType` threw `DRAMA-CFG-001 ... not in the pinned catalog` on the next beat's skip/time-jump (`f476c460` step 27). Fix: pass `catalog.FactTypes` (full pinned list); `RequireFactType` allows Engine-provenance facts outside LoadBearing (prose Texture facts still CFG-002; unknown CFG-001). New `FactReconcilerTests.EngineTextureFact_IsResolvedAndAccepted_NotRejectedAsAnExtractedFact`; targeted set 93/93; build 0 errors. Rebuild/restart + retry the next beat = acceptance. No content/pack change (pack 2.0.6 is the concurrent camera work).
- **D-567 REVIEW [journal: f476c460]:** Display confirmed: step 22 `om.opportunity`; step 24 `display.upskirt.daring` 1.45905 > `om.assumes` 1.275 > `husband.keeps-it-secret` 0.8 (watch thread did not exclude it; D-555/D-563/D-560 working). Step 23 `conceal.watcher.trail` fired on the step-8 `slipped-away` history (D-487 cue; pair did not move; `watcher:trail-reserved` on all pair lead-up beats; husband only moved+concealed; title "Trail them out of the room" mismatches). After the display: Prose `asked`/`decided {answer: deferred, until: "when there's a door between me and this room"}`/`planned` at 24 -> Engine `secret-meeting atMinute 350` (clock 280-290; deferral 60) -> `EncounterPhase.Deferred` (D-298): at 25/26 every pair lead-up/act beat fails `phase:not-the-encounter`, only the husband's beats (`husband.keeps-it-secret` 25, `husband.watchful` 26) eligible; wife -> hallway/hot-tub; clock 301 at head 26; the next beat is the skip to 350 (which hit D-566). The pre-encounter IS implemented; the follow-up encounter is deferred by the prose appointment. Open: trail fresh-slip vs history catch-up (D-564); whether a condition-only `until` may book the default 60-min secret meeting; the watcher's beats filling the gap. Notes: `artifacts/analysis/f476c460-beat-by-beat-notes.md`; backlog D-564/D-566/D-567.
## Section 2/4 addendum (2026-12-25) - trail "Trail them out of the room" re-authored to "Follow them and hide" (D-564/D-567); D-566 skip/time-jump fixed, not yet exercised in app

- **Trail fix [content/pack/tests]:** `conceal.watcher.trail` title -> "Follow them and hide"; Description says the pair are together away from him and need not have moved this beat (D-487 history cue); mustInclude "follows them to where they are"; id/preconditions/effects/cue/reservation unchanged. Pack `drama-core@2.0.7` (980 entries, hash `9ad8a84e...`), seed upgraded=1 unchanged=977 skipped=2; watcher/content tests 152 passed / 1 skipped. Still open (D-564): trail reservation pre-empting the pair's lead-up (D-397), fresh-slip-only vs history catch-up, watcher-lane beats; deferral (D-567) unresolved.
- **D-566 status:** fixed at source + tests (93/93); `f476c460` still head 26, no step-27 attempt in the DB -> rebuild/restart + retry the next beat; the skip/time-jump to the 350 appointment should commit.
## Section 2/4 addendum (2026-12-25) - session 14f907b0 new-build inspection: D-566 skip/time-jump VALIDATED; camera view beat unreachable (D-569); flow differs (genesis crossed + deferred appointments)

- **D-566 VALIDATED [journal: 14f907b0]:** step 6 `wife.seek-attention` declared skip (21 min; clock 67->102; band 35-35) -> `time-jump {reason: skip, minutes: 35}` committed; steps 1-22 all committed, no CFG error. f476c460 step 27 still not retried.
- **Trail re-author validated:** step 12 fresh-slip trail (11 slipped-away -> hot-tub), title "Follow them and hide", watch thread 12-15, pair's acts 13/14 under the watch (D-563). D-564 pre-emption open.
- **Flow difference:** genesis step 0 `lovers-before`/`crossed`/`wife-desire-other`/`sexual-contact` (f476c460 had none) -> D-554 gate bypassed by crossed; lead-up invites 3, seek-attention 6, proposition 7, assumes 9 -> act 10. Fade: invites 1.41054 (x1.5), proposition 0.2975 (x0.35), assumes 1.275 (x1.5). Deferred appointments 102 (step 3) and 120 (step 7) held the pair; watcher/discovery/camera beats filled the windows.
- **Camera bug (D-569, D-565 follow-up):** plant at 8 + recorded at 10 work; `frame.camera.found*` unreachable - blocked by the step-5 discovery `evidence-found {a: husband, b: wife}` (guard fails 8-20), by `camera_here(husband)` 13-17 (husband at the hot-tub), and by wife/other role presence (12, 18-20) although it should be him alone with the recording. Fix direction: camera-scoped guard + husband-only roles. No code/content change by this review.
## 2026-12-25 - D-569 camera view recovery fixed at source (pack 2.0.8); D-570 plant-place open

- **Defect [journal: 14f907b0].** Plant 8 + capture 10 worked, view never eligible: step-5 generic `evidence-found {a=husband,b=wife}` failed the view's old guard at 8-20 (only failed clause at 11); 12/18-20 also failed `presence:other`/`presence:wife`; 13-17 failed `camera_here` at the hot-tub. The view must be camera-footage-scoped and solo (the pair may be elsewhere).
- **Fix [code/content].** `camera-viewed {holder}` FactType; view precondition `not exists(camera-viewed {holder: husband})` replacing generic evidence-found; view writes camera-viewed + evidence-found; camera beats' wife/other roles are reference roles (only husband present required); post-encounter other-man-away exemption for camera beats. Plant location unchanged.
- **Pack/DB.** `drama-core@2.0.8` (981 entries, hash `91e50547ef85f69412b011b31e98d41e78fe1ca9d7dae4c82bbbcbc76973401e`); `drama-seed` inserted=1 (camera-viewed) upgraded=3 skippedOperatorEdited=2 unchanged=975; `drama-seed --check` 981.
- **Tests.** Camera/view/Post/CEL/pack union **132 passed / 0 failed** (`CameraViewSelectionTests` 2, `PostEncounterTests` camera-view-away case, S4 camera/view marker, Observability count 185/118/67); seeding/state/watcher/selector/orchestrator **163 passed / 12 skipped**; `SceneThreadTests` 59/64 with the same five pre-existing D-513 reds. Build 0 errors.
- **Acceptance.** Rebuild/restart + one fresh session: view selectable at the camera with footage even if the pair are absent and even if an unrelated evidence-found exists; `camera-viewed` spends it; no watch thread. Operator-session acceptance owed.
- **Open.** D-570: the plant uses the holder's current location, not the Public `secret-meeting.place` (garden at 120); operator ruling needed on the target/movement model.
## Section 2/4 addendum (2026-12-25) - D-571 OPEN: her-ex / lovers-before start still reads as first encounter + first well-endowed man

- **D-571 [journal: 14f907b0; code]:** genesis `origin.her-ex` + `lovers-before`/`crossed`/`sexual-contact penetrative` at 0. First encounter enc:10:1: step-10 prompt has repeat-with-this-man ("She has been with this man before...") AND first-cheating ("This is the first time she has cheated on her husband with another man...") -> wife private 10/13/14/15 "This is the first time in my life I've taken another man inside me"/"I've never done this before..." alongside recognition; prose "You're bigger than Ken... He's never been this thick, never this deep... He's nothing like this... something I didn't know was there" (steps 10/13/14/15/27/28/29). Root cause: `WifeHasCheatedBefore` ignores genesis `crossed`/`sexual-contact`/`lovers-before` (only earlier-encounter `intimacy-step`s) -> firstTimeCheating true; `WifeHasBeenWithThisManBefore` reads lovers-before -> repeat (correct); "well endowed" from first-time framing + SpeechBands size comparison + BODIES tight/endowment, no history guard at penetrative acts (D-475 clothed only). Fix direction in D-571; OPEN, backlog only.
## 2026-12-25 - D-570 camera plant targets the anticipated place (pack 2.0.9)

- **Ruling.** If he has evidence of where the pair plan to meet, plant there; otherwise guess; the target must be a place an encounter CAN happen; the room he is in is a valid guess/flow; it may not happen there (same anticipation as hiding before an encounter).
- **Implementation.** `CameraPlacement.AnticipatedPlace`: newest Public `secret-meeting`/`decided`/`planned` plan he saw (`seen` fact at the same step; past `atMinute` skipped) or his own `evidence-found` note naming exactly one declared location; no usable evidence -> current room. Target must be declared, reachable and surfaced; privacy not a gate. `relocation: anticipated-place` in `StoryletRelocations`/`ScenePlacement` moves only the husband when he must go there; the three plant beats declare it. `camera_plant` writes at `EffectContext.SceneLocationId` (the beat's target), not the pre-step holder location, and the capture/view read that place.
- **Pack/DB.** `drama-core@2.0.9` (981 entries, hash `7ad7c68b9a9c1a06e6eb9cae903721d6204837df4b3f9c2eb07f2e1dfa6496e4`); `drama-seed --check` 981; seed unchanged.
- **Tests.** Clean camera/pack union **256 passed / 12 skipped** (includes `CameraPlacementTests` 8, `CameraViewSelectionTests` plant target/arrival, S4/Post/CEL/pack/observability). `SceneThreadTests` 59/64 with the same five pre-existing D-513 reds. `PackMappingAuditTests` relocation audit now passes for anticipated/believed policies; remaining red is the pre-existing `wife.realizes` unknown `thread-start`. Broader union 347/4 with two pre-existing `PrivateRouteTests` and two concurrently edited `ResolveRetryFrame` tests, all outside the camera path. Build 0 errors.
- **Acceptance.** Rebuild/restart + one fresh session: the step-8 camera on the `14f907b0` shape targets garden and moves the husband there; if the act is elsewhere, no footage and no view. Retrieval of a camera that caught nothing is not built.

## 2026-12-25 - Phase 8 closure list: character presets per acceptance row (planning; no code/content/pack change)

- **Request [operator].** "Add to this what character presets should be used to test all these paths." The Phase 8 18-row closure list now has its per-row cast/preset configuration.
- **Written.** New companion `specs/Planning/B-170-rp-engine-holistic-analysis/PHASE8-ACCEPTANCE-PRESET-MATRIX.md`: the preset palette with authored ranges, six named test casts (C1-C6), the 18-row table with the presets each row must run under, the row-18 A/B flip pairs, and the mechanics (SexualSelf > Personality precedence; the concealed-watch >=45 gate; The Party `maxOtherMen: 2`) `[code]`.
- **Evidence [journal].** Sessions `1be74b5d` and `21984a4b` pinned the same presets — wife `wife.uninhibited` + `sexself.high-libido`, husband `husband.observer` + `sexself.voyeur`, Dean `om.experienced` + `sexself.high-libido` (`1be74b5d` also pins Becky `vocal 5 / explicit 3 / adoration Compare`) — so rows 1/10/15 use that **C1** cast for continuity. `[journal: presetOverrides]`
- **Decision.** DQ-14=A, DQ-15=B, DQ-16=1+X+R1, DQ-17=A, DQ-18=A (D-527, 2026-12-23) cited as decided; the master-plan table still prints them OPEN (not edited in this pass).
- **No change.** No row re-scored; no code, content, pack, DB or app change. Open: the 3-man rows need a third other man (DQ-14=A) and `maxOtherMen >= 3` (The Party is 2).

## 2026-12-26 - session 6a017606 (C3 two-man): Sam never past gaze — character state + two evidence defects (analysis only)

- **Question [operator].** "C3 two men Sam never gets passed Gaze is it bug or is she 'just not into him'". Session `6a017606-7ddb-4f97-8fde-9ec2dfe1d833`, head 26, pack 2.0.12.
- **Verdict [journal; code].** Mostly "she's just not into him": the wife's `wife-desire-other` targets Dean, her display (step 4) targets Dean, her only `desire-spoken` facts are (wife, Dean), and wife→Dean attraction 100 vs wife→Sam 85–88. Sam's only eligible act storylets are the flirt family (`act.gaze*`/`act.hand-brush*`, chosen at 6 and 20); `act.touch.clothed.other`/`act.grind.through-cloth.other` fail the desire chain (`((courted {a: other, b: wife} or wife-desire-other {a: wife, b: other}) and desire-spoken {a: wife, b: other}) or crossed {a: wife, b: other}`); his arousal clears the touch (32.6) and grind (38.71) thresholds, so the blocker is not arousal.
- **Defects [journal; code].** (1) Step-6 `courted {a: wife, b: Sam}` is reversed vs the FactType contract (`a` = other man, `b` = wife); step 5 wrote no `courted`. Root cause: `ExtractionPromptTemplate.cs:112-123` sends only `extractionHint` + args, not the FactType `Description`, and the `courted` hint omits the a/b orientation. Correcting it alone still needs `desire-spoken {a: wife, b: other}` for Sam. (2) `EligibilityJson` drops the losing man's per-partner evaluation for single-`other`-role storylets (`StoryletSelector.EvaluateForEntry` ~6098-6225, 6228), so the inspect view cannot show Sam's failing clauses. Known gap: single-slot binding is cast-order primacy (`RankPoolBindings`), and `rival.opportunity`/`compete.compare` need the second man `not together` with the pair. Side: step-7 `moved {a: Dean, loc: kitchen}` misattributes Sam's kitchen exit.
- **No change.** Analysis only; no code/content/pack/DB/app change, no row re-scored. Notes: `artifacts/analysis/6a017606-beat-by-beat-notes.md`; tracker observation and HOLISTIC addendum updated.

## 2026-12-26 - D-584/D-585: the inspect report keeps the losing suitor; the `courted` hint states its a/b orientation

- **D-584 [code; test].** `StoryletSelector.EvaluateForEntry`: the multi-partner / multi-initiator branches now add the ineligible men's per-man evaluations to the report (eligible rows unchanged; the 0-eligible case keeps the same unconstrained `Evaluate` call for draw consumption and reports per-man rows). Local-tiebreak copies mean no global tiebreak/draw change; single-other-man sessions take none of these branches. New `StoryletSelectorTests.Report_ForWifeInitiatedBeat_KeepsTheIneligibleSuitor`, `Report_ForOtherInitiatedBeat_KeepsTheIneligibleSuitor`, `Report_ForSingleOtherMan_KeepsOneBinding`.
- **D-585 [content; pack].** `content/drama/FactType/courted.md` extractionHint now states "a is the other man (the suitor), b is the wife" (the extraction prompt sends only the hint + args, not the FactType Description: `ExtractionPromptTemplate.cs:112-123`). Pack `drama-core@2.0.14` (981 entries, hash `bd560eb89db6b7c2abcbe0eee389a0c62c905c32f3fc28bdc33980cf3ae04401`); `drama-seed` upgraded=1, `--check` 981; applied over the concurrent 2.0.13 (D-583). New `CourtedExtractionTests` (2).
- **Verification.** Build 0 errors; `StoryletSelectorTests` + `CourtedExtractionTests` **61/61**; `PackValidityTests`/`PackCatalogValidationTests` passed (33 passed incl. the guard's other tests; see below). Adjacent binding/planner/replay/multi-man union **56 passed** with one pre-existing red `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` (instrument coverage: "no shared mid-scene beat was reached in 24 ordinary beats"). `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` remains red with **5 pre-existing committed Web hits** (DramaRoomGraphEditing.cs, DramaStepOrchestrator.Retry.cs, DramaStepOrchestrator.cs) unrelated to this pass. No app publish/restart; a new session on the rebuilt app is the acceptance. D-584 is multi-other-men-only; D-585 is a global contract-restating hint, operator-confirmed.

## 2026-12-26 - session 0a09e56f: both-men beats eligible but never proposed (analysis only)

- **Observation [journal].** No committed beat binds both other men (head 12, pack 2.0.14); every `positions` has at most one other man. The both-men beats are eligible: step 8/9 `compete.courted-again` (3694.9/3696.7), `rival.opportunity` (3227), `collect.sees-one-then-the-other` (1264.8); step 10 `rival.status` (3820/1520.1), `display.multi-viewer` (1.0); step 11 `collect` (1264.8); `failedClauses=[]`.
- **Cause [code; journal].** AgentPolicy per-agent pick: every non-act `agenda:pursue` candidate ties at 0.85; the selector's `Interest`/`Salience` is not used for non-acts (`interestFactor` only for acts, `AgentPolicy.cs:286-343`); the D-458 tie-break picked single-man proposals at steps 9-11 (all 0.85), so the both-men rows never become proposals. `collect.*` is `agenda:pursue` and aligns 0.20 under the wife's `OwnPleasure` (`403-407`).
- **No change.** Analysis only; fix options A/B/C await the operator. Notes: `artifacts/analysis/0a09e56f-beat-by-beat-notes.md`; tracker observation and HOLISTIC addendum updated.
- **Head 18 update [journal; code].** Step 16 `rival.status` played (bindings other=Dean, other2=Sam) — a both-men beat, but men-only by contract (no woman in the exchange; `mustNot` "her in this exchange"). The only wife + both-men pre-encounter beat is `display.multi-viewer` (eligible 13-18; never proposed: intention `true`/1, salience 1.0, tied at display alignment 0.93556 with single-viewer displays and losing the seeded tie-break). `collect.*`/`compete.compare`/`compete.courted-again` contracts forbid both men in the room with her. No `scene-open`/`encounter-frame`/`intimacy-step` facts through head 18, so `group.*`/join (`fact:scene-open`) are unreachable; the turn-based warm-up is authored shape, not an eligibility failure.
- **Acceptance stall, head 18 (2026-12-26) [code; journal].** Not D-584/D-585 (D-584 report-only; D-585's courted hint is live and its courted facts are correctly oriented). Dean's contact acts are eligible at 16/18 (accepted advance: display 3 taken, overture 4, display 13 taken, overture 15), but no contact act is proposed: `SceneSelectionContext.ForCore` picks one `other` (falls back to first ordinal id = Sam `20655e1e` whenever both men are in her room), so `MayPreferAct` is Sam's (false) and Dean's ladder acts are 0.15 vs his 0.85 flirts (`StoryletSelector.cs:286-300,496-497`; `AgentPolicy.cs:397-402`); the wife's OwnPleasure act 0.90 < display 0.93556 (exhibitionism 78.52; D-260 only drops the same family); Sam's contact acts fail the D-554 gate (no `desire-spoken` for Sam; genesis `wife-desire-other` keys `{agent, target}` vs FactType/gates `{a, b}`). Proposed: per-man `MayPreferAct` (primary, multi-man) + genesis arg keys + wife display-vs-act ruling. No change applied.
- **Both men on separate occasions (operator review, 2026-12-26) [code; journal].** Separate-encounter identity/frames already exist (row 4 PASS; `1be74b5d` `enc:5:1`/`enc:21:2`). Required for the pre-encounter path: per-man act preference/accepted-advance context (scene pair agentId Sam vs `other` binding cast-order Dean; include band-1-act-as-advance when the D-554 gate is satisfied); overture/word beats reachable per man (`om.leading-question` writes `desire-spoken {a: wife, b: other}` but is never proposed; the wife's `wife.leading-question`/`wife.pursue.patient`/`wife.flirt` are 0.70, bind the cast-first man and lose to display 0.93556); genesis `wife-desire-other` arg keys `{agent, target}` -> `{a, b}` and the genesis target is Dean only; optional pool-aware single-slot binding (M2/DQ-B). Review in `artifacts/analysis/0a09e56f-beat-by-beat-notes.md`. No change applied.- **D-586 per-man act preference (2026-12-26) [code; tests].** New tests `AgentPolicyTests.ThePerManActPreference_PricesTheBoundManNotTheScenePair`, `ThePerManActPreference_DoesNotLeakFromAnotherMan`, `DisplayResponseSelectionTests.PerManActPreference_KeepsTheAcceptedAdvanceMan_WhenTheScenePairIsTheOtherMan`, `AgentDirectorMultiManTests.PerManActPreference_ReachesTheDirectorPolicy`; targeted `AgentPolicyTests` + `DisplayResponseSelectionTests` + `AgentDirectorMultiManTests` + `DramaStepPlannerTests` + `StoryletSelectorTests` + `AdvancePlanTests` **129/129**; adjacent `HeadlessSimulatorTests` + `AdvanceResponseTests` + `AcceptedAdvanceGateTests` passed; only the 5 pre-existing committed Web no-fallback hits. Build 0 errors under `artifacts/tmp/issue1-bin` (the running SessionHarness locked the default output). App not rebuilt/restarted. Remaining: Sam's D-554 word-beat gate, scene-pair/`other` binding ordering, wife display-vs-act preference.- **D-586 acceptance check (2026-12-26) [journal; code].** Session `0a09e56f` head 18: Dean `disposition.riskTolerance` 26.14 (preset `om.dominant` 0-30). Ladder-act Feasibility 0.6307; per-man accepted-advance act 1.10 * 0.6307 = 0.694 < 0.85 flirts (at 30: 0.715 < 0.85). The per-man map is correct; the encounter still does not open for this low-risk man - separate issue (risk-feasibility vs accepted-advance act preference; data/code). Acceptance owed after that ruling.

## 2026-12-26 - D-589: the camera plant is the husband's action and requires at least suspicion (session `ec027a37` step 5)

- **Operator (verbatim).** "the storylet is supposed to be played by the husband to record his wife cheating on him, he must at least suspect that she is in order to do this, if he has evidence of where they plan to go he will place he camear there, this should not be a other man storylet,"
- **Evidence [journal: ec027a37].** Step 5 `frame.camera.plant` (initiator husband; the only rendering position is Ken) put the phone in Dean's hand on the page — Dean draws it, props it between the bowl and a bottle, aims it at the room and says "Playlist's mine now" — while the engine effect wrote `camera-planted {holder: husband, loc: living-room}` (f5:2). The step-5 scene prompt said `Ken's stance right now: unaware.`; the state had no `suspected`/`evidence-found`/`discovered`/`husband-stance` fact, only the display witness's step-3 `hides-knows`. The plant precondition then required only `present(husband)`, `voyeurism >= 45` and no planted camera.
- **Fix [content; code; tests; pack].** The three `frame.camera.plant*` preconditions require a `husband-stance` whose recorded stances are not all `unaware`, or a `suspected`/`evidence-found`/`discovered` fact on `{a: husband, b: wife}`; a display witness's `hides-knows` alone is not enough. `ContractBuilder.CameraSubjectClause`/`CameraImpersonationProhibition` name the bound husband as the camera's owner/actor on his position and forbid the other man from taking the planting (or the `frame.camera.found*` viewing) in his place. D-570 placement is unchanged. Content descriptions/Source lines updated. Pack `drama-core@2.0.22` (982 entries, hash `052efd4d3ea5a5b99b78c4f087c0e96386e22e25917c86c64e6c06646ceb173b`).
- **Verification.** Targeted `CameraViewSelectionTests` + `ContractBuilderTests` + `S4WatcherArcTests` + `PackValidityTests` **120/120** (includes the new display-only/unaware-stance cases, the plant+view contract clause test and the three-variant suspicion-gate test). Related camera/content run **115 passed / 5 failed**; the five are the pre-existing `SceneThreadTests` D-513 fixture reds (`ALiveWatchThread_DoesNotExcludeTheLadder`, `Selector_ThreadBias_RewardsTheOwnKind_CapsTheWorld_AndExcludesTheNeighbour`, `EveryThirdBeat_KeepsTheWholeLegalMenu_AtAndBelowTheBandCeiling`, `EveryThirdBeat_KeepsTheWholeLegalActMenu`, `Finish_CanWinOnceTheLadderIsAtTheBandCeiling`), `SceneThreadTests` 59/64 exactly as before. Build: test project 0 errors via `--no-dependencies` against the rebuilt Domain/Web (the running SessionHarness locked its own output). No app publish/restart, no dev-DB seed, no harness session. Acceptance: rebuild/restart + a new session where an unaware husband is not offered the camera plant, the page shows the husband planting/checking the device, and a known plan/evidence place remains the plant target.

## D-590f - closed-pair route reservation + open-encounter action predicate (2026-12-27)

- [test] `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` (30-beat horizon) and `SelectionAlternationTests.HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter`: 2/2 passed. Required D-590 union (`StoryletSelectorTests.ClosedPair*`, `OpenEncounter_AnotherSuitorsRouteIsNotEligible`, `EscalationIsNeverExcludedTests`, `ExposureStateTests`, `D142ActSituationTests`, `EncounterRouteTests`, `S4FailedActConsistencyTests`): 81/81 passed. `PackValidityTests`: 14/14 passed, manifest hash `0ae4d45006a1527b9d3751c2a2a939eface911b2335a042d0149f4ec98290242`, 982 entries.
- [test] `SelectionAlternationTests` other three reds (`NoLiveIntention_ChangesNothing`, `Alternation_KeepsTheFourthBeat_WhenItIsTheOnlyKindThereIs`, `StatedIntention_KeepsTheOnlyBeatThereIs`) are pre-existing at HEAD `44cbbfc3`, confirmed in detached worktree `artifacts/tmp/d590-baseline-alt`: all three fail `DRAMA-CFG-002: EngineSettings.advanceResponse is required` before selection. New test passes in the changed tree.
- [journal] Passing `DoseResponse_MidScene` trace (`mid28`): conflicted baseline opens `enc:5:1` and closes 11; routes to `enc:13:2`, closes 22; opens `enc:24:3`, closes 25; opens `enc:26:4`; shared mid-scene beats 28-30 exist and both dose-response assertions pass. Before the reservation the baseline only closed at 11 and had no later route.
- [code] `StoryletSelector.ApplyClosedPairRouteReservation` + `IsScenePairRoute` + `route:not-the-open-pair` + `DramaStepPlanner.IsReservedBeat`; `IsOpenEncounterActionCandidate` shared by `EnforceOpenEncounterHasAction`, `ApplyHusbandRotation`, `ApplyRecentRepeatExclusion`.
- [journal] One opt-in fresh-genesis acceptance session, seed `1226205786142561938`: `96fee7d5-ed8b-4c1d-b785-2dee12f73c03`, max 30 steps. RESULT: `cover.pair.take` opens `enc:14:1` at step 14; step 15 closes it (`interruption`); `brief.slip-away` opens `enc:16:2` at step 16 (`hot-tub`), and step 21 closes it (`satiety`). The run failed at step 29 on a separate `DRAMA-VER-001` placement/prose miss (`om.follow-her`: Dean enters from outside while the plan places him at the hot-tub), so it did not complete 30 steps. No route was committed after the step-21 close, so the post-close RE-route path remains unit/instrument-proven, not night-proven. No app publish/restart, no second run.


## D-605 - near-verbatim replay warning and same-family act exclusion (2026-12-29)

- [journal] Session `9aed5daa-1168-4463-9620-fdeb0bde2cc2`: steps 25-27 are `act.manual.him`, `act.manual.mutual.other`, `act.manual.mutual` (manual family, the last two code `3c`). Step `27:2` failed `DRAMA-VER-001` after two attempts with the `[Continuity] mustIncludeMissing` replay of step 26's closing action; step 27's plan contract required "her response: she matches his pace and loses hers when he changes; pacing: matched at first, then racing each other." The prompt's CONTINUE FROM HERE/STYLE/Format already forbade repeating or paraphrasing the previous page.
- [code] `ProseFirstAdvisory.IsAlreadyPlayed`: exact normalized containment OR a near-verbatim reuse (8+ word quote, 75% token coverage from the previous page, contiguous verbatim run of 8+ words). Place/frame, unique quote, previous page, flags and Strict unchanged. `StoryletSelector.ApplyActFamilyProgression` excludes the previous act family while another family's ladder act is eligible (`act-family:repeat`), using `AgentPolicy.ActFamilyKey`; never empties the pool.
- [test] `ProseFirstVerificationTests` (4 new/changed cases: near-verbatim replay commits with zero repairs; a seven-word shared opening with new prose stays blocking) + `EscalationIsNeverExcludedTests` (same family excluded while another family is eligible; repeat still plays when it is the only family): **45/45** passed; build 0 errors. Broader selection union: **218 passed, 9 failures** in advance-response/route-reservation paths; their messages do not mention `act-family:repeat` and they occur before the new pass. The three `SelectionAlternationTests` failures are documented pre-existing at HEAD `44cbbfc3` in the D-590f entry above.
- [status] Source + tests only; no content/pack/DB change, no publish/restart, no paid call. Acceptance: rebuild/republish, retry step 27 or start a new session.
- [test] Regression run: RepairLoopTests + DramaVerifierClientTests + DramaScenePromptBuilderTests **97/97** passed after the D-605 change.


## D-606 - same-act continuation contract and withdrawal of D-605's selection gate (2026-12-29)

- [journal] Step `9aed5daa...:step:27:3` selected `act.touch.clothed.performative` (code `1f`) after D-605's same-family guard excluded the manual family; the operator ruled the correct storylet is `act.manual.mutual` and the replay fix must not change the selection or the beat. Attempt 2's previous-page closing replay was already `advisory(prose-first)`; the older touch-act replay stayed blocking. The earlier `27:2` replay came from step 27's contract re-requiring step 26's own pace-change mechanics.
- [code] Withdrew `StoryletSelector.ApplyActFamilyProgression`, `ActFamilyRepeatFailure` and the two D-605 selection tests; selection restored to the D-597 soft-preference path. `ContractBuilder` now detects a same-code open-act continuation and passes `continuation: true` to `PhysicalClause` (omits `her response`/`pacing`, keeps hands/bodies/sound), adding `SameActContinuationClause`.
- [test] `ContractBuilderTests.Build_ASameActContinuation_DropsTheAlreadyPlayedResponseAndPacing_ButKeepsTheContact`; contract/prompt/staging union (`ContractBuilderTests`, `ProseFirstVerificationTests`, `EscalationIsNeverExcludedTests`, `ActStagingTests`, `SceneFrameContentTests`, `DramaScenePromptBuilderTests`, `D142ActSituationTests`, `FinishStagingInheritanceTests`) **261/261**; build 0 errors. `ProseFirstVerificationTests` + `EscalationIsNeverExcludedTests` alone **43/43** after the D-605 gate tests were removed; D-605's near-verbatim warning stays.
- [status] Source + tests only; no content/pack/DB change, no publish/restart, no paid call. Acceptance: rebuild/republish, retry step 27 - storylet must be `act.manual.mutual` and commit.


## D-607 - finish style precedence against the rung act list (2026-12-29)

- [journal] `9aed5daa...:step:30:1` (`finish.him`, open act `3c`, finish-choice `On Hand`) failed after two attempts with `[ActDefining] mustNotPresent 'a new act starting in this beat'`; the scene prompt's STYLE was `Rung 5 (Hardcore)` and its directives named penetration/oral sex/orgasms, while the contract required the manual handjob release and forbade a new act/penetration. Step 29 (`act.manual.mutual`, `3c`) had passed; the new act (fingers inside) was introduced only in the finish scene.
- [code] `DramaScenePromptBuilder` detects the finish stop condition and appends `FinishPrecedence`: the rung's general act list describes intensity, not a new act; stage only the open act's release and chosen landing. No selection/storylet/content change.
- [test] `DramaScenePromptBuilderTests.FinishBeat_StatesTheFinishPrecedence_AndAnActBeatDoesNot`; `DramaScenePromptBuilderTests` + `ContractBuilderTests` **129/129**; build 0 errors. No publish/restart or paid call. Acceptance: rebuild/republish, retry step 30 or start a new session.

## D-608 - session 9aed5daa Q2/Q4/Q5 follow-through (2026-12-29)

- [journal] Session `9aed5daa` exposed three unresolved follow-through items: a waist-height sideboard beat cupped the breast above the cover; the private-room relocation hand-held the pair through the party; and the follow family required a prior `hidden(husband)` fact even though the follow itself should establish concealment.
- [code] `ContractBuilder` now adds a resolved-cover-region must-not for facade `act.touch.clothed*` so the breast/upper-body location is not staged behind a zone that only hides lower-body/standing-grope parts.
- [content] `world.commit.a-private-room.md` removes the party/time-keyed visible hand-held departure and asks for a generic hidden/unnoticed relocation. `conceal.watcher.follow.md`, `.hunting.md`, and `.ashamed.md` replace prior-hidden gating with `not hidden(husband)`, add `fact('concealed', {agent: husband, cover: 'dark'})`, and contract the follow as the act of concealing himself.
- [test] Exact regressions `WaistCoverClothedTouch_DoesNotAllowBreastOrUpperBodyCupping`, `PrivateRoomCommit_IsScenarioGenericAndPreservesConcealment`, and `TheWatcherFollowBeat_FollowsThePair_AndDoesNotRenderThem`: **3/3**. Pack and behavior union: **18/18**.
- [pack/db] `drama-core@2.0.38`, hash `ba71dae6b358f6c10283fdb79a805439a21cfff42320b18f80598d5d7e9834f7`; manifest 986 entries; seed `inserted=0 upgraded=4 skippedOperatorEdited=3 unchanged=979`.
- [acceptance] Rebuild/republish + a new operator session remains owed. Q6 is live acceptance only; D-597's per-position keys and tests remain the existing source proof.

## D-609 - private-relocation follow ordering and post-return second-follow prohibition (2026-12-29)

- [journal] Session `b032be24-28e9-4a8c-8bab-32c960bf4094` step 9 relocated the pair; step 10 was eligible for both an act and the first follow, but the open-act ownership pass delayed the follow until step 13. Step 17 then ran a second follow after finish/resolve/return and blocked `finishresolve.return`.
- [code] `StoryletSelector` now runs watcher follow/watch-response reservations before `ApplyLadderOwnsTheOpenAct`, so the first private-relocation follow owns the next beat rather than losing to an eligible ladder act.
- [content] The three `conceal.watcher.follow*` storylets require `count(scene-open) > count(scene-close)`, closing the follow family after scene close/return while allowing a later open encounter's follow.
- [test] Targeted pack/lifecycle union (`PackValidityTests`, `WatcherFollowReservationTests`, `ConcealmentContentTests`) **42/42**; build 0 errors.
- [pack/db] `drama-core@2.0.39`, hash `e9d848378e248f6f9c0ea99814ffff4ffda86985a6104abbd0307a8722e3aa0f`; manifest 986 entries; seed `inserted=0 upgraded=3 skippedOperatorEdited=3 unchanged=980`.
- [acceptance] Rebuild/republish + a new operator session. It must show follow directly after relocation and the normal return→`finishresolve.return` order with no step-17-style second follow.

## D-619 - silent watch, fact ownership, lie perception, relationship context (2026-12-31)

- [code/content] `husband.watchful` base/`falls-flat` `mustNot` and `lands` `mustInclude` forbid a question/accusation; `fact('noticed')` + check unchanged. `asked.md` extraction hint "Never extracted." (target influence kept); `lied.md` `influence: []`; all 15 `OriginType` entries carry `writerNote`; `OriginType.WriterNote` + validator bound + editor field.
- [code] `FactReconciler.Reconcile` rejects Prose `asked` and mispaired `courted` (named reasons, added to the request's `Discards` list; no violation, no repair). `RelationshipContext.Build` renders present committed origin pairs once, title + writer note, fails `DRAMA-CFG-001` on a missing note. `DramaScenePromptBuilder` renders `RELATIONSHIPS` after `CHARACTERS` and before the wife-knowledge block; `DramaStepCatalog.OriginWriterNotes` loaded by the builder and passed by `DramaStepOrchestrator`.
- [test] `dotnet build DreamGenClone.Tests` 0 errors (pre-existing warnings). Targeted union (`FactReconcilerTests`, `StateCommitterTests`, `RelationshipContextTests`, `DramaScenePromptBuilderTests`, `D619SilentWatchContentTests`, `PayloadSchemaValidatorTests`, `DramaKindDescriptorsTests`, `PackValidityTests`, `RelationshipContextPromptWiringTests`): **339/339** passed. Second affected union (`ConsequenceWiringTests`, `ArcBasinCompletionTests`, `AffairFlingCompleteTests`, `DramaStepOrchestratorTests`, `DramaEditorChecklistTests`, `ExtractionClaimGateTests`, `ObservabilityCatalogueTests`, `CourtedExtractionTests`, `DiscoveryChainTests`, `HusbandDispositionTests`): **118 passed / 8 pre-existing skipped / 2 pre-existing failed** - `ObservabilityCatalogueTests` expects fact-type count 185 vs 186 and its interpretive list omits `observed-interaction`; both unrelated to D-619.
- [pack/db] `pack-manifest --dir content/drama --version 2.0.44`: 979 entries, hash `8b7180622bb559874d05405b7abfa48671ecbb78e2c44f87335c3c4e8fd25226`. `helpers/dbq.ps1 drama-seed`: inserted=0 upgraded=18 skippedOperatorEdited=3 unchanged=958 pruned=0. `drama-content-pack-state.sql` verified active `drama-core@2.0.44` / same hash.
- [status] Implemented at source/content + pack + dev-DB seed. No app publish/restart, no harness night. **Acceptance owed: a new operator session on the republished build** - silent watch, no prose `asked`, no `lied` target belief, no mispaired `courted`, arc `suspicion` not `confrontation`, `RELATIONSHIPS` origin notes in the shared scene prompt. D-604 general liar visibility remains open.
- [test follow-up] The fail-loud writer-note check broke three `DramaCastAdmissionServiceTests` whose test origin fixture (`GenesisTestData.Origins`, `origin.husband-best-friend`) had no writer note. Test-only origin fixtures were given public writer notes (`GenesisTestData`, `DramaSessionCreationTests`, `DramaCastAdmissionServiceTests`, `CastAdmissionTests`). `DramaSessionCreationTests` + `CastAdmissionTests` + `GenesisCatalogBuilderTests` + `DramaCastAdmissionServiceTests`: **64/64**. D-619 targeted union re-run **339/339**.
- [test] Genesis/origin-adjacent filter (`DramaGenesisServiceTests`, `DramaGenesisRerollTests`, `GenesisDeterminismTests`, `GenesisAttractionJournalTests`, `SessionCastBuilderTests`, `DramaCreateRunnerTests`): **35/35**.
## D-620 - route opener keeps its durable encounter id when the rung is withheld (session `d0565d6c` step 6, 2026-12-31)

- [journal] Session `d0565d6c-11d2-44e3-b780-61623d8b56e5` (new D-619 acceptance session) head 5, steps 0-5 committed, step 6 failed with `DRAMA-CFG-003: V2 lifecycle fact 'f6:32' (type 'scene-open', step 6) requires a durable encounter id.` No step-6 `DramaSteps` row or `DramaFacts` row; the scene-open fact exists only in the failed in-memory commit. Step 5 was `om.flirt`; the step-6 route opener's own must-include was missed (Commitment deviation, rung withheld).
- [code] `DramaStepOrchestrator` removed the pre-commit cleanup that cleared `plan.EncounterId/EncounterFrame/SpeechModes` when `sceneBrief.SceneOpens && !rungEarned && finishEffects.Count == 0` (D-122's prospective-opening-act rule, obsolete under D-589 because route/finish facts open regardless of the act rung). The post-commit check still clears the plan identity when no `scene-open` fact landed. `DramaStepHarness.BuildEngineSettings` now supplies the authored `SpeechSettings` so encounter-opening steps can reach the boundary in tests.
- [test] New `RouteOpenerUnearnedRungTests.RouteOpener_WithUnearnedRung_StillCommitsItsSceneOpenWithAnEncounterId` **1/1**. Impacted orchestrator/harness union **121 passed / 2 pre-existing failures / 2 pre-existing skips**; failures are unrelated concurrent-tree reds: `S3StartRungFrameTests.OpeningBeat_ResolvesTheProspectivePacketCellsStartRung` (`ProspectiveStartRung` returns null by design) and `ObservabilityGateTests.ProseOriginatedInterpretiveFact_Commits_WithDeviationAndNoStateChangeFromIt` (`ContractBuilder` continuation clause absent from the fixture scene). Build 0 errors. No content/pack/DB change.
- [acceptance] App rebuild/restart then retry step 6 of `d0565d6c` or start a new session; the route opener must commit with `scene-open.encounter` and continue.
## D-621u - facilitate.give-the-room.reluctant withdrawal/stay-put contract contradiction (session 3018b7e7 step 15, 2027-01-01)

- [journal] Session `3018b7e7-507b-47fa-9740-5bc29a76545c` is Running at head 14 (pack `drama-core@2.0.51`); step 14 `cover.pair.take` opened `enc:14:1` in the living-room. Step 15 selected `facilitate.give-the-room.reluctant`; the contract build threw `DRAMA-CFG-006: ContractBuilder composed contradictory instructions for 'facilitate.give-the-room.reluctant': a withdrawal beat carries a do-not-move-anyone-out-of-it stay-put clause` and no step-15 row was journaled. The session's pinned catalog has `facilitate.give-the-room.reluctant` v4.
- [code] R3W1 added `WithdrawersOf`/`SceneWithdrawalPlaceClause` and the guard but left the generic `ScenePlaceClause(..., movement: false)` on withdraw-only beats (`MoversOf` excludes `withdraw`), so the composer emitted both clauses. `ContractBuilder` now emits only the withdrawal place clause on a withdrawal beat and resolves the departing name from role or agent id (session 3018b7e7 step 15).
- [content] `facilitate.give-the-room.reluctant.md` must-include re-staged from the key/bed handover to "he deliberately excuses himself and leaves the room or space ... he does not hand over a key or a bed"; pack `drama-core@2.0.52` (983 entries, hash `a59ffbe2816d2407af4109ccb7a9c12ec8085d512d9dbe8de359a94b7f41cb69`) seeded (`inserted=0 upgraded=1 skippedOperatorEdited=3 unchanged=979 pruned=0`).
- [test] New `ContractBuilderTests.ContradictionGuard_RejectsAStayPutClauseOnAWithdrawalBeat`, `ContractBuilderTests.Build_AWithdrawalBeat_CarriesTheDeparturePlaceClause_NotTheStayPutClause`, `HusbandAgencyContentTests.GiveTheRoom_AllThreeRegisters_StageTheHusbandLeavingTheSpace_NotAKeyAndBed` **3/3**. ContractBuilderTests + ScenePlaceClauseTests + PackValidityTests **94 passed / 3 failed** (pre-existing missing `content/drama/Storylet/act.grind.her.other.hungry.md`). Content/placement/committer/place union **78 passed / 1 failed** (pre-existing `HusbandDispositionTests.AnObliviousHusband_CannotReachEitherFamily_AndAFacilitatingOneCan`). D-621 Round 3 core filter **197 passed / 11 failed** (pre-existing working-tree reds reported separately in DECISIONS D-621u).
- [acceptance] Rebuild/restart the app and retry step 15 of `3018b7e7` (or start a new session). The session pins reluctant v4; the corrected v5 content needs the operator re-pin or a new session. No app publish/restart, no harness run.
## D-625 - low-willingness encounter path: per-act willingness gate verified, step-16 open-encounter deadlock, finish/climb and opportunity gaps (session 3018b7e7 step 16, 2027-01-01)

- [journal] Session `3018b7e7-507b-47fa-9740-5bc29a76545c` Running, head 15, `drama-core@2.0.52`. Step 15 committed `facilitate.give-the-room.reluctant` v5 with the withdrawal place clause and no stay-put; facts `facilitated{what: give-the-room, mode: no-watch}`, `opportunity-change{to: long, why: husband-left}`, frame `enc:14:1` (`Public/Covered/Absent/Brief`, actBudget 2, `finishAllowed 1`, `finishPolicy AllActiveMenMustFinish`, `time Brief`); Ken moved to `garden`; no `intimacy-step`, no `advance-answered`. Step-16 debug events stop at `DramaIntentionsComputed`; no `DramaStoryletSelected`, no LLM call, no step-16 row.
- [code] The per-act gate is working: `AdvanceResponse.KindOf` marks every ladder/contact act as an `Act`; `AdvanceMatrix.ActFailures` resolves every non-initiator target at the act's band and returns `opening:response-<verdict>:<target>`. The design says the wife's willingness is her state and per-act consent is for every non-initiator at that act's band (DRAMA-ENGINE-INTENT 115, 204-213; D-443/D-446; ENCOUNTER-ENGINE-REFERENCE 1765/1841-1853).
- [journal] Step-15 eligibility: other-initiated ladder acts fail `opening:response-defer:wife`; wife-initiated `act.kiss` fails `opening:response-compromise:other` (wife preconditions pass); `act.touch.clothed` fails target compromise plus wife arousal/boundary/conscience (threshold ~43.15; arousal 39.36); only the pre-encounter flirts `act.gaze`/`act.hand-brush` are eligible; `world.commit.a-private-room` fails wife arousal 39.36 < 45 and dyad attraction 41.02 < 55; `brief.slip-away` fails because the scene is open.
- [code] Missing nudge: the spontaneous band-1 target verdict is only an eligibility failure; no `advance-answered` / pending compromise / lower counter-act is produced (D-446 plan 574 still lists the band-1 refusal/compromise beat as open). D-588 `ApplyCoverStarterReservation` forces `cover.pair.take` and displaces the warm-up flirts. D-462 removed rung ordering; the rungs remain identity/finish family/staging.
- [code; content] Finish/climb: `FinishMoveSelector.ActFamilyOf` puts `1a-1f`/`2a-2d` in no finish family (D-457 excludes `1g`), "a scene at that band must climb"; the frame expects a finish (`AllActiveMenMustFinish`), and the finish is promoted after the budget. A kiss-only scene cannot finish; explicit/interruption/separation/boundary/refusal closes exist but no designed open-encounter "stop at a kiss" path. D-559 records the same non-finish-ending change (session `c52586d4`).
- [journal; content] Opportunity does not pay off at step 15/16: `dyad.opportunity = 60` and `opportunity-change(long, husband-left)` are written, but the frame stays `time: Brief` / actBudget 2 / `policy.public.covered.brief`; `policy.public.covered.extended` (Some/Long, actBudget 3) is not re-resolved; `opportunity` is not read by `AdvanceResponse.Willingness` or `world.commit.a-private-room`.
- [status] OPEN DESIGN; no engine/content/pack/app/session change. Shortlist: option 5 (graceful no-act exit; D-559 family) and option 3 (make opportunity pay off); missing middle: the nudge (D-446 spontaneous compromise/defer counter, readiness-gated cover, or in-encounter warm-up). Plan: `specs/Planning/B-170-rp-engine-holistic-analysis/D-625-LOW-WILLINGNESS-ENCOUNTER-PATH-PLAN.md`; backlog D-625; HOLISTIC section 2/4; DECISIONS D-625 open design. Session `3018b7e7` is evidence, not a test bed.
---

## D-629 - reserved watcher-follow variant owner check (2027-01-01)

- [code] StoryletSelector.ReservedWatcherBeatOwnsThePool now uses IsReservedWatcherBeat: exact match for watch responses (watch.join/watch.confront) and conceal.watcher.trail; base or dotted .hunting/.ashamed member for the conceal.watcher.follow family. ApplyWatcherFollowReservation uses WatcherFollowId. [code: StoryletSelector.cs 1353-1365, 5886, 5958-5995, 6300]
- [test] WatcherFollowReservationTests.AFollowVariant_IsTheReservedWatcherOwner_NotRejectedByTheOpenEncounterInvariant (hunting jealousy 60/voyeurism 10; ashamed humiliation 60/voyeurism 10) selects the variant and does not throw DRAMA-SEL-002; class **9/9 passed**.
- [test] Consumer filter WatcherResponseReservationTests, EncounterSeamTests, WatcherTrailTests, WatcherTrailCueTests: **34 passed / 2 failed pre-existing and unrelated** — EncounterSeamTests.AnUnperceivedSlip_ExcludesTheTrailFromTheOrdinaryProposalPool and ASecondEncounterPerceivedDeparture_AfterAReturn_KeepsTheTrailEligible fail on intention because the fixture sets disposition.voyeurism 40 while conceal.watcher.trail requires >=45. The changed owner path does not touch the trail gate; these were not introduced by D-629.
- [status] FIXED at source + targeted tests; build succeeded (warnings only). No app publish/restart/harness; acceptance is a new session on the republished build. Session 76fc7fe6 is evidence, not a test bed. [code; test]

## D-628 Slice 6 manifest and consumer-union closeout (2027-01-02)

- [pack] Rebuilt `content/drama/pack.json` with the existing SessionHarness manifest command:
  `drama-core@2.0.54`, `988` entries, hash
  `9f0ec3aacfaa8b37e49130a05ba67b062f71bf01dce092bfeecbfec4315df3c4`.
- [test] `helpers/dbq.ps1 drama-seed --check` via Windows PowerShell: **988 entries validate**, 0 errors.
- [test] Union 1 Routes & Selector: **112/112**.
- [test] Union 2 Content & Cover: **72/72**.
- [test] Union 3 Director, Consent & Planner: **133/134**; the sole red is the pre-existing
  `DisplayResponseSelectionTests.RecordedStep4Shape_TheRoundAndTheDebtLeaveTheOtherMansOverture` HEAD mismatch.
- [test] Union 4 Lifecycle, Watcher, Seam & Prompts: **351/354**; the three reds are the pre-existing missing
  `act.grind.her.other.hungry.md` fixture file in `ContractBuilderTests`.
- [test] Union 5 Schema, Guards & UI: **259/260**; the sole red is the exact 19-entry
  `DramaFolders_HaveNoFallbacks` fallback baseline, with no D-628 entry added.
- [boundary] No dev/snapshot DB mutation, app publish/restart, or harness run.

## D-628 Pass 2 — non-sequential multi-other-man encounters (2027-01-02)

- [code] `SceneSelectionContext` carries per-other-man deferred/rebuffed/refractory id sets.
- [code] `EvaluateScene` applies deferred/rebuffed locks only to candidates bound to the locked concrete man.
- [code] `ApplyPostEncounterPhase` returns to normal post-encounter serialization unless an eligible concrete
  uninvolved other-man approach/display/route/ladder candidate exists after `returned-composed`.
- [code] `AgentDirector` uses concrete post-encounter-away ids; `DramaStepPlanner` stops reporting all men away after
  composition and `DramaStepPlanner.SceneSituationFacts` accepts the open scene's bound other id.
- [test] Added `PostEncounterTests.Pass2_ComposedBackToBack_AllowsUninvolvedOtherAndKeepsParticipantAway`
  and `PostEncounterTests.Pass2_DeferredAndRebuffed_ArePerBoundOtherMan`.
- [test] Solution build: 0 errors.
- [test] Targeted Pass 2 and adjacent suites:
  `PostEncounterTests|StoryletSelectorTests|AgentDirectorMultiManTests|DramaStepPlannerTests` = **107/107 passed**.
- [boundary] No DB mutation, app publish/restart, or harness run.

## D-641 — off-room `not together` rendering positions under `verifier.prose-first` & `drama-core@2.0.55` (2027-01-02)

- [journal] Session `c477a2ba-8ea0-4924-a64e-090eb0168454` committed `step:7:3` (`cover.pair.take`) under `verifier.prose-first`, then failed `step:8:1` (`husband.hears-something` in `garden`, Becky in `living-room`) with `DRAMA-CFG-002` at `DramaStepOrchestrator.cs:3835`.
- [code] `DramaStepOrchestrator.BuildScenePrompt` scopes `presentScenePositions`, `presentMoodNotes`, `motiveNotes`, `dimensionBandNotes`, and `SceneNarrationContext` to `present` agents; `ViewBuilder.BuildView` keeps off-room `PositionKind.Scene` positions at their actual committed `LocationId` when `ArrivedAgentIds` is explicit; `RepairLoop` withholds `SCENE SO FAR` / `SCENE ON THE PAGE` from off-room `PositionKind.Scene` positions.
- [pack] `husband.hears-something.md` sets `"wife": {"renders": false}`; re-manifested `drama-core@2.0.55` (`988` entries, hash `72b11169f2817a4674ca6c03330d06e2e728025b60110060997420faed1a5102`) and seeded `dev.db` (`inserted=0 upgraded=1 skippedOperatorEdited=3 unchanged=984 pruned=0`).
- [test] Solution build: **0 errors**. Targeted suite `ViewBuilderTests|DramaStepOrchestratorTests|PackValidityTests|ProseFirstVerificationTests|RepairLoopTests|DramaScenePromptBuilderTests`: **211/211 passed**. `DramaFolders_HaveNoFallbacks` unchanged at exact **19** baseline.
- [boundary] No app publish/restart or harness run performed per operator instruction.