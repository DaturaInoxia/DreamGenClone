using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-487 (operator report, run 8 85f9b71c, 2026-12-19): WHEN the watcher's pre-act catch-up beat
/// (<c>conceal.watcher.trail</c>) is reserved. The D-316 cue was "the pair slipped away on the previous step" only, so a
/// voyeur husband watched the first encounter and never caught up with later ones: after the watcher-return released
/// him, the next encounter started without a fresh slip-away (the post-window world beats had moved the pair apart) and
/// the trail was only an ordinary candidate. The trail's own content cue is the history (<c>slipped-away</c> or
/// <c>overheard</c>): once he has that history, the pair are together away from him and he is NOT currently concealed,
/// he catches up again. The text and the engine now read the same cue. The reservation is still a no-op when the trail
/// is ineligible (not a voyeur, already hidden, the pair under their own cover, ...).
/// </summary>
public static class WatcherTrailCue
{
    private const string SlipAwayFact = "slipped-away";
    private const string OverheardFact = "overheard";

    /// <summary>The catch-up is pending at <paramref name="stepIndex"/>: a fresh slip/overheard, or a repeat catch-up.</summary>
    public static bool Pending(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int stepIndex,
        PostEncounterSettings postEncounter)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);
        if (postEncounter is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.postEncounter is required for watcher trail cue evaluation; post-encounter window bounds have no code defaults.");
        }

        var wife = AgentIn(agents, DramaRoleNames.Wife);
        var others = agents.Where(agent => DramaRoles.IsOtherMan(agent.Role)).ToList();
        var husband = AgentIn(agents, DramaRoleNames.Husband);
        if (wife is null || others.Count == 0 || husband is null)
        {
            return false;
        }

        if (agents.Any(agent => DramaRoles.IsOtherMan(agent.Role)
            && FacadeCover.HasCoverInForce(facts, wife.AgentId, agent.AgentId)))
        {
            return false;
        }

        // D-489 (run 11 25b35ab5 step 18): never reserve the trail inside the post-encounter window. The post phase keeps
        // the other man away and excludes the trail with post-encounter:other-man-away; because the trail reservation
        // runs before that phase filter, a reserved-but-excluded trail left zero eligible candidates (DRAMA-SEL-001).
        // The next encounter's catch-up resumes after the window closes (realization or a new scene).
        if (PostEncounterState.Of(facts, agents, stepIndex, postEncounter) is { Active: true })
        {
            return false;
        }

        // D-621 IG-03: only cues committed after the latest scene-close or wife's return belong to this encounter.
        var cueCutoff = -1;
        foreach (var fact in facts)
        {
            if (fact.StepIndex >= stepIndex)
            {
                continue;
            }

            var isClose = string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal);
            var isReturn = string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var kind)
                && kind is string kindText
                && string.Equals(kindText, "return", StringComparison.Ordinal);
            var isReturnedComposed = string.Equals(fact.FactTypeId, "returned-composed", StringComparison.Ordinal);
            if ((isClose || isReturn || isReturnedComposed) && fact.StepIndex > cueCutoff)
            {
                cueCutoff = fact.StepIndex;
            }
        }

        // The cue is the pair's slip-away or the husband's overhearing. A cue on the immediately previous step is the
        // original one-shot trigger; an older cue still stands as the husband's knowledge of the affair, which is what
        // the trail's own precondition reads.
        var cue = false;
        var fresh = false;
        foreach (var fact in facts)
        {
            if (fact.StepIndex <= cueCutoff)
            {
                continue;
            }

            var isSlip = string.Equals(fact.FactTypeId, SlipAwayFact, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var slipWho) && slipWho is string slipAgent
                && string.Equals(slipAgent, wife.AgentId, StringComparison.Ordinal)
                && (!fact.Args.TryGetValue("how", out var slipHow)
                    || slipHow is not string slipHowText
                    || !string.Equals(slipHowText, "talk", StringComparison.Ordinal));
            var isOverheard = string.Equals(fact.FactTypeId, OverheardFact, StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var heardKind)
                && heardKind is string heardKindText
                && string.Equals(heardKindText, "encounter", StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var heardPartner)
                && heardPartner is string partnerId
                && others.Any(other => string.Equals(other.AgentId, partnerId, StringComparison.Ordinal))
                && fact.Args.TryGetValue("a", out var heardWho) && heardWho is string heardAgent
                && string.Equals(heardAgent, wife.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("by", out var listener) && listener is string listenerId
                && string.Equals(listenerId, husband.AgentId, StringComparison.Ordinal)
                && string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal);
            // D-621 Slice 2, amended by the operator ruling D-621n: a perceived departure is the same catch-up cue as the
            // slip whether or not the cue carries a known destination (the trail contract states how he knows the place).
            var isObservedDeparture = string.Equals(fact.FactTypeId, "observed-interaction", StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var seenBy) && seenBy is string observerId
                && string.Equals(observerId, husband.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var seenWho) && seenWho is string seenAgent
                && string.Equals(seenAgent, wife.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var kind) && kind is string kindText
                && string.Equals(kindText, "departure", StringComparison.Ordinal);
            if (!isSlip && !isOverheard && !isObservedDeparture)
            {
                continue;
            }

            cue = true;
            if (fact.StepIndex == stepIndex - 1)
            {
                fresh = true;
            }
        }

        if (fresh
            && wife.LocationId is not null
            && husband.LocationId is not null
            && !string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal)
            && !ConcealmentState.InForce(facts, stepIndex).IsConcealed(husband.AgentId))
        {
            return true;
        }

        if (!cue
            || wife.LocationId is null
            || husband.LocationId is null
            || !others.Any(other => string.Equals(wife.LocationId, other.LocationId, StringComparison.Ordinal))
            || string.Equals(husband.LocationId, wife.LocationId, StringComparison.Ordinal)
            || ConcealmentState.InForce(facts, stepIndex).IsConcealed(husband.AgentId))
        {
            return false;
        }

        // D-488: the repeat catch-up belongs to the NEXT encounter, never the encounter that has just finished. A
        // watcher-return releases the husband before the wife's own return: without this, the repeat cue fired on the
        // very next step (run 10 step 13 re-trailed him right after the watcher-return at 12). The previous terminal
        // finish must already have its wife's return (aftermath return after the latest finish), or there is no finish.
        var latestFinishStep = -1;
        var latestReturnStep = -1;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
                && fact.StepIndex > latestFinishStep)
            {
                latestFinishStep = fact.StepIndex;
            }
            else if (string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var returnWho) && returnWho is string returnAgent
                && string.Equals(returnAgent, wife.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var returnKind) && returnKind is string returnKindText
                && string.Equals(returnKindText, "return", StringComparison.Ordinal)
                && fact.StepIndex > latestReturnStep)
            {
                latestReturnStep = fact.StepIndex;
            }
        }

        return latestFinishStep < 0 || latestReturnStep > latestFinishStep;
    }

    private static AgentRuntime? AgentIn(IReadOnlyList<AgentRuntime> agents, string role)
    {
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        return null;
    }
}
