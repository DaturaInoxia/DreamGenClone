using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): atomic mid-session cast introduction service.
/// Serializes on the same per-session step gate as <see cref="DramaStepOrchestrator"/>, loads effective cast state via
/// <see cref="DramaStepPlanner.EffectiveSetupAt"/>, delegates pure deterministic state/dyad/reason/wardrobe/fact
/// initialization to <see cref="CastAdmissionBuilder.Build"/>, extends <c>PinnedCatalogJson</c> without downgrading
/// existing pins, updates <c>SettingsJson</c>, and commits a <see cref="DramaStepKind.CastAdmission"/> journal step.
/// </summary>
public sealed class DramaCastAdmissionService
{
    public const string CastAdmissionStoryletId = "cast.admission";
    public const string CastAdmittedDebugEventKind = "DramaCastAdmitted";

    private const string GlobalScope = "Global";
    private const string EngineSettingsId = "engine";

    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly IDramaCatalogStore _catalog;
    private readonly IScenarioService _scenarios;
    private readonly ICharacterProfileService _profiles;
    private readonly ICharacterWardrobeReadinessResolver _wardrobeReadiness;
    private readonly IRolePlayDebugEventSink _debugEvents;
    private readonly IWardrobeLeanRuleRepository? _wardrobeLeanRules;

