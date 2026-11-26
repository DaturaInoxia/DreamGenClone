using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>One dimension the awakening moved: the number before and after the encounter.</summary>
public sealed record AwakeningMove(string Dimension, decimal Before, decimal After)
{
    /// <summary>The signed movement, for the journal line and the tests.</summary>
    public decimal Delta => After - Before;
}

/// <summary>
/// One beat's awakening reading (what the journal records). <see cref="Applied"/> is false when a good encounter happened
/// but the night's cap was already spent; <see cref="Reason"/> names why.
/// </summary>
public sealed record AwakeningReading(
    string WifeId,
    string ManId,
    string Trigger,
    decimal Intensity,
    int Day,
    int PriorToday,
    bool Applied,
    string Reason,
    IReadOnlyList<AwakeningMove> Moves);

/// <summary>
/// AWAKENING COMPLETE (2026-11-23, THEME-MODEL §2 #5 and "Awakening's transformation — what actually moves"): the one
/// theme that PERMANENTLY changes who she is.
/// <para>
/// <b>What it is.</b> Awakening is not "an affair with a good lover"; it is a transformation. A genuinely good encounter
/// rewrites her numbers and the numbers decide what she will do next: <c>boundaryFirmness</c> down, <c>conscience</c> and
/// <c>guiltProneness</c> down, <c>riskTolerance</c> up, <c>standards</c> (her selectivity) down, <c>need.sexual</c>,
/// <c>need.climax</c> and <c>need.toGive</c> up, <c>need.novelty</c> up and <c>disposition.exhibitionism</c> up. The
/// progression it makes expressible is the model's ladder: one good lover &#8594; she wants it again &#8594; she initiates
/// &#8594; she takes a stranger (&#8594; she takes two, which needs the multiple-others slice and is NOT this one).
/// </para>
/// <para>
/// <b>The trigger</b> is a *good* encounter: a landed finish of HERS at or above <see cref="GoodFinishIntensity"/>, or a
/// <c>shared-pleasure</c> fact between her and a man who is not her husband. The threshold is not an invented number: it
/// is the value the her-side finish variants write when the finish is <c>strong</c>
/// (<c>finish.penetrative.her</c> carries <c>intensity: 70</c>, and <c>FinishStoryletConverter.HerTiers</c> names 70 the
/// <c>strong</c> tier). A weak finish — 35 or 50 — is an encounter, not a transformation, and moves nothing.
/// </para>
/// <para>
/// <b>Why it is engine code and not a <c>DriftRule</c>.</b> A drift rule is a per-HOUR rate, applies to every owner of its
/// kind, and would make the transformation a slow timer; this is a discrete, permanent event that happens once per good
/// encounter and never decays. It is a commit-stage pass, the same shape as <see cref="BeatBookkeeping"/> and
/// <see cref="HusbandAcceptancePass"/>: it reads the beat's committed facts, writes dimension updates plus one Backstory
/// fact, and the updates ride the same journaled <see cref="StateDelta"/> as every effect — so replay and a resumed
/// session reproduce the recorded state exactly, and the drift is part of the session state, not a re-derived timer.
/// </para>
/// <para>
/// <b>Permanent, with a per-night cap.</b> Nothing ever raises the values back: the pack has no drift rule on the three new
/// dimensions, no counter gives any of the nine movements back (unlike the refusal wear, which decays x0.85 a beat), and
/// the two older rules that do touch <c>boundaryFirmness</c> (-1/hour) and <c>conscience</c> (-0.5/hour) move them only
/// FURTHER down, only while evidence is recent — they reinforce the transformation, they never reverse it. What keeps a
/// single night from doing the whole transformation is <see cref="MaxMovesPerDay"/>: at most three good encounters per
/// clock day (<c>world.clock.day</c>, the same elapsed-day number the CEL reads) move her, and no single dimension moves
/// by more than <see cref="MaxDeltaPerNight"/> in that day. Repeated good nights therefore CONVERGE: the values step
/// towards their floors/ceilings by at most 12 points a night and clamp there — she can be at the floor in eight nights,
/// never at it because of one.
/// </para>
/// <para>
/// <b>The man is not her husband.</b> The model's wife component is "receptivity + a skilled lover": it is the other man
/// who rewrites her, and a good finish with her husband is not the awakening. The pass excludes the husband when the
/// session knows him (a beat that binds him, or the committed couple); with no husband in the session there is nothing to
/// exclude and the encounter counts.
/// </para>
/// </summary>
public static class AwakeningDrift
{
    /// <summary>The Backstory fact the pass writes: the permanent move, its trigger, its day and how many it is that day.</summary>
    public const string FactType = "awakening-drift";

