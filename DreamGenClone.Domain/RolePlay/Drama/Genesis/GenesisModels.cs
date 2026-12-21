using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 DESIGN-SPEC 8.4 / 8.2: the provenance badge of one seeded value
/// (<c>Scenario | Preset | Rule | Genesis | Operator</c>).
/// </summary>
public enum GenesisSource
{
    Scenario,
    Preset,
    Rule,
    Genesis,
    Operator,
}

/// <summary>B-193 8.4 <c>Mode</c> (Review | AutoAccept | Interview).</summary>
public enum GenesisSeedMode
{
    Review,
    AutoAccept,
    Interview,
}

/// <summary>
/// B-193 8.4 <c>Provenance { path -&gt; {Source, Ref, StreamDraw?, LlmCallId?} }</c>. <c>StreamDraw</c> is the
/// index of the draw on its named stream; the value is recomputed from the session seed and the index.
/// </summary>
public sealed record GenesisProvenance(
    GenesisSource Source,
    string Ref,
    long? StreamDraw,
    string? LlmCallId);

/// <summary>
/// B-193 8.3: one genesis diagnostic. <see cref="BlocksStart"/> is true for GEN-001..GEN-011 and false for the
/// GEN-W01 / GEN-W02 warnings.
/// </summary>
public sealed record GenesisDiagnostic(
    string Code,
    string Severity,
    string Message,
    string? Field,
    bool BlocksStart);

/// <summary>B-193 8.4 <c>AgentSeed.PresetRefs</c>.</summary>
public sealed record GenesisPresetRefs(
    string Personality,
    string SexualSelf,
    string? Circumstance);

/// <summary>
/// B-193 8.4 <c>AgentSeed</c> plus the identity fields <see cref="DramaState"/> needs
/// (<see cref="Principal"/>, <see cref="DisplayName"/>, <see cref="CharacterDefinitionId"/>). The 8.4 shape omits
/// those but <c>AgentRuntime</c> (DATA-MODEL 4.1) requires them, so genesis carries them over from the cast.
/// <see cref="Limits"/> is the ordered hard-then-soft limit list; hard limits are copied unchanged (O-16).
/// </summary>
public sealed record AgentSeed(
    string AgentId,
    string Role,
    AgentControl Control,
    bool Principal,
    string DisplayName,
    string CharacterDefinitionId,
    GenesisPresetRefs PresetRefs,
    SortedDictionary<string, decimal> Dimensions,
    IReadOnlyList<string> Desires,
    IReadOnlyList<string> Fantasies,
    IReadOnlyList<Limit> Limits,
    IReadOnlyList<string> Attractions,
    IReadOnlyList<string> TraitTags,
    string Voice,
    /// <summary>
    /// D-437 (§0 ruling 11): the speech profile genesis drew for this session, present only when the character's
    /// definition authors weighted <c>speechOptions</c>. The review shows it, the accepted seed pins it, and the step
    /// path's speech resolution requires it for such characters; a character with no options carries null and the
    /// definition's standing profile governs.
    /// </summary>
    SpeechProfile? SpeechProfile = null,
    /// <summary>
    /// D-437 (§0 ruling 11, amended 2026-12-18) / D-512 (2026-12-20) / D-525 (2026-12-21): the operator's per-axis
    /// session pins from the creation step — the pinned vocal/explicit values are the session's starting baselines (the
    /// engine's progression still climbs inside the profile's range), the pinned adoration allowance is the session's
    /// adoration allowance, and the pinned husband reference is the other man's husband-reference allowance. Null leaves
    /// the axis to the draw and the profile. When any pin is present the seed's <see cref="SpeechProfile"/> is the
    /// character's STANDING profile (the operator's direct choice supersedes the option draw for that session).
    /// </summary>
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null);

/// <summary>
/// B-193 8.4 <c>DyadSeed</c>: one ordered pair and its complete dyad vector. <see cref="OriginTypeId"/> is null for a
/// dyad that is not an origin pair (spouses, and the husband-side relationship implied by an origin).
/// </summary>
public sealed record DyadSeed(
    string A,
    string B,
    string? OriginTypeId,
    SortedDictionary<string, decimal> Vector,
    IReadOnlyList<string> HistoryPropositionIds);

