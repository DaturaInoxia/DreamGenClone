using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>One named route producer and the destination it resolves to, with the selected act's gate at that destination.</summary>
public sealed record ExposureRouteCandidate(
    string StoryletId,
    string DestinationLocationId,
    ExposurePolicy.ExposureGateResult? Gate,
    bool ProducerAllowed = true);

/// <summary>The shared encounter route decision: required, routed via a named producer, or a named ineligible result.</summary>
public sealed record ExposureRoutePlan(
    bool Required,
    bool Routed,
    string? RouteStoryletId,
    string? DestinationLocationId,
    string? Failure,
    string Reason);

/// <summary>
/// ENCOUNTER EXPOSURE Slice 2: the one route planner. It serves the selected encounter act's real exposure need, the
/// open-frame policy need and the stuck need from the same decision; the destination must satisfy the selected act's
/// gate. Public gaze/display/flirt/proposition/pursue never trigger an exposure route because they carry no exposure
/// requirement. Once the route is used, a second demand is a named ineligible result, never a repeat. No eligible
/// producer/destination is also named, never unsafe prose.
/// </summary>
public static class ExposureRoutePlanner
{
    public const string NoEligibleRouteFailure = "exposure:no-eligible-route";
    public const string RouteAlreadyUsedFailure = "exposure:route-already-used";

    /// <summary>True for a content route producer, never for the act/display/approach itself.</summary>
    public static bool IsRouteProducer(string storyletId)
        => storyletId.StartsWith("brief.slip-away", StringComparison.Ordinal)
            || storyletId.StartsWith("wife.get-air", StringComparison.Ordinal)
            || storyletId.StartsWith("om.follow-her", StringComparison.Ordinal)
            || storyletId.StartsWith("om.opportunity", StringComparison.Ordinal)
            || storyletId.StartsWith("cover.", StringComparison.Ordinal)
            || storyletId.StartsWith("world.commit.a-private-room", StringComparison.Ordinal);

    public static ExposureRoutePlan Plan(
        StoryletEntry? selectedAct,
        ExposurePolicy.ExposureGateResult? currentGate,
        IReadOnlyList<ExposureRouteCandidate> candidates,
        bool routeAlreadyUsed = false,
        bool framePolicyNeedsPrivate = false,
        bool stuckNeed = false)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var requiredCap = selectedAct is null ? null : ExposurePolicy.RequiredCap(selectedAct);
        var exposureBlocked = requiredCap is not null && currentGate is { Allowed: false };
        if (requiredCap is not null && currentGate is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ExposureRoutePlanner: '{selectedAct!.Id}' has an exposure requirement but no live gate; the route "
                + "decision cannot substitute a default.");
        }

        if (!exposureBlocked && !framePolicyNeedsPrivate && !stuckNeed)
        {
            return new ExposureRoutePlan(false, false, null, null, null, "not-required");
        }

        if (routeAlreadyUsed)
        {
            return new ExposureRoutePlan(
                true,
                false,
                null,
                null,
                RouteAlreadyUsedFailure,
                "the scene's one route is already used; the act cannot repeat it");
        }

        var eligible = candidates.Where(candidate =>
            candidate.ProducerAllowed
            && IsRouteProducer(candidate.StoryletId)
            && (!exposureBlocked
                || (candidate.Gate is { Allowed: true } && candidate.Gate.RequiredCap == requiredCap)));
        var chosen = eligible.FirstOrDefault();
        if (chosen is null)
        {
            var need = exposureBlocked
                ? currentGate!.Failure ?? "exposure"
                : framePolicyNeedsPrivate
                    ? "frame-policy"
                    : "stuck";
            return new ExposureRoutePlan(
                true,
                false,
                null,
                null,
                NoEligibleRouteFailure,
                $"no eligible route producer/destination for {need}");
        }

        var reason = exposureBlocked
            ? $"routed {currentGate!.Failure ?? "exposure"} via {chosen.StoryletId} to {chosen.DestinationLocationId}"
            : framePolicyNeedsPrivate
                ? $"routed the frame policy via {chosen.StoryletId} to {chosen.DestinationLocationId}"
                : $"routed the stuck need via {chosen.StoryletId} to {chosen.DestinationLocationId}";
        return new ExposureRoutePlan(
            true,
            true,
            chosen.StoryletId,
            chosen.DestinationLocationId,
            null,
            reason);
    }
}
