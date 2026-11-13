using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// The pinned catalog slice one step reads (ARCHITECTURE-V2 section 7 stage 0: "Head state, pinned catalog versions,
/// resolved config"). It carries only the kinds the orchestrator consumes; every lookup fails fast with
/// <c>DRAMA-CFG-001</c> naming the kind and entry id, never a default.
/// </summary>
public sealed record DramaStepCatalog(
    EngineSettings Engine,
    ScenarioSetup Setup,
    TimeframeProfile Timeframe,
    WritingStyle Style,
    VerifierPolicy Policy,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<FactTypeEntry> LoadBearingFactTypes,
    IReadOnlyList<DriftRuleEntry> DriftRules,
    IReadOnlyList<TendencyBundleEntry> TendencyBundles,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<IntensityRungEntry> IntensityRungs,
    IReadOnlyDictionary<string, TempoBounds> Tempos,
    IReadOnlyDictionary<string, string> Voices,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    Prologue Prologue,
    LocationMap Locations)
{
    /// <summary>The storylet with <paramref name="storyletId"/>, or a <c>DRAMA-CFG-001</c> diagnostic.</summary>
    public StoryletEntry RequireStorylet(string storyletId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        if (TryStorylet(storyletId, out var entry))
        {
            return entry;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.Storylet}', EntryId='{storyletId}'.");
    }

    /// <summary>True when the pinned catalog contains the storylet (used to resolve the previous beat's tempo).</summary>
    public bool TryStorylet(string storyletId, out StoryletEntry entry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        foreach (var candidate in Storylets)
        {
            if (string.Equals(candidate.Id, storyletId, StringComparison.Ordinal))
            {
                entry = candidate;
                return true;
            }
        }

        entry = null!;
        return false;
    }

    /// <summary>The tempo bounds a storylet names, or a <c>DRAMA-CFG-001</c> diagnostic.</summary>
    public TempoBounds RequireTempo(string tempoId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tempoId);

        if (Tempos.TryGetValue(tempoId, out var tempo))
        {
            return tempo;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.TempoBounds}', EntryId='{tempoId}'.");
    }

    /// <summary>The authored voice of a rendering agent's <c>CharacterDefinition</c>.</summary>
    public string RequireVoice(string agentId, string? characterDefinitionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (characterDefinitionId is not null && Voices.TryGetValue(characterDefinitionId, out var voice))
        {
            return voice;
        }

        var definition = characterDefinitionId;
        if (definition is null)
        {
            definition = "<none>";
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Agent '{agentId}' renders, but its CharacterDefinition '{definition}' has no pinned voice; every rendering "
            + "agent needs a character definition.");
    }
}

/// <summary>
/// B-170 T-S2-39 / ARCHITECTURE-V2 section 7 stage 0: loads the session's pinned catalog with scope inheritance (A-20:
/// <c>Scenario:&lt;id&gt;</c> overrides <c>Global</c>) and verifies every entry the session pinned at genesis is still
/// the version that was pinned. A missing required entry is <c>DRAMA-CFG-001</c>; a version drift is also
/// <c>DRAMA-CFG-001</c> (the session's pinned catalog is authoritative; re-pinning is an explicit operator action).
/// </summary>
public sealed class DramaStepCatalogBuilder
{
    private const string GlobalScope = "Global";
    private const string EngineSettingsId = "engine";
    private const string VerifierPolicyId = "verifier.default";

    private readonly IDramaCatalogStore _store;

    public DramaStepCatalogBuilder(IDramaCatalogStore store)
    {
        _store = store;
    }

    public async Task<DramaStepCatalog> LoadAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(settings);

        var scenarioId = session.ScenarioId;
        var pinned = ParsePinned(session);

        var engineEntries = await LoadScopedAsync(CatalogKinds.EngineSettings, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.EngineSettings, engineEntries.Values);
        var engine = ParseRequired<EngineSettings>(CatalogKinds.EngineSettings, EngineSettingsId, engineEntries);

        var setup = await LoadScenarioSetupAsync(session, pinned, cancellationToken);

        var timeframeEntries = await LoadScopedAsync(CatalogKinds.TimeframeProfile, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TimeframeProfile, timeframeEntries.Values);
        var timeframe = ParseRequired<TimeframeProfile>(CatalogKinds.TimeframeProfile, setup.TimeframeId, timeframeEntries);

        var styleEntries = await LoadScopedAsync(CatalogKinds.WritingStyle, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.WritingStyle, styleEntries.Values);
        var style = ParseRequired<WritingStyle>(CatalogKinds.WritingStyle, setup.WritingStyleId, styleEntries);