/// <summary>B-193 8.4 <c>CoupleSeed</c>.</summary>
public sealed record CoupleSeed(
    string A,
    string B,
    string Type,
    decimal Frequency,
    decimal Variety,
    decimal InitiativeBalance,
    SortedDictionary<string, decimal> Satisfaction,
    string MarriagePresetRef);

/// <summary>B-193 8.4 / 4.7: the starting arrangement and the source that set it.</summary>
public sealed record ArrangementSeed(string Id, GenesisSource Source);

/// <summary>B-193 8.4 <c>ReasonSeed</c> (the start value of one reason track).</summary>
public sealed record ReasonSeed(string AgentId, string ReasonId, decimal Progress, bool Active);

/// <summary>
/// B-193 DESIGN-SPEC 8.4 <c>GenesisSeed</c>. The <see cref="Draws"/> list is carried on the seed because
/// <c>DramaGenesisSeeds</c> (DATA-MODEL 2.4) has no draw column and step 0's <c>DrawsJson</c> (DATA-MODEL 7) must be
/// written when the seed is accepted, not when it is drafted. <see cref="Climate"/> carries the review screen's
/// one-paragraph climate summary from the genesis proposal (DATA-MODEL 7); 8.4 omits it from the seed shape.
/// </summary>
public sealed record GenesisSeed(
    string SessionId,
    string ScenarioId,
    int SetupVersion,
    SortedDictionary<string, SortedDictionary<string, int>> PinnedCatalog,
    long SeedValue,
    GenesisSeedMode Mode,
    string? AcceptedBy,
    DateTime? AcceptedUtc,
    IReadOnlyList<AgentSeed> Agents,
    IReadOnlyList<DyadSeed> Dyads,
    IReadOnlyList<CoupleSeed> Couples,
    ArrangementSeed Arrangement,
    IReadOnlyList<PropositionSeed> Backstory,
    IReadOnlyList<ReasonSeed> Reasons,
    IReadOnlyList<GenesisDiagnostic> Diagnostics,
    SortedDictionary<string, GenesisProvenance> Provenance,
    IReadOnlyList<string> GenesisLlmCallIds,
    string? DerivedFromSessionId,
    IReadOnlyList<RngDraw> Draws,
    string? Climate);

/// <summary>
/// B-193 8.1 step 3/6: a required value no source declares yet. Only origins the scenario leaves open are filled by
/// the genesis proposal; every other gap is a blocking diagnostic in <see cref="GenesisSeed.Diagnostics"/>.
/// </summary>
public sealed record GenesisGap(string Code, string Field, string Message);

/// <summary>The pure result of B-193 8.1 steps 1-5: a draft seed, its recorded draws, and the gaps proposals must fill.</summary>
public sealed record GenesisDraft(
    GenesisSeed Seed,
    IReadOnlyList<GenesisGap> Gaps);

/// <summary>
/// B-193 8.4 <c>DyadSeed.HistoryPropositionIds</c>: the backstory facts that belong to a pair. The link is recorded in
/// the seed's provenance (<c>backstory.NNNN</c> -&gt; <c>Ref</c> = <c>pair:&lt;orderedKey&gt;:...</c>), so the same
/// deterministic fact ids are recomputed after the proposal appends its narrative facts.
/// </summary>
public static class GenesisHistory
{
    public const string Prefix = "pair:";

    public static string PairRef(string a, string b, string detail)
        => Prefix + GenesisCollections.OrderedKey(a, b) + ":" + detail;

    public static IReadOnlyList<string> ForPair(GenesisSeed seed, string a, string b)
        => ForPair(seed.Backstory, seed.Provenance, a, b);

