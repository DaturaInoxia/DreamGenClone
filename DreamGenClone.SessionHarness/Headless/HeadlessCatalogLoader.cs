using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using EncounterPolicyResolver = DreamGenClone.Domain.RolePlay.Drama.Director.EncounterPolicyResolver;
using ActBudgetPolicyTable = DreamGenClone.Domain.RolePlay.Drama.Director.ActBudgetPolicyTable;
using ActSituationTable = DreamGenClone.Domain.RolePlay.Drama.Director.ActSituationTable;

namespace DreamGenClone.SessionHarness.Headless;

/// <summary>The pinned catalog a headless run needs, resolved with scope inheritance (A-20).</summary>
internal sealed record HeadlessCatalog(
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    IReadOnlyList<IntensityRungEntry> Rungs,
    IReadOnlyList<DriftRuleEntry> DriftRules,
    ScenarioSetup Setup,
    ActSituationTable ActSituations,
    ActBudgetPolicyTable ActBudgetPolicies,
    TimeframeProfile Timeframe,
    IReadOnlyDictionary<string, TempoBounds> Tempos,
    EngineSettings Engine,
    EncounterPolicyResolver EncounterPolicies,
    IReadOnlyList<ReasonDefinitionEntry> Reasons);

/// <summary>
/// B-170 T-S2-44: loads the headless catalog from the working database copy. A <c>Scenario:&lt;id&gt;</c> entry wins
/// over the same <c>(kind, entryId)</c> in <c>Global</c>; every missing recipe-selected entry is <c>DRAMA-CFG-001</c>.
/// It only reads the store, so a headless run never writes the database.
/// </summary>
internal static class HeadlessCatalogLoader
{
    private const string GlobalScope = "Global";

