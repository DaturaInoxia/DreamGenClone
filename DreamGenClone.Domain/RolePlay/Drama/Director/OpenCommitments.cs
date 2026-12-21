using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-161 §6 B2 (2026-12-02): one commitment a character still owes the reader. It is derived from the committed fact,
/// never stored: the <c>planned</c> fact carries who promised, to whom, what, its horizon band and its importance, and
/// <see cref="DueMinute"/> is the commit clock plus the band's authored offset.
/// </summary>
public sealed record OpenCommitment(
    string FactId,
    string AgentId,
    string What,
    string? AimedAtAgentId,
    string Horizon,
    string Importance,
    int DueMinute);

/// <summary>
/// D-161 §6 B2: the reader for long-horizon commitments. One pure helper answers "what is still owed", "what is due",
/// and the order they surface in, so selection, the contract clause and the closing cannot disagree.
/// <para>
/// <b>Which facts.</b> Only <c>planned</c> is a long-horizon commitment here. The next-beat <c>intention</c> is the B10
/// mechanism (<see cref="StatedIntention"/>), which is addressed by the immediately following beat and needs no due
/// time; folding it in would give one promise two owners.
/// </para>
/// <para>
/// <b>Open.</b> A commitment is closed when a <c>commitment-settled</c> fact names its declarer (and the person it was
/// promised to, when it names one). Settlements match on the pair, oldest open commitment first: the engine writes them,
/// so the ordering is deterministic, and a settlement with nothing open is a recorded no-op rather than a silent edit of
/// someone else's thread.
/// </para>
/// <para>
/// <b>Due.</b> <c>DueMinute = the fact's ClockMinute + HorizonMinutes[horizon]</c>. The band must be one the pack authored
/// (<see cref="CommitmentsSettings.HorizonMinutes"/>), and the importance must be one the pack ordered
/// (<see cref="CommitmentsSettings.ImportanceOrder"/>); an unknown value is a named configuration error, never a guess.
/// An absent horizon or importance on a committed <c>planned</c> fact is the same error: the vocabulary is required at
/// write time (the fact type declares both), so its absence means the journal predates the vocabulary or the extractor
/// ignored it, and neither may run on a substituted value.
/// </para>
/// </summary>
public static class OpenCommitments
{
    /// <summary>The long-horizon commitment fact type.</summary>
    public const string PlannedFactType = "planned";

    /// <summary>The fact type an engine- or prose-authored settlement is committed as.</summary>
    public const string SettledFactType = "commitment-settled";

    /// <summary>The outcomes a settlement may record (the fact type declares the same set).</summary>
    public static readonly IReadOnlyList<string> Outcomes =
        ["kept", "kept-early", "broken", "superseded", "lapsed"];

