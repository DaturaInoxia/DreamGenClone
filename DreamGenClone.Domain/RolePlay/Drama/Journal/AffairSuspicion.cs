using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// THE AFFAIR (2026-11-23, THEME-MODEL §2 #3 and §5): the alibi and the suspicion loop.
/// <para>
/// <b>The alibi is a fact, not a line of dialogue.</b> <c>alibi{a: wife, b: husband, what}</c> is what she tells him
/// when he asks where she was — the cover story the Affair runs on. It is written by the family's cover-story act and it
/// is the input of this pass: the story is only worth something if something can contradict it.
/// </para>
/// <para>
/// <b>What contradicts it, and what that writes.</b> Evidence that the story is false, on a later beat:
/// <c>evidence-found</c> (the receipt, the photograph), <c>asked</c> (he presses her and the answer does not fit — the
/// discovery family's own confrontation), <c>near-discovery</c> (he almost caught them), <c>alibi-doubted</c> (the
/// tested excuse that did not hold), or an <b>inconsistency</b> — a second, different cover story after the first
/// (<c>excuse-cover</c>). Each one writes <c>suspected{a: husband, b: wife, how}</c>, which is the fact the acceptance
/// ladder already consumes: a suspicion moves him one step along it (near-miss evidence, +15, capped by his jealousy).
/// So his side MOVES over the night, and it moves because the alibi was tested, not because a timer fired.
/// </para>
/// <para>
/// <b>The pattern opens the discovery branch.</b> The third contradiction of the same alibi is no longer a doubt about
/// one story: a story that has been wrong three times is itself the record. The pass writes
/// <c>evidence-found{a: husband, b: wife}</c> at <see cref="PatternThreshold"/>, which is exactly the state the
/// discovery family's own questions gate on (<c>discovery.the-question</c>: "he asks"; <c>husband.confront</c>: "he
/// confronts"). Discovery is not a theme (THEME-MODEL §1 principle 4): it is the branch where he finds out, and this is
/// the mechanism that hands the Affair's night to it.
/// </para>
/// </summary>
public static class AffairSuspicion
{
    /// <summary>The cover story's fact type: what she tells him, and (by being tested) whether it holds.</summary>
    public const string AlibiFactType = "alibi";

    /// <summary>The suspicion the pass writes; the acceptance ladder reads it as near-miss evidence.</summary>
    public const string SuspectedFactType = "suspected";

    /// <summary>The discovery branch's evidence; the pattern of contradictions writes it.</summary>
    public const string EvidenceFactType = "evidence-found";

    /// <summary>How many contradictions of the same alibi turn a doubt into a record.</summary>
    public const int PatternThreshold = 3;

    /// <summary>The two roles the loop is between (the pack's cast roles).</summary>
    public const string HusbandRole = "husband";
    public const string WifeRole = "wife";

    /// <summary>The evidence vocabulary, strongest first: the order a beat's several contradictions are resolved in.</summary>
    public static readonly string[] Strength = ["found-evidence", "saw", "excuse", "heard"];

    /// <summary>
    /// Runs the loop for one beat, or returns null when there is nothing to read (no couple, no alibi, no
    /// contradiction).
    /// </summary>
    public static AffairSuspicionReading? Apply(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        StepPlan plan,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var husbandId = Bound(plan, HusbandRole);
        var wifeId = Bound(plan, WifeRole);
        if (husbandId is null || wifeId is null)
        {
            if (!TryCouple(state, out husbandId, out wifeId))
            {
                return null;
            }
        }

        if (husbandId is null || wifeId is null)
        {
            return null;
        }

        if (!state.Agents.ContainsKey(husbandId) || !state.Agents.ContainsKey(wifeId))
        {
            return null;
        }

        var facts = new List<Fact>(state.Facts.Count + newFacts.Count);
        facts.AddRange(state.Facts);
        facts.AddRange(newFacts);

        var alibi = NewestAlibi(facts, wifeId, husbandId);
        if (alibi is null)
        {
            return null;
        }

        var how = Contradiction(newFacts, wifeId, husbandId, alibi.ClockMinute);
        if (how is null)
        {
            return null;
        }

        var written = new List<Fact>();
        var suspicionAlreadyWritten = false;
        foreach (var fact in newFacts)
        {
            if (string.Equals(fact.FactTypeId, SuspectedFactType, StringComparison.Ordinal)
                && DyadHistory.Names(fact, husbandId, wifeId))
            {
                suspicionAlreadyWritten = true;
                break;
            }
        }

        if (!suspicionAlreadyWritten)
        {
            written.Add(MakeFact(
                nextFactId(),
                SuspectedFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandId,
                    ["b"] = wifeId,
                    ["how"] = how,
                },
                clockMinute,
                stepIndex));
        }

