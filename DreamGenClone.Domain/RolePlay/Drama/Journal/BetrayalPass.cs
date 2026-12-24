using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// THE CHEATING GRADIENT at the commit boundary (2026-11-23): the ONE writer of the per-act betrayal record, her
/// self-justification, the guilt the act lands, and the weight the disclosure facts carry.
/// <para>
/// <b>What it does, in order.</b> For a beat whose payload declares <see cref="Storylet.BetrayalGravity"/> and whose
/// effects actually committed an intimate act (the rung LANDED, not a refused crossing):
/// <list type="number">
/// <item>writes <c>betrayal-act{a, b, what, gravity, band}</c> - the journaled record of the act and how much of a
/// betrayal it was (the band is derived from the weight, see <see cref="BetrayalGravity.Band"/>);</item>
/// <item>raises <c>agent(wife).betrayalGravity</c> to the highest weight so far (a monotonic memory: a handjob after
/// intercourse does not lower it) and journals that dimension update;</item>
/// <item>lands the act's guilt (<see cref="BetrayalGravity.GuiltDue"/>, weight / 8) for an act at or above the sex
/// threshold - and for an act BELOW it, writes the <c>self-justified</c> fact and lands only
/// <see cref="BetrayalGravity.JustifiedGuiltShare"/> of the guilt (a quarter), spending
/// <see cref="BetrayalGravity.JustifiedConsciencePenalty"/> of her conscience. The justification is therefore not a
/// label: it is the mechanism that damps the guilt and the conscience for that scene, and it is UNAVAILABLE above the
/// threshold;</item>
/// <item>stamps every disclosure fact this step committed (<c>confessed</c>, <c>discovered</c>, <c>evidence-found</c>) with
/// the gravity and with the act in words, so a confession/discovery about a blowjob records a blowjob's weight and not
/// the binary "cheated".</item>
/// </list>
/// </para>
/// <para>
/// <b>Deterministic and journaled.</b> Every value is a function of the payload, the plan and the pre-step state - no
/// draw, no clock read beyond the plan's own, no re-derivation from the prose. The facts and the dimension updates leave
/// through the normal commit delta, so the journal (and a replay from it) reads exactly what the step wrote.
/// </para>
/// </summary>
public static class BetrayalPass
{
    /// <summary>The fact types whose presence proves the beat's act actually happened (a refused rung writes none).</summary>
    private static readonly IReadOnlySet<string> LandedActFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        SceneBoundary.IntimacyStepFactType,
        SceneBoundary.FinishFactType,
        "group-act",
        "collection-step",
        "kept-apart",
        "found-out",
        "favourite",
        "near-meet",
        "played",
    };

    /// <summary>
    /// The disclosure fact types the pass stamps with the gravity. They are the facts that say a knowledge of the affair
    /// moved - her confession, his discovery, the evidence he found - and each of them reads differently over a handjob
    /// than over intercourse.
    /// </summary>
    private static readonly IReadOnlySet<string> DisclosureFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "confessed",
        "discovered",
        "evidence-found",
    };

    private const string GravityArgument = "gravity";
    private const string WhatArgument = "what";
    private const string BandArgument = "band";
    private const string WifeArgument = "a";
    private const string PartnerArgument = "b";
    private const string FactChannel = "Private";
    private const string Provenance = "Engine";

    /// <summary>
    /// Runs the pass over one step. Returns <c>null</c> when it changed nothing (an ordinary beat, a refused crossing, or
    /// a disclosure on a night with no betrayal yet), so a caller that does not run the scale commits byte-identically.
    /// </summary>
    public static BetrayalResult? Apply(
        DramaState state,
        Storylet storylet,
        StepPlan plan,
        IReadOnlyList<Fact> stepFacts,
        Func<string> nextFactId,
        IReadOnlyList<StoryletEntry>? storylets = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var wife = RoleBinding(plan, DramaRoles.Wife);
        if (wife is null)
        {
            return null;
        }

        var other = DramaRoles.OtherBinding(plan.RoleBindings);
        var updates = new List<DimensionUpdate>();
        var facts = new List<Fact>();
        var rewritten = new List<Fact>(stepFacts.Count);

        var gravity = 0;
        string? recordedWhat = null;
        if (storylet.BetrayalGravity is int declared && declared > 0 && ActLanded(stepFacts, wife))
        {
            if (string.IsNullOrWhiteSpace(storylet.BetrayalWhat))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{plan.StoryletId}' declares betrayalGravity but has no betrayalWhat.");
            }

            // THE GRADIENT NEVER GOES BACKWARDS IN A SCENE (D-046/D-051, 2026-11-25). The weight recorded for a beat was
            // the weight the STORYLET declares, so a night whose page ran 40 -> 35 -> 30 recorded three descending acts
            // even though nothing on the page had un-happened: session 12caf9d3 wrote `betrayal-act{gravity: 40}` and then
            // 35 and then 30 on consecutive beats. The act that has already happened in this scene is the floor: a later
            // beat of the same scene may raise the recorded weight but it may not lower it. Across a scene boundary the
            // run restarts, which is the one place the plan allows the number to fall.
            var sceneHigh = OpenSceneHigh(state, wife);
            var staged = StagedAct(stepFacts, storylets, wife);
            var what = storylet.BetrayalWhat;
            var floor = sceneHigh;
            if (staged is not null && (floor is null || staged.Gravity > floor.Gravity))
            {
                floor = staged;
            }

            if (floor is not null && floor.Gravity > declared)
            {
                gravity = floor.Gravity;
                // The record must name the act the higher weight belongs to, or the journal would say "a kiss" next to a
                // handjob's weight. The scene's own words are the ones that go with its weight.
                what = floor.What;
            }
            else
            {
                gravity = declared;
            }

            if (string.IsNullOrWhiteSpace(what))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"The open-scene betrayal floor for '{wife}' at gravity {gravity} has no act words (what).");
            }

            recordedWhat = what;
            var actArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [WifeArgument] = wife,
                [WhatArgument] = what,
                [GravityArgument] = (decimal)gravity,
                [BandArgument] = BetrayalGravity.Band(gravity),
            };
            if (other is not null)
            {
                actArgs[PartnerArgument] = other.Value.Value;
            }

            facts.Add(NewFact(nextFactId(), BetrayalGravity.ActFactType, actArgs, plan));

            var dimensionPath = "agent." + wife + "." + BetrayalGravity.AgentDimension;
            var before = AgentDimension(state, wife, BetrayalGravity.AgentDimension);
            var after = before;
            if ((decimal)gravity > before)
            {
                after = gravity;
                updates.Add(new DimensionUpdate(dimensionPath, before, after));
            }

            // The guilt the act lands: full above the threshold, a quarter below it (the justification absorbs the rest)
            // plus one point of conscience. The two are the operator's "dampens guilt and conscience for that scene",
            // written as numbers rather than as a label.
            var guiltPath = "agent." + wife + ".affect.guilt";
            var guiltBefore = AgentDimension(state, wife, "affect.guilt");
            var guiltAfter = Bound(guiltPath, guiltBefore + BetrayalGravity.LandedGuilt(gravity));
            if (guiltAfter != guiltBefore)
            {
                updates.Add(new DimensionUpdate(guiltPath, guiltBefore, guiltAfter));
            }

            if (BetrayalGravity.JustificationAvailable(gravity))
            {
                var consciencePath = "agent." + wife + ".disposition.conscience";
                var conscienceBefore = AgentDimension(state, wife, "disposition.conscience");
                var conscienceAfter = Bound(consciencePath, conscienceBefore - BetrayalGravity.JustifiedConsciencePenalty);
                if (conscienceAfter != conscienceBefore)
                {
                    updates.Add(new DimensionUpdate(consciencePath, conscienceBefore, conscienceAfter));
                }

                var justifiedArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    [WifeArgument] = wife,
                    [WhatArgument] = what,
                    [GravityArgument] = (decimal)gravity,
                    [BandArgument] = BetrayalGravity.Band(gravity),
                };
                if (other is not null)
                {
                    justifiedArgs[PartnerArgument] = other.Value.Value;
                }

                facts.Add(NewFact(nextFactId(), BetrayalGravity.JustifiedFactType, justifiedArgs, plan));
            }

            foreach (var fact in stepFacts)
            {
                rewritten.Add(Stamp(fact, gravity, what, wife));
            }
        }
        else
        {
            // No act on this beat, but a disclosure on a night that already has a weight: the confession/discovery still
            // names the real act. The dimension is the monotonically highest weight, so it is the right reading here.
            var carried = BetrayalHistory.GravityOf(state, wife);
            if (carried <= 0)
            {
                return null;
            }

            var carriedWhat = BetrayalHistory.WhatOf(state, wife);
            var changed = false;
            foreach (var fact in stepFacts)
            {
                var stamped = Stamp(fact, carried, carriedWhat, wife);
                changed = changed || !ReferenceEquals(stamped, fact);
                rewritten.Add(stamped);
            }

            if (!changed)
            {
                return null;
            }

            return new BetrayalResult(
                [],
                rewritten,
                [],
                $"disclosure:gravity={carried}:band={BetrayalGravity.Band(carried)}");
        }

        var detail = $"act:{recordedWhat}:gravity={gravity}"
            + $":band={BetrayalGravity.Band(gravity)}"
            + $":guilt+{BetrayalGravity.LandedGuilt(gravity).ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            + (BetrayalGravity.JustificationAvailable(gravity) ? ":self-justified" : ":no-justification");
        return new BetrayalResult(facts, rewritten, updates, detail);
    }

    /// <summary>
    /// THE ACT THE PAGE STAGED (D-046, 2026-11-28): the strongest <c>intimacy-step</c> the step committed, resolved to the
    /// ladder storylet that owns that rung, so the recorded weight is the one the act IS and not merely the one the beat
    /// declared. A ladder storylet id is <c>ladder.&lt;code&gt;</c> and every rung authors its own weight, so the mapping is
    /// content, never a table in code.
    /// <para>
    /// It adds nothing when the writer is bound: a prose rung that outruns the plan is now refused by the repair pass
    /// (D-001) and discarded, so the committed code is the beat own. It matters for the beats whose page legitimately
    /// stages a DEEPER act than the storylet names - a finish that lands on a beat whose declared weight is lower, or a
    /// group act that is heavier than its slot - where the journaled record must describe what happened, not what was
    /// planned.
    /// </para>
    /// </summary>
    public static BetrayalRecord? StagedAct(
        IReadOnlyList<Fact> stepFacts,
        IReadOnlyList<StoryletEntry>? storylets,
        string wifeId)
    {
        ArgumentNullException.ThrowIfNull(stepFacts);
        if (storylets is null || storylets.Count == 0 || string.IsNullOrWhiteSpace(wifeId))
        {
            return null;
        }

        var high = 0;
        var what = string.Empty;
        foreach (var fact in stepFacts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !NamesWife(fact, wifeId)
                || !fact.Args.TryGetValue("code", out var raw)
                || raw is not string code
                || string.IsNullOrWhiteSpace(code))
            {
                continue;
            }

            var ladderId = LadderPrefix + code;
            StoryletEntry? entry = null;
            foreach (var candidate in storylets)
            {
                if (string.Equals(candidate.Id, ladderId, StringComparison.Ordinal))
                {
                    entry = candidate;
                    break;
                }
            }

            if (entry?.Payload.BetrayalGravity is not int weight || weight <= high)
            {
                continue;
            }

            high = weight;
            if (string.IsNullOrWhiteSpace(entry.Payload.BetrayalWhat))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Staged storylet '{entry.Id}' declares betrayalGravity but has no betrayalWhat.");
            }

            what = entry.Payload.BetrayalWhat;
        }

        return high <= 0 ? null : new BetrayalRecord(high, what);
    }

    /// <summary>The id prefix the ladder family uses (<c>ladder.2b</c>).</summary>
    private const string LadderPrefix = "ladder.";

    /// <summary>
    /// The highest betrayal weight already recorded in the OPEN scene — the floor the next beat of that scene may not go
    /// below — with the act's words, or null when this scene has recorded nothing yet.
    /// <para>
    /// The walk is BACKWARDS from the newest fact and stops at the first scene boundary in either direction: a
    /// <c>scene-close</c> means the run being read has ended, a <c>scene-open</c> means we have reached this scene's
    /// beginning. Only <c>betrayal-act</c> facts naming the wife are read, so a scene between her and anyone else still
    /// counts: what she has done in this scene is what she cannot un-do.
    /// </para>
    /// </summary>
    public static BetrayalRecord? OpenSceneHigh(DramaState state, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (string.IsNullOrWhiteSpace(wifeId))
        {
            return null;
        }

        var high = 0;
        var what = string.Empty;
        for (var index = state.Facts.Count - 1; index >= 0; index--)
        {
            var fact = state.Facts[index];
            if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                break;
            }

            if (!string.Equals(fact.FactTypeId, BetrayalGravity.ActFactType, StringComparison.Ordinal)
                || !NamesWife(fact, wifeId))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(GravityArgument, out var weight) || !TryDecimal(weight, out var value))
            {
                continue;
            }

            var gravity = (int)value;
            if (gravity > high)
            {
                high = gravity;
                what = fact.Args.TryGetValue(WhatArgument, out var words) && words is string text ? text : string.Empty;
            }
        }

        return high <= 0 ? null : new BetrayalRecord(high, what);
    }

    /// <summary>
    /// The numeric reading of a journaled argument, or false when it is not a number. Domain Drama is pure (NS-7): the
    /// journaled union is <c>string | number</c> and the runtime's number is a <see cref="decimal"/>, so this reads the
    /// integer and decimal forms only; a binary floating-point value is not one of them and the purity check refuses it.
    /// </summary>
    private static bool TryDecimal(object value, out decimal number)
    {
        switch (value)
        {
            case decimal dec:
                number = dec;
                return true;
            case int integer:
                number = integer;
                return true;
            case long wide:
                number = wide;
                return true;
            default:
                number = 0m;
                return false;
        }
    }

    /// <summary>
    /// True when the step committed an act of the beat's own pair. A refused ladder crossing writes
    /// <c>intimacy-attempt</c>, which is not evidence of an act; a landed rung writes <c>intimacy-step</c>; a finish writes
    /// <c>finish</c>; the group and collection acts write their own record fact.
    /// </summary>
    private static bool ActLanded(IReadOnlyList<Fact> stepFacts, string wife)
    {
        foreach (var fact in stepFacts)
        {
            if (!LandedActFactTypes.Contains(fact.FactTypeId))
            {
                continue;
            }

            if (NamesWife(fact, wife))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when the fact names the wife in either argument (a finish's finisher may be her or him).</summary>
    private static bool NamesWife(Fact fact, string wife)
    {
        if (fact.Args.TryGetValue(WifeArgument, out var a) && a is string first && string.Equals(first, wife, StringComparison.Ordinal))
        {
            return true;
        }

        if (fact.Args.TryGetValue(PartnerArgument, out var b) && b is string second && string.Equals(second, wife, StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// A disclosure fact with the gravity and act words added. Any other fact (and a disclosure that names nobody or has
    /// no weight to carry) is returned unchanged - reference equality is the caller's "nothing changed" signal.
    /// </summary>
    private static Fact Stamp(Fact fact, int gravity, string what, string wife)
    {
        if (gravity <= 0
            || !DisclosureFactTypes.Contains(fact.FactTypeId)
            || !NamesWife(fact, wife))
        {
            return fact;
        }

        // A disclosure that already carries the whole record is left alone. Content may author the gravity itself (the
        // confession does, reading `agent(wife).betrayalGravity`); the pass adds the band and the act words, which CEL
        // cannot derive, and corrects the weight to the journaled dimension so the two records cannot disagree.
        var hasBand = fact.Args.ContainsKey(BandArgument);
        var hasWhat = fact.Args.ContainsKey(WhatArgument);
        if (hasBand && hasWhat)
        {
            return fact;
        }

        var args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
        {
            [GravityArgument] = (decimal)gravity,
            [BandArgument] = BetrayalGravity.Band(gravity),
        };
        if (!string.IsNullOrWhiteSpace(what))
        {
            args[WhatArgument] = what;
        }

        return fact with { Args = args };
    }

    private static Fact NewFact(string factId, string factTypeId, SortedDictionary<string, object> args, StepPlan plan)
        => new(
            factId,
            factTypeId,
            args,
            Provenance,
            FactChannel,
            true,
            plan.ClockEnd,
            plan.StepIndex,
            false,
            null,
            null);

    private static string? RoleBinding(StepPlan plan, string role)
        => plan.RoleBindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId) ? agentId : null;

    private static decimal AgentDimension(DramaState state, string agentId, string dimension)
    {
        if (!state.Agents.TryGetValue(agentId, out var agent))
        {
            return 0m;
        }

        if (!agent.Dims.TryGetValue(dimension, out var value))
        {
            return 0m;
        }

        return value;
    }

    /// <summary>Rounds to the registry precision and clamps at the registry bounds (DATA-MODEL 3.2).</summary>
    private static decimal Bound(string path, decimal raw)
    {
        var spec = DeltaPaths.Spec(DeltaPaths.Parse(path));
        var rounded = decimal.Round(raw, spec.Precision, MidpointRounding.AwayFromZero);
        if (rounded < spec.Min)
        {
            return spec.Min;
        }

        if (rounded > spec.Max)
        {
            return spec.Max;
        }

        return rounded;
    }
}

/// <summary>
/// One betrayal pass result: the facts to append, the step facts with the disclosure stamp applied, the dimension
/// updates, and the journal detail line.
/// </summary>
public sealed record BetrayalResult(
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<Fact> StepFacts,
    IReadOnlyList<DimensionUpdate> Updates,
    string Detail);
