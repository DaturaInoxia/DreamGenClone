using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>The inputs of the per-beat bookkeeping pass: the post-effects state, the plan that decided the beat, and the storylet.</summary>
public sealed record BeatBookkeepingInput(
    DramaState State,
    StepPlan Plan,
    StoryletEntry Storylet,
    IReadOnlyList<string>? WithheldOutcomeCheckIds = null);

/// <summary>
/// What the beat bookkeeping pass did, as values a journal or a test can read. <see cref="RefusedCheckId"/> names the
/// crossing check that refused (null when the beat refused nothing); the four "after" values are the pair/agent readings
/// the NEXT beat's gate will see.
/// </summary>
public sealed record BeatBookkeepingResult(
    IReadOnlyList<DimensionUpdate> DimensionUpdates,
    bool Refused,
    string? RefusedCheckId,
    decimal WearAfter,
    decimal DeficitAfter,
    bool NeglectAccrued,
    bool HusbandAttended,
    string? WifeId,
    string? HusbandId);

/// <summary>
/// REFUSAL-WEAR &amp; NEGLECT-CRACK (2026-11-22): the per-beat bookkeeping pass the commit stage runs after the beat's
/// effects and presence moves and before the state is built.
/// <para>
/// <b>Why it is engine code and not content.</b> Every rule here is a function of WHAT KIND OF BEAT THIS WAS — a crossing
/// that refused, a beat where the husband was present but not with her — and the same values must hold for the
/// temptation beats, the ladder rungs and the theme beats that offer the same opportunity. Writing them into each
/// storylet's branch would (a) put the same three hooks in ~30 generated payloads, (b) apply the decay only on the beats
/// that happen to author it, and (c) leave the ladder's refused rung (which writes only <c>intimacy-attempt</c>) with no
/// refusal state at all. One pass, one journaled delta, one set of numbers.
/// </para>
/// <para>
/// <b>The three mechanisms.</b>
/// </para>
/// <list type="number">
/// <item>
/// <b>Refusal wear</b> (on the wife-other dyad, <c>dyad.refusalWear</c>, 0-100). <c>+6</c> on every beat whose resolved
/// <c>Crossing</c> check took its non-landing branch; <c>x0.85</c> (floor 0) on every beat that refused nothing. It is
/// the pair's state, symmetric, journaled, and the crossing gate adds <c>min(wear / 100 * 0.5, 0.45)</c>.
/// </item>
/// <item>
/// <b>The refusal's cost</b> (on the wife): <c>tension +4</c>, <c>thrill +3</c>, <c>arousal +2</c> on the refusal, and the
/// bump is given back over the following beats. The <b>added</b> amount is what decays — <c>agent.refusalBump</c> stores
/// the sum that was actually added (clamp-aware), <c>x0.85</c> per quiet beat, and the released amount is subtracted from
/// the same three stats in the same 4:3:2 ratio. Her base affect is never eroded: when the bump reaches 0 the three stats
/// are exactly where the refusal found them, plus whatever drift and content did in between.
/// </item>
/// <item>
/// <b>The neglect crack</b> (on the wife, <c>agent.need.attentionDeficit</c>, 0-100). <c>+5</c> and <c>tension +1.5</c>
/// on a beat where she is present and the husband is not attending to her; <c>x0.8</c> (floor 0) on a beat where he is.
/// The deficit is not a disposition and does not touch conscience; the crossing gate adds
/// <c>min(deficit / 100 * 0.2, 0.20)</c>.
/// </item>
/// </list>
/// <para>
/// <b>Which beats count as refusals, exactly.</b> A resolved check counts when ALL of these hold:
/// </para>
/// <list type="bullet">
/// <item>its class is <see cref="OutcomeClass.Crossing"/> (the family whose branch IS "does she cross / allow it");</item>
/// <item>it was not withheld (a branch the extraction did not confirm did not happen: its effects and its facts were
/// withheld, so it is not a refusal in the world);</item>
/// <item>the taken outcome is not the storylet's FIRST outcome — the landing branch by the resolver's own two-outcome
/// rule (<c>CheckResolver</c>: "the first is taken when the draw is below the propensity").</item>
/// </list>
/// <para>
/// That covers, by construction and not by a hand-kept list: <c>wife.keep-distance</c> and
/// <c>wife.keep-distance.witnessed</c> (<c>falls-flat</c>), every crossing ladder rung
/// <c>ladder.1c/2b/2d/3a/3b/5a/5b/8b</c> (<c>resist</c>), and the theme opportunity beats
/// <c>theme.stag-vixen.*</c> / <c>theme.threesome-exclusion.*</c> (<c>falls-flat</c> — the spark's landing branch is what
/// would have staged the wife-other opportunity, so her "no" costs the pair the same thing). It does NOT count a
/// non-landing <c>Disclosure</c>, <c>Perception</c> or <c>Presence</c> check: a failed notice or a step that is not on
/// stage is not a rebuff.
/// </para>
/// <para>
/// <b>Which beats are unattended, exactly.</b> She must be on stage and in a couple. The beat is ATTENDED when the
/// husband is also on stage, the beat binds the <c>husband</c> role to him, and the beat's agenda is one of
/// <see cref="AttentiveAgendas"/> — <c>agenda:couple-time</c> (<c>husband.couple-time</c>, <c>husband.check-in</c>,
/// <c>wife.couple-time</c>), <c>agenda:encourage</c> (<c>husband.encourage</c> and the stag-vixen / threesome-exclusion
/// theme beats, which are conversations WITH her) and <c>agenda:confront</c> (<c>husband.confront</c>). Every other beat
/// she is present for is UNATTENDED, including his <c>agenda:watchful</c> beats (watching the room, the other man, the
/// camera), <c>agenda:socialize</c>, <c>agenda:drink</c>, <c>agenda:games</c>, the <c>agenda:frame</c> phone beat — and
/// his being off stage entirely, which is the operator's "away". A beat where she is off stage changes neither value: the
/// night is not neglecting someone who is not in it.
/// </para>
/// </summary>
public static class BeatBookkeeping
{
    /// <summary>The pair's wear dimension (0-100, symmetric, effect-only).</summary>
    public const string WearDimension = "refusalWear";

