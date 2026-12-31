using System.Globalization;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using PayloadRange = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 5 Slice 5B (I-68, DQ-14=A, DQ-16=1+X+R1, DQ-18=A): operator-selected other-man candidate to admit
/// mid-session. Every character must reference a real authored <see cref="CharacterDefinition"/> (O-14: no invented
/// cast) and explicit authored origins for every required partner (DQ-18=A: no guessed origin fallback).
/// </summary>
public sealed record CastAdmissionCandidate(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string Role,
    bool Principal,
    CastControl Control,
    string PersonalityPresetId,
    string SexualSelfPresetId,
    string? ArrivalLocationId,
    IReadOnlyDictionary<string, string> PairOrigins,
    bool OffStage = false,
    string? CircumstancePresetId = null,
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null,
    bool Voyeur = false,
    string? Body = null,
    CastWardrobeSnapshot? Wardrobe = null,
    IReadOnlyList<PropositionSeed>? StatedFacts = null);

/// <summary>
/// Pure inputs to <see cref="CastAdmissionBuilder.Build"/>: session schema/seed metadata, current committed head state,
/// step-scoped effective scenario setup, pinned/active catalog entries, and the candidate being admitted.
/// </summary>
public sealed record CastAdmissionInput(
    int EngineSchemaVersion,
    string ScenarioId,
    long SessionSeed,
    int AdmissionStepIndex,
    int ClockMinute,
    DramaState HeadState,
    ScenarioSetup EffectiveSetup,
    SessionSettings SessionSettings,
    EngineSettings Engine,
    IReadOnlyDictionary<string, CharacterDefinition> Characters,
    IReadOnlyDictionary<string, CharacterPreset> Presets,
    IReadOnlyDictionary<string, OriginType> OriginTypes,
    IReadOnlyDictionary<string, GenesisRule> GenesisRules,
    IReadOnlyDictionary<string, CompatibilityRule> CompatibilityRules,
    IReadOnlyDictionary<string, FactType> FactTypes,
    IReadOnlyDictionary<string, ReasonDefinition> Reasons,
    CastAdmissionCandidate Candidate,
    IReadOnlyList<WardrobeLeanRule>? WardrobeLeanRules = null);

/// <summary>
/// Pure, replay-ready output of a mid-session cast admission: the next <see cref="DramaState"/>, before/after state
/// hashes, the additive <see cref="CastAdmissionDelta"/> and <see cref="DramaJournalDelta"/>, emitted engine facts,
/// recorded <see cref="RngDraw"/>s, and the expanded effective <see cref="ScenarioSetup"/>.
/// </summary>
public sealed record CastAdmissionResult(
    DramaState State,
    string StateHashBefore,
    string StateHashAfter,
    CastAdmissionDelta AdmissionDelta,
    DramaJournalDelta JournalDelta,
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<RngDraw> Draws,
    ScenarioSetup EffectiveSetupAfter);

/// <summary>
/// D-527 Phase 5 Slice 5B (I-68, DQ-14=A, DQ-16=1+X+R1, DQ-18=A): pure deterministic mid-session cast admission
/// builder. Reuses the existing genesis primitives (<see cref="GenesisPresetRanges.Merge"/>,
/// <see cref="GenesisAttraction.Derive"/>, <see cref="WardrobeStartResolver.Resolve"/>,
/// <see cref="ScenarioCastValidator.Validate"/>, <see cref="SpeechAdorationRules"/>,
/// <see cref="SpeechHusbandReferenceRules"/>, <see cref="RandomStreams"/>) so step-0 genesis and mid-session admission
/// cannot diverge. Pure: no I/O, no wall clock, no <c>System.Random</c>, no <c>Guid.NewGuid()</c>.
/// <para>
/// Strict encounter isolation (DQ-4): admission adds the new other man to the session cast and presence only; it never
/// mutates any open encounter or writes <c>encounter-joined</c>.
/// </para>
/// </summary>
public static class CastAdmissionBuilder
{
    public const int RequiredSchemaVersion = 2;

    public const string CastAdmittedFactType = "cast-admitted";
    public const string ArrivedFactType = "arrived";

    public static string DimsStreamName(string agentId) => $"cast-admission.{agentId}.dims";

    public static string DyadStreamName(string agentId, string otherId) => $"cast-admission.{agentId}.dyad.{otherId}";

    public static string WardrobeStreamName(string agentId) => $"cast-admission.{agentId}.wardrobe";

    public static CastAdmissionResult Build(CastAdmissionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.HeadState);
        ArgumentNullException.ThrowIfNull(input.EffectiveSetup);
        ArgumentNullException.ThrowIfNull(input.SessionSettings);
        ArgumentNullException.ThrowIfNull(input.Engine);
        ArgumentNullException.ThrowIfNull(input.Characters);
        ArgumentNullException.ThrowIfNull(input.Presets);
        ArgumentNullException.ThrowIfNull(input.OriginTypes);
        ArgumentNullException.ThrowIfNull(input.GenesisRules);
        ArgumentNullException.ThrowIfNull(input.CompatibilityRules);
        ArgumentNullException.ThrowIfNull(input.FactTypes);
        ArgumentNullException.ThrowIfNull(input.Reasons);
        ArgumentNullException.ThrowIfNull(input.Candidate);

        var candidate = input.Candidate;

        ValidateSchemaVersion(input);
        ValidateStepAndClock(input);
        ValidateCandidateIdentityAndRole(input, candidate);

        var definition = RequireCharacterDefinition(input, candidate);
        var personality = RequireRoleMatchedPreset(
            input,
            candidate.PersonalityPresetId,
            PresetLayer.Personality,
            candidate.AgentId,
            "personalityPresetId");
        var sexualSelf = RequireRoleMatchedPreset(
            input,
            candidate.SexualSelfPresetId,
            PresetLayer.SexualSelf,
            candidate.AgentId,
            "sexualSelfPresetId");
        CharacterPreset? circumstance = null;
        if (candidate.CircumstancePresetId is not null)
        {
            circumstance = RequireRoleMatchedPreset(
                input,
                candidate.CircumstancePresetId,
                PresetLayer.Circumstance,
                candidate.AgentId,
                "circumstancePresetId");
        }

        var (resolvedLocationId, admittedLocFactValue) = ResolveArrivalLocation(input.EffectiveSetup, candidate);
        var (wifeId, husbandId, orderedPartnerOrigins) = ValidateRequiredOrigins(input, candidate);
        var openingOpportunity = ResolveOpeningOpportunity(input.EffectiveSetup, input.ScenarioId);

        var candidateStatedFacts = CopyPropositionList(candidate.StatedFacts);
        var newCastMember = new CastMember(
            candidate.AgentId,
            candidate.DisplayName,
            candidate.CharacterDefinitionId,
            DramaRoles.Other,
            candidate.Control,
            Principal: true,
            candidateStatedFacts,
            Voyeur: candidate.Voyeur,
            Body: candidate.Body,
            Wardrobe: candidate.Wardrobe);

        var addedPairs = new List<PairDefinition>(orderedPartnerOrigins.Count);
        foreach (var pair in orderedPartnerOrigins)
        {
            addedPairs.Add(new PairDefinition(pair.Key, candidate.AgentId, pair.Value, []));
        }

        var expandedCast = new List<CastMember>(input.EffectiveSetup.Cast.Count + 1);
        expandedCast.AddRange(input.EffectiveSetup.Cast);
        expandedCast.Add(newCastMember);

        var expandedPairs = new List<PairDefinition>(input.EffectiveSetup.Pairs.Count + addedPairs.Count);
        expandedPairs.AddRange(input.EffectiveSetup.Pairs);
        expandedPairs.AddRange(addedPairs);

