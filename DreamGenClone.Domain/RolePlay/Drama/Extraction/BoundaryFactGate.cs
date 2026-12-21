using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>One extracted fact the boundary gate refused, with the rule and the sentence/pair that named it.</summary>
public sealed record BoundaryFactRejection(ExtractedFact Fact, string RuleId, string Reason);

/// <summary>The gate's verdict: the facts that may continue to reconciliation, and the rejected claims.</summary>
public sealed record BoundaryFactGateResult(
    IReadOnlyList<ExtractedFact> Kept,
    IReadOnlyList<BoundaryFactRejection> Rejected);

/// <summary>
/// BOUNDARY-PROSE (2026-11-22) — the EXTRACTION half. A hard boundary is not only a rendering instruction: if the prose
/// stages the prohibited act, the extraction must not be allowed to record it as a fact. This gate refuses a
/// prose-originated fact that records the act and journals it with <see cref="ProseDeviationCodes.BoundaryViolated"/>;
/// the claim is dropped, the PLAN's own facts still commit, and the step continues. That is the same "prose deviation"
/// philosophy as <c>DRAMA-VER-002</c>/<c>DRAMA-EXT-011</c>: a prose fact is a claim about prose that is already written,
/// and a refused claim is not a failed step.
/// <para>
/// Two shapes are refused, both only under a pair-scoped rule (<c>Sex = "same"</c>):
/// <list type="number">
/// <item><b>the evidence span itself matches the rule's lexicon</b> ("He kissed Dean" is the quoted span of a
/// <c>forbidden-touch</c> claim), using the SAME <see cref="BoundaryProseMatcher"/> the verifier and the close use; and</item>
/// <item><b>the recorded pair is same-sex</b> — a fact from the act-recording family whose two agent arguments are both
/// men, so "any <c>intimacy-step</c>/<c>forbidden-touch</c> whose pair violates the rule" is refused even when the
/// extractor quotes a different fragment.</item>
/// </list>
/// </para>
/// <para>
/// The act family is explicit (<see cref="ContactFactTypes"/>) and deliberately narrow: a perception or a disclosure
/// fact whose prose merely mentions two men is not the act, and must still commit as the reader's record of what
/// happened. Only a claim that RECORDS the contact is dropped.
/// </para>
/// </summary>
public static class BoundaryFactGate
{
    /// <summary>The fact types that record a contact/act itself (not a perception of it, not a disclosure about it).</summary>
    public static readonly IReadOnlySet<string> ContactFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "intimacy-step",
        "intimacy-attempt",
        "forbidden-touch",
        "finish",
        "mutual-engagement",
        "seduction-push",
    };

    /// <summary>The named code every rejection carries.</summary>
    public const string Code = ProseDeviationCodes.BoundaryViolated;

    public static BoundaryFactGateResult Reject(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyList<BoundaryRuleEntry> rules,
        IEnumerable<AgentRuntime> agents)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(agents);

        var knownSex = BoundarySexes.Of(agents);
        // B13 (2026-11-26, session f04216cc): the pair test used to collect MEN only, so a woman-woman contact had no matcher
        // and a charged Becky/Dana exchange recorded `forbidden-touch` and published. The gate now carries every agent's sex and
        // asks the pair question the rule actually asks: are these two participants of the SAME sex?
        var sexes = new SortedDictionary<string, bool>(StringComparer.Ordinal);
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var agent in knownSex)
        {
            sexes[agent.AgentId] = agent.Male;
            names[agent.AgentId] = agent.DisplayName;
        }

        var kept = new List<ExtractedFact>(facts.Count);
        var rejected = new List<BoundaryFactRejection>();
        foreach (var fact in facts)
        {
            var rejection = RejectOne(fact, rules, knownSex, sexes, names);
            if (rejection is null)
            {
                kept.Add(fact);
                continue;
            }

            rejected.Add(rejection);
        }

        return new BoundaryFactGateResult(kept, rejected);
    }

    private static BoundaryFactRejection? RejectOne(
        ExtractedFact fact,
        IReadOnlyList<BoundaryRuleEntry> rules,
        IReadOnlyList<BoundaryAgent> knownSex,
        IReadOnlyDictionary<string, bool> sexes,
        IReadOnlyDictionary<string, string> names)
    {
        if (!ContactFactTypes.Contains(fact.FactTypeId))
        {
            return null;
        }

        foreach (var rule in rules)
        {
            if (!string.Equals(rule.Payload.Sex, BoundaryRule.SameSex, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // (1) The quoted evidence span records the act in the rule's own words.
            var hit = BoundaryProseMatcher.Match(fact.EvidenceSpan, rule, knownSex);
            if (hit is not null)
            {
                return new BoundaryFactRejection(
                    fact,
                    rule.Id,
                    $"{Code} boundaryViolated: the prose fact '{fact.FactTypeId}' for agent '{fact.AgentId}' quotes "
                    + $"\"{fact.EvidenceSpan}\", which matches hard boundary rule '{rule.Id}' (term '{hit.Term}'{hit.Detail}). "
                    + "The claim is a deviation, not state: it is refused and journaled, and the plan's own facts still "
                    + "commit.");
            }

            // (2) The recorded pair is two participants of the SAME sex. B13: this used to collect MEN only, so a woman-woman
            // contact had no matcher and a charged Becky/Dana exchange recorded `forbidden-touch` and published.
            var pair = SameSexPair(fact, sexes, names);
            if (pair is not null)
            {
                return new BoundaryFactRejection(
                    fact,
                    rule.Id,
                    $"{Code} boundaryViolated: the prose fact '{fact.FactTypeId}' for agent '{fact.AgentId}' records a "
                    + $"contact between {pair}, which hard boundary rule '{rule.Id}' forbids. The claim is a "
                    + "deviation, not state: it is refused and journaled, and the plan's own facts still commit.");
            }
        }

        return null;
    }

    private static string? SameSexPair(
        ExtractedFact fact,
        IReadOnlyDictionary<string, bool> sexes,
        IReadOnlyDictionary<string, string> names)
    {
        var participants = new List<string>(2);
        foreach (var value in fact.Args.Values)
        {
            if (value is not string agentId
                || !sexes.ContainsKey(agentId)
                || participants.Contains(agentId, StringComparer.Ordinal))
            {
                continue;
            }

            participants.Add(agentId);
        }

        if (participants.Count < 2)
        {
            return null;
        }

        var male = sexes[participants[0]];
        if (participants.Any(agentId => sexes[agentId] != male))
        {
            // A mixed-sex pair is not this rule's business.
            return null;
        }

        participants.Sort(StringComparer.Ordinal);
        var who = male ? "two men" : "two women";
        return who + ": " + string.Join(" and ", participants.Select(id => $"'{names[id]}' ({id})"));
    }
}
