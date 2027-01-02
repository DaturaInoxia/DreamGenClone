# The Encounter Engine — canonical reference and change contract

## D-628 approved live-regression integration - 2027-01-02

- [code] Willing covered-public contact is not contingent on a private detour or fabricated disclosure. Active
  concrete-pair cover satisfies the contact's old prerequisite only; its configured target response remains law.
  The planner derives concrete positioned partners; drawable eligible contact narrows redundant pair display/flirt
  and passive-watch proposals, then the existing policy and one scheduler select.
- [code] Observation is independent of the encounter route: `HusbandWitness` supplies physically in-scene private
  prose on covered public-surface beats, without exposing concealed contact or inventing perception; `WatcherPov`
  supplies physically justified concealed prelude prose without encounter staging. `ContractBuilder` merges
  existing husband positions rather than duplicating them. Off-room witnesses remain outside shared narration.
  Passive `agenda:watchful` no longer releases concealment; real open action/return cleanup remains.
  `HusbandWitness.IsPassiveObservation` is shared by director and committer and exempts actual
  `content:facilitate`/`content:interrupt`/`agenda:confront` actions, including watchful-tagged facilitator rows.
- [code] Hearing names the concrete pair's current open act, and uses the existing authored location sound/adjacency
  resolver. Invalid required sound fails explicitly. Hearing content and both trail consumers agree on the typed
  cue; active public pair cover is not a private departure. Existing private watcher returns, non-finish endings,
  route frame/budget and per-man post-encounter paths are consumer-tested, not replaced.
- Sources and exact proof: the D-628 handoff approved-repair section; focused gate **382/382**, solution build
  **0 errors / 13 warnings**, manifest `drama-core@2.0.56` (988 entries). No seed, deploy, restart or night.
  Historical narrower witness/cleanup/cue statements below are superseded only for these decisions.


## D-621 husband agency on the public surface - 2026-12-31

- [code] `HusbandWitness` resolves a plan-time public-surface witness on ordinary wife–other beats (courtship, banter,
  approach, cover-take, departure) for the openly present or sound-adjacent, non-concealed husband. It excludes
  husband-initiated beats; covered ladder/finish acts now admit only their cover-bounded public surface
  (D-628 approved regression repair, 2027-01-02). `StepPlan.HusbandWitness` is reused verbatim by retry;
  `witness-response` is the engine-owned Private record; `DiscoveryObservation` reads the same decision; the scene
  contract and verifier share the resolved observer clauses. `HusbandWitness.RendersObserverPosition` (D-621k / F9)
  requires the husband to be in the scene room (`InScene`) with a valid resolved response, including `misses` and
  `does-not-care`; then he is his own `Scene` position with a private channel (the orchestrator binds him and supplies
  his control before the contract). Existing bound husband positions receive the same clauses without duplication.
  Witnesses left at the origin of a relocation to another room stay non-rendered (never a non-present Scene position); **D-637
  (2027-01-02, session `c477a2ba` step 7):** an off-room sound-adjacent witness (`InScene == false`) commits
  `witness-response`/`observed-interaction` and keeps its non-escalation `MustNot` guard, but emits **no** shared-scene
  `MustInclude` (avoiding the `knowledgeOutsideView` vs `Continuity` deadlock on characters who do not know where he is);
  a same-room cover relocation still renders, and `SceneBriefBuilder` resolves `FacadeSightline` on `cover.pair.take`
  against present room guests/vantages even when the husband is outside (`Situation.Kind == Open`).
- [code] D-621 R2-04 (Option 3): the husband's disposition response thresholds are one required authored
  `EngineSettings.husbandResponse` block (`confrontJealousy`/`confrontTension`/`confrontDiscretion` 60/55/50,
  `giveSpaceCompersionFloor`/`giveSpaceVoyeurismCeiling` 55/45, `joinCompersion`/`joinAssertiveness` 60/60,
  `watchVoyeurism`/`watchRiskTolerance` 60/40). `HusbandWitness`, `DisplayWitness` and `WatcherPass` read it; the
  give-space branch is public-surface-witness-only; the `HusbandAcceptance` acceptance fallback and the watcher's
  `PerceptiveFloor` (35) remain their own policies. A missing block fails `DRAMA-CFG-002`; the commit's watcher pass
  requires it when a watcher witness is present.
- [code] The husband's moves are an eligibility window at committed-state seams: `EncounterSeam` S1 one per scene, S2
  one per encounter and never when `FinishPending`, S3 on a fresh perceived departure/overheard cue **regardless of
  whether the destination was perceived** (D-621m / D-621n / F16: by the operator ruling the same perceived cue also
  grounds `HasPerceivedDepartureCue`/`WatcherTrailCue` -- the follow/trail contracts state how he found the place and
  never supply it as free knowledge; an unknown-destination cue opens the search window when the follow/trail are not
  disposed), S4 post-encounter. The seam move is
  preserved in `ApplyLadderOwnsTheOpenAct`, `ApplyThread`, Scene Continuity Stand-Down,
  `ApplyCoverStarterReservation`, `ApplyWatcherFollowReservation`, and falls out through
  `IsOpenEncounterActionCandidate`/`SeamHusbandMoveOwnsThePool` at S2/S3 so it never throws `DRAMA-SEL-002`. Mid-act D-363
  ownership stays intact. A concealed husband is never a seam actor.
- [code] `facilitate.give-the-room*`/`look-away*`/`retire-early` open on compersion OR encouragement >= 50 and write
  `facilitated{mode:'no-watch'}`; the marker excludes `conceal.watcher.*` and `watch.*` for the encounter.
  `facilitate.arrange-to-watch.covert` scales on voyeurism (content:watch); the open-stag `facilitate.arrange-to-watch`
  keeps its `offer-answered` chain. `husband.encourage`'s landed outcome writes
  `husband-stance{permits, knownToWife:true}` (D-572 Option A bridge).
- [code] Both private departure producers require the wife's alibi/concern, write the perceived departure cue through
  `observed-interaction{kind:'departure', loc, scene}`, and gate the non-concealed follow/trail on it (concealed lane
  keeps its D-609 cue). By the operator ruling D-621n the perceived departure/overheard cue grounds the non-concealed
  follow/trail even when its destination is unknown; the trail content accepts a post-return observed departure as well as
  a post-return slip, and the selector excludes an eligible trail with `watcher:follow-cue-missing` when he is not
  concealed and has no perceived cue, regardless of `WatcherTrailPending` (R2-05). Follow variants carry the motive
  thresholds at 45 and the no-watch exclusion. Stale `concealed` is released on a non-finish close or an open husband beat.
- [code] `reason.permission` pays only wife-perceivable facilitation (`arranged`/`no-watch`/`asked`,
  `encouragement-known`, spoken `permits`) and exits on `confronts`/`refuses`; `CatalogValidator.ValidateReasonCel`
  binds the triggering fact's declared args for progress conditions. The husband has `reason.husband.voyeur` and
  `reason.husband.compersion` tracks. The oblivious `husband.interrupt-unaware` is a seeded `husband-interrupt` event
  (authored `EngineSettings.husbandInterrupt`, tag `content:interrupt`); `interrupted` closes an uncovered/Private
  encounter as interruption and a covered Facade falls through to the authored sightline check (clear closes, partial
  holds). See `HUSBAND-AGENCY-PLAN.md` §15 and DECISIONS D-621.
- [code] IG remediation (D-621g): a relocating beat (`world.commit.a-private-room`, `brief.slip-away*`) witnesses at
  the pair's **origin** place, not the destination; `withdraw('husband')` moves him to another authored room (default
  adjacent/shared, `retire-early` uses `'bedroom'`) instead of off-stage; `no-watch` and departure cues are scoped to
  the current encounter cycle; facilitator beats emit one `facilitated` fact; the interrupt RNG draw is journaled and
  its perceptiveness ceiling, presence and headless policy are the authored ones; S1/S2 bounds count any
  husband-initiated beat. See `D-621-IMPLEMENTATION-GAPS.md`.
- [code] Round 2 R2-06: the `PairPlacementIntegrity` authored-move-out guard also refuses a prose presence move that
  returns a withdrawn principal into a bound pair partner's current room (the bound `wife` and every bound other man),
  not only back into the staged place; the room is read from the placed locations after the beat's own effects (e.g.
  the husband is withdrawn from his own room while the pair is in another).
