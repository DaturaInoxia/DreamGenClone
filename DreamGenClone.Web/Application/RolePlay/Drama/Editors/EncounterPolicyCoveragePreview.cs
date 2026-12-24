using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>One V-015 cell failure: either an uncovered cell (<c>DRAMA-CFG-002</c>) or a priority tie (<c>DRAMA-CFG-003</c>).</summary>
public sealed record EncounterPolicyCoverageIssue(string Axes, string Code, string Detail);

/// <summary>
/// Live V-015 coverage projection over the 132 reachable <see cref="EncounterAxes"/> cells, evaluated against the
/// active catalog entries plus the operator's current unsaved <see cref="DramaEditorModel"/> draft.
/// </summary>
public sealed record EncounterPolicyCoverageReport(
    int TotalReachableCells,
    int CoveredCells,
    int GapCount,
    int AmbiguousCount,
    int ActivePolicyCount,
    int MaxActBudget,
    string? ValidationErrorCode,
    string? ValidationErrorMessage,
    IReadOnlyList<EncounterPolicyCoverageIssue> Issues)
{
    public bool IsComplete => ValidationErrorCode is null
        && CoveredCells == TotalReachableCells
        && GapCount == 0
        && AmbiguousCount == 0;
}

/// <summary>
/// Pure V-015 coverage preview for the <c>EncounterPolicy</c> guided editor. Uses the real
/// <see cref="EncounterPolicyResolver"/> and <see cref="EncounterPolicyResolver.ValidateCoverage"/> with zero
/// fallbacks or default budgets: missing or invalid configuration throws <see cref="DramaConfigurationException"/>.
/// </summary>
public static class EncounterPolicyCoveragePreview
{
    /// <summary>
    /// Loads the active <c>EncounterPolicy</c> and <c>EngineSettings</c> rows visible in <paramref name="scope"/> and
    /// evaluates V-015 coverage with <paramref name="editedModel"/> overlaid in place of its stored entry.
    /// </summary>
    public static async Task<EncounterPolicyCoverageReport> EvaluateFromStoreAsync(
        IDramaCatalogStore store,
        string scope,
        DramaEditorModel? editedModel = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var policies = await QueryVisibleActiveAsync(store, CatalogKinds.EncounterPolicy, scope, cancellationToken);
        var engines = await QueryVisibleActiveAsync(store, CatalogKinds.EngineSettings, scope, cancellationToken);
        return Evaluate(policies, engines, editedModel);
    }

    /// <summary>
    /// Evaluates all reachable <see cref="EncounterAxes"/> cells against <paramref name="activePolicyEntries"/>,
    /// <paramref name="activeEngineEntries"/>, and the optional live <paramref name="editedModel"/> draft.
    /// </summary>
    public static EncounterPolicyCoverageReport Evaluate(
        IReadOnlyList<DramaCatalogEntry> activePolicyEntries,
        IReadOnlyList<DramaCatalogEntry> activeEngineEntries,
        DramaEditorModel? editedModel = null)
    {
        ArgumentNullException.ThrowIfNull(activePolicyEntries);
        ArgumentNullException.ThrowIfNull(activeEngineEntries);

        var engine = ResolveEngineSettings(activeEngineEntries);
        var policies = BuildEffectivePolicies(activePolicyEntries, editedModel);
        var resolver = new EncounterPolicyResolver(policies, engine.Encounter);

        var activePolicies = policies.Where(row => row.Active).ToList();
        var issues = new List<EncounterPolicyCoverageIssue>();
        var total = 0;
        var covered = 0;
        var gaps = 0;
        var ambiguous = 0;

        foreach (var axes in EncounterAxes.Reachable())
        {
            total++;
            var matches = activePolicies.Where(row => row.Match.Matches(axes)).ToList();
            if (matches.Count == 0)
            {
                gaps++;
                issues.Add(new EncounterPolicyCoverageIssue(
                    axes.ToString(),
                    "DRAMA-CFG-002",
                    $"V-015: EncounterPolicy missing for '{axes}'; matched policy ids: []."));
                continue;
            }

            var priority = matches.Max(row => row.Priority);
            var highest = matches.Where(row => row.Priority == priority).ToList();
            if (highest.Count != 1)
            {
                ambiguous++;
                var ids = string.Join(", ", highest.Select(row => row.Id));
                issues.Add(new EncounterPolicyCoverageIssue(
                    axes.ToString(),
                    "DRAMA-CFG-003",
                    $"V-015: EncounterPolicy ambiguous for '{axes}' at priority {priority}; matched policy ids: [{ids}]."));
                continue;
            }

            covered++;
        }

        if (issues.Count == 0)
        {
            var verified = resolver.ValidateCoverage();
            return new EncounterPolicyCoverageReport(
                TotalReachableCells: verified,
                CoveredCells: verified,
                GapCount: 0,
                AmbiguousCount: 0,
                ActivePolicyCount: activePolicies.Count,
                MaxActBudget: engine.Encounter.MaxActBudget,
                ValidationErrorCode: null,
                ValidationErrorMessage: null,
                Issues: []);
        }

        var first = issues[0];
        return new EncounterPolicyCoverageReport(
            TotalReachableCells: total,
            CoveredCells: covered,
            GapCount: gaps,
            AmbiguousCount: ambiguous,
            ActivePolicyCount: activePolicies.Count,
            MaxActBudget: engine.Encounter.MaxActBudget,
            ValidationErrorCode: first.Code,
            ValidationErrorMessage: first.Detail,
            Issues: issues);
    }

