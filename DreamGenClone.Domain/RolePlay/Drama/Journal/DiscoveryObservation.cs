using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-592 (2026-12-27): single deterministic observation pass for the discovery family.
/// <para>
/// Writes <c>observed-interaction{a: husband, b: wife, c: other, how, source, kind}</c> when — and only when —
/// this step committed a <c>Public</c>, non-Genesis wife–other-man interaction that the husband plausibly observed
/// through the scenario's authored spatial data (room sightlines for visual cues; <see cref="FrameBands.Audibility"/>
/// for spoken/audible paths). Co-location or adjacency alone never suffices, and private, backstory, genesis,
/// presence-only (<c>seen</c>), or trace-only (<c>evidence-found</c>) facts never qualify.
/// </para>
/// </summary>
public static class DiscoveryObservation
{
    public const string FactTypeId = "observed-interaction";
    public const string ObservablePublicExchangeTag = "observable:public-exchange";
    public const string Saw = "saw";
    public const string Heard = "heard";

    private static readonly HashSet<string> PublicPhysicalFactTypes = new(StringComparer.Ordinal)
    {
        "intimacy-step",
        "act-in-progress",
        "sexual-contact",
        "facade-held",
    };

    /// <summary>
    /// Evaluates newly committed facts from the current step and returns any new <c>observed-interaction</c> facts.
    /// </summary>
    public static IReadOnlyList<Fact> Apply(
        DramaState state,
        IReadOnlyList<Fact> stepFacts,
        StepPlan plan,
        Storylet storylet,
        LocationMap locations,
        IReadOnlyDictionary<string, string?> workingLocations,
        ConcealmentState concealment,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(workingLocations);
        ArgumentNullException.ThrowIfNull(concealment);
        ArgumentNullException.ThrowIfNull(nextFactId);

        // D-592: a resolved display witness miss overrides a merely possible sightline for this beat.
        if (plan.DisplayWitness is { } displayWitness
            && string.Equals(displayWitness.Perception, DisplayWitness.PerceptionMiss, StringComparison.Ordinal))
        {
            return [];
        }

        // D-621 Slice 1: the plan-time HusbandWitness is the single authority for ordinary public beats. A decided miss
        // suppresses observed-interaction; a decided sees/heard grounds it. A departure beat writes its own cue from
        // the witness decision even when the beat's facts are not themselves an interaction.
        var husbandWitness = plan.HusbandWitness;
        if (husbandWitness is not null
            && string.Equals(husbandWitness.Perception, HusbandWitness.PerceptionMisses, StringComparison.Ordinal))
        {
            return [];
        }

        if (stepFacts.Count == 0 && husbandWitness is null)
        {
            return [];
        }

        var husbandId = ResolveRole(plan, state, DramaRoles.Husband);
        var wifeId = ResolveRole(plan, state, DramaRoles.Wife);
        if (husbandId is null || wifeId is null)
        {
            return [];
        }

        if (!workingLocations.TryGetValue(husbandId, out var husbandLoc)
            || string.IsNullOrWhiteSpace(husbandLoc)
            || !locations.Exists(husbandLoc)
            || !workingLocations.TryGetValue(wifeId, out var wifeLoc)
            || string.IsNullOrWhiteSpace(wifeLoc)
            || !locations.Exists(wifeLoc))
        {
            return [];
        }

        var isObservableExchangeStorylet = storylet.Tags.Contains(ObservablePublicExchangeTag, StringComparer.Ordinal);
        var briefZoneId = plan.Brief?.FacadeSightline?.ZoneId;
        var written = new List<Fact>();

        // R3-04: a concealed husband can perceive a pair departure even though HusbandWitness is intentionally
        // suppressed for the concealed lane. Ground the departure cue at the pair's origin and never move the husband
        // into the relocation destination in this observation pass.
        if (husbandWitness is null
            && IsDepartureBeat(storylet)
            && concealment.IsConcealed(husbandId))
        {
            var otherId = DramaRoles.OtherBindings(plan.RoleBindings).FirstOrDefault().Value;
            if (otherId is not null
                && workingLocations.TryGetValue(otherId, out var otherLoc)
                && string.Equals(husbandLoc, wifeLoc, StringComparison.Ordinal)
                && string.Equals(husbandLoc, otherLoc, StringComparison.Ordinal))
            {
                var departureArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandId,
                    ["b"] = wifeId,
                    ["c"] = otherId,
                    ["how"] = Saw,
                    ["source"] = plan.StepId,
                    ["kind"] = "departure",
                    ["loc"] = wifeLoc,
                };
                if (plan.Encounter is { } enc)
                {
                    departureArgs["scene"] = (decimal)enc.Number;
                }

                written.Add(new Fact(
                    nextFactId(),
                    FactTypeId,
                    departureArgs,
                    StateCommitter.Provenance,
                    FactChannels.Backstory,
                    true,
                    plan.ClockEnd,
                    plan.StepIndex,
                    false,
                    null,
                    null));
            }
        }

