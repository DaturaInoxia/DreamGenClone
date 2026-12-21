using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using DomainGenesisMode = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeedMode;
using RecordGenesisMode = DreamGenClone.Application.RolePlay.Drama.GenesisSeedMode;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 8.1 / B-170 DATA-MODEL 2.4 and 7: the S2 genesis service. It loads the pinned scenario catalog, builds the
/// deterministic draft, calls <c>DramaGenesis</c>, validates and applies the proposal, persists the draft, and on
/// accept journals step 0 (<c>Kind = Genesis</c>) with its state snapshot and backstory facts atomically, marks the seed
/// accepted (immutable from then on), advances the session to Ready, and emits <c>DramaGenesisCompleted</c>. Pin copies
/// an accepted seed into a new session with its step 0. <see cref="DramaSessionService"/> composes this with the step
/// orchestrator behind the <see cref="IDramaSessionService"/> port.
/// </summary>
public sealed class DramaGenesisService
{
    private const string AcceptedByOperator = "Operator";
    private const string AcceptedByAutoAccept = "AutoAccept";

    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly IDramaGenesisClient _genesis;
    private readonly IRolePlayDebugEventSink _debugEvents;
    private readonly GenesisCatalogBuilder _catalogBuilder;
    private readonly DreamGenClone.Application.RolePlay.IWardrobeLeanRuleRepository? _wardrobeLeanRules;

    public DramaGenesisService(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        IDramaGenesisClient genesis,
        IRolePlayDebugEventSink debugEvents,
        GenesisCatalogBuilder catalogBuilder,
        DreamGenClone.Application.RolePlay.IWardrobeLeanRuleRepository? wardrobeLeanRules = null)
    {
        _sessions = sessions;
        _journal = journal;
        _genesis = genesis;
        _debugEvents = debugEvents;
        _catalogBuilder = catalogBuilder;
        _wardrobeLeanRules = wardrobeLeanRules;
    }

    private async Task<IReadOnlyList<DreamGenClone.Domain.RolePlay.WardrobeLeanRule>?> LoadLeanRulesAsync(
        CancellationToken cancellationToken)
    {
        // D-135 (Q6 ruling): the lean is data — role-scoped rows over Drama dimension paths. A deployment with no rule
        // repository carries no lean (documented absence); an empty rule set is the same absence, never a default.
        return _wardrobeLeanRules is null
            ? null
            : await _wardrobeLeanRules.ListAsync(cancellationToken);
    }