    /// <summary>The her-side finish fact type the trigger reads.</summary>
    public const string FinishFactType = "finish";

    /// <summary>The mutual-pleasure fact type the trigger reads. `stag.after` writes it for the husband; this reads the lover's.</summary>
    public const string SharedPleasureFactType = "shared-pleasure";

    /// <summary>The trigger names the journal prints.</summary>
    public const string TriggerHerFinish = "her-finish";

    /// <summary>The trigger names the journal prints.</summary>
    public const string TriggerSharedPleasure = "shared-pleasure";

    /// <summary>The intensity at or above which a landed finish rewrites her (the `strong` tier's band value).</summary>
    public const decimal GoodFinishIntensity = 70m;

    /// <summary>How many good encounters can move her in one clock day. The cap, not a decay.</summary>
    public const int MaxMovesPerDay = 3;

    /// <summary>The largest movement any one dimension can receive from one application (the table's biggest delta).</summary>
    public const decimal MaxDeltaPerNight = 4m;

    /// <summary>The most a dimension can travel in one clock day: three applications of the biggest delta.</summary>
    public const decimal MaxMovePerDay = MaxMovesPerDay * MaxDeltaPerNight;

    /// <summary>The engine's elapsed-day number, the same expression <c>world.clock.day</c> evaluates.</summary>
    public const int MinutesPerDay = 1440;

    /// <summary>The reason a good encounter was read but did not move her: the night's cap was spent.</summary>
    public const string CapReason = "cap:day";

    // The exact deltas, one table. The order is the table's order and the order the journal prints.
    public const decimal StandardsDelta = -4m;
    public const decimal BoundaryFirmnessDelta = -4m;
    public const decimal ConscienceDelta = -3m;
    public const decimal GuiltPronenessDelta = -3m;
    public const decimal RiskToleranceDelta = 3m;
    public const decimal NeedSexualDelta = 4m;
    public const decimal NeedClimaxDelta = 4m;
    public const decimal NeedToGiveDelta = 4m;
    public const decimal NeedNoveltyDelta = 3m;
    public const decimal ExhibitionismDelta = 2m;

    /// <summary>
    /// The nine movements (ten dimension writes: conscience and guiltProneness move together as the model's one pair).
    /// The list is the report, the tests and the journal's source, so a delta cannot be stated twice.
    /// </summary>
    public static readonly IReadOnlyList<(string Dimension, decimal Delta)> Deltas =
    [
        ("disposition.standards", StandardsDelta),
        ("disposition.boundaryFirmness", BoundaryFirmnessDelta),
        ("disposition.conscience", ConscienceDelta),
        ("disposition.guiltProneness", GuiltPronenessDelta),
        ("disposition.riskTolerance", RiskToleranceDelta),
        ("need.sexual", NeedSexualDelta),
        ("need.climax", NeedClimaxDelta),
        ("need.toGive", NeedToGiveDelta),
        ("need.novelty", NeedNoveltyDelta),
        ("disposition.exhibitionism", ExhibitionismDelta),
    ];

    /// <summary>The three new dimensions the drift owns, for the report: standards/climax/toGive are read by the acts.</summary>
    public static readonly IReadOnlyList<string> NewDimensions =
        ["disposition.standards", "need.climax", "need.toGive"];

    /// <summary>The clock day an elapsed-minute number falls in (the one definition of <c>world.clock.day</c>).</summary>
    public static int DayOf(int clockMinute) => clockMinute / MinutesPerDay;

    /// <summary>The complete delta a single application applies, as the table above.</summary>
    public static decimal DeltaFor(string dimension)
    {
        foreach (var (path, delta) in Deltas)
        {
            if (string.Equals(path, dimension, StringComparison.Ordinal))
            {
                return delta;
            }
        }

        throw new DramaConfigurationException("DRAMA-CFG-002", $"AwakeningDrift has no delta for '{dimension}'.");
    }

