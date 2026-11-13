namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>B-170 DATA-MODEL section 6.1: story time, in clock minutes since the session start.</summary>
public sealed record WorldClock(int Minute);

/// <summary>A repetition-suppression cooldown (DATA-MODEL 6.1: <c>cooldowns</c>).</summary>
public sealed record Cooldown(int? UntilMinute, int? UntilStep);

/// <summary>Completion bookkeeping (DATA-MODEL 6.1: <c>completion?</c>).</summary>
public sealed record Completion(
    SortedDictionary<string, string> Basins,
    string? ClosingStoryletId);

/// <summary>
/// B-170 DATA-MODEL section 6.3: a committed fact. <c>Args</c> values are <see cref="string"/> or <see cref="decimal"/>
/// only (the JSON <c>string | number</c> union).
/// </summary>
public sealed record Fact(
    string FactId,
    string FactTypeId,
    SortedDictionary<string, object> Args,
    string Provenance,
    string Channel,
    bool Truth,
    int ClockMinute,
    int StepIndex,
    bool IsMilestone,
    string? PlannedCheckId,
    string? EvidenceSpan);

/// <summary>B-170 DATA-MODEL section 6.1: the whole runtime state (the canonical hash target).</summary>
public sealed record DramaState(
    string SessionId,
    int StepIndex,
    WorldClock Clock,
    SortedDictionary<string, AgentRuntime> Agents,
    SortedDictionary<string, DyadRuntime> Dyads,
    SortedDictionary<string, CoupleRuntime> Couples,
    SortedDictionary<string, ReasonTrack> Reasons,
    SortedDictionary<string, Belief> Beliefs,
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<ArcInstance> Arcs,
    SortedDictionary<string, Cooldown> Cooldowns,
    SortedDictionary<string, long> Rng,
    string Arrangement,
    Completion? Completion)
{
    /// <summary>
    /// A fact read back from the journal or a snapshot carries its args as <c>JsonElement</c> nodes, while the runtime
    /// treats an argument as a string or a decimal (DATA-MODEL 6.3). The mismatch is silent and vicious: <c>ArgsNameAgent</c>
    /// compares a JSON string with a plain string and answers false, so a private fact is never perceived by the character
    /// it names, and the perceived history - the whole basis of continuity - comes back empty. Every fact that enters the
    /// state outside a live commit passes through here. The serialised form of a string or number is unchanged, so the
    /// canonical hash is too.
    /// <para>
    /// True, False and Null are handled explicitly and rejected through <see cref="FactArgs.Require"/>: the data model
    /// carries only string or decimal arguments, and coercing a boolean to <c>"true"</c> would change the canonical hash
    /// as well as the value CEL equality and proposition keys see. The rejection names the fact type, the argument, and
    /// the journal as the source, so a corrupt row is diagnosable instead of throwing "got a JsonElement" later.
    /// </para>
    /// </summary>
    public static Fact NormaliseFactArgs(Fact fact)
    {
        var normalised = new SortedDictionary<string, object>(StringComparer.Ordinal);
        var changed = false;
        foreach (var pair in fact.Args)
        {
            var value = FactArgs.Require(
                pair.Value,
                fact.FactTypeId,
                pair.Key,
                $"a fact read back from the journal (fact '{fact.FactId}')");

            if (!ReferenceEquals(value, pair.Value))
            {
                changed = true;
            }

            normalised[pair.Key] = value;
        }

        return changed ? fact with { Args = normalised } : fact;
    }

    /// <summary>This state with every fact's arguments normalised (see <see cref="NormaliseFactArgs"/>).</summary>
    public DramaState NormaliseFactArgs()
    {
        var normalised = new List<Fact>(Facts.Count);
        var changed = false;
        foreach (var fact in Facts)
        {
            var next = NormaliseFactArgs(fact);
            if (!ReferenceEquals(next, fact))
            {
                changed = true;
            }

            normalised.Add(next);
        }

        return changed ? this with { Facts = normalised } : this;
    }
}