    public static IReadOnlyList<string> ForPair(
        IReadOnlyList<PropositionSeed> backstory,
        SortedDictionary<string, GenesisProvenance> provenance,
        string a,
        string b)
    {
        var key = Prefix + GenesisCollections.OrderedKey(a, b) + ":";
        var ids = new List<string>();
        foreach (var pair in provenance)
        {
            if (!pair.Key.StartsWith("backstory.", StringComparison.Ordinal))
            {
                continue;
            }

            if (!pair.Value.Ref.StartsWith(key, StringComparison.Ordinal))
            {
                continue;
            }

            var index = ParseBackstoryIndex(pair.Key);
            if (index < 0 || index >= backstory.Count)
            {
                throw new DramaConfigurationException("GEN-007", $"Seed provenance '{pair.Key}' does not name a backstory fact.");
            }

            var fact = backstory[index];
            var normalized = new PropositionSeed(
                fact.FactTypeId,
                GenesisValues.NormalizeArgs(fact.Args, $"Backstory fact {index} of type '{fact.FactTypeId}'"),
                fact.Truth,
                fact.Channel);
            ids.Add(GenesisProposition.FactId(index, normalized));
        }

        return ids;
    }

    private static int ParseBackstoryIndex(string key)
    {
        var suffix = key["backstory.".Length..];
        if (int.TryParse(suffix, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var index))
        {
            return index;
        }

        throw new DramaConfigurationException("GEN-007", $"Seed provenance key '{key}' is not a backstory index.");
    }
}

/// <summary>
/// Fact arguments arrive as <see cref="System.Text.Json.JsonElement"/> from catalog payloads and from the genesis
/// proposal. The canonical form is <see cref="string"/> / <see cref="decimal"/> (DATA-MODEL 6.3), so every genesis path
/// normalises once instead of comparing boxes. A boolean, null, array, or object is rejected here - at the genesis
/// boundary that accepts the model's backstory facts - naming the fact type, the argument, and the source.
/// </summary>
public static class GenesisValues
{
    public static SortedDictionary<string, object> NormalizeArgs(IReadOnlyDictionary<string, object>? args, string owner)
    {
        if (args is null)
        {
            throw new DramaConfigurationException("GEN-007", $"{owner} has no fact arguments.");
        }

        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            result[pair.Key] = Normalize(pair.Value, owner, pair.Key);
        }

        return result;
    }

    /// <summary>
    /// The tolerant twin of <see cref="NormalizeArgs"/>, for the OPTIONAL proposed-backstory path (GENESIS-TOLERANT,
    /// 2026-11-22): a proposed fact that fails the per-argument data-model check is reported as a reason instead of
    /// throwing the whole genesis away. Returns false with a reason that names the fact type and the offending argument;
    /// the caller drops the fact and records a warning. A <c>null</c> argument map is also a failed fact here, because a
    /// proposal item with no args object is malformed rather than optional.
    /// </summary>
    public static bool TryNormalizeArgs(
        IReadOnlyDictionary<string, object>? args,
        string owner,
        out SortedDictionary<string, object> normalized,
        out string reason)
    {
        normalized = new SortedDictionary<string, object>(StringComparer.Ordinal);
        if (args is null)
        {
            reason = $"{owner} has no fact arguments.";
            return false;
        }

        foreach (var pair in args)
        {
            if (FactArgs.TryNormalise(pair.Value, out var value, out var observed))
            {
                normalized[pair.Key] = value;
                continue;
            }

            reason = $"{owner}.{pair.Key} is {observed}; {FactArgs.DataModelSection} allows a string or decimal fact "
                + "argument only (source: genesis).";
            normalized.Clear();
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public static object Normalize(object value, string owner, string field)
    {
        if (FactArgs.TryNormalise(value, out var normalised, out var observed))
        {
            return normalised;
        }

        throw Unsupported(owner, field, observed);
    }

    private static DramaConfigurationException Unsupported(string owner, string field, string observed)
        => new(
            "GEN-007",
            $"{owner}.{field} is {observed}; {FactArgs.DataModelSection} allows a string or decimal fact argument only "
            + "(source: genesis).");
}


/// <summary>
/// B-193 8.4: the seed is identified by its session, so the genesis factory rejects a seed whose identity fields do
/// not match the session it is stored under.
/// </summary>
public static class GenesisSeedIdentity
{
    public static void RequireMatches(GenesisSeed seed, string sessionId, string scenarioId)
    {
        if (!string.Equals(seed.SessionId, sessionId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"GenesisSeed.SessionId '{seed.SessionId}' does not match session '{sessionId}'.");
        }

        if (!string.Equals(seed.ScenarioId, scenarioId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"GenesisSeed.ScenarioId '{seed.ScenarioId}' does not match the session scenario '{scenarioId}'.");
        }
    }
}
