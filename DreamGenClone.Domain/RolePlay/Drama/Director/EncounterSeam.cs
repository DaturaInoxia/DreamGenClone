using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>D-621 Slice 3: the encounter lifecycle seam read from committed state (I-18: no counters).</summary>
public enum EncounterSeamKind
{
    None,
    S1PreEncounter,
    S2EncounterOpen,
    S3Departure,
    S4PostEncounter,
}

/// <summary>
/// D-621 Slice 3: one pure committed-state seam classifier. The seam is an eligibility window for the husband's moves,
/// not a forced slot: the regular proposal race and manager pick still decide. S1 is bounded one husband move per
/// scene; S2 one per encounter; S2 excludes a budget-spent finish (FinishPending) and any act already landed. S3 is the
/// departure transition after a fresh perceived departure cue; S4 is the post-encounter phase.
/// </summary>
public static class EncounterSeam
{
    public const string NoWatchMode = "no-watch";

    public static EncounterSeamKind Of(DramaState state, SelectionRequest request)
        => Of(request with { Scene = request.Scene }, state.Facts);

    public static EncounterSeamKind Of(SelectionRequest request)
        => Of(request, request.State.AllFacts());

    /// <summary>True for a husband-initiated move that belongs to the husband's own seam window.</summary>
    public static bool IsHusbandMove(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (!string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal))
        {
            return false;
        }

        if (storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
            || storylet.Id.StartsWith("watch.", StringComparison.Ordinal))
        {
            return false;
        }