        var count = 0;
        var hasEvidence = false;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, SuspectedFactType, StringComparison.Ordinal)
                && DyadHistory.Names(fact, husbandId, wifeId))
            {
                count++;
            }
            else if (string.Equals(fact.FactTypeId, EvidenceFactType, StringComparison.Ordinal)
                && DyadHistory.Names(fact, husbandId, wifeId))
            {
                hasEvidence = true;
            }
        }

        foreach (var fact in written)
        {
            if (string.Equals(fact.FactTypeId, SuspectedFactType, StringComparison.Ordinal))
            {
                count++;
            }
        }

        var opened = false;
        // A story he had already BELIEVED is the one a contradiction costs him most: it takes one fewer to make the
        // pattern. That is this pass's read of `alibi-believed` (the near-miss act's own record that the excuse held at
        // the time) — the fact's consumer outside its writer.
        var threshold = Believed(facts, wifeId, husbandId, alibi.ClockMinute)
            ? PatternThreshold - 1
            : PatternThreshold;
        // D-592: physical traces / alibi patterns corroborate an already observed interaction; they cannot open
        // discovery (`evidence-found`) on their own without a committed `observed-interaction`.
        if (!hasEvidence
            && count >= threshold
            && DiscoveryObservation.HasObservedInteraction(facts, husbandId, wifeId))
        {
            written.Add(MakeFact(
                nextFactId(),
                EvidenceFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandId,
                    ["b"] = wifeId,
                    ["how"] = "found-evidence",
                },
                clockMinute,
                stepIndex));
            opened = true;
        }

        return new AffairSuspicionReading(husbandId, wifeId, alibi.FactId, how, count, threshold, opened, written);
    }

    /// <summary>True when the husband has already accepted this account as true (the near-miss act's believed branch).</summary>
    private static bool Believed(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string husbandId,
        int alibiMinute)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "alibi-believed", StringComparison.Ordinal)
                && DyadHistory.Names(fact, husbandId, wifeId)
                && fact.ClockMinute >= alibiMinute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The strongest contradiction of the alibi among this beat's facts, or null when none lands.</summary>
    private static string? Contradiction(
        IReadOnlyList<Fact> newFacts,
        string wifeId,
        string husbandId,
        int alibiMinute)
    {
        var best = -1;
        string? how = null;
        foreach (var fact in newFacts)
        {
            if (fact.ClockMinute < alibiMinute)
            {
                continue;
            }

            var evidence = EvidenceOf(fact, wifeId, husbandId);
            if (evidence is null)
            {
                continue;
            }

            var rank = Array.IndexOf(Strength, evidence);
            if (rank > best)
            {
                best = rank;
                how = evidence;
            }
        }

        return how;
    }

    /// <summary>
    /// The evidence one fact carries against the alibi, in the pack's own vocabulary, or null when the fact says nothing
    /// about whether the story holds. The husband→wife discovery facts are read as written; a second cover story
    /// (<c>excuse-cover</c>, wife→husband) is the inconsistency — two different stories cannot both be true.
    /// </summary>
    private static string? EvidenceOf(Fact fact, string wifeId, string husbandId)
    {
        switch (fact.FactTypeId)
        {
            case EvidenceFactType:
                return DyadHistory.Names(fact, husbandId, wifeId) ? "found-evidence" : null;
            case "asked":
            case "alibi-doubted":
                return DyadHistory.Names(fact, husbandId, wifeId) ? "excuse" : null;
            case "near-discovery":
                if (!DyadHistory.Names(fact, husbandId, wifeId))
                {
                    return null;
                }

                return fact.Args.TryGetValue("how", out var raw) && raw is string heard && Strength.Contains(heard)
                    ? heard
                    : "heard";
            case "excuse-cover":
                return DyadHistory.Names(fact, wifeId, husbandId) ? "excuse" : null;
            default:
                return null;
        }
    }

    /// <summary>The most recent alibi for the pair, or null when there is none (no cover story, no loop).</summary>
    private static Fact? NewestAlibi(IReadOnlyList<Fact> facts, string wifeId, string husbandId)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, AlibiFactType, StringComparison.Ordinal)
                || !DyadHistory.Names(fact, wifeId, husbandId))
            {
                continue;
            }

            if (newest is null || fact.ClockMinute > newest.ClockMinute
                || (fact.ClockMinute == newest.ClockMinute && fact.StepIndex >= newest.StepIndex))
            {
                newest = fact;
            }
        }

        return newest;
    }

    private static Fact MakeFact(
        string id,
        string factType,
        SortedDictionary<string, object> args,
        int clockMinute,
        int stepIndex)
        => new(
            id,
            factType,
            args,
            StateCommitter.Provenance,
            FactChannels.Backstory,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);

    private static string? Bound(StepPlan plan, string role)
        => plan.RoleBindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId) ? agentId : null;

    /// <summary>The session's husband/wife couple, when the beat did not bind them.</summary>
    private static bool TryCouple(DramaState state, out string husbandId, out string wifeId)
    {
        husbandId = string.Empty;
        wifeId = string.Empty;
        foreach (var pair in state.Couples)
        {
            var couple = pair.Value;
            if (!state.Agents.TryGetValue(couple.A, out var a) || !state.Agents.TryGetValue(couple.B, out var b))
            {
                continue;
            }

            if (string.Equals(a.Role, HusbandRole, StringComparison.Ordinal)
                && string.Equals(b.Role, WifeRole, StringComparison.Ordinal))
            {
                husbandId = a.AgentId;
                wifeId = b.AgentId;
                return true;
            }

            if (string.Equals(b.Role, HusbandRole, StringComparison.Ordinal)
                && string.Equals(a.Role, WifeRole, StringComparison.Ordinal))
            {
                husbandId = b.AgentId;
                wifeId = a.AgentId;
                return true;
            }
        }

        return false;
    }
}

