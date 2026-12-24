namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// One concealment fact in force: which agents it hides, under which cover, the fact that says so, and the committed
/// position that makes it the newest statement about those agents. <see cref="GroupId"/> is the concealing fact's id, so
/// two agents share a group exactly when ONE fact hides them together.
/// </summary>
public sealed record ConcealmentRecord(
    string GroupId,
    string FactTypeId,
    string Cover,
    int StepIndex,
    int Order,
    IReadOnlyList<string> Agents);

/// <summary>
/// The concealment in force at one beat, derived from committed facts only. It is the engine's answer to "who is hidden
/// from whom", and it is deliberately a FACT question, never a stored flag: replay applies the journaled facts, so the
/// same facts always yield the same answer (ARCHITECTURE-V2 section 16.1's determinism rule, applied to perception).
/// <para>
/// <b>Two distinct meanings, deliberately two fact types (AWARENESS-PROFILES-FIT section 3):</b>
/// </para>
/// <list type="bullet">
/// <item><c>concealed(agent, cover)</c> - a SINGLE agent hiding himself: the watcher behind the curtain, in the dark, in a
/// crowd. It hides that one agent from everyone outside his group; it never hides the pair he is watching.</item>
/// <item><c>cover(a, b, kind[, participants])</c> - a DYAD or multi-participant set under one cover: the pair (or wife +
/// 2+ active men) under the table/blanket/water or behind the same counter/sofa. It hides all named participants
/// together, and they see each other because they share the group. It does not grant an outside third party cover and it
/// is not a watcher's concealment.</item>
/// </list>
/// <para>
/// A cover of <see cref="NoCover"/> (<c>none</c>) is the explicit release: it clears that fact type's concealment for the
/// named agent(s). Absence of a fact means "no concealment", never "still concealed". The newest fact naming an agent
/// wins (step index, then append order), so a release is expressible by content and by the engine without any undo state.
/// </para>
/// <para>
/// <b>Who can read it.</b> Both fact types are written on the <c>Private</c> channel, and a Private fact's perceivers are
/// the agents its args name. So only the concealed agent (or the covered pair) ever perceives the concealment fact; the
/// room does not. That asymmetry is the point: the ENGINE reads the fact list directly (<see cref="InForce(DramaState, int?)"/>)
/// and therefore knows the pair are hidden, while an observer in the same room neither perceives the fact nor sees the
/// agents. A concealed target is never sighted (<c>SightingWriter</c>), so the room's own knowledge of where they are
/// simply never forms.
/// </para>
/// <para>Pure: no clock, no randomness, no I/O. The fact list is everything.</para>
/// </summary>
public sealed class ConcealmentState
{
    /// <summary>The fact type a single agent hides himself with (the watcher's concealment).</summary>
    public const string AgentConcealmentFactType = "concealed";

    /// <summary>The fact type a dyad or participant set is hidden together with (the pair or group's cover).</summary>
    public const string DyadCoverFactType = "cover";

    /// <summary>The optional participant-set argument on a <c>cover</c> fact (canonical semicolon-separated agent ids).</summary>
    public const string ParticipantsArg = "participants";

    /// <summary>The cover value that explicitly releases a concealment.</summary>
    public const string NoCover = "none";

    private static readonly ConcealmentState Empty = new([]);

    private readonly Dictionary<string, ConcealmentRecord> _byAgent;

