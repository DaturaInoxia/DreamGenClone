using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// One catalog entry the previews can label, resolve, and scan (T-S2-48). <see cref="PayloadJson"/> is the entry's
/// stored payload, which is what the used-by preview reads; <see cref="Title"/> is what every preview shows instead of
/// the raw id (EDITORS-S2 section 1: no raw ids in components).
/// </summary>
public sealed record DramaPreviewEntry(
    string Kind,
    string EntryId,
    string Scope,
    int Version,
    string Title,
    string PayloadJson);

/// <summary>
/// The frozen input of every preview (T-S2-48, EDITORS-S2 section 3): the pinned catalog slice and one committed
/// session state. A preview never reads the clock, the database, or the live catalog — it runs against this snapshot, so
/// the same snapshot always yields the same report.
/// <para>
/// Every lookup is fail-fast: an entry the snapshot does not hold throws <see cref="DramaConfigurationException"/> with
/// <c>DRAMA-CFG-001</c> naming the kind and id, never a default label or a substituted entry.
/// </para>
/// </summary>
public sealed record DramaPreviewSnapshot(
    string ScenarioId,
    ulong SessionSeed,
    DramaState State,
    SessionSettings Settings,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    IReadOnlyList<LocationDefinition> Locations,
    ScenarioSetup Setup,
    RecentBeatWindow Recent,
    TimeframeProfile Timeframe,
    IReadOnlyList<DramaPreviewEntry> Entries,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    IReadOnlyList<IntensityRungEntry> Rungs,
    IReadOnlyDictionary<string, TempoBounds> Tempos,
    IReadOnlyList<DriftRuleEntry> DriftRules,
    string OpeningTempoId,
    decimal TendencyInfluenceCap,
    /// <summary>
    /// D-513: the pinned EngineSettings advance-response table used by eligibility previews. A preview missing it
    /// fails <c>DRAMA-CFG-002</c> when a response is evaluated; it never guesses a threshold.
    /// </summary>
    AdvanceResponseSettings AdvanceResponsePolicy,
    EncounterPolicyResolver EncounterPolicies,
    DirectorPolicySettings DirectorPolicy,
    PlacementSettings PlacementPolicy,
    FinishSettings FinishPolicy,
    PostEncounterSettings PostEncounterPolicy,
    PrivateTargetSettings PrivateTarget,
    ActSituationTable? ActSituations = null,
    ActBudgetPolicyTable? ActBudgetPolicies = null,
    AwarenessSettings? AwarenessPolicy = null)
{
    /// <summary>The read adapter the selector, the checks, and the evaluator run against.</summary>
    public StateCelView View() => new(State, Settings, LocationPrivacy, Recent);

    /// <summary>The storylets ordinary selection may consider: closings are scheduled by completion, never drawn (A-42).</summary>
    public IReadOnlyList<StoryletEntry> SelectableStorylets()
    {
        var candidates = new List<StoryletEntry>(Storylets.Count);
        foreach (var storylet in Storylets)
        {
            if (storylet.Payload.ClosesBasins is null || storylet.Payload.ClosesBasins.Count == 0)
            {
                candidates.Add(storylet);
            }
        }

        return candidates;
    }

    /// <summary>The storylet with <paramref name="storyletId"/>, or a <c>DRAMA-CFG-001</c> diagnostic.</summary>
    public StoryletEntry RequireStorylet(string storyletId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        foreach (var storylet in Storylets)
        {
            if (string.Equals(storylet.Id, storyletId, StringComparison.Ordinal))
            {
                return storylet;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.Storylet}', EntryId='{storyletId}'.");
    }

    /// <summary>The entry's display title, or a <c>DRAMA-CFG-001</c> diagnostic — a preview never shows an id.</summary>
    public string Title(string entryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);

        foreach (var entry in Entries)
        {
            if (string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                return entry.Title;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: EntryId='{entryId}' (the preview snapshot has no title for it).");
    }

    /// <summary>
    /// The label of one basin key (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>, or <c>&lt;recognizerId&gt;:unnamed</c>):
    /// the recognizer's title plus the basin's own label, never the key itself.
    /// </summary>
    public string BasinLabel(string basinKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(basinKey);

        var separator = basinKey.IndexOf(':');
        if (separator <= 0 || separator == basinKey.Length - 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Basin key '{basinKey}' is not '<recognizerId>:<basinId>'.");
        }

        var recognizerId = basinKey[..separator];
        var basinId = basinKey[(separator + 1)..];

        foreach (var recognizer in Recognizers)
        {
            if (!string.Equals(recognizer.Id, recognizerId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(basinId, "unnamed", StringComparison.Ordinal))
            {
                return $"{Title(recognizerId)} — {recognizer.Payload.UnnamedBasin.Label}";
            }

            foreach (var basin in recognizer.Payload.Basins)
            {
                if (string.Equals(basin.Id, basinId, StringComparison.Ordinal))
                {
                    return $"{Title(recognizerId)} — {basin.Label}";
                }
            }

            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.ArcRecognizer}', EntryId='{recognizerId}' has no basin '{basinId}'.");
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.ArcRecognizer}', EntryId='{recognizerId}'.");
    }

    /// <summary>
    /// The draw index of a named stream: the state's own counter, or the first draw when the stream has not drawn yet
    /// (the same rule <c>HeadlessSimulator</c> and the selector use). Never a value drawn from another stream.
    /// </summary>
    public long DrawIndex(string stream)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stream);

        if (State.Rng.TryGetValue(stream, out var index))
        {
            return index;
        }

        return 0L;
    }

    /// <summary>
    /// The display label of one cast member. Agent ids are the session's own handles, not catalog ids, so the previews
    /// show them humanised ("becky" -&gt; "Becky", "other-man" -&gt; "Other Man").
    /// </summary>
    public static string PersonLabel(string agentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        var builder = new System.Text.StringBuilder(agentId.Length + 4);
        foreach (var raw in agentId.Split('-', '_'))
        {
            if (raw.Length == 0)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(char.ToUpperInvariant(raw[0])).Append(raw[1..]);
        }

        return builder.ToString();
    }

    /// <summary>The label of a check failure term from the eligibility report, in plain words.</summary>
    public static string FailureLabel(string failed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failed);

        if (string.Equals(failed, "intention", StringComparison.Ordinal))
        {
            return "no live intention";
        }

        if (string.Equals(failed, "binding", StringComparison.Ordinal))
        {
            return "no cast member fits the roles";
        }

        if (string.Equals(failed, "preconditions", StringComparison.Ordinal))
        {
            return "preconditions do not hold";
        }

        if (failed.StartsWith("role:", StringComparison.Ordinal))
        {
            return $"nobody can take the {After(failed, "role:")} role";
        }

        if (failed.StartsWith("boundary:", StringComparison.Ordinal))
        {
            return $"blocked by the {After(failed, "boundary:")} boundary";
        }

        if (failed.StartsWith("hard-limit:", StringComparison.Ordinal))
        {
            return $"blocked by the {After(failed, "hard-limit:")} hard limit";
        }

        if (failed.StartsWith("cooldown:", StringComparison.Ordinal))
        {
            return $"cooling down ({After(failed, "cooldown:")})";
        }

        return failed;
    }

    private static string After(string value, string prefix) => value[prefix.Length..];
}