    /// <summary>
    /// Every commitment that is still owed, in journal order. <paramref name="nowMinute"/> is only used to stamp nothing:
    /// openness is a fact question, so the reader needs no clock; due comparison is <see cref="Due"/>.
    /// </summary>
    public static IReadOnlyList<OpenCommitment> For(ICelState state, CommitmentsSettings settings, string? agentId = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(settings);

        var facts = state.AllFacts();
        var settlements = new List<(string AgentId, string? AimedAtAgentId)>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SettledFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var settler) && settler is string settlerId && settlerId.Length > 0)
            {
                settlements.Add((settlerId, AimedAt(fact)));
            }
        }

        var open = new List<OpenCommitment>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, PlannedFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var who) || who is not string declarer || declarer.Length == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{PlannedFactType}' fact '{fact.FactId}': required argument 'a' (who promised) is missing.");
            }

            var aimedAt = AimedAt(fact);

            // One settlement closes one commitment: the oldest open commitment of that pair is closed by the oldest
            // settlement naming it, so a night that repeats the same promise twice does not lose both on one report.
            if (Consume(settlements, declarer, aimedAt))
            {
                continue;
            }

            var what = fact.Args.TryGetValue("what", out var promised) && promised is string words && words.Length > 0
                ? words
                : throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='FactType', EntryId='{PlannedFactType}' fact '{fact.FactId}': required argument 'what' is missing.");

            if (agentId is not null && !string.Equals(declarer, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            var horizon = RequiredTag(fact, "horizon", settings.HorizonMinutes.Keys);
            var importance = RequiredTag(fact, "importance", settings.ImportanceOrder);

            if (!settings.HorizonMinutes.TryGetValue(horizon, out var offset))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='EngineSettings' field 'commitments.horizonMinutes': horizon '{horizon}' on fact '{fact.FactId}' "
                    + "has no authored offset.");
            }

            open.Add(new OpenCommitment(
                fact.FactId,
                declarer,
                what,
                aimedAt,
                horizon,
                importance,
                fact.ClockMinute + offset));
        }

        // D-179 (2026-12-03, session c8bc01b4 steps 8/10): a promise stated twice is ONE appointment. The extractor
        // re-states a standing appointment as a new `planned` fact ("meet in the bathroom off the hall", then "meet in
        // the hall bathroom"), and the reader surfaced both as separate due clauses in the same beat's contract. The
        // operator ruling is "the newest statement supersedes": one open commitment per (declarer, aimed-at), the last
        // one in journal order. Settlements are consumed BEFORE this collapse, in the same journal order, so a
        // settlement still closes the commitment that was open when it was written.
        var newest = new Dictionary<(string AgentId, string AimedAt), int>();
        for (var index = 0; index < open.Count; index++)
        {
            newest[(open[index].AgentId, open[index].AimedAtAgentId ?? string.Empty)] = index;
        }

        var collapsed = new List<OpenCommitment>(newest.Count);
        for (var index = 0; index < open.Count; index++)
        {
            var key = (open[index].AgentId, open[index].AimedAtAgentId ?? string.Empty);
            if (newest[key] == index)
            {
                collapsed.Add(open[index]);
            }
        }

        return collapsed;
    }

    /// <summary>
    /// Removes and returns true when a settlement names the pair (declarer, aimed-at). The oldest remaining settlement that
    /// matches is consumed; a settlement naming only the declarer matches any commitment of theirs.
    /// </summary>
    private static bool Consume(
        List<(string AgentId, string? AimedAtAgentId)> settlements,
        string declarer,
        string? aimedAt)
    {
        for (var index = 0; index < settlements.Count; index++)
        {
            var entry = settlements[index];
            if (!string.Equals(entry.AgentId, declarer, StringComparison.Ordinal))
            {
                continue;
            }

            if (entry.AimedAtAgentId is not null && aimedAt is not null
                && !string.Equals(entry.AimedAtAgentId, aimedAt, StringComparison.Ordinal))
            {
                continue;
            }

            settlements.RemoveAt(index);
            return true;
        }

        return false;
    }

    /// <summary>
    /// The commitments at or past their due minute, oldest due first. <paramref name="nowMinute"/> is the state's clock.
    /// </summary>
    public static IReadOnlyList<OpenCommitment> Due(
        ICelState state,
        CommitmentsSettings settings,
        int nowMinute,
        string? agentId = null)
    {
        var due = new List<OpenCommitment>();
        foreach (var commitment in For(state, settings, agentId))
        {
            if (commitment.DueMinute <= nowMinute)
            {
                due.Add(commitment);
            }
        }

        due.Sort((left, right) =>
        {
            var byDue = left.DueMinute.CompareTo(right.DueMinute);
            return byDue != 0 ? byDue : string.CompareOrdinal(left.FactId, right.FactId);
        });
        return due;
    }

    /// <summary>
    /// The order a commitment surfaces in: importance first (the pack's authored order), then the earliest due. Stable on
    /// the fact id so replay and two runs of the same journal agree.
    /// </summary>
    public static IReadOnlyList<OpenCommitment> Rank(
        IReadOnlyList<OpenCommitment> commitments,
        CommitmentsSettings settings)
    {
        ArgumentNullException.ThrowIfNull(commitments);
        ArgumentNullException.ThrowIfNull(settings);

        var rank = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < settings.ImportanceOrder.Count; index++)
        {
            rank[settings.ImportanceOrder[index]] = index;
        }

        var ranked = new List<OpenCommitment>(commitments);
        ranked.Sort((left, right) =>
        {
            if (!rank.TryGetValue(left.Importance, out var leftRank)
                || !rank.TryGetValue(right.Importance, out var rightRank))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='EngineSettings' field 'commitments.importanceOrder': importance '{left.Importance}' or "
                    + $"'{right.Importance}' is not in the authored order.");
            }

            var byImportance = leftRank.CompareTo(rightRank);
            if (byImportance != 0)
            {
                return byImportance;
            }

            var byDue = left.DueMinute.CompareTo(right.DueMinute);
            return byDue != 0 ? byDue : string.CompareOrdinal(left.FactId, right.FactId);
        });
        return ranked;
    }

    private static string? AimedAt(Fact fact)
        => fact.Args.TryGetValue("b", out var to) && to is string target && target.Length > 0 ? target : null;

    private static string RequiredTag(Fact fact, string name, IEnumerable<string> authored)
    {
        if (!fact.Args.TryGetValue(name, out var value) || value is not string tag || tag.Length == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='FactType', EntryId='{PlannedFactType}' fact '{fact.FactId}': required argument '{name}' is missing "
                + "(the commitment vocabulary is required at write time; no value is substituted).");
        }

        foreach (var candidate in authored)
        {
            if (string.Equals(candidate, tag, StringComparison.Ordinal))
            {
                return tag;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='FactType', EntryId='{PlannedFactType}' fact '{fact.FactId}': '{name}' value '{tag}' is not one of "
            + $"the authored values ({string.Join(", ", authored)}).");
    }
}