    /// <summary>The wife's deficit accumulator (0-100, effect-only).</summary>
    public const string DeficitDimension = "need.attentionDeficit";

    /// <summary>The sum of a refusal's affect bump that has not been given back yet (0-100, effect-only).</summary>
    public const string BumpDimension = "refusalBump";

    /// <summary>Wear added by one refused advance.</summary>
    public const decimal WearPerRefusal = 6m;

    /// <summary>What wear keeps of itself on a beat that refused nothing.</summary>
    public const decimal WearDecay = 0.85m;

    /// <summary>The tension a refusal costs her (the base stat, with the bump tracking the decay).</summary>
    public const decimal TensionPerRefusal = 4m;

    /// <summary>The thrill a refusal costs her.</summary>
    public const decimal ThrillPerRefusal = 3m;

    /// <summary>The arousal a refusal costs her.</summary>
    public const decimal ArousalPerRefusal = 2m;

    /// <summary>What the un-decayed part of the refusal bump keeps per quiet beat.</summary>
    public const decimal BumpDecay = 0.85m;

    /// <summary>Tension a present-but-unattended beat adds to her.</summary>
    public const decimal TensionPerUnattendedBeat = 1.5m;

    /// <summary>Deficit added by one unattended beat.</summary>
    public const decimal DeficitPerUnattendedBeat = 5m;

    /// <summary>What the deficit keeps per attended beat.</summary>
    public const decimal DeficitDecay = 0.8m;

    /// <summary>The role names the pass resolves his and her identity from (the pack's cast roles).</summary>
    public const string WifeRole = "wife";
    public const string HusbandRole = "husband";
    public const string OtherRole = "other";

