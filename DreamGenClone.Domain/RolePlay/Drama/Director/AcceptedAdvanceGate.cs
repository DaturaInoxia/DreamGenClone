using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-447 (2026-12-18): replaces the universal A+B offer/acceptance/plan gate with the pair's accepted-advance paths.
/// <para>
/// D-446 (2026-12-18): the engine-side response is authoritative when present. The latest engine <c>advance-answered</c>
/// verdict accept or compromise passes; refuse or defer fails (and overrides an older legacy acceptance). Without an
/// engine verdict the legacy paths still work: an Engine same-step <c>asked</c> + <c>desire-spoken</c> pair in either
/// direction, and <c>displayed</c> + <c>display-answered how:'taken'</c>. A spontaneous band-1 immediate touch/kiss
/// offer (kiss, neck, hold, clothed touch, clothed grind) is its own advance and passes only when the target's state
/// accepts it; higher acts keep their authored state gates as the current-willingness check (D-443).
/// </para>
/// <para>
/// A plan is no longer a universal gate input. The place/exposure route and the deferred-appointment machinery own
/// that requirement; a plan alone is not an accepted advance.
/// </para>
/// </summary>
public static class AcceptedAdvanceGate
{
    public const string NoAcceptedAdvance = "opening:no-accepted-advance";

    /// <summary>
    /// D-446: the refusal/defer/compromise an immediate band-1 offer receives from the target's state. The band-1 act
    /// is the spontaneous offer, so it may open only on the target's accept.
    /// </summary>
    public const string ResponseFailurePrefix = "opening:response-";

    public static string? Fail(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        string? otherId,
        Storylet storylet,
        ICelState? state = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(storylet);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return null;
        }

        // D-443/F2 (D-467): an act is its own current-willingness offer. Its target state answers that act at its own
        // band; a prior display acceptance or a crossed pair cannot stand in for this act's answer. A non-accept means
        // this act does not render; the selector can try a lower/different act or a later attempt.
        if (state is not null && string.Equals(AdvanceResponse.KindOf(storylet), AdvanceResponse.Act, StringComparison.Ordinal))
        {
            return ActResponseFailure(wifeId, otherId, storylet, state);
        }

        if (Established(facts, wifeId, otherId))
        {
            return null;
        }

        // D-446: the engine-authored answer to an advance is authoritative when present. A later refusal or deferral
        // is a real answer; an accept or a compromise is an accepted advance (the compromise ceiling then withholds the
        // higher act and leaves the lower counter).
        var latest = AdvanceResponse.LatestVerdict(facts, wifeId, otherId);
        if (latest is { } answer)
        {
            return string.Equals(answer.Verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
                || string.Equals(answer.Verdict, AdvanceResponse.Compromise, StringComparison.Ordinal)
                    ? null
                    : NoAcceptedAdvance;
        }

        if (HasFormalAcceptance(facts, wifeId, otherId))
        {
            return null;
        }

        if (HasDisplayAcceptance(facts, wifeId, otherId))
        {
            return null;
        }

        if (IsImmediateBandOneAct(storylet))
        {
            // D-446: the immediate touch/kiss offer is the advance; the target's state is its response. Without a state
            // (the pre-D-446 fixture call) the interim exemption stays so old callers keep their shape.
            return state is null ? null : ImmediateOfferFailure(wifeId, otherId, storylet, state);
        }

        return NoAcceptedAdvance;
    }

    /// <summary>
    /// True when the pair has an accepted advance (established, engine answer accept/compromise, or the legacy formal
    /// pair / display answer). The selector reads this to decide whether a plan route is owed.
    /// </summary>
    public static bool HasAccepted(IReadOnlyList<Fact> facts, string? wifeId, string? otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return false;
        }

        if (Established(facts, wifeId, otherId))
        {
            return true;
        }

        var latest = AdvanceResponse.LatestVerdict(facts, wifeId, otherId);
        if (latest is { } answer)
        {
            return string.Equals(answer.Verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
                || string.Equals(answer.Verdict, AdvanceResponse.Compromise, StringComparison.Ordinal);
        }

        return HasFormalAcceptance(facts, wifeId, otherId) || HasDisplayAcceptance(facts, wifeId, otherId);
    }