    public DramaCastAdmissionService(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        IDramaCatalogStore catalog,
        IScenarioService scenarios,
        ICharacterProfileService profiles,
        ICharacterWardrobeReadinessResolver wardrobeReadiness,
        IRolePlayDebugEventSink debugEvents,
        IWardrobeLeanRuleRepository? wardrobeLeanRules = null)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _scenarios = scenarios ?? throw new ArgumentNullException(nameof(scenarios));
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _wardrobeReadiness = wardrobeReadiness ?? throw new ArgumentNullException(nameof(wardrobeReadiness));
        _debugEvents = debugEvents ?? throw new ArgumentNullException(nameof(debugEvents));
        _wardrobeLeanRules = wardrobeLeanRules;
    }

    public async Task<DramaCastAdmissionOptions> LoadCastAdmissionOptionsAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var session = await RequireSessionAsync(sessionId, cancellationToken);
        RequireAdmissibleSession(session);

        var head = await LoadHeadStateAsync(session, cancellationToken);
        var committedSteps = await _journal.LoadCommittedStepsAsync(sessionId, cancellationToken);
        var baseSetup = await LoadBaseSetupAsync(session, cancellationToken);
        var admissions = DramaStepCatalogBuilder.ExtractCastAdmissions(committedSteps);
        var effectiveSetup = admissions.Count > 0
            ? DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, head.StepIndex)
            : baseSetup;

        ScenarioCastValidator.Validate(effectiveSetup, session.ScenarioId);
        var maxOtherMen = effectiveSetup.MaxOtherMen!.Value;
        var currentOtherManCount = CountOtherMen(head);
        var canAdmit = currentOtherManCount < maxOtherMen;

        var scenario = await _scenarios.GetScenarioAsync(session.ScenarioId);
        var activeDefinitions = await LoadActiveCharacterDefinitionsAsync(session.ScenarioId, cancellationToken);
        var labels = await GenesisReviewLabelsLoader.LoadAsync(_catalog, session.ScenarioId, cancellationToken);

        var candidates = BuildCandidateOptions(scenario, effectiveSetup, head, activeDefinitions, labels);
        var personalityPresets = BuildPresetOptions(labels, PresetLayer.Personality);
        var sexualSelfPresets = BuildPresetOptions(labels, PresetLayer.SexualSelf);
        var originTypes = BuildOriginOptions(labels);
        var requiredPartners = BuildRequiredPartners(effectiveSetup, head);
        var locations = BuildLocationOptions(effectiveSetup);

        return new DramaCastAdmissionOptions(
            session.SessionId,
            session.ScenarioId,
            currentOtherManCount,
            maxOtherMen,
            canAdmit,
            candidates,
            personalityPresets,
            sexualSelfPresets,
            originTypes,
            requiredPartners,
            locations,
            BuildVocalChoices(),
            BuildExplicitChoices(),
            BuildPussyAdorationChoices(),
            BuildHusbandReferenceChoices());
    }

    public Task<DramaCastAdmissionResult> AdmitOtherManAsync(
        DramaCastAdmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);

        return DramaStepOrchestrator.WithSessionStepGateAsync(
            request.SessionId,
            () => AdmitOtherManCoreAsync(request, cancellationToken),
            cancellationToken);
    }

    private async Task<DramaCastAdmissionResult> AdmitOtherManCoreAsync(
        DramaCastAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        var session = await RequireSessionAsync(request.SessionId, cancellationToken);
        RequireAdmissibleSession(session);

        var settings = ParseSettings(session);
        var pinned = ParsePinned(session);
        var head = await LoadHeadStateAsync(session, cancellationToken);
        if (head.StepIndex != session.HeadStepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{session.SessionId}' records head step {session.HeadStepIndex}, but head state is at step "
                + $"{head.StepIndex} (DRAMA-JRN-001).");
        }

        var committedSteps = await _journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken);
        var baseSetup = await LoadBaseSetupAsync(session, cancellationToken);
        var admissions = DramaStepCatalogBuilder.ExtractCastAdmissions(committedSteps);
        var effectiveSetup = admissions.Count > 0
            ? DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, head.StepIndex)
            : baseSetup;

        ScenarioCastValidator.Validate(effectiveSetup, session.ScenarioId);

        ValidateBasicRequestFields(request);
        var maxOtherMen = effectiveSetup.MaxOtherMen!.Value;
        var currentOtherManCount = CountOtherMen(head);
        if (currentOtherManCount >= maxOtherMen)
        {
            var castIds = string.Join(
                ", ",
                effectiveSetup.Cast
                    .Where(member => DramaRoles.IsOtherMan(member.Role))
                    .Select(member => member.AgentId)
                    .Append(request.AgentId)
                    .OrderBy(id => id, StringComparer.Ordinal));
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Scenario='{session.ScenarioId}', Field='maxOtherMen': admitting '{request.AgentId}' would raise the "
                + $"other-man count to {currentOtherManCount + 1}, exceeding maxOtherMen={maxOtherMen} "
                + $"(cast=[{castIds}]).");
        }

        if (head.Agents.ContainsKey(request.AgentId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{request.AgentId}' already exists in committed state.Agents.");
        }

        ValidateRequiredPartnersPresent(head, request);

        var scenarioId = session.ScenarioId;
        var engineEntries = await LoadScopedEntriesAsync(CatalogKinds.EngineSettings, scenarioId, cancellationToken);
        var engine = ParseRequired<EngineSettings>(CatalogKinds.EngineSettings, EngineSettingsId, engineEntries);

        var characterEntries = await LoadScopedEntriesAsync(CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        var existingCastCharacterEntries = new List<DramaCatalogEntry>(effectiveSetup.Cast.Count);
        foreach (var member in effectiveSetup.Cast)
        {
            var castDefEntry = await RequireActiveCatalogEntryAsync(
                CatalogKinds.CharacterDefinition,
                member.CharacterDefinitionId,
                scenarioId,
                characterEntries,
                cancellationToken);
            existingCastCharacterEntries.Add(castDefEntry);
        }

        var candidateDefEntry = await RequireActiveCatalogEntryAsync(
            CatalogKinds.CharacterDefinition,
            request.CharacterDefinitionId,
            scenarioId,
            characterEntries,
            cancellationToken);

        var presetEntries = await LoadScopedEntriesAsync(CatalogKinds.CharacterPreset, scenarioId, cancellationToken);
        var personalityEntry = await RequireActiveCatalogEntryAsync(
            CatalogKinds.CharacterPreset,
            request.PersonalityPresetId,
            scenarioId,
            presetEntries,
            cancellationToken);
        var sexualSelfEntry = await RequireActiveCatalogEntryAsync(
            CatalogKinds.CharacterPreset,
            request.SexualSelfPresetId,
            scenarioId,
            presetEntries,
            cancellationToken);
        DramaCatalogEntry? circumstanceEntry = null;
        if (!string.IsNullOrWhiteSpace(request.CircumstancePresetId))
        {
            circumstanceEntry = await RequireActiveCatalogEntryAsync(
                CatalogKinds.CharacterPreset,
                request.CircumstancePresetId.Trim(),
                scenarioId,
                presetEntries,
                cancellationToken);
        }

        var originEntries = await LoadScopedEntriesAsync(CatalogKinds.OriginType, scenarioId, cancellationToken);
        var referencedOriginEntries = new List<DramaCatalogEntry>();
        var seenOriginIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in request.PairOrigins)
        {
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"DQ-18=A requires an explicit authored OriginType for pair ('{pair.Key}', '{request.AgentId}'); "
                    + "blank origin is not defaulted.");
            }

            var originId = pair.Value.Trim();
            if (seenOriginIds.Add(originId))
            {
                var originEntry = await RequireActiveCatalogEntryAsync(
                    CatalogKinds.OriginType,
                    originId,
                    scenarioId,
                    originEntries,
                    cancellationToken);
                referencedOriginEntries.Add(originEntry);
            }
        }

        var characterBoundaryScopes = new[]
        {
            "Character:" + request.AgentId,
            "Character:" + request.CharacterDefinitionId,
        };
        var characterBoundaryEntries = await LoadScopedOnlyAsync(
            CatalogKinds.BoundaryRule,
            characterBoundaryScopes,
            cancellationToken);

        var genesisRuleEntries = await LoadScopedEntriesAsync(CatalogKinds.GenesisRule, scenarioId, cancellationToken);
        var compatibilityEntries = await LoadScopedEntriesAsync(CatalogKinds.CompatibilityRule, scenarioId, cancellationToken);
        var factTypeEntries = await LoadScopedEntriesAsync(CatalogKinds.FactType, scenarioId, cancellationToken);
        var castAdmittedFactTypeEntry = await RequireActiveCatalogEntryAsync(
            CatalogKinds.FactType,
            CastAdmissionBuilder.CastAdmittedFactType,
            scenarioId,
            factTypeEntries,
            cancellationToken);
        var reasonEntries = await LoadScopedEntriesAsync(CatalogKinds.ReasonDefinition, scenarioId, cancellationToken);
        var roleEntries = await LoadScopedEntriesAsync(CatalogKinds.RoleDefinition, scenarioId, cancellationToken);

        // Validate DimensionDefinition payloads exist cleanly in the active catalog scope.
        var dimensionEntries = await LoadScopedEntriesAsync(CatalogKinds.DimensionDefinition, scenarioId, cancellationToken);
        foreach (var entry in dimensionEntries.Values)
        {
            Parse<DimensionDefinition>(CatalogKinds.DimensionDefinition, entry);
        }

        // Full pin-drift validation before invoking CastAdmissionBuilder.Build: every loaded catalog kind must agree
        // with session.PinnedCatalogJson (DRAMA-CFG-001 on any missing required pin or version drift).
        RequirePinnedAll(pinned, CatalogKinds.EngineSettings, engineEntries.Values, session.SessionId);
        RequirePinnedAll(pinned, CatalogKinds.GenesisRule, genesisRuleEntries.Values, session.SessionId);
        RequirePinnedAll(pinned, CatalogKinds.CompatibilityRule, compatibilityEntries.Values, session.SessionId);
        RequirePinnedAll(pinned, CatalogKinds.ReasonDefinition, reasonEntries.Values, session.SessionId);
        RequirePinnedAll(pinned, CatalogKinds.RoleDefinition, roleEntries.Values, session.SessionId);
        RequirePinnedAll(pinned, CatalogKinds.CharacterDefinition, existingCastCharacterEntries, session.SessionId);
        RequirePinnedIfPresent(pinned, CatalogKinds.CharacterDefinition, characterEntries.Values, session.SessionId);
        RequirePinnedIfPresent(pinned, CatalogKinds.FactType, factTypeEntries.Values, session.SessionId);
        RequirePinnedIfPresent(pinned, CatalogKinds.DimensionDefinition, dimensionEntries.Values, session.SessionId);
        RequirePinnedIfPresent(pinned, CatalogKinds.CharacterPreset, presetEntries.Values, session.SessionId);
        RequirePinnedIfPresent(pinned, CatalogKinds.OriginType, originEntries.Values, session.SessionId);

        // Extend PinnedCatalogJson additively before state build so version drift on any already-pinned entry fails
        // fast with DRAMA-CFG-001 without downgrading or silently re-pinning existing versions, and record exact
        // newly inserted "Kind|EntryId" keys for truncation rollback.
        var (extendedPins, addedPinKeys) = ExtendPinnedCatalog(
            pinned,
            session.SessionId,
            candidateDefEntry,
            personalityEntry,
            sexualSelfEntry,
            circumstanceEntry,
            referencedOriginEntries,
            characterBoundaryEntries.Values,
            castAdmittedFactTypeEntry);

        var characters = ParseAll<CharacterDefinition>(CatalogKinds.CharacterDefinition, characterEntries);
        var presets = ResolvePresetEngineRoles(
            ParseAll<CharacterPreset>(CatalogKinds.CharacterPreset, presetEntries),
            ParseAll<RoleDefinition>(CatalogKinds.RoleDefinition, roleEntries));
        var originTypes = ParseAll<OriginType>(CatalogKinds.OriginType, originEntries);
        var genesisRules = ParseAll<GenesisRule>(CatalogKinds.GenesisRule, genesisRuleEntries);
        var compatibilityRules = ParseAll<CompatibilityRule>(CatalogKinds.CompatibilityRule, compatibilityEntries);
        var factTypes = ParseAll<FactType>(CatalogKinds.FactType, factTypeEntries);
        var reasons = ParseAll<ReasonDefinition>(CatalogKinds.ReasonDefinition, reasonEntries);

        var scenario = await _scenarios.GetScenarioAsync(scenarioId);
        var displayName = ResolveCandidateDisplayName(request, scenario, candidateDefEntry);
        var (voyeur, body, wardrobe) = await ResolveCandidatePhysicalAndWardrobeAsync(
            scenario,
            scenarioId,
            request.AgentId,
            displayName,
            request.CharacterDefinitionId,
            effectiveSetup,
            cancellationToken);

        IReadOnlyList<WardrobeLeanRule>? wardrobeLeanRules = null;
        if (_wardrobeLeanRules is not null)
        {
            wardrobeLeanRules = await _wardrobeLeanRules.ListAsync(cancellationToken);
        }

        var normalizedOrigins = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in request.PairOrigins)
        {
            normalizedOrigins[pair.Key] = pair.Value.Trim();
        }

        string? normalizedCircumstance = null;
        if (!string.IsNullOrWhiteSpace(request.CircumstancePresetId))
        {
            normalizedCircumstance = request.CircumstancePresetId.Trim();
        }

        var candidate = new CastAdmissionCandidate(
            request.AgentId,
            displayName,
            request.CharacterDefinitionId,
            DramaRoles.Other,
            Principal: true,
            CastControl.Engine,
            request.PersonalityPresetId.Trim(),
            request.SexualSelfPresetId.Trim(),
            request.ArrivalLocationId,
            normalizedOrigins,
            OffStage: request.OffStage,
            CircumstancePresetId: normalizedCircumstance,
            SpeechVocal: request.SpeechVocal,
            SpeechExplicit: request.SpeechExplicit,
            SpeechAdoration: request.SpeechAdoration,
            SpeechHusbandReference: request.SpeechHusbandReference,
            Voyeur: voyeur,
            Body: body,
            Wardrobe: wardrobe);

        var admissionStepIndex = head.StepIndex + 1;
        var clockMinute = head.Clock.Minute;
        var admissionInput = new CastAdmissionInput(
            session.EngineSchemaVersion,
            scenarioId,
            session.SeedValue,
            admissionStepIndex,
            clockMinute,
            head,
            effectiveSetup,
            settings,
            engine,
            characters,
            presets,
            originTypes,
            genesisRules,
            compatibilityRules,
            factTypes,
            reasons,
            candidate,
            wardrobeLeanRules);

        var build = CastAdmissionBuilder.Build(admissionInput);

        var updatedSettings = UpdateSettingsForAdmission(settings, candidate);

        var attempt = await NextAttemptAsync(session.SessionId, admissionStepIndex, cancellationToken);
        var stepId = $"{session.SessionId}:step:{admissionStepIndex}:a{attempt}";
        string? parentStepId = null;
        if (committedSteps.Count > 0)
        {
            parentStepId = committedSteps[^1].StepId;
        }

        var admittedLocation = build.State.Agents[candidate.AgentId].LocationId;
        var planLocation = admittedLocation is null ? LocationVocabulary.OffStageId : admittedLocation;
        IReadOnlyList<string> arrivedIds = admittedLocation is null ? [] : [candidate.AgentId];

        var admissionPlan = new StepPlan(
            StepId: stepId,
            StepIndex: admissionStepIndex,
            ClockStart: clockMinute,
            ClockEnd: clockMinute,
            StoryletId: CastAdmissionStoryletId,
            StoryletVersion: 1,
            SceneLocationId: planLocation,
            ArrivedAgentIds: arrivedIds,
            RoleBindings: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Other] = candidate.AgentId,
            },
            Checks: [],
            Positions: [],
            Rung: 0,
            TempoId: string.Empty,
            Draws: build.Draws);

        var inputJson = JsonSerializer.Serialize(
            new
            {
                kind = "castAdmission",
                operatorPositions = new SortedDictionary<string, string>(StringComparer.Ordinal),
                agentId = candidate.AgentId,
                displayName = candidate.DisplayName,
                characterDefinitionId = candidate.CharacterDefinitionId,
                personalityPresetId = candidate.PersonalityPresetId,
                sexualSelfPresetId = candidate.SexualSelfPresetId,
                circumstancePresetId = candidate.CircumstancePresetId,
                arrivalLocationId = admittedLocation,
                offStage = admittedLocation is null,
                pairOrigins = normalizedOrigins,
                speechVocal = candidate.SpeechVocal,
                speechExplicit = candidate.SpeechExplicit,
                speechAdoration = candidate.SpeechAdoration?.ToString(),
                speechHusbandReference = candidate.SpeechHusbandReference?.ToString(),
            },
            DramaJson.Options);

        var journalDelta = addedPinKeys.Count > 0
            ? build.JournalDelta with
            {
                CastAdmission = build.AdmissionDelta with { AddedPinKeys = addedPinKeys },
            }
            : build.JournalDelta;

        var now = DateTime.UtcNow;
        var stepRecord = new DramaStepRecord(
            stepId,
            session.SessionId,
            admissionStepIndex,
            attempt,
            DramaStepStatus.Committed,
            DramaStepKind.CastAdmission,
            parentStepId,
            inputJson,
            JsonSerializer.Serialize(admissionPlan, DramaJson.Options),
            IntentionsJson: null,
            EligibilityJson: null,
            JsonSerializer.Serialize(build.Draws, DramaJson.Options),
            RendersJson: null,
            VerificationJson: null,
            JsonSerializer.Serialize(build.Facts, DramaJson.Options),
            DramaJournalDelta.Serialize(journalDelta),
            clockMinute,
            clockMinute,
            build.StateHashBefore,
            build.StateHashAfter,
            FailureJson: null,
            TurnId: null,
            now);

        var nextProjectionIndex = session.ProjectionStepIndex;
        if (session.ProjectionStepIndex == session.HeadStepIndex)
        {
            nextProjectionIndex = admissionStepIndex;
        }

        var updatedSession = session with
        {
            PinnedCatalogJson = JsonSerializer.Serialize(extendedPins, DramaJson.Options),
            SettingsJson = JsonSerializer.Serialize(updatedSettings, DramaJson.Options),
            HeadStepIndex = admissionStepIndex,
            HeadStateHash = build.StateHashAfter,
            ProjectionStepIndex = nextProjectionIndex,
            UpdatedUtc = now,
        };

        await _journal.AppendCommittedStepAndUpdateSessionAsync(
            stepRecord,
            [],
            build.State,
            build.Facts,
            updatedSession,
            cancellationToken);

        await _debugEvents.WriteAsync(
            new RolePlayDebugEventRecord
            {
                SessionId = session.SessionId,
                CorrelationId = stepId,
                EventKind = CastAdmittedDebugEventKind,
                Severity = "Information",
                ActorName = candidate.DisplayName,
                Summary = $"Step {admissionStepIndex} admitted other man '{candidate.DisplayName}' at '{planLocation}'.",
                MetadataJson = JsonSerializer.Serialize(
                    new
                    {
                        stepIndex = admissionStepIndex,
                        stepId,
                        agentId = candidate.AgentId,
                        characterDefinitionId = candidate.CharacterDefinitionId,
                        personalityPresetId = candidate.PersonalityPresetId,
                        sexualSelfPresetId = candidate.SexualSelfPresetId,
                        locationId = planLocation,
                        stateHashAfter = build.StateHashAfter,
                    },
                    DramaJson.Options),
                CreatedUtc = now,
            },
            cancellationToken);

        return new DramaCastAdmissionResult(
            stepId,
            admissionStepIndex,
            candidate.AgentId,
            candidate.DisplayName,
            admittedLocation,
            build.StateHashBefore,
            build.StateHashAfter,
            CountOtherMen(build.State),
            maxOtherMen);
    }

    // --- Validation & session loading helpers. ---

    private async Task<DramaSessionRecord> RequireSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{sessionId}' does not exist; create the session and accept genesis first.");
        }

        return session;
    }

    private static void RequireAdmissibleSession(DramaSessionRecord session)
    {
        if (session.EngineSchemaVersion != CastAdmissionBuilder.RequiredSchemaVersion)
        {
            throw new DramaConfigurationException(
                "DRAMA-MIG-001",
                $"Mid-session cast admission requires EngineSchemaVersion {CastAdmissionBuilder.RequiredSchemaVersion}, "
                + $"but session '{session.SessionId}' has EngineSchemaVersion {session.EngineSchemaVersion} "
                + "(DRAMA-MIG-001).");
        }

        if (session.Status is not (DramaSessionStatus.Ready or DramaSessionStatus.Running))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has status '{session.Status}'; mid-session cast admission is permitted "
                + "only when the session is Ready or Running.");
        }
    }

    private static void ValidateBasicRequestFields(DramaCastAdmissionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AgentId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='agentId': choose an authored character to introduce.");
        }

        if (string.IsNullOrWhiteSpace(request.CharacterDefinitionId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{request.AgentId}', Field='characterDefinitionId': an active CharacterDefinition is required (O-14).");
        }

        if (string.IsNullOrWhiteSpace(request.PersonalityPresetId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{request.AgentId}', Field='personalityPresetId': choose a Personality preset.");
        }

        if (string.IsNullOrWhiteSpace(request.SexualSelfPresetId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{request.AgentId}', Field='sexualSelfPresetId': choose a Sexual-Self preset.");
        }

        if (request.PairOrigins is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{request.AgentId}', Field='pairOrigins': explicit partner origins are required (DQ-18=A).");
        }
    }

    private static void ValidateRequiredPartnersPresent(DramaState head, DramaCastAdmissionRequest request)
    {
        foreach (var pair in head.Agents)
        {
            var agent = pair.Value;
            if (!string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal)
                && !string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && !DramaRoles.IsOtherMan(agent.Role))
            {
                continue;
            }

            if (!request.PairOrigins.TryGetValue(agent.AgentId, out var originId)
                || string.IsNullOrWhiteSpace(originId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"DQ-18=A requires an explicit authored OriginType for pair ('{agent.AgentId}' [{agent.Role}], "
                    + $"'{request.AgentId}'); missing origin is not defaulted.");
            }
        }
    }

    private async Task<DramaState> LoadHeadStateAsync(
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        if (session.HeadStepIndex < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no committed head step; accept genesis before admitting cast (I-19).");
        }

        var head = await _journal.LoadHeadAsync(session.SessionId, cancellationToken);
        if (head is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{session.SessionId}' has no state snapshot; step 0 must commit one before cast admission.");
        }

        DramaState state;
        try
        {
            state = JsonSerializer.Deserialize<DramaState>(head.Snapshot.StateJson, DramaJson.Options)
                ?? throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Snapshot at step {head.Snapshot.StepIndex} of session '{session.SessionId}' has no state (DRAMA-JRN-001).");
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Snapshot at step {head.Snapshot.StepIndex} of session '{session.SessionId}' is unreadable "
                + $"({exception.Message}) (DRAMA-JRN-001).");
        }

        if (head.DeltasSinceSnapshot.Count == 0)
        {
            return state.NormaliseFactArgs();
        }

        var replaySteps = new List<JournalReplayStep>(head.DeltasSinceSnapshot.Count);
        foreach (var step in head.DeltasSinceSnapshot)
        {
            replaySteps.Add(new JournalReplayStep(
                step.StepIndex,
                step.ClockEnd,
                step.StateHashBefore,
                step.StateHashAfter,
                step.DeltasJson,
                step.FactsJson,
                step.DrawsJson));
        }

        return JournalReplay.Apply(state, head.Snapshot.StepIndex, replaySteps).State.NormaliseFactArgs();
    }

    private async Task<ScenarioSetup> LoadBaseSetupAsync(
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(session.ResolvedSetupJson))
        {
            ScenarioSetup? resolved;
            try
            {
                resolved = JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options);
            }
            catch (JsonException exception)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has an unreadable ResolvedSetupJson ({exception.Message}).");
            }

            if (resolved is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has a null ResolvedSetupJson.");
            }

            return resolved;
        }

        var scope = "Scenario:" + session.ScenarioId;
        var entries = await _catalog.QueryAsync(CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken);
        DramaCatalogEntry? found = null;
        foreach (var entry in entries)
        {
            if (!string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (found is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario '{session.ScenarioId}' has more than one active ScenarioSetup entry; exactly one is required.");
            }

            found = entry;
        }

        if (found is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.ScenarioSetup}', Scope='{scope}'.");
        }

        return Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, found);
    }

    private static SessionSettings ParseSettings(DramaSessionRecord session)
    {
        SessionSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has unreadable SessionSettings JSON ({exception.Message}).");
        }

        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no readable SessionSettings JSON.");
        }

        return settings;
    }

    private static SortedDictionary<string, SortedDictionary<string, int>> ParsePinned(DramaSessionRecord session)
    {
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

        return pinned;
    }

    private static void RequirePinnedAll(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind,
        IEnumerable<DramaCatalogEntry> entries,
        string sessionId)
    {
        if (pinned.Count == 0)
        {
            return;
        }

        if (!pinned.TryGetValue(kind, out var versions))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Session '{sessionId}' pins no '{kind}' entries; a pinned catalog version is authoritative "
                + "(re-pin is an explicit operator action).");
        }

        foreach (var entry in entries)
        {
            if (!versions.TryGetValue(entry.EntryId, out var version))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session '{sessionId}' does not pin {kind}/{entry.EntryId} (active version {entry.Version}); "
                    + "a pinned catalog version is authoritative (re-pin is an explicit operator action).");
            }

            if (version != entry.Version)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session '{sessionId}' pins {kind}/{entry.EntryId} at version {version}, but the active entry "
                    + $"is version {entry.Version}; a pinned catalog version is authoritative (re-pin is an explicit "
                    + "operator action) and mid-session cast admission never downgrades or re-pins existing catalog entries.");
            }
        }
    }

    private static void RequirePinnedIfPresent(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind,
        IEnumerable<DramaCatalogEntry> entries,
        string sessionId)
    {
        if (!pinned.TryGetValue(kind, out var versions))
        {
            return;
        }

        foreach (var entry in entries)
        {
            if (!versions.TryGetValue(entry.EntryId, out var version))
            {
                continue;
            }

            if (version != entry.Version)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session '{sessionId}' pins {kind}/{entry.EntryId} at version {version}, but the active entry "
                    + $"is version {entry.Version}; a pinned catalog version is authoritative (re-pin is an explicit "
                    + "operator action) and mid-session cast admission never downgrades or re-pins existing catalog entries.");
            }
        }
    }

    private static (SortedDictionary<string, SortedDictionary<string, int>> Pins, IReadOnlyList<string> AddedPinKeys) ExtendPinnedCatalog(
        SortedDictionary<string, SortedDictionary<string, int>> existing,
        string sessionId,
        DramaCatalogEntry candidateDefinition,
        DramaCatalogEntry personalityPreset,
        DramaCatalogEntry sexualSelfPreset,
        DramaCatalogEntry? circumstancePreset,
        IReadOnlyList<DramaCatalogEntry> origins,
        IEnumerable<DramaCatalogEntry> characterBoundaryRules,
        DramaCatalogEntry castAdmittedFactType)
    {
        var result = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);
        foreach (var pair in existing)
        {
            result[pair.Key] = new SortedDictionary<string, int>(pair.Value, StringComparer.Ordinal);
        }

        var addedPinKeys = new SortedSet<string>(StringComparer.Ordinal);

        PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.CharacterDefinition, candidateDefinition);
        PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.CharacterPreset, personalityPreset);
        PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.CharacterPreset, sexualSelfPreset);
        if (circumstancePreset is not null)
        {
            PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.CharacterPreset, circumstancePreset);
        }

        foreach (var origin in origins)
        {
            PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.OriginType, origin);
        }

        foreach (var boundary in characterBoundaryRules)
        {
            PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.BoundaryRule, boundary);
        }

        PinAdditive(result, addedPinKeys, sessionId, CatalogKinds.FactType, castAdmittedFactType);

        return (result, addedPinKeys.ToList());
    }

    private static void PinAdditive(
        SortedDictionary<string, SortedDictionary<string, int>> pins,
        SortedSet<string> addedPinKeys,
        string sessionId,
        string kind,
        DramaCatalogEntry entry)
    {
        if (entry.Status != DramaCatalogStatus.Active)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is inactive: Kind='{kind}', EntryId='{entry.EntryId}', Status='{entry.Status}'.");
        }

        if (!pins.TryGetValue(kind, out var versions))
        {
            versions = new SortedDictionary<string, int>(StringComparer.Ordinal);
            pins[kind] = versions;
        }

        if (versions.TryGetValue(entry.EntryId, out var existingVersion))
        {
            if (existingVersion != entry.Version)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session '{sessionId}' pins {kind}/{entry.EntryId} at version {existingVersion}, but the active "
                    + $"entry is version {entry.Version}; mid-session cast admission never downgrades or re-pins "
                    + "existing catalog entries.");
            }

            return;
        }

        versions[entry.EntryId] = entry.Version;
        addedPinKeys.Add($"{kind}|{entry.EntryId}");
    }

    private static SessionSettings UpdateSettingsForAdmission(
        SessionSettings existing,
        CastAdmissionCandidate candidate)
    {
        var updatedControl = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal);
        foreach (var pair in existing.AgentControl)
        {
            updatedControl[pair.Key] = pair.Value;
        }

        updatedControl[candidate.AgentId] = AgentControl.Engine;

        var updatedOverrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        if (existing.PresetOverrides is not null)
        {
            foreach (var pair in existing.PresetOverrides)
            {
                updatedOverrides[pair.Key] = pair.Value;
            }
        }

        updatedOverrides[candidate.AgentId] = new SessionPresetOverride(
            candidate.PersonalityPresetId,
            candidate.SexualSelfPresetId,
            candidate.SpeechVocal,
            candidate.SpeechExplicit,
            candidate.SpeechAdoration,
            candidate.SpeechHusbandReference);

        return existing with
        {
            AgentControl = updatedControl,
            PresetOverrides = updatedOverrides,
        };
    }

    private async Task<int> NextAttemptAsync(string sessionId, int stepIndex, CancellationToken cancellationToken)
    {
        var allSteps = await _journal.LoadStepsAsync(sessionId, cancellationToken);
        var highest = 0;
        foreach (var step in allSteps)
        {
            if (step.StepIndex == stepIndex && step.Attempt > highest)
            {
                highest = step.Attempt;
            }
        }

        return highest + 1;
    }

    private static string ResolveCandidateDisplayName(
        DramaCastAdmissionRequest request,
        Scenario? scenario,
        DramaCatalogEntry definitionEntry)
    {
        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return request.DisplayName.Trim();
        }

        if (scenario is not null)
        {
            foreach (var character in scenario.Characters)
            {
                if (string.Equals(character.Id, request.AgentId, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(character.Name))
                {
                    return character.Name.Trim();
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(definitionEntry.Title))
        {
            return definitionEntry.Title.Trim();
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Candidate '{request.AgentId}' (CharacterDefinition '{definitionEntry.EntryId}') has no authored display name.");
    }

    private async Task<(bool Voyeur, string? Body, CastWardrobeSnapshot? Wardrobe)> ResolveCandidatePhysicalAndWardrobeAsync(
        Scenario? scenario,
        string scenarioId,
        string agentId,
        string displayName,
        string characterDefinitionId,
        ScenarioSetup effectiveSetup,
        CancellationToken cancellationToken)
    {
        var probeMember = new CastMember(
            agentId,
            displayName,
            characterDefinitionId,
            DramaRoles.Other,
            CastControl.Engine,
            Principal: true,
            []);

        var probeSetup = effectiveSetup with { Cast = [probeMember] };
        if (scenario is not null)
        {
            probeSetup = await DramaCastVoyeurResolver.ResolveAsync(scenario, probeSetup, _profiles, cancellationToken);
        }

        probeSetup = await DramaSessionCreation.ResolveLibraryBodiesAsync(
            _catalog,
            scenarioId,
            probeSetup,
            cancellationToken);
        probeSetup = await DramaWardrobeResolver.ResolveCatalogueAsync(
            probeSetup,
            _wardrobeReadiness,
            cancellationToken);

        var resolved = probeSetup.Cast[0];
        return (resolved.Voyeur, resolved.Body, resolved.Wardrobe);
    }

    // --- Catalog & option builders (DQ-14=A, DQ-18=A, 4-axis speech). ---

    private sealed record ActiveCharacterDefinitionEntry(DramaCatalogEntry Entry, CharacterDefinition Payload);

    private async Task<SortedDictionary<string, ActiveCharacterDefinitionEntry>> LoadActiveCharacterDefinitionsAsync(
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var scoped = await LoadScopedEntriesAsync(CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        var result = new SortedDictionary<string, ActiveCharacterDefinitionEntry>(StringComparer.Ordinal);
        foreach (var pair in scoped)
        {
            result[pair.Key] = new ActiveCharacterDefinitionEntry(
                pair.Value,
                Parse<CharacterDefinition>(CatalogKinds.CharacterDefinition, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<DramaCastAdmissionCandidateOption> BuildCandidateOptions(
        Scenario? scenario,
        ScenarioSetup effectiveSetup,
        DramaState head,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions,
        GenesisReviewLabels labels)
    {
        var castAgentIds = new HashSet<string>(StringComparer.Ordinal);
        var castDefinitionIds = new HashSet<string>(StringComparer.Ordinal);
        var castIdentityRefs = new HashSet<string>(StringComparer.Ordinal);

        var scenarioCharactersById = new Dictionary<string, Character>(StringComparer.Ordinal);
        if (scenario is not null)
        {
            foreach (var character in scenario.Characters)
            {
                if (!string.IsNullOrWhiteSpace(character.Id))
                {
                    scenarioCharactersById[character.Id] = character;
                }
            }
        }

        foreach (var agent in head.Agents.Values)
        {
            castAgentIds.Add(agent.AgentId);
            if (!string.IsNullOrWhiteSpace(agent.CharacterDefinitionId))
            {
                castDefinitionIds.Add(agent.CharacterDefinitionId);
                if (activeDefinitions.TryGetValue(agent.CharacterDefinitionId, out var activeDef)
                    && !string.IsNullOrWhiteSpace(activeDef.Payload.Identity.Ref))
                {
                    castIdentityRefs.Add(activeDef.Payload.Identity.Ref.Trim());
                }
            }
        }

        foreach (var member in effectiveSetup.Cast)
        {
            castAgentIds.Add(member.AgentId);
            castDefinitionIds.Add(member.CharacterDefinitionId);
            if (activeDefinitions.TryGetValue(member.CharacterDefinitionId, out var castDef)
                && !string.IsNullOrWhiteSpace(castDef.Payload.Identity.Ref))
            {
                castIdentityRefs.Add(castDef.Payload.Identity.Ref.Trim());
            }

            if (scenarioCharactersById.TryGetValue(member.AgentId, out var castChar)
                && !string.IsNullOrWhiteSpace(castChar.TemplateId))
            {
                castIdentityRefs.Add(castChar.TemplateId.Trim());
            }
        }

        var scenarioCandidates = new List<DramaCastAdmissionCandidateOption>();
        var offeredAgentIds = new HashSet<string>(StringComparer.Ordinal);
        var offeredDefinitionIds = new HashSet<string>(StringComparer.Ordinal);
        var offeredIdentityRefs = new HashSet<string>(StringComparer.Ordinal);

        if (scenario is not null)
        {
            foreach (var character in scenario.Characters)
            {
                if (string.IsNullOrWhiteSpace(character.Id) || string.IsNullOrWhiteSpace(character.Name))
                {
                    continue;
                }

                if (castAgentIds.Contains(character.Id))
                {
                    continue;
                }

                var normalizedRole = CharacterRoleCatalog.Normalize(character.Role);
                if (string.Equals(normalizedRole, CharacterRoleCatalog.Wife, StringComparison.Ordinal)
                    || string.Equals(normalizedRole, CharacterRoleCatalog.Husband, StringComparison.Ordinal)
                    || string.Equals(normalizedRole, CharacterRoleCatalog.BackgroundCharacters, StringComparison.Ordinal))
                {
                    continue;
                }

                var matched = FindScenarioCharacterDefinition(character, activeDefinitions, labels);
                if (matched is null || !IsSpeechCompatibleWithOtherMan(matched.Payload.SpeechProfile))
                {
                    continue;
                }

                scenarioCandidates.Add(new DramaCastAdmissionCandidateOption(
                    character.Id,
                    character.Name.Trim(),
                    matched.Entry.EntryId,
                    "Scenario character",
                    matched.Payload.SpeechProfile));
                offeredAgentIds.Add(character.Id);
                offeredDefinitionIds.Add(matched.Entry.EntryId);
                if (!string.IsNullOrWhiteSpace(matched.Payload.Identity.Ref))
                {
                    offeredIdentityRefs.Add(matched.Payload.Identity.Ref.Trim());
                }

                if (!string.IsNullOrWhiteSpace(character.TemplateId))
                {
                    offeredIdentityRefs.Add(character.TemplateId.Trim());
                }
            }
        }

        var libraryCandidates = new List<DramaCastAdmissionCandidateOption>();
        foreach (var pair in activeDefinitions)
        {
            var entry = pair.Value.Entry;
            var definition = pair.Value.Payload;

            if (string.IsNullOrWhiteSpace(definition.Identity.Ref))
            {
                continue;
            }

            var agentId = definition.Identity.Ref.Trim();
            if (castAgentIds.Contains(agentId)
                || castDefinitionIds.Contains(entry.EntryId)
                || castIdentityRefs.Contains(agentId)
                || offeredAgentIds.Contains(agentId)
                || offeredDefinitionIds.Contains(entry.EntryId)
                || offeredIdentityRefs.Contains(agentId))
            {
                continue;
            }

            if (!IsLibraryDefinitionEligibleForOtherMan(definition, labels))
            {
                continue;
            }

            if (!IsSpeechCompatibleWithOtherMan(definition.SpeechProfile))
            {
                continue;
            }

            var displayName = string.IsNullOrWhiteSpace(entry.Title) ? entry.EntryId : entry.Title.Trim();
            libraryCandidates.Add(new DramaCastAdmissionCandidateOption(
                agentId,
                displayName,
                entry.EntryId,
                "Character library",
                definition.SpeechProfile));
            offeredAgentIds.Add(agentId);
            offeredDefinitionIds.Add(entry.EntryId);
            offeredIdentityRefs.Add(agentId);
        }

        scenarioCandidates.Sort(CompareCandidates);
        libraryCandidates.Sort(CompareCandidates);

        var combined = new List<DramaCastAdmissionCandidateOption>(scenarioCandidates.Count + libraryCandidates.Count);
        combined.AddRange(scenarioCandidates);
        combined.AddRange(libraryCandidates);
        return combined;
    }

    private static int CompareCandidates(DramaCastAdmissionCandidateOption left, DramaCastAdmissionCandidateOption right)
    {
        var byName = string.CompareOrdinal(left.DisplayName, right.DisplayName);
        if (byName != 0)
        {
            return byName;
        }

        return string.CompareOrdinal(left.AgentId, right.AgentId);
    }

    private static ActiveCharacterDefinitionEntry? FindScenarioCharacterDefinition(
        Character character,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions,
        GenesisReviewLabels labels)
    {
        ActiveCharacterDefinitionEntry? best = null;
        foreach (var pair in activeDefinitions)
        {
            var candidate = pair.Value;
            var identityRef = candidate.Payload.Identity.Ref;
            var matchesId = !string.IsNullOrWhiteSpace(identityRef)
                && string.Equals(identityRef.Trim(), character.Id, StringComparison.Ordinal);
            var matchesTemplate = !string.IsNullOrWhiteSpace(character.TemplateId)
                && !string.IsNullOrWhiteSpace(identityRef)
                && string.Equals(identityRef.Trim(), character.TemplateId.Trim(), StringComparison.Ordinal);
            var matchesEntryId = string.Equals(pair.Key, "char." + character.Id, StringComparison.Ordinal);
            if (!matchesId && !matchesTemplate && !matchesEntryId)
            {
                continue;
            }

            if (!IsLibraryDefinitionEligibleForOtherMan(candidate.Payload, labels))
            {
                continue;
            }

            if (best is null || string.CompareOrdinal(pair.Key, best.Entry.EntryId) < 0)
            {
                best = candidate;
            }
        }

        return best;
    }

    private static bool IsLibraryDefinitionEligibleForOtherMan(
        CharacterDefinition definition,
        GenesisReviewLabels labels)
    {
        var personalityOptions = definition.Presets.Personality.Options;
        if (personalityOptions is null || personalityOptions.Count == 0 || labels.PresetRoles.Count == 0)
        {
            return true;
        }

        var sawTaggedPreset = false;
        foreach (var option in personalityOptions)
        {
            if (!labels.PresetRoles.TryGetValue(option.PresetId, out var roles))
            {
                continue;
            }

            if (roles.Count == 0)
            {
                return true;
            }

            sawTaggedPreset = true;
            foreach (var role in roles)
            {
                if (DramaRoles.IsOtherMan(role))
                {
                    return true;
                }
            }
        }

        return !sawTaggedPreset;
    }

    private static bool IsSpeechCompatibleWithOtherMan(SpeechProfile? profile)
    {
        if (profile is null)
        {
            return true;
        }

        return profile.Adoration != SpeechAdoration.Compare && profile.Adoration != SpeechAdoration.Claim;
    }

    private static IReadOnlyList<DramaCastAdmissionPresetOption> BuildPresetOptions(
        GenesisReviewLabels labels,
        PresetLayer layer)
    {
        var result = new List<DramaCastAdmissionPresetOption>();
        foreach (var pair in labels.PresetsForLayer(layer, DramaRoles.Other))
        {
            result.Add(new DramaCastAdmissionPresetOption(pair.Key, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<DramaCastAdmissionOriginOption> BuildOriginOptions(GenesisReviewLabels labels)
    {
        var result = new List<DramaCastAdmissionOriginOption>(labels.OriginTypes.Count);
        foreach (var pair in labels.OriginTypes)
        {
            var label = string.IsNullOrWhiteSpace(pair.Value) ? pair.Key : pair.Value;
            result.Add(new DramaCastAdmissionOriginOption(pair.Key, label));
        }

        result.Sort((left, right) => string.CompareOrdinal(left.Label, right.Label));
        return result;
    }

    private static IReadOnlyList<DramaCastAdmissionPartnerOption> BuildRequiredPartners(
        ScenarioSetup effectiveSetup,
        DramaState head)
    {
        var partners = new List<DramaCastAdmissionPartnerOption>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in effectiveSetup.Cast)
        {
            if (!head.Agents.TryGetValue(member.AgentId, out var runtime))
            {
                continue;
            }

            if (IsRequiredPartnerRole(runtime.Role) && seen.Add(runtime.AgentId))
            {
                partners.Add(new DramaCastAdmissionPartnerOption(runtime.AgentId, runtime.DisplayName, runtime.Role));
            }
        }

        foreach (var pair in head.Agents)
        {
            var runtime = pair.Value;
            if (IsRequiredPartnerRole(runtime.Role) && seen.Add(runtime.AgentId))
            {
                partners.Add(new DramaCastAdmissionPartnerOption(runtime.AgentId, runtime.DisplayName, runtime.Role));
            }
        }

        return partners;
    }

    private static bool IsRequiredPartnerRole(string role)
        => string.Equals(role, DramaRoles.Wife, StringComparison.Ordinal)
            || string.Equals(role, DramaRoles.Husband, StringComparison.Ordinal)
            || DramaRoles.IsOtherMan(role);

    private static IReadOnlyList<DramaCastAdmissionLocationOption> BuildLocationOptions(ScenarioSetup effectiveSetup)
    {
        var locations = new List<DramaCastAdmissionLocationOption>(effectiveSetup.Locations.Count + 1);
        foreach (var location in effectiveSetup.Locations)
        {
            var label = string.IsNullOrWhiteSpace(location.Label) ? location.Id : location.Label;
            locations.Add(new DramaCastAdmissionLocationOption(location.Id, label, IsOffStage: false));
        }

        locations.Add(new DramaCastAdmissionLocationOption(
            LocationVocabulary.OffStageId,
            "Off-stage (not yet in a room)",
            IsOffStage: true));
        return locations;
    }

    private static IReadOnlyList<DramaCastAdmissionSpeechChoice> BuildVocalChoices()
    {
        var choices = new List<DramaCastAdmissionSpeechChoice>(SpeechProfile.VocalCeiling - SpeechProfile.VocalFloor + 1);
        for (var band = SpeechProfile.VocalFloor; band <= SpeechProfile.VocalCeiling; band++)
        {
            choices.Add(new DramaCastAdmissionSpeechChoice(
                band.ToString(CultureInfo.InvariantCulture),
                $"V{band} — {SpeechBands.VocalWord(band)}"));
        }

        return choices;
    }

    private static IReadOnlyList<DramaCastAdmissionSpeechChoice> BuildExplicitChoices()
    {
        var choices = new List<DramaCastAdmissionSpeechChoice>(SpeechProfile.ExplicitCeiling - SpeechProfile.ExplicitFloor + 1);
        for (var band = SpeechProfile.ExplicitFloor; band <= SpeechProfile.ExplicitCeiling; band++)
        {
            choices.Add(new DramaCastAdmissionSpeechChoice(
                band.ToString(CultureInfo.InvariantCulture),
                $"X{band} — {SpeechBands.ExplicitWord(band)}"));
        }

        return choices;
    }

    private static IReadOnlyList<DramaCastAdmissionSpeechChoice> BuildPussyAdorationChoices()
    {
        var candidates = new (SpeechAdoration Value, string Description)[]
        {
            (SpeechAdoration.None, "none — no her pussy adoration"),
            (SpeechAdoration.Praise, "praise — a brief positive remark about her pussy"),
            (SpeechAdoration.Adore, "adore — sustained verbal adoration of her pussy"),
        };

        var choices = new List<DramaCastAdmissionSpeechChoice>(candidates.Length);
        foreach (var (value, description) in candidates)
        {
            SpeechAdorationRules.Validate(DramaRoles.Other, value, "other-man");
            choices.Add(new DramaCastAdmissionSpeechChoice(value.ToString(), description));
        }

        return choices;
    }

    private static IReadOnlyList<DramaCastAdmissionSpeechChoice> BuildHusbandReferenceChoices()
    {
        var candidates = new (SpeechHusbandReference Value, string Description)[]
        {
            (SpeechHusbandReference.None, "none — does not bring her husband into the scene"),
            (SpeechHusbandReference.Mention, "mention — names or acknowledges her husband"),
            (SpeechHusbandReference.Compare, "compare — sets himself against her husband, naming him"),
            (SpeechHusbandReference.Claim, "claim — uses the comparison to claim her over her husband"),
        };

        var choices = new List<DramaCastAdmissionSpeechChoice>(candidates.Length);
        foreach (var (value, description) in candidates)
        {
            SpeechHusbandReferenceRules.Validate(DramaRoles.Other, value, "other-man");
            choices.Add(new DramaCastAdmissionSpeechChoice(value.ToString(), description));
        }

        return choices;
    }

    private static int CountOtherMen(DramaState state)
    {
        var count = 0;
        foreach (var agent in state.Agents.Values)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                count++;
            }
        }

        return count;
    }

    private async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedEntriesAsync(
        string kind,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await _catalog.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken))
        {
            result[entry.EntryId] = entry;
        }

        if (!string.IsNullOrWhiteSpace(scenarioId))
        {
            foreach (var entry in await _catalog.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, cancellationToken))
            {
                result[entry.EntryId] = entry;
            }
        }

        return result;
    }

    private async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedOnlyAsync(
        string kind,
        IReadOnlyList<string> scopes,
        CancellationToken cancellationToken)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var scope in scopes)
        {
            foreach (var entry in await _catalog.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
            {
                result[entry.EntryId] = entry;
            }
        }

        return result;
    }

    private async Task<DramaCatalogEntry> RequireActiveCatalogEntryAsync(
        string kind,
        string entryId,
        string scenarioId,
        SortedDictionary<string, DramaCatalogEntry> target,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(entryId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='': required catalog entry id is blank.");
        }

        var trimmed = entryId.Trim();
        if (target.TryGetValue(trimmed, out var existing))
        {
            if (existing.Status != DramaCatalogStatus.Active)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{kind}', EntryId='{trimmed}': required catalog entry is inactive ({existing.Status}).");
            }

            return existing;
        }

        var current = await _catalog.GetCurrentAsync(kind, trimmed, cancellationToken);
        if (current is null || current.Status != DramaCatalogStatus.Active)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='{trimmed}', Scope='Scenario:{scenarioId}' or 'Global': required catalog entry "
                + "is missing or inactive and cannot be pinned.");
        }

        target[current.EntryId] = current;
        return current;
    }

    private static T ParseRequired<T>(
        string kind,
        string entryId,
        SortedDictionary<string, DramaCatalogEntry> entries)
        where T : class
    {
        if (entries.TryGetValue(entryId, out var entry))
        {
            return Parse<T>(kind, entry);
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{kind}', EntryId='{entryId}'.");
    }

    private static SortedDictionary<string, T> ParseAll<T>(
        string kind,
        SortedDictionary<string, DramaCatalogEntry> entries)
        where T : class
    {
        var parsed = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var pair in entries)
        {
            parsed[pair.Key] = Parse<T>(kind, pair.Value);
        }

        return parsed;
    }

    /// <summary>
    /// Maps stored <see cref="CharacterPreset.Roles"/> catalog entry ids (for example <c>role.other-man</c>) into the
    /// engine role key space (<c>other</c>) using the active <see cref="RoleDefinition"/> table, matching
    /// <see cref="GenesisReviewLabelsLoader"/>. An empty <c>Roles</c> list is universal (applies to every declared role,
    /// such as <c>sexself.*</c> presets in the content pack).
    /// </summary>
    private static SortedDictionary<string, CharacterPreset> ResolvePresetEngineRoles(
        SortedDictionary<string, CharacterPreset> rawPresets,
        SortedDictionary<string, RoleDefinition> roleDefinitions)
    {
        var roleKeyByEntryId = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var allEngineRoles = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var pair in roleDefinitions)
        {
            roleKeyByEntryId[pair.Key] = pair.Value.RoleId;
            allEngineRoles.Add(pair.Value.RoleId);
        }

        var universalRoles = allEngineRoles.ToList();
        var resolved = new SortedDictionary<string, CharacterPreset>(StringComparer.Ordinal);
        foreach (var pair in rawPresets)
        {
            var preset = pair.Value;
            if (preset.Roles.Count == 0)
            {
                resolved[pair.Key] = preset with { Roles = universalRoles };
                continue;
            }

            var mappedRoles = new List<string>(preset.Roles.Count);
            foreach (var roleRef in preset.Roles)
            {
                if (roleKeyByEntryId.TryGetValue(roleRef, out var engineRole))
                {
                    mappedRoles.Add(engineRole);
                }
                else
                {
                    mappedRoles.Add(roleRef);
                }
            }

            resolved[pair.Key] = preset with { Roles = mappedRoles };
        }

        return resolved;
    }

    private static T Parse<T>(string kind, DramaCatalogEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}', EntryId='{entry.EntryId}': payload is not a {typeof(T).Name}.");
    }
}