        var policyEntries = await LoadScopedAsync(CatalogKinds.VerifierPolicy, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.VerifierPolicy, policyEntries.Values);
        var policy = ParseRequired<VerifierPolicy>(CatalogKinds.VerifierPolicy, VerifierPolicyId, policyEntries);

        var storyletEntries = await LoadScopedAsync(CatalogKinds.Storylet, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.Storylet, storyletEntries.Values);

        var recognizerEntries = await LoadScopedAsync(CatalogKinds.ArcRecognizer, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ArcRecognizer, recognizerEntries.Values);

        var factTypeEntries = await LoadScopedAsync(CatalogKinds.FactType, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.FactType, factTypeEntries.Values);
        var factTypes = ParseAll<FactType>(CatalogKinds.FactType, factTypeEntries);

        var driftEntries = await LoadScopedAsync(CatalogKinds.DriftRule, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.DriftRule, driftEntries.Values);

        var tendencyEntries = await LoadScopedAsync(CatalogKinds.TendencyBundle, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TendencyBundle, tendencyEntries.Values);

        var boundaryEntries = await LoadScopedAsync(CatalogKinds.BoundaryRule, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.BoundaryRule, boundaryEntries.Values);
        // The scenario declares which boundaries apply (ScenarioSetup.boundaryRuleIds) and that list is the set: a rule
        // sitting in the catalog is a library entry, not an automatic filter. It used to only VALIDATE the ids and then
        // apply every global rule, so boundary.no-same-sex - a legacy global default - blocked a scenario that had removed
        // it, on a beat whose pairing was a wife and an other man, because the verifier read an ambiguous scene as
        // same-sex. Boundaries are the operator's limits; a scenario that declares none has none.
        var boundaryRules = ParseAll<BoundaryRule>(CatalogKinds.BoundaryRule, boundaryEntries)
            .Where(pair => setup.BoundaryRuleIds.Contains(pair.Key, StringComparer.Ordinal))
            .Aggregate(
                new SortedDictionary<string, BoundaryRule>(StringComparer.Ordinal),
                (filtered, pair) =>
                {
                    filtered[pair.Key] = pair.Value;
                    return filtered;
                });

        var rungEntries = await LoadScopedAsync(CatalogKinds.IntensityRung, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.IntensityRung, rungEntries.Values);

        var tempoEntries = await LoadScopedAsync(CatalogKinds.TempoBounds, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TempoBounds, tempoEntries.Values);

        var characterEntries = await LoadScopedAsync(CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.CharacterDefinition, characterEntries.Values);

        // The prologue is DERIVED from the scenario's own setup and character definitions (ARCHITECTURE-V2 section 7):
        // it is scheduled as step 1, never drawn, so its beat is injected here instead of being hand-authored content.
        var characterDefinitions = ParseAll<CharacterDefinition>(CatalogKinds.CharacterDefinition, characterEntries);
        var prologue = PrologueBuilder.Build(setup, characterDefinitions);