    private ConcealmentState(IReadOnlyList<ConcealmentRecord> records)
    {
        Records = records;
        _byAgent = new Dictionary<string, ConcealmentRecord>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            foreach (var agentId in record.Agents)
            {
                _byAgent[agentId] = record;
            }
        }
    }

    /// <summary>The in-force concealment records, in the order they were committed.</summary>
    public IReadOnlyList<ConcealmentRecord> Records { get; }

    /// <summary>The concealed agents, in ordinal order.</summary>
    public IReadOnlyList<string> ConcealedAgents
        => _byAgent.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList();

    /// <summary>True iff the agent is hidden from anyone outside their own concealment group.</summary>
    public bool IsConcealed(string agentId) => _byAgent.ContainsKey(agentId);

    /// <summary>The cover label of the agent's in-force concealment, or null when not concealed.</summary>
    public string? CoverOf(string agentId)
        => _byAgent.TryGetValue(agentId, out var record) ? record.Cover : null;

    /// <summary>The concealing fact's id (the group), or null when the agent is not concealed.</summary>
    public string? GroupOf(string agentId)
        => _byAgent.TryGetValue(agentId, out var record) ? record.GroupId : null;

    /// <summary>
    /// Whether two agents are hidden together by the SAME concealing fact. True only when both are concealed and share
    /// one group; two agents hidden by different facts are hidden from each other's cover, not united by it.
    /// </summary>
    public bool SharesGroupWith(string a, string b)
    {
        var group = GroupOf(a);
        return group is not null && string.Equals(group, GroupOf(b), StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether <paramref name="observer"/> can PERCEIVE <paramref name="target"/> at a shared place: a concealed target
    /// is invisible unless the observer is concealed with them by the same fact. An uncovered target is always visible.
    /// </summary>
    public bool Perceives(string observer, string target)
    {
        if (!IsConcealed(target))
        {
            return true;
        }

        return SharesGroupWith(observer, target);
    }

    /// <summary>
    /// The concealment in force at <paramref name="beatIndex"/> (inclusive), derived from the committed facts. A null
    /// beat index reads every committed fact, which is what a caller that only has the fact list wants.
    /// </summary>
    public static ConcealmentState InForce(DramaState state, int? beatIndex = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return InForce(state.Facts, beatIndex);
    }

    /// <summary>
    /// The concealment in force at <paramref name="beatIndex"/> (inclusive) over an explicit fact list, in list order. The
    /// commit boundary passes the pre-step facts plus the step's new facts, so a concealment the step itself committed is
    /// already in force for that step's sightings.
    /// </summary>
    public static ConcealmentState InForce(IEnumerable<Fact> facts, int? beatIndex = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var byAgent = new Dictionary<string, ConcealmentRecord>(StringComparer.Ordinal);
        var order = 0;
        foreach (var fact in facts)
        {
            order++;
            if (!string.Equals(fact.FactTypeId, AgentConcealmentFactType, StringComparison.Ordinal)
                && !string.Equals(fact.FactTypeId, DyadCoverFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (beatIndex is not null && fact.StepIndex > beatIndex.Value)
            {
                continue;
            }

            var isCover = string.Equals(fact.FactTypeId, DyadCoverFactType, StringComparison.Ordinal);
            var agents = isCover
                ? ReadCoverAgents(fact)
                : ReadConcealedAgent(fact);

            if (agents.Count == 0)
            {
                continue;
            }

            var coverKey = isCover ? "kind" : "cover";
            var cover = fact.Args.TryGetValue(coverKey, out var rawCover) && rawCover is string text
                ? text
                : string.Empty;

            var record = new ConcealmentRecord(fact.FactId, fact.FactTypeId, cover, fact.StepIndex, order, agents);
            foreach (var agentId in agents)
            {
                if (string.Equals(cover, NoCover, StringComparison.OrdinalIgnoreCase))
                {
                    // The explicit release: this fact is the newest statement about the agent, so it clears them.
                    byAgent.Remove(agentId);
                    continue;
                }

                byAgent[agentId] = record;
            }
        }

        if (byAgent.Count == 0)
        {
            return Empty;
        }

        var records = byAgent.Values
            .Distinct()
            .OrderBy(record => record.StepIndex)
            .ThenBy(record => record.Order)
            .Select(record => ActiveRecord(record, byAgent))
            .ToList();
        return new ConcealmentState(records);
    }

    /// <summary>An empty concealment state (nobody hidden).</summary>
    public static ConcealmentState None() => Empty;

    private static ConcealmentRecord ActiveRecord(
        ConcealmentRecord record,
        IReadOnlyDictionary<string, ConcealmentRecord> byAgent)
    {
        var activeAgents = new List<string>(record.Agents.Count);
        foreach (var agentId in record.Agents)
        {
            if (byAgent.TryGetValue(agentId, out var current) && ReferenceEquals(current, record))
            {
                activeAgents.Add(agentId);
            }
        }

        return activeAgents.Count == record.Agents.Count
            ? record
            : record with { Agents = activeAgents };
    }

    private static List<string> ReadCoverAgents(Fact fact)
    {
        if (fact.Args.TryGetValue(ParticipantsArg, out var rawParticipants)
            && rawParticipants is string participantsText)
        {
            var agents = new List<string>(3);
            foreach (var part in participantsText.Split(';'))
            {
                var trimmed = part.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed) && !agents.Contains(trimmed, StringComparer.Ordinal))
                {
                    agents.Add(trimmed);
                }
            }

            AddValidAgent(agents, fact.Args, "a");
            AddValidAgent(agents, fact.Args, "b");
            return agents;
        }

        var legacy = new List<string>(2);
        if (fact.Args.TryGetValue("a", out var a) && a is string first
            && fact.Args.TryGetValue("b", out var b) && b is string second)
        {
            legacy.Add(first);
            if (!string.Equals(first, second, StringComparison.Ordinal))
            {
                legacy.Add(second);
            }
        }

        return legacy;
    }

    private static List<string> ReadConcealedAgent(Fact fact)
    {
        var agents = new List<string>(1);
        if (fact.Args.TryGetValue("agent", out var only) && only is string agent)
        {
            agents.Add(agent);
        }

        return agents;
    }

    private static void AddValidAgent(List<string> agents, IReadOnlyDictionary<string, object> args, string key)
    {
        if (args.TryGetValue(key, out var raw) && raw is string value)
        {
            var trimmed = value.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) && !agents.Contains(trimmed, StringComparer.Ordinal))
            {
                agents.Add(trimmed);
            }
        }
    }
}