    private static string? ImmediateOfferFailure(
        string wifeId,
        string otherId,
        Storylet storylet,
        ICelState state)
    {
        var initiatorRole = storylet.Initiator?.Role;
        var targetRole = AdvanceResponse.TargetRoleOf(initiatorRole);
        if (initiatorRole is null || targetRole is null)
        {
            return null;
        }

        var initiatorId = string.Equals(initiatorRole, "wife", StringComparison.Ordinal) ? wifeId : otherId;
        var targetId = string.Equals(targetRole, "wife", StringComparison.Ordinal) ? wifeId : otherId;
        if (!state.HasAgent(initiatorId) || !state.HasAgent(targetId))
        {
            return null;
        }

        var willingness = AdvanceResponse.Willingness(state, targetId, initiatorId, targetRole, band: 1);
        var verdict = AdvanceResponse.VerdictForScore(willingness, band: 1);
        return string.Equals(verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
            ? null
            : ResponseFailurePrefix + verdict;
    }

    /// <summary>
    /// F2/D-443: the selected act is answered by the target at its own rung band. Only an accept lets this act render;
    /// a compromise leaves the lower counter to the selector, and a refuse/defer is a real current answer that the
    /// engine keeps trying under changed conditions. The state is required (the caller has it in every real selection).
    /// </summary>
    private static string? ActResponseFailure(
        string wifeId,
        string otherId,
        Storylet storylet,
        ICelState state)
    {
        var initiatorRole = storylet.Initiator?.Role;
        var targetRole = AdvanceResponse.TargetRoleOf(initiatorRole);
        if (initiatorRole is null || targetRole is null)
        {
            return null;
        }

        var initiatorId = string.Equals(initiatorRole, "wife", StringComparison.Ordinal) ? wifeId : otherId;
        var targetId = string.Equals(targetRole, "wife", StringComparison.Ordinal) ? wifeId : otherId;
        if (!state.HasAgent(initiatorId) || !state.HasAgent(targetId))
        {
            return null;
        }

        var band = AdvanceResponse.BandOf(storylet);
        var willingness = AdvanceResponse.Willingness(state, targetId, initiatorId, targetRole, band);
        var verdict = AdvanceResponse.VerdictForScore(willingness, band);
        return string.Equals(verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
            ? null
            : ResponseFailurePrefix + verdict;
    }

    private static bool Established(IReadOnlyList<Fact> facts, string wifeId, string otherId)
        => facts.Any(fact =>
            (string.Equals(fact.FactTypeId, "crossed", StringComparison.Ordinal)
             || string.Equals(fact.FactTypeId, "lovers-before", StringComparison.Ordinal))
            && Pair(fact, wifeId, otherId));

    /// <summary>
    /// The legacy engine-authored formal ask/yes pair: <c>asked</c> from the proposition and <c>desire-spoken</c> from
    /// the same step's engine response accept. Prose-extracted "asked" is never an offer here, and a desire-spoken from a
    /// different step is not an acceptance of this ask. New content is gated by <see cref="AdvanceResponse"/>'s
    /// <c>advance-answered</c>; this branch keeps old content and fixtures readable.
    /// </summary>
    private static bool HasFormalAcceptance(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        var offers = facts
            .Where(fact => string.Equals(fact.FactTypeId, "asked", StringComparison.Ordinal)
                           && IsEngine(fact)
                           && Pair(fact, wifeId, otherId))
            .ToList();
        if (offers.Count == 0)
        {
            return false;
        }

        return offers.Any(offer => facts.Any(acceptance =>
            string.Equals(acceptance.FactTypeId, "desire-spoken", StringComparison.Ordinal)
            && IsEngine(acceptance)
            && acceptance.StepIndex == offer.StepIndex
            && Pair(acceptance, wifeId, otherId)));
    }

    private static bool HasDisplayAcceptance(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        var offered = facts.Any(fact =>
            string.Equals(fact.FactTypeId, "displayed", StringComparison.Ordinal)
            && Pair(fact, wifeId, otherId));
        if (!offered)
        {
            return false;
        }

        return facts.Any(fact =>
            string.Equals(fact.FactTypeId, "display-answered", StringComparison.Ordinal)
            && IsEngine(fact)
            && Pair(fact, wifeId, otherId)
            && string.Equals(TextOf(fact, "how"), "taken", StringComparison.Ordinal));
    }

    /// <summary>
    /// The low physical opening acts are themselves the immediate advance. D-446 checks their target response from the
    /// target's state in the gate (accept passes; refuse/defer/compromise fail with <c>opening:response-*</c>); their
    /// authored state gates remain the current willingness check, and the writer's contract states the willing-participant
    /// clause.
    /// </summary>
    private static bool IsImmediateBandOneAct(Storylet storylet)
    {
        var code = ActRungs.CodeOf(storylet);
        return code is not null && ActRungs.BandOf(code) == 1;
    }

    private static bool IsEngine(Fact fact)
        => string.Equals(fact.Provenance, FactProvenance.Engine, StringComparison.Ordinal);

    private static bool Pair(Fact fact, string wifeId, string otherId)
        => PairActors(fact) is var actors
           && actors is not null
           && ((string.Equals(actors.Value.A, wifeId, StringComparison.Ordinal)
                && string.Equals(actors.Value.B, otherId, StringComparison.Ordinal))
               || (string.Equals(actors.Value.A, otherId, StringComparison.Ordinal)
                   && string.Equals(actors.Value.B, wifeId, StringComparison.Ordinal)));

    private static (string A, string B)? PairActors(Fact fact)
    {
        if (fact.Args.TryGetValue("a", out var a)
            && fact.Args.TryGetValue("b", out var b)
            && a is string left
            && b is string right)
        {
            return (left, right);
        }

        return null;
    }

    private static string? TextOf(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) && value is string text ? text : null;
}
