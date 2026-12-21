using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-076 (2026-11-26, session a0be8977 beats 9 -> 10): A MOVEMENT MAY NOT CONTRADICT THE CLOSE THAT BOUND THE PAIR. Beat 9 closed
/// with "she took his hand and drew him to the steps... the sound of his steps behind her", and the extraction recorded
/// <c>moved{Dean -> game-room}</c>. The journal moved him to another room, the next brief lost him, and beat 10 opened with her
/// alone - "nobody came out after her" - directly denying the previous close.
/// <para>
/// The guard is narrow on purpose. When the SAME step extracts a pair binding (<c>led</c> or <c>following</c>) and a
/// <c>moved</c> fact for one of the pair, the movement must agree with the binding: the follower goes where the leader goes. A
/// movement that takes the follower somewhere else is REJECTED - the binding is what the page showed, and the movement is the
/// extraction's error. Nothing else about movement changes: an unbounded pair moves freely, and a binding with no movement fact
/// keeps both where they are.
/// </para>
/// </summary>
public static class MovementIntegrity
{
    /// <summary>The pair actions that bind two characters to each other while they last.</summary>
    public static readonly IReadOnlySet<string> BindingFactTypes =
        new HashSet<string>(StringComparer.Ordinal) { "led", "following" };

    /// <summary>The movement fact a binding guards.</summary>
    public const string MovementFactType = "moved";

    /// <summary>The deviation code journaled when a movement is dropped.</summary>
    public const string Code = "DRAMA-EXT-012";

    /// <summary>What the fold did: the facts that stand, and the movements it dropped with their reason.</summary>
    public sealed record Result(
        IReadOnlyList<ExtractedFact> Facts,
        IReadOnlyList<(ExtractedFact Movement, string Leader, string Reason)> Dropped);

    /// <summary>
    /// Drops a <c>moved</c> fact whose agent is bound to a partner by this step's own <c>led</c> / <c>following</c> and whose
    /// destination is not the partner's. The binder's own movements are free: whoever is being led is the one the page carried.
    /// </summary>
    public static Result Fold(IReadOnlyList<ExtractedFact> facts, IReadOnlyList<Fact> committed)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(committed);

        // Pair -> (leader, follower) from this step's bindings, newest last so a later binding wins.
        var bindings = new Dictionary<string, (string Leader, string Follower)>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (!BindingFactTypes.Contains(fact.FactTypeId)
                || !fact.Args.TryGetValue("a", out var a) || a is not string leader
                || !fact.Args.TryGetValue("b", out var b) || b is not string follower
                || string.Equals(leader, follower, StringComparison.Ordinal))
            {
                continue;
            }

            bindings[Key(leader, follower)] = (leader, follower);
        }

        if (bindings.Count == 0)
        {
            return new Result(facts, []);
        }

        // Where the leader ends up this step, so the follower can be held to it.
        var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, MovementFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("loc", out var loc) && loc is string place
                && !destinations.ContainsKey(fact.AgentId))
            {
                destinations[fact.AgentId] = place;
            }
        }

        var kept = new List<ExtractedFact>(facts.Count);
        var dropped = new List<(ExtractedFact, string, string)>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, MovementFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("loc", out var loc) || loc is not string destination)
            {
                kept.Add(fact);
                continue;
            }

            var partner = FindLeader(bindings, fact.AgentId);
            if (partner is null)
            {
                kept.Add(fact);
                continue;
            }

            // The follower is bound to the leader: he goes where she goes. No movement for the leader this step means she did not
            // leave, so he did not either - the recording that he did is the contradiction.
            var expected = destinations.TryGetValue(partner, out var leadDestination) ? leadDestination : null;
            if (expected is not null && string.Equals(expected, destination, StringComparison.Ordinal))
            {
                kept.Add(fact);
                continue;
            }

            dropped.Add((fact, partner, expected is null
                ? $"{fact.AgentId} is bound to {partner} by this close but {partner} did not move, so the movement to '{destination}' contradicts it"
                : $"{fact.AgentId} is bound to {partner} by this close but moved to '{destination}' while {partner} went to '{expected}'"));
        }

        return new Result(kept, dropped);
    }

    private static string? FindLeader(
        IReadOnlyDictionary<string, (string Leader, string Follower)> bindings,
        string follower)
    {
        foreach (var pair in bindings)
        {
            if (string.Equals(pair.Value.Follower, follower, StringComparison.Ordinal))
            {
                return pair.Value.Leader;
            }
        }

        return null;
    }

    private static string Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? $"{a}|{b}" : $"{b}|{a}";
}