    /// <summary>
    /// Runs <see cref="EncounterPolicyResolver.ValidateCoverage"/> directly against the effective policy set, throwing
    /// <c>DRAMA-CFG-002</c> on gaps/invalid rows or <c>DRAMA-CFG-003</c> on priority ties.
    /// </summary>
    public static int ValidateCoverageOrThrow(
        IReadOnlyList<DramaCatalogEntry> activePolicyEntries,
        IReadOnlyList<DramaCatalogEntry> activeEngineEntries,
        DramaEditorModel? editedModel = null)
    {
        ArgumentNullException.ThrowIfNull(activePolicyEntries);
        ArgumentNullException.ThrowIfNull(activeEngineEntries);

        var engine = ResolveEngineSettings(activeEngineEntries);
        var policies = BuildEffectivePolicies(activePolicyEntries, editedModel);
        var resolver = new EncounterPolicyResolver(policies, engine.Encounter);
        return resolver.ValidateCoverage();
    }

    private static async Task<IReadOnlyList<DramaCatalogEntry>> QueryVisibleActiveAsync(
        IDramaCatalogStore store,
        string kind,
        string scope,
        CancellationToken cancellationToken)
    {
        var merged = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(kind, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            merged[entry.EntryId] = entry;
        }

        if (!string.IsNullOrWhiteSpace(scope) && !string.Equals(scope, "Global", StringComparison.Ordinal))
        {
            foreach (var entry in await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
            {
                merged[entry.EntryId] = entry;
            }
        }

        return merged.Values.ToList();
    }

    private static EngineSettings ResolveEngineSettings(IReadOnlyList<DramaCatalogEntry> activeEngineEntries)
    {
        DramaCatalogEntry? engineEntry = null;
        foreach (var candidate in activeEngineEntries)
        {
            if (string.Equals(candidate.EntryId, "engine", StringComparison.Ordinal))
            {
                if (engineEntry is not null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "Kind='EngineSettings', EntryId='engine': more than one active EngineSettings entry exists.");
                }

                engineEntry = candidate;
            }
        }

        if (engineEntry is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                "Kind='EngineSettings', EntryId='engine': active EngineSettings entry is required for V-015 EncounterPolicy coverage.");
        }

        var validated = PayloadSchemaValidator.Validate(CatalogKinds.EngineSettings, engineEntry.EntryId, engineEntry.PayloadJson);
        if (validated is not EngineSettings engine)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='EngineSettings', EntryId='{engineEntry.EntryId}': payload is not EngineSettings.");
        }

        if (engine.Encounter is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='EngineSettings', EntryId='engine', Field='encounter': is required for V-015 EncounterPolicy coverage.");
        }

        return engine;
    }

    private static IReadOnlyList<EncounterPolicy> BuildEffectivePolicies(
        IReadOnlyList<DramaCatalogEntry> activePolicyEntries,
        DramaEditorModel? editedModel)
    {
        string? replacedEntryId = null;
        EncounterPolicy? editedPolicy = null;
        if (editedModel is not null)
        {
            if (!string.Equals(editedModel.Kind, CatalogKinds.EncounterPolicy, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{editedModel.Kind}': V-015 EncounterPolicy coverage preview requires an EncounterPolicy editor model.");
            }

            var validatedEdited = editedModel.Validate();
            if (validatedEdited is not EncounterPolicy parsed)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.EncounterPolicy}', EntryId='{editedModel.EntryId}': payload is not an EncounterPolicy.");
            }

            editedPolicy = parsed;
            if (!editedModel.IsNew)
            {
                replacedEntryId = editedModel.OriginalEntry.EntryId;
            }
            else if (!string.IsNullOrWhiteSpace(editedModel.EntryId))
            {
                replacedEntryId = editedModel.EntryId;
            }
        }

        var list = new List<EncounterPolicy>(activePolicyEntries.Count + 1);
        foreach (var entry in activePolicyEntries)
        {
            if (replacedEntryId is not null
                && string.Equals(entry.EntryId, replacedEntryId, StringComparison.Ordinal))
            {
                continue;
            }

            var validated = PayloadSchemaValidator.Validate(CatalogKinds.EncounterPolicy, entry.EntryId, entry.PayloadJson);
            if (validated is not EncounterPolicy policy)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.EncounterPolicy}', EntryId='{entry.EntryId}': payload is not an EncounterPolicy.");
            }

            list.Add(policy);
        }

        if (editedPolicy is not null)
        {
            list.Add(editedPolicy);
        }

        return list;
    }
}
