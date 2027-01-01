using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: the two journal edits S2 offers.
/// <para>
/// <b>Retry prose</b> re-renders, re-verifies, re-extracts, and re-commits the <em>same</em> committed step with the
/// <em>same</em> plan and draws: the step's journaled <see cref="StepPlan"/> is reused byte for byte, its draws are not
/// redrawn, and only the prose facts it commits can differ. The replacement is journaled as the next attempt at the same
/// step index and the superseded attempt is kept as <c>Truncated</c>.
/// </para>
/// <para>
/// <b>Retry step</b> withdraws the head attempt and plays the step again from the state before it with new draws: the
/// attempt number is raised and <see cref="RandomStreams.AttemptSeed"/> mixes it into the session seed, so the world
/// advance, selection, and checks all draw new values while the journal keeps both attempts distinguishable.
/// </para>
/// <para>
/// Both edits are limited to the <b>head</b> step. Editing an older step would truncate everything after it, which is
/// S6's truncation/editing surface (SLICE-S2 section 1), not S2's.
/// </para>
/// </summary>
public sealed partial class DramaStepOrchestrator
{
    /// <summary>
    /// T-S2-40 / ARCHITECTURE-V2 section 15: re-renders the head step with its journaled plan and draws. The plan JSON and
    /// the draws JSON of the replacement are byte-identical to the superseded attempt's; only the renders, verifier
    /// records, extraction, and the prose facts committed from it change. The state before the step is replayed first and
    /// checked against the attempt's recorded <c>StateHashBefore</c>, so a tampered journal is <c>DRAMA-JRN-001</c> before
    /// any model call.
    /// </summary>
    public Task<DramaStepResult> RetryProseAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default)
        => WithSessionStepGateAsync(
            sessionId,
            () => RetryProseCoreAsync(sessionId, stepIndex, cancellationToken),
            cancellationToken);

    private async Task<DramaStepResult> RetryProseCoreAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var session = await RequireSessionAsync(sessionId, cancellationToken);
        RequireLiveSchema(session);
        RequireRetryable(session, stepIndex);

        var settings = ParseSettings(session);
        var committed = await _journal.LoadCommittedStepsAsync(sessionId, cancellationToken);
        var head = RequireRetriedStep(session, committed, stepIndex);
        if (head.Kind == DramaStepKind.CastAdmission)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {stepIndex} of session '{sessionId}' is a cast admission: it rendered no prose, so there "
                + "is nothing to retry.");
        }

        var catalog = await _catalogBuilder.LoadAsync(session, settings, committed, stepIndex, cancellationToken);
        var presetNotes = await LoadPresetNotesAsync(session, catalog, committed, stepIndex, cancellationToken);
        // D-437 (§0 ruling 11, amended) / D-527 Slice 6C: the retry resolves the same per-agent speech session the first pass used.
        var speechPins = await LoadSpeechSessionAsync(session, committed, stepIndex, cancellationToken);
        var planJson = head.PlanJson ?? throw new DramaConfigurationException(
            "DRAMA-JRN-001",
            $"Step {stepIndex} of session '{sessionId}' has no PlanJson; there is no plan to retry the prose with "
            + "(DRAMA-JRN-001).");
        var plan = DeserializePlan(planJson, stepIndex);
        // STEP 11 — THE CHOOSER: a PASSED activity's step is a montage. It rendered nothing, so there is no prose to
        // retry; its verdict, its sentence and its facts are journaled, and replay re-commits them from the journal
        // instead of re-running the chooser (the verdict is never re-derived).
        if (string.Equals(plan.StoryletId, ArenaMontage.MontageStoryletId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {stepIndex} of session '{sessionId}' is a passed activity (a montage): it rendered no prose, so there "
                + "is nothing to retry. The chooser's verdict is journaled on the plan and replay reproduces the step from "
                + "the journal.");
        }

        var storylet = catalog.RequireStorylet(plan.StoryletId);
        if (storylet.Version != plan.StoryletVersion)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Step {stepIndex} of session '{sessionId}' planned storylet '{plan.StoryletId}' at version "
                + $"{plan.StoryletVersion} but the pinned catalog has version {storylet.Version}; a pinned catalog "
                + "version is authoritative (re-pin is an explicit operator action).");
        }

        var previous = await _replayer.ReplayToAsync(sessionId, stepIndex - 1, cancellationToken);
        if (head.StateHashBefore is null
            || !string.Equals(head.StateHashBefore, previous.StateHash, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} of session '{sessionId}' records state hash before {head.StateHashBefore} but replay "
                + $"of step {stepIndex - 1} recomputes {previous.StateHash} (DRAMA-JRN-001).");
        }

        var before = new List<DramaStepRecord>();
        foreach (var earlierStep in committed)
        {
            if (earlierStep.StepIndex < stepIndex)
            {
                before.Add(earlierStep);
            }
        }

        var recent = BuildRecentWindow(before, catalog);
        // STEP 10: the day boundary is a property of the pre-step facts and the clock, so a retried step reads the same
        // night skip the original plan carried (the plan's own ClockStart..ClockEnd already contains it).
        var retryNightSkip = DayCycle.NightSkipMinutes(catalog.Timeframe, previous.State);
        var (driftState, drift) = RebuildDrift(previous.State, plan, catalog, settings, recent);
        var driftCel = new StateCelView(driftState, settings, catalog.LocationPrivacy, recent);
        // D-574: the retry re-renders the SAME plan, whose positions' contracts already carry the D-161 open-commitment
        // clauses the first render injected. Recompute the same injected list so a verifier miss of one of them is
        // again a missed reminder, not a DRAMA-EXT-001 contradiction (D-367 excludes them from the rung gate).
        var commitmentSettings = catalog.Engine.Commitments
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='EngineSettings' field 'commitments': required for a Drama step; the promise ledger has no default policy.");
        var (retryCommitmentClauses, _) = OpenCommitmentClauses(
            storylet, plan.RoleBindings, driftState, driftCel, commitmentSettings);
        var intentions = IntentionCalculator.Compute(
            new List<AgentRuntime>(driftState.Agents.Values),
            catalog.Storylets,
            driftCel);

        var seed = RandomStreams.AttemptSeed((ulong)session.SeedValue, head.Attempt);
        var checks = CheckResolver.Resolve(new CheckRequest(
            storylet,
            plan.RoleBindings,
            driftCel,
            settings.CrossingPropensityScale,
            seed,
            NextIndex(driftState, CheckResolver.ChecksStream),
            NextIndex(driftState, CheckResolver.NoticingStream)));

        EnsurePlanChecksMatch(stepIndex, checks.Checks, plan.Checks);

        var attempt = await NextAttemptAsync(sessionId, stepIndex, cancellationToken);
        var stepId = BuildStepId(sessionId, stepIndex, attempt);
        var request = ParseRetryRequest(sessionId, head.InputJson);
        var journal = new StepAttempt(
            stepId,
            stepIndex,
            attempt,
            head.Kind,
            head.InputJson,
            previous.StateHash)
        {
            ClockStart = plan.ClockStart,
            ClockEnd = plan.ClockEnd,
            Plan = plan,
        };

        var closing = journal.Kind == DramaStepKind.Closing;
        var opening = journal.Kind == DramaStepKind.Opening;
        var clockEnd = plan.ClockEnd;
        var factIds = CreateFactIdSequence(stepIndex);
        // A retry re-renders the same plan in the SAME place: the plan's recorded location is authoritative, never a
        // fresh derivation from live state (ARCHITECTURE-V2 section 16.1 rule 1). The prologue's place is its own.
        var sceneLocation = opening ? catalog.Prologue.LocationId : RequireSceneLocation(plan);
        var presence = AgentPresence.ForState(driftState, sceneLocation, plan.ArrivedAgentIds);
        var format = ChannelFormat.FromSettings(catalog.Engine.ChannelFormat);
        var intensity = IntensityExecutor.Resolve(
            catalog.Timeframe,
            clockEnd,
            settings.Intensity,
            storylet.Payload.IntensityBand,
            catalog.IntensityRungs,
            // A-41 read from the same pre-step state the original selection saw, so a retry re-renders the plan at the
            // rung the plan was made at rather than drifting with the clock. The privacy is the PLAN's recorded scene,
            // exactly as the first pass read it (section 16.1 rule 1; iteration 6): a retry must not compute a different
            // rung from a different place.
            IntensityExecutor.ReadContext(
                driftCel,
                storylet.Payload,
                plan.RoleBindings,
                ScenePrivacyOf(catalog.Setup.Locations, plan.SceneLocationId)));

        journal.Stage = "views";
        var views = ViewBuilder.Build(new ViewRequest(
            driftState,
            plan.Positions,
            [],
            checks.Noticing,
            plan.RoleBindings,
            storylet.Payload.Contract.CovertActions,
            intentions,
            sceneLocation,
            catalog.Timeframe.HistoryWindow,
            catalog.Voices,
            catalog.FactTypes,
            catalog.Setup,
            plan.ArrivedAgentIds,
            PresetNotes: presetNotes));

        journal.Stage = "prompts";
        var previousWatcherCovers = BuildPreviousWatcherCovers(before, stepIndex);
        var positions = BuildRepairPositions(
            sessionId,
            stepId,
            catalog,
            driftState,
            views,
            plan.Positions,
            request,
            format,
            opening,
            // A retry re-renders the SAME plan, so the moment's clock is the planned clock, exactly as attempt 1 used.
            plan.ClockEnd,
            before,
            stepIndex,
            previousWatcherCovers);

        var renders = new List<RenderRecord>();
        string sceneText = string.Empty;
        string? summaryText = null;
        string? summaryCallId = null;
        // T-S2-38 amendment: the retry re-renders the same plan, so it runs the same prose gate: a contradiction the
        // retry's prose shows is repaired (scene re-render with the feedback), not fatal on the first pass.
        ProseGateState? gate = null;
        // SESSION SURVIVAL (2026-11-22): the named verifier deviations the repair loop committed with, carried to the
        // retry's reconciliation stage (a later block) so they reach the step's journal.
        IReadOnlyList<ProseDeviation> verifierDeviations = [];

        // D-568 7C: the retry reads the SAME journaled frame the first render read — the plan's frame on the opening,
        // the frame the pre-step facts resolve on a continuation. No ResolvePendingFrame, no SceneBudget, no policy
        // resolution runs here; a flagged mode that cannot find its frame fails by name in FacadeVoice.Active.
        var retryFrame = ResolveRetryFrame(plan, driftState, stepIndex, catalog.Engine.RequirePostEncounter());

        if (positions.Count > 0)
        {
            journal.Stage = "render-verify";
            gate = new ProseGateState();
            var gateState = gate;
            var outcome = await _repairLoop.RunAsync(
                new RepairRequest(
                    sessionId,
                    plan with { StepId = stepId },
                    positions,
                    presence,
                    catalog.BoundaryRules,
                    catalog.Policy,
                    format,
                    BuildScenePrompt(
                        catalog,
                        plan,
                        presence,
                        driftState,
                        sceneLocation,
                        opening,
                        BuildSceneMemory(before, stepIndex),
                        journal.Kind == DramaStepKind.Closing,
                        presetNotes,
                        // D-064 part 5: the retry renders under the same state description as the first pass.
                        AffectMoodNotes(driftState, plan.RoleBindings),
                        // D-437: the retry recomputes the same bands from the same plan and state — deterministic, so
                        // the retried prompt carries the SPEECH section the first pass had.
                        speechBands: SpeechBandsFor(
                            catalog,
                            driftState,
                            storylet.Payload,
                            plan.RoleBindings,
                            plan.Encounter,
                            plan.SpeechModes,
                            speechPins,
                            RequireRung(catalog, plan.Rung),
                            IsFinishBeat(storylet),
                            plan.EncounterId,
                            plan.Brief is { SceneOpens: true },
                            retryFrame)),
                    Gate: (pass, ct) => RunProseGateAsync(
                        sessionId,
                        stepId,
                        plan,
                        storylet,
                        catalog,
                        driftState,
                        opening,
                        gateState,
                        pass,
                        // A prose retry is not a validation run: it never applies the harness's presence pin. D-621:
                        // a route-opening retry keeps the plan's placement guard for the same reason as the first pass.
                        ignoreProsePresenceMoves: plan.Brief?.SceneOpens == true,
                        retryCommitmentClauses,
                        ct),
                    Views: views,
                    LocationLabels: LocationLabels(catalog.Setup.Locations),
                    // BOUNDARY-PROSE: same known-sex cast as the primary step path.
                    BoundaryAgents: BoundarySexes.Of(driftState.Agents.Values),
                    // D-315: a movement beat's page may open at the place the arriving agents came from.
                    DepartureLocationIds: DepartureLocationIds(plan, storylet, driftState),
                    // D-379 S4: the same act-defining classification as the primary step path.
                    ActDefiningClauses: ActDefiningClauses.Of(storylet.Payload, plan.Positions),
                    // GROK-PROSE-FIRST (2026-12-28): the retry reads the same previous page the first pass read.
                    PreviousPageText: BuildSceneMemory(before, stepIndex)?.Scene),
                cancellationToken);

            journal.Attempts.AddRange(outcome.Attempts);
            journal.Calls.AddRange(outcome.Calls);

            if (outcome is RepairOutcome.AcceptedWithDeviation acceptedDeviationOutcome)
            {
                verifierDeviations = acceptedDeviationOutcome.Deviations;
            }

            if (outcome is RepairOutcome.Rejected rejected)
            {
                journal.VerificationJson = Serialize(new
                {
                    attempts = journal.Attempts,
                    // GROK-PROSE-FIRST (2026-12-28): the failed retry names the policy that rejected it.
                    verificationProfile = catalog.PolicyProfileId,
                    settingsRevision = catalog.SettingsRevision,
                });
                await JournalFailureAsync(session, journal, rejected.Code, rejected.Message, cancellationToken);
                return DramaStepResult.Failed(stepId, stepIndex, journal.Kind, rejected.Code, rejected.Message);
            }

            if (gate.Reconciliation is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Retried step '{stepId}' committed without the prose gate judging its last pass; the repair loop "
                    + "must run the gate before it returns a committable outcome.");
            }

            renders = new List<RenderRecord>(outcome.Renders);
            sceneText = outcome.Scene;

            journal.Stage = "close";
            var close = await CloseAsync(
                sessionId,
                stepId,
                plan,
                storylet,
                intensity,
                catalog,
                renders,
                outcome.Scene,
                sceneLocation,
                presence,
                driftState,
                cancellationToken);
            if (close is not null)
            {
                journal.Calls.Add(close.Call);
                summaryText = close.Text;
                summaryCallId = close.Call.CallId;
            }

            journal.RendersJson = Serialize(StepProse.From(outcome.Scene, plan.Positions, renders, summaryText));
            // D-192: the summary is a recap, not story prose; it is never boundary-checked or extracted.
        }
        else
        {
            // A step with nothing to render is a time skip - unless it is the prologue or the closing, whose kind is
            // scheduled and must not be rewritten.
            if (journal.Kind == DramaStepKind.Moment)
            {
                journal.Kind = DramaStepKind.TimeSkip;
            }
        }

        var acceptedProseFacts = new List<Fact>();
        var withheldOutcomes = new List<string>();
        if (positions.Count > 0)
        {
            journal.Stage = "reconcile";
            var gatedPass = gate!;
            var extraction = gatedPass.Extraction;
            var extractionDiscards = gatedPass.Discards;
            var extractedFacts = gatedPass.Facts;
            var reconciliation = gatedPass.Reconciliation;
            withheldOutcomes.AddRange(gatedPass.Withheld);

            await EmitAsync(
                sessionId,
                stepId,
                ExtractionResultEvent,
                "Information",
                extraction.Unusable is null
                    ? $"Step {stepIndex} re-extracted {extractedFacts.Count} load-bearing fact(s) and discarded "
                      + $"{extractionDiscards.Count}."
                    : $"Step {stepIndex} re-extraction answer was unreadable after its one repair "
                      + $"({extraction.Unusable.Code}); the step treats it as silence (no facts).",
                new { facts = extractedFacts, discarded = extractionDiscards, unusable = extraction.Unusable },
                cancellationToken);

            foreach (var deviation in reconciliation.Deviations)
            {
                await EmitAsync(
                    sessionId,
                    stepId,
                    ProseDeviationEvent,
                    "Warning",
                    $"Step {stepIndex} accepted a {VerificationClasses.Name(deviation.Class)} prose deviation.",
                    new
                    {
                        agentId = deviation.AgentId,
                        @class = VerificationClasses.Name(deviation.Class),
                        policy = deviation.Policy.ToString(),
                        evidence = deviation.Evidence,
                    },
                    cancellationToken);
            }

            var rejecting = new List<VerificationViolation>();
            foreach (var violation in reconciliation.Violations)
            {
                if (VerificationClasses.ActionFor(catalog.Policy, violation.Class) == VerifierAction.RejectStep)
                {
                    rejecting.Add(violation);
                }
            }

            // SESSION SURVIVAL (2026-11-22), parity with the normal step path: a retried step whose only rejecting
            // violations are the deviable classes commits the plan's decision and journals the deviation instead of
            // failing again. A mixed set (or the planned-pair rule) keeps the DRAMA-EXT-001 failure.
            var committable = ProseDeviations.Committable(reconciliation.Contradictions, rejecting);
            if (rejecting.Count > 0 && committable.Count == 0)
            {
                journal.VerificationJson = Serialize(new
                {
                    attempts = journal.Attempts,
                    // GROK-PROSE-FIRST (2026-12-28): the failed retry names the policy that rejected it.
                    verificationProfile = catalog.PolicyProfileId,
                    settingsRevision = catalog.SettingsRevision,
                    extraction = new
                    {
                        discarded = extractionDiscards,
                        unusable = extraction.Unusable,
                    },
                    reconciliation = new
                    {
                        violations = reconciliation.Violations,
                        deviations = reconciliation.Deviations,
                        rejected = reconciliation.Rejected,
                        withheldOutcomes,
                    },
                });

                var message = BuildReconciliationMessage(stepIndex, rejecting);
                await JournalFailureAsync(session, journal, "DRAMA-EXT-001", message, cancellationToken);
                return DramaStepResult.Failed(stepId, stepIndex, journal.Kind, "DRAMA-EXT-001", message);
            }

            var retryDeviations = new List<ProseDeviation>();
            if (verifierDeviations.Count > 0)
            {
                retryDeviations.AddRange(verifierDeviations);
            }

            // The committable contradictions were already journaled as named deviations by the reconciler and emitted by
            // the loop above; only the verifier-side must-not deviations are new here.

            if (retryDeviations.Count > 0)
            {
                var merged = new List<ProseDeviation>(retryDeviations.Count + reconciliation.Deviations.Count);
                merged.AddRange(retryDeviations);
                merged.AddRange(reconciliation.Deviations);
                reconciliation = reconciliation with { Deviations = merged };
            }

            journal.VerificationJson = Serialize(new
            {
                attempts = journal.Attempts,
                // GROK-PROSE-FIRST (2026-12-28): the effective verification profile and the session-settings revision
                // this retry captured, so journal/replay names the policy that accepted the beat.
                verificationProfile = catalog.PolicyProfileId,
                settingsRevision = catalog.SettingsRevision,
                extraction = new
                {
                    discarded = extractionDiscards,
                    unusable = extraction.Unusable,
                },
                reconciliation = new
                {
                    violations = reconciliation.Violations,
                    deviations = reconciliation.Deviations,
                    rejected = reconciliation.Rejected,
                    withheldOutcomes,
                },
            });

            acceptedProseFacts.AddRange(BuildCommittedFacts(reconciliation.Accepted, plan, factIds));
        }

        journal.Stage = "commit";
        // COHESION STAGE 1: a retried prose step re-commits the SAME plan, so it re-writes the same thread facts from the
        // same pre-step state and the plan's resolved checks. Without this a retry would silently drop the thread record.
        var threadEffects = plan.Picked
            ? []
            : SceneThread.Effects(
                SceneThread.Read(driftState.Facts, plan.StepIndex),
                storylet,
                plan.RoleBindings,
                plan.Checks);
        var displayWitnessEffects = new List<string>();
        if (plan.DisplayWitness is { } displayWitness)
        {
            displayWitnessEffects.AddRange(displayWitness.Effects);
        }

        var husbandWitnessEffects = new List<string>();
        if (plan.HusbandWitness is { } husbandWitness)
        {
            husbandWitnessEffects.AddRange(husbandWitness.Effects);
        }

        // D-446: the retried step re-commits the same engine-authored advance answer from the plan.
        var advanceResponseEffects = new List<string>();
        if (plan.AdvanceResponse is { } advanceResponse)
        {
            advanceResponseEffects.AddRange(advanceResponse.Effects);
        }

        var commit = StateCommitter.Commit(
            new CommitInput(
                driftState,
                plan,
                storylet,
                catalog.FactTypes,
                catalog.Recognizers,
                catalog.Storylets,
                checks.Noticing,
                catalog.Timeframe,
                settings,
                catalog.LocationPrivacy,
                catalog.Locations,
                recent,
                sceneLocation,
                factIds,
                withheldOutcomes,
                catalog.Setup.SceneSatiety,
                [.. threadEffects, .. displayWitnessEffects, .. husbandWitnessEffects, .. advanceResponseEffects],
                // THE PARTY AS CONCURRENT ARENAS: the retried step re-commits the SAME clock, so the same arenas are live
                // (`LiveAt` is a pure read of the plan's own clock) and the room pass reaches the same decision.
                ArenaSchedule.LiveAt(
                    catalog.Setup.Activities,
                    ArenaSchedule.MinuteOfDay(catalog.Timeframe, plan.ClockEnd)),
                retryNightSkip,
                Awareness: catalog.Engine.RequireAwareness(),
                HusbandResponse: catalog.Engine.RequireHusbandResponse(),
                Reasons: catalog.Reasons),
            acceptedProseFacts);

        journal.Stage = "completion";
        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a re-rendered step must reach the same completion DECISION as
        // the step it replaces. A terminal basin still only OFFERS (the offer is on the result, never in state); only the
        // span end schedules. A resumed session's stale head completion is ignored and cleared by this step's delta.
        var completionCleared = CompletionWasCleared(session);
        var completionBase = completionCleared ? commit.State with { Completion = null } : commit.State;
        var completion = CompletionCheck.Evaluate(new CompletionInput(
            completionBase,
            catalog.Timeframe,
            catalog.Storylets,
            closing,
            catalog.Recognizers,
            CompletionCheck.HorizonMinuteOf(catalog.Timeframe, catalog.Setup.Activities)));

        DramaEndingOffer? endingAvailable = null;
        if (completion.Decision == CompletionDecision.EndingAvailable
            && completion.ClosingStoryletId is { } offeredClosing)
        {
            endingAvailable = new DramaEndingOffer(offeredClosing, completion.Reason, completion.BasinKeys);
            await _debugEvents.WriteAsync(
                DramaDebugEvents.EndingAvailableEvent(
                    sessionId,
                    stepId,
                    stepIndex,
                    offeredClosing,
                    completion.BasinKeys,
                    completion.Reason),
                cancellationToken);
        }
        else if (completion.Decision == CompletionDecision.None
            && completion.Reason.Contains("no closing storylet declares", StringComparison.Ordinal))
        {
            // A reached basin with no covering closing is logged, not failed: play continues.
            await _debugEvents.WriteAsync(
                DramaDebugEvents.CompletionDeferredEvent(
                    sessionId,
                    stepId,
                    stepIndex,
                    completion.BasinKeys,
                    completion.Reason),
                cancellationToken);
        }
        else if (completion.Decision == CompletionDecision.ClosingScheduled
            && completion.ClosingStoryletId is { } scheduledClosing)
        {
            // THEME-ARC §5: the ending preference is journaled with its reason.
            await _debugEvents.WriteAsync(
                DramaDebugEvents.CompletionChosenEvent(
                    sessionId,
                    stepId,
                    stepIndex,
                    completion.BasinKeys,
                    scheduledClosing,
                    completion.Reason),
                cancellationToken);
        }

        var finalState = completionBase;
        var completed = false;
        if (completion.Decision == CompletionDecision.ClosingScheduled && completion.Completion is not null)
        {
            finalState = finalState with { Completion = completion.Completion };
        }
        else if (completion.Decision == CompletionDecision.Completed)
        {
            // A re-rendered closing re-commits the schedule it played under (the pre-step state's record); a resumed
            // session has no live schedule left, so its head record is not resurrected.
            var record = completion.Completion;
            if (record is null && closing)
            {
                record = previous.State.Completion;
            }

            if (record is not null)
            {
                finalState = finalState with { Completion = record };
            }

            completed = true;
        }

        var stateHash = StateHasher.Compute(finalState);
        journal.FactsJson = Serialize(commit.NewFacts);
        journal.DeltasJson = DramaJournalDelta.Serialize(DramaJournalDelta.Create(
            BuildDeltas(drift.DimensionUpdates, commit.DimensionUpdates),
            commit.BeliefUpdates,
            commit.Cooldowns,
            commit.Moves,
            finalState.Completion,
            finalState.Arcs,
            reasonUpdates: commit.ReasonUpdates));

        var step = new DramaStepRecord(
            stepId,
            sessionId,
            stepIndex,
            attempt,
            DramaStepStatus.Committed,
            journal.Kind,
            null,
            head.InputJson,
            planJson,
            head.IntentionsJson,
            head.EligibilityJson,
            head.DrawsJson,
            journal.RendersJson,
            journal.VerificationJson,
            journal.FactsJson,
            journal.DeltasJson,
            plan.ClockStart,
            plan.ClockEnd,
            previous.StateHash,
            stateHash,
            null,
            null,
            DateTime.UtcNow);

        await _journal.AppendReplacementStepAsync(step, journal.Calls, finalState, commit.NewFacts, cancellationToken);
        await _journal.WriteBeliefsAsync(sessionId, stepIndex, BeliefRows(commit.BeliefUpdates), cancellationToken);

        await _sessions.UpsertSessionAsync(
            session with
            {
                Status = completed ? DramaSessionStatus.Completed : DramaSessionStatus.Running,
                HeadStepIndex = stepIndex,
                HeadStateHash = stateHash,
                CompletionJson = CompletionJson(finalState.Completion),
                // A re-committed step carries its own completion delta, so a resumed flag has been consumed.
                CompletionCleared = false,
                UpdatedUtc = DateTime.UtcNow,
            },
            cancellationToken);

        await EmitAsync(
            sessionId,
            stepId,
            StepCommittedEvent,
            "Information",
            $"Step {stepIndex} re-rendered (attempt {attempt}) at state hash {stateHash}.",
            new
            {
                stepIndex,
                attempt,
                retry = "prose",
                stateHash,
                summaryCallId,
                durationMs = (int)journal.Clock.ElapsedMilliseconds,
                calls = journal.Calls.Count,
            },
            cancellationToken);

        return new DramaStepResult(
            stepId,
            stepIndex,
            DramaStepStatus.Committed,
            journal.Kind,
            null,
            null,
            stateHash,
            completed,
            null,
            false,
            null,
            endingAvailable);
    }

    /// <summary>
    /// T-S2-40 / ARCHITECTURE-V2 section 15: withdraws the head step and plays it again from the state before it. The
    /// withdrawn attempt keeps its row as <c>Truncated</c>; the new attempt draws on a seed that mixes in its attempt
    /// number, so the clock jitter, selection, and checks all draw new values.
    /// </summary>
    public Task<DramaStepResult> RetryStepAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default)
        => WithSessionStepGateAsync(
            sessionId,
            () => RetryStepCoreAsync(sessionId, stepIndex, cancellationToken),
            cancellationToken);

    private async Task<DramaStepResult> RetryStepCoreAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var session = await RequireSessionAsync(sessionId, cancellationToken);
        RequireLiveSchema(session);
        RequireRetryable(session, stepIndex);

        var committed = await _journal.LoadCommittedStepsAsync(sessionId, cancellationToken);
        var head = RequireRetriedStep(session, committed, stepIndex);
        var isCastAdmission = head.Kind == DramaStepKind.CastAdmission;
        var request = isCastAdmission
            ? DramaStepRequest.Continue(sessionId)
            : ParseRetryRequest(sessionId, head.InputJson);
        var previous = await _replayer.ReplayToAsync(sessionId, stepIndex - 1, cancellationToken);

        var updatedSettingsJson = session.SettingsJson;
        var updatedPinnedCatalogJson = session.PinnedCatalogJson;
        if (isCastAdmission)
        {
            var admissionDelta = RequireCastAdmissionDelta(session, head);
            updatedSettingsJson = StripRolledBackAdmissionFromSettings(session, admissionDelta);
            updatedPinnedCatalogJson = StripRolledBackAdmissionFromPins(session, head.StepIndex, admissionDelta);
        }

        await _journal.TruncateAsync(sessionId, stepIndex, cancellationToken);

        var projectionStepIndex = session.ProjectionStepIndex;
        if (projectionStepIndex > stepIndex - 1)
        {
            projectionStepIndex = stepIndex - 1;
        }

        var rolledBackStatus = stepIndex - 1 == 0
            ? DramaSessionStatus.Ready
            : DramaSessionStatus.Running;

        await _sessions.UpsertSessionAsync(
            session with
            {
                Status = rolledBackStatus,
                PinnedCatalogJson = updatedPinnedCatalogJson,
                SettingsJson = updatedSettingsJson,
                HeadStepIndex = stepIndex - 1,
                HeadStateHash = previous.StateHash,
                ProjectionStepIndex = projectionStepIndex,
                CompletionJson = CompletionJson(previous.State.Completion),
                // The truncation rewinds to a replayed state; its own completion is the live one.
                CompletionCleared = false,
                UpdatedUtc = DateTime.UtcNow,
            },
            cancellationToken);

        return await PlayStepCoreAsync(request, cancellationToken);
    }

    private static CastAdmissionDelta RequireCastAdmissionDelta(
        DramaSessionRecord session,
        DramaStepRecord admissionStep)
    {
        if (string.IsNullOrWhiteSpace(admissionStep.DeltasJson))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"CastAdmission step {admissionStep.StepIndex} of session '{session.SessionId}' has no DeltasJson "
                + "(DRAMA-JRN-001).");
        }

        var delta = DramaJournalDelta.Parse(admissionStep.DeltasJson, admissionStep.StepIndex);
        if (delta.CastAdmission is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"CastAdmission step {admissionStep.StepIndex} of session '{session.SessionId}' has no castAdmission "
                + "payload in DeltasJson (DRAMA-JRN-001).");
        }

        return delta.CastAdmission;
    }

    private static string StripRolledBackAdmissionFromSettings(
        DramaSessionRecord session,
        CastAdmissionDelta admissionDelta)
    {
        var removedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in admissionDelta.AddedCastMembers)
        {
            removedIds.Add(member.AgentId);
        }

        if (removedIds.Count == 0)
        {
            return session.SettingsJson;
        }

        var settings = ParseSettings(session);
        var updatedControl = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal);
        foreach (var pair in settings.AgentControl)
        {
            if (!removedIds.Contains(pair.Key))
            {
                updatedControl[pair.Key] = pair.Value;
            }
        }

        SortedDictionary<string, SessionPresetOverride>? updatedOverrides = null;
        if (settings.PresetOverrides is { Count: > 0 } existingOverrides)
        {
            var filtered = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
            foreach (var pair in existingOverrides)
            {
                if (!removedIds.Contains(pair.Key))
                {
                    filtered[pair.Key] = pair.Value;
                }
            }

            if (filtered.Count > 0)
            {
                updatedOverrides = filtered;
            }
        }

        var updatedSettings = settings with
        {
            AgentControl = updatedControl,
            PresetOverrides = updatedOverrides,
        };
        return Serialize(updatedSettings);
    }

    private static string StripRolledBackAdmissionFromPins(
        DramaSessionRecord session,
        int stepIndex,
        CastAdmissionDelta admissionDelta)
    {
        if (admissionDelta.AddedPinKeys is null || admissionDelta.AddedPinKeys.Count == 0)
        {
            return session.PinnedCatalogJson;
        }

        SortedDictionary<string, SortedDictionary<string, int>>? pinned;
        try
        {
            pinned = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
                session.PinnedCatalogJson,
                DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has unreadable PinnedCatalogJson ({exception.Message}).");
        }

        if (pinned is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no readable PinnedCatalogJson.");
        }

        foreach (var pinKey in admissionDelta.AddedPinKeys)
        {
            if (string.IsNullOrWhiteSpace(pinKey))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"CastAdmission step {stepIndex} of session '{session.SessionId}' contains a blank entry in "
                    + "AddedPinKeys (DRAMA-JRN-001).");
            }

            var separator = pinKey.IndexOf('|');
            if (separator <= 0
                || separator >= pinKey.Length - 1
                || pinKey.IndexOf('|', separator + 1) >= 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"CastAdmission step {stepIndex} of session '{session.SessionId}' contains malformed pin key "
                    + $"'{pinKey}' in AddedPinKeys; expected 'Kind|EntryId' (DRAMA-JRN-001).");
            }

            var kind = pinKey[..separator];
            var entryId = pinKey[(separator + 1)..];
            if (pinned.TryGetValue(kind, out var versions))
            {
                versions.Remove(entryId);
            }
        }

        return Serialize(pinned);
    }

    private static void RequireLiveSchema(DramaSessionRecord session)
    {
        if (session.EngineSchemaVersion != 2)
        {
            throw new DramaConfigurationException(
                "DRAMA-MIG-001",
                $"Session '{session.SessionId}' has EngineSchemaVersion {session.EngineSchemaVersion}; "
                + "only version 2 permits live play. Historical sessions remain replay/inspect-only (DRAMA-MIG-001).");
        }
    }

    /// <summary>
    /// The plan's checks are what makes the step's outcome; re-deriving them from the pre-step state must reproduce the
    /// journaled ones exactly, or the plan (not the prose) is what changed and the retry is refused.
    /// </summary>
    private static void EnsurePlanChecksMatch(
        int stepIndex,
        IReadOnlyList<ResolvedCheck> rederived,
        IReadOnlyList<ResolvedCheck> journaled)
    {
        ArgumentNullException.ThrowIfNull(rederived);
        ArgumentNullException.ThrowIfNull(journaled);

        if (rederived.Count != journaled.Count)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} journals {journaled.Count} resolved check(s) but replay resolves {rederived.Count}; "
                + "the plan was tampered with (DRAMA-JRN-001).");
        }

        for (var i = 0; i < rederived.Count; i++)
        {
            if (rederived[i] != journaled[i])
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Step {stepIndex} journals check '{journaled[i].CheckId}' as '{journaled[i].OutcomeId}' at draw "
                    + $"{journaled[i].Draw} but replay resolves '{rederived[i].OutcomeId}' at draw {rederived[i].Draw}; "
                    + "the plan was tampered with (DRAMA-JRN-001).");
            }
        }
    }

    /// <summary>
    /// Rebuilds the deterministic post-drift state of a journaled step: the clock advance the plan recorded, then the
    /// drift pass over the pre-step state (it draws nothing, so it reproduces exactly). The prose is never part of this
    /// state; it is rendered from it.
    /// </summary>
    private static (DramaState DriftState, DriftResult Drift) RebuildDrift(
        DramaState previousState,
        StepPlan plan,
        DramaStepCatalog catalog,
        SessionSettings settings,
        RecentBeatWindow recent)
    {
        ArgumentNullException.ThrowIfNull(previousState);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(recent);

        var advanced = previousState with { Clock = new WorldClock(plan.ClockEnd) };
        var view = new StateCelView(advanced, settings, catalog.LocationPrivacy, recent);
        var bindings = DriftApplier.BindingsFor(
            catalog.DriftRules,
            new List<AgentRuntime>(advanced.Agents.Values),
            new List<DyadRuntime>(advanced.Dyads.Values),
            new List<CoupleRuntime>(advanced.Couples.Values));
        var elapsedHours = (decimal)(plan.ClockEnd - plan.ClockStart) / 60m;
        var drift = DriftApplier.Apply(
            elapsedHours,
            catalog.DriftRules,
            bindings,
            view,
            plan.StepIndex,
            plan.ClockEnd,
            CreateFactIdSequence(plan.StepIndex));

        var driftState = StateCommitter.ApplyDelta(
            advanced,
            new StateDelta(drift.DimensionUpdates, [], [], [], [], []),
            previousState.StepIndex,
            plan.ClockEnd,
            advanced.Completion,
            []);

        return (driftState, drift);
    }

    private static StepPlan DeserializePlan(string planJson, int stepIndex)
    {
        StepPlan? plan;
        try
        {
            plan = JsonSerializer.Deserialize<StepPlan>(planJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an unreadable PlanJson ({exception.Message}) (DRAMA-JRN-001).");
        }

        if (plan is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an empty PlanJson (DRAMA-JRN-001).");
        }

        return plan;
    }

    /// <summary>
    /// Reads the journaled step input back into a request: a retry replays the same input (operator positions are never
    /// re-generated), so the operator text of the original attempt is what the retried attempt uses.
    /// </summary>
    private static DramaStepRequest ParseRetryRequest(string sessionId, string inputJson)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(inputJson);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{sessionId}' has an unreadable step InputJson ({exception.Message}) (DRAMA-JRN-001).");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Session '{sessionId}' has a step InputJson that is not a JSON object (DRAMA-JRN-001).");
            }

            if (!root.TryGetProperty("operatorPositions", out var positions)
                || positions.ValueKind != JsonValueKind.Object)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Session '{sessionId}' has a step InputJson without an operatorPositions object (DRAMA-JRN-001).");
            }

            var operatorPositions = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var property in positions.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Session '{sessionId}' has a non-string operator position for agent '{property.Name}' "
                        + "(DRAMA-JRN-001).");
                }

                var text = property.Value.GetString();
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"Session '{sessionId}' has an empty operator position for agent '{property.Name}' "
                        + "(DRAMA-JRN-001).");
                }

                operatorPositions[property.Name] = text;
            }

            string? pickedStoryletId = null;
            if (root.TryGetProperty("pickedStoryletId", out var picked)
                && picked.ValueKind == JsonValueKind.String)
            {
                pickedStoryletId = picked.GetString();
            }

            // ENDINGS ARE OFFERED, NOT FORCED: a retry of the take re-takes the ending (the closing is re-resolved at
            // the moment it runs); a retry of any other step replays its input unchanged.
            var endSession = root.TryGetProperty("endSession", out var end)
                && end.ValueKind == JsonValueKind.True;

            return new DramaStepRequest(sessionId, operatorPositions, pickedStoryletId, EndSession: endSession);
        }
    }

    /// <summary>
    /// Both retries are head-only in S2 (an older step's edit truncates everything after it, which is S6): the genesis
    /// seed is immutable, and a <c>Failed</c> session has no step to retry.
    /// </summary>
    private static void RequireRetryable(DramaSessionRecord session, int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (stepIndex < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {stepIndex} of session '{session.SessionId}' is the genesis seed; an accepted genesis seed is "
                + "immutable and no retry replays it (I-19).");
        }

        if (session.HeadStepIndex != stepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Only the head step of session '{session.SessionId}' can be retried (its head is "
                + $"{session.HeadStepIndex}, the request names {stepIndex}); editing an older step truncates the journal "
                + "after it, which is S6's truncation surface, not S2's (ARCHITECTURE-V2 section 15).");
        }

        switch (session.Status)
        {
            case DramaSessionStatus.Ready:
            case DramaSessionStatus.Running:
            case DramaSessionStatus.Completed:
                return;
            case DramaSessionStatus.Genesis:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' is in Genesis; no step has committed to retry (I-19).");
            case DramaSessionStatus.Failed:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' is Failed; it has no committed head step to retry.");
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has unknown status '{session.Status}'.");
        }
    }

    /// <summary>
    /// D-568 7C: the retry's frame is the FIRST render's frame — the plan's frame on the opening, the frame the
    /// pre-step facts resolve on a continuation. No ResolvePendingFrame, no SceneBudget, no policy resolution runs
    /// here; a flagged mode that cannot find its frame fails by name in FacadeVoice.Active.
    /// </summary>
    internal static EncounterFrame? ResolveRetryFrame(
        StepPlan plan,
        DramaState driftState,
        int stepIndex,
        PostEncounterSettings postEncounter)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(driftState);

        var retryScene = SceneSelectionContext.For(
            driftState.Facts,
            driftState.Agents.Values.ToList(),
            stepIndex,
            postEncounter);
        return plan.EncounterFrame ?? retryScene?.Frame;
    }

    private static DramaStepRecord RequireRetriedStep(
        DramaSessionRecord session,
        IReadOnlyList<DramaStepRecord> committed,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(committed);

        for (var i = committed.Count - 1; i >= 0; i--)
        {
            if (committed[i].StepIndex == stepIndex)
            {
                return committed[i];
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-JRN-001",
            $"Session '{session.SessionId}' has no committed step at index {stepIndex}; there is no attempt to retry "
            + "(DRAMA-JRN-001).");
    }
}