    /// <summary>True when a fact of the given type, about this wife, is a good encounter worth the transformation.</summary>
    /// <param name="fact">The committed fact.</param>
    /// <param name="wifeId">The wife the night is about.</param>
    /// <param name="husbandId">Her husband, or null when the session has none.</param>
    /// <param name="trigger">Which trigger matched.</param>
    /// <param name="manId">The man she was with.</param>
    /// <param name="intensity">Her finish's intensity (0 for a shared-pleasure fact).</param>
    public static bool TryGoodEncounter(
        Fact fact,
        string wifeId,
        string? husbandId,
        out string trigger,
        out string manId,
        out decimal intensity)
    {
        ArgumentNullException.ThrowIfNull(fact);
        trigger = string.Empty;
        manId = string.Empty;
        intensity = 0m;

        if (string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal))
        {
            // Her finish only (`a` is the finisher): a partner's finish is not the encounter that rewrites her, and the
            // intensity is the one the her-side variant decided.
            if (!fact.Args.TryGetValue("a", out var finisher) || finisher is not string finishedBy
                || !string.Equals(finishedBy, wifeId, StringComparison.Ordinal))
            {
                return false;
            }

            if (!fact.Args.TryGetValue("intensity", out var raw) || raw is not decimal value || value < GoodFinishIntensity)
            {
                return false;
            }

            if (!fact.Args.TryGetValue("b", out var partner) || partner is not string man)
            {
                return false;
            }

            if (husbandId is not null && string.Equals(man, husbandId, StringComparison.Ordinal))
            {
                return false;
            }

            trigger = TriggerHerFinish;
            manId = man;
            intensity = value;
            return true;
        }

        if (!string.Equals(fact.FactTypeId, SharedPleasureFactType, StringComparison.Ordinal))
        {
            return false;
        }

        // Shared pleasure counts with her as either side; the partner is the other argument. The husband check is the
        // same one: the stag after's shared pleasure is between her and her husband, not the lover who rewrites her.
        var aIsWife = fact.Args.TryGetValue("a", out var aValue) && aValue is string aText
            && string.Equals(aText, wifeId, StringComparison.Ordinal);
        var bIsWife = fact.Args.TryGetValue("b", out var bValue) && bValue is string bText
            && string.Equals(bText, wifeId, StringComparison.Ordinal);
        if (aIsWife == bIsWife)
        {
            return false;
        }

        var partnerKey = aIsWife ? "b" : "a";
        if (!fact.Args.TryGetValue(partnerKey, out var other) || other is not string partnerId)
        {
            return false;
        }

        if (husbandId is not null && string.Equals(partnerId, husbandId, StringComparison.Ordinal))
        {
            return false;
        }