        var storyletList = new List<StoryletEntry>(BuildStorylets(storyletEntries)) { prologue.Storylet };
        var rungList = BuildRungs(rungEntries);
        var tempoMap = new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal);
        foreach (var pair in BuildTempos(tempoEntries))
        {
            tempoMap[pair.Key] = pair.Value;
        }

        tempoMap[PrologueBuilder.TempoId] = PrologueBuilder.Tempo;
        var voices = BuildVoices(characterDefinitions);
        var privacy = BuildPrivacy(setup);

        foreach (var entry in storyletList)
        {
            if (!tempoMap.ContainsKey(entry.Payload.Tempo))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.Storylet}', EntryId='{entry.Id}' field 'tempo': no pinned "
                    + $"'{CatalogKinds.TempoBounds}' entry '{entry.Payload.Tempo}'.");
            }
        }

        foreach (var boundaryId in setup.BoundaryRuleIds)
        {
            if (!boundaryEntries.ContainsKey(boundaryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.ScenarioSetup}', EntryId='{scenarioId}' field 'boundaryRuleIds': no pinned "
                    + $"'{CatalogKinds.BoundaryRule}' entry '{boundaryId}'.");
            }
        }

        if (engine.SnapshotEveryK < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsId}' field 'snapshotEveryK': "
                + $"{engine.SnapshotEveryK} must be at least 1.");
        }

        return new DramaStepCatalog(
            engine,
            setup,
            timeframe,
            style,
            policy,
            storyletList,
            BuildRecognizers(recognizerEntries),
            BuildFactTypes(factTypes),
            LoadBearingFactTypes(factTypes),
            BuildDriftRules(driftEntries),
            BuildTendencies(tendencyEntries),
            BuildBoundaryRules(boundaryRules),
            rungList,
            tempoMap,
            voices,
            privacy,
            prologue,
            LocationMap.From(setup.Locations));
    }

    private async Task<ScenarioSetup> LoadScenarioSetupAsync(
        DramaSessionRecord session,
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        CancellationToken cancellationToken)
    {
        // A projected session carries the locations it started with. The catalogue setup remains pinned for everything
        // else, but its locations are not authoritative for this session.
        if (!string.IsNullOrWhiteSpace(session.ResolvedSetupJson))
        {
            var resolved = JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options);
            if (resolved is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has an unreadable projected ScenarioSetup snapshot.");
            }

            return resolved;
        }

        var scenarioId = session.ScenarioId;
        var scope = "Scenario:" + scenarioId;
        var entries = await _store.QueryAsync(CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ScenarioSetup, entries);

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
                    $"Scenario '{scenarioId}' has more than one active '{CatalogKinds.ScenarioSetup}' entry; exactly one is required.");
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

    private async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedAsync(
        string kind,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);

        var global = await _store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in global)
        {
            if (!result.ContainsKey(entry.EntryId))
            {
                result[entry.EntryId] = entry;
            }
        }

        var scenario = await _store.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in scenario)
        {
            result[entry.EntryId] = entry;
        }

        return result;
    }

    private static SortedDictionary<string, SortedDictionary<string, int>> ParsePinned(DramaSessionRecord session)
    {
        var pinned = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
            session.PinnedCatalogJson,
            DramaJson.Options);
        if (pinned is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no readable PinnedCatalogJson.");
        }

        return pinned;
    }

    private static void RequirePinned(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind,
        IEnumerable<DramaCatalogEntry> entries)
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
                    $"Session pins {kind}/{entry.EntryId} at version {version}, but the active entry is version "
                    + $"{entry.Version}; a pinned catalog version is authoritative (re-pin is an explicit operator action).");
            }
        }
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

    private static IReadOnlyList<StoryletEntry> BuildStorylets(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<StoryletEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new StoryletEntry(
                entry.EntryId,
                entry.Version,
                Parse<Storylet>(CatalogKinds.Storylet, entry)));
        }

        return result;
    }

    private static IReadOnlyList<ArcRecognizerEntry> BuildRecognizers(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<ArcRecognizerEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new ArcRecognizerEntry(
                entry.EntryId,
                entry.Version,
                Parse<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(CatalogKinds.ArcRecognizer, entry)));
        }

        return result;
    }

    private static IReadOnlyList<FactTypeEntry> BuildFactTypes(SortedDictionary<string, FactType> factTypes)
    {
        var result = new List<FactTypeEntry>(factTypes.Count);
        foreach (var pair in factTypes)
        {
            result.Add(new FactTypeEntry(pair.Key, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<FactTypeEntry> LoadBearingFactTypes(SortedDictionary<string, FactType> factTypes)
    {
        var result = new List<FactTypeEntry>();
        foreach (var pair in factTypes)
        {
            if (pair.Value.Category == FactCategory.LoadBearing)
            {
                result.Add(new FactTypeEntry(pair.Key, pair.Value));
            }
        }

        return result;
    }

    private static IReadOnlyList<DriftRuleEntry> BuildDriftRules(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<DriftRuleEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new DriftRuleEntry(entry.EntryId, Parse<DriftRule>(CatalogKinds.DriftRule, entry)));
        }

        return result;
    }

    private static IReadOnlyList<TendencyBundleEntry> BuildTendencies(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<TendencyBundleEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new TendencyBundleEntry(entry.EntryId, Parse<TendencyBundle>(CatalogKinds.TendencyBundle, entry)));
        }

        return result;
    }

    private static IReadOnlyList<BoundaryRuleEntry> BuildBoundaryRules(SortedDictionary<string, BoundaryRule> rules)
    {
        var result = new List<BoundaryRuleEntry>(rules.Count);
        foreach (var pair in rules)
        {
            result.Add(new BoundaryRuleEntry(pair.Key, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<IntensityRungEntry> BuildRungs(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<IntensityRungEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            var rung = Parse<IntensityRung>(CatalogKinds.IntensityRung, entry);
            result.Add(new IntensityRungEntry(rung.Rung, rung));
        }

        result.Sort((left, right) => left.Rung.CompareTo(right.Rung));
        return result;
    }

    private static IReadOnlyDictionary<string, TempoBounds> BuildTempos(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<TempoBounds>(CatalogKinds.TempoBounds, entry);
        }

        return result;
    }

    private static IReadOnlyDictionary<string, string> BuildVoices(SortedDictionary<string, CharacterDefinition> definitions)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in definitions)
        {
            result[pair.Key] = pair.Value.Voice;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, decimal> BuildPrivacy(ScenarioSetup setup)
    {
        var result = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var location in setup.Locations)
        {
            result[location.Id] = location.Privacy;
        }

        return result;
    }
}
