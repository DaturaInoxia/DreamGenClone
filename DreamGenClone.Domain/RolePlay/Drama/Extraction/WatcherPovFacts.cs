using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// D-316 W7 (operator 2026-12-11: "his view is in the act, his reaction is in his private"): the watcher's POV writes NO
/// FACT. The extraction reads every position's covert and private text (<c>ExtractionPosition.CovertPrivateText</c>), so
/// his covert — "he sees her take him inside her" — is extraction input by construction, and the extractor's natural
/// answer is a <c>discovered</c>/<c>found-out</c> fact. That would be a knowledge STATE change on an act beat whose
/// contract decided no discovery: the night would flip to <c>Secret</c> and the pair's scene kind with it. His sighting is
/// already recorded by the engine's own <c>watch-response</c> (and the <c>hides-knows</c> fact the watched act commits),
/// which is a decision, not a prose guess.
/// <para>
/// The rule: a <c>discovered</c>/<c>found-out</c> fact AUTHORED FROM a <see cref="PositionKind.WatcherPov"/> position is
/// discarded by name. The prose stands — a witness is exactly what the position is for — and the discard is journaled so
/// the operator can see the extractor tried. Any OTHER fact type from the watcher's covert is left alone: it is his
/// interiority, and the ordinary rules judge it.
/// </para>
/// </summary>
public static class WatcherPovFacts
{
    /// <summary>The discovery fact types a watched act may not mint from the watcher's own POV.</summary>
    public static readonly IReadOnlyList<string> KnowledgeFactTypes = ["discovered", "found-out"];

    /// <summary>The reason a discarded fact carries.</summary>
    public const string DiscardReason =
        "a discovery fact authored from the concealed watcher's POV: the act's own scene decided no discovery, and his "
        + "sighting is the engine's watch-response, not a prose claim. The prose stands; the fact is not committed.";

    /// <summary>
    /// The facts with every discovery authored from a watcher POV position removed. A plan with no POV position (every
    /// beat that is not watched) returns the facts unchanged.
    /// </summary>
    public static IReadOnlyList<ExtractedFact> KeepKnowledgeOutOfTheWatch(
        IReadOnlyList<ExtractedFact> facts,
        StepPlan plan,
        List<ExtractionDiscard> discards)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(discards);

        var watchers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var position in plan.Positions)
        {
            if (position.Kind == PositionKind.WatcherPov)
            {
                watchers.Add(position.AgentId);
            }
        }

        if (watchers.Count == 0)
        {
            return facts;
        }

        var kept = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            var isKnowledge = false;
            foreach (var type in KnowledgeFactTypes)
            {
                if (string.Equals(fact.FactTypeId, type, StringComparison.Ordinal))
                {
                    isKnowledge = true;
                    break;
                }
            }

            if (isKnowledge && watchers.Contains(fact.AgentId))
            {
                discards.Add(new ExtractionDiscard(null, fact.AgentId, fact.FactTypeId, DiscardReason));
                continue;
            }

            kept.Add(fact);
        }

        return kept;
    }
}