        var expandedSetup = input.EffectiveSetup with
        {
            Cast = expandedCast,
            Pairs = expandedPairs,
        };
        ScenarioCastValidator.Validate(expandedSetup, input.ScenarioId);

        // Deterministic admission seed mixed from (sessionSeed, admissionStepIndex, candidate.AgentId).
        var admissionSeed = DeriveAdmissionSeed(input.SessionSeed, input.AdmissionStepIndex, candidate.AgentId);
        var rng = new GenesisRng(admissionSeed);
        var dimsStream = DimsStreamName(candidate.AgentId);

        var (resolvedSpeech, resolvedSpeechPin) = ResolveSpeechProfile(candidate, definition, rng, dimsStream);
        var dimensions = SampleAgentDimensions(
            candidate,
            definition,
            personality,
            sexualSelf,
            circumstance,
            rng,
            dimsStream);
        var desires = SamplePool(sexualSelf.Desires, candidate.AgentId, "desires", rng, dimsStream);
        var fantasies = SamplePool(sexualSelf.Fantasies, candidate.AgentId, "fantasies", rng, dimsStream);
        var limits = BuildLimits(candidate.AgentId, definition, candidate.SexualSelfPresetId, sexualSelf);
        var attractions = UnionAttractions(personality.Attractions, sexualSelf.Attractions);
        var traitTags = CopyTagList(personality.TraitTags);
        var control = candidate.Control == CastControl.OperatorChoice
            ? AgentControl.Operator
            : AgentControl.Engine;

        var presetRefs = new GenesisPresetRefs(
            candidate.PersonalityPresetId,
            candidate.SexualSelfPresetId,
            candidate.CircumstancePresetId);

        var newAgentSeed = new AgentSeed(
            candidate.AgentId,
            DramaRoles.Other,
            control,
            Principal: true,
            candidate.DisplayName,
            candidate.CharacterDefinitionId,
            presetRefs,
            dimensions,
            desires,
            fantasies,
            limits,
            attractions,
            traitTags,
            definition.Voice,
            resolvedSpeech,
            candidate.SpeechVocal,
            candidate.SpeechExplicit,
            candidate.SpeechAdoration,
            candidate.SpeechHusbandReference);

        var liveSetup = BuildLivePresenceSetup(expandedSetup, input.HeadState, candidate.AgentId, resolvedLocationId);
        var celState = BuildCelState(liveSetup, input, newAgentSeed);

        ApplySeedRules(input, newAgentSeed, celState, GenesisRuleKind.NeedSeed);
        ApplySeedRules(input, newAgentSeed, celState, GenesisRuleKind.AffectSeed);
        RequireEveryRequiredDimension(newAgentSeed);

        var genesisInput = BuildGenesisInputBridge(input, liveSetup);
        var backstoryFacts = new List<Fact>();
        var mutableDyads = BuildMutableDyads(
            input,
            genesisInput,
            celState,
            rng,
            candidate.AgentId,
            wifeId,
            husbandId,
            orderedPartnerOrigins,
            openingOpportunity,
            backstoryFacts);

        DeriveAttractions(genesisInput, celState, rng, mutableDyads);
        var addedDyads = BuildDyadRuntimes(mutableDyads);

        // Include origin and stated backstory facts before evaluating ReasonDefinition entry predicates.
        AppendStatedFacts(input, definition.StatedFacts, candidateStatedFacts, candidate.AgentId, backstoryFacts);
        AppendHistoryFacts(input, wifeId, newAgentSeed, orderedPartnerOrigins[wifeId], backstoryFacts);

        var allFactsForReasons = new List<Fact>(input.HeadState.Facts.Count + backstoryFacts.Count);
        allFactsForReasons.AddRange(input.HeadState.Facts);
        allFactsForReasons.AddRange(backstoryFacts);
        celState.SetFacts(allFactsForReasons);

        var addedReasons = BuildReasons(input, candidate.AgentId, celState);

        var newAgentRuntime = new AgentRuntime(
            newAgentSeed.AgentId,
            newAgentSeed.Role,
            newAgentSeed.Control,
            newAgentSeed.Principal,
            newAgentSeed.DisplayName,
            newAgentSeed.CharacterDefinitionId,
            resolvedLocationId,
            CopyDecimals(newAgentSeed.Dimensions),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            newAgentSeed.Desires.ToList(),
            newAgentSeed.Fantasies.ToList(),
            newAgentSeed.Limits.ToList(),
            newAgentSeed.Attractions.ToList(),
            newAgentSeed.TraitTags.ToList());

        var facts = BuildAdmissionFacts(
            input,
            candidate,
            newCastMember,
            newAgentSeed,
            resolvedLocationId,
            admittedLocFactValue,
            orderedPartnerOrigins[wifeId],
            backstoryFacts,
            rng,
            admissionSeed);

        var addedPresetRefs = new SortedDictionary<string, GenesisPresetRefs>(StringComparer.Ordinal)
        {
            [candidate.AgentId] = presetRefs,
        };
        var addedSpeechProfiles = new SortedDictionary<string, SpeechProfile>(StringComparer.Ordinal)
        {
            [candidate.AgentId] = resolvedSpeech,
        };
        SortedDictionary<string, CastAdmissionSpeechPin>? addedSpeechPins = null;
        if (resolvedSpeechPin is not null)
        {
            addedSpeechPins = new SortedDictionary<string, CastAdmissionSpeechPin>(StringComparer.Ordinal)
            {
                [candidate.AgentId] = resolvedSpeechPin,
            };
        }

        var admissionDelta = new CastAdmissionDelta(
            [newCastMember],
            [newAgentRuntime],
            addedDyads,
            addedReasons,
            addedPairs,
            addedPresetRefs,
            addedSpeechProfiles,
            addedSpeechPins);

        var moves = new List<MoveUpdate>();
        if (resolvedLocationId is not null)
        {
            moves.Add(new MoveUpdate(candidate.AgentId, resolvedLocationId));
        }

        var journalDelta = DramaJournalDelta.Create(
            [],
            [],
            [],
            moves,
            input.HeadState.Completion,
            arcs: null,
            castAdmission: admissionDelta);

        var draws = rng.Draws.ToList();
        var stateHashBefore = StateHasher.Compute(input.HeadState);
        var nextState = StateCommitter.ApplyDelta(
            input.HeadState,
            journalDelta.ToStateDelta(),
            input.AdmissionStepIndex,
            input.ClockMinute,
            input.HeadState.Completion,
            draws);

        var combinedFacts = new List<Fact>(nextState.Facts.Count + facts.Count);
        combinedFacts.AddRange(nextState.Facts);
        combinedFacts.AddRange(facts);
        nextState = nextState with { Facts = combinedFacts };

        var stateHashAfter = StateHasher.Compute(nextState);