- [code] Round 2 R2-07: every resolved `HusbandWitness` record carries its witness origin (`originLocationId`: the
  pair's origin for a relocating beat, the scene place otherwise) as `loc` on `witness-response` and as
  `HusbandWitnessDecision.LocationId`, including `sees`/`misses`; `BeliefWriter` renders it as `at <loc>` on the miss line.
- [code] Round 2 R2-08: the seven `facilitate.give-the-room*`/`retire-early`/`look-away*` descriptions now say
  `mode=no-watch`, matching their `facilitated` facts; the observability catalogue lists 187 fact types (120 load-bearing,
  67 texture) and treats `observed-interaction` and `witness-response` as LoadBearing/Interpretive.


## D-620 route-opener beats keep their encounter identity when the rung is withheld - 2026-12-31

- [journal] Session `d0565d6c` step 6 failed before journaling with `DRAMA-CFG-003: V2 lifecycle fact 'f6:32' (type
  'scene-open', step 6) requires a durable encounter id.` The beat was a route opener whose own must-include was missed
  (Commitment accepted with deviation, rung withheld); the route fact committed but the plan's encounter identity had
  been cleared.
- [code] Under D-589 an encounter opens on its route fact (`slipped-away`/`cover`) or finish, never on an act's rung.
  The D-122 pre-commit cleanup in `DramaStepOrchestrator` that set `plan.EncounterId/EncounterFrame/SpeechModes` to
  null when `sceneBrief.SceneOpens && !rungEarned && finishEffects.Count == 0` is removed. The post-commit check still
  clears the plan identity when no `scene-open` fact landed, which is the correct alignment rule. A route/finish beat's
  opening fact is engine-authored and not gated by the act rung.
- [test] New `RouteOpenerUnearnedRungTests` reproduces the unearned-rung route opener and asserts the committed
  `scene-open` carries `encounter`; 1/1. No content/pack/DB change. **Acceptance: rebuild/restart and retry step 6 of
  `d0565d6c` or start a new session.**

## D-619 the watch is silent; fact ownership, lie perception, relationship context - 2026-12-31

- [journal] Session `a598ae63` step 3 selected `husband.watchful` (observer husband: voyeurism 70.19, attentiveness
  81.97) with a Private `noticed` plan; the page had Ken ask "Are you all right?" and the extraction accepted prose
  `asked`, `lied` and a mispaired `courted` (wife as `a`), giving Ken a `lied` belief and `arc.discovery` confrontation.
  The step-2/3 scene prompts carried no seeded origin (`origin.wife-friend`, `origin.friends-husband`).
- [code/content] `content/drama/Storylet/husband.watchful.md` is a silent watch: the base and `falls-flat` `mustNot`
  forbid "a question, accusation, confrontation or spoken challenge to her about what he noticed", and the `lands`
  `mustInclude` adds "He notices and keeps it to himself; he does not ask her, accuse her or put his suspicion into
  words." The check propensity, `noticed`/`advance-refused` effects, cooldown and thread are unchanged. A question
  belongs to `discovery.the-question` or `husband.confront`.
- [code] `FactReconciler.Reconcile` refuses a Prose `asked` (named reason: engine-owned; prose may not mint it) and a
  `courted` whose pair is not an `other`/`other2` binding -> the plan's wife binding. Both are rejected and journaled in
  the extraction discards (the request carries the caller's `Discards` list), never a contradiction or repair round; the
  Engine `asked` written by the question storylets and the correctly paired `courted` pass.
- [code/content] `content/drama/FactType/lied.md` has `influence: []`: the lie is recorded for the liar/reader/arc but
  no longer gives its target a belief. `noticed` still gives its perceiver (`a`) the suspicion belief; `told`/
  `discovered` still inform. `asked.md`'s extraction hint is "Never extracted." while its target influence stays for the
  storylet-owned question. D-604's general liar-only view visibility for a retained lie fact is NOT solved here.
- [code/content] `OriginType.WriterNote` (optional payload field, bounded validation, editor descriptor) and a public
  `writerNote` on all 15 active `OriginType` entries. `DramaStepCatalog.OriginWriterNotes` is loaded from the pinned
  origin rows by `DramaStepCatalogBuilder`; `RelationshipContext.Build(catalog, state, present)` renders one line per
  unordered present origin pair from committed `state.Dyads` - `- A and B — Title: WriterNote` - and fails
  `DRAMA-CFG-001` when a present origin pair has no writer note (no technical-description fallback). It never includes
  private facts or wife body knowledge.
- [code] `DramaScenePromptBuilder` renders `RELATIONSHIPS` (Self kind) after `CHARACTERS` and before the wife-knowledge
  block, adds it to the scene-template Scene Context legend, and `DramaStepOrchestrator.BuildScenePrompt` builds/passes
  the context. Selection (D-613's watch utility) is unchanged.
- [test] Targeted D-619/prompt/catalog/pack union (`FactReconcilerTests`, `StateCommitterTests`,
  `RelationshipContextTests`, `DramaScenePromptBuilderTests`, `D619SilentWatchContentTests`,
  `PayloadSchemaValidatorTests`, `DramaKindDescriptorsTests`, `PackValidityTests`,
  `RelationshipContextPromptWiringTests`) **339/339**; build 0 errors. Pack `drama-core@2.0.44` seeded (upgraded=18).
  **Acceptance: a new operator session on the republished build - silent watch, no prose `asked`, no `lied` target
  belief, no mispaired `courted`, `suspicion` not `confrontation`, origin notes in the writer prompt.** See
  `D-619-SILENT-WATCH-AND-WRITER-CONTEXT-PLAN.md` and the D-619 backlog ledger.

## D-607 finish style precedence against the rung's act list - 2026-12-29

- [code] A finish beat's contract stop condition ends "finish is on the page and finished". `DramaScenePromptBuilder`
  now appends `FinishPrecedence` to the scene STYLE: the rung's general act list (penetration, oral sex, orgasms)
  describes intensity, not a new act; the beat stages only the open act's release and the chosen landing. Session
  `9aed5daa` step 30 (`finish.him`, finish-choice `On Hand`, open act `3c`) was rendered at rung 5 Hardcore because
  `finish.him` authors `[5,5]`; the writer followed the style's penetration/oral list and introduced fingering plus her
  multi-orgasmic release, which the verifier correctly rejected as a new act. The previous act beat was at its own lower
  rung and passed. D-122's finish ceiling rule is unchanged; this is a style precedence, not a selection change.
- [test] `DramaScenePromptBuilderTests` + `ContractBuilderTests` **129/129**; build 0 errors. No content/pack/DB
  change; no publish/restart or night. **Acceptance: rebuild/republish, retry `9aed5daa` step 30 or start a new
  session.**

## D-606 same-act continuation contract; D-605 same-family gate withdrawn - 2026-12-29

- [code] `ContractBuilder.Build` detects a beat continuing the SAME open act code (`sameActContinuation`) and calls
  `PhysicalClause(..., continuation: true)`: `her response` and `pacing` are omitted from the mechanics clause, the
  ongoing contact (hands/bodies/sound) remains, and `SameActContinuationClause` tells the writer to continue from the
  last moment and not replay the previous page's sentences or opening response/pacing. A different or opening act keeps
  the full mechanics. Session `9aed5daa` step 27's contract had re-required step 26's own pace-change mechanics.
- [code] D-605's `StoryletSelector.ApplyActFamilyProgression` same-family selection gate is WITHDRAWN: the operator
  ruled the correct step-27 storylet is `act.manual.mutual` and the change must not alter the selection or the beat.
  Selection is back to the D-597 soft-preference path; no `act-family:repeat` exclusion exists.
- [code] D-605's near-verbatim previous-page replay warning remains: `ProseFirstAdvisory.IsAlreadyPlayed` accepts
  exact normalized containment OR a near-verbatim reuse (8+ word quote, 75% word coverage, contiguous verbatim shared
  run of 8+ words). Place/frame, unique-quote, previous-page and Strict guards stay blocking.
- [test] `ContractBuilderTests` + `ProseFirstVerificationTests` + `EscalationIsNeverExcludedTests` + staging/prompt
  union **261/261**; build 0 errors. No content/pack/DB change; no publish/restart or night. **Acceptance: rebuild/
  republish, retry `9aed5daa` step 27 (must be `act.manual.mutual`) or start a new session.**

## D-599 literary verification and rejection diagnostics - 2026-12-28

- [code] Approved prompt-root follow-up: the resolved pinned policy's explicit
  `proseFirst.narration.allowParticipantInteriority` extension owns limited participant feelings. Old pins without
  the extension stay external-only; missing fields in a present extension fail explicitly. Shared
  `SceneNarrationContext` comes from present non-watcher plan positions and supplied dimension-band/mood state,
  through `DramaStepOrchestrator.BuildScenePrompt` to writer/repair/verifier on primary and retry paths.
  Narrator state is never character knowledge; outsider hidden state and consequential violations remain blocking.
- [code] `ProseFirstAdvisory.Classify` keeps rendered/state evidence separate from quoted clauses. Replay requires
  one unique current-render quote matched to the previous page; invalid explicit or ambiguous quotes are not guessed.
  Only the enabled, attributed `participantInteriority` kind is literary; Perception/Leak are not blanket-softened.
  All structured fields survive the verification journal.
- [code] Temporal handoff starts after the previous ending. Length rejection threats are removed, and repairs preserve
  unaffected events rather than literary defects word-for-word. Anti-stub protection and configured repair budget remain.
- [code] `RunProseGateAsync` passes marked public passages into initial/empty-retry extraction. `DramaExtractionClient`
  blanks an extraction-only copy and filters initial/repaired answers before claim admission; the gate independently
  filters before reconciliation. `LiteraryEvidence` journals `DRAMA-EXT-004` for a public claim whose evidence lies
  inside or contains a literary passage. Advisory-pass public evidence, including planned checks, must also pass the
  existing `ProseClaimGrounding` against the remaining scene; absent/invented evidence earns no credit.
  No public check/effect credit from replay or mood; independent covert/private
  evidence and fresh action survive. The reader's prose is not altered.
- [code] Final affected classes **483/483** plus `PackValidityTests` **15/15**, zero failed/skipped; manifest-only
  `drama-core@2.0.36` (985 entries). Source proof includes primary/retry scope, repaired extraction and actual
  withheld-versus-new state effects. No seed, restart, paid call or night; **new operator-session acceptance remains open**.
  Final combined rebuild after grounding review: **498/498**, zero failed/skipped.

- [journal] `df82e9a6-3c51-4de4-9dd1-99813f0f51fb:step:4:2` used `verifier.prose-first`, revision 1, but
  failed on replay of the prior closing sentence. A non-blocking private word-count finding also appeared in
  the failure summary.
- [code] `ProseFirstAdvisory` reads paired straight/typographic double-quoted evidence without requiring
  `the prose instead:`. Previous-page normalized containment and authored replay/recap flags remain the one
  advisory path. Engine place clauses reported as `mustIncludeMissing` remain blocking alongside
  `locationDrift` and facade-frame findings.
- [code] `RepairLoop.BuildRejectionMessage` names/counts only findings whose existing `EffectiveAction` is
  `RejectStep`. All findings remain in attempt records. Length remains non-blocking in every channel.
- [code] Affected-class baseline 36/36; five new cases red before correction; rebuilt
  `ProseFirstVerificationTests` + `RepairLoopTests` 41/41 after correction. No policy/content/DB change.
  **Live acceptance remains open:** operator retry/new session on the rebuilt app. No restart or harness run.

## D-603 scene interiority under the prose-first narration authority - 2026-12-29

- [code] Under `proseFirst.narration.allowParticipantInteriority`, a listed present participant's own interiority
  (thoughts, decisions, cravings, feelings) and residue are permitted scene narration. `VerifierPromptTemplate` reports
  no violation for it (not `privateInPublic`, `covertInPublic`, `knowledgeOutsideView` or `participantInteriority`);
  `participantInteriority` is no longer emitted. An outsider's interiority, another character's private knowledge, an
  unattributed finding or a scene with no narration authority still leaks. Narrator access is not character knowledge.
- [code] `DramaScenePromptBuilder.ParticipantNarrationRule` invites naming a listed participant's residue, decision and
  craving outright in coherent sentences, keeping the no-invented-consent/decision/discovery/disclosure/off-screen/
  completed-act guards and outsiders-stay-outside. `ExternalNarrationRule` (Strict) is unchanged.
- [code] `ProseFirstAdvisory.Classify` is the safety net: a still-over-reported scene `privateInPublic`/`covertInPublic`
  finding is advisory only when prose-first narration is enabled, the scene carries narration authority, and the
  finding is attributed to a listed present participant with a unique current-scene render quote.
- [code; test] Affected targeted classes **148/148**; build 0 errors; no content/pack/DB change, no publish/restart or
  night. **Live acceptance remains open.** Remaining contradiction: the `finishresolve.return` scene contract still
  forbids the room naming the residue and the generated must-not forbids interiority in the shared scene
  (`ContractBuilder.SceneContractFor`), which needs a separate operator ruling/content change (see D-603 plan section 7).
- [code; content; test] **D-641 (2027-01-02, session `c477a2ba` step 8):** `DramaStepOrchestrator.BuildScenePrompt` scopes
  `presentScenePositions`, `presentMoodNotes`, `motiveNotes`, `dimensionBandNotes`, and `SceneNarrationContext` to
  characters physically `present` in `sceneLocation`, so off-room `not together(...)` `Scene` positions (such as pinned
  `husband.hears-something` or `humiliate.listen-at-the-door` / `group.husband-waits`) neither crash with `DRAMA-CFG-002`
  under `allowParticipantInteriority` nor receive scene narration authority in another room. When `ArrivedAgentIds` is
  supplied, `ViewBuilder.BuildView` keeps off-room `PositionKind.Scene` positions at their actual committed `LocationId`
  (and out of `SceneLocationId`'s `Present`), `RepairLoop` withholds `SCENE SO FAR` / `SCENE ON THE PAGE` from them, and
  `husband.hears-something.md` sets `wife.renders = false` in `drama-core@2.0.55` (`988` entries, hash
  `72b11169f2817a4674ca6c03330d06e2e728025b60110060997420faed1a5102`). Targeted suite **211/211** green.

## D-527 Window 1 implementation re-stamp - 2026-12-21

- `[code]` Pair-originated opening reads extra other men from `SceneBoundaryRequest.RoleBindings`; a present blank
  binding fails `DRAMA-CFG-003`, while an absent role remains absent. The boundary/registry/orchestrator/binder
  filter passed 110/110; completeness of all participant sources and live behavior remain open.
- `[code]` `BoundaryFact` requires the explicitly supplied extra-participant list for every open and close; its four
  callers pass a list. A null is rejected rather than being interpreted as a pair.
- `[code]` `MustNotDeviations` does not attribute an unmatched model verdict to the first must-not clause; the
  verifier quote remains in the discarded finding or hard-class repair/deviation. Combined boundary and verifier
  consumers passed 159/159; the live repair path remains unverified.
- `[code; test]` `AgentDirector.Journal` records the turn's display response, not an independently supplied override;
  director/headless tests passed 36/36. Per-viewer live acceptance remains open.
- `[code; test]` `DramaStepPlan.CommitPreparation` requires the selected result and retains its exact bindings and
  draws. No-selection preserves the eligibility diagnostic. Headless/preview/orchestrator tests passed 59/59.
- `[code; test]` `BetrayalPass.Apply` commits the selected floor's actual act words, requiring authored/staged words
  and rejecting missing floor words instead of substituting a gravity band. Betrayal/commit/disclosure tests passed
  57 with 20 pre-existing skips; live acceptance remains open.
- `[code; test]` `FinishMoveSelector.Permitted` honors any matching hard direct or alias limit even when another
  matching limit is soft; matching order does not weaken the boundary. Finish-selector tests passed 35/35.
- `[code; test]` `DramaExtractionClient` requires non-null position text and uses the resolved garment reader text
  for grounding and adjudication; empty text remains valid. Extraction tests passed 32/32, not live acceptance.
- `[code; test]` `ExtractionOutputParser.Parse` reports malformed JSON as an unreadable model answer to the existing
  one-repair/`DRAMA-EXT-003` path, without relaxing request validation; the malformed-answer regressions pass.
- `[code; test]` `SceneBoundary.PairState` uses the durable lifecycle for live reads and rejects missing or malformed
  required v2 identities; `LegacyPairState` is explicitly separate and reads only through the requested head.
  Joins, departures and closes retain participant history in the boundary tests. The 188-test boundary/headless filter passed; shared lifecycle and running-app
  acceptance remain open.
- `[code; test]` `SceneBoundary.PairCoverZone` requires the complete room graph's cover-zone list rather than
  substituting an empty list. No graph remains unproven; an authored empty list remains valid. The affected filter
  passed 77 tests excluding three separately failing group-rung cases. The unmatched-kind facade-zone route remains
  separate; no claim is made that every cover-selection path is resolved.
- `[code; test]` `EngineClauseCorroboration.UncorroboratedEvidence` names only the engine clause actually matched by
  the model verdict; impossible unmatched diagnostics fail `DRAMA-CFG-003`. Diagnostic and repair-loop tests passed
  32/32. This does not change model corroboration or prove live acceptance.
- `[code; test]` `ContractBuilder` pairs the hand-finish must-include with its must-not clause;
  `DeterministicVerifier.CheckHandFinishTargetAsk` rejects a missing pair with `DRAMA-CFG-003`. The combined
  verifier/guard filter passed 83 and failed the separate fallback guard; live behavior is unverified.
- `[code; test]` `AffectMood`, `OpeningSituation`, and `RegisterClause` read required agent/dyad dimensions from
  seeded state and fail `DRAMA-CFG-002` on missing inputs; a stored zero is valid. The affected consumer filter passed
  140/140. This is a prompt-context/configuration correction, not proof of encounter or live-session behavior.
- `[code; test]` `PostEncounterState`, `PostCrossing`, and `StoryletSelector` require the seeded dimensions used by
  their decisions; absent husband remains an explicit case. The combined consumer filter passed 367 tests with one
  separately identified pre-existing skip; no night has verified the changed behavior.
- `[code; test]` `DramaStepOrchestrator.ClaimModeReadings` and situation effects also read required seeded dimensions
  through `RequiredDimension.Read`; missing required values fail `DRAMA-CFG-002`, while zero and an absent optional
  husband remain valid. The affected consumer filter passed 199/199; live behavior is unverified.
- `[code; test]` `DisplayResponseState.WritesAdvanceStarted` requires an explicit initiator role and matches the full
  token (`other` is distinct from `other2`). `AgentPolicy`, `AdvanceMatrix`, and `StoryletSelector` consumer
  regressions and the affected filter passed 131/131; live behavior is unverified.
- `[code; test]` `DisplayResponseMap.For` treats an absent pair as no response but rejects a present null response
  as `DRAMA-CFG-003`; `AgentDirector` and display/advance/selector tests passed 134/134. Live behavior is unverified.
- `[code; test]` `DramaPromptBuilder.MemoryBody` uses the nonnegative configured `ExcerptOlderBeats` directly; negative,
  zero and positive cases are covered in the 42/42 prompt-builder filter.
- `[code; test]` `ExposureRisk.Of` requires a nonnegative configured `StateBonus.MaxTiers`, fails `DRAMA-CFG-002` for
  a negative value, and uses valid zero or positive values unchanged. The exposure consumer filter passed 52/52.
- `[code; test]` `PayloadSchemaValidator` rejects an omitted `exposureRisk.stateBonus.maxTiers` with
  `DRAMA-CFG-002`; authored zero remains valid. Schema and exposure consumers passed 142/142.
- `[code; test]` `AffairPlacement.Ambient` requires dimensions of present agents and preserves an authored zero;
  `AffairContext.RiskTolerance` distinguishes absent other-man values from authored zero and rejects partial or
  out-of-range risk dimensions. The placement/occupancy filter passed 32/32; the 128/128 broader run masked an
  unintended dominance requirement. After its removal the broader filter passed 129/129.
- `[code; test]` `EncounterFrame.FromFact` rejects a present null encounter identity with `DRAMA-CFG-003`; valid
  historical decimal and v2 string forms remain supported. Frame/identity/registry/boundary tests passed 69/69.
- `[code]` The policy-resolution slice uses `EncounterAxesDerivation` (existing narrowed `OpportunityBand`,
  `Open` -> `Long`) and `EncounterPolicyResolver` (exact ten authored rows, V-015, missing CFG-002/tied CFG-003).
  Production opening and commit-time material successors use `EncounterPolicyContext`; successor frames retain
  durable identity, opening location and landed-act history. The maximum budget is required UI-backed
  `EngineSettings.encounter.maxActBudget`.
- `[code]` `ActiveEncounterRegistry.ParticipantIds` reads canonical V2 participant strings and historical named
  fields. Boundary folding applies joins/leaves before later acts/finishes. Shared finishes and permitted partial
  departures use the selected row; ordinary unchanged material state does not select a new policy.
- `[code]` Verification: the prescribed policy/axes/frame/boundary/registry filter passed **48/48**; production
  tuple construction proves **132 reachable / 156 impossible** and exact static row distribution. Weighted
  `storylet.budgetCost` accounting and real-night acceptance are not claimed by this slice (handoff 01 §6).

- `[code]` Phase 0B resolves facade cover as one shared zone across every visible role/vantage and requires `MaxCoveredParticipants`.
- `[code]` Beat-bound other-man IDs now drive novelty and contract pairing where bindings are available.
- `[code; test]` Phase 4 keeps the current Storylet schema: `EncounterBinder.Project` maps no other-man role to `None`,
  one other-man role to `Exact1`, two roles to ordered `Exact2`, and a declared group with other-man roles to
  `AllCurrent`. Exact tuples are enumerated by scenario-cast order (at most 72 ordered two-man tuples under the
  configured 1–9 cast limit); a non-group exact count above two fails `DRAMA-CFG-002`. `StoryletSelector.ChooseBinding`
  derives `AllCurrent` from the open frame's committed `EncounterParticipantSet`; only active members fill the declared
  group roles, and a missing/mismatched active set makes the group candidate ineligible rather than substituting a
  pre-join or inactive man. Couple/world entries without other-man roles remain on the existing `RoleBinder` path.
  Evidence: `EncounterBinderTests`, `RoleBinderRealGuidTests`, `StoryletSelectorTests` (**18/18**) and unchanged-pack
  validation (`PackValidityTests`, **9/9**).
- `[code; test]` Phase 3 separates join, per-act and finish consent; `AdvanceMatrix` evaluates every bound non-initiator
  before selection. Join considers only the wife and joining man (the initiator's own initiation is consent), and
  accepted joins append one `encounter-joined` fact using the storylet's required `joinPath`; refusals, compromises and
  deferrals keep their answer effects without adding membership. `ActiveEncounterRegistry` validates the wife and path.
  `DisplayResponseMap`/`AgentDirector` keep per-viewer debt; `DisplayWitness` records known-but-hidden husband
  knowledge. Response formula, floors and deferral minutes are required authored settings. Targeted Phase 3 tests:
  **279 passed, 0 failed** (including pack validity/catalog checks); pack `drama-core@1.9.180` has 972 validated entries.
- `[code]` Exposure decisions occur before the director pick. `EncounterInnerCircleAgentIds` supplies the active
  encounter and bound-act participants to exposure evaluation, all-visible-audience cover, and route destination
  projection. `ContactAudienceRoles` excludes the inner circle and includes visible principal outsiders through the
  authored room-vantage model. Post-pick `ResolveExposureSelection` and `RouteExposureBlockedActs` are absent.
  Operator-session acceptance remains open.

**Status: current implementation reference, verified 2026-12-15 (D-379 S3 landed: start-rung preference and state-aware exposure; D-379 S4 landed: failed-act consistency; correction pass after the failed night `1e56d413`: must-not S4, 2a/2d exposure, verifier audit, policy pin; D-385 Slice 2 **complete in source/content/tests**: authored exposure metadata, live context/actor-risk gate, display exclusion, the shared route planner (selected act, S2, D-284), D-189/manager soft-condition retirement, and `SceneBriefBuilder` context consumption; D-386 fixes the `64fcc280` facade loop. Fresh night acceptance still owed).** This is the
safe-change guide for the encounter engine:
encounter start, scene identity and kind, the act budget, the ladder, the terminal finish, resolve, the non-watcher
return, the watcher's concealed path and return, and the render/verify/extract/commit pipeline that turns a selected
beat into the next state. It is written so a future enhancement can be made without silently breaking the night.

**D-462 (2026-12-18) override — the act ladder is removed as the choice/advancement model.** The start-rung preference,
one-drawing-per-rung/same-rung suppression, `ladder:repeat`/`ladder:down`/`ladder:at-top` refusals and the top-rung
finish trigger are removed from selection/policy; the agent policy continues/escalates the open act (open-act
continuation), the hold (1e) is face-level with kiss/neck, the touch mechanics allow either hand, and the finish is
promoted by the act budget/finish gate. The rung codes remain act identity/history for finish/staging/visibility until the
next cut. The ladder/start-rung sections below are historical where they conflict with this override; the current
implementation is `DECISIONS.md` D-462 and the code named there.

`[code]` `StoryletSelector.LadderGate` retains the `LadderPolicy.Deny` terminal-finish decision without scanning
every candidate for an unused implemented-code set. The current candidate's scalar code is still read; mixed-code
group-act handling remains unresolved and this cleanup does not establish shared-encounter finish correctness.

**D-463/D-464 (2026-12-18) override.** D-463: after `conceal.watcher.trail` the pair's eligible act is the next beat, with the concealed husband appended as the `WatcherPov`/`watch` covert; the generic `husband.watchful` is excluded while a live watch, a concealed husband and an eligible pair act coincide (it remains available pre-trail), and `conceal.watcher.take` stays the not-concealed alternative, never the trail's successor. The room graph's `garden.bench`/`garden.pergola` is the pair's room cover (`RoomGraph.ReadPairCover`; band Partly because the path sees the bench), carried into `ExposureContext`/`SceneBriefBuilder`, with the `pergola` frame-cover kind partial; the trail's old indoor vantage is neutral. D-464: a `WatcherPov` finish-residue clause follows the selected residue (the facial eat: his cum on cheek/lip/under-eye/chin, fingers/tongue, taste, swallow, name the cum explicitly; the facial feed keeps its own clause); `DeterministicVerifier.CheckWatcherResidueNaming` checks the watcher's covert for the cum and (where the selected clause has it) the taste/swallow. The step-11 `pass:false` committed state is a separate commit-path defect, not this change. See `DECISIONS.md` D-463/D-464.

`[code]` For other finish-resolve watcher clauses, `ContractBuilder.WatcherResidueCoverClauseFor` requires the first
nonblank authored `contract.mustInclude` action and raises `DRAMA-CFG-002` naming the storylet and field if absent.
The facial-feed-specific clause remains unchanged.

**Authority order.** `DRAMA-ENGINE-INTENT.md` says what the night is for. `DECISIONS.md` says what the operator ruled.
This page says how the current code is structured, which component owns which decision, and what must remain true when
one subsystem is changed. A real session journal supersedes any assertion here; re-stamp this page, the affected design
doc, and `HOLISTIC-STATE-2026-11-29.md` in the same pass. Never cite this page as proof; cite the named code or test.

**Evidence tags.** `[code]` read in the named implementation. `[journal]` queried from the named session data.
`[inference]` not verified. Statements without tags in the historical design docs are not evidence.

**Scope of this document.** The engine is documented as one system, but each chapter is a subsystem boundary. A
change should be confined to the narrowest owner and its direct consumers; the extension seams and the recovery map
are deliberately explicit.

---

## 1. The one-line model and the two paths

The engine does not write a fixed encounter script. It derives a frame from committed facts, selects a legal beat, has
the prose render only that beat, verifies/commits what actually happened, and derives the next frame. `[code:
`DramaStepOrchestrator`, `StoryletSelector`, `StateCommitter`]

```text
committed state
  -> encounter identity + kind + budget + open act
  -> selector candidates + coherence + reservation + draw
  -> director/manager (agent path) or selector result (world/reserved path)
  -> StepPlan (storylet, bindings, scene location, encounter identity, positions)
  -> SceneBrief + BeatContracts + ActorViews
  -> shared scene render, then position renders
  -> deterministic + model verification/repair
  -> extraction/reconciliation
  -> StateCommitter (effects, presence, sightings, boundary, release, projections)
  -> committed facts/deltas/snapshot
  -> next state
```

The non-watcher path is:

```text
warm-up / cover / slip -> acts -> HIS terminal finish -> resolve -> finishresolve.return
```

The watcher path is:

```text
warm-up / cover / slip -> hidden vantage -> acts + watcher POV
  -> HIS terminal finish + watcher POV -> resolve + watcher POV
  -> conceal.watcher.return (rendered walk back) -> watcher-returned
  -> finishresolve.return
```

`WatcherReturn.AwaitingReturn` is the single waiting predicate and `WatcherReturnPending` owns the extra beat; the
wife's `FinishReturnPending` stays false until `watcher-returned` exists. The non-watcher order is not changed. `[code:
`WatcherReturn.cs`, `StoryletSelector.cs`]

### 1.1 Proof levels

| level | meaning |
|---|---|
| wired | the implementation exists at the named site |
| targeted-tested | the named focused tests pass |
| night-proven | a real session id and observed beats are recorded |

The latest rebuilt D-378 focused union is **91 passed / 0 failed / 1 pre-existing skip**; the extended watcher/finish
set is **107 passed / 0 failed**. Build **0 errors**. Neither proves a night. The earlier 113/0/1 count was not
retained as evidence because it used `--no-build` after the test fixtures had changed; the counts above are from the
rebuilt binaries. `WatcherContractTests` had a separate stale fixture: the follow contracts author `{place}`, so the
test builder now supplies `SceneLocationLabel: "Garden"`; the extended run is 107/107. No claim in this document
should be upgraded to night-proven without the session id, the beats and the journal/render evidence.
`[code: `VERIFICATION-LOG.md` D-378 entry and current-tree verification index]

---

## 2. Vocabulary and identities — never conflate these

| term | meaning | owner |
|---|---|---|
| pair scene | the wife + one other man's open/closed state, number, opened-at step | `SceneBoundary.PairState` |
| shared encounter identity | one durable `EncounterId` and participant set across open, join, partial leave and close; a participant leaving does not create a replacement encounter | `ActiveEncounterRegistry`; `SceneBoundary` |
| encounter-frame revision | the sequential `seq` on a frame for one `EncounterId`; open is revision 0, each join/departure appends its successor | `ActiveEncounterRegistry`; `SceneBoundary` |
| encounter epoch | the night's count of committed `scene-open` facts; stable across a close | `SceneSelectionContext.For`; `EncounterIdentity` |
| durable encounter id | v2 identity on committed scene/frame/speech facts; carried by `SceneSelectionContext` and `StepPlan`, stable through joins/leaves and distinct from the legacy scene ordinal | `EncounterId`, `SceneSelectionContext`, `PlanRecords` |
| scene kind | `brief`, `private`, `facade`, `open`; re-derived per beat | `ActSituationDerivation.Derive` |
| act budget | the kind/opportunity budget, counting distinct act-producing steps landed under the current kind | `DramaStepOrchestrator.SceneBudget`, `ActsLandedInKind` |
| open act | the `act-in-progress` record; code, pair, scene | `ActContinuity.Open` |
| `FinishPending` | the budget (or top rung) says the next beat must promote HIS eligible finish | `SceneBudget` |
| terminal finish | a `finish` fact without `in-act`; closes the encounter | `SceneBoundary.PairNamesTerminalFinish`, `FinishTerminal` |
| in-act finish | a `finish {in-act: 1}` record; does not close/release | `FinishTerminal.IsInAct`, D-372 |
| resolve | `finish-resolved {a, b, how}` | resolve storylet effects, `SceneSelectionContext` |
| wife-return | `content:finish-return`, normally `finishresolve.return`; writes `aftermath {kind:return}` | `ApplyFinishReturnReservation` |
| watcher return | the rendered `conceal.watcher.return` beat and `watcher-returned` | `WatcherReturn`, `ApplyWatcherReturnReservation` |
| `FinishUnresolved` | terminal finish exists but no matching resolve | `SceneSelectionContext.For` |
| `FinishReturnPending` | resolved and wife has not returned, within its eligibility window | `SceneSelectionContext.For` |
| `WatcherReturnPending` | concealed watcher awaits the rendered return | `SceneSelectionContext.For` + `WatcherReturn.AwaitingReturn` |

### Durable encounter identity and frame lifecycle (D-527 Phase 2)

New v2 encounter facts carry the durable `EncounterId`. Selection plans, speech-mode lookup, and the encounter-frame
reader use that identity; numeric scene-number readers remain only for explicitly legacy v1 facts and must ignore v2
facts. Once an encounter is v2, the latest `encounter-frame` for its durable ID is the sole current-location source.
The opening-scene location is not a fallback when a v2 frame is absent: the boundary/orchestrator fail with
`DRAMA-CFG-003`.

At commit, `SceneBoundary` validates v2 open/close/join/leave state with `ActiveEncounterRegistry` before accepting it.
Each committed membership change in a still-open encounter consumes one policy-resolved successor frame, resolved
from the configured `ActBudgetPolicy` cell, appended at the next contiguous `MaterialChangeSeq`; encounter ID and
landed-act count remain stable. A missing, mismatched, non-sequential, or insufficient successor is
`DRAMA-CFG-003`. Membership changes on a terminally closed encounter do not append a successor.

`[code: `StateCommitter.CommitAsync`, `SceneBoundary.Apply`, `ActiveEncounterRegistry.ValidateCommittedState`,
`DramaStepOrchestrator.MaterialChangeFramesFor`, `SceneBudget`]`

**Critical distinction.** `scene-close` is not the same thing as `finish`, and `finish` is not the same thing as
`finish-resolved`, `watcher-returned`, or `aftermath {kind:return}`. A state may legitimately contain an old open-act
record after the terminal finish; the cleanup reservations, not stale prose, decide that chain. `WatcherReturnPending`
is the exception that must not require the open-act ladder: it is evaluated from the terminal finish/resolve/marker
state even after `act-in-progress` has stopped being the active concern.

---

## 3. Encounter start — how a scene and an act open

### 3.1 The pair and the frame

`SceneSelectionContext.For(facts, agents, stepIndex)` chooses the wife and the relevant other man: an open pair first,
otherwise the co-located candidate, otherwise a deterministic pool choice. It then reads:

- `SceneBoundary.PairState` (open/closed, scene number, open-at step, act beats);
- the `scene-close`/finish/intimacy-step on the immediately previous step (the one-beat gap);
- the current encounter epoch (count of committed `scene-open` facts at or before the head);
- the finishes and ladder depth for an open pair;
- the newest terminal HIS finish (for resolve/return);
- `FinishUnresolved`, `FinishReturnPending`, `WatcherReturnPending`;
- the rejection/deferred windows. `[code: `StoryletSelector.cs:161-356`]

For a multi-other-men cast the context also carries `MayPreferActByOther` (the accepted-advance / display-clearing preference per other man, keyed by agent id). The scene-pair `MayPreferAct` is for the chosen pair; a candidate binding exactly one other man is priced against that man's entry, so a second man in her room cannot steal the accepted-advance man's act preference (D-586, 2026-12-26). `[code: `StoryletSelector.SceneSelectionContext.MayPreferActByOther`, `AgentPolicy.MayPreferActFor`]`

`FinishesOfScene`/`NewestFinishOf` are scoped to the pair's current scene. `ResolvedAfter` and `ReturnedAfter` require
the resolve/return at or after the terminal finish. `FinishReturnPending` also has the current three-beat eligibility
window (`head - finish.StepIndex <= 3`); the wife's return storylet has its own independent
`beats_since(fact('finish', ...)) <= 3` precondition. Both are authored/read contracts, not an arbitrary fallback.
[code: `StoryletSelector.cs` `ResolvedAfter`, `ReturnedAfter`, `NewestFinishOf`; `content/drama/Storylet/finishresolve.return.md`]

The selected storylet's bindings are **cast**, not identity. `EncounterPrincipalsForBrief` resolves the wife and the
open-scene other man, not the cast of a husband-only or guest-only world beat. Binding a world beat to the husband
therefore cannot set the wife/other pair's scene to closed/0. `[code:
`DramaStepOrchestrator.cs:4017`, `EncounterPrincipalsForBrief`; regression
`SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget`]

### 3.2 What opens a scene

A scene is not opened by "wishing" an act. The beat's `SceneBrief.OpensScene` is true when no pair scene is open and
the selected storylet's effects contain an `intimacy-step` **or** the storylet is a finish; `OpensEncounter` uses that
same test. `[code: `DramaStepOrchestrator.cs:4062`, `OpensEncounter`]

At commit, `StateCommitter` writes the planned `intimacy-step` only if the rung was earned. `RungEarned.Of` checks the
verified prose and the attempts; `RungOwnedClauses` removes only D-161's injected commitment clauses. A missed
appointment does not veto the rung; an authored act/frame clause still does. `[code:
`DramaStepOrchestrator.cs:1866`, `RungOwnedClauses`; `RungEarnedTests`]

**D-446 advance/response (2026-12-18).** The opening gate is path-aware, not a universal fact gate: `AcceptedAdvanceGate`
accepts an established pair, the latest engine `advance-answered` verdict accept/compromise, a legacy same-step Engine
`asked`+`desire-spoken` pair, or a legacy `display-answered taken`; a latest refuse/defer fails and overrides an older
acceptance. The response itself is engine-side: `AdvanceResponse.Resolve` runs once after selection (formal
`advance:formal` propositions and storylets whose effect writes `displayed`), reads the target's own state and returns
accept/refuse/compromise/defer; the plan carries `AdvanceResponse`, the contract carries the verdict clauses, and the
commit writes the engine fact (plus `desire-spoken` on formal accept, `display-answered` on display accept/refuse,
`advance-refused` with the D-299 approach marker on formal refusal, `secret-meeting` at clock+60 on defer). A
spontaneous band-1 immediate offer is its own offer and is checked against the target's state in the gate
(`opening:response-<verdict>`); higher acts keep their authored state gates as the current-willingness check (D-443).
A compromise withholds the highest eligible act band until an act lands or a newer answer (the lower counter is
selected); when an accepted advance has no eligible act, the pair's route producer is reserved as `plan:needed`
(the 9cc8eeaa route-never-proposed shape). Inspect shows the answer in the panel's "Advance response" section.
`[code: `AdvanceResponse.cs`, `AcceptedAdvanceGate.cs`, `DramaStepOrchestrator.cs` (resolve + commit effects),
`ContractBuilder.cs`; `AdvanceResponseTests` 12/12, `AdvancePlanTests` 4/4]`

**D-527 Phase 3 override (2026-12-22).** The D-446 paragraph above is historical where it describes post-selection
response resolution or a band-1 immediate act shortcut. `AdvanceMatrix` evaluates bound join and act participants
before selection. Join asks only the wife and joining man; a required non-accept response is still committed, and only
acceptance emits `encounter-joined` with the storylet-authored `joinPath`. `CatalogValidator` requires the pinned FactType
for a catalog with join storylets, `PayloadSchemaValidator` rejects missing/invalid paths (`DRAMA-CFG-002`), and
`ActiveEncounterRegistry` rejects committed joins missing the wife/path (`DRAMA-CFG-003`). Every non-initiator in a
bound act, including a bound husband, has an independent response at that act's band. `AcceptedAdvanceGate` handles
accepted formal advances, not per-act consent. Finish permission is resolved separately for the actual finishing man.
The willingness formula, band floors, and deferral interval come only from required persisted
`EngineSettings.advanceResponse` fields; missing values fail configuration validation. `[code: AdvanceMatrix.cs,
AdvanceResponse.cs, CatalogValidator.cs, PayloadSchemaValidator.cs, ActiveEncounterRegistry.cs,
AcceptedAdvanceGate.cs, FinishMoveSelector.cs, FinishSelectionPolicy.cs, EngineSettings.cs, DramaKindDescriptors.cs]`

**D-628 independent route openers (2027-01-02).** Amending D-590: `SceneBoundary` and `DramaStepPlanner.MayOpenEncounter`
open `scene-open` only on (a) `private-room-committed` (`world.commit.a-private-room`), (b) willing `slipped-away`
(`how != 'talk'`, `brief.slip-away*`), (c) a terminal `finish`, or (d) a landed `intimacy-step` while an active
independent positioning beat (`cover.pair.take` active facade `cover` or unclosed `slipped-away {how: 'talk'}`) holds
(`SceneBoundary.HasActiveIndependentRoutePosition`). Standalone `cover.pair.take` (releasable via `cover.pair.leave` or
Stage 3b private relocation) and `brief.slip-away.talk` do **not** open `scene-open` by themselves; willing openers are
gated on destination `RouteReadiness.Evaluate` (`EngineSettings.routes`). `[code: SceneBoundary.cs, RouteReadiness.cs,
StoryletSelector.cs, DramaStepPlanner.cs, DramaStepOrchestrator.cs]`

**D-441/D-442 closed (2026-12-24, D-542).** The universal "accepted offer + meeting plan before any encounter" gate is not the rule. D-441 and D-442 are CLOSED/SUPERSEDED by D-447/D-542; the implemented rule is the path-aware accepted-advance model above: established pair, formal `asked`+`desire-spoken`, display-answered taken (then his own overture), or a band-1 immediate act; a plan is required only for a deferral or a place that cannot host the act. The accepted-advance / encounter-start path is accepted on session `1be74b5d` steps 3-5.

### 3.2A D-508 display-response correction (2026-12-20) - a taken display is not pair acceptance

`display-answered {how: taken}` is the other man's answer to the wife's display, not an accepted advance. It creates a
display-response debt: until a later engine `advance-started {a: other, b: wife, kind: overture|formal, beat}` names his
own `om.flirt`/`om.leading-question`/`om.proposition`, every physical-contact beat fails
`opening:display-response-owed`. `advance-started` records his initiative only; the later act still needs its own
current target-state accept. `DisplayResponseState` is the one display-response reader. `PhysicalContact` classifies
contact from the ladder tag or any top-level/check-outcome `intimacy-step` (including `om.touch`), and `StoryletSelector`
routes that contact through `OpeningGate` without making it a ladder act. `AcceptedAdvanceGate` checks this debt before
the established-pair, formal, act-response, or band-1 immediate shortcut; `HasAccepted` has no display path and
`AdvanceResponse.LatestVerdict` excludes `kind: display` by default. `AgentDirector.ServingAct` (D-294) is deleted:
round exclusions plus `TurnScheduler` are the only cross-agent scheduling path. There is no replacement "act beats
non-act" override. `om.touch` requires `advance-started` and no longer writes `display-answered`; the display-response
exchange owns that fact. `AgentPolicy.MayPreferAct` is the one act-over-second-approach switch: it is true only after
the display-clearing overture or another accepted advance, **within the scene** (D-560, 2026-12-25: the display-clearing
branch is scene-scoped exactly like the accepted advance, so a close resets it); open-act continuation remains its own
preference.
`[code: DisplayResponseState.cs, PhysicalContact.cs, AcceptedAdvanceGate.cs, AgentDirector.cs,
StoryletSelector.cs, AgentPolicy.cs, AdvanceResponse.cs]`

**D-586 per-man act preference (2026-12-26).** In a two-other-man cast the scene pair is the open pair, else the co-located man, else the first agentId; its `MayPreferAct` can be false while another other man has his own accepted advance / display-clearing overture (session `0a09e56f`: scene pair Sam, accepted advance Dean). The context now carries `MayPreferActByOther` (per other man, the same `HasAccepted`/`HasDisplayClearingOvertureSinceClose` test), threaded `DramaStepPlanner` -> `AgentTurnInput` -> `AgentDirector` -> `AgentPolicyInput`; `AgentPolicy.MayPreferActFor` uses the bound man's entry for a candidate with exactly one other-man binding, and the scene-pair flag for group/multi-partner candidates or an unassembled map. Single-other-man sessions are unchanged. `[code: StoryletSelector.cs, DramaStepPlanner.cs, AgentDirector.cs, AgentPolicy.cs; tests: AgentPolicyTests, DisplayResponseSelectionTests, AgentDirectorMultiManTests]`

`SceneBoundary.Apply` runs after effects/presence/perception. It stamps scene-scoped facts and writes `scene-open`
before closing logic. A shared open writes one `EncounterId` and the complete participant set; a later join appends
`encounter-joined` under that same identity, and a partial departure appends `encounter-left` without closing the
remaining participants' encounter. The opening act's `intimacy-step` is what gives the next state an open scene. A
terminal finish that opens a scene in the same beat does not immediately close it (`openedThisStep`). `[code:
`SceneBoundary.cs`, `ActiveEncounterRegistry.cs`; `SceneBoundaryTests`, `ActiveEncounterRegistryTests`]

### 3.3 The open-act record

The open act is a journal record, not a field on the plan:

```text
act-in-progress {a, b, code, what, started, scene}
act-closed      {a, b, code, how: finished|escalated|scene-closed|separated, scene}
```

`ActContinuity.Open(facts, a, b)` is the reader. `what` is the act's own physical identity. The record is written at
commit only if the rung earned, and is closed by finish, escalation, scene-close, or separation. A facade/display alone
does not open an act record. `[code: `ActContinuity.cs:31-224`; `DramaStepOrchestrator.cs:1257`]

### 3.4 Scene close

Pair-scene closure has exactly four reasons, no time-based close:

| reason | trigger |
|---|---|
| separation | the pair are not together |
| satiety | a terminal `finish` in the step, or the scenario's `sceneSatiety` predicate |
| interruption | discovery, a **Public** `near-discovery` with `how: saw`, a clear-sightline room interruption |
| declared | `EndsEncounter`, a pair-scoped `boundary-asserted` / `advance-refused` |

`[code: `SceneBoundary.cs`; `PairNamesTerminalFinish`, `RoomInterruption`, `IsSatiated`]

**D-553 (Covert watcher near-discovery).** Only a fact stated on the shared page can close the pair/group encounter:
`SceneBoundary.SharedPage` requires `FactChannels.Public` before `NearDiscoverySeenAny`/`NearDiscoverySeen` may apply
`how: saw`. A Covert (or Private) watcher near-discovery stays in the journal as the watcher's risk/knowledge, is never
a pair-facing interruption, and its encounter stays open; genuine `discovered`, Public saw near-discovery, room
interruption, separation, satiety and declared closes are unchanged. `[code: SceneBoundary.cs; SceneBoundaryTests
(ANearDiscovery_ClosesOnlyWhenItIsPublicAndRecordsThatTheyWereSeen,
AGroupNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting), EncounterPolicyResolverTests]`

**Do not change one of these without re-reading the others.** `PairNamesTerminalFinish` deliberately ignores in-act
finishes; the watcher/resolve chain depends on the terminal finish remaining distinct (D-372).

**Shared encounter lifecycle (DQ-3/DQ-4/DQ-5).** Shared encounters use `AllActiveMenMustFinish`: a terminal finish
by one man does not close the encounter while another active other man remains unfinished. A refusal or departure
removes only that man from active membership; the shared encounter closes on finish only after every remaining active
other man has a terminal finish. Explicit end and interruption triggers still close it. The closing fact names the
original participant set, while `encounter-left` facts preserve which participants departed. Every join/departure
advances the single shared frame's `seq`; closure writes `act-closed` for every still-open participant pair. Release is
split: each finishing man's arousal/tension release is applied on his terminal finish, while wife/husband encounter-end
release is applied only after close and after every non-departed other man has terminally finished. In-act finishes
neither satisfy the finish rule nor trigger terminal release. `[code: `SceneBoundary.cs`,
`ActiveEncounterRegistry.cs`, `PostCrossing.cs`, `StateCommitter.cs`; `SceneBoundaryTests`,
`ActiveEncounterRegistryTests`, `PostCrossingFactsTests`]`

`[code]` A pair-originated opening that writes additional participants is held as a group immediately, not only
after replay. Its same-step non-policy close carries the same participants and closes acts using the stamped step
facts. Policy-backed opening and retry-path live reachability remain separate acceptance questions.
`[code]` Prologue aspect rewriting preserves contract staging, frame and garment metadata; the orchestrator rejects
a null builder garment list and accepts an empty one.

**Encounter cover release on `scene-close` (`e4c6bf44` Fix 2, 2026-12-24).** When any encounter closes (pair or group,
for satiety, interruption, separation or declared end), `SceneBoundary.ReleaseEncounterCovers` inspects
`ConcealmentState.InForce` over the committed + stamped + step facts and emits an Engine `Private` `cover` release
(`kind: "none"`, `scene`, durable `encounter` when present, `participants` for 3+ agents) for each active `cover`
belonging to the closing encounter/participant set (never watcher `concealed` facts, and never another encounter's
cover opened on the same step). `SceneBoundary.CoverFact` treats a newest `cover(kind: "none")` release as no active
cover so `RoomInterruption` never misreads a released cover on a later uncovered encounter. `[code: SceneBoundary.cs;
SceneBoundaryTests, FacadeCoverTests]`

---

## 4. Scene kind and the effective act budget

### 4.1 Kind is state, re-derived per beat

`ActSituationDerivation.Derive` is exhaustive and ordered:

1. `brief` — a pair `cover` in force OR a live `slipped-away`;
2. `private` — place privacy >= the table's private floor AND no one else visible;
3. `facade` — the husband is visible in the room, **or** the encounter frame is Public+Covered (D-549);
4. `open` — the complement.

The visible-cast reading is intentional: a concealed watcher is not "audience" and does not break the pair's
`PairAlone`. A `slipped-away` is ended by `aftermath {kind:return}` or `returned-composed`, not by a beat that may not
occur. New facts can change the kind mid-scene. `[code: `ActSituationDerivation.cs:110-320`; D-291/D-317/D-360]

**D-549 (2026-12-24)** adds the missing Public+Covered reading to the live derivation: `ActSituationFacts` now
requires `PublicCovered`, read from the encounter frame's `Axes` (Setting Public + Exposure Covered), and `Derive`
returns `Facade` for it after the Brief/Private precedence. The live kind remains the authority for act legality and
contracts (design §2B.3), while the frozen frame owns budget/finish. `SceneBudget` passes the latest frame into
`SceneSituationFacts`; the orchestrator resolves the opening beat's pending frame **before** the live kind/brief and
passes it to the derivation and `BuildSceneBrief`; `BuildSceneBrief` carries the frozen frame's budget/finish in the
plan situation row (open encounter and opening pending frame), and `SceneBriefBuilder` accepts
`EncounterActBudget`/`EncounterSituation` on `OpensScene`. A missing pending frame on an opening beat is
`DRAMA-CFG-003`. The old `Open/0` row is no longer the Public+Covered plan source. `[code: ActSituationDerivation,
DramaStepPlanner.SceneSituationFacts, DramaStepOrchestrator.BuildSceneBrief, SceneBriefBuilder; test:
D142ActSituationTests.APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband,
SceneActBudgetTests.APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed;
journal: session 21984a4b steps 25-26; D-549]`
`[code; test]` `PairAlone` derives concealment from that state's committed facts rather than accepting a separate
override. The visibility/scene-brief filter passed 39/39 after correcting an obsolete act-effect fixture.
The same live-slip rule applies to the brief-family return beat: `brief.return-composed` requires the slip to still be
live (no `aftermath {kind:return}`, no `returned-composed`), so a finish-return that already closed the slip cannot be
followed by a second "she comes back composed" beat; the post-crossing settle is the D-289 pair (`wife.composes`, then
`husband.reads`). D-456.

D-460 (2026-12-18) / D-601 (2026-12-29) adds the **contact** audience and cover-risk legality. In a facade or open
scene the room's authored cover must hide a contact act from every visible audience role — the husband and any visible
other people — within `EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk` (each `CoverZone` carries a
required `DiscoverRisk` 0–100; missing fails `DRAMA-CFG-002`). `RoomGraph.FacadeFamily` (and
`RoomGraph.FacadeFamilyForCode` shared by `SceneBriefBuilder.OpenActFamily` for finish beats) maps kiss/neck/hold
(`1c`/`1d`/`1e`) to `FaceLevelWarmUpFamily` (`faces`/`whole-body`), upper-body acts (`2a` bare-skin, `2d` breast) to
`UpperBodyActFamily` (`upper-body`/`whole-body`, D-601), undress (`2b`), **all grinding** (`1g`/`2e`/`4c`, D-601),
oral (`5a`/`5b`/`6a`, D-535), and non-seated penetrative acts (`6b`/`7a`/`7b`/`8a`–`8e`/`8g`) to `FullBodyActFamily`
(`whole-body`), seated lap penetrative (`8f`) to `penetrative` (`seated-act`/`whole-body`), manual (`3a`/`3b`/`3c`) to
`manual` (`lap`/`lower-body`), and remaining lap warm-ups (`1f`, `2c`) to `WarmUpFamily` (`lap`/`lower-body`/
`standing-grope`). `RoomGraph.ReadFacadeForAudience` requires an occluding sightline from every role vantage, filters
by `maxDiscoverRisk`, prefers lower `DiscoverRisk` on equal occlusion, and honors `pinnedZoneId` (persisted on
`EncounterFrame.CoverZoneId`) so an open facade encounter never silently relocates to a second cover zone.
`ScenePlacement.TryResolve` (`relocation: "covered"`) stays only when the origin room has viable cover
(`RoomGraph.HasViableCoverZone`), else relocates (moving to an empty room naturally derives `Private`, never
`Public+Covered`). `SceneBriefBuilder` resolves `FacadeSightline` on `cover.pair.take`/`frame.cover.take`,
`ContractBuilder.FacadeTakeCoverClause` names the zone on the cover beat, `StateCommitter` stamps real `kind`/`zoneId`
onto `cover`/`cover-change`, and subsequent acts receive `AlreadyAtFacadeCover` (`FacadeCoverClause` stay-in-place +
`ActStaging.FacadeCoverContinuationClause` + cover-compatible upright `ActStaging` with `Standing Close` for `3a`).
Same-room covered facade risk stays live via `facade.near-catch.md` + `DiscoveryObservation` (spatially grounded on
authored `RoomGraph` sightlines) → `AwarenessPass`. `[code: RoomGraph.cs, LocationMap.cs, EncounterAxes.cs,
EncounterFrame.cs, EncounterLegalityEvaluator.cs, SceneBriefBuilder.cs, ActStaging.cs, ContractBuilder.cs,
StateCommitter.cs, DiscoveryObservation.cs; tests: FacadeCoverD601Tests; journal: session 227283c1]`

D-521 (2026-12-20) bridges the room-cover reading to the cover state. When a facade contact act OPENS the encounter, lands, has a `FacadeSightline`, and the pair has no cover in force, `FacadeCover.Effects` writes `cover` (kind = the zone kind, now carried by `RoomSightline.ZoneKind`), `cover-change` (to kind, `how: taken`, the opened scene number), and `set(dyad(wife, other).concealment, 50)` in the same commit. It runs once on the opening beat and does not reclassify the encounter. The facade-only beats (`publicfacade.pretends`, `publicfacade.under-cover`, `facade.almost-seen`, ...) read that state; before D-521 they were blocked while the act was legal. The act still outscores them in `AgentPolicy`; this closes eligibility, not selection. The couch-back room-zone kind is the `sofa` partial cover in `frame-covers`/`FrameBands.CoverLifts`. `[code: RoomGraph.ReadFacade, FacadeCover, DramaStepOrchestrator; journal: session 703f6f21 steps 5-6; D-521]`

D-522 (2026-12-20) fixes the selection half. `AgentPolicy` prices each candidate's base utility (alignment, urgency, feasibility, manager bias), finds the best non-act base, and applies the D-519 open-act/register continuity preference only when the act's base is at least that best non-act base. A genuinely better-aligned act still gets continuity; a better-aligned display, approach or conceal beat is not overridden by it. In session `703f6f21` step 6 the wife's `display.pretends` base was 0.96178 against the open touch's 0.80199; the 1.375 continuity had flipped that to 1.10274 for the touch. This is not a suppression and leaves D-519's act-vs-act/stall preference in place. `[code: AgentPolicy; journal: session 703f6f21 step 6; D-522]`

D-523 (2026-12-21) corrects D-521. The ordinary `cover` fact is the pair's Brief-scene marker: writing it for a facade room cover made `ActSituationDerivation` derive Brief, reset the Facade act count and let the next beat pick a penetrative act (session `449e3573` steps 5-7). The facade cover now carries `scope: 'facade'`; `FacadeCover.IsFacadeScopedCover` and `SceneSituationFacts` ignore that scope for `coverInForce`, while `ConcealmentState` and the facade-only beats still read the cover. Ordinary pair-cover beats write no scope and keep Brief. `[code: FacadeCover, DramaStepOrchestrator.SceneSituationFacts; journal: session 449e3573 steps 5-7; D-523]`

D-540 (2026-12-24, operator report, session `1be74b5d` step 8): the facade-scoped cover is the facade's room cover and must not follow the pair when their committed route leaves the facade for the brief/private place. `SceneBoundary` Stage 3b's `ReleaseFacadeCoverOnRoute` writes a `cover` release (`kind: none`, encounter id) and a `cover-change` (`to: none`, `how: left`, `scope: facade`) for the pair when the active cover is facade-scoped; ordinary pair covers are untouched and the route successor frame is unchanged. Without this, the locationless facade cover keeps hiding the pair from a concealed watcher who has followed them: `WatcherPov.AgentId` cannot return him and the brief acts get the `hidden` frame with no husband position. With the release, the existing D-316 predicate returns the concealed husband, `ContractBuilder` uses the `conceal` frame (W4b) and appends the `WatcherPov` position with the `watch` covert and his private. `[code: SceneBoundary.ReleaseFacadeCoverOnRoute, FacadeCover.LeftHow, WatcherPov; journal: session 1be74b5d steps 5/7/8/12/13; D-540]`

D-526 (2026-12-21): the D-525 watch-stance change was reverted because it had not been requested. **D-534 (2026-12-24, operator, session 9f3b8f38) re-instates it** and supersedes D-461/D-404 for a covered facade: `SceneStance.Hidden` (he is in the room, the cover hides the pair from him; he is not watching), `SituationStance.Of(KnowledgeState, husbandInScene, husbandInTheAct, husbandCanSeePair)` with the perception read from `ConcealmentState.InForce(...).Perceives` in `DramaStepOrchestrator`, `DramaStepPlanner` and `PostEncounterState`, the `hidden` frame (no watcher POV, no `watched` fact), hidden-specific exclusive-pair clauses (the other people present do not see the act), and `SceneBrief.ActKindPhrase("facade")` no longer "whatever happens happens in front of him". The `cover`/`together` contradiction and the `displayWitness` `thrills` knowledge gap remain separate. `[code: ActFrames, ContractBuilder, DramaStepOrchestrator, DramaStepPlanner, PostEncounterState; journal: session 9f3b8f38 steps 5-7/15-17; D-534]`

D-544 (2026-12-24, operator report, session `1be74b5d` step 5): the OPENING facade contact has no committed cover fact yet — `FacadeCover.Effects` writes it in the same commit — so both the contract stance and the planner read only the previous cover state and composed the watch frame in the open room. `FacadeCover.RoomCoverHidesPair` exposes the same room-graph cover the selector/brief use (`SceneBrief` overload for the orchestrator; room/beat/audience overload for the planner), and `husbandCanSeePair` in `DramaStepOrchestrator` and `DramaStepPlanner.StanceForBeat`/`Direct` therefore read it before any committed concealment. On the opening facade contact the stance is `Hidden` and `watcherId` is null (no watch frame/watcher position/`watched`); `ContractBuilder` composes `FacadeCoverClause` beside the `hidden` frame clause when the brief carries a `FacadeSightline` (the D-396 `conceal` replacement is unchanged), and the hidden exclusive-pair clauses apply. `FacadeCover.Effects` is unchanged; no content/pack change. An uncovered facade with no sightline keeps the watch frame. `[code: FacadeCover.RoomCoverHidesPair, DramaStepOrchestrator, DramaStepPlanner.StanceForBeat, ContractBuilder; journal: session 1be74b5d step 5; D-544]`

D-545 (2026-12-24, session `1be74b5d` step 22): a covered facade's hidden frame named the room cover but not the act's location — the cover was the bar while the page left the pair at the card table with Ken. `ContractBuilder.FacadeCoverClause` now makes the covered beat place the pair at the authored cover: the pair are at the cover, the authored `FacadeSightline.ZoneLabel` is where the act happens, and if the last page left them elsewhere in the room the beat puts them behind it before the contact. The clause is a must-include on every rendering position of a covered facade contact (the `hidden` frame and the D-396 `conceal` replacement), so the opening and following hidden beats establish the position at `FacadeSightline.ZoneId` instead of resting the hidden frame on the room-level cover alone. Session `1be74b5d` committed no `at-table`/sub-room place fact, so no watch fallback is selected from state; an uncovered facade (no sightline) keeps the watch frame + husband `WatcherPov`. No state/content/pack change. `[code: ContractBuilder.FacadeCoverClause; test: SceneFrameContentTests.ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone; journal: session 1be74b5d step 22; D-545]`

D-535 (2026-12-24, operator, session 9f3b8f38): the post-`e4c6bf44` fix #4 left `5a`/`5b` oral at `lap`/`lower-body` cover, so the living-room sofa legally hid the mouth acts and the facade looped (`1f -> 5b oral -> finish`, `1g -> 5a oral -> finish`). `RoomGraph.FacadeFamily`/`FacadeFamilyForCode` now map `5a`/`5b`/`6a` to `FullBodyActFamily`; `ProducerForFrame` maps `Facade -> brief.slip-away`; `ApplyLadderOwnsTheOpenAct` preserves the route when a ladder act was excluded by `facade:no-cover`, and `ApplyPrivateRouteReservation` reserves it (`routeOwesCover`). `act.manual.*` stays lap-level. `[code: RoomGraph, StoryletSelector; journal: session 9f3b8f38 steps 5-7/15-17; D-535]`

D-536 (2026-12-24, operator, session 9f3b8f38): the opening encounter frame read `Open/Exposed` (`policy.public.exposed.exhibition`, `CurrentOnly`) while the plan's `brief.actKind` was `facade`, flipping to `Covered/Facade` (`RouteIfNeeded`) only on the next commit. `EncounterAxesDerivation.Derive` passed the raw agent role (`background` for guests) to `RoomGraph.ReadFacadeForAudience`; the room's guest vantages are authored under `guests`. New `EncounterLegalityEvaluator.AudienceVantageRole` is the one mapping used by both `ContactAudienceRoles` and the axes derivation. `[code: EncounterAxes, EncounterLegalityEvaluator; journal: session 9f3b8f38 steps 5/6 and 15/16; D-536]`

D-537 (2026-12-24, operator, session 9f3b8f38): `policy.public.exposed.exhibition` is authored "gated by act `publicContact == Open`" (D-527 handoff 01), but no code read `EncounterExposure.Exposed` outside the axes derivation and frame resolver; the session opened Covered acts under the Exposed frame. `StoryletSelector.ApplyExposedContactGate` excludes encounter acts whose `ActExposure.Contact != PublicContact.Open` when the open frame's `Axes.Exposure == Exposed`, failure `exposure:exposed-contact`; display/approach are untouched. `[code: StoryletSelector, ActExposure; journal: session 9f3b8f38 steps 5/15; D-537]`

D-524 (2026-12-21) makes the touch initiator the active hand. The other-initiated `act.touch.clothed*` variants had copied the wife's symmetric contract, including the "When her palm is on the front of his trousers" endowment clause; session `06c40672` step 5 then wrote her hand on him first, failed the hungry register ("him moving first") and withheld the rung, so the other man's grind opened the scene. The eight variants are now initiator-authoritative: other = his hands on her, no wife palm/endowment, `mustNot` her hand; wife = her hand on him; register variants remain base + suffix. `[content: act.touch.clothed*; journal: session 06c40672 step 5; D-524]`

### 4.2 The effective budget is the frozen encounter frame (D-379/D-379B)

**This section was rewritten by S1 (2026-12-14).** The historical D-227 text (the opportunity window as the primary
budget) is retired; do not re-implement it.

`SceneBudget` resolves, in this order:

1. the open scene's own place from `scene-open.loc` (fallback: the pair's current place for journals predating
   `loc`);
2. the kind from that scene-local state — the LIVE derivation, still the authority for act legality, contracts and
   `ActsLandedInKind` (design §2B.3);
3. the open-act code from `ActContinuity.Open`;
4. the acts landed **under the current kind**, one per distinct act-producing step index;
5. the open encounter's `encounter-frame` fact — the per-kind `BudgetPolicyPacket`'s one persisted selector names one
   `ActBudgetPolicy` matrix cell, whose single `actBudget` and `finishAllowed` are frozen on the frame. The frame is
   resolved once by the OPENING beat (`EncounterFrameResolver`), carried as plan data, and written by the boundary
   beside the `scene-open` it belongs to (the boundary's own scene number). A missing frame on an open encounter is
   `DRAMA-CFG-003`; a missing/ambiguous packet, selector or cell is `DRAMA-CFG-002`. No fallback exists; the D-227
   `OpportunityActBudget(...) ?? situation.ActBudget` line is deleted, not wrapped.
   `[code: DramaStepOrchestrator.SceneBudget; EncounterFrameResolver; ActBudgetPolicyTable; SceneBoundary.FrameFact]`
   The opening session's pin includes `ActBudgetPolicy`, `ActBudgetPolicyPacket`, and the scope-resolved
   `EncounterPolicy` rows (`GenesisCatalogBuilder.LoadAsync` / `BuildPinned`); a non-empty session pin that lacks any
   required kind fails `DRAMA-CFG-001` instead of letting the active catalog replace the session's authority. The empty
   `{}` pin is the test harness's no-pin fixture only.
   `[code: GenesisCatalogBuilder; DramaStepCatalog.RequirePinnedKind; test: DramaGenesisServiceTests.AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed]`

**What counts as acts landed.** `ActsLandedInKind` counts distinct `StepIndex` values with `intimacy-step` facts for
the scene, filtered by the kind recorded on that step's plan. World frames, watcher-only beats, and multiple rung
facts on one step do not spend extra units. The narrative `BeatNumber`/`BeatsInScene` still counts every committed

**What counts as acts landed.** `ActsLandedInKind` counts distinct `StepIndex` values with `intimacy-step` facts for
the scene, filtered by the kind recorded on that step's plan. World frames, watcher-only beats, and multiple rung
facts on one step do not spend extra units. The narrative `BeatNumber`/`BeatsInScene` still counts every committed
beat. `[code: `DramaStepOrchestrator.cs:3193-3256`, `SceneBoundary.PairState`]

### 4.3 `FinishPending`: promotion, not eligibility

`SceneBudget` sets `FinishPending` only when all are true:

- `situation.FinishAllowed`;
- `actBudget > 0`;
- `actsLanded >= actBudget` **or** `ActRungs.IsTop(openActCode)` (`8g`);
- no terminal HIS finish in the open scene.

`[code: `DramaStepOrchestrator.cs:3585-3596`, D-374]

`FinishPending` makes the finish the reserved continuation. It does not make any finish eligible. The finish's own
authored preconditions (the open act's family, willingness, arousal, limits, place) still decide what may happen.
`ApplyFinishReservation` prefers a specific eligible finish over the generic one, then suppresses non-finish
candidates with `finish:reserved`. The move catalog is a separate proof in `FinishMoveSelector`; it is not a substitute
for the storylet's authored eligibility. **D-559 / D-628 non-finish exit:** when `FinishPending` is true, no his-finish
is eligible, no finishable act (`3a`–`6a`) is eligible, and no unused D-284 relocation route is eligible,
`NonFinishSpentBudgetExitNeeded` hands ownership out of `ApplyLadderOwnsTheOpenAct` and `ApplyNonFinishEndReservation`
reserves `encounter.end.without-finish` (`encounter:non-finish-end-reserved`), closing the encounter as `declared`
without triggering `PostEncounterState` so wear-down continues across later encounters. `[code: StoryletSelector.cs,
SceneBoundary.cs; NonFinishEncounterEndTests]`

### 4.4 Budget salience and anti-stacking

D-518 (2026-12-20, session `9dedd982`): `ApplyBudgetAllocation` builds a `BudgetPromotion` record on every open-scene
beat. On a freshly spent budget it calls `ApplyFinishAtBudget`, which scales eligible HIS finishes by:

```text
FinishAtCeilingInterestMultiplier (3) × BudgetFinishBonus (1.5) = 4.5
```

The old every-third-beat escalation reservation is removed: no act is forced and no legal act is excluded by it. The
last-act finishability protection remains a separate pass, as does the terminal `ApplyFinishReservation`, so the
encounter still ends on the man's finish. D-519 restores the D-462/D-476 `OpenActContinuation` (1.25) and
`RegisterContinuation` (1.10) as preferences, not gates: they prevent the open act/tone being re-rolled every beat,
while different acts/tones stay eligible and no start-rung/rung-order rule is restored [code]. D-597 sets
`maxOpenActContinuationBeats = 0`; D-605's attempted same-family exclusion was withdrawn by D-606 (operator: the
correct step-27 storylet is `act.manual.mutual`), so the act menu remains the D-597 soft-preference state [code].

**D-518 test evidence:** focused agent/menu tests **100/100**; affected union **1209 passed, 0 failed, 21 skipped**. [test]

The multiplier applies below the intensity ceiling too (Amendment 1); it is not also applied again by the ceiling
path. The terminal finish is his (`IsHisFinish`, i.e. not `finish-her`); a HER in-act peak is not promoted as the
encounter's end. `[code: `StoryletSelector.cs:3289-3360`, `ApplyFinishAtBudget`, `IsHisFinish`]

**Safe changes:** change how the budget is derived before changing promotion. Never substitute a guessed number for a
missing opportunity/kind/act count; missing required configuration must fail explicitly.

---

## 5. The ladder — a guideline with hard boundaries

### 5.1 Codes and acts

`ActRungs.Order` is `1a..8g` with `4a`, `4b`, `4d` intentionally unused (`NoActCodes`). An act's code comes from its
`intimacy-step` effect. `ActRungs.CeilingOf` clamps a ladder beat to its own code's heat ceiling (a `2a` act cannot be
rendered at rung 4). Finishes have no ceiling. `[code: `ActRungs.cs`]

### 5.2 Legal movement

`LadderPolicy.Deny(candidate, recordedCodes, sceneFinished, isFinish)` has one active path:

- a terminal finish in the scene => `ladder:closed-by-finish`;
- a finish candidate => its own gates decide;
- no code => not a ladder restriction;
- any recorded `8g` => `ladder:at-top`, the ladder's end;
- candidate band below the deepest recorded band => `ladder:down`;
- exact immediate repeat => `ladder:repeat`;
- otherwise legal: same-band lateral movement, any higher band the state admits, and opening anywhere.

`[code: `LadderPolicy.cs:37-117`, D-213/D-226/D-361/D-374]

The ladder is **not** a sequence queue. Same-band positions are lateral variety (oral him/her, lap/behind/bend/prone),
higher bands are state-admitted, and a lower band is the only directional refusal. The immediate repeat guard is the
only remaining exact-code ordering rule below the top.

### 5.3 Ladder ownership while an act is open

`ApplyLadderOwnsTheOpenAct` runs before the watcher catch-up reservations. It exits early when the scene has no open
act or when `FinishUnresolved`/`FinishReturnPending` terminal flags are active; a watcher-return pending is handled
by its own reservation. Otherwise it requires at least one eligible real ladder act with positive salience. While
that is true:

- every eligible real ladder act remains drawable (there is not one secret preselected act);
- `IsLadderBeat` includes the watcher `watch.*` and `conceal.watcher.*` families, so those candidates stay in the
  report at salience 0 (D-364); they are not deleted from diagnostics;
- finishes stay drawable only when `FinishPending`; otherwise they remain in the report at salience 0. The
  finish check runs **before** the general `IsLadderBeat` suppression, because `IsLadderBeat` also matches finishes.
  D-382 (2026-12-15, session `c4d1f1fe` step 10): the old order zeroed a budget-promoted finish first, leaving
  `ApplyFinishReservation`/`ApplyFinishAtBudget` nothing to promote and the lateral acts to loop. Regression:
  `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat`;
- every other candidate is excluded with `encounter:the-open-act-owns-the-beat`.

`IsLadderActReady` is the trigger: it is true for any storylet with an `intimacy-step` code, not for a finish or a
watcher-only beat. The ownership rule therefore cannot be satisfied by a watcher beat alone. The `WatcherReturnPending`
predicate is independent of `OpenActCode`, so the rendered watcher return is not accidentally suppressed by a stale
open-act record after the terminal finish. `[code: `StoryletSelector.cs:1780-1869`, `IsLadderActReady`,
`IsLadderBeat`; `SceneSelectionContext.For`]

`AgentDirector` must only propose candidates that are both `Eligible` and `Salience > 0`. Without that filter the
manager sees a report-eligible but suppressed watcher beat and can pin it. `[code: `AgentDirector` drawable filter;
`AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen`]

### 5.4 There is no world-beat fallback, but there are designed exits

`EnforceOpenEncounterHasAction` fires when an open encounter has no drawable ladder act or finish. It allows:

- a real ladder act or finish with positive salience;
- the reserved D-284 scene-exit route only when that reservation actually reserved it (its own `scene:route-out`
  marker); a loose relocation candidate is not enough;
- the D-315 watch response only when `WatchResponse` is join/confront and `ReservedWatcherBeatOwnsThePool` proves the
  reservation made it the only drawable candidate;
- the D-315 follow only when `ReservedWatcherBeatOwnsThePool` proves its reservation owns the pool — the exact base
  row or one of its `.hunting` / `.ashamed` register variants (D-629);
- terminal cleanup/resolve/return, which the earlier ownership gate leaves to its own reservation path.

A generic watcher/ignore response is not an exit, and a zero-salience watcher family member is not made legal by
being report-eligible. Anything else throws `DRAMA-SEL-002` with `encounter:no-act-or-finish` and the candidate report.
This is a loud signal to repair state, not permission to let a world/social beat consume the encounter beat. `[code:
`StoryletSelector.cs:3785-3875`; `EncounterRouteTests`; `ReservedWatcherBeatOwnsThePool`; D-372, D-364]

The state that previously made the ladder empty is fixed separately: HER in-act climax is not terminal and
`PostCrossing.Release` ignores it, so it cannot drain the pair into a no-act state. `[code: `PostCrossing.cs:254-360`;
D-372]

### 5.5 The start-rung preference (D-379 S3, 2026-12-15; D-390 display-entry guard, 2026-12-16)

**D-390:** the preference scales the ladder acts only. While the agent has a legal `content:display` candidate, the
start-rung multiplier is not applied to that agent's candidates in `AgentPolicy.Propose`; the D-182 own-pleasure
alignment decides the display vs ladder choice. The preference resumes when no display is offered. The selector's
baseline scaling is unchanged — the manager's pick is the law. This prevents the frame's `State`/`Low`/`High`
preference from suppressing the wife's legal display entry (session `8ea8c5b2` step 3: display salience 2129.66 vs
band-1 acts 2095.03, but the 2.5x state boost made the wife propose `act.gaze`; utility 2.03294). [code:
`AgentPolicy.Propose`; journal: 8ea8c5b2 step 3]

The encounter frame's frozen `StartRungMode` (`Any | State | Low | High`) is a **ranking preference on the eligible
acts, never a gate and never a script**. `StartRungRanking` is the ONE place the four modes are interpreted: `Any`
leaves the state weighting alone (factor 1); `State` prefers the deepest band the current eligible pool opens
(`1 + 1.5` on that band, 1 below); `Low` prefers lower bands (`1 + 1.5 * (8 - band)`); `High` prefers higher
state-admitted bands (`1 + 1.5 * (band - 1)`). Every factor is >= 1 and a non-act has no band (factor 1). An undefined
mode is a named `DRAMA-CFG-002`; a fixture/preview with no frame assembled applies no preference. `[code:
`StartRungRanking`, `StoryletSelector.ApplyStartRungPreference`, `AgentPolicy.Propose`, `AgentDirector.Decide`]`

The mode rides `SceneSelectionContext.StartRung`: `SceneBudget` copies it from the frozen frame beside the budget, so
a world beat reads the same frame and never re-resolves the packet; for the beat that may OPEN an encounter (no frame
fact exists yet), `DramaStepOrchestrator.ProspectiveStartRung` resolves the same per-kind packet cell at the current
place and supplies its mode to selection only (the frame is still resolved once and written by the boundary when the
beat actually opens the scene). The selector scales the eligible act's interest/salience; the director policy applies
the same factor to the agent's utility with the state-opened band computed from its drawable pool. `LadderPolicy` is
unchanged: lateral bands and higher state-admitted bands remain legal, the preference cannot admit an ineligible act,
and the Brief budget/finish permission are untouched. The D-382 finish-first ordering still lets a promoted finish own
the spent Brief under `High`. `[code/test]`

Tests: `StartRungPreferenceTests` (6 — `StartRung_Any_State_Low_High_RankTheEligibleBandsDifferently`,
`DirectorPolicy_ReadsTheFramesStartRungPreference`, `Brief_HighStart_PreservesBudgetAndFinish`,
`Private_LowStart_BuildsGradually`, `StartRungMode_DoesNotBypassStateLegality`,
`HighStart_StillReachesTerminalFinish_AndIncludesTheD382Regression`); `S3StartRungFrameTests` (2 —
`WorldBeat_DoesNotReResolveFrameOrStartRung`, `OpeningBeat_ResolvesTheProspectivePacketCellsStartRung`). `[code/test]`

### 5.6 State-aware exposure (D-379 S3; D-385 Slice 2 metadata/gate)

**D-385 (2026-12-15, complete in source/content/tests):** encounter acts now carry authored `exposureTier`/
`publicContact`; `ActExposure` is the sole reader. `ExposurePolicy.RequiredCap` reads the metadata (not the window arm,
ladder code or intensity band) and explicitly returns null for every `display.*`. `ExposureContextReader` resolves the
live place, the environment through the same `SceneBriefBuilder.SelectEnvironment`, clock/traffic, visible occupancy,
`WalkIn` + the existing `Facilities` `"lock"`, concealment/cover, and the open frame. `ExposureRisk` adds the actor leg
(wife willingness + bounded state/other-man + `BelievedPresenceBuilder` proximity and the husband she knows; secret
stance not read; `SituationKnowledge.Open` alone turns the husband term off; `husband-allows` is not Open). Visible
bystander, unlocked `WalkIn` and high traffic are hard ceilings and are never raised by arousal. Missing config,
dimension or place affordance is a named `DRAMA-CFG-002`.

**D-527 Phase 3 override (2026-12-22):** `StoryletSelector.ApplyExposureRequirement` evaluates exposure legality and
route eligibility during candidate evaluation, before the manager pick. A blocked act is excluded and a viable
authored `content:route` producer is promoted in the same selection; there is no post-pick substitution or
`ResolveExposureSelection` path, and `SelectionRequest.RouteExposureBlockedActs` is removed. The complete active
encounter inner circle plus the candidate act's bound participants is passed to `ExposureContextReader`, all-vantage
cover evaluation and candidate route destinations. `ContactAudienceRoles` excludes those participants and includes
visible principal outsiders (using the room's authored `other` vantage when available, otherwise `guests`). The same
selection path retains pair-keyed display-response debt and `DisplayWitness` knowledge semantics. `EncounterManager.Check`
remains live for `AgentDirector` encounter-intent evaluation, not as a post-pick exposure router. Operator-session
acceptance remains open. `[code: ActExposure, ExposureContextReader, ExposureRisk, ExposurePolicy.Evaluate,
ExposureRoutePlanner, StoryletSelector.ApplyExposureRequirement/ContactAudienceRoles/EncounterInnerCircleAgentIds/
ApplyPrivateRouteReservation/ApplySceneExitReservation, AgentDirector, SceneBriefBuilder; tests: ExposureRouteWiringTests,
ExposureStateTests, FacadeCoverCapacityTests, DisplayResponseSelectionTests, DisplayPerceptionDecisionTests]`

The legacy D-379 S3 content arm remains the authored act precondition
(`exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)`) and
`visible_alone` still ignores a concealed watcher. The runtime now reads the metadata, not the arm's code/family shape.
`ActStaging` uses the authored tier for the contact depth and no longer clamps the depth by the place — the live gate
owns the refusal; the place may still shape the 1g/grind staging detail, never the tier. The mechanics neutraliser
`GarmentClauses` remains the wardrobe-text helper (it drops a garment step when the wardrobe records the garment gone)
and does not derive exposure depth; the contract's staged exposure/garment choice comes from `ActStaging`.
Pack `drama-core@1.9.134` (894 entries, hash
`88a5a55e821a93d1219da6f9229ddea3e15f12205c43e2b7b9d81a830bd9ac2f`). `[code/content]`

Tests: `ExposureStateTests` (17, including the D-385 visible-entry-traffic hard ceilings, 8 PM/3 AM, missing place
affordance and missing exposureRisk), `ExposureRiskTests` (4), `ExposureRoutePlannerTests` (8),
`EncounterExposureMetadataTests` (2), `DisplayExposureSeparationTests` (3), `ExposureEditorDescriptorTests` (1).
`DramaStepOrchestratorTests` 12/13 (one pre-existing red); the display/pack filter 106/108 with the two D-383
pre-existing reds; manager/facade/private/route/ignition/brief 141/142 (one pre-existing); exposure/schema/editor 96/96;
`SceneBrief|SceneFrame` 94/94. `[code/test]`

---

## 6. Terminal finish, resolve, and the return chain

### 6.1 HIS terminal finish vs HER in-act finish

`FinishTerminal.IsInAct` reads `in-act != 0`. A HER in-act climax can be recorded and remembered, but it:

- does not close the scene;
- does not set `FinishUnresolved`/`FinishReturnPending` or `WatcherReturnPending`;
- does not apply `PostCrossing.Release`;
- does not release the watcher;
- does not force a resolve/return chain.

`[code: `FinishTerminal.cs`, `SceneBoundary.PairNamesTerminalFinish`, `PostCrossing.Release`,
`WatcherReturn.AwaitingReturn`]

A terminal HIS finish writes `scene-close` (satiety) on the already-open scene. The scene boundary runs after the
finish fact is committed, and the close reason is `satiety`. A finish that opens the scene on the same step stays
open for its own scene. `[code: `SceneBoundary.CloseReason`; `SceneBoundaryTests`]

**Finish staging (D-413).** An inside finish (`Creampie`, `Inside Her`) continues the open act's staging position; it
does not reset to a fresh one. Act plans record `StepPlan.StagingPosition`; the finish reads the open act's plan at its
`act-in-progress` start step (with the old plan's `Staged:` clause as a fallback) and `ContractBuilder` prints a
concrete `Staged:` + stay clause. An off-body landing (face, mouth, body) may need a reposition and the finish writer
stages that move. Tests: `FinishContractDirectnessTests.AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot`;
`FinishStagingInheritanceTests`; `[code: `DramaStepOrchestrator.OpenActStagingHint`, `ContractBuilder`, `ActStaging`]

**Act-compatible staging (D-594).** `ActStaging.Select` admits only explicitly `3a`-hosted position rows for the
manual-on-him act; `FrameBands.Positions` supplies `At His Hip` for bed, floor, seat and bench. An unsupported surface
does not fall through to a family-wide incompatible position. `ContractBuilder` still composes the covered-facade
location clause alongside staging. `[code: ActStaging.Select, FrameBands.Positions, ContractBuilder;
test: ActStagingTests, SceneFrameContentTests.CoveredManualOnHim_KeepsActStagingAndFacadeCoverInTheSameContract;
journal: 1e8c835b step 6]`

**Continuing in the same staging (D-505, session cfaf5d9f step 5).** When an act is already open and the previous
committed page's plan staged the pair in the position this beat selects (`PreviousStagingPosition` equals
`StagingChoice.Position`), `ActStaging.Clauses(..., continuesInStaging: true)` replaces the move-into-staging clause
with `StagingContinuationClause` ("They are already in this staging from the previous page: continue in it and do not
replay the move that took them there."). The old "Get them into it from where the previous page left them: show the small
move..." clause contradicted the `Continue:` clause and made the writer replay the previous page. A different or unknown
previous staging keeps the entry clause. Tests: `ActStagingTests`,
`ContractBuilderTests.Build_AContinuingActInTheSameStaging_ContinuesInIt_InsteadOfAskingForTheMove`,
`FinishStagingInheritanceTests.PreviousStagingPosition_ReadsThePreviousPlansPosition_OrNull`.
`[code: `ActStaging.Clauses`, `ContractBuilder`, `DramaStepOrchestrator.PreviousStagingPosition`]

**Encounter continuity versus act identity (session 1e8c835b step 21).** The open-encounter `Continue:` clause and
`SceneBrief.Render` require continuation from the previous page, not continuation of the same act. The selected act's
`ContinuityClauseBody` or `EscalatedContinuityClauseBody` supplies the act-specific instruction. The verifier still
rejects an actual replay; a brief bridge that immediately advances is not a replay. The affected act, finish, scene
prompt and verifier tests passed 135/135. Resumed session `1e8c835b` step 21 attempt 2 committed a different selected
act with the corrected continuation clause; uninterrupted new-session acceptance remains open. `[code: ContractBuilder.Build,
SceneBrief.Render, VerifierPromptTemplate; test: D142ActSituationTests, SceneFrameContentTests,
VerifierOutputParserTests, DramaVerifierClientTests, DramaScenePromptBuilderTests, FinishContractDirectnessTests]`

### 6.2 Resolve

`FinishUnresolved` means a terminal HIS finish has no later matching `finish-resolved` and no later
`aftermath {kind:return}`. In multi-man casts (`e4c6bf44` Fix 1, 2026-12-24), `SceneSelectionContext.ForCore` inspects
**every** other man (not just GUID-first `others[0]`), strictly prioritizing unresolved finishes over return-pending
finishes before comparing `StepIndex` (deterministic `AgentId` tie-break), and `ApplyFinishResolveReservation` pins
`content:finish-resolve` to `other == request.Scene.OtherAgentId` whenever eligible so a cast-second finisher is never
overwritten by a cast-first partner. Post-finish refractory in `StoryletSelector.OpeningGate` is evaluated per bound
other man via `SceneSelectionContext.NewestFinishOf` (including `other2` on group openings, using concrete
`(wife, targetOther)` co-location) so a finished man enters refractory while a fresh second man stays eligible. For
wife-initiated single-`other` storylets in multi-man casts (`e4c6bf44` Fix 3), `StoryletSelector.EvaluateForEntry` emits
one candidate per eligible partner, `DramaStepPlanner.PlanStep` preserves `PickedPartnerAgentId` on pinned re-selection,
and `AgentDirector` + `AgentPolicy` apply a bounded `[0.96, 1.00]` `PartnerArousal` weighting (preserving D-522 and
D-458, failing fast with `DRAMA-CFG-002` on missing multi-man partner or mixed missing arousal) so the wife naturally
prefers an unspent higher-arousal second man over a freshly released partner. `[code: `StoryletSelector.cs`,
`DramaStepPlanner.cs`, `AgentDirector.cs`, `AgentPolicy.cs`; `StoryletSelectorTests`, `DramaStepPlannerTests`,
`RoleBinderRealGuidTests`, `AgentPolicyTests`]`

Resolve and return are **not** a single fixed storylet id. They are tag-driven reservations over eligible content:
`content:finish-resolve` and `content:finish-return`. The canonical path on the current pack chooses
`finishresolve.return` as the ordinary return, but another eligible return storylet is not forbidden by a hardcoded
id. The lifecycle invariant is the tag and the matching state. [code: `StoryletSelector.cs:3664-3780`,
`ApplyFinishResolveReservation`, `ApplyFinishReturnReservation`]

The watcher stays for the finish and the resolve: `WatcherPov.IsEncounterBeat` recognizes `finish-renderer` and
`content:finish-resolve`, but not `content:finish-return`. `[code: `WatcherPov.cs:143-170`; D-376]

### 6.3 The non-watcher return

`FinishReturnPending` is true when a terminal HIS finish is resolved, the wife has not committed `aftermath
{kind:return}` in the allowed window, and the watcher path is not pending. The selector reserves an eligible
`content:finish-return`; the current canonical `finishresolve.return` writes `aftermath`, moves the wife to the
husband, and stages her return. `[code: `SceneSelectionContext.For`, `ApplyFinishReturnReservation`,
`content/drama/Storylet/finishresolve.return.md`]

The return is the only beat in this chain whose primary agent is the wife after the terminal scene has closed. It
is not a watcher POV. Its contract must not reveal the husband's watching on a watcher path. [code:
`WatcherPov.IsEncounterBeat`; `PrivateDirectives` containment in `ContractBuilder`]

**D-532 fix (2026-12-28).** Three contract-composition corrections on this chain. (1) The return beats' private
thought is no longer a scene must-include: `finishresolve.return` and `brief.return-composed` carry a public-only
contrast clause plus the must-not "her private thought or the finish named in the room's words or dialogue", and the
residue naming lives in the wife's private (`WifeReturnResidueClause`; `brief.return-composed` now reaches it because
the orchestrator's `finishMemory` gate includes the brief return by id, without a `RecentFinishDetail` scene clause).
(2) A mouth landing (`In Mouth Swallow` / `In Mouth No Swallow`) from an open act that is not already her mouth on him
(5b) or both mouths busy (6a) carries `MouthLandingTransitionClause` + `MouthLandingSimultaneityProhibition` so the
writer stages the change in one motion instead of a simultaneous 69. (3) A finish/resolve beat has no rung code, so
the watch frame never composes; the open-watcher position is appended on such a beat whenever a watching husband
(`WatcherAgentId`) is unbound, using the watch frame's clause - a bound husband keeps his own scene position.
[code: `ContractBuilder` (return clause gate, `IsMouthLanding`/`IsHerMouthOnHimAct`/`IsFinishOrResolveBeat`, watcher
append), `DramaStepOrchestrator` finishMemory gate; pack `drama-core@2.0.32`]

**D-630 (2027-01-01).** A scene contract carries public direction only; a prompt never holds data together with an
instruction not to write it. The husband's knowledge (`Secret`/`Mutual`) and watched acts are on his
`PrivateDirectives` only (`Open` knowledge stays in the scene). The return storylets no longer carry private wording or
the "her private thought ..." must-not named in D-532 above, and `SceneContractFor` drops a private clause without
adding a prohibition about it. [code: `ContractBuilder`; pack `drama-core@2.0.53`]

### 6.4 The watcher return (D-378)

`WatcherReturn.AwaitingReturn(facts, husband, wife, stepIndex)` is the one waiting predicate:

1. a terminal HIS finish;
2. a `scene-close` at the same step as that finish;
3. a later `finish-resolved` naming the wife;
4. no later `watcher-returned` for the husband;
5. the husband still concealed at the step.

`SceneSelectionContext.For` additionally requires a believed place (`WatcherReturn.BelievedPlace`, the latest
`seen` by the wife of the husband) to set `WatcherReturnPending`. With no sighting there is no return beat and no
invented destination. `[code: `WatcherReturn.cs:144-205`, `StoryletSelector.cs:281-296`]

While pending, `ApplyWatcherReturnReservation` requires an eligible `content:watcher-return` storylet and excludes
every other candidate with `watcher:return-reserved`. Missing the storylet is a hard `DRAMA-CFG-003`, not a silent
skip. `[code: `StoryletSelector.cs:3624-3663`]

The storylet `conceal.watcher.return` uses `relocation: "believed-place"`. `ScenePlacement.Movements` adds one
husband-only `ToLocation` movement to the believed place; the selector requires only the husband at the scene. The
plan's `ArrivedAgentIds` therefore stages the visible walk. At commit, stage 6a-prelude:

- confirms the marker and the waiting state;
- writes the `concealed {cover:none}` release;
- does not duplicate the plan's move;
- leaves the release state for the wife's return.

`[code: `LocationMap.cs:326-337`, `Movements`; `StoryletSelector.cs:5040-5115`; `StateCommitter.cs:1127-1160`;
`ReturnSettleTests.WatcherReturnPending_ReservesTheRenderedReturn_AndHoldsTheWifeReturn`]

**Important:** "the husband is back before the wife's return" means the rendered return beat has completed first.
A state move without `conceal.watcher.return` is a teleport and is the D-378 regression.

### 6.5 What must remain true

- HER in-act finish cannot open the terminal resolve/return chain.
- HIS terminal finish with no matching resolve stays in the resolve path.
- A resolve cannot start the wife's return before the watcher's rendered return on a watcher path.
- The marker is scoped to the current terminal finish; it cannot suppress a later encounter's return.
- No watcher return without a believed place; no fallback to the hiding place.
- The release is not re-derived from `finish-resolved` alone.

---

## 7. Selection and reservation order — the dependency graph

`[code]` `StoryletSelector.TrySelect` (`StoryletSelector.cs:1457-2037`, verified 2026-12-29) evaluates every candidate
once, then applies a strict ordered pipeline of filters, reservations, coherence passes, and invariants before drawing.
The full pass-by-pass table with act-relevant effects and exact exclusion reasons lives in
[`ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`](ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md) §4.5 — read it before
changing any selection pass.

**Pinned-selection short-circuit (`StoryletSelector.cs:1517-1595`).** `[code]` When `request.PickedStoryletId` is set
(an operator pin or `DramaStepPlanner`'s re-selection of the director's proposal), `TrySelect` evaluates the picked
storylet (requiring catalog presence `DRAMA-CFG-001` and a resolved scene location `DRAMA-SEL-001`), evaluates all
other catalog entries on a scratch tiebreak stream for the journaled report only (D-273), applies `ApplyCrossingBias`
to the whole report (D-610), and returns unconditionally (D-190 / D-191) — **skipping every post-evaluation pass
below**.

**Unpinned pass order (`StoryletSelector.cs:1613-1953`):** `[code]`

1. **Global, exposure, cover, register, shape, consent & bias filters (`:1613-1663`)**:
   - `ApplySilentBeatExclusion` (`silent:no-render`);
   - `ApplyExposureRequirement` — pre-pick exposure legality and `content:route` destination projection across the full
     encounter inner circle via `EncounterLegalityEvaluator.EvaluateExposureAndRoute`, marking surviving routes
     `ServesRouteForBlockedAct = true` (D-527 Phase 3 / I-46);
   - `ApplyDisplayOutOfEncounterExclusion` (`display:act-open`) and `ApplyFrameOutOfEncounterExclusion` (`frame:act-open`);
   - `ApplyEncounterPolicyRules` (`encounter-policy:finish-not-allowed`, `encounter-policy:route-or-block`);
   - `ApplyFacadeCover` — shared-zone cover legality via `EncounterLegalityEvaluator.EvaluateSharedCover`
     (`facade:no-cover`, `contact:no-cover`);
   - `ApplyExposedContactGate` (`exposure:exposed-contact` under Public + Exposed);
   - `ApplyRegisterProgression` (`register:hesitant-superseded`, D-597);
   - `ApplyShapeGate`, `ApplyNearCatchAdjacency` (×1.25), `ApplyConsentFrame`, `ApplyModeBias` (×1.20),
     `ApplyCrossingBias` (×0.35 courtship / ×1.5 direct & invitation; acts untouched).
2. **Themes & chain retirement (`:1672-1677`)**: `ApplyThemes` (ignition) and `RetireThemeChain` (excludes `content:theme`
   chain entries).
3. **Watcher catch-up & response reservations — BEFORE open-act ownership (`:1690-1699`)**:
   - `ApplyWatcherTrailReservation` (`watcher:trail-reserved`, one-shot post-slip catch-up when `WatcherTrailPending`,
     D-397);
   - `ApplyWatcherFollowReservation` (`watcher:follow-reserved`, private-relocation follow while scene is open, D-609);
   - `ApplyWatchResponseReservation` (`watcher:response-reserved`, one-shot `watch.join` / `watch.confront` when
     `WatchResponse` is set, D-315 / D-609).
4. **Open-encounter ladder ownership (`:1703`, def `:2117-2270`)**: `ApplyLadderOwnsTheOpenAct` — fires on an open
   encounter (`IsOpen`, `!FinishUnresolved`, `!FinishReturnPending`, `!FinishPending`, and `OpenActCode` set or
   `ActBudget > 0`, D-590) whenever at least one real ladder act (`ActRungs.CodeOf != null`) is eligible with
   `Salience > 0`. Keeps ladder acts ready, preserves a promoted finish (zeroing unpromoted finishes and watcher-family
   salience to `0`), preserves `content:relocation` when `SceneExitRouteNeeded` (D-284 / D-386) or
   `CoverBlockedEscalationNeeded` (D-535), preserves `content:concealment` / `agenda:conceal` beats (D-580), and
   excludes every other candidate with `encounter:the-open-act-owns-the-beat`.
5. **Finish & aftermath reservations (`:1705-1709`)**:
   - `ApplyFinishReservation` (`finish:reserved-for-the-encounter`; a specific finish beats `content:finish-generic`);
   - `ApplyFinishResolveReservation` (`finish:resolve-reserved`);
   - `ApplyWatcherReturnReservation` (`watcher:return-reserved`; missing eligible `content:watcher-return` throws
     `DRAMA-CFG-003`);
   - `ApplyFinishReturnReservation` (`finish:return-reserved`);
   - `ApplyReturnSettleReservation` (`return:settle-reserved`; no-op during `EncounterPhase.PostEncounter`, where
     `ApplyPostEncounterPhase` owns composure ordering, D-466).
6. **Open-frame private route & D-284 scene-exit reservations (`:1720-1727`)**:
   - `ApplyPrivateRouteReservation` (`route:private-reserved` / `route:completed`, D-379 S2 / D-535; see §7.2);
   - `ApplySceneExitReservation` (`scene:route-out`, D-284 — when `FinishPending` and no eligible his-finish or
     finishable act can end the encounter, reserves an eligible `content:relocation` via `RouteIndexViaPlanner` →
     `ExposureRoutePlanner.Plan`).
7. **Thread, post-encounter window, theme reservation, finishable-last-act, continuity & budget promotion
   (`:1733-1820`)**:
   - `ApplyThread` (`thread:<live kind>`);
   - `ApplyPostEncounterPhase` (D-466 — serializes composure → regular life/world → realization and blocks new
     approaches during `PostEncounter`);
   - `ApplyThemeActReservation`;
   - `ApplyFinishableLastAct` (`budget:must-end-finishable`);
   - inline scene-continuity stand-down (`:1773-1814`, `scene-continuity`; triggers on `IsEscalation` in pre-scene,
     `IsSexAct` while open);
   - `ApplyBudgetAllocation` (D-518 — records `BudgetPromotion` and promotes already-eligible his-finishes at budget
     ×4.5 or ceiling ×3; forces/excludes no acts — the old every-third-beat escalation share is retired).
8. **Pacing & coverage coherence passes (`:1826-1841`)**: `ApplyAlternation` (`alternation:<kind>`),
   `ApplyHusbandRotation` (`husband:due`), `ApplyRecentRepeatExclusion` (`repeat:recent`), `ApplyStatedIntention`
   (`intention:due`). All four align with `IsOpenEncounterActionCandidate` (D-590f / D-600) — including a husband
   seam move at S2/S3 (R2-03) — so an open encounter is never emptied into `DRAMA-SEL-002`.
9. **Route readiness, variety damping, finish variation, arrival, late reservations & non-finish exits (`:1749-1915`)**:
   - `ApplyRouteOpenerPreEncounterGate` + `ApplyRouteReadinessGate` (D-598 / D-628 — run **ahead** of
     `ApplyPrivateRouteReservation` at `:1749-1750`: while closed, `ApplyRouteOpenerPreEncounterGate` excludes routes on
     unpaid display debt `route:display-response-owed`, missing Engine pre-encounter move `route:pre-encounter-required`
     on non-talk routes, and `< EngineSettings.routes.minPartyBeatsBeforeWillingRoute` `route:min-beats-unmet` on
     willing `brief.slip-away*` / `world.commit.a-private-room`; `ApplyRouteReadinessGate` evaluates destination
     `RouteReadiness.Evaluate` on closed scenes and open non-`Private` frames, excluding unready willing routes with
     `route:not-willing-for-encounter`);
   - `ApplyRouteVarietyDamping` (D-628 Q5 — replaces retired D-588 `ApplyCoverStarterReservation`: single-pass
     `recentRouteOpenerDamping` `0.5x` multiplier across `"cover"`, `"slip"`, `"talk-slip"`, and `"private-room"` via
     `LatestRouteOpenerFamily`, never reserving or displacing warm-up beats);
   - `ApplyFinishVariation`;
   - `ApplyArrivalReservation` (`arrival:reserved`);
   - `ApplyAdvanceCompromiseCeiling` (D-446 — while a compromise is pending for a pair, withholds the highest eligible
     act band as `advance:compromise-ceiling:<otherId>`);
   - `ApplyPlanNeededReservation` (D-446 / D-516 / D-628 P1 — in pre-scene with an accepted advance and no unpaid
     display debt, no eligible escalation act, and an eligible character-initiated relocation route excluding
     `brief.slip-away.talk`, reserves the highest-salience willing route — including `world.commit.a-private-room` — as
     `plan:needed`);
   - `ApplyNonFinishEndReservation` (D-559 / D-625 / D-628 Q7 — runs right before `report` construction when
     `EngineSettings.routes.nonFinishEndEnabled` is true: reserves `encounter.end.without-finish` on spent-budget
     warm-up loops or `encounter.end.step-back` on 0-act open encounters with no eligible action or transition owner,
     and excludes `content:encounter-end` with `encounter:active-progression-available` whenever valid acts or
     transition owners own the beat; D-590f `ApplyClosedPairRouteReservation` is retired).
10. **Open-encounter action invariant (`:1918`, def `:5710-5855`)**: `EnforceOpenEncounterHasAction` — on an unpinned
    open encounter with the pair together (`!FinishUnresolved`, `!FinishReturnPending`, and `OpenActCode` set or
    `ActBudget > 0`), throws `DRAMA-SEL-002` (`encounter:no-act-or-finish`) unless at least one eligible `Salience > 0`
    candidate satisfies `IsOpenEncounterActionCandidate` **or** one of eight designed transitions owns the pool:
    D-284 scene-exit relocation (`FinishPending`), D-379 S2 frame route producer (`ProducersForFrame`), D-315
    `watch.join`/`watch.confront` (`watcher:response-reserved`), D-315/D-609 `conceal.watcher.follow` family (base,
    `.hunting`, `.ashamed`; `watcher:follow-reserved`; D-629), D-397 `conceal.watcher.trail` (`watcher:trail-reserved`),
    D-621 `ReservedInterruptEventOwnsThePool` (the oblivious interrupt), D-621 `SeamHusbandMoveOwnsThePool` (a won
    S2/S3 husband seam move, R2-03), or D-628 `NonFinishEndOwnsThePool` (`encounter:non-finish-end-reserved`). A pinned
    initiator alone (`PickedInitiatorAgentId`) does **not** exempt this check (D-590).
11. **Selectable dedup & weighted draw (`:1894-1953`)**: keeps only `Eligible && Salience > 0`, deduplicated to the
    best evaluation per storylet id (highest `Salience`, tie-broken by `CompareEvaluationPoolCastOrder`), then runs the
    seeded weighted draw on `director.select`.

`[code: StoryletSelector.cs:1457-2037]`

### 7.1 Why order matters

- **Watcher trail, follow, and `join`/`confront` response reservations run *before* open-act ownership** (D-397,
  D-609): the post-slip trail must catch up before the pair's act runs in the new room, the private-relocation follow
  must own the beat immediately after the pair leaves (its storylet preconditions require an open scene so it cannot
  re-fire after finish/resolve/return), and an active `join`/`confront` response changes the scene ahead of the ladder.
- **Open-act ownership preserves D-284 and D-535 relocation routes** (`SceneExitRouteNeeded`,
  `CoverBlockedEscalationNeeded`) and `content:concealment` / `agenda:conceal` beats (D-580); otherwise it excludes
  the very routes the later passes need to reserve (D-386).
- **Finish / resolve / watcher-return / wife-return / settle reservations run *before* thread, post-encounter, theme,
  and continuity passes**, or those passes exclude the only legal aftermath.
- **`ApplyWatcherReturnReservation` runs *before* `ApplyFinishReturnReservation`** so the husband's rendered return
  always completes before the wife returns.
- **`ApplyPostEncounterPhase` runs *after* `ApplyThread`** (so the realization can resolve a live conceal thread) and
  ***before* `ApplyThemeActReservation` and continuity/approach passes** (so a new approach cannot claim a
  post-encounter beat).
- **Pre-encounter & open-frame route gates run *before* `ApplyPrivateRouteReservation`**: `ApplyRouteOpenerPreEncounterGate`
  (D-598/D-628) and `ApplyRouteReadinessGate` (D-628) run ahead of `ApplyPrivateRouteReservation` so an unready willing
  route is marked `route:not-willing-for-encounter` before any route reservation (`ApplyPrivateRouteReservation`,
  `ApplySceneExitReservation`, `ApplyPlanNeededReservation`) can pick it. Soft 4-family variety damping
  (`ApplyRouteVarietyDamping`) and `ApplyNonFinishEndReservation` run before `report` construction and
  `EnforceOpenEncounterHasAction` (retired: `ApplyCoverStarterReservation` and `ApplyClosedPairRouteReservation`).
- **`EnforceOpenEncounterHasAction` runs *after* every reservation and coherence pass** so it sees both surviving
  actions and any reserved transition (D-284, D-379 S2, watcher trail/follow/response, interrupt, S2/S3 seam, or D-628
  non-finish end).
- **The manager (`AgentDirector.Decide`) must read the same drawable set (`Eligible && Salience > 0`)**, never the full
  eligibility report (unpromoted finishes and watcher beats zeroed to `Salience == 0` by open-act ownership stay in the
  report for diagnostics, not as manager candidates).

Any change to a pass must include a test for every consumer family of the shared predicate it touches.

### 7.2 The private route once (D-379 S2, D-535, D-628, I-59)

**D-628 independent route architecture (landed 2027-01-02, `drama-core@2.0.54`).** `cover.pair.take` (with standalone
`cover.pair.leave`), `brief.slip-away.talk` / willing `brief.slip-away*`, and `world.commit.a-private-room` are
independent route beats: standalone cover and talk slip do not force `scene-open`, willing routes are gated by
`RouteReadiness.Evaluate` (`EngineSettings.routes`) with live admitted-act families injected into wife
`PrivateDirectives` only, and open non-`Private` encounters chain cleanly via `ProducersForFrame` (releasing active
facade cover in `SceneBoundary` Stage 3b). See
[D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md](D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md).
`[code; content; test; docs]`

The open encounter's frame owns open-scene escalation routing: its `locationPolicy` / `routeRequired` /
`routeCompletedAtStep` are the ONE trigger source, read from `SceneSelectionContext.Frame` (`SceneBudget` carries the
frame it already read).

- **Producers per kind (`ProducersForFrame`, `StoryletSelector.cs:5378`)** `[code]`:
  - `Facade` → `["brief.slip-away", "world.commit.a-private-room"]` (D-535 / D-628: cover → slip or private room when
    room cover blocks escalation; `IsFrameRouteProducer` explicitly excludes `brief.slip-away.talk`);
  - `Brief` → `["brief.slip-away", "world.commit.a-private-room"]` (`RouteIfNeeded` — optional on the policy branch;
    reserved only on the stuck branch, excluding `brief.slip-away.talk`);
  - `Private` → `["world.commit.a-private-room"]` (`RouteRequired` on `policy.private.long.*`; `RouteIfNeeded` on
    `policy.private.brief.*` and `policy.private.some.*`);
  - `CurrentOnly` / any other kind → `[]` (never reserves a route).
- **Three named branches (`ApplyPrivateRouteReservation`, `StoryletSelector.cs:4939-5100`)** `[code]`:
  1. *Policy branch* (`routeOwesPolicy`) — `frame.RouteRequired` and the pair's current place (`PairPlace`, wife's
     location) has `Privacy < frame.PrivacyFloor`;
  2. *Stuck branch* (`routeOwesStuck`) — scene is open, no finish/resolve/return/watcher-return is pending, and NO real
     ladder act (`IsLadderActReady`) is eligible with `Salience > 0`;
  3. *Cover-blocked escalation branch* (`routeOwesCover`, D-535) — `frame.SituationKind == ActSituationKind.Facade`,
     scene is open with no finish/resolve/return/watcher-return pending, and at least one real ladder act failed
     `facade:no-cover`.
  Selection runs through `RouteIndexViaPlanner` → `ExposureRoutePlanner.Plan` (highest-salience eligible matching
  producer wins). The producer must already be eligible: the pass never promotes an ineligible producer and never
  substitutes another route. Exclusions: `route:private-reserved` when the route takes the beat, and `route:completed`
  once `frame.RouteCompletedAtStep is not null` — which excludes every `IsEncounterRelocation` and
  `StoryletRelocations.IsPrivatePolicy` candidate unconditionally (`SceneExitRouteNeeded` at `:5412` also returns
  `false` when `RouteCompletedAtStep` is set, matching `SceneBoundary.ValidateRouteRequest`, so a completed frame never
  routes again).
- **The frame write (`SceneBoundary.cs`)** `[code]`: the plan journals `RouteRelocation` / `RouteApplied`
  (`DramaStepOrchestrator.cs:1414-1419`, `:1953-1954`). At commit, `SceneBoundary.ValidateRouteRequest` (`:2258-2285`)
  enforces private-policy validity (`DRAMA-CFG-002`), durable encounter identity (`DRAMA-CFG-003`), and single-route
  enforcement (`DRAMA-CFG-003`). Stage 3b (`:781-860`) releases the facade room cover (`ReleaseFacadeCoverOnRoute`,
  D-540 — so a following concealed watcher can see the pair in the routed room) and writes the legacy
  `frame.Routed(...)` successor when `PolicyContext is null`; on the live D-527 `PolicyContext` path, `OpeningFrame`
  (`:2249-2256`) and `AppendPolicySuccessorFrames` (`:2204-2246`) stamp `successor.Routed(SceneLocationId, StepIndex)`
  onto the committed `encounter-frame`. A refused or suppressed route writes nothing; a routeless open scene is
  `DRAMA-CFG-003`.
- **Concealed vs visible occupancy (D-379 S2b, V1)** `[code]`: `AffairContext.HusbandVisible` (from
  `ConcealmentState.InForce`) feeds route ranking (`AffairPlacement.cs`); a concealed husband is not an occupant of
  the room he hides in, a visible husband still blocks it (D-179), and all-visible-occupied answers "nowhere" with
  `presence:scene`. The hidden co-located husband keeps the co-present risk factor (`1.25`) and the scoring reason
  names the treatment.
- **Content** `[content]`: the acts carry no relocation any more (the route is the producers' beat); the undress gate
  reads the place (privacy/cover/being alone), never a bare `slipped-away` fact. Live route policies are authored in
  `content/drama/EncounterPolicy/policy.*.md` (`content/drama/ActBudgetPolicy/*` is dormant).

**I-59 (2026-12-22).** `[code]` A private relocation before an encounter opens remains ordinary committed movement, not
an encounter policy route. `DramaStepOrchestrator` records route metadata only when
`sceneBrief.SceneOpens || sceneContext?.IsOpen == true` (`DramaStepOrchestrator.cs:1414-1419`); it does not infer
that state from an id. `SceneBoundary.ValidateRouteRequest` still fails `DRAMA-CFG-003` for a policy-backed route
without a durable encounter id and for a repeated route. The pre-encounter and open-route orchestrator regressions and
`EncounterPolicyResolverTests.PolicyBackedRoute_WithoutDurableEncounterId_FailsExplicitly` passed in the 62-test
focused run. Live-session acceptance is pending.

**D-386 / D-535 open-act route preservation.** `[code]` Session `64fcc280` looped `act.gaze`/`act.grind.through-cloth`
in a spent `facade` budget because `ApplyLadderOwnsTheOpenAct` marked the `content:relocation` route producers
`encounter:the-open-act-owns-the-beat` before D-284 could reserve (`[journal: 64fcc280 step 19 EligibilityJson]`).
`SceneExitRouteNeeded` (`StoryletSelector.cs:5405`) and `CoverBlockedEscalationNeeded` (`:5365`) are shared with
`ApplyLadderOwnsTheOpenAct` so relocation producers survive when either route is needed.

`[code: StoryletSelector.ApplyPrivateRouteReservation, StoryletSelector.ProducerForFrame, StoryletSelector.SceneExitRouteNeeded, StoryletSelector.CoverBlockedEscalationNeeded, EncounterFrame.Routed, SceneBoundary.ValidateRouteRequest, SceneBoundary.AppendPolicySuccessorFrames, AffairPlacement.OccupiedByHusband, content/drama/EncounterPolicy/policy.*.md]`

### 7.3 Agent-directed selection, pre-pick exposure legality, and display separation

**Step planning & director pinning (`DramaStepPlanner.PlanStep`, `DramaStepPlanner.cs:287-415`).** `[code]`

- `PlanStep` runs `StoryletSelector.TrySelect` once to produce the baseline pool, then **bypasses `AgentDirector`**
  (returning the selector's draw directly) when `!input.AgentDirected`, `outcome.Result is null`,
  `request.PickedStoryletId is not null`, `IsOpeningArrival` (`StepIndex <= 2` with tag `content:arrival`), or
  `IsReservedBeat` (`cover.pair.take`, D-590 `route:reserved-after-close` route, `content:finish-resolve`,
  `content:finish-return`, or `PostEncounter` realization/return-settle/world beats; `DramaStepPlanner.cs:951-983`).
- Otherwise `Direct` (`:606-778`) calls `AgentDirector.Decide` (`AgentDirector.cs:105-343`), which reads only
  `Eligible && Salience > 0`, filters by the D-260 consumed-display-family set, the D-466 `OtherManAway` gate, and
  `EncounterLegalityEvaluator.EvaluateIntentMatch` (preserving `ServesRouteForBlockedAct`), runs `AgentPolicy.Propose`
  per initiator, and schedules the winner via `TurnScheduler.Next` (resetting the round when all proposers already
  acted, D-195).
- If `turn.Proposal is null` with blocked candidates or `turn.Verdict is { Allowed: false }`, `PlanStep` re-selects
  via `StoryletSelector.Select` with `ExcludedStoryletIds`.
- When the winning proposal differs from the initial draw, `PlanStep` pins it through `StoryletSelector.TrySelect`
  (`PickedStoryletId`, `PickedInitiatorAgentId`, `PickedPartnerAgentId`). If the pin does not resolve to the exact
  storylet and bindings, `PlanStep` throws `DRAMA-SEL-001` and never substitutes the baseline.

**Pre-pick exposure legality & retired paths (D-385, D-527 Phase 3 / I-46).** `[code]`

- Exposure legality and `content:route` destination projection run **pre-pick** inside
  `StoryletSelector.ApplyExposureRequirement` via `EncounterLegalityEvaluator.EvaluateExposureAndRoute`
  (`EncounterLegalityEvaluator.cs:154-275`), and shared-zone cover runs pre-pick in `ApplyFacadeCover` via
  `EncounterLegalityEvaluator.EvaluateSharedCover` (`:281-346`). `AgentDirector` therefore sees only pre-pick legal
  acts and promoted routes; there is no post-pick exposure substitution or second selector.
- `ExposureRoutePlanner.Plan` (`ExposureRoutePlanner.cs:34-108`) owns the shared route decision for
  `ApplyPrivateRouteReservation` and `ApplySceneExitReservation` (via `StoryletSelector.RouteIndexViaPlanner`).
- **Retired (do not cite or resurrect):** `DramaStepOrchestrator.AgentDirectedSelection`, post-pick
  `DramaStepOrchestrator.ResolveExposureSelection` / `RouteExposureBlockedActs`, `EncounterManager.Check`
  (`EncounterManager` now holds only legacy journal label constants), and D-189 soft-unmet substitution
  (`RoutingCandidateOrNull`, `IsRoutingBeat`, `NoUndressBand`, `SoftPrivacy`, `SoftCast`, and universal `alone`).

**Verified fail-fast contracts (`[code]`):**

- `ExposureRoutePlanner.Plan` and `EncounterLegalityEvaluator.EvaluateCandidate` (called by
  `StoryletSelector.ApplyExposureRequirement`) require a blocked exposure gate's failure reason; a missing or blank
  reason fails `DRAMA-CFG-002` rather than being synthesized or replaced.
- `EncounterIdJsonConverter` (`EncounterIdentity.cs:71`) preserves the committed plan's
  `{"value":"enc:<step>:<scene>"}` shape and reads the identity via `EncounterId.Parse`. `EncounterIdentityTests` and
  the plan-reading consumer tests cover the round trip; the retry parser test exercises that parser directly, not a
  complete retry.
- `ExposureContextReader.Read` (`ExposureContext.cs:41`) always resolves the scenario environment through
  `SceneBriefBuilder.SelectEnvironment`; `ExposurePolicy` and scene-brief construction use that same source.
- `RoomGraph.Describe` (`RoomGraph.cs:685`) requires each authored sightline endpoint to resolve to its configured
  vantage or zone and raises `DRAMA-CFG-002` for an invalid reference. Absence of a sightline still does not establish
  blocked cover.
- `AgentDirector.Decide` (`AgentDirector.cs:193-199`) applies the D-260 consumed-family check only when the storylet
  names a display family; absence is not converted into an empty family.

**Display separation & witness seam.** `[code]` A display is not an encounter exposure act and never enters
`ExposurePolicy` or the encounter route; its own witness/risk/audience seam is
`DisplayWitness` / `DisplayRisk` / `DisplayAudience` (outside this reference's encounter exposure contract).
- **D-449 (2026-12-18, session `c0b256e1` step 3):** the display's witness is the husband's observation of the wife's
  offer to the other man. A display row tagged `display:knowledge-knows-she-does-not` renders the husband as the
  observer: he sees and knows, she does not learn, and the display is never directed at him (`DisplayWitness.Resolve`
  — `sees=true`/`knows`; the contract's must-not forbids telling or her behaving as though she knows). The storylet's
  `stopCondition` may close on the other man's brief answer to the display. Both plain entry displays (`display.kneel`
  and, D-502, `display.reach-up`) carry this observer tag; the reach-up stop closes on his brief answer (a look, a
  lifted glass, a shift in how he watches, a step away) and forbids any exchange beyond it, a bottle handover, or a
  new arrival.
- **D-515 (2026-12-20, session `9d5555aa` step 8):** `display.pretends` is one of the three knowledge rows (the husband
  is present, and the witness seam resolves `sees`/`knows`/`pretends`), and the display itself is the wife's offer to
  the other man (the room is only the deniable surface); the stop allows his brief answer, and the husband stays in the
  room per D-338 principal movement gating.

`[code: DramaStepPlanner.PlanStep, DramaStepPlanner.IsReservedBeat, AgentDirector.Decide, EncounterLegalityEvaluator, ExposureRoutePlanner.Plan, DisplayWitness.Resolve; DRAMA-ENGINE-INTENT.md]`

---

## 8. The render pipeline — from plan to page to next state

### 8.1 One shared scene, then positions

The orchestrator builds a `StepPlan`, `SceneBrief`, `BeatContract` per position, and `ActorView` per agent. The scene
render is the only writer of the public channel; each position writes its private/covert channels. The scene is
inserted into `sceneSoFar` before position renders, so positions answer the page the reader got. `[code:
`DramaStepOrchestrator`, `RepairLoop`, `DramaScenePromptBuilder`, `DramaPromptBuilder`; D-369]

D-179: ordinary Scene position prompts do not receive the shared must-include list (it can carry other characters'
directions). D-378 adds `BeatContract.PrivateDirectives`: actor-owned instructions that do reach the actor prompt
without re-opening the D-179 leak. The returning husband gets knowledge/watched acts/finish recall/pretence this way.
`[code: `PlanRecords.cs` `BeatContract`, `ContractBuilder.cs`, `DramaPromptBuilder.cs`; tests
`Build_PositionPrompt_RendersPrivateDirectives_WithoutTheSharedSceneMustInclude`]

Channels:

| channel | purpose | who writes |
|---|---|---|
| public | the reader's shared scene; position public is discarded | scene render |
| private | only this character's interior | each position |
| covert | a hidden action/view | each position, watcher family/POV |

`IncludeMustInclude` is true for Watcher/WatcherPov positions because their must-includes are their own instruction.
`[code: `DramaStepOrchestrator` prompt construction; D-316]

**Render-envelope guard (D-529, 2026-12-24).** A render's channels end on one closing tag: the scene on its public tag,
a position on its private tag. `DramaRenderClient` appends a final `FORMAT CHECK` after any `SCENE SO FAR` block and
sends the provider stop sequence for that closing tag; because OpenAI-compatible providers omit the matched stop text
from the returned content, it restores the closing tag before `ChannelParser`. This is a format guard only: the prompt
contract, sampling and reasoning tier are unchanged, and a response that never opened the expected tag still fails by
name. `[code: `DramaRenderClient`; tests `DramaRenderClientFormatEnvelopeTests`,
`CompletionClientThinkingSuppressionTests`]

`[code]` `DramaStepOrchestrator.ResolveWatcherPositions` resolves open and concealed watcher control independently
from `SessionSettings.AgentControl`, the source also used for bound positions. Missing cast members or missing/invalid
controls fail `DRAMA-CFG-002`. A concealed operator-controlled watcher has no POV position (D-J); concealed POV takes
precedence over the open position when both name the same watcher. `ContractBuilder` requires the supplied control.

### 8.2 The watcher's sightline is not the shared scene

The shared scene is event continuity, never sensory evidence for a concealed watcher. `WatcherPov` requires:

- the cast husband;
- he is concealed;
- he is at the scene location;
- the beat is an encounter beat (intimacy-step/finish payload, `finish-renderer`, or `content:finish-resolve`);
- he is not already a rendering role;
- he perceives at least one bound participant.

`[code: `WatcherPov.cs`]

For the Scene-kind `conceal.watcher.*` beats, the hidden vantage block and the verifier's `perceivedContext` are keyed
by `ViewSummary`, not position kind. The prompt explicitly says the shared page is continuity only; shared close-up
sensory detail must not be imported into his covert. The 180–340 covert target is not a licence to see more. `[code:
`DramaPromptBuilder`, `RepairLoop`, D-370/D-375] `content:finish-return` is deliberately excluded: she returns after
he has gone (D-376).

D-417 (2026-12-17, session `83105d9b` steps 8-10): for the appended `WatcherPov` position the cover is now **first
person** (both `<covert>` and `<private>`) and the must-include order is **sight, vantage limit, speech, private
landing**. The sight clause starts with what he sees of the act and includes the finish on a finish beat; the vantage
is the limit, not the lead; the hidden-cost clause moved into the private. The Scene-kind conceal family also gets the
first-person `WatcherCoverRule`; its beat remains the hide. The position prompt carries `WatcherCoverRule` (contracts
with the watcher cover target + `watch`), which overrides the generic "a position must not retell the scene" line for
this cover. The verifier's `WATCHER COVER` exception judges the sight clause on the watcher's covert and reports a
hiding-place-only or third-person cover as `mustIncludeMissing`. `[code: ContractBuilder.WatcherPovPosition, DramaPromptBuilder.WatcherCoverRule, VerifierPromptTemplate]`

### 8.3 Verification and repair

`RepairLoop` parses channels first (`ChannelParser`), runs deterministic checks, and only then calls the model
verifier. A model `format` verdict on already-parsed channels is discarded; a real parse failure remains
`DRAMA-FMT-001` with no model call. `[code: `RepairLoop.cs`, D-371]
`ChannelParser` reports text outside tags once per render rather than once per character; it still rejects the render
and retains other error kinds. This keeps deterministic-verifier and repair feedback bounded for that diagnostic.
`[code: ChannelParser.Parse, DeterministicVerifier.Verify; journal: 2c26209c step 3 attempt 1]`

The D-462 terminal-finish selection gate does not extract a candidate's unused scalar act code. It continues to reject
after a terminal finish, without selecting a code for multi-participant acts. The separate group-code semantics remain
open. `[code: StoryletSelector.LadderGate, LadderPolicy.Deny; journal: 2c26209c after step 5]`

The verifier checks channel shape, word bands, must-includes, must-nots, boundaries, co-presence and perception.
Style deviations may be accepted with deviation; hard failures reject. A word-band miss is a deviation and never
spends a repair or rejects, regardless of the configured Style/Tempo action (D-059/D-068, D-587). The REWIND check
reports only the previous moment played out again; a brief bridge that recalls the previous page's closing and then
immediately advances is a continuation, not a restart. A scene that comes back as untagged prose is
recovered only on the exact CH-001/CH-004-with-no-`<` path; a malformed/tagged scene reply is not recovered as prose.
It is the scene's own Format failure: the loop repairs the scene with the parser error and the raw draft, does not
render positions blind against a missing scene, and after the budget rejects `DRAMA-FMT-001` (session 2df0e606 step
17: a `<p>`-wrapped scene was silently `scene:null`, and the position placeholders were judged as the beat). `[code:
`RepairLoop.SceneRender`, `SceneFormatViolation`, `UntaggedSceneText`; D-369, D-538]

The location check judges the page's opening place, not the first place word: a background/modifier mention (`the deck
light`, `the kitchen doorway`, `the party in the living room`, `the light from the deck`, `from/through/across the deck`)
is not the opening place; the plan's own place uses the same probe (D-380, `DeterministicVerifier.IsBackgroundPlaceMention`).
A direction/preposition word in a multiword label (`Across` from `Across the Hall`) is not a probe, so the ordinary
"sat across from each other" is not a place; the label's distinguishing word and the full label still probe (D-381).
The recorded wardrobe is the state BEFORE the beat — a baseline, not an allow-list: a new garment the actor introduces
(swim trunks at the tub, a coat from the hall) is recorded as garment-worn and allowed; \
amedNotWorn\ is retired. The
wardrobe continuity is the recorded state: Removed-shown-worn, the staging stay-on contradiction, and a recorded
Worn/Adjusted garment replaced by different clothes with no shown change and no logical explanation (D-382,
\VerifierPromptTemplate\; \WardrobeContinuityFilter\ keeps the replacement claim).
**A declared re-dress is a replacement (D-412).** `WardrobeReDress.Plan` removes active articles absent from the resolved
outfit, keeps same-slot replacements as `garment-changed`, and re-wears unchanged `Adjusted` articles so an old
"pulled aside"/"pushed up" fit does not survive; `BuildReDressFactsAsync` commits those facts. The extraction prompt
treats a garment bundled/carried/laid aside as off the body and a garment put back on as `garment-worn`. Tests:
`WardrobeStateFoldTests.ReDressPlan_*`, `WardrobeExtractionPromptTests`.
The act's explicit body-words clause derives from its own intimacy code, including the warm-up 2x family (`2a` bare-skin,
`2b` undress, `2d` breast); the generic organ list is the fixture fallback only (D-285, D-380, `ActStaging.ContactNaming`). The generic penetrative (6x-8x) clause is "his cock, her pussy/cunt", matching the system prompt's body-words list (D-492); the `bent-over` act-id branch stages `Standing Rear Entry` (D-492); the remaining position ids are mapped too: `ride` -> Cowgirl, `standing` -> Suspended (Lifted), `legs-up` -> Butterfly (Legs Raised), `pounding` -> Doggy Style (never her on top) (D-493).

**D-506 open-act contract (session `cfaf5d9f` step `9:2`).** An open ladder act has ONE stop instruction, the scene's and
every position's `ContractBuilder.OpenActStopClause` ("the act is on the page and continues while it is in progress; stop
the beat before his orgasm or finish, and do not repeat the act or advance to another act"). The authored base stop
(`the act is on the page and finished`), the mechanics `StopHint` (`Stop at: ... not finished`) and the authored one-act
sentence are not printed as competing stop instructions on an open act; finish beats keep their own stop semantics.
The wardrobe clause is the engine-declared **transition** from the printed baseline (`Wardrobe transition this beat (from
the state above, not the whole wardrobe):`), with adjusted articles moved to the target state and explicitly not removed,
and removed articles shown coming off on the page. `[code: ContractBuilder.OpenActStopClause, IsLegacyActStopClause,
StagingGarments.Clause; tests: ContractBuilderTests.OpenAct_ContractHasOneConsistentStopInstruction_AndNeverSaysFinished,
FinishContract_NeverContainsTheOpenActStopInstruction, ActStagingTests]`

**D-379 S4 — a wrong-act render is not an ordinary Commitment deviation.** After the deterministic and model verdicts
are merged (and before repair candidates, the prose gate and the decision), `RepairLoop` promotes a missed
`mustIncludeMissing` **or a present `mustNotPresent`** whose evidence names one of the selected ladder/finish act's
defining clauses to the named `VerificationClass.ActDefining` class. The defining clauses are
`ActDefiningClauses.Of(storylet, plan.Positions)`: the storylet's first authored must-include (its definition of the
act/finish, when present in a position contract), the composed physical/mechanics clause
(`ContractBuilder.ActClausePrefix` = `"The act: "`, including `"Its mechanics:"`), the open-act continuity clause
(`ContractBuilder.OpenActAroundPrefix` = `"The encounter is still open: "`) and the
`ContractBuilder.NewActProhibition` clause. A Boundary or Format class is never reclassified. `VerificationClasses.ActionFor`
returns `RejectStep` for `ActDefining` unconditionally — before the configured `perClass` lookup and before the D-143
non-landing-clause exemption — so `Commitment = AcceptWithDeviation` still accepts an ordinary missed clause but never
softens a wrong act. `OnlyMustNotRejecting` also refuses to absorb an `ActDefining` must-not, so the must-not survival
path cannot launder it into `AcceptedWithDeviation`. Repair is attempted normally (the writer may fix the act); after
the budget the outcome is `Rejected` (`DRAMA-VER-001` / the boundary or format code) with the original evidence and
`[ActDefining]` in the diagnostics. The orchestrator's reject branch returns before extraction/commit
(`JournalFailureAsync` writes no renders and no facts), so a rejected wrong-act render writes no `act-in-progress`,
`intimacy-step`, `finish`, scene-open or scene-close, does not close the previously open act, and moves no ladder
history. A raw model `mustNotPresent` that the deterministic matcher discards as uncorroborated is retained on the
attempt as `VerificationRecord.DiscardedMustNots` (`discardedMustNots` in `VerificationJson`), so the overruled verdict
is auditable; ordinary non-act behavior and the configured policy are otherwise unchanged. Both the primary and retry
`RepairRequest` carry the defining-clause list; a non-act/social beat carries an empty list and its Commitment behavior
is unchanged. `[code: `ActDefiningClauses.cs`, `RepairLoop.cs`, `VerificationRecord.cs`, `DramaStepOrchestrator.cs`;
tests: `S4FailedActConsistencyTests` 13]`

D-461 (2026-12-18, session `d55745e8` step 5): the watch frame's "he is in the room and excluded from it ... he is not
spoken to" is on the **must-include** (a negative instruction/absence), while the model verifier reports a direct
address to the witness as `mustNotPresent`. `MustNotDeviations.Corroborated` resolved only must-not clauses and dropped
the finding; a plan must-include naming the witness-address phrase now confirms the finding, and `Resolve` /
`RepairInstruction` name the watch clause rather than the first unmatched must-not. The husband watching is intended
(the watch frame, `voyeur: true` / `husband-stance watches`); the direct address is the violation. The target is the
must-not/repair path, not a content pack change. `[code: `MustNotDeviations.cs`; tests: `MustNotCorroborationTests`]`

### 8.4 Extraction and RungEarned

The extraction model proposes facts; it does not decide outcomes. Escalation facts are filtered by beat kind:

- a non-escalation beat cannot commit `intimacy-step`, `intimacy-attempt`, or `finish`;
- on a ladder beat, a prose finish is **kept** but stamped `in-act: 1`, not discarded; a prose rung that differs from
  the planned code is also kept and journaled as `DRAMA-EXT-015` (D-337, "the page is the record");
- a prose finish on a `StopAtAct` non-finish beat is scanned into state and then stamped in-act;
- a `FinishInAct` plan keeps the prose finish because the engine's finish model owns the record.

`[code: `DramaStepOrchestrator.cs:5718-5835`; `ProseFinishScan`; D-314/D-337]

`RungEarned.Of(proseVerified, attempts, ownedClauses)` then decides whether the planned rung becomes
`intimacy-step` (which opens the scene/budget) or `intimacy-attempt`. `RungOwnedClauses` removes only D-161's
injected commitment clauses. A missed appointment cannot veto the rung; an authored act/frame clause still can.
The same injected list is passed through `RunProseGateAsync` into `FactReconciler.EnsureNoContradiction` (D-574): a
missed injected appointment clause does not throw `DRAMA-EXT-001` against a confirmed outcome; authored clauses still
do. A prose retry recomputes the list with the same `OpenCommitmentClauses` builder.
`[code: `RungEarned.cs`, `DramaStepOrchestrator.cs:1866`, `RungOwnedClauses:3264`; `RungEarnedTests`; D-574]`

**D-379 S4 — attempts are diagnostics only.** `intimacy-attempt` does not move ladder history: `StoryletSelector`
(`LadderGate`) now records only LANDED `intimacy-step` codes, so an attempt neither blocks the next rung nor raises
the band floor; `ActContinuity.Open` and `ActsLandedInKind` already read only landed steps. An attempt is a diagnostic
record of an accepted beat whose rung was withheld, never a rung, an act record, or a finish. A wrong-act render is
rejected before it can write one. `[code: `StoryletSelector.LadderGate`, `DramaStepOrchestrator.AttemptEffectsFor`; test:
`S4FailedActConsistencyTests.Attempts_AreDiagnosticsOnly_AndDoNotCountAsLandedActs`]`

### 8.5 Commit order (the part most likely to break the night)

`StateCommitter.CommitCore` is ordered. The main stages relevant to the encounter are:

0. declared relocation/arena arrivals;
1. storylet + branch effects;
1b. reconciled extraction facts;
1c/1d. presence and movement integrity, plan placement wins;
2a–2g. fact-type effects, perception/influence, crossings, sightings, watcher arc, husband knowledge,
   arena, group-scene;
3. milestones;
4+. refusal wear/neglect, arc recognition, cooldowns;
6. scene boundary (stamps, opens/closes);
6a-prelude. watcher return decision/release/move;
6a. terminal release (arousal/tension/guilt/attentiveness);
6a-bis. interrupted-unfinished;
6b/6c/6d. awakening drift, dyad history, day cycle.

`[code: `StateCommitter.cs:137-1310`]

**D-379 S4 persistence boundary.** `StateCommitter` is not reached for a rejected wrong-act render: the repair loop's
`RepairOutcome.Rejected` returns from `RunStagesAsync` before the prose gate/close/extraction/reconcile/commit, and
`JournalFailureAsync` writes the failed step with no renders and no facts (`AppendStepAsync(step, [], ...)`). Only a
committed (`Passed` or `AcceptedWithDeviation`) step reaches `ActContinuity.Effects`, `FinishEffectsFor` and
`SceneBoundary`, so no malformed act record, finish, scene opener or closer is written for a rejected render. `[code:
`DramaStepOrchestrator.cs` reject branch, `JournalFailureAsync`; tests: `S4FailedActConsistencyTests` tests 3/4]

**Do not move the watcher-return prelude before the boundary.** It requires the same-step scene-close and the rendered
marker. **Do not move the terminal release to an in-act finish.** D-372 is a state-preservation correction.

### 8.6 The journal is the diagnostic surface

Use `DramaSteps`, `DramaFacts`, `DramaLlmCalls`, `DramaStateSnapshots`, and the debug events. The existing DbQuery
project is the supported query entry point; do not create ad-hoc query projects.

| field | what it proves | what it cannot prove alone |
|---|---|---|
| `PlanJson` | selected storylet, scene location, encounters, brief budget, positions/contracts, draws, `AgentTurnJournal` | that the writer obeyed |
| `EligibilityJson` | candidates and failures (possibly one row for a pin) | the full pre-reservation pool |
| `RendersJson` | scene, positions private/covert | that the committed state matches the prose |
| `VerificationJson` | stored pass/violations | the raw verifier response may have been filtered |
| `DramaFacts` | what committed | whether the prose should have won more |
| `DeltasJson` | stat/dimension/moves/cooldowns | the terminal release's cause without fact context |
| `Brief` in plan | kind, active budget, acts landed, beats remaining | a world beat's own place is not the encounter budget |
| `RequestJson` in LLM calls | exactly what the model saw | that the model obeyed |

---

## 9. Watcher path — the additional subsystem

The watcher is an additive layer over the same encounter, never a separate script:

1. `conceal.watcher.*` puts him in the dark; `concealed {agent, cover}` and `vantage` are state.
2. `WatcherPov.AgentId` appends a `WatcherPov` position only when concealed, co-located, an encounter beat, not
   already rendering, and perceiving a participant.
3. The pair's scene stays theirs; his covert/private is his sight and reaction. It does not spend the act budget.
4. His response (`WatcherPass`) may gate later confront/pretend/join beats, but those are not the concealed POV.
5. HER in-act finish does not end the encounter or release him.
6. HIS terminal finish and the resolve each get his POV.
7. `conceal.watcher.return` renders his walk back to the believed place and writes `watcher-returned`.
8. Only then does the wife's `finishresolve.return` show the ordinary surface. His return private must know what he
   watched; her return private must carry the physical residue; neither tells the other what they do not know.

`[code: `WatcherPov`, `WatcherPass`, `WatcherReturn`, `ContractBuilder` watcher clauses, D-378 `PrivateDirectives`]

**Knowledge containment.** The pair's public scene must not say he watched. His private directives are his alone.
The wife's return private does not get his directives. Her physical residue is journal-grounded, not written as
"a ghost." `[code: `WatcherPovContractTests`, `DramaPromptBuilderTests`, `ContractBuilder` D-378 clauses]

---

## 10. Extension seams — how to change it safely

| want to change | change here first | do not change first | must prove |
|---|---|---|---|
| scene kind/budget values | `PacingBudget`/`ActSituation` entries, `FrameBands`, `OpportunityActBudget` | the selector's fallback expressions | `SceneBudget` build/test, kind-aware act count, one world-beat identity test |
| act availability | storylet CEL preconditions, the ladder state model | giving a world/social beat the encounter slot | `LadderPolicyTests`, `EscalationIsNeverExcludedTests`, real-state test |
| ladder ordering | `LadderPolicy`, `ActRungs` | prose prompts as a substitute for state | lateral/higher/lower/top tests, real content top rung |
| finish placement/moves | `FinishMoveSelector` + finish storylet preconditions | relaxing existing finish gates or visibility | finish eligibility audit, watcher visibility, move catalog |
| finish promotion ranking | `ApplyFinishAtBudget`, `ApplyFinishReservation`, `FinishPending` | making ineligible finishes eligible | ranking test, specific-over-generic test |
| resolve variants | `content:finish-resolve` entries and `finish-resolved.how` | begin return before resolve | reservation test, watcher POV test, residue memory test |
| private-return prose | return storylet content + `PrivateDirectives`, `FinishMemory` | sharing secrets with the unaware wife/other actor | prompt tests, knowledge containment tests |
| watcher return timing | `WatcherReturn.AwaitingReturn`, `WatcherReturnPending`, storylet marker | release on resolve only, or duplicate the plan move | `WatcherReturnTests`, `ReturnSettleTests`, committer lifecycle tests |
| new watcher sight/covert | `WatcherPov`, `WatcherVantageClause`, vantage facts | importing shared close-up detail | output boundary + `knowledgeOutsideView` targeted tests |
| prompt rules | `DramaScenePromptBuilder`, `DramaPromptBuilder`, contract data | another character's private/unnoticed material in a prompt | prompt tests + verifier expected-context check |
| commit projections | the narrow `StateCommitter` stage + `PostCrossing`/boundary readers | front-running scene-open/close | committer tests + `SceneBoundaryTests` + adjacent stage tests |
| group/other-men behavior | role bindings and pair-scoped reads | single-"other" assumptions | multi-other/group tests; never change `together` globally without its consumers |

### 10.1 A shared primitive needs its own blast-radius list

`together`, `hidden`, `present`, `unobservable`, `finish_unobservable`, the place check, the movement guard, the
covert target, and `IsLadderBeat` are **shared primitives**. Before changing one, grep every consumer and test each
family. The D-340 `together` perception change broke the follow's place gate for seven beats because the follow's
`not together` became true after the watcher was already co-located. `[journal/code: `ce96016a`; `AGENTS.md`]

### 10.2 The "no fallbacks" contract

No hidden default may decide a gate, threshold, destination, or behavior. Missing required content is a named error.
This is why `DRAMA-SEL-002`, `DRAMA-CFG-002`, `DRAMA-CFG-003`, `DRAMA-CEL-003`, and the watcher-return
`DRAMA-CFG-003` exist. Do not change them into "best effort." If a new configuration value is needed, add it to the
authored catalog/payload and validate it, then have the engine read exactly that one source.

---

## 11. Failure signatures and recovery map

| symptom | first suspect | evidence to read | likely owner |
|---|---|---|---|
| world/social beat inside open encounter | no eligible real act/finish and/or wrong fallback | `DRAMA-SEL-002` report, `EligibilityJson`, open-act/finish facts, release deltas for HER in-act | `EnforceOpenEncounterHasAction` (correct) + the state that emptied the ladder (`PostCrossing.Release`, act gates) |
| no ladder act eligible after an act | ladder direction, state gates, top rung, prior release | `LadderPolicy.Deny`, candidate `failedClauses`, latest `finish`/in-act flag | `LadderPolicy`, storylet ARIA gates, `PostCrossing` |
| encounter budget changed mid-scene | world beat rewrote kind/budget | plan `brief.situation`, `scene-open.loc`, `SceneBudget` inputs | `EncounterPrincipalsForBrief`, `OpenSceneLocation`, `SceneBudget` |
| two budget units for one act | engine + prose rung on one step | `intimacy-step` facts, distinct StepIndex | `ActsLandedInKind`, extraction reconciliation |
| finish does not happen at budget 0 | no eligible finish vs no promotion | `FinishPending`, eligible finish candidates, `ApplyFinishReservation`, move catalog | gates/move catalog or promotion, separately |
| finish promotes early | `ActRungs.IsTop`, acts landed, terminal HIS finish | `SceneBudget`, `PlanJson.budget`, finish facts | `SceneBudget` inputs / `HasHisFinish` |
| HER climax ends encounter | missing/ignored `in-act` marker | `finish` args, `scene-close`, release deltas | `FinishTerminal`, `PostCrossing.Release`, `SceneBoundary` |
| watcher absent on finish/resolve | encounter-beat predicate | `WatcherPov` inputs, tags/effects, plan position kinds | `WatcherPov.IsEncounterBeat` |
| watcher released before resolve | old release trigger | `concealed cover:none` step vs resolve step | `WatcherReturn.Decide` must require marker |
| husband teleports before return | state move without rendered transition | `conceal.watcher.return` absent, `watcher-returned` vs `finishresolve.return` | `WatcherReturnPending`, storylet selection |
| husband return private sounds unaware | knowledge failed to reach actor prompt | compare plan `mustInclude` with stored `RequestJson` | `PrivateDirectives` / D-179 boundary |
| wife return has no residue | finish memory reduced to generic phrase | `finish` and `finish-resolved` facts, `FinishMemory` | `ContractBuilder`, orchestrator facts |
| watcher sees information outside vantage | shared scene imported sensory detail | `RequestJson` scene block and `perceivedContext` | D-375 scene-continuity instructions, vantage block, `RepairLoop` |
| act page missing / positions replay prior beat | scene render null or malformed | raw scene response, `RendersJson.scene`, CH errors | `RepairLoop` parse/untagged recovery; D-538: no-usable-public is the scene's own Format violation, repaired with the raw draft, `DRAMA-FMT-001` after budget (positions never rendered blind) |
| false `DRAMA-FMT-001` from model format claim | model called after deterministic parse and verdict not discarded | raw verifier response | `RepairLoop` format claim filtering |
| silent act is told to speak | generic interaction rules beat the stop | scene prompt sections vs `Stop at:` | `StopClauseForbidsSpeech` |
| return dest chosen wrongly | believed place vs hiding place | `seen` facts, `believedPlace`, plan `SceneLocationId`, `ArrivedAgentIds` | `BelievedPlace`, `ScenePlacement`, storylet relocation |
| return destination missing | no sighting | `seen` facts and watcher pending input | do not invent; state/content issue |

### 11.1 Recovery protocol for a broken change

1. **Do not patch from prose.** Reproduce the state at the first broken step.
2. Read `PlanJson` -> direction/manager -> `EligibilityJson`/draws -> `RendersJson` -> raw `DramaLlmCalls` ->
   `DramaFacts`/`DeltasJson` -> commit log.
3. Name the **first** stage where the wanted outcome was lost: state, selection, manager/orchestrator, contract,
   prompt, writer, verifier, extraction, commit, or next-state projection.
4. Classify: implementation bug, content gap, data-model/location gap, formula/genesis issue, component gap, or design
   gap. Do not force a content-only symptom into a state default.
5. Fix the narrowest owning component, update its direct consumers and tests, run only the targeted tests, and update
   this page + the subsystem design doc + the backlog/holistic index in the same pass.
6. Acceptance is a fresh non-harness session on the republished build. An old session evidences the bug; it is not a
   test bed for the fix.

---

## 12. Dependency/blast-radius checklist for any change

Before editing, answer these in writing:

1. **Which fact does this read?** Is it engine-written, prose-extracted, or authored? Which stage writes it?
2. **Which fact does this write?** Is it scene-scoped? Terminal or in-act? Does the boundary stamp it?
3. **Does the change affect the pair's identity or the other man pool?** If yes, re-check `EncounterPrincipalsForBrief`,
   `SceneSelectionContext.For`, and group/other2 paths.
4. **Does it affect a shared primitive?** (`together`, `hidden`, presence, relocation, cover, salience, `IsLadderBeat`.)
   List every consumer.
5. **Does it change a reservation order?** Re-read the order in §7 and all stages that must see the reservation.
6. **Does it change a gate?** Confirm exactly one active source, no fallback, and an explicit error when missing.
7. **Does it change the prompt?** Confirm no other agent's private/unnoticed material leaks and the verifier context
   matches.
8. **Does it change commit order?** Confirm `StateCommitter` stage dependencies and scene-open/close semantics.
9. **Does it need a content pack change?** Edit `content/drama`, run `pack-manifest` (not generated output by hand),
   note the version, and do not touch migration converters.
10. **What is the targeted test?** Name one test per affected consumer. Do not run the whole suite; report pre-existing
    reds separately.
11. **What does the next night have to show?** One session id, the beats, and the exact observation. Do not claim
    fixed from unit tests.

---

## 13. Current known gaps/uncertainties

- **D-379 S1 is LANDED (2026-12-14, source + targeted tests).** The former defect — `OpportunityActBudget(...) ??
  situation.ActBudget` turning a Brief's authored 2 into 8 under long opportunity — is FIXED: the budget and the
  finish permission now come from the frozen `encounter-frame` (per-kind packet, one persisted selector, one cell,
  one budget + one finish behavior). The historical §4.2 text above was rewritten; the target design in
  `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §2A/§2B/§12 is now the implementation. S2 (the route), S3 (start-rung
  ranking), S4 (wrong-act policy) remain unstarted; the acceptance night is a separate operator step.

- The latest D-378 behavior is targeted-tested, not night-proven. The current running app may predate the source.
  The pack is rebuilt as `drama-core@1.9.128` (880 entries) but has not been reseeded in this documentation pass.
- `NIGHT-INVARIANTS.md` row 6 now states the rendered watcher return, and its D-378 addendum supersedes the historical
  D-376 release-at-resolve wording. Older D-356/D-376 documents are history; do not implement from them.
- A composed cross-stage test/observation for the entire `finish -> resolve -> return` chain remains a night
  acceptance, even though the pieces are targeted-tested.
- `SceneBudget` uses the open-scene `scene-open.loc` fallback for journals predating that field. This is a journal
  compatibility path, not a runtime behavior default for new data; a new missing location must be surfaced.
- The model verifier is advisory only after deterministic channel parsing. Format claims on parsed channels are not
  renderer defects.
- The engine's older `theme`/arc structures still exist around the encounter; the encounter must not depend on a
  theme slot to reach an act/finish/return.
- `TheWatcherReturnContentCarriesOneMarker_NotASecondActOrResolve` was named in the earlier D-378 verification note,
  but it is not present in the current test tree. It is not part of the current proof; the rebuilt 91/107 results are.
- The working tree also contains an unrelated pre-existing reduction of `content/drama/room-graph/party.json`.
  It was not made or validated by this documentation pass and must not be treated as part of D-378.
- The pre-existing untracked `WATCHER-VANTAGE-FROM-THE-ASSET-MANAGER-PLAN.md` is D-377's plan, unrelated to this
  reference; it was not modified.
- The other targeted baseline known from the D-378 documentation pass, `ALiveThemeReservation_NeverExcludesAnEligibleAct`,
  was not re-run here. Do not present it as a new D-378 red; check its current state before touching that area.

---

## 14. Source map

| subsystem | primary code | tests/proof |
|---|---|---|
| encounter frame | `SceneSelectionContext.For`, `EncounterIdentity`, `SceneBoundary`, `ActSituationDerivation` | `EncounterIdentityTests`, `SceneBoundaryTests`, `D142ActSituationTests` |
| budget | `DramaStepOrchestrator.SceneBudget`, `ActsLandedInKind`, `EncounterFrameResolver`, `ActBudgetPolicyTable`, `EncounterFrame`, `ActRungs.IsTop` | `SceneActBudgetTests`, `ActBudgetPolicyTableTests`, `EncounterFrameTests`, `D142ActSituationTests`, `DirectedSelectionIgnitionTests` |
| ladder | `LadderPolicy`, `ActRungs`, `ApplyLadderOwnsTheOpenAct`, `EnforceOpenEncounterHasAction`, `ApplySceneExitReservation` | `EscalationIsNeverExcludedTests`, `EncounterRouteTests`, ladder content tests |
| finish | `FinishTerminal`, `ApplyLadderOwnsTheOpenAct`, `ApplyFinishReservation`, `ApplyFinishAtBudget`, `PostCrossing.Release`, finish move catalog | `FinishReservationTests`, `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat`, `PostCrossingFactsTests`, `NonTerminalFinishTests` |
| resolve/return | `ApplyFinishResolveReservation`, `ApplyFinishReturnReservation`, `SceneSelectionContext` flags | `NonTerminalFinishTests`, `FinishSystemS1Tests`, `SceneThreadTests` |
| watcher | `WatcherPov`, `WatcherReturn`, `StateCommitter` prelude, `conceal.watcher.return`, `PrivateDirectives`, `FinishMemory` | `WatcherPovTests`, `WatcherReturnTests`, `ReturnSettleTests`, `StateCommitterTests`, `DramaPromptBuilderTests`, `WatcherPovContractTests` |
| scene render | `DramaScenePromptBuilder`, `RepairLoop`, `ChannelParser`, `DeterministicVerifier`, `RungEarned` | `RepairLoopTests`, `DramaScenePromptBuilderTests`, `RungEarnedTests` |
| commit | `StateCommitter`, `SceneBoundary`, `PostCrossing`, extraction/reconciliation | `StateCommitterTests`, `SceneBoundaryTests`, `PostCrossingFactsTests`, extraction tests |
| diagnostics | `DramaSteps`, `DramaFacts`, `DramaLlmCalls`, snapshots, debug events | `VERIFICATION-LOG.md`, the DbQuery commands |

**Maintenance rule.** When a new subsystem is extracted from this document, leave this page's lifecycle and invariant
summary intact and move the detail by link. The page is the stable index; the detailed page owns its subsystem's
future changes.

**Documentation status at this pass.** The deep reference is complete for the subsystems named in scope. The links
from `AGENTS.md`, `README.md`, `HOLISTIC-STATE-2026-11-29.md`, `.github/instructions/drama-engine.instructions.md`, and
`NIGHT-INVARIANTS.md` are intentional entry points. No app publish/restart, database seed, harness run, or new
session was performed. A future enhancement should update this page and the subsystem's owning design doc in the
same pass.
## D-465 finish menu and wife-heat gate (2026-12-18)

The finish move catalog is the permitted menu: `FinishMoveSelector.Permitted` (acts, requirements, limits, dominance) then `FinishSelectionPolicy.PermittedMoves` (the content `Intense: yes` heat gate at 0.65 using the WIFE's `RungContext` at the recorded scene privacy). `StoryletSelector` eligibility fails a finish with no move left (`finish:no-permitted-move`). The recorded landing is chosen by `IFinishMoveChooser`/`DramaFinishMoveChooser` once before the writer contract; `FinishSelectionPolicy.ChoiceFor` validates the key; the orchestrator journals the call and uses the same `FinishChoice` for the contract and `finish` fact. The legacy tier-weighted `FinishMoveSelector.Select` is not the chooser and is not called by the finish path. Content: facial/pearl only oral/penetrative and Intense; On Hand/On Ground added; hand/ground resolves. D-504/D-510 (2026-12-19/20, sessions 72718500 step 11 and cfaf5d9f step 10): On Hand is the handjob's release, not a landing spot or a target to ask for - the contract says she keeps using her hand and brings him off, she may ask him to let go or talk dirty, and she never asks him to finish on or in her hand or where he wants it; the hand-specific control clause replaces the generic "Tell me where you want it" example, and `DeterministicVerifier.CheckHandFinishTargetAsk` keeps the ask finding. D-511 (2026-12-20): the `On Back` finish landing is retired; `On Ass` is the rear-body finish. The finish's own authored eligibility and `finish_unobservable` are unchanged; no act selection or rung change. [D-465; pack 1.9.152, 905 entries]

## D-466 - post-encounter phase and re-entry (code reference)

- **Phase.** `EncounterPhase.PostEncounter`; derived in `SceneSelectionContext.For` from `PostEncounterState.Of` after the return, before the realization. `PostEncounterState` (`PostEncounterState.cs`) is the read-only B state: return/aftermath, compose/noticed, generic world window, got-away, actual `Knowledge`/`Stance`, `OtherManAway`, `ModeArmed` observation, wife stats, `SituationTerms`, `AftermathIntent`, `NextIntent`, `NextIntents`.
- **Serial/exit.** `StoryletSelector.ApplyPostEncounterPhase` runs after `ApplyThread`, before the theme/escalation reservations: allow-list (`EncounterPhasePolicy.ServesInPostEncounter`), other-man-away (`EncounterPhasePolicy.BindsTheOtherMan`), composure reservation while neither composed nor noticed, realization reservation when eligible, generic world reservation until the window. `ApplyReturnSettleReservation` is skipped in PostEncounter; `wife.composes` adds a per-return `noticed` gate so a fallen composure does not repeat in the same window (D-482). `StoryletSelector.RealizationTag` (`content:realization`) is reserved; `DramaStepOrchestrator.IsReservedBeat` keeps the phase-owned compose/world/realization from agent override.
- **World.** `SceneThread.PostEncounterWorldCap = 1m`; `ApplyThread` uses it for world beats in PostEncounter; the realization survives a live thread. `SceneThread` maps `content:realization` to Social and adds `[Social] = [Conceal]` (the D-188 exposure/social relation is unchanged). World window facts are generic: any `scene-beat`, `gathered`, `joined-activity`, `game-played`; no `at-table`/card-table requirement. **D-478:** the window requires **two** generic world/regular-life beats (`PostEncounterState.WorldBeatsBeforeRealization = 2`) before the realization; D-466's one-beat window was too fast. **D-479:** a regular-life `husband.couple-time` beat counts via its `thread-start` `kind: social`; the compose's `thread-start` `kind: conceal` is the return-settle and does not count. D-478's world/regular-life window is distinct beats, not world facts (a world movement writes `joined-activity` + `scene-beat` in one beat — run 1).
- **Other man.** **D-478 + D-628 Pass 2 (2027-01-02):** `PostEncounterState.OtherMenAway` holds only the other men who participated in the closed encounter while Active + Settling **or World**; selector and `AgentDirector` (`AgentTurnInput.PostEncounterOtherMenAwayIds`, checked against all bound other-man roles) block any beat binding an away participant with `post-encounter:other-man-away` until the realization. Uninvolved cast other men (`!OtherMenAway`) remain free for ordinary party beats during Settling and — once `Composed` or `Noticed` — are served in both `StoryletSelector.ApplyPostEncounterPhase` and `EncounterPhasePolicy.Serves` (`IsUninvolvedBackToBackCandidate`) to pursue, route, and open a back-to-back encounter without waiting for the first man's post-encounter window to finish. `DeferredOtherIds` and `RebuffedOtherIds` are likewise per-other-man across both `StoryletSelector` and `AgentDirector`. `[code: StoryletSelector.cs, EncounterPhase.cs, AgentDirector.cs, DramaStepPlanner.cs; PostEncounterTests]`
- **Intent/stance.** `DramaStepOrchestrator.AgentDirectedSelectionCore` uses the real `SituationKnowledge.Of`/`SituationStance` in the Terms (the old unaware reading is gone); the post window uses `EncounterIntentBuilder.PostEncounter()` (`aftermath`); the next encounter intent is rebuilt from the actual terms. `ActorIntent`/`ActorIntentKinds` + `PostEncounterState.NextIntents` provide the per-actor B state (wife/husband/other/guests-world); not yet an agent-policy selection input.
- **Content.** `wife.realizes`/`got-away`, `wife.composes` one-shot per return (D-482), eight generic world/ambient events; the Party's cards/game-room/publicfacade remain optional; the temporary a-card-table was removed.
- **Tests/pack.** D-466 own 10/10; regression union 292/279/13 pre-existing (see VERIFICATION-LOG/D-466); pack `drama-core@1.9.154` (915, 6605532f...); no seed/publish/restart. Session 707bef99 remains 1.9.150; new session on 1.9.154 is acceptance. Open questions in D-466 (ActorIntent schema, intent-to-selection wiring, guests/world shape, other-man presence, later configurations, end-game mode).

---

## D-467 (2026-12-19) - post handoff, act response and husband participation

- **Post handoff.** `PostEncounterState` no longer projects `ActorIntent`/`NextIntents`/`NextIntent`. The active window uses `AftermathIntent`; once the `got-away` realization closes it the orchestrator builds the normal `EncounterIntent` from the real `Knowledge`/`Stance` terms and the scene is a normal pre-scene (`EncounterPhase.None`). No stale old encounter intent or aftermath loop.
- **D-446.** Ladder acts are `AdvanceResponse.KindOf(...) == Act`; the target's state is resolved at the act's rung band and the act must have its own accept before it renders. The act response is checked before a prior display/formal acceptance or crossed shortcut (F2). Display accept no longer asks for an out-loud answer (F1). Band-1 and higher-band target response, plus tests for refuse/defer/compromise and a later accept after an earlier refusal, are in `AdvanceResponseTests`/`AcceptedAdvanceGateTests`.
- **D-443 partial.** `act.kiss.other` and `act.touch.clothed.other` are other-man-initiated, action-authored mirrors with the wife as target; `AgentPolicy` now prefers an available act over a second approach for the other man. The rest of the ladder's wife-fixed initiator/action content remains D-443 work.
- **Husband.** `EncounterPhasePolicy.Serves` lets husband-initiated facilitate/group/stag/watch/confront/boundary beats serve beside an available act; `AgentPolicy`'s HisAgenda aligns those existing content families. The existing stag/group/facilitate/confront content is the menu; no new intent enum or full configuration build-out.
- **Pack/tests.** Pack `drama-core@1.9.155` (917 entries, hash `18e27b9156c2d4cdc087e27543a03ec21814374e29b598d7663d2f35c2d47365`); build 0 errors; main targeted 152/152; D-465 finish target 77/77; D-463 union 220/226 (6 pre-existing); D-464 union 150/151 (1 pre-existing); `drama-seed --check` 917. No seed/publish/restart/new session. Pre-existing reds remain: ActFamilyHygiene mojibake, ActMechanics missing `finish.penetrative.her`, SceneFrameContent key-count 8/9, S4/D142 fixture `speechProfile`/`hallway`, StagComplete missing theme/arc content, EncounterPhase ANonAct/TheManager, AgentDirector veto, FinishContract directness, DeterministicVerifier private-target.

---

## D-468 (2026-12-19) - full actor-owned ladder

- **Coverage.** All 30 original base acts and their 90 registers have an actor-authored other-man-initiated form. New other bases + registers cover `grind.bare`, `grind.her`, `grind.through-cloth`, `manual.mutual`, `oral.mutual`, `penetrative.lap`, `penetrative.ride`, `gaze`, `hand-brush`; `kiss.other`/`touch.clothed.other` gained registers. `manual.him`/`oral.him` pair with `manual.her`/`oral.her`; `show.him` is other.
- **D-405.** 16 male-action families and registers switched to `initiator: other` (bare-skin, breast, hold, neck, undress, manual.her, oral.her, penetrative behind/bent-over/legs-up/missionary/pounding/prone/spoon/standing/wall). Intention/interest read the other man; the wife is the target and her active state decides the act response at its band. The wife's own action acts remain hers.
- **Tests.** Pack 1.9.156 (959 entries, hash `61f29626c7f3d90e0f8eeee11d09b86e376b446a3aa098073e4138b84263a0fc`); `ActAgencyContentTests` coverage; D-465 77/77; D-463 220/226 (6 pre-existing); D-464 150/151 (1 pre-existing); main requested filter 108/109 (the pre-existing mojibake red); `drama-seed --check` 959. Test project build 0; full solution build blocked by unrelated Web Razor edits. No seed/publish/restart/night.

**D-469 (2026-12-19).** A live `Watch` thread ends when the watcher writes `watcher-returned` (`conceal.watcher.return`). `SceneThread.Read` applies this before the post-encounter phase; the D-466 post phase then reserves `wife.composes` first, followed by the world beat and `wife.realizes`. Test `SceneThreadTests.Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread`. [code]

**D-517 (2026-12-20, session `778a56ae`) - the post-encounter world window is the couple's regular life.** The wife's
probe of her husband is the separate post-encounter world beat `world.movement.wife-husband-probe` (one
`content:world` storylet; wife + husband; `move_to('wife','husband')`; per-return gate; no `got-away`/`noticed`; no
other man). `wife.composes` remains the return handling, not the probe. The post-encounter phase excludes a solo wife
`world.movement.*` beat (`post-encounter:wife-alone`) and, while `OtherManAway`, a world movement at the other man's
location (`post-encounter:other-man-away`); `world.movement.wife-garden` remains an ordinary pre-encounter beat.
Pack `1.9.176`; `PostEncounterTests`/`PostEncounterContentTests` **23/23**. [code/content/test]

**D-518 (2026-12-20, session `9dedd982`) — the forced act reservation is gone, the budget still ends on the man.**
`StoryletSelector.ApplyEscalationShare` forced one highest-salience act every third beat and excluded the rest with
`escalation:reserved`. D-518 removes that forced reservation (`ApplyBudgetAllocation` replaces `ApplyEscalationShare`).
The authored encounter budget, `FinishPending`, `ApplyFinishAtBudget`, the terminal `ApplyFinishReservation`
(`finish:reserved-for-the-encounter`), finish/resolve/return, watcher return, compose, world beats, realization, and the
next approach are unchanged. The last-act finishability protection remains: if a legal finishable act exists, the last
allowed act cannot be a non-finishable warm-up; otherwise nothing is excluded. This is not a forced
touch→manual→oral→penetrative ladder. [code]

**D-519 (2026-12-20, session `ae510186`) — restore act/register continuity, not the rung lock.** D-518 also removed
`OpenActContinuation` and `RegisterContinuation`; that was too broad and made the engine re-pick the open act under
another action/tone every beat (step 6 committed a new register without its rung; step 7 stayed at budget 1/2). D-519
restores the D-462/D-476 preferences exactly: same open act code ×1.25, same code+register ×1.10. They are preferences
only; a different act/register stays eligible and can win on state/alignment. No start-rung ranking, rung ordering,
repeat ban, every-third-beat reservation, or forced act sequence is restored. The D-476 unearned-tone semantics are
unchanged and remain a separate design question. `AgentPolicyTests` continuation regressions; affected union
**323/323**. [code/test]

**D-518 test evidence:** `SceneThreadTests` third-beat free-menu regressions,
`D142ActSituationTests.BudgetSpent_PromotesTheFinish_WithoutExcludingTheActMenu`, `FinishableLastActTests` terminal
protection; focused **100/100**, affected union **1209 passed, 0 failed, 21 pre-existing skipped** (the
`AgentPolicyTests` exact-code/register free-choice cases were the D-518 over-removal and are corrected by D-519);
`drama-seed --check` 961 (pack `1.9.176`, no content change). [test]

**D-520 (2026-12-20, session `0a0ccf43`) — the display debt requires the man's actual response.** D-508/D-516 blocked
contact and route/watch bypass while `display-answered: taken` remained unpaid, but `AgentDirector` still allowed any
`agenda:pursue`/`agenda:opportunity` candidate at the same 0.85 utility, so `om.pursue`/gaze/hand-brush could win and
leave the debt unpaid forever. `DisplayResponseState.WritesAdvanceStarted(entry)` is now the shared predicate for a
storylet whose top-level or outcome effects write `advance-started {a: other, b: wife}`; the watch-lane
`IsDisplayResponseOverture` consumes it. `AgentDirector` supplies `MayAnswerDisplayResponse` to the other man only
while `DisplayResponse.Owed` is true, and `AgentPolicy` restricts his menu to eligible `WritesAdvanceStarted`
candidates. No eligible response means **no proposal**, never an ordinary-pursuit substitution. This is not category
precedence: it is the specific display answer D-508 already requires, and its outcomes can still fall flat/no-answer/
refuse. `advance-started` clears only the debt; contact stays gated by its own target response. `AgentDirectorTests`
new debt regressions; related union **202/202**. [code/test]

## D-475..D-482 (2026-12-19) - the validation follow-ups

- **D-475 / D-481 (content + CEL route).** The clothed-touch family (all eight `act.touch.clothed*`) carries her reaction to the other man's endowment through the cloth and her want to see it bare (`ContractBuilder.WifeClothedTouchEndowmentClause` gives the wife private his own bands; D-172's tactile exception). Two venue/wardrobe gates keep it a CLOTHED touch: `not exists(fact('garment-removed', {agent: other, article: 'trousers'}))` and `not location(wife).water` (the hot tub's privacy 85 is the same band as the garden/den). `location(agent).water` is a Bool route: `DimensionRegistry`, `CelEvaluator`/`ICelState.LocationWater`, `StateCelView` via `WaterLocations.IsWater` (`hot-tub`, `hot_tub`, `hot tub`, `pool`, `bath`); `GenesisCelState`/`IgnitionFactView` wrap it. Pack 1.9.161/1.9.162; run `fbc02fc3` steps 19-21 and `d1b959b3` pass. [code; content; pack; journal] **D-573 A (2026-12-25, pack 2.0.10):** the four wife-initiated scene must-includes no longer demand the inward "want to see it and touch it bare" - they ask for the observable hand/breath reaction; the want remains the wife's private directive and `mechanics.response`.
- **D-476 (agent policy).** `ActRegisters.LatestKind` -> `OpenActRegister` on `SceneSelectionContext`/`AgentTurnInput`/`AgentPolicyInput`; `AgentPolicy.RegisterContinuation = 1.10` prefers the open act's tone, a preference not an exclusion; D-458 tiebreak for true ties. [code]
- **D-477 (scene thread).** `SceneThread.Read` ignores a `watch` start at or before the latest `watcher-returned`; the return beat cannot reopen the watch ahead of the compose. [code]
- **D-478 / D-479 (post phase).** Two distinct world/regular-life beats after the compose (`WorldBeatsBeforeRealization = 2`; a `thread-start social` counts, the compose's `conceal` does not); `OtherManAway` in Settling and World; the other man returns after the realization. [code]
- **D-480 (test).** The phase proof after one couple-time: `PostEncounterTests.ThePostEncounterPhase_ReservesTheNextWorldBeat_InsteadOfRealizingAfterOneCoupleTime`. [test]
- **D-482 (post phase, per encounter).** The window is derived from the LATEST return: `gotAway = gotAwayStep > returnStep`; `active = !gotAway && !newSceneAfterReturn && beats <= MaxBeats`; `stage` is `Realized` only for a got-away after the latest return. Content one-shots are per latest return (beats-since comparisons in the preconditions): `finishresolve.return` needs no return since the latest finish and no open scene (`count(scene-open) <= count(scene-close)`); `wife.composes` needs no `returned-composed` and no husband `noticed` since the latest return; `wife.realizes` needs a world/regular-life beat after the latest return (generic facts + `thread-start social`) and no `got-away` since it. **D-483:** the return and the twelve `finishresolve.*` residue beats carried 99-step storylet cooldowns (the same session-wide one-shot; run-5 eligibility at head 29 showed `cooldown:storylet:finishresolve.return`); they are now 0, and the per-finish `beats_since(finish)` gates keep each once per finish. **D-484:** the resolve place clauses use `beats_since(fact('finish', {place: 'X'}), none: 9999) <= 1` (the latest finish's landing), not `exists(fact('finish', {place: 'X'}))` over the session (run 7's second finish On Tits resolved with the first finish's `mouth.swallow`). Pack 1.9.165 (959, `3ca644af...`); `PostEncounterTests`/`PostEncounterContentTests` keep the per-return proof; `FinishResolvePreconditionTests` pins the latest-landing resolve. Run 5 `d1b959b3` exposed the session-wide one-shots; run 7 `b92f75da` validated the second return/compose (28/29). [code; content; pack; journal]
- **D-486 (watcher repeat, content).** The conceal/take family (`conceal.watcher.trail`, `take`, `take.predatory`, `take.reluctant`) reads `not hidden(husband)` (CURRENT concealment) instead of the session-wide `not exists(fact('concealed', {agent: husband, cover: 'dark'}))`; `conceal.watcher.return` is scoped to the current finish (`exists(scene-close)`, `beats_since(finish) <= 3`, `beats_since(finish-resolved {a: wife}) <= 2`, and no `watcher-returned` since the latest resolve). The engine `WatcherReturn.AwaitingReturn` was already per terminal finish/marker. Pack 1.9.166; run 8 `85f9b71c` exposed the first-encounter-only watcher; run 10 `harness/d479-profile-iter10` validates the repeat. [content; code; pack; journal]
- **D-487 (watcher re-cue, code).** `WatcherTrailCue.Pending` (DramaStepOrchestrator/HeadlessSimulator) reserves the catch-up on the previous-step slip-away/overheard OR on the repeat: the husband has the slip-away/overheard history, is present and unconcealed, the wife+other are together in the same location, and he is elsewhere. The trail's own preconditions and the no-op reservation still decide; the acts cannot outdraw the repeat catch-up. **D-488:** the repeat path also requires the latest `finish` to have the wife's `aftermath return` after it (or no finish), so the watcher is not re-trailed between his watcher-return and the wife's return (run 10 `b1aa840f` step 13); test `ARepeatCatchUp_DoesNotFire_BeforeThePreviousEncountersReturn`. Pack 1.9.166 unchanged; `WatcherTrailCueTests`; targeted filter 108/108 (80/80 after D-488). Run 11 `harness/d479-profile-iter11` validates the repeat. **D-489:** the cue is never reserved inside the post-encounter window (`PostEncounterState.Active` false guard): the reservation runs before the post phase filter, so a reserved trail would be excluded as `post-encounter:other-man-away` and leave no eligible storylet (run 11 `25b35ab5` step 18 `DRAMA-SEL-001`). The session continues from head 17 with `drama --session` (no new session). [code; test; journal]
- **D-494 (speech prompt, code + pack).** `SpeechBands` emits a per-speaker instruction block for every V/X/H setting instead of the one-line label-and-permission: Amount/voice V0-V5 (amount/insistence; the X band owns vocabulary), Vocabulary X0-X3, Husband None/Mention/Compare/Humiliate (active Compare requires an aloud concrete-axis comparison; active Humiliate requires the comparison used against the husband; Mention is a passing-fact permission; None/inactive forbids reference), and a composition rule (V5/X1, V1/X3; husband independent; active modes happen in the spoken lines, not only the private). Names come from the cast; the husband speaker has no husband-reference behavior. `EngineSettings.sectionBudgets.speech` 2000 -> 4000 (pack 1.9.167, `88c63d54...`); the two-speaker section measured 2136 chars. Prompt-only (D-437 first slice; no verifier must-include). Tests: `SpeechBandsTests`, `DramaScenePromptBuilderTests` (active Humiliate, two/three-speaker budget); prompt/pack union 162/162. [code; content; pack; test]
- **D-512 / D-525 (speech axes, code + content).** D-512 replaced the old H axis with the role-relative adoration ladder (wife cock adoration None/Praise/Adore/Compare/Claim; other man/husband pussy adoration None/Praise/Adore). D-525 restored the other man's own husband-reference ladder (None/Mention/Compare/Claim) as a separate fourth axis: other-man ceiling only, shared content floor, `speech-mode` arg `husbandReference`, fourth SPEECH bullet for the other-man speaker only, and Character Definition editor/create-page/genesis-review support; the wife's reference remains her adoration Compare/Claim. See `D437-DIALOGUE-DURING-SEX.md` §2.C/§2.E/§12/§13. [code; content; test]
- **D-568 (facade voice, code + content + pack).** While a covered facade's facade-scoped cover holds, its spoken channels are ordinary conversation (Layer A, normal volume) + whispered fragments (Layer B, max 2 per speaker per beat at X2) and the non-spoken channel carries the act (authored intensity 2, including V0); leaving cover restores ordinary D-437 speech from the same baseline, and retaking facade cover can resume it. See `D437-DIALOGUE-DURING-SEX.md` §14. [code; content; pack; test]
- **D-495 (physical traits and the wife's two-men knowledge, code).** `CharacterDescriptionBuilder.Text` now emits every authored physical trait (including sexual confidence, oral skill, clothing style, attractiveness, and the face/body fields it used to drop); `AppearanceText` is the observable-only split. New `WifeCharacterKnowledge.Build(catalog, state)` adds the two-men block to the shared scene ("WHAT <wife> KNOWS OF THE TWO MEN") and the wife's position ("WHAT YOU KNOW OF THE TWO MEN"): the husband's full description always; the other man's full description after `PostCrossing.HasCrossed`, appearance-only plus a "not yet been with" note before (the operator's crossing exception). The scene CHARACTERS and every SELF use the full `Text`. The D-475 clothed-touch tactile clause remains the specific pre-crossing tactile exception; the general block is crossing-gated. Scoped to the shared scene and the wife's prompt; Dean's and Ken's own prompts carry their own full descriptions. Tests: `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests`, `DramaScenePromptBuilderTests`, `DramaPromptBuilderTests`; 162/162. [code; journal; test]
- **D-496 (prompt context, code + pack).** `PRESENT` prints every selected genesis layer (Personality, Sexual self, Circumstance) plus the voice, with no preset id (the old code printed only `notes[0]`); `DimensionBandLexicon` carries the authored `Label`/`Use` and prints `- Label - band: use` instead of raw state keys, with the D-169 `dimension-bands` vocabulary extended by a `use:` guide; `SexualTraitGuide.Summary` translates the physical/sexual bands into direct writer instructions and rides in `CharacterDescriptionBuilder.Text` (scene CHARACTERS, character SELF, wife knowledge), while `AppearanceText` stays observable-only; `SexualTraitGuide.Pair` adds the wife+other crossover to the wife's knowledge block **after the crossing** (Dean feels/knows Becky's tightness and wetness; she comes easily and repeatedly; ordinary scenes carry her drive/his confidence). Pack 1.9.168 (959, `9d3a6ac5...`). Tests: `SexualTraitGuideTests`, `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests`, `DramaScenePromptBuilderTests`, `DimensionBandLexiconTests`, `PackMappingAuditTests`; prompt/state/guide 92/92, broader prompt/wiring/pack 124/126 (2 pre-existing pack-audit content reds); D-496 in `DECISIONS.md`. Prompt context only; no app seed/publish/restart. [code; content; pack; test]- **D-498 (arousal drift guard + AffectMood/D-169 alignment, code + pack).** `drift.affect.arousal` now requires both `since(fact('intimacy-step', {a: self}), none: 9999) >= 60` and the `b:self` equivalent, so an open encounter protects both participants (the session 933d9c50 step 40.2 13-minute drift no longer takes Dean from 35.2 to ~34.77). `AffectMood.Arousal` main bands are 34/67 (`<34` low, `34-66` warm, `>=67` turned on past hiding); the old `>=60` "already aroused" band and `>=75` top threshold are removed, with 15-33/<15 retained as low subdivisions. Pack 1.169 (959, `ecd8c3b9...`). Tests: `AffectMoodTests` (33/34/66/67 edges), new `ArousalDriftGuardTests` (no fade for either participant, guest still fades), `AffectParityTests`; changed set 19/19; broader 45/51 with 6 pre-existing reds (3 superseded D-064 `DriftApplierTests` proportional-rule assertions, 2 pack-audit, 1 seeded D137 fixture). No app seed/publish/restart; rebuild + reseed 1.169 + new session. [code; content; pack; test; journal]- **D-499 (trait guide/pair completion, code).** `SexualTraitGuide.Pair` now carries every authored trait on both sides, conditions "with a lover this skilled" on his actual top skill (and top stamina/recovery for Multi-orgasmic), uses exact orgasm meanings (Above average no longer multi/easy), fixes the Very low/Very high drive mapping, and shares the a/an `EndowmentPhrase` with `CharacterDescriptionBuilder`'s raw Body line. `SexualTraitGuideTests` use fixed attribute overrides and cover the new fields/cases; guide/prompt tests 96/96. Wording and `PhysicalAttributesCatalog` options remain code; proposed content trait:option guide + content option lists for data-only meanings/new options. No pack change (1.169); no app seed/publish/restart. [code; test]- **D-512 (the speech adoration axis, code + content + pack).** The D-437 third speech axis was a misunderstanding: `SpeechHusbandReference` (None/Mention/Compare/Humiliate) is replaced by the role-relative adoration ladder — the wife's cock adoration None/Praise/Adore/Compare/Claim (Compare names her husband; Claim uses the comparison against him) and the other man's/husband's pussy adoration None/Praise/Adore. `SpeechAdoration` / `SpeechProfile.Adoration` / `SpeechMode.Adoration` (fact arg `adoration`); `SpeechAdorationRules` (role ceilings; over-ceiling fails `DRAMA-CFG-002`); `SpeechBands` emits the Cock/Pussy adoration instruction blocks; `EngineSettings.speech.adorationArousalFloor`; create-page/genesis/editor labels and pins; `GenesisDraftBuilder`/`DramaSessionCreation`/`DramaGenesisService` validate the cast role; `CharacterDefinitionConverter` + the 13 character definitions and `engine.md` migrated mechanically (wife Mention→Praise, Compare→Compare, Humiliate→Claim; male Compare→Adore; rest None). The operator-edited char.becky row was migrated Operator v5→v6 (`adoration: Claim`; options Compare) with backup in `artifacts/d512-becky-operator-migration-20261220/`. Pack `drama-core@1.9.172` (960 entries, `63b3c16d...`). Targeted speech/pack/editor set **230/230**; build 0 errors. Old sessions with the old `speech-mode` fact or an old pinned `SpeechProfile` fail by name. See D-512 in `DECISIONS.md`. [code; content; pack; test; journal]
### 3.2B D-513 target response is selection-time, raw-score, and band-authored (2026-12-20)

`AdvanceResponse.Willingness` is now the raw, UNCAPPED value; the old `0..1` clamp is removed. The step-11 state of
session `4f9d522b` computes **1.462995** (hot-tub privacy 85), which the old code recorded as `1` while the linear
band shift made band 7 require 1.45 and band 8 require 1.60. `EngineSettings.advanceResponse.bands` replaces the
linear `BandStep` with one authored row per band, bands 1..8: accept/compromise/defer `0.55/0.35/0.20` plus
`0.10*(band-1)`. Non-act offers read band 1. Contiguous rows from 1, ordered floors, and monotonic floors are required
at both load (`PayloadSchemaValidator`) and runtime (`AdvanceResponseSettings.ForBand`); a missing/invalid/duplicate
row is `DRAMA-CFG-002`, never a default or a neighbouring row. `[code: AdvanceResponse.cs,
EngineSettings.cs PayloadSchemaValidator.cs; content/drama/EngineSettings/engine.md]`

The one policy source is `EngineSettings.advanceResponse`. The orchestrator passes it to selection and to
`AdvanceResponse.Resolve` (plan/retry); headless loads it through `HeadlessCatalog` into `HeadlessRunConfig`; the
eligible-now, selection-simulator and headless-what-if previews use the snapshot's policy. `StoryletSelector.LadderGate`
now calls `AcceptedAdvanceGate` for an open-scene ladder act, so a non-accept target response makes the act
ineligible **during selection** instead of rendering it and journaling a refusal afterward. A genuine refusal still
closes the scene. D-508 display-overture debt is unchanged: a `taken` display still requires his own overture and is
not pair consent.

**Landed act vs contradictory refusal.** `StateCommitter` keeps the extraction-rung guard for any authored ladder act,
but suppresses the plan's ENGINE `advance-refused`/`boundary-asserted` only when the rung will actually commit:
verified, and authored either top-level or in a non-withheld outcome. `SceneBoundary` ignores a same-step refusal
only when the step committed the pair's Engine `intimacy-step`; a discovery still closes as interruption. A
withheld outcome, unverified act, prose-only rung, or genuine non-act refusal all retain their old close behavior.
`[code: StateCommitter.cs; SceneBoundary.cs]`

**Evidence [test].** `Step11ExactState_RawWillingnessIsNotClamped_AndAcceptsBand8`,
`OpenSceneAct_WithANonAcceptingTarget_IsIneligible`, `ALandedEngineActAndARefusalInOneStep_DoNotCloseTheScene`,
`Commit_ALandedAct_SuppressesTheSamePlansEngineRefusal`,
`Commit_AWithheldOutcome_DoesNotSuppressTheEngineRefusal`; targeted union **252 passed / 1 pre-existing skipped**
(253 total); build 0 errors; pack `drama-core@1.9.173` (960, `029114e5abcef0d4ba3c29e1b02c73eee71a0a6fcff5a16e9d6a1f1a096c8a9d`),
`drama-seed --check` 960. No app seed/publish/restart/harness; rebuild + reseed + one new operator session is the
acceptance. `[test; content]`

D-513 follow-up: the suppression predicate is verified + top-level/non-withheld rung; Commit_AWithheldOutcome_DoesNotSuppressTheEngineRefusal pins the withheld case. Final targeted union **252/253** (1 pre-existing skip).

### 3.2C D-516 an unpaid display blocks the route reservation and the act preference (2026-12-20)

`AcceptedAdvanceGate.HasAccepted` is the shared acceptance predicate and is now display-debt aware. When
`DisplayResponseState.Read(facts, wife, other).Owed` is true it returns false before established-pair, engine-verdict,
or legacy formal-acceptance shortcuts, even if an older accept exists. `SceneSelectionContext.MayPreferAct` and
`StoryletSelector.ApplyPlanNeededReservation` both consume that one predicate: the other man does not prefer an act
over his own approach, and the pair's route is not reserved while his overture is owed. Consequently session
`9d5555aa` step 9 must keep `brief.slip-away` out of `plan:needed` and leave `om.flirt`/leading-question/proposition
drawable. `ApplyThread`'s watch concurrent lane protects the exact storylet whose top-level or outcome effects
write `advance-started {a: other, b: wife}` while that debt is owed; **D-563 (2026-12-25) widens the lane to the pair's
own lead-up beats** (pair-only: wife + the primary other, initiated by one of them) — the watch no longer excludes the
pair's approach/display/invitation/direct beats, and multi-other/group/watcher beats stay out. The trail reservation is
unchanged, and the removed premature slip prevents its cue. Content/SceneThread
mapping are unchanged; pack remains the shared-tree version (1.9.175 at this pass). `[code: AcceptedAdvanceGate.cs,
StoryletSelector.cs]`

**Evidence [test].** `AnOlderAcceptedAdvance_DoesNotSatisfyALaterDisplayDebt`,
`AcceptedFormalAdvance_LaterTakenDisplay_DoesNotReserveTheRouteWhileTheOvertureIsOwed`,
`AcceptedFormalAdvance_LaterTakenDisplay_WhenTheWifeActed_TheManagerPicksTheOverture`,
`TakenDisplay_UnderALiveWatch_TheRequiredOvertureSurvivesTheThread`,
`TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact`; final targeted union **269/269**;
`drama-seed --check` 960. Rebuild + reseed current pack + one new operator session is the acceptance; no
publish/restart, harness, full suite, or dev-DB mutation. `[journal: 9d5555aa steps 6-10; test]`

### 3.2D D-563/D-560 - the watch thread keeps the pair's lead-up; the display-clearing act preference is scene-scoped (2026-12-25, session `5e1e9345`)

**D-563 (watch lane; operator: "the second encounter needs to be just like the first ones except they have a different lead-up").**
Session `5e1e9345` steps 19-21: the husband's watcher trail started the `watch` thread (`conceal.watcher.trail` -> `thread-start watch` 19; `frame.camera.plant` -> `thread-continue watch` 20), and at step 21 `ApplyThread` excluded every pair lead-up beat with `thread:watch` (`om.flirt`, `om.leading-question`, `om.proposition`, `om.assumes`, `om.asks-again`, `wife.flirt`, `wife.invites`, `wife.meet-me`, `display.bend/kneel/upskirt`), leaving only the ladder acts (the man's `act.touch.clothed.other` 0.905575 opened `enc:21:2`; the wife's `act.touch.clothed` 0.767115 was the alternative). The watch-lane exemption covered only `IsEscalation` (the `ladder`/`finish` tags), a display-response overture while its debt was owed, and relocations. **D-563** adds `IsPairLeadUpBeat`: a beat bound to exactly the wife and the primary other man and initiated by one of them is independent of the husband's watch and stays watch-lane eligible. Multi-other/group/watcher beats stay out (an `other2` overture is still excluded: `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane`); the ladder keeps its D-241 exemption; the watcher's own take/follow/response survives via `SceneThread.IsWatcherLane`; `watch-yields-to-act` (D-463) and relocation (D-284) are unchanged. A pair lead-up beat that plays starts its own escalation/exposure thread and resolves the watch (as the act did), so the watch is a true concurrent lane. **The flash (operator ruling 2026-12-25):** the bare flash is the offer and is allowed in front of the party; `display_safe_audience(wife, other)` was removed from the four explicit rows (`display.flash.ass`, `display.flash.pussy`, `display.flash.tits`, `display.upskirt.showpussy`), so the visible living-room guests/host no longer block them (pack `drama-core@2.0.5`). The `DisplayAudience`/`display_safe_audience` helper and its unit tests remain in code but no storylet calls it; the `display:explicit-nudity` tag and the display-only vs encounter-exposure separation stay. `[code: StoryletSelector.ApplyThread/IsPairLeadUpBeat; SceneThread.IsWatcherLane; content: 4 explicit rows; journal: 5e1e9345 steps 19-21, 31-32]`

**D-560 (scene-scoped `MayPreferAct`).** `AcceptedAdvanceGate.HasDisplayClearingOvertureSinceClose` scopes the display-clearing act preference on the overture step (`OvertureStep > LastCloseStep`), like `HasAccepted` scopes the accepted advance. Within a scene the display-clearing and accepted-advance preferences still hold; inside an open encounter the open-act continuation (`OpenActCode`) keeps 1.10; after a close the man's act returns to 0.15 until a new accepted advance, so the next encounter opens on the pair's lead-up. A display answered in an earlier scene and cleared by an overture in this scene still grants the preference (scope on the overture, not the answer). `[code: AcceptedAdvanceGate.cs; StoryletSelector.cs 494-495; AgentPolicy.cs Alignment]`

**Evidence [test].** `DisplayResponseSelectionTests.LiveWatch_KeepsThePairsLeadUpBeats`, `TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact` (updated: the pair's overture survives the watch after the debt clears), `DisplayClearingOverture_WithinTheScene_KeepsTheActPreference`, `SceneClose_ResetsTheDisplayClearingActPreference`, `OvertureAfterAClose_StillGrantsTheActPreference`; `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane`; `WatcherTrailTests` (the two D-463 watch-lane tests now pass with the fixture repairs: `advanceResponse` policy + `crossed`). Targeted watch/selector/planner run: **309 passed / 5 failed** - the 5 are the pre-existing `SceneThreadTests` D-513 fixture reds (four synthetic-ladder band gaps; `ALiveWatchThread_DoesNotExcludeTheLadder` now has its band but its manual open scene has no durable encounter/frame). `DramaStepOrchestratorTests` 55/55; content/encounter regression batch 186/189 with the 2 pre-existing `PrivateRouteContentTests` + 1 pre-existing `SceneLoopTests` (placement fixture). No new reds. Pack `drama-core@2.0.4` unchanged by D-560/D-563 (code only). Rebuild + one operator session is the acceptance. `[test; code]`
### 3.2E D-565 - camera beats are their own object lane, not the watch thread (2026-12-25)

The `frame.camera.*` family no longer maps to `watch` and is not a scene thread. `content:camera` makes it kindless
(`SceneThread.KindOf` returns null), `ApplyThread` keeps it eligible under a live watch/escalation/conceal thread, and it
never writes `thread-start`/`continue`/`resolve`, `secret-voyeur-watch`, `watch-response` or a watcher return. The plant
(`camera_plant(holder)`) writes only an armed `camera-planted {holder, loc}` device; `CameraRecordingPass` writes
`recorded` at commit only after an actual `intimacy-step`/`finish` at that place; the separate `frame.camera.found*`
view beat requires `camera_here(husband)` and real footage. D-565 design/scope: [CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md).
D-546 (live watcher keep-hiding) and D-564 (watcher-interference review) are separate. The historical session note above
shows the old watch mapping at `5e1e9345`; that mapping is gone. `[code; test]`

**D-569/D-570 updates.** The view's own once-gate is `camera-viewed {holder}` (not any prior `evidence-found`), the
wife/other roles are reference-only, and the post-encounter away-other-man exclusion does not apply to it. The plant
target is the **anticipated place**: a Public pair plan he saw (a `seen` fact for him at that step) or his own
`evidence-found` note naming exactly one declared place; otherwise the room he is in as the guess. The target must be a
declared, reachable place with an authored surface; the `anticipated-place` relocation moves only the husband when it
differs, and `camera_plant` writes at the beat's `SceneLocationId` (not his pre-step room). The camera may catch nothing
there. On session `14f907b0` the step-7 Public plan and step-5 note name the garden, so step 8 now targets the garden
instead of the living-room. Pack 2.0.8 (view) / 2.0.9 (placement). `[code; journal 14f907b0 steps 5,7,8; test]`

**D-589 update (2026-12-26, session `ec027a37` step 5).** The plant is the husband's action and requires that he at least
suspect the affair: the three `frame.camera.plant*` preconditions require a `husband-stance` whose recorded stances are not
all `unaware`, or a `suspected`/`evidence-found`/`discovered` fact on `{husband, wife}` (a display witness's
`hides-knows` alone is not enough). `ContractBuilder.CameraSubjectClause`/`CameraImpersonationProhibition` name the bound
husband as the camera's owner/actor on his position and forbid the other man from planting (or, on `frame.camera.found*`,
viewing) in his place. The step-5 page had the other man plant the phone while the engine device was the husband's
(`camera-planted {holder: husband}`); the scene contract's "He hides a phone..." had never named him. Pack 2.0.22.
`[code; content; test; journal ec027a37]`
## Contract contradiction audit (2026-12-26; D-576/577/578/579)

The composer's clause sources and the finite conflict matrix are in
[CONTRACT-CONTRADICTION-AUDIT.md](CONTRACT-CONTRADICTION-AUDIT.md). The rules that bind future changes:
- Facade shared-space prohibition (D-241) is skipped for the authored route/relocation beat
  (`content:route`/`content:relocation`; D-535/D-242, D-540); it remains on the non-route facade display/contact beats.
- The D-475 wife-palm private belongs only to the wife-initiated `act.touch.clothed*` variants (D-524/D-573).
- The storylet initiator/content owns the active actor and the control; the other-initiated grind is his (D-577); the
  other-initiated ride stays hers; the target-acceptance clause says "accepts the act".
- The acts are a menu: same code = continue the open act; different code = the new act; the contract says "moves" not
  "escalates"; the journal `how: escalated` is a legacy replacement marker.
- A withdrawal beat (`withdraw('agent')`) is a movement beat: `ContractBuilder` emits `SceneWithdrawalPlaceClause`
  (the departing agent leaves the staged place) instead of the generic stay-put `ScenePlaceClause`, and resolves the
  departing name from the bound role or agent id. The guard rejects a withdraw beat carrying
  `do not move anyone out of it` (D-621u; session `3018b7e7` step 15).
- The `ContractContradictionGuard` (`DRAMA-CFG-006`) fails the known contradictory pairs before the contract is emitted.
  Tests: `ContractBuilderTests` (route, touch private, grind, withdrawal and guard throws), `ActStagingTests`,
  `ActAgencyContentTests`, `AdvanceResponseTests`.


### 7.4 The open-encounter action predicate (D-590f / D-600; `ApplyClosedPairRouteReservation` retired in D-628)

> **D-628 update (2027-01-02):** `ApplyClosedPairRouteReservation` (D-590f) is **retired** (`cover.pair.take`,
> `brief.slip-away.talk`, willing `brief.slip-away*`, and `world.commit.a-private-room` now compete independently via
> `AgentDirector` + `RouteReadiness` + 4-family `ApplyRouteVarietyDamping`). `EvaluateScene` still refuses a route bound
> to another suitor while an encounter is open (`route:not-the-open-pair`), and the `IsOpenEncounterActionCandidate`
> rule below remains load-bearing.

**Do not use a raw `Eligible` flag as "a legal encounter action" in coverage passes.** `closing.arc.*` are world beats
that bind the husband and `cover.pair.slip` is a preserved concealment risk beat (D-580) that is not an open-encounter
action once no matching live thread exists, so `ApplyAlternation`, `ApplyHusbandRotation`, `ApplyRecentRepeatExclusion`,
and `ApplyStatedIntention` must all use `IsOpenEncounterActionCandidate` for their alternative test when an encounter is
open (D-590f; D-600, 2026-12-28, session `1c4895ea` step 8). The predicate excludes `SceneThread.IsWorldBeat`, then
accepts `AdvanceResponse.Act`, a ladder act, a finish, the D-443 entry acts (`act.gaze*`, `act.hand-brush*`, which are
`content:flirt` with no rung code), a husband seam move while the seam is S2 (encounter open) or S3 (fresh departure;
R2-03), and the live thread's own non-world continuation. The open-encounter guard reads
the same predicate. `[code: StoryletSelector.ApplyClosedPairRouteReservation/IsScenePairRoute`;
`StoryletSelector.IsOpenEncounterActionCandidate/ApplyAlternation/ApplyHusbandRotation/ApplyRecentRepeatExclusion/ApplyStatedIntention/EnforceOpenEncounterHasAction`;
`DramaStepPlanner.IsReservedBeat`; tests: `StoryletSelectorTests.ClosedPair_*`,
`StoryletSelectorTests.OpenEncounter_AnotherSuitorsRouteIsNotEligible`,
`SelectionAlternationTests.HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.Alternation_StillAlternatesInAnOpenEncounter_WhenAnAdmissibleActionOfAnotherKindExists`,
`SelectionAlternationTests.StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.StatedIntention_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.RecentRepeat_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.Alternation_CountsAnS3HusbandSeamMoveAsTheAlternativeInAnOpenEncounter`,
`SelectionAlternationTests.HusbandRotation_CountsAnS3HusbandSeamMoveAsTheHusbandAlternativeInAnOpenEncounter`,
`EncounterSeamTests.AnS3HusbandMove_IsEligibleAndNeverThrowsDramaSel002`,
`ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`]

### 7.5 Observable discovery grounding and near-catch witness path (D-592, 2026-12-27)

Discovery never fires from bare co-presence, private/backstory/genesis facts, or ungrounded physical traces. One commit-time
pass — `DiscoveryObservation.Apply` (called in `StateCommitter.ApplyWatcherAndKnowledge` before `AffairSuspicion.Apply`) —
writes `observed-interaction {a: husband, b: wife, c: other, how, source, kind}` (`Engine`/`Backstory`) only when this step
committed a `Public`, non-`Genesis` wife–other-man interaction (`courted` from an `observable:public-exchange` storylet such as
`om.public-banter`, or public `intimacy-step`/`act-in-progress`/`sexual-contact`/`facade-held`) AND an authored spatial witness
path proves the husband could observe it:
- **Visual (`saw`)**: same room, mutual concealment perception (`ConcealmentState.Perceives`), complete `RoomGraph`, and an
  authored husband vantage with a `clear`/`partial` sightline specifically to the beat's `activeCoverZoneId` or to an
  authored `wife`/`other` vantage in that room (never `blocked`, and never an unrelated sightline).
- **Audible (`heard`)**: same room with authored `Sound` in `{Muffled, Carries}` (for `observable:public-exchange`), or
  adjacent room (`LocationDefinition.Adjacent`) with `FrameBands.Audibility == SoundBand.Carries`.

The three discovery lanes stay distinct:
- **Noticing (`discovery.someone-notices*`)** requires `observed-interaction` + husband awareness (`perceptiveness >= 45` and
  `attentiveness >= 45`).
- **Evidence/certainty (`discovery.evidence-appears*`, `discovery.the-question`, `AffairSuspicion` `evidence-found`)** requires
  `observed-interaction`, so physical traces and alibi-contradiction patterns corroborate only and never trigger discovery alone.
- **Near-catch (`discovery.near-catch`)** stays unseen (`how: heard`) and is gated in `StoryletSelector.ApplyNearCatchAdjacency`
  on an actually open act (`ActContinuity.Open != null`, failure `near-catch:no-open-act`) and an authored adjacent sound path
  (`DiscoveryObservation.HasAudibleActPath`, failure `near-catch:no-sound-path`).
`[code: DiscoveryObservation.cs; StateCommitter.cs; AffairSuspicion.cs; StoryletSelector.cs; pack drama-core@2.0.27;
tests: DiscoveryObservationTests, AffairFlingCompleteTests, ThemeFocusActTests, DiscoveryChainTests]`