    /// <summary>
    /// The agendas that count as the husband attending to her: a couple beat, a check-in, an encouragement spoken to
    /// her, a confrontation. Everything else he does is attention elsewhere (see the class documentation).
    /// </summary>
    public static readonly IReadOnlyList<string> AttentiveAgendas = new[]
    {
        "agenda:couple-time", "agenda:encourage", "agenda:confront",
    };

    /// <summary>True when the storylet's tags carry one of <see cref="AttentiveAgendas"/>.</summary>
    public static bool IsAttentiveStorylet(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        foreach (var tag in storylet.Payload.Tags)
        {
            foreach (var agenda in AttentiveAgendas)
            {
                if (string.Equals(tag, agenda, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Resolves the crossing check that refused on this beat, or null when nothing refused. Withheld checks are skipped
    /// (their branch did not commit). The FIRST refusing crossing check wins: the beat is one decision, and the pack's
    /// crossing beats carry exactly one such check.
    /// </summary>
    public static ResolvedCheck? RefusingCheck(
        StoryletEntry storylet,
        IReadOnlyList<ResolvedCheck> checks,
        IReadOnlyList<string>? withheldOutcomeCheckIds)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(checks);

        HashSet<string>? withheld = null;
        if (withheldOutcomeCheckIds is { Count: > 0 })
        {
            withheld = new HashSet<string>(withheldOutcomeCheckIds, StringComparer.Ordinal);
        }

        foreach (var check in checks)
        {
            if (check.Class != OutcomeClass.Crossing)
            {
                continue;
            }

            if (withheld is not null && withheld.Contains(check.CheckId))
            {
                continue;
            }

            // The catalog check the plan resolved, so the landing branch is the storylet's OWN first outcome and not a
            // copy of the resolver's convention.
            StoryletCheck? definition = null;
            foreach (var candidate in storylet.Payload.Checks)
            {
                if (string.Equals(candidate.Id, check.CheckId, StringComparison.Ordinal))
                {
                    definition = candidate;
                    break;
                }
            }

            if (definition is null || definition.Outcomes.Count < 2)
            {
                // A crossing check the storylet does not declare cannot be classified; the resolver already refused to
                // run such a payload (it requires exactly two outcomes), so this is unreachable on a valid pack.
                continue;
            }

            if (!string.Equals(definition.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal))
            {
                return check;
            }
        }

        return null;
    }

    /// <summary>
    /// Runs the pass. Pure: it reads <paramref name="input"/>'s state and plan and returns the dimension updates the
    /// commit stage merges with the beat's own effects. It never mutates the state and never reads a clock.
    /// </summary>
    public static BeatBookkeepingResult Apply(BeatBookkeepingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.State);
        ArgumentNullException.ThrowIfNull(input.Plan);
        ArgumentNullException.ThrowIfNull(input.Storylet);

        var updates = new List<DimensionUpdate>();
        var wifeId = Binding(input.Plan, WifeRole);
        // MULTIPLE OTHER MEN (2026-11-23): the pair the beat staged may be bound to the pool slot `other2`; the pass reads
        // the OTHER MAN the beat actually bound, never a fixed `other` slot that a two-suitor beat may not have filled.
        var otherId = DramaRoles.OtherBinding(input.Plan.RoleBindings)?.Value;
        if (wifeId is null || !input.State.Agents.TryGetValue(wifeId, out var wife))
        {
            // No wife on the page: nothing of hers can be worn down and nobody is being neglected.
            return new BeatBookkeepingResult(updates, false, null, 0m, 0m, false, false, null, null);
        }

        var refused = RefusingCheck(input.Storylet, input.Plan.Checks, input.WithheldOutcomeCheckIds);

        if (refused is not null)
        {
            // --- 1) the pair's wear: +6 on the wife-other dyad ---
            if (otherId is not null
                && input.State.Agents.ContainsKey(otherId)
                && TryFindDyad(input.State, wifeId, otherId, out var wearKey, out var wearDim))
            {
                Add(updates, "dyad." + wearKey + "." + WearDimension, wearDim, WearPerRefusal);
            }

            // --- 2) the refusal's cost on her, tracked so it can be given back ---
            var added = 0m;
            added += Add(updates, "agent." + wifeId + ".affect.tension", Dim(wife, "affect.tension"), TensionPerRefusal);
            added += Add(updates, "agent." + wifeId + ".affect.thrill", Dim(wife, "affect.thrill"), ThrillPerRefusal);
            added += Add(updates, "agent." + wifeId + ".affect.arousal", Dim(wife, "affect.arousal"), ArousalPerRefusal);
            if (added > 0m)
            {
                Add(updates, "agent." + wifeId + "." + BumpDimension, Dim(wife, BumpDimension), added);
            }
        }
        else
        {
            // --- the decay half: a beat that refused nothing gives the night back ---
            DecayWear(input.State, updates);
            ReleaseBump(wifeId, wife, updates);
        }

        // --- 3) the neglect crack: independent of whether anything was refused ---
        var neglect = Neglect(input, wifeId, updates);

        return new BeatBookkeepingResult(
            updates,
            refused is not null,
            refused?.CheckId,
            WearAfter(input.State, updates, wifeId, otherId),
            neglect.DeficitAfter,
            neglect.Accrued,
            neglect.Attended,
            wifeId,
            neglect.HusbandId);
    }

    /// <summary>The wife-other wear as it will be after this beat: the pass's own update first, the committed value otherwise.</summary>
    private static decimal WearAfter(DramaState state, IReadOnlyList<DimensionUpdate> updates, string wifeId, string? otherId)
    {
        if (otherId is null || !state.Agents.ContainsKey(otherId) || !TryFindDyad(state, wifeId, otherId, out var key, out var value))
        {
            return 0m;
        }

        var path = "dyad." + key + "." + WearDimension;
        foreach (var update in updates)
        {
            if (string.Equals(update.Path, path, StringComparison.Ordinal))
            {
                return update.After;
            }
        }

        return value;
    }

    /// <summary>One decimal addition against a registry path: rounds, clamps at the registry bounds, and returns the value actually added.</summary>
    private static decimal Add(List<DimensionUpdate> updates, string path, decimal before, decimal delta)
    {
        var after = Bound(path, before + delta);
        if (after == before)
        {
            return 0m;
        }

        updates.Add(new DimensionUpdate(path, before, after));
        return after - before;
    }

    /// <summary>One explicit target value against a registry path, emitted only when it changes the value.</summary>
    private static decimal Set(List<DimensionUpdate> updates, string path, decimal before, decimal target)
    {
        var after = Bound(path, target);
        if (after != before)
        {
            updates.Add(new DimensionUpdate(path, before, after));
        }

        return after;
    }

    /// <summary>One decimal subtraction that reports how much was ACTUALLY given back (the stat may floor at 0 first).</summary>
    private static decimal Subtract(List<DimensionUpdate> updates, string path, decimal before, decimal delta)
    {
        var after = Bound(path, before - delta);
        if (after == before)
        {
            return 0m;
        }

        updates.Add(new DimensionUpdate(path, before, after));
        return before - after;
    }

    /// <summary>
    /// Gives the outstanding refusal bump back to the three stats it was taken from and shrinks it.
    /// <para>
    /// <b>Why the release is computed from the bump, not as a percentage of it.</b> The bump is the SUM that was added on
    /// the refusal (+4 tension, +3 thrill, +2 arousal); the part still outstanding is therefore bump x 4/9, x 3/9 and
    /// x 2/9. The decrement of one stat is the CHANGE of its own outstanding part across the decay, which telescopes: over
    /// the whole decay each stat is given back exactly the part it was given at the refusal — her base affect ends where it
    /// started, not 0.04 off it. Releasing a rounded percentage and splitting it by ratio does not telescope and leaves a
    /// residue of a few hundredths per stat per night.
    /// </para>
    /// <para>
    /// The bump decays x0.85 with the same truncation the wear uses, so a bump of a hundredth reaches zero instead of
    /// oscillating on the rounding grid. A refusal that was partly clamped at a stat's ceiling stores only what was
    /// actually added; the 4:3:2 split of that total is then an approximation (bounded by half a point), which is the one
    /// case where the restoration can differ from the addition, and it can only under-return.
    /// </para>
    /// </summary>
    private static void ReleaseBump(string wifeId, AgentRuntime wife, List<DimensionUpdate> updates)
    {
        var bump = Dim(wife, BumpDimension);
        if (bump <= 0m)
        {
            return;
        }

        var next = decimal.Round(bump * BumpDecay, 2, MidpointRounding.ToZero);
        if (next >= bump)
        {
            next = 0m;
        }

        var tensionShare = Share(bump, TensionPerRefusal) - Share(next, TensionPerRefusal);
        var thrillShare = Share(bump, ThrillPerRefusal) - Share(next, ThrillPerRefusal);
        var arousalShare = (bump - Share(bump, TensionPerRefusal) - Share(bump, ThrillPerRefusal))
            - (next - Share(next, TensionPerRefusal) - Share(next, ThrillPerRefusal));

        Subtract(updates, "agent." + wifeId + ".affect.tension", Dim(wife, "affect.tension"), tensionShare);
        Subtract(updates, "agent." + wifeId + ".affect.thrill", Dim(wife, "affect.thrill"), thrillShare);
        Subtract(updates, "agent." + wifeId + ".affect.arousal", Dim(wife, "affect.arousal"), arousalShare);

        Set(updates, "agent." + wifeId + "." + BumpDimension, bump, next);
    }

    /// <summary>One stat's share of the outstanding bump: the sum was added in a 4:3:2 ratio.</summary>
    private static decimal Share(decimal bump, decimal weight)
        => decimal.Round(
            bump * (weight / (TensionPerRefusal + ThrillPerRefusal + ArousalPerRefusal)),
            2,
            MidpointRounding.AwayFromZero);

    /// <summary>
    /// Multiplies every dyad's wear by <see cref="WearDecay"/> and floors it at 0. The rounding is TRUNCATION on purpose:
    /// with round-half-away, a wear of 0.01 would decay to 0.0085 and round back to 0.01, so the value could never reach
    /// the floor the operator asked for and the gate would stay open forever on a hundredth of a point.
    /// </summary>
    private static void DecayWear(DramaState state, List<DimensionUpdate> updates)
    {
        foreach (var pair in state.Dyads)
        {
            if (!pair.Value.Dims.TryGetValue(WearDimension, out var wear) || wear <= 0m)
            {
                continue;
            }

            var decayed = decimal.Round(wear * WearDecay, 2, MidpointRounding.ToZero);
            if (decayed < wear)
            {
                Set(updates, "dyad." + pair.Key + "." + WearDimension, wear, decayed);
            }
        }
    }

    private sealed record NeglectOutcome(decimal DeficitAfter, bool Accrued, bool Attended, string? HusbandId);

    /// <summary>Accrues or decays the wife's attention deficit for this beat (see the class documentation).</summary>
    private static NeglectOutcome Neglect(BeatBookkeepingInput input, string wifeId, List<DimensionUpdate> updates)
    {
        var state = input.State;
        var wife = state.Agents[wifeId];
        var existing = Dim(wife, DeficitDimension);
        if (wife.LocationId is null)
        {
            return new NeglectOutcome(existing, false, false, null);
        }

        var husbandId = SpouseOf(state, wifeId);
        if (husbandId is null || !state.Agents.TryGetValue(husbandId, out var husband))
        {
            return new NeglectOutcome(existing, false, false, null);
        }

        var bindsHusband = Binding(input.Plan, HusbandRole);
        var attended = IsAttentiveStorylet(input.Storylet)
            && husband.LocationId is not null
            && bindsHusband is not null
            && string.Equals(bindsHusband, husbandId, StringComparison.Ordinal);

        if (attended)
        {
            // x0.8, truncated for the same reason the wear decay is (a deficit of 0.01 must be able to reach 0).
            var decayed = decimal.Round(existing * DeficitDecay, 2, MidpointRounding.ToZero);
            var after = decayed < existing
                ? Set(updates, "agent." + wifeId + "." + DeficitDimension, existing, decayed)
                : existing;
            return new NeglectOutcome(after, false, true, husbandId);
        }

        var deficit = Add(updates, "agent." + wifeId + "." + DeficitDimension, existing, DeficitPerUnattendedBeat);
        if (deficit > 0m)
        {
            // The cost of being present and not attended to: tension, not conscience. The operator's ruling — the
            // deficit must not permanently change her conscience — is carried by NOT writing it, not by decaying it.
            Add(updates, "agent." + wifeId + ".affect.tension", Dim(wife, "affect.tension"), TensionPerUnattendedBeat);
        }

        return new NeglectOutcome(deficit, deficit > 0m, false, husbandId);
    }

    /// <summary>The spouse of an agent from the committed couples, or null when the agent is in no couple.</summary>
    private static string? SpouseOf(DramaState state, string agentId)
    {
        foreach (var pair in state.Couples)
        {
            var couple = pair.Value;
            if (string.Equals(couple.A, agentId, StringComparison.Ordinal))
            {
                return couple.B;
            }

            if (string.Equals(couple.B, agentId, StringComparison.Ordinal))
            {
                return couple.A;
            }
        }

        return null;
    }

    /// <summary>
    /// The dyad the wear belongs to and the dimension value already on it. A symmetric dimension is stored under the
    /// ordinal-sorted key (<see cref="DimensionRegistry.SymmetricDyadDimensions"/>), so the canonical key is tried first
    /// and the requested direction only as the legacy fallback. A dyad that exists without the wear dimension is a
    /// configuration error, not a zero: the same fail-fast rule <see cref="StateCelView"/> applies to a missing agent
    /// dimension (a silent 0 here would hide a pack/genesis gap behind a working gate).
    /// </summary>
    private static bool TryFindDyad(
        DramaState state,
        string wifeId,
        string otherId,
        out string key,
        out decimal value)
    {
        var ordered = string.CompareOrdinal(wifeId, otherId) <= 0 ? wifeId + "|" + otherId : otherId + "|" + wifeId;
        var candidates = new[] { ordered, wifeId + "|" + otherId, otherId + "|" + wifeId };
        foreach (var candidate in candidates)
        {
            if (state.Dyads.TryGetValue(candidate, out var dyad))
            {
                key = candidate;
                value = RequireDim(dyad.Dims, WearDimension, $"dyad '{candidate}'");
                return true;
            }
        }

        key = ordered;
        value = 0m;
        return false;
    }

    /// <summary>The value of a dimension the mechanism reads, or a named error when the state does not carry it.</summary>
    private static decimal RequireDim(SortedDictionary<string, decimal> dims, string dimension, string owner)
    {
        if (!dims.TryGetValue(dimension, out var value))
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"{owner} has no dimension '{dimension}', which the refusal/neglect bookkeeping reads. Genesis seeds it "
                + "for every agent and dyad; a state missing it was built by a caller that bypassed the seeder.");
        }

        return value;
    }

    private static decimal Dim(AgentRuntime agent, string dimension)
        => RequireDim(agent.Dims, dimension, $"agent '{agent.AgentId}'");

    /// <summary>Rounds to the path's registry precision and clamps to its bounds (DATA-MODEL 3.2).</summary>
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

    private static string? Binding(StepPlan plan, string role)
        => plan.RoleBindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId) ? agentId : null;
}