        return new CastAdmissionResult(
            nextState,
            stateHashBefore,
            stateHashAfter,
            admissionDelta,
            journalDelta,
            facts,
            draws,
            expandedSetup);
    }

    // --- Pre-admission fail-fast validation. ---

    private static void ValidateSchemaVersion(CastAdmissionInput input)
    {
        if (input.EngineSchemaVersion != RequiredSchemaVersion)
        {
            throw new DramaConfigurationException(
                "DRAMA-MIG-001",
                $"Mid-session cast admission requires EngineSchemaVersion {RequiredSchemaVersion}, but session "
                + $"'{input.HeadState.SessionId}' has EngineSchemaVersion {input.EngineSchemaVersion} "
                + "(DRAMA-MIG-001).");
        }
    }

    private static void ValidateStepAndClock(CastAdmissionInput input)
    {
        if (input.AdmissionStepIndex < 1 || input.AdmissionStepIndex != input.HeadState.StepIndex + 1)
        {
            throw ConfigError(
                $"AdmissionStepIndex {input.AdmissionStepIndex} must equal head step {input.HeadState.StepIndex} + 1.");
        }

        if (input.ClockMinute < input.HeadState.Clock.Minute)
        {
            throw ConfigError(
                $"Admission ClockMinute {input.ClockMinute} cannot precede head clock {input.HeadState.Clock.Minute}.");
        }
    }

    private static void ValidateCandidateIdentityAndRole(CastAdmissionInput input, CastAdmissionCandidate candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate.AgentId))
        {
            throw ConfigError("Cast admission candidate requires a non-blank AgentId.");
        }

        if (string.IsNullOrWhiteSpace(candidate.DisplayName))
        {
            throw ConfigError($"Cast admission candidate '{candidate.AgentId}' requires a non-blank DisplayName.");
        }

        if (string.IsNullOrWhiteSpace(candidate.CharacterDefinitionId))
        {
            throw ConfigError(
                $"Cast admission candidate '{candidate.AgentId}' requires a CharacterDefinitionId (O-14: no invented characters).");
        }

        if (!string.Equals(candidate.Role, DramaRoles.Other, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"Mid-session cast admission supports role '{DramaRoles.Other}' only; candidate '{candidate.AgentId}' "
                + $"declares role '{candidate.Role}'.");
        }

        if (!candidate.Principal)
        {
            throw ConfigError(
                $"Mid-session cast admission requires Principal=true; candidate '{candidate.AgentId}' has Principal=false.");
        }

        if (input.HeadState.Agents.ContainsKey(candidate.AgentId))
        {
            throw ConfigError(
                $"Candidate '{candidate.AgentId}' already exists in committed state.Agents.");
        }

        foreach (var existing in input.EffectiveSetup.Cast)
        {
            if (string.Equals(existing.AgentId, candidate.AgentId, StringComparison.Ordinal))
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}' already exists in EffectiveSetup.Cast.");
            }
        }
    }

    private static CharacterDefinition RequireCharacterDefinition(
        CastAdmissionInput input,
        CastAdmissionCandidate candidate)
    {
        if (!input.Characters.TryGetValue(candidate.CharacterDefinitionId, out var definition))
        {
            throw ConfigError(
                $"Candidate '{candidate.AgentId}' references unknown CharacterDefinition "
                + $"'{candidate.CharacterDefinitionId}' (DQ-14=A, O-14: no invented characters).");
        }

        if (definition.HardLimits is null)
        {
            throw ConfigError(
                $"CharacterDefinition '{candidate.CharacterDefinitionId}' for candidate '{candidate.AgentId}' "
                + "must declare hardLimits explicitly (an empty list is valid; O-16).");
        }

        return definition;
    }

    private static CharacterPreset RequireRoleMatchedPreset(
        CastAdmissionInput input,
        string presetId,
        PresetLayer expectedLayer,
        string agentId,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(presetId))
        {
            throw ConfigError($"Candidate '{agentId}' field '{fieldName}' is required.");
        }

        if (!input.Presets.TryGetValue(presetId, out var preset))
        {
            throw ConfigError(
                $"Candidate '{agentId}' field '{fieldName}' references unknown CharacterPreset '{presetId}'.");
        }

        if (preset.Layer != expectedLayer)
        {
            throw ConfigError(
                $"Candidate '{agentId}' field '{fieldName}' references preset '{presetId}' with layer "
                + $"'{preset.Layer}', expected '{expectedLayer}'.");
        }

        var roleMatched = false;
        if (preset.Roles is not null)
        {
            foreach (var role in preset.Roles)
            {
                if (DramaRoles.SlotMatches(role, DramaRoles.Other))
                {
                    roleMatched = true;
                    break;
                }
            }
        }

        if (!roleMatched)
        {
            throw ConfigError(
                $"Candidate '{agentId}' field '{fieldName}' references preset '{presetId}', which does not match "
                + $"role '{DramaRoles.Other}'.");
        }

        return preset;
    }

    private static (string? LocationId, string FactLocationValue) ResolveArrivalLocation(
        ScenarioSetup setup,
        CastAdmissionCandidate candidate)
    {
        if (candidate.OffStage)
        {
            if (candidate.ArrivalLocationId is not null
                && !LocationVocabulary.IsOffStage(candidate.ArrivalLocationId))
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}' specifies OffStage=true together with ArrivalLocationId "
                    + $"'{candidate.ArrivalLocationId}'; choose either an arrival location or off-stage.");
            }

            return (null, LocationVocabulary.OffStageId);
        }

        if (string.IsNullOrWhiteSpace(candidate.ArrivalLocationId))
        {
            throw ConfigError(
                $"Candidate '{candidate.AgentId}' requires an explicit ArrivalLocationId (or OffStage=true / 'off-stage').");
        }

        if (LocationVocabulary.IsOffStage(candidate.ArrivalLocationId))
        {
            return (null, LocationVocabulary.OffStageId);
        }

        foreach (var location in setup.Locations)
        {
            if (string.Equals(location.Id, candidate.ArrivalLocationId, StringComparison.Ordinal))
            {
                return (location.Id, location.Id);
            }
        }

        var declared = string.Join(
            ", ",
            setup.Locations.Select(location => location.Id).OrderBy(id => id, StringComparer.Ordinal));
        throw ConfigError(
            $"Candidate '{candidate.AgentId}' ArrivalLocationId '{candidate.ArrivalLocationId}' is not declared in "
            + $"ScenarioSetup.Locations [{declared}].");
    }

    private static (string WifeId, string? HusbandId, SortedDictionary<string, string> OrderedOrigins)
        ValidateRequiredOrigins(CastAdmissionInput input, CastAdmissionCandidate candidate)
    {
        if (candidate.PairOrigins is null)
        {
            throw ConfigError(
                $"Candidate '{candidate.AgentId}' requires explicit PairOrigins (DQ-18=A).");
        }

        string? wifeId = null;
        string? husbandId = null;
        var requiredPartners = new List<(string AgentId, string Role)>();

        foreach (var pair in input.HeadState.Agents)
        {
            var agent = pair.Value;
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wifeId = agent.AgentId;
                requiredPartners.Add((agent.AgentId, agent.Role));
            }
            else if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                husbandId = agent.AgentId;
                requiredPartners.Add((agent.AgentId, agent.Role));
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                requiredPartners.Add((agent.AgentId, agent.Role));
            }
        }

        if (wifeId is null)
        {
            throw ConfigError(
                $"Session '{input.HeadState.SessionId}' has no '{DramaRoles.Wife}' agent in state; "
                + $"cannot admit '{candidate.AgentId}'.");
        }

        foreach (var partner in requiredPartners)
        {
            if (!candidate.PairOrigins.TryGetValue(partner.AgentId, out var originId)
                || string.IsNullOrWhiteSpace(originId))
            {
                throw ConfigError(
                    $"DQ-18=A requires an explicit authored OriginType for pair ('{partner.AgentId}' [{partner.Role}], "
                    + $"'{candidate.AgentId}'); missing origin is not defaulted.");
            }
        }

        var ordered = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in candidate.PairOrigins)
        {
            if (!input.HeadState.Agents.ContainsKey(pair.Key))
            {
                throw ConfigError(
                    $"PairOrigins for '{candidate.AgentId}' references unknown agent '{pair.Key}'.");
            }

            if (string.IsNullOrWhiteSpace(pair.Value) || !input.OriginTypes.ContainsKey(pair.Value))
            {
                throw ConfigError(
                    $"PairOrigins for ('{pair.Key}', '{candidate.AgentId}') references unknown OriginType '{pair.Value}'.");
            }

            ordered[pair.Key] = pair.Value;
        }

        return (wifeId, husbandId, ordered);
    }

    private static decimal ResolveOpeningOpportunity(ScenarioSetup setup, string scenarioId)
    {
        if (setup.Environments is null || setup.Environments.Count == 0)
        {
            throw ConfigError(
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='environments': required to seed dyad opportunity.");
        }

        if (string.IsNullOrWhiteSpace(setup.DefaultEnvironmentId))
        {
            throw ConfigError(
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='defaultEnvironmentId': required to seed dyad opportunity.");
        }

        ScenarioEnvironment? defaultEnv = null;
        foreach (var env in setup.Environments)
        {
            if (string.Equals(env.Id, setup.DefaultEnvironmentId, StringComparison.Ordinal))
            {
                defaultEnv = env;
                break;
            }
        }

        if (defaultEnv is null || !FrameBands.TryParseOpportunity(defaultEnv.Opportunity, out var band))
        {
            throw ConfigError(
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='defaultEnvironmentId': "
                + $"'{setup.DefaultEnvironmentId}' does not name an environment with a valid opportunity band.");
        }

        return FrameBands.Floor(band);
    }

    // --- Speech profile & 4-axis pin validation. ---

    private static (SpeechProfile Profile, CastAdmissionSpeechPin? Pin) ResolveSpeechProfile(
        CastAdmissionCandidate candidate,
        CharacterDefinition definition,
        GenesisRng rng,
        string dimsStream)
    {
        if (definition.SpeechProfile is not { } standing)
        {
            throw ConfigError(
                $"CharacterDefinition '{candidate.CharacterDefinitionId}' for candidate '{candidate.AgentId}' "
                + "requires an authored SpeechProfile.");
        }

        ValidateSpeechProfileBounds(standing, candidate.AgentId, candidate.CharacterDefinitionId);
        SpeechAdorationRules.Validate(DramaRoles.Other, standing.Adoration, candidate.AgentId);
        SpeechHusbandReferenceRules.Validate(DramaRoles.Other, standing.HusbandReference, candidate.AgentId);

        var hasPin = candidate.SpeechVocal is not null
            || candidate.SpeechExplicit is not null
            || candidate.SpeechAdoration is not null
            || candidate.SpeechHusbandReference is not null;

        if (hasPin)
        {
            if (candidate.SpeechVocal is { } pinnedVocal
                && (pinnedVocal < standing.VocalMin || pinnedVocal > standing.VocalMax))
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}', Field='speechVocal': {pinnedVocal} is outside the character's "
                    + $"vocal range ({standing.VocalMin}-{standing.VocalMax}).");
            }

            if (candidate.SpeechExplicit is { } pinnedExplicit
                && (pinnedExplicit < standing.ExplicitMin || pinnedExplicit > standing.ExplicitMax))
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}', Field='speechExplicit': {pinnedExplicit} is outside the "
                    + $"character's explicit range ({standing.ExplicitMin}-{standing.ExplicitMax}).");
            }

            string? adorationPin = null;
            if (candidate.SpeechAdoration is { } pinnedAdoration)
            {
                SpeechAdorationRules.Validate(DramaRoles.Other, pinnedAdoration, candidate.AgentId);
                if (pinnedAdoration > standing.Adoration)
                {
                    throw ConfigError(
                        $"Candidate '{candidate.AgentId}', Field='speechAdoration': {pinnedAdoration} exceeds the "
                        + $"character's adoration allowance ({standing.Adoration}).");
                }

                adorationPin = pinnedAdoration.ToString();
            }

            string? husbandRefPin = null;
            if (candidate.SpeechHusbandReference is { } pinnedHusbandRef)
            {
                SpeechHusbandReferenceRules.Validate(DramaRoles.Other, pinnedHusbandRef, candidate.AgentId);
                if (pinnedHusbandRef > standing.HusbandReference)
                {
                    throw ConfigError(
                        $"Candidate '{candidate.AgentId}', Field='speechHusbandReference': {pinnedHusbandRef} exceeds the "
                        + $"character's husband-reference allowance ({standing.HusbandReference}).");
                }

                husbandRefPin = pinnedHusbandRef.ToString();
            }

            var pin = new CastAdmissionSpeechPin(
                candidate.SpeechVocal,
                candidate.SpeechExplicit,
                adorationPin,
                husbandRefPin);

            return (standing, pin);
        }

        if (definition.SpeechOptions is { Count: > 0 } options)
        {
            var weights = new List<decimal>(options.Count);
            foreach (var option in options)
            {
                weights.Add(option.Weight);
            }

            var index = rng.WeightedIndex(weights, dimsStream, "speech:" + candidate.AgentId);
            var drawn = options[index].Profile;
            ValidateSpeechProfileBounds(drawn, candidate.AgentId, candidate.CharacterDefinitionId);
            SpeechAdorationRules.Validate(DramaRoles.Other, drawn.Adoration, candidate.AgentId);
            SpeechHusbandReferenceRules.Validate(DramaRoles.Other, drawn.HusbandReference, candidate.AgentId);
            return (drawn, null);
        }

        return (standing, null);
    }

    private static void ValidateSpeechProfileBounds(SpeechProfile profile, string agentId, string definitionId)
    {
        if (profile.VocalMin < SpeechProfile.VocalFloor
            || profile.VocalMin > SpeechProfile.VocalCeiling
            || profile.VocalMax < SpeechProfile.VocalFloor
            || profile.VocalMax > SpeechProfile.VocalCeiling
            || profile.VocalMin > profile.VocalMax)
        {
            throw ConfigError(
                $"CharacterDefinition '{definitionId}' for candidate '{agentId}' has invalid vocal range "
                + $"[{profile.VocalMin}, {profile.VocalMax}].");
        }

        if (profile.ExplicitMin < SpeechProfile.ExplicitFloor
            || profile.ExplicitMin > SpeechProfile.ExplicitCeiling
            || profile.ExplicitMax < SpeechProfile.ExplicitFloor
            || profile.ExplicitMax > SpeechProfile.ExplicitCeiling
            || profile.ExplicitMin > profile.ExplicitMax)
        {
            throw ConfigError(
                $"CharacterDefinition '{definitionId}' for candidate '{agentId}' has invalid explicit range "
                + $"[{profile.ExplicitMin}, {profile.ExplicitMax}].");
        }
    }

    // --- Deterministic sampling (dimensions, pools, limits, tags). ---

    private static long DeriveAdmissionSeed(long sessionSeed, int admissionStepIndex, string agentId)
    {
        var mixed = (ulong)sessionSeed
            ^ RandomStreams.SplitMix64((ulong)admissionStepIndex)
            ^ RandomStreams.Fnv1a64("cast-admission|" + agentId);
        return unchecked((long)RandomStreams.SplitMix64(mixed));
    }

    private static SortedDictionary<string, decimal> SampleAgentDimensions(
        CastAdmissionCandidate candidate,
        CharacterDefinition definition,
        CharacterPreset personality,
        CharacterPreset sexualSelf,
        CharacterPreset? circumstance,
        GenesisRng rng,
        string dimsStream)
    {
        var selections = new List<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)>
        {
            (candidate.PersonalityPresetId, PresetLayer.Personality, personality.Ranges),
            (candidate.SexualSelfPresetId, PresetLayer.SexualSelf, sexualSelf.Ranges),
        };
        if (circumstance is not null && candidate.CircumstancePresetId is not null)
        {
            selections.Add((candidate.CircumstancePresetId, PresetLayer.Circumstance, circumstance.Ranges));
        }

        var ranges = GenesisPresetRanges.Merge(selections);

        var narrow = new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal);
        if (definition.Narrow is not null)
        {
            foreach (var range in definition.Narrow)
            {
                if (!narrow.TryAdd(range.Path, range))
                {
                    throw ConfigError($"Candidate '{candidate.AgentId}' narrows '{range.Path}' more than once.");
                }
            }
        }

        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in ranges)
        {
            var range = pair.Value.Range;
            var effective = range;
            if (narrow.TryGetValue(pair.Key, out var narrowRange))
            {
                if (narrowRange.Min < range.Min || narrowRange.Max > range.Max)
                {
                    throw ConfigError(
                        $"Candidate '{candidate.AgentId}' narrow range [{narrowRange.Min}, {narrowRange.Max}] for "
                        + $"'{pair.Key}' is outside preset range [{range.Min}, {range.Max}].");
                }

                effective = narrowRange;
            }

            var spec = ResolveAgentSpec(pair.Key, $"Candidate '{candidate.AgentId}' preset range");
            if (effective.Min < spec.Min || effective.Max > spec.Max)
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}' range [{effective.Min}, {effective.Max}] for '{pair.Key}' is "
                    + $"outside registry bounds [{spec.Min}, {spec.Max}].");
            }

            dimensions[pair.Key] = rng.Range(
                effective.Min,
                effective.Max,
                dimsStream,
                $"dimension:{candidate.AgentId}:{pair.Key}");
        }

        foreach (var pair in narrow)
        {
            if (!ranges.ContainsKey(pair.Key))
            {
                throw ConfigError(
                    $"Candidate '{candidate.AgentId}' narrows '{pair.Key}', which no selected preset declares.");
            }
        }

        foreach (var scale in PhysicalAttributesMapping.All)
        {
            if (dimensions.ContainsKey(scale.Dimension))
            {
                continue;
            }

            var (value, _) = PhysicalAttributesMapping.Project(scale.Dimension, definition.PhysicalAttributes);
            dimensions[scale.Dimension] = value;
        }

        // Exact parity with GenesisDraftBuilder non-preset bookkeeping & neutral baseline seeds (never overwrites a preset draw).
        WriteSeedDefaultIfAbsent(dimensions, "affect.oversensitivity", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "memory.lastFinishIntensity", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "need.attentionDeficit", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "refusalBump", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "betrayalGravity", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.acceptance", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.selfRegard", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.attentiveness", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.perceptiveness", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.jealousy", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.compersion", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.voyeurism", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.encouragement", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.humiliation", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.exhibitionism", 0m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.warmth", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.riskTolerance", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.manipulativeness", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.receptivity", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.discretion", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.assertiveness", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.boundaryFirmness", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.conscience", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "disposition.standards", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "need.climax", 50m);
        WriteSeedDefaultIfAbsent(dimensions, "need.toGive", 50m);
        // D-583: venturesome is preset-supplied for the wives; a neutral 50 keeps the read total for everyone else.
        WriteSeedDefaultIfAbsent(dimensions, "affect.venturesome", 50m);

        return dimensions;
    }

    private static void WriteSeedDefaultIfAbsent(
        SortedDictionary<string, decimal> dimensions,
        string dimension,
        decimal value)
    {
        if (!dimensions.ContainsKey(dimension))
        {
            dimensions[dimension] = value;
        }
    }

    private static NumericSpec ResolveAgentSpec(string path, string owner)
    {
        var spec = DimensionRegistry.ResolveNumericSpec("agent", path.Split('.'));
        if (spec is null)
        {
            throw ConfigError($"{owner}: '{path}' is not a writable agent dimension in the registry.");
        }

        return spec;
    }

    private static IReadOnlyList<string> SamplePool(
        PoolAndCount? poolAndCount,
        string agentId,
        string field,
        GenesisRng rng,
        string stream)
    {
        if (poolAndCount is null)
        {
            return [];
        }

        if (poolAndCount.Pool.Count == 0)
        {
            if (poolAndCount.Count.Max > 0)
            {
                throw ConfigError(
                    $"Candidate '{agentId}' has an empty {field} pool but count range [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}].");
            }

            return [];
        }

        if (poolAndCount.Count.Min > poolAndCount.Pool.Count || poolAndCount.Count.Max < poolAndCount.Count.Min)
        {
            throw ConfigError(
                $"Candidate '{agentId}' {field} count range [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}] "
                + $"cannot be drawn from a pool of {poolAndCount.Pool.Count}.");
        }

        var count = rng.Count(poolAndCount.Count.Min, poolAndCount.Count.Max, stream, $"count:{agentId}:{field}");
        var indexes = rng.WeightedDistinct(poolAndCount.Pool, count, stream, $"tags:{agentId}:{field}");
        var tags = new List<string>(indexes.Count);
        foreach (var index in indexes)
        {
            tags.Add(poolAndCount.Pool[index].Tag);
        }

        return tags;
    }

    private static IReadOnlyList<Limit> BuildLimits(
        string agentId,
        CharacterDefinition definition,
        string sexualSelfPresetId,
        CharacterPreset sexualSelf)
    {
        var limits = new List<Limit>(definition.HardLimits.Count);
        var hard = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in definition.HardLimits)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw ConfigError($"Candidate '{agentId}' declares a blank hard limit tag (O-16).");
            }

            if (!hard.Add(tag))
            {
                throw ConfigError($"Candidate '{agentId}' declares hard limit '{tag}' more than once (O-16).");
            }

            limits.Add(new Limit(tag, Hard: true));
        }

        if (sexualSelf.SoftLimits is not null)
        {
            foreach (var tag in sexualSelf.SoftLimits)
            {
                if (hard.Contains(tag))
                {
                    throw ConfigError(
                        $"Candidate '{agentId}' preset '{sexualSelfPresetId}' lists hard limit '{tag}' as a soft limit (O-16).");
                }

                limits.Add(new Limit(tag, Hard: false));
            }
        }

        return limits;
    }

    private static IReadOnlyList<string> UnionAttractions(IReadOnlyList<string>? first, IReadOnlyList<string>? second)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (first is not null)
        {
            foreach (var tag in first)
            {
                if (seen.Add(tag))
                {
                    result.Add(tag);
                }
            }
        }

        if (second is not null)
        {
            foreach (var tag in second)
            {
                if (seen.Add(tag))
                {
                    result.Add(tag);
                }
            }
        }

        return result;
    }

    // --- CEL state, NeedSeed / AffectSeed rules, compatibility & directional attraction. ---

    private static ScenarioSetup BuildLivePresenceSetup(
        ScenarioSetup expandedSetup,
        DramaState headState,
        string newAgentId,
        string? newLocationId)
    {
        var livePresence = new List<Presence>(headState.Agents.Count + 1);
        foreach (var pair in headState.Agents)
        {
            if (pair.Value.LocationId is { } loc)
            {
                livePresence.Add(new Presence(pair.Key, loc));
            }
        }

        if (newLocationId is not null)
        {
            livePresence.Add(new Presence(newAgentId, newLocationId));
        }

        return expandedSetup with { StartPresence = livePresence };
    }

    private static GenesisCelState BuildCelState(
        ScenarioSetup liveSetup,
        CastAdmissionInput input,
        AgentSeed newAgentSeed)
    {
        var celState = new GenesisCelState(liveSetup, input.SessionSettings);
        foreach (var pair in input.HeadState.Agents)
        {
            celState.Agents[pair.Key] = ToReadOnlyAgentSeed(pair.Value);
        }

        celState.Agents[newAgentSeed.AgentId] = newAgentSeed;

        foreach (var pair in input.HeadState.Couples)
        {
            var couple = pair.Value;
            celState.Couples[pair.Key] = new CoupleSeed(
                couple.A,
                couple.B,
                couple.Type,
                couple.Frequency,
                couple.Variety,
                couple.InitiativeBalance,
                CopyDecimals(couple.Satisfaction),
                string.Empty);
        }

        foreach (var pair in input.HeadState.Dyads)
        {
            var dyad = pair.Value;
            celState.Dyads[pair.Key] = new DyadSeed(
                dyad.A,
                dyad.B,
                dyad.OriginTypeId,
                CopyDecimals(dyad.Dims),
                []);
        }

        var existingReasons = new List<ReasonSeed>(input.HeadState.Reasons.Count);
        foreach (var pair in input.HeadState.Reasons)
        {
            existingReasons.Add(new ReasonSeed(
                pair.Value.AgentId,
                pair.Value.ReasonId,
                pair.Value.Progress,
                pair.Value.Active));
        }

        celState.SetReasons(existingReasons);
        celState.SetFacts(input.HeadState.Facts);
        return celState;
    }

    private static AgentSeed ToReadOnlyAgentSeed(AgentRuntime runtime)
    {
        var definitionId = string.Empty;
        if (runtime.CharacterDefinitionId is not null)
        {
            definitionId = runtime.CharacterDefinitionId;
        }

        return new AgentSeed(
            runtime.AgentId,
            runtime.Role,
            runtime.Control,
            runtime.Principal,
            runtime.DisplayName,
            definitionId,
            new GenesisPresetRefs(string.Empty, string.Empty, null),
            CopyDecimals(runtime.Dims),
            runtime.Desires.ToList(),
            runtime.Fantasies.ToList(),
            runtime.Limits.ToList(),
            runtime.Attractions.ToList(),
            runtime.TraitTags.ToList(),
            string.Empty);
    }

    private static void ApplySeedRules(
        CastAdmissionInput input,
        AgentSeed newAgentSeed,
        GenesisCelState celState,
        GenesisRuleKind kind)
    {
        var orderedRuleKeys = input.GenesisRules.Keys.OrderBy(key => key, StringComparer.Ordinal);
        foreach (var ruleId in orderedRuleKeys)
        {
            var rule = input.GenesisRules[ruleId];
            if (rule.RuleKind != kind)
            {
                continue;
            }

            if (rule.Target is null || !GenesisDimensions.IsAgentDimension(rule.Target))
            {
                throw ConfigError($"GenesisRule '{ruleId}' targets invalid agent dimension '{rule.Target}'.");
            }

            if (rule.Value is null)
            {
                throw ConfigError($"GenesisRule '{ruleId}' has no value expression.");
            }

            var spec = ResolveAgentSpec(rule.Target, $"GenesisRule '{ruleId}'");
            var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["self"] = newAgentSeed.AgentId,
            };
            var value = GenesisCelPredicate.EvaluateValue(
                rule.Value,
                "genesisRule." + ruleId + ".value",
                celState,
                bindings);
            if (value is not decimal number)
            {
                throw ConfigError(
                    $"GenesisRule '{ruleId}' evaluated to a non-number for admitted agent '{newAgentSeed.AgentId}'.");
            }

            if (number < spec.Min || number > spec.Max)
            {
                throw ConfigError(
                    $"GenesisRule '{ruleId}' produced {number} for '{newAgentSeed.AgentId}.{rule.Target}', "
                    + $"outside registry bounds [{spec.Min}, {spec.Max}].");
            }

            newAgentSeed.Dimensions[rule.Target] = number;
        }
    }

    private static void RequireEveryRequiredDimension(AgentSeed agent)
    {
        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            if (!agent.Dimensions.ContainsKey(dimension))
            {
                throw ConfigError(
                    $"Admitted agent '{agent.AgentId}' has no source for required dimension '{dimension}' "
                    + "(a preset range or a GenesisRule is required).");
            }
        }
    }

    private static GenesisInput BuildGenesisInputBridge(CastAdmissionInput input, ScenarioSetup liveSetup)
    {
        return new GenesisInput(
            input.HeadState.SessionId,
            input.ScenarioId,
            1,
            new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            input.SessionSeed,
            GenesisSeedMode.AutoAccept,
            liveSetup,
            input.SessionSettings,
            ToSorted(input.Characters),
            ToSorted(input.Presets),
            ToSorted(input.OriginTypes),
            ToSorted(input.GenesisRules),
            ToSorted(input.CompatibilityRules),
            ToSorted(input.FactTypes),
            new SortedDictionary<string, RoleDefinition>(StringComparer.Ordinal),
            ToSorted(input.Reasons),
            input.Engine,
            []);
    }

    private static SortedDictionary<string, GenesisDraftBuilder.MutableDyad> BuildMutableDyads(
        CastAdmissionInput input,
        GenesisInput genesisInput,
        GenesisCelState celState,
        GenesisRng rng,
        string candidateId,
        string wifeId,
        string? husbandId,
        SortedDictionary<string, string> orderedPartnerOrigins,
        decimal openingOpportunity,
        List<Fact> backstoryFacts)
    {
        var dyads = new SortedDictionary<string, GenesisDraftBuilder.MutableDyad>(StringComparer.Ordinal);
        var scratchProvenance = new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal);

        foreach (var pair in orderedPartnerOrigins)
        {
            var partnerId = pair.Key;
            var originId = pair.Value;
            var origin = input.OriginTypes[originId];
            var dyadStream = DyadStreamName(candidateId, partnerId);

            for (var i = 0; i < origin.BackstoryFacts.Count; i++)
            {
                var fact = origin.BackstoryFacts[i];
                if (!input.FactTypes.ContainsKey(fact.FactTypeId))
                {
                    throw ConfigError(
                        $"OriginType '{originId}' references unknown FactType '{fact.FactTypeId}'.");
                }

                var args = GenesisValues.NormalizeArgs(
                    fact.Args,
                    $"OriginType '{originId}' backstory fact {i} ('{fact.FactTypeId}')");
                backstoryFacts.Add(new Fact(
                    $"admission:{input.AdmissionStepIndex}:{candidateId}:origin:{partnerId}:{i}",
                    fact.FactTypeId,
                    args,
                    FactProvenance.Engine,
                    FactChannels.Backstory,
                    true,
                    input.ClockMinute,
                    input.AdmissionStepIndex,
                    false,
                    null,
                    null));
            }

            var forward = CreateAdmittedOriginDyad(
                genesisInput,
                celState,
                scratchProvenance,
                rng,
                dyadStream,
                partnerId,
                candidateId,
                originId,
                origin,
                openingOpportunity);
            var backward = CreateAdmittedOriginDyad(
                genesisInput,
                celState,
                scratchProvenance,
                rng,
                dyadStream,
                candidateId,
                partnerId,
                originId,
                origin,
                openingOpportunity);

            dyads[GenesisCollections.DirectedKey(partnerId, candidateId)] = forward;
            dyads[GenesisCollections.DirectedKey(candidateId, partnerId)] = backward;
        }

        // Apply wife-origin TrustWithHusband / ClosenessWithHusband ranges onto the husband->candidate dyad when authored.
        if (husbandId is not null)
        {
            var wifeOriginId = orderedPartnerOrigins[wifeId];
            var wifeOrigin = input.OriginTypes[wifeOriginId];
            if (wifeOrigin.Ranges.TrustWithHusband is not null || wifeOrigin.Ranges.ClosenessWithHusband is not null)
            {
                var husbandKey = GenesisCollections.DirectedKey(husbandId, candidateId);
                var husbandDyad = dyads[husbandKey];
                var husbandStream = DyadStreamName(candidateId, husbandId);
                if (wifeOrigin.Ranges.TrustWithHusband is not null)
                {
                    husbandDyad.Vector["trust"] = SampleZeroToHundredRange(
                        wifeOrigin.Ranges.TrustWithHusband,
                        rng,
                        husbandStream,
                        $"origin:{wifeOriginId}:husbandTrust");
                }

                if (wifeOrigin.Ranges.ClosenessWithHusband is not null)
                {
                    husbandDyad.Vector["closeness"] = SampleZeroToHundredRange(
                        wifeOrigin.Ranges.ClosenessWithHusband,
                        rng,
                        husbandStream,
                        $"origin:{wifeOriginId}:husbandCloseness");
                }

                celState.Dyads[husbandKey] = husbandDyad.ToSeed();
            }
        }

        return dyads;
    }

    private static GenesisDraftBuilder.MutableDyad CreateAdmittedOriginDyad(
        GenesisInput genesisInput,
        GenesisCelState celState,
        SortedDictionary<string, GenesisProvenance> scratchProvenance,
        GenesisRng rng,
        string dyadStream,
        string a,
        string b,
        string originId,
        OriginType origin,
        decimal openingOpportunity)
    {
        var vector = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["access"] = SampleZeroToHundredRange(origin.Ranges.Access, rng, dyadStream, $"origin:{originId}:{a}|{b}:access"),
            ["familiarity"] = SampleZeroToHundredRange(origin.Ranges.Familiarity, rng, dyadStream, $"origin:{originId}:{a}|{b}:familiarity"),
            ["stakes"] = SampleZeroToHundredRange(origin.Ranges.Stakes, rng, dyadStream, $"origin:{originId}:{a}|{b}:stakes"),
            ["attraction"] = 0m,
            ["friction"] = 0m,
            ["trust"] = 0m,
            ["closeness"] = 0m,
            ["resentment"] = 0m,
            ["love"] = 0m,
            ["commitment"] = 0m,
            ["respect"] = 0m,
            ["rivalry"] = 0m,
            ["peakFinishIntensity"] = 0m,
            ["opportunity"] = openingOpportunity,
            ["concealment"] = 0m,
            ["noise"] = 0m,
            ["refusalWear"] = 0m,
        };

        if (origin.Ranges.Power is not null)
        {
            vector["power"] = SampleZeroToHundredRange(
                origin.Ranges.Power,
                rng,
                dyadStream,
                $"origin:{originId}:{a}|{b}:power");
        }

        var dyad = new GenesisDraftBuilder.MutableDyad(a, b, originId, vector);
        var key = GenesisCollections.DirectedKey(a, b);
        celState.Dyads[key] = dyad.ToSeed();
        GenesisDraftBuilder.ApplyCompatibility(genesisInput, celState, scratchProvenance, a, b, vector, key);
        celState.Dyads[key] = dyad.ToSeed();
        return dyad;
    }

    private static decimal SampleZeroToHundredRange(
        PayloadRange range,
        GenesisRng rng,
        string stream,
        string purpose)
    {
        if (range.Min < 0m || range.Max > 100m || range.Min > range.Max)
        {
            throw ConfigError($"Range [{range.Min}, {range.Max}] on '{purpose}' is outside 0-100.");
        }

        return rng.Range(range, stream, purpose);
    }

    private static void DeriveAttractions(
        GenesisInput genesisInput,
        GenesisCelState celState,
        GenesisRng rng,
        SortedDictionary<string, GenesisDraftBuilder.MutableDyad> dyads)
    {
        foreach (var pair in dyads)
        {
            var dyad = pair.Value;
            var chemistry = GenesisAttraction.Chemistry(genesisInput, celState, dyad.A, dyad.B, dyad.Vector);
            dyad.Vector["attraction"] = GenesisAttraction.Derive(
                celState.Agents[dyad.A],
                celState.Agents[dyad.B],
                chemistry,
                genesisInput.Engine.GenesisClickSpread,
                rng,
                marriage: null,
                dyad.Vector);
            celState.Dyads[pair.Key] = dyad.ToSeed();
        }
    }

    private static IReadOnlyList<DyadRuntime> BuildDyadRuntimes(
        SortedDictionary<string, GenesisDraftBuilder.MutableDyad> mutableDyads)
    {
        var result = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal);
        foreach (var pair in mutableDyads)
        {
            var dyad = pair.Value;
            result[pair.Key] = new DyadRuntime(
                dyad.A,
                dyad.B,
                dyad.OriginTypeId,
                DirectedDims(dyad.Vector));
        }

        // DATA-MODEL 4.2: symmetric dimensions live under the ordinal-sorted pair key (matching GenesisStateBuilder.BuildDyads).
        var symmetric = new SortedDictionary<string, SortedDictionary<string, decimal>>(StringComparer.Ordinal);
        foreach (var pair in mutableDyads)
        {
            var dyad = pair.Value;
            var ordered = GenesisCollections.OrderedKey(dyad.A, dyad.B);
            var isLower = GenesisCollections.CompareIds(dyad.A, dyad.B) <= 0;
            if (symmetric.ContainsKey(ordered) && !isLower)
            {
                continue;
            }

            symmetric[ordered] = SymmetricDims(dyad.Vector);
        }

        foreach (var pair in symmetric)
        {
            var directed = result[pair.Key];
            var merged = CopyDecimals(directed.Dims);
            foreach (var dim in pair.Value)
            {
                merged[dim.Key] = dim.Value;
            }

            result[pair.Key] = directed with { Dims = merged };
        }

        return result.Values.ToList();
    }

    private static SortedDictionary<string, decimal> DirectedDims(SortedDictionary<string, decimal> vector)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in vector)
        {
            if (GenesisDimensions.IsDirectedDyadDimension(pair.Key))
            {
                dims[pair.Key] = pair.Value;
            }
        }

        return dims;
    }

    private static SortedDictionary<string, decimal> SymmetricDims(SortedDictionary<string, decimal> vector)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in vector)
        {
            if (GenesisDimensions.IsSymmetricDyadDimension(pair.Key))
            {
                dims[pair.Key] = pair.Value;
            }
        }

        return dims;
    }

    private static IReadOnlyList<ReasonTrack> BuildReasons(
        CastAdmissionInput input,
        string candidateId,
        GenesisCelState celState)
    {
        var reasons = new List<ReasonTrack>();

        // D-618: the same cast-role bindings the runtime reason pass and the genesis reason evaluation supply (first agent
        // in id order per role), so a role-naming reason entry evaluates at mid-session admission too.
        var roleBindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in celState.Agents)
        {
            if (!string.IsNullOrWhiteSpace(pair.Value.Role) && !roleBindings.ContainsKey(pair.Value.Role))
            {
                roleBindings[pair.Value.Role] = pair.Key;
            }
        }

        var orderedKeys = input.Reasons.Keys.OrderBy(key => key, StringComparer.Ordinal);
        foreach (var reasonId in orderedKeys)
        {
            var definition = input.Reasons[reasonId];
            if (!DramaRoles.SlotMatches(definition.SubjectRole, DramaRoles.Other))
            {
                continue;
            }

            var bindings = new SortedDictionary<string, object>(roleBindings, StringComparer.Ordinal)
            {
                ["self"] = candidateId,
            };
            var active = GenesisCelPredicate.Evaluate(
                definition.Entry,
                "reasonDefinition." + reasonId + ".entry",
                celState,
                bindings);
            reasons.Add(new ReasonTrack(candidateId, reasonId, 0m, active));
        }

        return reasons;
    }

    // --- Engine facts (cast-admitted, arrived, garment-worn, backstory/history; ZERO encounter mutation). ---

    private static void AppendStatedFacts(
        CastAdmissionInput input,
        IReadOnlyList<PropositionSeed>? definitionFacts,
        IReadOnlyList<PropositionSeed> candidateFacts,
        string candidateId,
        List<Fact> target)
    {
        var index = 0;
        if (definitionFacts is not null)
        {
            foreach (var seed in definitionFacts)
            {
                AddValidatedStatedFact(input, seed, candidateId, "def", index++, target);
            }
        }

        foreach (var seed in candidateFacts)
        {
            AddValidatedStatedFact(input, seed, candidateId, "cand", index++, target);
        }
    }

    private static void AddValidatedStatedFact(
        CastAdmissionInput input,
        PropositionSeed seed,
        string candidateId,
        string tag,
        int index,
        List<Fact> target)
    {
        if (!input.FactTypes.ContainsKey(seed.FactTypeId))
        {
            throw ConfigError(
                $"Candidate '{candidateId}' stated fact references unknown FactType '{seed.FactTypeId}'.");
        }

        var args = GenesisValues.NormalizeArgs(
            seed.Args,
            $"Candidate '{candidateId}' stated fact {index} ('{seed.FactTypeId}')");
        target.Add(new Fact(
            $"admission:{input.AdmissionStepIndex}:{candidateId}:stated:{tag}:{index}",
            seed.FactTypeId,
            args,
            FactProvenance.Engine,
            FactChannels.Backstory,
            seed.Truth,
            input.ClockMinute,
            input.AdmissionStepIndex,
            false,
            null,
            null));
    }

    private static void AppendHistoryFacts(
        CastAdmissionInput input,
        string wifeId,
        AgentSeed newAgentSeed,
        string wifeOriginId,
        List<Fact> target)
    {
        var wifeDyad = new DyadSeed(
            wifeId,
            newAgentSeed.AgentId,
            wifeOriginId,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            []);
        if (!DyadHistory.ImpliesHistory(wifeDyad, newAgentSeed))
        {
            return;
        }

        var key = GenesisCollections.OrderedKey(wifeId, newAgentSeed.AgentId);
        target.Add(new Fact(
            $"admission:{input.AdmissionStepIndex}:{newAgentSeed.AgentId}:history:{key}",
            DyadHistory.FactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wifeId,
                ["b"] = newAgentSeed.AgentId,
            },
            FactProvenance.Engine,
            FactChannels.Backstory,
            true,
            input.ClockMinute,
            input.AdmissionStepIndex,
            false,
            null,
            null));

        target.Add(new Fact(
            $"admission:{input.AdmissionStepIndex}:{newAgentSeed.AgentId}:contact:{key}",
            PostCrossing.SexualContactFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wifeId,
                ["b"] = newAgentSeed.AgentId,
                ["what"] = PostCrossing.ContactPenetrative,
            },
            FactProvenance.Engine,
            FactChannels.Backstory,
            true,
            input.ClockMinute,
            input.AdmissionStepIndex,
            false,
            null,
            null));

        target.Add(new Fact(
            $"admission:{input.AdmissionStepIndex}:{newAgentSeed.AgentId}:crossed:{key}",
            PostCrossing.CrossedFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wifeId,
                ["b"] = newAgentSeed.AgentId,
            },
            FactProvenance.Engine,
            FactChannels.Backstory,
            true,
            input.ClockMinute,
            input.AdmissionStepIndex,
            false,
            null,
            null));
    }

    private static IReadOnlyList<Fact> BuildAdmissionFacts(
        CastAdmissionInput input,
        CastAdmissionCandidate candidate,
        CastMember newCastMember,
        AgentSeed newAgentSeed,
        string? resolvedLocationId,
        string admittedLocFactValue,
        string wifeOriginId,
        IReadOnlyList<Fact> backstoryFacts,
        GenesisRng rng,
        long admissionSeed)
    {
        var facts = new List<Fact>(2 + backstoryFacts.Count);

        facts.Add(new Fact(
            $"admission:{input.AdmissionStepIndex}:{candidate.AgentId}:cast-admitted",
            CastAdmittedFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["agent"] = candidate.AgentId,
                ["role"] = DramaRoles.Other,
                ["definition"] = candidate.CharacterDefinitionId,
                ["loc"] = admittedLocFactValue,
                ["origin"] = wifeOriginId,
            },
            FactProvenance.Engine,
            FactChannels.Backstory,
            true,
            input.ClockMinute,
            input.AdmissionStepIndex,
            false,
            null,
            null));

        if (resolvedLocationId is not null)
        {
            facts.Add(new Fact(
                $"admission:{input.AdmissionStepIndex}:{candidate.AgentId}:arrived",
                ArrivedFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = candidate.AgentId,
                    ["loc"] = resolvedLocationId,
                },
                FactProvenance.Engine,
                FactChannels.Public,
                true,
                input.ClockMinute,
                input.AdmissionStepIndex,
                false,
                null,
                null));
        }

        if (newCastMember.Wardrobe is { } wardrobe)
        {
            var outfit = wardrobe.InitialOutfit;
            if (outfit.Count == 0 && wardrobe.Catalogue.Count > 0)
            {
                var lean = WardrobeLeanMatch.None;
                if (input.WardrobeLeanRules is { Count: > 0 })
                {
                    lean = WardrobeLeanRuleEvaluator.EvaluateDetailed(
                        input.WardrobeLeanRules,
                        new WardrobeLeanCharacterState(
                            newAgentSeed.Role,
                            WardrobeLeanStatMap.FromDimensions(newAgentSeed.Dimensions),
                            EncounterStats: null));
                }

                var wardrobeDraw = rng.Uniform(
                    WardrobeStreamName(candidate.AgentId),
                    $"wardrobe:{candidate.AgentId}:resolve");
                var wardrobeSeed = unchecked((long)RandomStreams.SplitMix64(
                    (ulong)admissionSeed
                    ^ RandomStreams.Fnv1a64(wardrobeDraw.ToString(CultureInfo.InvariantCulture))));

                outfit = WardrobeStartResolver.Resolve(
                    newCastMember,
                    resolvedLocationId,
                    input.EffectiveSetup.Locations,
                    lean,
                    wardrobeSeed,
                    input.EffectiveSetup.StartingGarmentHints);
            }

            for (var i = 0; i < outfit.Count; i++)
            {
                var worn = outfit[i];
                var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["agent"] = candidate.AgentId,
                    ["article"] = worn.Article,
                    ["garment"] = worn.Garment,
                };
                if (!string.IsNullOrWhiteSpace(worn.AssetId))
                {
                    args["assetId"] = worn.AssetId;
                }

                if (!string.IsNullOrWhiteSpace(worn.Detail))
                {
                    args["detail"] = worn.Detail;
                }

                facts.Add(new Fact(
                    $"admission:{input.AdmissionStepIndex}:{candidate.AgentId}:wardrobe:{i}",
                    GarmentFactTypes.Worn,
                    args,
                    FactProvenance.Engine,
                    FactChannels.Backstory,
                    true,
                    input.ClockMinute,
                    input.AdmissionStepIndex,
                    false,
                    null,
                    null));
            }
        }

        facts.AddRange(backstoryFacts);
        return facts;
    }

    // --- Collection & error helpers. ---

    private static IReadOnlyList<PropositionSeed> CopyPropositionList(IReadOnlyList<PropositionSeed>? source)
    {
        if (source is null || source.Count == 0)
        {
            return [];
        }

        return source.ToList();
    }

    private static IReadOnlyList<string> CopyTagList(IReadOnlyList<string>? source)
    {
        if (source is null || source.Count == 0)
        {
            return [];
        }

        return source.ToList();
    }

    private static SortedDictionary<string, decimal> CopyDecimals(SortedDictionary<string, decimal> source)
    {
        var copy = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in source)
        {
            copy[pair.Key] = pair.Value;
        }

        return copy;
    }

    private static SortedDictionary<string, T> ToSorted<T>(IReadOnlyDictionary<string, T> source)
    {
        var copy = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var pair in source)
        {
            copy[pair.Key] = pair.Value;
        }

        return copy;
    }

    private static DramaConfigurationException ConfigError(string message) => new("DRAMA-CFG-002", message);
}
