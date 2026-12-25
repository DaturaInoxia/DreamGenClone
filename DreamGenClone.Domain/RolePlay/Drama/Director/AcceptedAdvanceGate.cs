using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-447 (2026-12-18): replaces the universal A+B offer/acceptance/plan gate with the pair's accepted-advance paths.
/// <para>
/// D-446 (2026-12-18): the engine-side response is authoritative when present. The latest engine <c>advance-answered</c>
/// verdict accept or compromise passes; refuse or defer fails (and overrides an older legacy acceptance). Without an
/// engine verdict the legacy formal path still works: an Engine same-step <c>asked</c> + <c>desire-spoken</c> pair in
/// either direction. Per-act and join consent are evaluated separately by <see cref="AdvanceMatrix"/> against concrete
/// role bindings.
/// </para>
/// <para>
/// A display answer is not an accepted advance. A <c>taken</c> display leaves each viewer owing his own non-contact
/// overture (<c>advance-started</c>); <see cref="AdvanceMatrix"/> enforces that viewer-specific debt before contact.
/// </para>
/// <para>
/// A plan is no longer a universal gate input. The place/exposure route and the deferred-appointment machinery own
/// that requirement; a plan alone is not an accepted advance.
/// </para>
/// </summary>
public static class AcceptedAdvanceGate
{
    public const string NoAcceptedAdvance = "opening:no-accepted-advance";

    public static string? Fail(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        string? otherId,
        Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(storylet);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return null;
        }

        // Per-act consent is evaluated against every concrete role binding by AdvanceMatrix after binding. It must not
        // collapse to the first other-man pair here, and a prior join/act answer is not blanket permission.
        if (string.Equals(AdvanceResponse.KindOf(storylet), AdvanceResponse.Act, StringComparison.Ordinal))
        {
            return null;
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

        return NoAcceptedAdvance;
    }

    /// <summary>
    /// True when the pair has a live accepted advance committed since the last scene close (a non-display engine
    /// answer accept/compromise, or the legacy formal pair at <c>StepIndex &gt; lastCloseStep</c>). A step-0 Genesis
    /// backstory (<c>lovers-before</c>/<c>crossed</c>) or an older already-closed encounter is NOT an unfulfilled
    /// advance made tonight (I-64): those keep <see cref="Fail"/> open once the pair is in position, but never fire
    /// <c>plan:needed</c> on beat 3 to wipe out display, flirt, approach, and proposition beats. D-516: while a taken
    /// display is unpaid, this is false until the other man's own overture clears the debt.
    /// </summary>
    public static bool HasAccepted(IReadOnlyList<Fact> facts, string? wifeId, string? otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return false;
        }

        // D-516 (session 9d5555aa steps 9-10): an earlier accepted advance is not the other man's answer to a LATER
        // display. Until he makes that own overture there is no accepted advance for contact to prefer, route, or
        // bypass - the selector separately rejects physical contact against this viewer's unpaid debt.
        if (DisplayResponseState.Read(facts, wifeId, otherId).Owed)
        {
            return false;
        }

        var lastCloseStep = LastCloseStep(facts);

        var latest = AdvanceResponse.LatestVerdict(facts, wifeId, otherId);
        if (latest is { } answer)
        {
            return answer.StepIndex > lastCloseStep
                && (string.Equals(answer.Verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
                    || string.Equals(answer.Verdict, AdvanceResponse.Compromise, StringComparison.Ordinal));
        }

        return HasFormalAcceptanceSince(facts, wifeId, otherId, lastCloseStep);
    }

    /// <summary>
    /// D-560 (2026-12-25, session 5e1e9345): the display-clearing overture's act preference is SCENE-SCOPED exactly
    /// like the accepted advance above. It holds only while the overture that cleared the display debt is after the
    /// last scene close; once the scene has closed, the next encounter's opening is led by the pair's lead-up again (a
    /// stale pre-encounter display must not keep the man's ladder act at 1.10 for the rest of the night). The scope is
    /// the OVERTURE step, not the answer: a display answered in an earlier scene and cleared by a new overture in this
    /// scene still grants the preference.
    /// </summary>
    public static bool HasDisplayClearingOvertureSinceClose(
        IReadOnlyList<Fact> facts,
        string? wifeId,
        string? otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (string.IsNullOrWhiteSpace(wifeId) || string.IsNullOrWhiteSpace(otherId))
        {
            return false;
        }

        var response = DisplayResponseState.Read(facts, wifeId, otherId);
        return response.AnswerStep is not null
            && response.OvertureStep is { } overtureStep
            && overtureStep > LastCloseStep(facts);
    }

    private static int LastCloseStep(IReadOnlyList<Fact> facts)
    {
        var lastClose = 0;
        foreach (var fact in facts)
        {
            if (fact.Truth
                && string.Equals(fact.FactTypeId, Journal.SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && fact.StepIndex > lastClose)
            {
                lastClose = fact.StepIndex;
            }
        }

        return lastClose;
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
        => HasFormalAcceptanceSince(facts, wifeId, otherId, minStepExclusive: -1);

    private static bool HasFormalAcceptanceSince(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        int minStepExclusive)
    {
        var offers = facts
            .Where(fact => string.Equals(fact.FactTypeId, "asked", StringComparison.Ordinal)
                           && fact.StepIndex > minStepExclusive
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

    private static bool IsEngine(Fact fact)
        => string.Equals(fact.Provenance, FactProvenance.Engine, StringComparison.Ordinal);

    private static bool Pair(Fact fact, string wifeId, string otherId)
        => PairActors(fact) is { } actors
           && ((string.Equals(actors.A, wifeId, StringComparison.Ordinal)
                && string.Equals(actors.B, otherId, StringComparison.Ordinal))
               || (string.Equals(actors.A, otherId, StringComparison.Ordinal)
                   && string.Equals(actors.B, wifeId, StringComparison.Ordinal)));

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
}