    /// <summary>
    /// Re-pins the session's catalog to the versions active now. A session that has committed a played step is refused:
    /// those steps were decided against the old pins, and moving the catalog under them would make the head state
    /// unaccountable. A session still at genesis (draft or accepted, nothing played) can be re-pinned, which is what
    /// lets a content fix reach a session that has not started.
    /// </summary>
    public async Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        var record = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (record is null)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis seed, so there is no pinned catalog to re-pin.");
        }

        // A played session may still be re-pinned. Committed steps are self-contained: their renders, facts, and state
        // are journaled against the versions they ran with, so moving the pins governs the NEXT step only. Refusing here
        // stranded every session that had played once, which is the opposite of what an explicit operator action is for.
        // The console shows what the session last did if a storylet's meaning changed underneath it.

        var seed = DeserializeSeed(record.SeedJson, sessionId);
        var repinned = await _catalogBuilder.RepinToActiveAsync(seed.PinnedCatalog, sessionId, cancellationToken);
        var now = DateTime.UtcNow;

        // Only the session record is written. An accepted genesis seed is immutable by design, and the seed's own pins
        // are not what a step reads: DramaStepCatalogBuilder parses the session's PinnedCatalogJson, so moving that is
        // the whole re-pin. Rewriting the seed would mean mutating an accepted seed for a reason the immutability rule
        // exists to forbid.
        await _sessions.UpsertSessionAsync(
            session with { PinnedCatalogJson = Serialize(repinned), UpdatedUtc = now },
            cancellationToken);

        return seed with { PinnedCatalog = repinned };
    }

    public async Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        RequireDraftable(session);

        var existing = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (existing is not null && existing.Status == GenesisSeedStatus.Accepted)
        {
            throw AcceptedSeedError(sessionId);
        }

        var settings = ParseSettings(session);
        var snapshot = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);
        var draft = GenesisDraftBuilder.Build(snapshot.Input);

        // B-193 8.2: a preset chosen on the session-creation step is the session's configuration, so the draft the next
        // step shows is built from it. The repair re-derives the preset-drawn stats exactly as a review-screen preset
        // change does, so the values previewed after creation are the values step 0 will carry.
        var beforeOverrides = draft;
        (draft, var presetsChanged) = ApplyPresetOverrides(snapshot.Input, draft, settings);
        if (presetsChanged)
        {
            // D-064: a preset override re-samples the preset-drawn dimensions, so the affect seeds have to run again or the
            // session starts with affect derived from a cast it no longer has (measured: libido 47.67 at seed time, 81.34 at
            // play). The seed's own agents are the input; the rules and their provenance are the same ones.
            // D-437 (§0 ruling 11, amended): a SPEECH-only override drives no dimensions, so the re-derivation runs
            // only when a preset actually changed — a speech pin must not re-roll the cast's stats.
            draft = draft with
            {
                Seed = GenesisDraftBuilder.ReapplyAffectSeeds(snapshot.Input, draft.Seed),
            };
        }

        var stepId = GenesisStepId(sessionId);
        var request = new DramaGenesisProposalRequest(
            sessionId,
            stepId,
            session.ScenarioId,
            session.SeedValue,
            draft.Seed,
            GenesisProposalContext.Create(snapshot.Input));

        var result = await _genesis.ProposeAsync(request, cancellationToken);
        if (result.Calls.Count > 0)
        {
            await _journal.AppendLlmCallsAsync(sessionId, result.Calls, cancellationToken);
        }

        var callIds = new List<string>(result.Calls.Count);
        foreach (var call in result.Calls)
        {
            callIds.Add(call.CallId);
        }

        var seed = GenesisSeedAssembler.Apply(snapshot.Input, draft, result.Proposal, callIds);
        await SaveDraftAsync(sessionId, seed, existing, cancellationToken);
        return seed;
    }

    /// <summary>
    /// B-193 8.2: the session-creation step may fix one or both layer presets for a character. Replace those agents' refs
    /// before the proposal and re-derive the preset-drawn stats with the same repair a review-screen preset change uses,
    /// so the values the next step shows are the values step 0 carries. A creation choice the pinned catalog cannot
    /// resolve is <c>GEN-003</c>, never a silently ignored selection.
    /// D-437 (§0 ruling 11, amended): the per-axis speech pins ride the same pass — the second result says whether any
    /// PRESET changed, because only a preset change re-derives dimensions (a speech pin drives none).
    /// </summary>
    private static (GenesisDraft Draft, bool PresetsChanged) ApplyPresetOverrides(
        GenesisInput input,
        GenesisDraft draft,
        SessionSettings settings)
    {
        if (settings.PresetOverrides is not { Count: > 0 } overrides)
        {
            return (draft, false);
        }

        var agents = new List<AgentSeed>(draft.Seed.Agents.Count);
        var changed = false;
        var presetsChanged = false;
        foreach (var agent in draft.Seed.Agents)
        {
            if (!overrides.TryGetValue(agent.AgentId, out var selection))
            {
                agents.Add(agent);
                continue;
            }

            // No override id means "keep the drawn preset" — stated explicitly rather than with ??,
            // because the no-fallback guard forbids silent defaults in the Drama folders.
            var personality = agent.PresetRefs.Personality;
            if (selection.PersonalityPresetId is { } chosenPersonality)
            {
                personality = chosenPersonality;
            }

            var sexualSelf = agent.PresetRefs.SexualSelf;
            if (selection.SexualSelfPresetId is { } chosenSexualSelf)
            {
                sexualSelf = chosenSexualSelf;
            }

            // D-437 (§0 ruling 11, amended 2026-12-18): the per-axis speech pins replace the drawn profile for the
            // session — the effective profile becomes the character's STANDING profile (the operator's direct choice
            // supersedes the option draw), and each pinned axis is the session's baseline. The pin is independent of
            // the preset ids, so a speech-only override is never dropped by the unchanged check below.
            var speechChanged = selection.SpeechVocal is not null
                || selection.SpeechExplicit is not null
                || selection.SpeechAdoration is not null
                || selection.SpeechHusbandReference is not null;
            var speechProfile = agent.SpeechProfile;
            if (speechChanged)
            {
                if (!input.Characters.TryGetValue(agent.CharacterDefinitionId, out var definition)
                    || definition.SpeechProfile is not { } standing)
                {
                    throw new DramaConfigurationException(
                        "GEN-003",
                        $"Agent '{agent.AgentId}' pins session-creation speech axes, but its character definition "
                        + "carries no standing speech profile.");
                }

                speechProfile = standing;
            }

            if (speechChanged && speechProfile is not null)
            {
                // D-512 / D-525: the pinned effective profile must fit the role's adoration and husband-reference
                // ladders (no silent clamp).
                SpeechAdorationRules.Validate(agent.Role, speechProfile.Adoration, agent.AgentId);
                SpeechHusbandReferenceRules.Validate(agent.Role, speechProfile.HusbandReference, agent.AgentId);
            }

            var agentPresetsChanged = !string.Equals(personality, agent.PresetRefs.Personality, StringComparison.Ordinal)
                || !string.Equals(sexualSelf, agent.PresetRefs.SexualSelf, StringComparison.Ordinal);
            var profileChanged = !Equals(speechProfile, agent.SpeechProfile);
            if (!agentPresetsChanged && !profileChanged)
            {
                agents.Add(agent);
                continue;
            }

            if (agentPresetsChanged)
            {
                RequireOverridePreset(input, personality, PresetLayer.Personality, agent);
                RequireOverridePreset(input, sexualSelf, PresetLayer.SexualSelf, agent);
            }

            agents.Add(agent with
            {
                PresetRefs = agentPresetsChanged
                    ? new GenesisPresetRefs(personality, sexualSelf, agent.PresetRefs.Circumstance)
                    : agent.PresetRefs,
                SpeechProfile = profileChanged ? speechProfile : agent.SpeechProfile,
                SpeechVocal = speechChanged ? selection.SpeechVocal : agent.SpeechVocal,
                SpeechExplicit = speechChanged ? selection.SpeechExplicit : agent.SpeechExplicit,
                SpeechAdoration = speechChanged ? selection.SpeechAdoration : agent.SpeechAdoration,
                SpeechHusbandReference = speechChanged
                    ? selection.SpeechHusbandReference
                    : agent.SpeechHusbandReference,
            });
            changed = true;
            presetsChanged |= agentPresetsChanged;
        }

        if (!changed)
        {
            return (draft, false);
        }

        var edited = draft.Seed with { Agents = agents };
        if (!presetsChanged)
        {
            // D-437 (§0 ruling 11, amended): a speech-only override changes no preset, so no dimension is re-derived —
            // the speech profile drives no numbers; the agents' pinned axes and effective profile are the whole change.
            return (draft with { Seed = edited }, false);
        }

        return (draft with { Seed = GenesisProfileRederivation.Apply(input, edited, draft.Seed) }, true);
    }

    private static void RequireOverridePreset(GenesisInput input, string presetId, PresetLayer layer, AgentSeed agent)
    {
        if (!input.Presets.TryGetValue(presetId, out var preset))
        {
            throw new DramaConfigurationException(
                "GEN-003",
                $"Agent '{agent.AgentId}' names session-creation preset '{presetId}', which the pinned catalog does not carry.");
        }

        if (preset.Layer != layer)
        {
            throw new DramaConfigurationException(
                "GEN-003",
                $"Agent '{agent.AgentId}' session-creation preset '{presetId}' has layer {preset.Layer}, expected {layer}.");
        }
    }

    public async Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        }

        var record = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        return DeserializeSeed(record.SeedJson, sessionId);
    }

    public Task<GenesisSeed> EditGenesisDraftAsync(
        string sessionId,
        GenesisSeed seed,
        CancellationToken cancellationToken = default)
        => EditGenesisDraftCoreAsync(sessionId, seed, rederiveProfile: true, cancellationToken);

    /// <summary>
    /// The draft edit shared by the review screen (save/accept/auto-accept, which all validate the in-memory draft)
    /// and the section re-roll. <paramref name="rederiveProfile"/> is the FIX-1 repair: a changed preset selection
    /// re-samples that agent's preset-drawn stats before <see cref="GenesisValidator"/> runs, so a stale value from the
    /// old draw cannot fail GEN-007. The section re-roll passes false because the candidate draft it merges was just
    /// built from the same pinned catalog on its own seeded stream, so its values are already derived.
    /// </summary>
    private async Task<GenesisSeed> EditGenesisDraftCoreAsync(
        string sessionId,
        GenesisSeed seed,
        bool rederiveProfile,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var session = await RequireSessionAsync(sessionId, cancellationToken);
        var existing = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (existing is null)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis draft to edit; create the draft first.");
        }

        if (existing.Status == GenesisSeedStatus.Accepted)
        {
            throw AcceptedSeedError(sessionId);
        }

        GenesisSeedIdentity.RequireMatches(seed, sessionId, session.ScenarioId);
        if (seed.SeedValue != session.SeedValue)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"An edited draft must keep the session seed value {session.SeedValue}.");
        }

        var settings = ParseSettings(session);
        var snapshot = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);
        if (rederiveProfile)
        {
            // A changed preset selection means the draft's stat values may be from the previous draw. Re-derive them
            // from the new selection before validation rejects a value the operator never edited.
            seed = GenesisProfileRederivation.Apply(
                snapshot.Input,
                seed,
                DeserializeSeed(existing.SeedJson, sessionId));

            // D-064 (2026-11-26): the re-derivation above re-samples the preset-drawn dimensions, so an affect seed that was
            // derived from those dimensions is now derived from values the agent no longer has (measured: libido 47.67 at seed
            // time, 81.34 at play). Re-apply the affect seeds to the re-derived values.
            seed = GenesisDraftBuilder.ReapplyAffectSeeds(snapshot.Input, seed);
        }
        else
        {
            // D-064 (2026-11-26): the same rule when the operator edits a DIMENSION directly (the review screen allows it, and
            // the measured crossover suite pins a cast that way). An affect seed derived from libido/receptivity/attachment is
            // stale the moment one of those changes, so it is re-applied - except for an affect dimension the edit set itself,
            // which is the operator's explicit choice and is kept.
            var previous = DeserializeSeed(existing.SeedJson, sessionId);
            var explicitlyEdited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var agent in seed.Agents)
            {
                var before = previous.Agents.FirstOrDefault(candidate => candidate.AgentId == agent.AgentId);
                if (before is null)
                {
                    continue;
                }

                foreach (var pair in agent.Dimensions)
                {
                    if (pair.Key.StartsWith("affect.", StringComparison.Ordinal)
                        && (!before.Dimensions.TryGetValue(pair.Key, out var oldValue) || oldValue != pair.Value))
                    {
                        explicitlyEdited.Add(agent.AgentId + "|" + pair.Key);
                    }
                }
            }

            seed = GenesisDraftBuilder.ReapplyAffectSeeds(snapshot.Input, seed);
            if (explicitlyEdited.Count > 0)
            {
                var restored = new List<AgentSeed>(seed.Agents.Count);
                foreach (var agent in seed.Agents)
                {
                    var before = previous.Agents.FirstOrDefault(candidate => candidate.AgentId == agent.AgentId);
                    if (before is null)
                    {
                        restored.Add(agent);
                        continue;
                    }

                    var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
                    foreach (var pair in before.Dimensions)
                    {
                        if (explicitlyEdited.Contains(agent.AgentId + "|" + pair.Key))
                        {
                            dimensions[pair.Key] = pair.Value;
                        }
                    }

                    restored.Add(agent with { Dimensions = dimensions });
                }

                seed = seed with { Agents = restored };
            }
        }

        GenesisValidator.Validate(snapshot.Input, seed, allowOpenPairs: true);

        // GENESIS-TOLERANT (2026-11-22): a dropped-proposal warning (GEN-W03) is computed when the draft is assembled, so
        // it cannot be re-derived from the seed. Carry the non-derived warnings across a review-screen edit instead of
        // erasing the only record of the dropped fact. The derived warnings are recomputed, so they are not carried.
        var carriedWarnings = seed.Diagnostics
            .Where(diagnostic => !diagnostic.BlocksStart
                && !string.Equals(diagnostic.Code, "GEN-W01", StringComparison.Ordinal)
                && !string.Equals(diagnostic.Code, "GEN-W02", StringComparison.Ordinal))
            .ToList();

        var updated = seed with
        {
            Diagnostics = GenesisDraftBuilder.SeedDiagnostics(snapshot.Input, seed, carriedWarnings),
            AcceptedBy = null,
            AcceptedUtc = null,
        };

        await SaveDraftAsync(sessionId, updated, existing, cancellationToken);
        return updated;
    }

    public Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
        => AcceptCoreAsync(sessionId, AcceptedByOperator, cancellationToken);

    public async Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        var settings = ParseSettings(session);
        if (settings.GenesisMode != GenesisMode.AutoAccept)
        {
            throw new InvalidOperationException(
                $"Session '{sessionId}' is configured for genesis mode {settings.GenesisMode}, so auto-accept is not available.");
        }

        var record = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (record is null)
        {
            await CreateGenesisDraftAsync(sessionId, cancellationToken);
        }

        return await AcceptCoreAsync(sessionId, AcceptedByAutoAccept, cancellationToken);
    }

    /// <summary>
    /// B-193 8.2 / T-S2-56: re-rolls one draft section. A candidate draft is built on the section's own seeded reroll
    /// stream (with a fresh <c>DramaGenesis</c> proposal, so open origins and narrative items stay valid), and only that
    /// section is merged into the current draft; every other section keeps its values. The merged draft is validated and
    /// persisted through <see cref="EditGenesisDraftAsync"/>, so an accepted seed stays immutable and a blocking
    /// diagnostic keeps the accept button disabled.
    /// </summary>
    public async Task<GenesisSeed> RerollSectionAsync(
        string sessionId,
        GenesisReviewSection section,
        CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        RequireDraftable(session);

        var record = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (record is null)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis draft to re-roll; create the draft first.");
        }

        if (record.Status == GenesisSeedStatus.Accepted)
        {
            throw AcceptedSeedError(sessionId);
        }

        var current = DeserializeSeed(record.SeedJson, sessionId);
        var settings = ParseSettings(session);
        var snapshot = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);

        var attempt = GenesisSectionReroll.NextAttempt(current, section);
        var rerollSeedValue = GenesisSectionReroll.RerollSeedValue(current.SeedValue, section, attempt);
        var candidateInput = snapshot.Input with
        {
            SeedValue = rerollSeedValue,
            Mode = current.Mode,
        };

        var draft = GenesisDraftBuilder.Build(candidateInput);
        var stepId = GenesisStepId(sessionId);
        var request = new DramaGenesisProposalRequest(
            sessionId,
            stepId,
            session.ScenarioId,
            rerollSeedValue,
            draft.Seed,
            GenesisProposalContext.Create(candidateInput));

        var result = await _genesis.ProposeAsync(request, cancellationToken);
        if (result.Calls.Count > 0)
        {
            await _journal.AppendLlmCallsAsync(sessionId, result.Calls, cancellationToken);
        }

        var callIds = new List<string>(result.Calls.Count);
        foreach (var call in result.Calls)
        {
            callIds.Add(call.CallId);
        }

        var redraft = GenesisSeedAssembler.Apply(candidateInput, draft, result.Proposal, callIds);
        var merged = GenesisSectionReroll.Apply(snapshot.Input, current, redraft, section, attempt);

        // The re-roll already built its section from the pinned catalog on the section's own seeded stream, so its
        // values are current even when the cast (and therefore the preset selection) is the section being replaced.
        return await EditGenesisDraftCoreAsync(sessionId, merged, rederiveProfile: false, cancellationToken);
    }

    public async Task<GenesisSeed> PinGenesisAsync(
        string sourceSessionId,
        string newSessionId,
        long seedValue,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceSessionId))
        {
            throw new ArgumentException("SourceSessionId is required.", nameof(sourceSessionId));
        }

        if (string.IsNullOrWhiteSpace(newSessionId))
        {
            throw new ArgumentException("NewSessionId is required.", nameof(newSessionId));
        }

        if (string.Equals(sourceSessionId, newSessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException("A pin must create a new session id.", nameof(newSessionId));
        }

        var sourceSession = await RequireSessionAsync(sourceSessionId, cancellationToken);
        var sourceRecord = await _sessions.GetSeedAsync(sourceSessionId, cancellationToken);
        if (sourceRecord is null || sourceRecord.Status != GenesisSeedStatus.Accepted)
        {
            throw new InvalidOperationException(
                $"Session '{sourceSessionId}' has no accepted genesis seed to pin.");
        }

        var existingTarget = await _sessions.GetSessionAsync(newSessionId, cancellationToken);
        if (existingTarget is not null)
        {
            throw new InvalidOperationException($"Session '{newSessionId}' already exists.");
        }

        var sourceSeed = DeserializeSeed(sourceRecord.SeedJson, sourceSessionId);
        var settings = ParseSettings(sourceSession);
        var snapshot = await _catalogBuilder.LoadAsync(sourceSession, settings, cancellationToken);

        var now = DateTime.UtcNow;
        var pinned = sourceSeed with
        {
            SessionId = newSessionId,
            SeedValue = seedValue,
            AcceptedBy = AcceptedByOperator,
            AcceptedUtc = now,
            DerivedFromSessionId = sourceSessionId,
        };

        var pinnedInput = snapshot.Input with
        {
            SessionId = newSessionId,
            SeedValue = seedValue,
            Mode = pinned.Mode,
        };

        GenesisValidator.Validate(pinnedInput, pinned, allowOpenPairs: false);

        var startMinute = StartMinute(snapshot.Timeframe);
        // D-135: the configured lean is read once and passed into BOTH the state build and the step-0 fact list, so the
        // committed journal facts and the state they replay to are the same list (a divergence would be DRAMA-JRN-001).
        var leanRules = await LoadLeanRulesAsync(cancellationToken);
        var state = GenesisStateBuilder.BuildState(pinned, startMinute, snapshot.Setup, leanRules);
        var facts = GenesisStateBuilder.BuildStepZeroFacts(pinned, snapshot.Setup, leanRules);
        var stateHash = StateHasher.Compute(state);
        var stepId = GenesisStepId(newSessionId);
        var step = BuildGenesisStep(newSessionId, pinned, stepId, startMinute, stateHash, facts, now);

        await EnsureGenesisCommittedAsync(step, state, facts, cancellationToken);

        var newSession = sourceSession with
        {
            SessionId = newSessionId,
            SeedValue = seedValue,
            Status = DramaSessionStatus.Ready,
            PinnedCatalogJson = Serialize(pinned.PinnedCatalog),
            HeadStepIndex = 0,
            HeadStateHash = stateHash,
            // Step 0 is journaled and has no transcript row, so the transcript is caught up through genesis.
            ProjectionStepIndex = 0,
            CompletionJson = null,
            UpdatedUtc = now,
            CreatedUtc = now,
        };

        await _sessions.UpsertSessionAsync(newSession, cancellationToken);

        var seedRecord = new DramaGenesisSeedRecord(
            newSessionId,
            GenesisSeedStatus.Accepted,
            ToRecordMode(pinned.Mode),
            Serialize(pinned),
            Serialize(pinned.Diagnostics),
            AcceptedByOperator,
            now,
            sourceSessionId,
            now,
            now);

        await _sessions.UpsertSeedAsync(seedRecord, cancellationToken);
        await EmitCompletedAsync(newSessionId, stepId, pinned, stateHash, cancellationToken);
        return pinned;
    }

    private async Task<GenesisSeed> AcceptCoreAsync(
        string sessionId,
        string acceptedBy,
        CancellationToken cancellationToken)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        var record = await _sessions.GetSeedAsync(sessionId, cancellationToken);
        if (record is null)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis draft to accept; create the draft first.");
        }

        if (session.Status != DramaSessionStatus.Genesis)
        {
            throw new InvalidOperationException(
                $"Session '{sessionId}' is {session.Status}; genesis can only be accepted while the session is in Genesis.");
        }

        if (record.Status == GenesisSeedStatus.Accepted)
        {
            throw AcceptedSeedError(sessionId);
        }

        var seed = DeserializeSeed(record.SeedJson, sessionId);
        var settings = ParseSettings(session);
        var snapshot = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);
        GenesisValidator.Validate(snapshot.Input, seed, allowOpenPairs: false);

        var now = DateTime.UtcNow;
        var startMinute = StartMinute(snapshot.Timeframe);
        var leanRules = await LoadLeanRulesAsync(cancellationToken);
        var state = GenesisStateBuilder.BuildState(seed, startMinute, snapshot.Setup, leanRules);
        var facts = GenesisStateBuilder.BuildStepZeroFacts(seed, snapshot.Setup, leanRules);
        var stateHash = StateHasher.Compute(state);
        var stepId = GenesisStepId(sessionId);
        var step = BuildGenesisStep(sessionId, seed, stepId, startMinute, stateHash, facts, now);

        await EnsureGenesisCommittedAsync(step, state, facts, cancellationToken);

        var accepted = seed with
        {
            AcceptedBy = acceptedBy,
            AcceptedUtc = now,
        };

        var seedRecord = new DramaGenesisSeedRecord(
            sessionId,
            GenesisSeedStatus.Accepted,
            ToRecordMode(accepted.Mode),
            Serialize(accepted),
            Serialize(accepted.Diagnostics),
            acceptedBy,
            now,
            accepted.DerivedFromSessionId,
            record.CreatedUtc,
            now);

        await _sessions.UpsertSeedAsync(seedRecord, cancellationToken);

        var updatedSession = session with
        {
            Status = DramaSessionStatus.Ready,
            PinnedCatalogJson = Serialize(accepted.PinnedCatalog),
            HeadStepIndex = 0,
            HeadStateHash = stateHash,
            // Step 0 is journaled and has no transcript row, so the transcript is caught up through genesis.
            ProjectionStepIndex = 0,
            UpdatedUtc = now,
        };

        await _sessions.UpsertSessionAsync(updatedSession, cancellationToken);
        await EmitCompletedAsync(sessionId, stepId, accepted, stateHash, cancellationToken);
        return accepted;
    }

    private async Task EnsureGenesisCommittedAsync(
        DramaStepRecord step,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken)
    {
        var committed = await _journal.LoadCommittedStepsAsync(step.SessionId, cancellationToken);
        foreach (var existing in committed)
        {
            if (existing.StepIndex == 0 && existing.Kind == DramaStepKind.Genesis)
            {
                return;
            }
        }

        await _journal.AppendGenesisAsync(step, [], state, facts, cancellationToken);
    }

    private static DramaStepRecord BuildGenesisStep(
        string sessionId,
        GenesisSeed seed,
        string stepId,
        int startMinute,
        string stateHash,
        IReadOnlyList<Fact> facts,
        DateTime createdUtc)
    {
        var inputJson = JsonSerializer.Serialize(new
        {
            mode = seed.Mode.ToString(),
            seedValue = seed.SeedValue,
            scenarioId = seed.ScenarioId,
            pinnedCatalog = seed.PinnedCatalog,
        }, DramaJson.Options);

        return new DramaStepRecord(
            stepId,
            sessionId,
            0,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Genesis,
            null,
            inputJson,
            null,
            null,
            null,
            JsonSerializer.Serialize(seed.Draws, DramaJson.Options),
            null,
            null,
            JsonSerializer.Serialize(facts, DramaJson.Options),
            null,
            startMinute,
            startMinute,
            null,
            stateHash,
            null,
            null,
            createdUtc);
    }

    private async Task EmitCompletedAsync(
        string sessionId,
        string stepId,
        GenesisSeed seed,
        string stateHash,
        CancellationToken cancellationToken)
    {
        await _debugEvents.WriteAsync(
            DramaDebugEvents.GenesisCompletedEvent(
                sessionId,
                stepId,
                seed.Mode.ToString(),
                seed.AcceptedBy,
                seed.Diagnostics,
                stateHash),
            cancellationToken);
    }

    private async Task SaveDraftAsync(
        string sessionId,
        GenesisSeed seed,
        DramaGenesisSeedRecord? existing,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var created = now;
        if (existing is not null)
        {
            created = existing.CreatedUtc;
        }

        var record = new DramaGenesisSeedRecord(
            sessionId,
            GenesisSeedStatus.Draft,
            ToRecordMode(seed.Mode),
            Serialize(seed),
            Serialize(seed.Diagnostics),
            null,
            null,
            seed.DerivedFromSessionId,
            created,
            now);

        await _sessions.UpsertSeedAsync(record, cancellationToken);
    }

    private async Task<DramaSessionRecord> RequireSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        }

        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{sessionId}' does not exist; create the session header before genesis.");
        }

        return session;
    }

    private static void RequireDraftable(DramaSessionRecord session)
    {
        if (session.Status != DramaSessionStatus.Genesis)
        {
            throw new InvalidOperationException(
                $"Session '{session.SessionId}' is {session.Status}; a genesis draft can only be created while the session is in Genesis.");
        }
    }

    private static InvalidOperationException AcceptedSeedError(string sessionId)
        => new($"The genesis seed for session '{sessionId}' is accepted and immutable; re-genesis is available by pin only.");

    private static int StartMinute(TimeframeProfile timeframe)
        => WorldAdvancer.StartMinute(timeframe);

    private static string GenesisStepId(string sessionId) => "genesis:" + sessionId;

    private static SessionSettings ParseSettings(DramaSessionRecord session)
    {
        var settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no valid SessionSettings JSON.");
        }

        return settings;
    }

    private static GenesisSeed DeserializeSeed(string seedJson, string sessionId)
    {
        var seed = JsonSerializer.Deserialize<GenesisSeed>(seedJson, DramaJson.Options);
        if (seed is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' has an unreadable GenesisSeed JSON.");
        }

        return seed;
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, DramaJson.Options);

    private static RecordGenesisMode ToRecordMode(DomainGenesisMode mode)
    {
        return mode switch
        {
            DomainGenesisMode.Review => RecordGenesisMode.Review,
            DomainGenesisMode.AutoAccept => RecordGenesisMode.AutoAccept,
            DomainGenesisMode.Interview => RecordGenesisMode.Interview,
            _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown genesis seed mode '{mode}'."),
        };
    }
}