/// <summary>UI choice item for the workspace "Introduce Other Man" drawer (keeps raw ID property names out of main markup).</summary>
public sealed record DramaAdmissionChoice(string Key, string Label);

/// <summary>UI candidate item for the workspace "Introduce Other Man" drawer.</summary>
public sealed record DramaAdmissionCandidateChoice(
    string Key,
    string DisplayName,
    string DefinitionKey,
    string SourceLabel,
    SpeechProfile? SpeechAxes);

/// <summary>UI partner item for DQ-18=A required per-partner OriginType pickers.</summary>
public sealed record DramaAdmissionPartnerChoice(string Key, string DisplayName, string Role);

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68): live stateful model backing <c>DramaWorkspace.razor</c>'s guided "Introduce Other
/// Man" drawer. Keeps capacity gating, candidate-scoped 4-axis speech filtering, fail-fast required-field validation
/// (zero defaults/fallbacks), and submission behind one testable surface shared by the Blazor page and UI tests.
/// </summary>
public sealed class DramaWorkspaceCastAdmissionModel
{
    private readonly DramaCastAdmissionOptions _options;
    private readonly Dictionary<string, string> _partnerOrigins = new(StringComparer.Ordinal);

    public DramaWorkspaceCastAdmissionModel(DramaCastAdmissionOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        var candidates = new List<DramaAdmissionCandidateChoice>(options.Candidates.Count);
        foreach (var c in options.Candidates)
        {
            candidates.Add(new DramaAdmissionCandidateChoice(
                c.AgentId,
                c.DisplayName,
                c.CharacterDefinitionId,
                c.SourceLabel,
                c.SpeechAxes));
        }

        Candidates = candidates;

        var personality = new List<DramaAdmissionChoice>(options.PersonalityPresets.Count);
        foreach (var p in options.PersonalityPresets)
        {
            personality.Add(new DramaAdmissionChoice(p.PresetId, p.Label));
        }

        PersonalityPresets = personality;

        var sexualSelf = new List<DramaAdmissionChoice>(options.SexualSelfPresets.Count);
        foreach (var p in options.SexualSelfPresets)
        {
            sexualSelf.Add(new DramaAdmissionChoice(p.PresetId, p.Label));
        }

        SexualSelfPresets = sexualSelf;

        var origins = new List<DramaAdmissionChoice>(options.OriginTypes.Count);
        foreach (var o in options.OriginTypes)
        {
            origins.Add(new DramaAdmissionChoice(o.OriginTypeId, o.Label));
        }

        OriginTypes = origins;

        var partners = new List<DramaAdmissionPartnerChoice>(options.RequiredPartners.Count);
        foreach (var partner in options.RequiredPartners)
        {
            partners.Add(new DramaAdmissionPartnerChoice(partner.AgentId, partner.DisplayName, partner.Role));
        }

        RequiredPartners = partners;

        var locations = new List<DramaAdmissionChoice>(options.Locations.Count);
        foreach (var loc in options.Locations)
        {
            locations.Add(new DramaAdmissionChoice(loc.LocationId, loc.Label));
        }

        Locations = locations;
    }