    internal static async Task<HeadlessCatalog> LoadAsync(
        IDramaCatalogStore store,
        HeadlessRecipe recipe,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(recipe);

        var storylets = await LoadAsync<Storylet>(store, CatalogKinds.Storylet, recipe.ScenarioId, ct).ConfigureAwait(false);
        var recognizers = await LoadAsync<ArcRecognizer>(store, CatalogKinds.ArcRecognizer, recipe.ScenarioId, ct).ConfigureAwait(false);
        var factTypes = await LoadAsync<FactType>(store, CatalogKinds.FactType, recipe.ScenarioId, ct).ConfigureAwait(false);
        var boundaries = await LoadAsync<BoundaryRule>(store, CatalogKinds.BoundaryRule, recipe.ScenarioId, ct).ConfigureAwait(false);
        var tendencies = await LoadAsync<TendencyBundle>(store, CatalogKinds.TendencyBundle, recipe.ScenarioId, ct).ConfigureAwait(false);
        var rungs = await LoadAsync<IntensityRung>(store, CatalogKinds.IntensityRung, recipe.ScenarioId, ct).ConfigureAwait(false);
        var driftRules = await LoadAsync<DriftRule>(store, CatalogKinds.DriftRule, recipe.ScenarioId, ct).ConfigureAwait(false);
        var timeframes = await LoadAsync<TimeframeProfile>(store, CatalogKinds.TimeframeProfile, recipe.ScenarioId, ct).ConfigureAwait(false);
        var tempos = await LoadAsync<TempoBounds>(store, CatalogKinds.TempoBounds, recipe.ScenarioId, ct).ConfigureAwait(false);
        var engineSettings = await LoadAsync<EngineSettings>(store, CatalogKinds.EngineSettings, recipe.ScenarioId, ct).ConfigureAwait(false);
        var setups = await LoadAsync<ScenarioSetup>(store, CatalogKinds.ScenarioSetup, recipe.ScenarioId, ct).ConfigureAwait(false);
        var actSituations = await LoadAsync<ActSituation>(store, CatalogKinds.ActSituation, recipe.ScenarioId, ct).ConfigureAwait(false);
        var budgetPolicies = await LoadAsync<ActBudgetPolicy>(store, CatalogKinds.ActBudgetPolicy, recipe.ScenarioId, ct).ConfigureAwait(false);
        var budgetPackets = await LoadAsync<ActBudgetPolicyPacket>(store, CatalogKinds.ActBudgetPolicyPacket, recipe.ScenarioId, ct).ConfigureAwait(false);
        var encounterPolicies = await LoadAsync<EncounterPolicy>(store, CatalogKinds.EncounterPolicy, recipe.ScenarioId, ct).ConfigureAwait(false);
        var reasons = await LoadAsync<ReasonDefinition>(store, CatalogKinds.ReasonDefinition, recipe.ScenarioId, ct).ConfigureAwait(false);

        if (!timeframes.TryGetValue(recipe.TimeframeId, out var timeframe))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.TimeframeProfile}', EntryId='{recipe.TimeframeId}'.");
        }

        if (!tempos.ContainsKey(recipe.TempoId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.TempoBounds}', EntryId='{recipe.TempoId}'.");
        }

        if (!engineSettings.TryGetValue("engine", out var engine))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.EngineSettings}', EntryId='engine'.");
        }

        if (!setups.TryGetValue(recipe.ScenarioId, out var setup))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.ScenarioSetup}', EntryId='{recipe.ScenarioId}'.");
        }

        var situationTable = ActSituationTable.From(PayloadMap(actSituations));
        var budgetPolicyTable = ActBudgetPolicyTable.From(PayloadMap(budgetPolicies), PayloadMap(budgetPackets));

        var tempoMap = new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal);
        foreach (var pair in tempos)
        {
            tempoMap[pair.Key] = pair.Value.Payload;
        }

        return new HeadlessCatalog(
            Build(storylets, payload => new StoryletEntry(payload.EntryId, payload.Version, payload.Payload)),
            Build(recognizers, payload => new ArcRecognizerEntry(payload.EntryId, payload.Version, payload.Payload)),
            Build(factTypes, payload => new FactTypeEntry(payload.EntryId, payload.Payload)),
            Build(boundaries, payload => new BoundaryRuleEntry(payload.EntryId, payload.Payload)),
            Build(tendencies, payload => new TendencyBundleEntry(payload.EntryId, payload.Payload)),
            Build(rungs, payload => new IntensityRungEntry(payload.Payload.Rung, payload.Payload)),
            Build(driftRules, payload => new DriftRuleEntry(payload.EntryId, payload.Payload)),
            setup.Payload,
            situationTable,
            budgetPolicyTable,
            timeframe.Payload,
            tempoMap,
            engine.Payload,
            new EncounterPolicyResolver(encounterPolicies.Values.Select(row => row.Payload).ToList(),
                engine.Payload.Encounter ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002", "EngineSettings.encounter is required for a v2 headless run.")),
            Build(reasons, payload => new ReasonDefinitionEntry(payload.EntryId, payload.Payload)));
    }

    private static IReadOnlyList<TEntry> Build<T, TEntry>(
        SortedDictionary<string, Resolved<T>> source,
        Func<Resolved<T>, TEntry> factory)
        where T : class
    {
        var result = new List<TEntry>(source.Count);
        foreach (var payload in source.Values)
        {
            result.Add(factory(payload));
        }

        return result;
    }

    private static IReadOnlyDictionary<string, T> PayloadMap<T>(SortedDictionary<string, Resolved<T>> source)
        where T : class
    {
        var result = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var pair in source)
        {
            result.Add(pair.Key, pair.Value.Payload);
        }

        return result;
    }

    private static async Task<SortedDictionary<string, Resolved<T>>> LoadAsync<T>(
        IDramaCatalogStore store,
        string kind,
        string scenarioId,
        CancellationToken ct)
        where T : class
    {
        var merged = new SortedDictionary<string, Resolved<T>>(StringComparer.Ordinal);

        var global = await store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, ct).ConfigureAwait(false);
        foreach (var entry in global)
        {
            merged[entry.EntryId] = new Resolved<T>(entry.EntryId, entry.Version, Parse<T>(kind, entry));
        }

        var scenario = await store.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, ct).ConfigureAwait(false);
        foreach (var entry in scenario)
        {
            merged[entry.EntryId] = new Resolved<T>(entry.EntryId, entry.Version, Parse<T>(kind, entry));
        }

        return merged;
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

    private sealed record Resolved<T>(string EntryId, int Version, T Payload)
        where T : class;
}
