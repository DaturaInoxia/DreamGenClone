using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// THE AFFAIR AND THE FLING (2026-11-23, THEME-MODEL §2 #3/#4 and §3): the per-dyad history read.
/// <para>
/// <b>The one question this class answers.</b> "Have these two done this before?" — not "has anything happened in this
/// session", which is what <c>exists(fact('intimacy-step', {a: wife, b: other}))</c> answers. The session-scoped
/// approximation is the one theme 5's stranger act uses, and it cannot separate the two themes: the Fling's own first
/// time writes an <c>intimacy-step</c>, so the moment it lands the dyad reads as "has history" and the rest of the Fling
/// (the aftermath, the decision not to tell) would be closed by an act of its own family, while the Affair's acts would
/// open in the same night — the opposite of the model's "a fling cannot become an affair inside one night".
/// </para>
/// <para>
/// <b>The reading.</b> <c>lovers-before{a: wife, b: other}</c> — a Backstory fact (nothing in the prose states it; the
/// night's shape states it). It is written twice:
/// </para>
/// <list type="number">
/// <item><b>Genesis.</b> THEME-MODEL §1 principle 5: "other-man profiles supply history". The pack's history sources are
/// the <c>om.old-flame</c> personality preset ("the body she knew — the road not taken", THEME-MODEL §4) and the
/// <c>origin.her-ex</c> origin (DATA-MODEL 3.2's own example: "prior intimacy for 'her ex'"). A cast the operator pins
/// with <c>--other-personality om.old-flame</c> therefore starts the night with the history already in place, at the
/// Party or anywhere else — the theme is not tied to a scenario.</item>
/// <item><b>The clock.</b> <see cref="Apply"/> runs at commit and writes the fact once the dyad's intimacy belongs to an
/// earlier day AND at least <see cref="NightGapMinutes"/> have passed: the campground's night one is a fling, its next
/// morning is a dyad with a past, and the model's "the engine's job is to notice that the dyad's history changed" is one
/// derived fact rather than a chapter the engine does not have. The night gap is what keeps one night one night: a party
/// that crosses midnight (its clock starts at 19:00 and runs sixteen hours) changes calendar day five hours in, and a
/// fifteen-hour-old encounter is not a history — the gap is the pack's own night, not the clock's day boundary.</item>
/// </list>
/// <para>
/// <b>What it is not.</b> It is not a theme flag and it is not a phase: nothing here reads a family, a step index or a
/// beat order, and the same fact makes the Fling's acts ineligible and the Affair's acts eligible in one move — that is
/// the whole mechanism the two themes are built on.
/// </para>
/// </summary>
public static class DyadHistory
{
    /// <summary>The per-dyad history fact: these two were lovers before tonight.</summary>
    public const string FactType = "lovers-before";

    /// <summary>The cast roles the reading is between.</summary>
    public const string WifeRole = "wife";
    public const string OtherRole = "other";

    /// <summary>
    /// The other-man personality preset the pack treats as history: THEME-MODEL §4's <c>om.old-flame</c> — "history:
    /// nostalgia, the body she knew, the road not taken". It is the one profile whose whole definition is that she has
    /// been with him before, and it is pinnable on the harness (<c>--other-personality</c>), which is what makes the
    /// Affair reachable at the Party for a sweep.
    /// </summary>
    public static readonly IReadOnlyList<string> HistoryPresets = ["om.old-flame"];

    /// <summary>
    /// The dyad origins the pack treats as prior intimacy. <c>origin.her-ex</c> is DATA-MODEL 3.2's own example of a
    /// backstory fact ("prior intimacy for 'her ex'"); the genesis proposal picks origins, so a night can start with the
    /// history without any flag.
    /// </summary>
    public static readonly IReadOnlyList<string> HistoryOrigins = ["origin.her-ex"];

    /// <summary>
    /// How much time must have passed before a committed intimacy becomes a HISTORY. Eight hours is a night's sleep: the
    /// campground's next morning clears it, a party's own evening does not (its span is sixteen hours, but the gap is
    /// measured from the encounter, not from the start of the night).
    /// </summary>
    public const int NightGapMinutes = 480;

    /// <summary>
    /// The genesis half: one <c>lovers-before</c> for every wife/other dyad whose other man is a history preset or whose
    /// dyad origin is a history origin. Deterministic in the seed — same cast, same facts — and the fact id names the
    /// ordered pair, so it can never collide with another one.
    /// </summary>
    public static IReadOnlyList<Fact> GenesisFacts(GenesisSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var agents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            agents[agent.AgentId] = agent;
        }

        var facts = new List<Fact>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            if (!agents.TryGetValue(dyad.A, out var first) || !agents.TryGetValue(dyad.B, out var second))
            {
                continue;
            }