    public int CurrentOtherManCount => _options.CurrentOtherManCount;

    public int MaxOtherMen => _options.MaxOtherMen;

    public bool CanAdmit => _options.CanAdmit;

    public bool IsAtCapacity => !_options.CanAdmit;

    public string CapacityLabel => $"{_options.CurrentOtherManCount} / {_options.MaxOtherMen}";

    public IReadOnlyList<DramaAdmissionCandidateChoice> Candidates { get; }

    public IReadOnlyList<DramaAdmissionChoice> PersonalityPresets { get; }

    public IReadOnlyList<DramaAdmissionChoice> SexualSelfPresets { get; }

    public IReadOnlyList<DramaAdmissionChoice> OriginTypes { get; }

    public IReadOnlyList<DramaAdmissionPartnerChoice> RequiredPartners { get; }

    public IReadOnlyList<DramaAdmissionChoice> Locations { get; }

    public string SelectedCandidateKey { get; private set; } = string.Empty;

    public string SelectedPersonalityKey { get; set; } = string.Empty;

    public string SelectedSexualSelfKey { get; set; } = string.Empty;

    public string SelectedLocationKey { get; set; } = string.Empty;

    public string SelectedVocal { get; set; } = string.Empty;

    public string SelectedExplicit { get; set; } = string.Empty;