        // D-621 Slice 2: a witness-resolved pair departure writes the perceived departure cue (kind=departure, loc=where
        // the wife went, scene=the encounter number). This is the cue follow/trail read for the non-concealed husband;
        // an unnoticed slip writes no cue and the search path is the next move.
        if (husbandWitness is { } departureWitness
            && IsDepartureBeat(storylet)
            && husbandWitness.Knowledge != HusbandWitness.KnowledgeMiss
            && !string.Equals(husbandWitness.SourceKind, "facade-surface", StringComparison.Ordinal))
        {
            var otherIdForDeparture = husbandWitness.OtherAgentId;
            var husbandLocForDeparture = husbandWitness.HusbandAgentId;
            if (workingLocations.TryGetValue(husbandLocForDeparture, out var husbandDepartureLoc)
                && !string.IsNullOrWhiteSpace(husbandDepartureLoc)
                && locations.Exists(husbandDepartureLoc)
                && workingLocations.TryGetValue(departureWitness.WifeAgentId, out var wifeDepartureLoc)
                && !string.IsNullOrWhiteSpace(wifeDepartureLoc)
                && locations.Exists(wifeDepartureLoc))
            {
                var departureHow = string.Equals(
                    departureWitness.Perception,
                    HusbandWitness.PerceptionHeard,
                    StringComparison.Ordinal)
                    ? Heard
                    : Saw;
                var approachable = string.Equals(husbandDepartureLoc, wifeDepartureLoc, StringComparison.Ordinal)
                    || locations.Adjacent(husbandDepartureLoc, "departure cue")
                        .Contains(wifeDepartureLoc, StringComparer.Ordinal)
                    || HasAudibleActPath(locations, husbandDepartureLoc, wifeDepartureLoc, null, 0);
                var departureArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandLocForDeparture,
                    ["b"] = departureWitness.WifeAgentId,
                    ["c"] = otherIdForDeparture,
                    ["how"] = departureHow,
                    ["source"] = plan.StepId,
                    ["kind"] = "departure",
                };
                if (approachable)
                {
                    departureArgs["loc"] = wifeDepartureLoc;
                }
                else
                {
                    departureArgs["loc"] = "unknown";
                }

                if (plan.Encounter is { } enc)
                {
                    departureArgs["scene"] = (decimal)enc.Number;
                }

                written.Add(new Fact(
                    nextFactId(),
                    FactTypeId,
                    departureArgs,
                    StateCommitter.Provenance,
                    FactChannels.Backstory,
                    true,
                    plan.ClockEnd,
                    plan.StepIndex,
                    false,
                    null,
                    null));
            }
        }

        foreach (var fact in stepFacts)
        {
            if (!fact.Truth
                || !string.Equals(fact.Channel, FactChannels.Public, StringComparison.Ordinal)
                || string.Equals(fact.Provenance, "Genesis", StringComparison.Ordinal))
            {
                continue;
            }

            var isPublicExchange = string.Equals(fact.FactTypeId, "courted", StringComparison.Ordinal)
                && isObservableExchangeStorylet;
            var isPublicPhysical = PublicPhysicalFactTypes.Contains(fact.FactTypeId);
            var isCoverSlipOrFail = string.Equals(fact.FactTypeId, FacadeCover.CoverChangeFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("how", out var rawChangeHow)
                && rawChangeHow is string changeHow
                && (string.Equals(changeHow, "slipped", StringComparison.Ordinal)
                    || string.Equals(changeHow, "failed", StringComparison.Ordinal)
                    // D-621 Q8: the approach to cover is public surface; a witnessed cover-take is observable.
                    || string.Equals(changeHow, "taken", StringComparison.Ordinal));
            var isNearDiscoverySighting = string.Equals(fact.FactTypeId, SceneBoundary.NearDiscoveryFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var rawNearA)
                && string.Equals(rawNearA as string, husbandId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var rawNearB)
                && string.Equals(rawNearB as string, wifeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("how", out var rawNearHow)
                && string.Equals(rawNearHow as string, Saw, StringComparison.Ordinal);
            if (!isPublicExchange && !isPublicPhysical && !isCoverSlipOrFail && !isNearDiscoverySighting)
            {
                continue;
            }

            var otherId = ResolveOtherInFact(fact, wifeId, state, plan);
            if (otherId is null)
            {
                continue;
            }

            if (!workingLocations.TryGetValue(otherId, out var otherLoc)
                || !string.Equals(otherLoc, wifeLoc, StringComparison.Ordinal))
            {
                continue;
            }

            var pairPlace = locations.Require(wifeLoc, "discovery observation");
            var dyadNoise = TryReadDyadNoise(state, wifeId, otherId);
            var rung = ResolveRung(fact, plan);
            var activeZoneId = !string.IsNullOrWhiteSpace(briefZoneId)
                ? briefZoneId
                : ResolveCommittedCoverZoneId(state.Facts, stepFacts, wifeId, otherId, plan.EncounterFrame?.CoverZoneId);
            var isFacadeCover = string.Equals(plan.Brief?.ActKind, "facade", StringComparison.Ordinal)
                || FacadeCover.IsFacadeScopedCover(state.Facts, wifeId, otherId);

            var how = ResolveWitnessHow(
                husbandId,
                wifeId,
                otherId,
                husbandLoc,
                pairPlace,
                locations,
                concealment,
                isPublicExchange,
                isFacadeCover,
                isNearDiscoverySighting,
                activeZoneId,
                dyadNoise,
                rung);
            if (husbandWitness is not null
                && husbandWitness.Knowledge != HusbandWitness.KnowledgeMiss
                && !string.Equals(husbandWitness.SourceKind, "facade-surface", StringComparison.Ordinal))
            {
                how = string.Equals(husbandWitness.Perception, HusbandWitness.PerceptionHeard, StringComparison.Ordinal)
                    ? Heard
                    : Saw;
            }

            if (how is null)
            {
                continue;
            }

            if (AlreadyRecorded(state.Facts, stepFacts, written, husbandId, wifeId, otherId, fact.FactId))
            {
                continue;
            }

            written.Add(new Fact(
                nextFactId(),
                FactTypeId,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = husbandId,
                    ["b"] = wifeId,
                    ["c"] = otherId,
                    ["how"] = how,
                    ["source"] = fact.FactId,
                    ["kind"] = fact.FactTypeId,
                    ["loc"] = wifeLoc,
                    ["scene"] = plan.Encounter is { } factEncounter
                        ? (object)(decimal)factEncounter.Number
                        : (object)0m,
                },
                StateCommitter.Provenance,
                FactChannels.Backstory,
                true,
                plan.ClockEnd,
                plan.StepIndex,
                false,
                null,
                null));
        }

        // D-621 R3: a witnessed courtship/approach beat grounds an observation even when the beat's own Public fact is
        // not one of the legacy physical types (om.flirt, wife.flirt, om.pursue). This is the general public-surface
        // path; world/ambient beats with no interaction tag are excluded.
        if (written.Count == 0
            && husbandWitness is { } publicWitness
            && publicWitness.Knowledge != HusbandWitness.KnowledgeMiss
            && !string.Equals(publicWitness.SourceKind, "facade-surface", StringComparison.Ordinal)
            && IsWitnessInteractionStorylet(storylet))
        {
            var publicHow = string.Equals(publicWitness.Perception, HusbandWitness.PerceptionHeard, StringComparison.Ordinal)
                ? Heard
                : Saw;
            var publicArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = husbandId,
                ["b"] = wifeId,
                ["c"] = publicWitness.OtherAgentId,
                ["how"] = publicHow,
                ["source"] = plan.StepId,
                ["kind"] = "public-exchange",
                ["loc"] = workingLocations[wifeId]!,
            };
            if (plan.Encounter is { } publicEncounter)
            {
                publicArgs["scene"] = (decimal)publicEncounter.Number;
            }

            written.Add(new Fact(
                nextFactId(),
                FactTypeId,
                publicArgs,
                StateCommitter.Provenance,
                FactChannels.Backstory,
                true,
                plan.ClockEnd,
                plan.StepIndex,
                false,
                null,
                null));
        }

        return written;
    }

    private static bool IsWitnessInteractionStorylet(Storylet storylet)
        => storylet.Tags.Contains(ObservablePublicExchangeTag, StringComparer.Ordinal)
            || storylet.Tags.Contains("witness:public-surface", StringComparer.Ordinal)
            || storylet.Tags.Contains("content:flirt", StringComparer.Ordinal)
            || storylet.Tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || storylet.Tags.Contains("agenda:opportunity", StringComparer.Ordinal);

    /// <summary>
    /// True when the journal already holds a committed <c>observed-interaction</c> record for this husband and wife.
    /// Shared by <see cref="AffairSuspicion"/> so trace/pattern evidence cannot open discovery without observation.
    /// </summary>
    public static bool HasObservedInteraction(IReadOnlyList<Fact> facts, string husbandId, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        foreach (var fact in facts)
        {
            if (fact.Truth
                && string.Equals(fact.FactTypeId, FactTypeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var first) && first is string a
                && string.Equals(a, husbandId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var second) && second is string b
                && string.Equals(b, wifeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Single spatial sound-path check shared by commit-time observation and <c>discovery.near-catch</c> selection:
    /// the husband must be in an adjacent room (never the same room, never non-adjacent) and the pair's room's
    /// authored <see cref="FrameBands.Audibility(SoundBand, decimal?, int)"/> must reach <see cref="SoundBand.Carries"/>.
    /// </summary>
    public static bool HasAudibleActPath(
        LocationMap locations,
        string husbandLocationId,
        string pairLocationId,
        decimal? dyadNoise,
        int rung)
    {
        ArgumentNullException.ThrowIfNull(locations);
        if (string.IsNullOrWhiteSpace(husbandLocationId)
            || string.IsNullOrWhiteSpace(pairLocationId)
            || string.Equals(husbandLocationId, pairLocationId, StringComparison.Ordinal)
            || !locations.Exists(husbandLocationId)
            || !locations.Exists(pairLocationId))
        {
            return false;
        }

        if (!locations.Adjacent(husbandLocationId, "discovery sound path").Contains(pairLocationId, StringComparer.Ordinal))
        {
            return false;
        }

        var pairPlace = locations.Require(pairLocationId, "discovery sound path");
        if (!FrameBands.TryParseSound(pairPlace.Sound, out var placeSound))
        {
            return false;
        }

        return FrameBands.Audibility(placeSound, dyadNoise, rung) == SoundBand.Carries;
    }

    /// <summary>
    /// True when the place has a complete authored <see cref="RoomGraph"/> with at least one husband vantage that
    /// holds a <c>clear</c> or <c>partial</c> sightline to the active cover zone (if any) or to the pair's target in
    /// the room. Bare co-location without a non-blocked authored sightline returns false.
    /// </summary>
    public static bool HasVisualSightline(LocationDefinition place, string? activeCoverZoneId)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (!RoomGraph.IsComplete(place) || place.Sightlines is null)
        {
            return false;
        }

        var husbandVantages = RoomGraph.VantagesOf(place, DramaRoles.Husband);
        if (husbandVantages.Count == 0)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(activeCoverZoneId))
        {
            foreach (var vantage in husbandVantages)
            {
                var line = RoomGraph.Between(place, vantage.Id, activeCoverZoneId);
                if (line is not null && IsVisibleState(line.State))
                {
                    return true;
                }
            }

            return false;
        }

        var pairTargetIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var vantage in RoomGraph.VantagesOf(place, DramaRoles.Wife))
        {
            pairTargetIds.Add(vantage.Id);
        }

        foreach (var vantage in RoomGraph.VantagesOf(place, DramaRoles.Other))
        {
            pairTargetIds.Add(vantage.Id);
        }

        if (pairTargetIds.Count == 0)
        {
            return false;
        }

        foreach (var vantage in husbandVantages)
        {
            foreach (var targetId in pairTargetIds)
            {
                var line = RoomGraph.Between(place, vantage.Id, targetId);
                if (line is not null && IsVisibleState(line.State))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string? ResolveWitnessHow(
        string husbandId,
        string wifeId,
        string otherId,
        string husbandLocationId,
        LocationDefinition pairPlace,
        LocationMap locations,
        ConcealmentState concealment,
        bool isPublicExchange,
        bool isFacadeCover,
        bool isNearDiscoverySighting,
        string? activeCoverZoneId,
        decimal? dyadNoise,
        int rung)
    {
        if (string.Equals(husbandLocationId, pairPlace.Id, StringComparison.Ordinal))
        {
            var canPerceiveBoth = concealment.Perceives(husbandId, wifeId)
                && concealment.Perceives(husbandId, otherId);
            if (!canPerceiveBoth)
            {
                // D-601: in a same-room covered facade, a partial/clear authored sightline to the active cover zone
                // (or an authored sightline turned toward the cover on a same-room near-discovery) keeps risk live
                // without breaking D-592's spatial grounding requirement.
                if (isFacadeCover && !string.IsNullOrWhiteSpace(activeCoverZoneId))
                {
                    if (HasVisualSightline(pairPlace, activeCoverZoneId))
                    {
                        return Saw;
                    }

                    if (isNearDiscoverySighting && HasAuthoredCoverSightline(pairPlace, activeCoverZoneId))
                    {
                        return Saw;
                    }
                }

                return null;
            }

            if (HasVisualSightline(pairPlace, activeCoverZoneId))
            {
                return Saw;
            }

            if (isPublicExchange
                && FrameBands.TryParseSound(pairPlace.Sound, out var placeSound)
                && placeSound is SoundBand.Muffled or SoundBand.Carries)
            {
                return Heard;
            }

            return null;
        }

        return HasAudibleActPath(locations, husbandLocationId, pairPlace.Id, dyadNoise, rung)
            ? Heard
            : null;
    }

    private static bool IsDepartureBeat(Storylet storylet)
        => storylet.Tags.Contains("content:relocation", StringComparer.Ordinal);

    private static bool HasAuthoredCoverSightline(LocationDefinition place, string activeCoverZoneId)
    {
        if (!RoomGraph.IsComplete(place) || place.Sightlines is null)
        {
            return false;
        }

        foreach (var vantage in RoomGraph.VantagesOf(place, DramaRoles.Husband))
        {
            if (RoomGraph.Between(place, vantage.Id, activeCoverZoneId) is not null)
            {
                return true;
            }
        }

        return false;
    }

    private static string? ResolveCommittedCoverZoneId(
        IReadOnlyList<Fact> priorFacts,
        IReadOnlyList<Fact> stepFacts,
        string wifeId,
        string otherId,
        string? frameCoverZoneId)
    {
        string? zoneId = null;
        foreach (var list in new[] { priorFacts, stepFacts })
        {
            foreach (var fact in list)
            {
                if (!fact.Truth
                    || !string.Equals(fact.FactTypeId, FacadeCover.CoverFactType, StringComparison.Ordinal))
                {
                    continue;
                }

                var a = fact.Args.TryGetValue("a", out var rawA) ? rawA as string : null;
                var b = fact.Args.TryGetValue("b", out var rawB) ? rawB as string : null;
                var matchesPair = (string.Equals(a, wifeId, StringComparison.Ordinal) && string.Equals(b, otherId, StringComparison.Ordinal))
                    || (string.Equals(b, wifeId, StringComparison.Ordinal) && string.Equals(a, otherId, StringComparison.Ordinal));
                if (!matchesPair)
                {
                    continue;
                }

                if (fact.Args.TryGetValue("kind", out var rawKind)
                    && string.Equals(rawKind as string, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (fact.Args.TryGetValue(FacadeCover.ZoneIdArg, out var rawZone)
                    && rawZone is string text
                    && !string.IsNullOrWhiteSpace(text))
                {
                    zoneId = text;
                }
            }
        }

        return zoneId is not null ? zoneId : frameCoverZoneId;
    }

    private static bool IsVisibleState(string state) =>
        string.Equals(state, "clear", StringComparison.Ordinal)
        || string.Equals(state, "partial", StringComparison.Ordinal);

    private static string? ResolveRole(StepPlan plan, DramaState state, string role)
    {
        if (plan.RoleBindings.TryGetValue(role, out var bound) && state.Agents.ContainsKey(bound))
        {
            return bound;
        }

        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static string? ResolveOtherInFact(Fact fact, string wifeId, DramaState state, StepPlan plan)
    {
        var a = fact.Args.TryGetValue("a", out var first) ? first as string : null;
        var b = fact.Args.TryGetValue("b", out var second) ? second as string : null;

        if (string.Equals(a, wifeId, StringComparison.Ordinal) && IsOther(b, state))
        {
            return b;
        }

        if (string.Equals(b, wifeId, StringComparison.Ordinal) && IsOther(a, state))
        {
            return a;
        }

        if (string.Equals(fact.FactTypeId, "facade-held", StringComparison.Ordinal)
            && string.Equals(a, wifeId, StringComparison.Ordinal)
            && plan.RoleBindings.TryGetValue(DramaRoles.Other, out var boundOther)
            && IsOther(boundOther, state))
        {
            return boundOther;
        }

        if (string.Equals(fact.FactTypeId, SceneBoundary.NearDiscoveryFactType, StringComparison.Ordinal)
            && string.Equals(b, wifeId, StringComparison.Ordinal))
        {
            foreach (var binding in DramaRoles.OtherBindings(plan.RoleBindings))
            {
                if (IsOther(binding.Value, state))
                {
                    return binding.Value;
                }
            }
        }

        return null;
    }

    private static bool IsOther(string? agentId, DramaState state) =>
        agentId is not null
        && state.Agents.TryGetValue(agentId, out var agent)
        && string.Equals(agent.Role, DramaRoles.Other, StringComparison.Ordinal);

    private static decimal? TryReadDyadNoise(DramaState state, string wifeId, string otherId)
    {
        foreach (var dyad in state.Dyads.Values)
        {
            if (((string.Equals(dyad.A, wifeId, StringComparison.Ordinal)
                  && string.Equals(dyad.B, otherId, StringComparison.Ordinal))
                 || (string.Equals(dyad.A, otherId, StringComparison.Ordinal)
                     && string.Equals(dyad.B, wifeId, StringComparison.Ordinal)))
                && dyad.Dims.TryGetValue("noise", out var noise))
            {
                return noise;
            }
        }

        return null;
    }

    private static int ResolveRung(Fact fact, StepPlan plan)
    {
        if (fact.Args.TryGetValue("rung", out var raw) && raw is decimal d)
        {
            return (int)d;
        }

        if (raw is int i)
        {
            return i;
        }

        return plan.Rung;
    }

    private static bool AlreadyRecorded(
        IReadOnlyList<Fact> priorFacts,
        IReadOnlyList<Fact> stepFacts,
        IReadOnlyList<Fact> written,
        string husbandId,
        string wifeId,
        string otherId,
        string sourceFactId)
    {
        foreach (var list in new[] { priorFacts, stepFacts, written })
        {
            foreach (var fact in list)
            {
                if (string.Equals(fact.FactTypeId, FactTypeId, StringComparison.Ordinal)
                    && fact.Args.TryGetValue("a", out var a) && Equals(a, husbandId)
                    && fact.Args.TryGetValue("b", out var b) && Equals(b, wifeId)
                    && fact.Args.TryGetValue("c", out var c) && Equals(c, otherId)
                    && fact.Args.TryGetValue("source", out var s) && Equals(s, sourceFactId))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