            var wife = string.Equals(first.Role, WifeRole, StringComparison.Ordinal) ? first
                : string.Equals(second.Role, WifeRole, StringComparison.Ordinal) ? second
                : null;
            // MULTIPLE OTHER MEN (2026-11-23): the history is per wife/other-man DYAD, so every pool member's preset and
            // origin are read on that man's own dyad — one `lovers-before` per suitor who is a history profile.
            var other = DramaRoles.IsOtherMan(first.Role) ? first
                : DramaRoles.IsOtherMan(second.Role) ? second
                : null;
            if (wife is null || other is null)
            {
                continue;
            }

            if (!ImpliesHistory(dyad, other))
            {
                continue;
            }

            var key = GenesisCollections.OrderedKey(wife.AgentId, other.AgentId);
            if (!seen.Add(key))
            {
                continue;
            }

            facts.Add(Fact($"genesis:history:{key}", wife.AgentId, other.AgentId, "Genesis", 0, 0));
        }

        return facts;
    }

    /// <summary>
    /// True when a dyad's origin or the other man's personality preset says these two were lovers before tonight.
    /// </summary>
    public static bool ImpliesHistory(DyadSeed dyad, AgentSeed other)
    {
        ArgumentNullException.ThrowIfNull(dyad);
        ArgumentNullException.ThrowIfNull(other);

        if (dyad.OriginTypeId is { } origin && HistoryOrigins.Contains(origin, StringComparer.Ordinal))
        {
            return true;
        }

        return HistoryPresets.Contains(other.PresetRefs.Personality, StringComparer.Ordinal);
    }

    /// <summary>
    /// The commit half: a dyad whose intimacy is from an earlier day, at least a night ago, becomes a dyad with a past.
    /// One fact per wife/other pair, ever. Pure (the caller supplies the fact id), so replay reproduces it.
    /// </summary>
    public static IReadOnlyList<DyadHistoryWrite> Apply(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var wife = FindRole(state, WifeRole);
        if (wife is null)
        {
            return [];
        }

        var facts = new List<Fact>(state.Facts.Count + newFacts.Count);
        facts.AddRange(state.Facts);
        facts.AddRange(newFacts);

        var writes = new List<DyadHistoryWrite>();
        foreach (var agent in state.Agents.Values)
        {
            if (!DramaRoles.IsOtherMan(agent.Role))
            {
                continue;
            }

            if (Exists(facts, FactType, wife, agent.AgentId))
            {
                continue;
            }

            if (!NightPassed(facts, wife, agent.AgentId, clockMinute, out var since))
            {
                continue;
            }

            writes.Add(new DyadHistoryWrite(
                wife,
                agent.AgentId,
                since,
                Fact(nextFactId(), wife, agent.AgentId, StateCommitter.Provenance, clockMinute, stepIndex)));
        }

        return writes;
    }

    /// <summary>One dyad's history fact written at commit, with the age of the encounter that earned it.</summary>
    public sealed record DyadHistoryWrite(string WifeId, string OtherId, int SinceMinutes, Fact Fact)
    {
        /// <summary>The journal line: <c>dyad-history: wife|other:since=…</c>.</summary>
        public string Detail
            => "dyad-history: " + WifeId + "|" + OtherId
                + ":since=" + SinceMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// True when the dyad has an intimacy at least <see cref="NightGapMinutes"/> old AND on an earlier calendar day than
    /// now. Both terms are read from committed facts and the committed clock; the day is <c>ClockMinute / 1440</c>, the
    /// same reading the CEL's <c>world.clock.day</c> exposes.
    /// </summary>
    private static bool NightPassed(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        int clockMinute,
        out int since)
    {
        since = 0;
        var currentDay = DayOf(clockMinute);
        var earned = false;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                || !Names(fact, wifeId, otherId))
            {
                continue;
            }

            var age = clockMinute - fact.ClockMinute;
            if (age < NightGapMinutes || DayOf(fact.ClockMinute) >= currentDay)
            {
                continue;
            }

            if (!earned || age > since)
            {
                since = age;
                earned = true;
            }
        }

        return earned;
    }

    private static int DayOf(int clockMinute)
    {
        var minute = clockMinute < 0 ? 0 : clockMinute;
        return minute / 1440;
    }

    private static bool Exists(IReadOnlyList<Fact> facts, string factType, string wifeId, string otherId)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, factType, StringComparison.Ordinal) && Names(fact, wifeId, otherId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when the fact names exactly this pair, in either order (backstory and content may write either).</summary>
    internal static bool Names(Fact fact, string first, string second)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (!fact.Args.TryGetValue("a", out var a) || !fact.Args.TryGetValue("b", out var b)
            || a is not string actor || b is not string subject)
        {
            return false;
        }

        return (string.Equals(actor, first, StringComparison.Ordinal)
                && string.Equals(subject, second, StringComparison.Ordinal))
            || (string.Equals(actor, second, StringComparison.Ordinal)
                && string.Equals(subject, first, StringComparison.Ordinal));
    }

    private static string? FindRole(DramaState state, string role)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static Fact Fact(
        string id,
        string wifeId,
        string otherId,
        string provenance,
        int clockMinute,
        int stepIndex)
        => new(
            id,
            FactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wifeId,
                ["b"] = otherId,
            },
            provenance,
            FactChannels.Backstory,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
}