    public string SelectedPussyAdoration { get; set; } = string.Empty;

    public string SelectedHusbandReference { get; set; } = string.Empty;

    public DramaAdmissionCandidateChoice? SelectedCandidate
    {
        get
        {
            foreach (var candidate in Candidates)
            {
                if (string.Equals(candidate.Key, SelectedCandidateKey, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }

            return null;
        }
    }

    public SpeechProfile? SelectedCandidateSpeechAxes => SelectedCandidate?.SpeechAxes;

    public IReadOnlyList<DramaAdmissionChoice> ActiveVocalChoices
    {
        get
        {
            if (SelectedCandidateSpeechAxes is not { } axes)
            {
                return [];
            }

            var filtered = new List<DramaAdmissionChoice>();
            foreach (var choice in _options.VocalChoices)
            {
                if (int.TryParse(choice.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var band)
                    && band >= axes.VocalMin
                    && band <= axes.VocalMax)
                {
                    filtered.Add(new DramaAdmissionChoice(choice.Value, choice.Label));
                }
            }

            return filtered;
        }
    }

    public IReadOnlyList<DramaAdmissionChoice> ActiveExplicitChoices
    {
        get
        {
            if (SelectedCandidateSpeechAxes is not { } axes)
            {
                return [];
            }

            var filtered = new List<DramaAdmissionChoice>();
            foreach (var choice in _options.ExplicitChoices)
            {
                if (int.TryParse(choice.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var band)
                    && band >= axes.ExplicitMin
                    && band <= axes.ExplicitMax)
                {
                    filtered.Add(new DramaAdmissionChoice(choice.Value, choice.Label));
                }
            }

            return filtered;
        }
    }

    public IReadOnlyList<DramaAdmissionChoice> ActivePussyAdorationChoices
    {
        get
        {
            if (SelectedCandidateSpeechAxes is not { } axes)
            {
                return [];
            }

            var filtered = new List<DramaAdmissionChoice>();
            foreach (var choice in _options.PussyAdorationChoices)
            {
                if (Enum.TryParse<SpeechAdoration>(choice.Value, ignoreCase: false, out var level)
                    && level <= axes.Adoration)
                {
                    filtered.Add(new DramaAdmissionChoice(choice.Value, choice.Label));
                }
            }

            return filtered;
        }
    }

    public IReadOnlyList<DramaAdmissionChoice> ActiveHusbandReferenceChoices
    {
        get
        {
            if (SelectedCandidateSpeechAxes is not { } axes)
            {
                return [];
            }

            var filtered = new List<DramaAdmissionChoice>();
            foreach (var choice in _options.HusbandReferenceChoices)
            {
                if (Enum.TryParse<SpeechHusbandReference>(choice.Value, ignoreCase: false, out var level)
                    && level <= axes.HusbandReference)
                {
                    filtered.Add(new DramaAdmissionChoice(choice.Value, choice.Label));
                }
            }

            return filtered;
        }
    }

    public void SelectCandidate(string? candidateKey)
    {
        SelectedCandidateKey = string.IsNullOrWhiteSpace(candidateKey) ? string.Empty : candidateKey.Trim();
        // Switching candidate resets optional speech pins so out-of-range pins from a prior character never leak.
        SelectedVocal = string.Empty;
        SelectedExplicit = string.Empty;
        SelectedPussyAdoration = string.Empty;
        SelectedHusbandReference = string.Empty;
    }

    public string PartnerOriginValue(string partnerKey)
    {
        if (_partnerOrigins.TryGetValue(partnerKey, out var value))
        {
            return value;
        }

        return string.Empty;
    }

    public void SetPartnerOrigin(string partnerKey, string? originKey)
    {
        if (string.IsNullOrWhiteSpace(originKey))
        {
            _partnerOrigins.Remove(partnerKey);
            return;
        }

        _partnerOrigins[partnerKey] = originKey.Trim();
    }

    /// <summary>
    /// Validates every required operator selection (capacity, candidate, presets, DQ-18=A partner origins, arrival
    /// location, and optional 4-axis speech pins) and builds the request. Missing fields fail fast with
    /// <c>DRAMA-CFG-002</c> — zero defaults or fallbacks.
    /// </summary>
    public DramaCastAdmissionRequest BuildRequest()
    {
        if (IsAtCapacity)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session is at other-man capacity ({CapacityLabel}); no additional other man can be introduced.");
        }

        var selected = SelectedCandidate;
        if (selected is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='candidate': choose an authored character to introduce.");
        }

        if (string.IsNullOrWhiteSpace(SelectedPersonalityKey))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{selected.DisplayName}', Field='personalityPreset': choose a Personality preset.");
        }

        if (string.IsNullOrWhiteSpace(SelectedSexualSelfKey))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{selected.DisplayName}', Field='sexualSelfPreset': choose a Sexual-Self preset.");
        }