        trigger = TriggerSharedPleasure;
        manId = partnerId;
        intensity = 0m;
        return true;
    }

    /// <summary>
    /// The commit-stage application. Returns null when the beat is not a good encounter for the wife. When it is, returns
    /// the dimension updates and the one Backstory fact, or an unapplied reading when the night's cap is spent (the
    /// journal still records that a good encounter happened and was capped).
    /// </summary>
    public static (AwakeningReading Reading, IReadOnlyList<DimensionUpdate> Updates, IReadOnlyList<Fact> Facts)? Apply(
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

        var wifeId = Bound(plan, "wife");
        if (wifeId is null || !state.Agents.TryGetValue(wifeId, out var wife))
        {
            return null;
        }

        var husbandId = Bound(plan, "husband");
        if (husbandId is null)
        {
            husbandId = SessionHusbandOf(state, wifeId);
        }

        Fact? encounter = null;
        var trigger = string.Empty;
        var manId = string.Empty;
        var intensity = 0m;
        foreach (var fact in newFacts)
        {
            if (TryGoodEncounter(fact, wifeId, husbandId, out trigger, out manId, out intensity))
            {
                encounter = fact;
                break;
            }
        }

        if (encounter is null)
        {
            return null;
        }

        var day = DayOf(clockMinute);
        var prior = CountMoves(state.Facts, wifeId, day);
        var scene = SceneOf(encounter);

        if (prior >= MaxMovesPerDay)
        {
            return (
                new AwakeningReading(wifeId, manId, trigger, intensity, day, prior, Applied: false, CapReason, []),
                [],
                []);
        }

        var updates = new List<DimensionUpdate>(Deltas.Count);
        var moves = new List<AwakeningMove>(Deltas.Count);
        foreach (var (dimension, delta) in Deltas)
        {
            var before = Dim(wife, dimension);
            var spec = DimensionRegistry.ResolveNumericSpec("agent", dimension.Split('.'));
            if (spec is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"awakening drift writes 'agent.{dimension}', which is not a writable agent dimension.");
            }

            var after = Clamp(before + delta, spec.Min, spec.Max);
            if (after == before)
            {
                continue;
            }

            updates.Add(new DimensionUpdate("agent." + wifeId + "." + dimension, before, after));
            moves.Add(new AwakeningMove(dimension, before, after));
        }

        var driftFact = new Fact(
            nextFactId(),
            FactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wifeId,
                ["b"] = manId,
                ["trigger"] = trigger,
                ["intensity"] = intensity,
                ["day"] = (decimal)day,
                ["scene"] = (decimal)scene,
                ["ordinal"] = (decimal)(prior + 1),
            },
            StateCommitter.Provenance,
            // Engine bookkeeping: the transformation is a change in her, not an event anyone perceives in prose. The acts
            // and the report read it; the scene writer must never be handed a line about it.
            FactChannels.Backstory,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);

        return (
            new AwakeningReading(wifeId, manId, trigger, intensity, day, prior, Applied: true, "applied", moves),
            updates,
            [driftFact]);
    }

    /// <summary>The one-line form the commit journal prints.</summary>
    public static string Detail(AwakeningReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (!reading.Applied)
        {
            return $"{reading.WifeId}:{reading.Trigger}:{CapReason}:day={reading.Day} "
                + $"n={reading.PriorToday}/{MaxMovesPerDay}";
        }

        var moves = new List<string>(reading.Moves.Count);
        foreach (var move in reading.Moves)
        {
            moves.Add(
                move.Dimension + "=" + move.Before.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                + "->" + move.After.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }

        return $"{reading.WifeId}:{reading.Trigger}:day={reading.Day}:n={reading.PriorToday + 1}/"
            + $"{MaxMovesPerDay}:{string.Join(",", moves)}";
    }

    private static int CountMoves(IReadOnlyList<Fact> facts, string wifeId, int day)
    {
        var count = 0;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var actor)
                || actor is not string actorId
                || !string.Equals(actorId, wifeId, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("day", out var rawDay)
                || rawDay is not decimal factDay
                || factDay != day)
            {
                continue;
            }

            count++;
        }

        return count;
    }

    /// <summary>
    /// The scene the encounter happened in, from the boundary's stamp on the trigger fact. A `shared-pleasure` fact is not
    /// scene-scoped, so the honest answer is 0 ("no scene recorded on the fact") rather than a re-derived number.
    /// </summary>
    private static int SceneOf(Fact fact)
    {
        if (fact.Args.TryGetValue("scene", out var value) && value is decimal scene)
        {
            return (int)scene;
        }

        return 0;
    }

    private static string? Bound(StepPlan plan, string role)
        => plan.RoleBindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId) ? agentId : null;

    /// <summary>
    /// The wife's husband from the committed couples, when the beat did not bind him. A beat between her and another man
    /// binds only `wife` and `other`, and the husband exclusion needs his identity even then.
    /// </summary>
    private static string? SessionHusbandOf(DramaState state, string wifeId)
    {
        foreach (var pair in state.Couples)
        {
            var couple = pair.Value;
            if (string.Equals(couple.A, wifeId, StringComparison.Ordinal))
            {
                return couple.B;
            }

            if (string.Equals(couple.B, wifeId, StringComparison.Ordinal))
            {
                return couple.A;
            }
        }

        return null;
    }

    private static decimal Dim(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"agent '{agent.AgentId}' has no dimension '{dimension}', which the awakening drift writes. Genesis seeds every "
            + "one of the nine movements (the three new readings from the wife presets, the six existing numbers from the "
            + "presets and the dimension defaults); a state missing one was built by a caller that bypassed the seed.");
    }

    private static decimal Clamp(decimal value, decimal min, decimal max)
    {
        if (value < min)
        {
            return min;
        }

        return value > max ? max : value;
    }
}