        var tags = storylet.Payload.Tags;
        return tags.Contains("content:facilitate", StringComparer.Ordinal)
            || tags.Contains("agenda:encourage", StringComparer.Ordinal)
            || tags.Contains("agenda:watchful", StringComparer.Ordinal)
            || tags.Contains("agenda:confront", StringComparer.Ordinal)
            || tags.Contains("content:group", StringComparer.Ordinal)
            || tags.Contains("content:boundary", StringComparer.Ordinal)
            || tags.Contains("content:watch", StringComparer.Ordinal)
            || tags.Contains("agenda:couple-time", StringComparer.Ordinal)
            || tags.Contains("agenda:guard", StringComparer.Ordinal);
    }

    /// <summary>D-621 R9: the encounter-scoped no-watch marker (facilitated mode='no-watch') for this husband.</summary>
    public static bool HasNoWatchMarker(IReadOnlyList<Fact> facts, string husbandId, int stepIndex)
    {
        // D-621 IG-09: the marker is scoped to the encounter cycle anchored after the last scene-close, so an S1
        // no-watch survives the scene-open that follows it and clears only when the scene closes.
        var since = LatestStepOf(facts, "scene-close", stepIndex) + 1;
        foreach (var fact in facts)
        {
            if (fact.StepIndex < since
                || !string.Equals(fact.FactTypeId, "facilitated", StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var a)
                || a is not string holder
                || !string.Equals(holder, husbandId, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("mode", out var mode)
                || mode is not string modeText)
            {
                continue;
            }

            if (string.Equals(modeText, NoWatchMode, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static EncounterSeamKind Of(SelectionRequest request, IReadOnlyList<Fact> facts)
    {
        var scene = request.Scene;
        if (scene is null)
        {
            return EncounterSeamKind.None;
        }

        if (scene.Phase == EncounterPhase.PostEncounter)
        {
            return EncounterSeamKind.S4PostEncounter;
        }

        var husbandId = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))?.AgentId;
        if (husbandId is null)
        {
            return EncounterSeamKind.None;
        }

        // A concealed watcher is the watcher lane's (D-609 take -> slip -> follow -> watch), not an open seam actor.
        if (ConcealmentState.InForce(facts, request.StepIndex).IsConcealed(husbandId))
        {
            return EncounterSeamKind.None;
        }

        if (scene.IsOpen)
        {
            if (scene.FinishPending)
            {
                return EncounterSeamKind.None;
            }

            if (scene.OpenActCode is not { Length: > 0 }
                && scene.ActsLanded == 0
                && !HusbandMovePlayedSince(
                    facts,
                    request.Recent,
                    husbandId,
                    LatestStepOf(facts, "scene-open", request.StepIndex)))
            {
                return EncounterSeamKind.S2EncounterOpen;
            }

            var wifeId = request.Agents.FirstOrDefault(agent =>
                string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))?.AgentId;
            if (wifeId is not null && HasFreshDepartureCue(facts, husbandId, wifeId, request.StepIndex))
            {
                return EncounterSeamKind.S3Departure;
            }

            return EncounterSeamKind.None;
        }

        if (!scene.IsOpen)
        {
            var wifeId = request.Agents.FirstOrDefault(agent =>
                string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))?.AgentId;
            if (wifeId is not null)
            {
                var standAloneCover = request.Agents
                    .Where(agent => DramaRoles.IsOtherMan(agent.Role))
                    .Any(other => FacadeCover.IsFacadeScopedCover(facts, wifeId, other.AgentId));
                var coverStep = facts
                    .Where(fact => string.Equals(fact.FactTypeId, "cover-change", StringComparison.Ordinal)
                        && fact.Args.TryGetValue("a", out var a)
                        && a is string wifeValue
                        && string.Equals(wifeValue, wifeId, StringComparison.Ordinal))
                    .Select(fact => fact.StepIndex)
                    .DefaultIfEmpty(-1)
                    .Max();
                if (standAloneCover
                    && scene.ActsLanded == 0
                    && !HusbandMovePlayedSince(facts, request.Recent, husbandId, coverStep))
                {
                    return EncounterSeamKind.S2EncounterOpen;
                }
            }
        }

        if (scene.Phase != EncounterPhase.None)
        {
            return EncounterSeamKind.None;
        }

        var lastClose = LatestStepOf(facts, "scene-close", request.StepIndex);
        if (!HusbandMovePlayedSince(facts, request.Recent, husbandId, lastClose + 1))
        {
            return EncounterSeamKind.S1PreEncounter;
        }

        return EncounterSeamKind.None;
    }

    private static bool HusbandMovePlayedSince(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<RecentBeat>? recent,
        string husbandId,
        int sinceStep)
    {
        // D-621 IG-09: any husband-initiated committed beat consumes the S1/S2 bound, not only a `facilitated` fact.
        // The orchestration path supplies StepIndex + InitiatorRole on RecentBeat; a fixture without them falls back
        // to the husband-role id families and the facilitated facts.
        if (recent is not null)
        {
            foreach (var beat in recent)
            {
                if (beat.StepIndex is not { } step || step < sinceStep)
                {
                    continue;
                }

                if (string.Equals(beat.InitiatorRole, DramaRoles.Husband, StringComparison.Ordinal)
                    || IsHusbandInitiatedFamily(beat.StoryletId))
                {
                    return true;
                }
            }
        }

        foreach (var fact in facts)
        {
            if (fact.StepIndex < sinceStep
                || !string.Equals(fact.FactTypeId, "facilitated", StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var a)
                || a is not string holder
                || !string.Equals(holder, husbandId, StringComparison.Ordinal))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool IsHusbandInitiatedFamily(string storyletId)
        => storyletId.StartsWith("husband.", StringComparison.Ordinal)
            || storyletId.StartsWith("facilitate.", StringComparison.Ordinal)
            || storyletId.StartsWith("stag.", StringComparison.Ordinal)
            || storyletId.StartsWith("watch.", StringComparison.Ordinal)
            || storyletId.StartsWith("humiliate.", StringComparison.Ordinal);

    /// <summary>
    /// D-621m / D-621n / F16: the S3 seam opens on a fresh perceived departure/overheard cue, whether or not the
    /// destination was perceived. The follow/trail cue (<c>StoryletSelector.HasPerceivedDepartureCue</c> and
    /// <c>WatcherTrailCue</c>) was amended by the same operator ruling (D-621n) to accept the perceived departure
    /// without a known destination, so a disposed voyeur's follow/trail reserves the beat; the S3 window remains the
    /// search window when the follow/trail are not disposed (motive gate/ineligible). Both are gated on the perceived
    /// cue, never on co-location alone.
    /// </summary>
    private static bool HasFreshDepartureCue(
        IReadOnlyList<Fact> facts,
        string husbandId,
        string wifeId,
        int stepIndex)
    {
        foreach (var fact in facts)
        {
            if (fact.StepIndex != stepIndex - 1)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "observed-interaction", StringComparison.Ordinal))
            {
                if (fact.Args.TryGetValue("a", out var a)
                    && a is string holder
                    && string.Equals(holder, husbandId, StringComparison.Ordinal)
                    && fact.Args.TryGetValue("b", out var b)
                    && b is string target
                    && string.Equals(target, wifeId, StringComparison.Ordinal)
                    && fact.Args.TryGetValue("kind", out var kind)
                    && kind is string kindText
                    && string.Equals(kindText, "departure", StringComparison.Ordinal))
                {
                    return true;
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, "overheard", StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var heardA)
                && heardA is string speaker
                && string.Equals(speaker, wifeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("by", out var by)
                && by is string listener
                && string.Equals(listener, husbandId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static int LatestSceneBoundaryStep(IReadOnlyList<Fact> facts, int stepIndex)
    {
        var open = LatestStepOf(facts, "scene-close", stepIndex) + 1;
        var latestOpen = LatestStepOf(facts, "scene-open", stepIndex);
        return Math.Max(open, latestOpen);
    }

    private static int LatestStepOf(IReadOnlyList<Fact> facts, string factTypeId, int beforeStep)
    {
        var latest = -1;
        foreach (var fact in facts)
        {
            if (fact.StepIndex < beforeStep
                && string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal)
                && fact.StepIndex > latest)
            {
                latest = fact.StepIndex;
            }
        }

        return latest;
    }
}