        if (string.IsNullOrWhiteSpace(SelectedLocationKey))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Candidate '{selected.DisplayName}', Field='arrivalLocation': choose an arrival location or Off-stage.");
        }

        var origins = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var partner in RequiredPartners)
        {
            var chosen = PartnerOriginValue(partner.Key);
            if (string.IsNullOrWhiteSpace(chosen))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"DQ-18=A requires an explicit origin with '{partner.DisplayName}' ({partner.Role}); choose an origin type.");
            }

            origins[partner.Key] = chosen;
        }

        int? vocalPin = null;
        if (!string.IsNullOrWhiteSpace(SelectedVocal))
        {
            if (!int.TryParse(SelectedVocal, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedVocal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='speechVocal': '{SelectedVocal}' is not a valid vocal band.");
            }

            vocalPin = parsedVocal;
        }

        int? explicitPin = null;
        if (!string.IsNullOrWhiteSpace(SelectedExplicit))
        {
            if (!int.TryParse(SelectedExplicit, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedExplicit))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='speechExplicit': '{SelectedExplicit}' is not a valid explicit band.");
            }

            explicitPin = parsedExplicit;
        }

        SpeechAdoration? adorationPin = null;
        if (!string.IsNullOrWhiteSpace(SelectedPussyAdoration))
        {
            if (!Enum.TryParse<SpeechAdoration>(SelectedPussyAdoration, ignoreCase: false, out var parsedAdoration))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='speechAdoration': '{SelectedPussyAdoration}' is not a valid SpeechAdoration value.");
            }

            adorationPin = parsedAdoration;
        }

        SpeechHusbandReference? husbandRefPin = null;
        if (!string.IsNullOrWhiteSpace(SelectedHusbandReference))
        {
            if (!Enum.TryParse<SpeechHusbandReference>(
                SelectedHusbandReference,
                ignoreCase: false,
                out var parsedHusbandRef))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='speechHusbandReference': '{SelectedHusbandReference}' is not a valid SpeechHusbandReference value.");
            }

            husbandRefPin = parsedHusbandRef;
        }

        var offStage = LocationVocabulary.IsOffStage(SelectedLocationKey);
        string? arrivalLocationId = offStage ? null : SelectedLocationKey;

        return new DramaCastAdmissionRequest(
            _options.SessionId,
            selected.Key,
            selected.DefinitionKey,
            SelectedPersonalityKey,
            SelectedSexualSelfKey,
            arrivalLocationId,
            origins,
            OffStage: offStage,
            DisplayName: selected.DisplayName,
            SpeechVocal: vocalPin,
            SpeechExplicit: explicitPin,
            SpeechAdoration: adorationPin,
            SpeechHusbandReference: husbandRefPin);
    }

    public Task<DramaCastAdmissionResult> SubmitAsync(
        IDramaSessionService service,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);
        var request = BuildRequest();
        return service.AdmitOtherManAsync(request, cancellationToken);
    }
}