/// <summary>One beat's alibi/suspicion reading: the story that was tested, the evidence, and what it opened.</summary>
/// <param name="HusbandId">The husband whose suspicion it is.</param>
/// <param name="WifeId">The wife the alibi belongs to.</param>
/// <param name="AlibiId">The cover-story fact the evidence contradicted.</param>
/// <param name="How">The evidence key the contradiction carried (<c>found-evidence</c> / <c>saw</c> / <c>excuse</c> / <c>heard</c>).</param>
/// <param name="SuspicionCount">How many <c>suspected</c> facts the pair now holds (this beat's included).</param>
/// <param name="PatternOpened">True when this beat's contradiction was the one that wrote the pattern's evidence.</param>
/// <param name="Facts">The facts the pass wrote, in write order.</param>
public sealed record AffairSuspicionReading(
    string HusbandId,
    string WifeId,
    string AlibiId,
    string How,
    int SuspicionCount,
    int Threshold,
    bool PatternOpened,
    IReadOnlyList<Fact> Facts)
{
    /// <summary>The journal line: <c>affair: alibi=… suspicion=… n=2/3 wrote=suspected,evidence-found</c>.</summary>
    public string Detail
        => "affair: alibi=" + AlibiId
            + " suspicion=" + How
            + " n=" + SuspicionCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + "/" + Threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " wrote=" + string.Join(",", Facts.Select(fact => fact.FactTypeId));
}
