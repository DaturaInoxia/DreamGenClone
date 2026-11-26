using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// B9 (2026-11-28, session 4b579265): a <c>falls-flat</c> outcome's <c>advance-refused</c> may only be written when the page
/// shows an advance being refused. The audit's beat 7 recorded <c>advance-refused{a: Becky, b: Dean, beat:
/// 'agenda:look-after-self'}</c> on a beat whose only intimate moment was their palms pressing while she celebrated a shot -
/// no advance, no refusal - and the arcs then read a rebuff that never happened.
/// <para>
/// The fact is a PLAN effect, written by 55 storylets' falls-flat branch whether or not the prose staged an attempt. This fold
/// is the engine's corroboration, in the same shape as the must-not and finish-alias folds: the plan fact survives only when
/// the extraction found evidence of an advance for the same actor, and otherwise it is dropped with a named deviation.
/// </para>
/// <para>
/// What counts as evidence: any extracted fact that stages an approach for the same actor - a noticed, an intimacy-attempt or
/// an intimacy-step - because a refusal is only meaningful after one. A scene where the attempt is real but shy is still an
/// attempt; a scene where nothing was attempted is not a refusal.
/// </para>
/// </summary>
public static class AdvanceCorroboration
{
    /// <summary>The code the dropped-fact deviation carries.</summary>
    public const string Code = "DRAMA-EXT-021";

    /// <summary>The plan fact this fold judges.</summary>
    public const string RefusedFactType = "advance-refused";

    /// <summary>The prose facts that count as an advance having been made.</summary>
    private static readonly IReadOnlySet<string> AttemptFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "intimacy-attempt",
        "intimacy-step",
        "noticed",
        "advance-attempted",
        "courted",
    };

    /// <summary>
    /// Drops every plan-written <c>advance-refused</c> the prose does not corroborate, returning the facts to keep and the
    /// deviations to journal.
    /// </summary>
    public static AdvanceCorroborationResult Fold(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyList<Fact> committedFacts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(committedFacts);

        // Who the PAGE showed making an advance. Committed facts are what the state knows; the extracted list is what the prose
        // said this beat, and either is acceptable evidence of an attempt.
        var advanced = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (AttemptFactTypes.Contains(fact.FactTypeId))
            {
                advanced.Add(fact.AgentId);
                if (fact.Args.TryGetValue("a", out var actor) && actor is string actorId)
                {
                    advanced.Add(actorId);
                }
            }
        }

        var dropped = new List<ExtractedFact>();
        var kept = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, RefusedFactType, StringComparison.Ordinal)
                || advanced.Contains(fact.AgentId)
                || (fact.Args.TryGetValue("a", out var who) && who is string id && advanced.Contains(id)))
            {
                kept.Add(fact);
                continue;
            }

            dropped.Add(fact);
        }

        var deviations = new List<ProseDeviation>(dropped.Count);
        foreach (var fact in dropped)
        {
            deviations.Add(new ProseDeviation(
                fact.AgentId,
                VerificationClass.Presence,
                VerifierAction.AcceptWithDeviation,
                $"{Code} advanceNotAttempted: the plan wrote '{RefusedFactType}' for '{fact.AgentId}', but the page stages no "
                + "advance for that character, so there was nothing to refuse. The fact is dropped: a rebuff the reader did "
                + "not see would be read by every arc as one that happened."));
        }

        return new AdvanceCorroborationResult(kept, dropped, deviations);
    }
}

/// <summary>What the fold kept, what it dropped, and what it journaled.</summary>
public sealed record AdvanceCorroborationResult(
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<ExtractedFact> Dropped,
    IReadOnlyList<ProseDeviation> Deviations);
