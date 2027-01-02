using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-168 (2026-12-03, operator-approved): an agent's goal. The other man's goal is sex with the wife; the wife's is
/// her own satisfaction (and not being caught); the husband's is his agenda. The goal is authored content in time
/// (weights in the pack); this type is only the identity of the goal, never a beat.
/// </summary>
public sealed record AgentGoal(string Kind, string? TargetRole);

/// <summary>The three goals the first pass implements. The pack supplies the weights and the dimensions they read.</summary>
public static class AgentGoals
{
    public const string PursueSex = "pursue-sex";
    public const string OwnPleasure = "own-pleasure";
    public const string HisAgenda = "his-agenda";

    public static AgentGoal ForRole(string role)
    {
        if (DramaRoles.IsOtherMan(role))
        {
            return new AgentGoal(PursueSex, DramaRoleNames.Wife);
        }

        return role switch
        {
            DramaRoleNames.Wife => new AgentGoal(OwnPleasure, DramaRoleNames.Other),
            DramaRoleNames.Husband => new AgentGoal(HisAgenda, DramaRoleNames.Wife),
            _ => new AgentGoal(HisAgenda, null),
        };
    }
}

/// <summary>A role name, kept here so the policy does not depend on the payload role list.</summary>
public static class DramaRoleNames
{
    public const string Wife = "wife";
    public const string Husband = "husband";
    public const string Other = "other";
}

/// <summary>One eligible storylet for one agent, with the numbers the selector already computed for it.</summary>
public sealed record AgentCandidate(
    StoryletEntry Entry,
    SortedDictionary<string, string> Bindings,
    decimal Interest,
    decimal IntentionStrength,
    decimal Salience,
    bool ServesIntent = false,
    bool ServesRouteForBlockedAct = false,
    decimal? PartnerArousal = null,
    /// <summary>
    /// D-555: the crossing utility multiplier for this candidate's crossed pair (1 when uncrossed, not in a named set,
    /// or an act). It scales the live utility so the D-283 crossing shift reaches the agent pick.
    /// </summary>
    decimal CrossingBias = 1m);

/// <summary>
/// One agent's turn: who it is, its goal, the candidate storylets it could take, and its own dimensions (the caller
/// snapshots them; the policy never reads the world directly, so a missing dimension is the caller's failure, not a
/// silent fallback here).
/// </summary>
public sealed record AgentPolicyInput(
    string AgentId,
    string Role,
    AgentGoal Goal,
    IReadOnlyList<AgentCandidate> Candidates,
    IReadOnlyDictionary<string, decimal> Dimensions,
    DirectorPolicySettings Policy,
    decimal? ManagerUrgency = null,
    /// <summary>
    /// D-458 (2026-12-18): the seeded uniform draw that breaks an equal-utility tie. Null for callers that do not run
    /// the seeded agent path (fixtures/previews): those keep the first-wins (catalog) order.
    /// </summary>
    decimal? Tiebreak = null,
    /// <summary>
    /// D-462/D-518: the act currently open in the encounter (its intimacy-step code), or null. A candidate with the
    /// same code gets <see cref="OpenActContinuation"/>. This is not a rung-order or repeat gate: a different act stays
    /// legal and can win on its own alignment/state, and no "next rung" is forced.
    /// </summary>
    string? OpenActCode = null,
    /// <summary>
    /// D-476/D-518: the tone of the open act (the newest <c>act-register</c> kind), when one is recorded. A candidate
    /// with the same code AND tone gets <see cref="RegisterContinuation"/>. Other tones and the base act remain legal.
    /// </summary>
    string? OpenActRegister = null,
    /// <summary>
    /// D-508: whether the pair's advance state lets this agent prefer an act over another approach. False is the
    /// pre-advance default; the opening gate, not hidden utility defaults, is what keeps contact from skipping the
    /// other man's own overture. D-560: the display-clearing branch is scene-scoped (it ends at the scene close), so
    /// after a close the next encounter opens on the pair's lead-up, not on a stale act preference.
    /// </summary>
    bool MayPreferAct = false,
    /// <summary>
    /// D-520: while a taken display owes the other man's response, his proposal must be one of the eligible
    /// <c>advance-started</c> overtures. This is not category precedence or a forced act: it is the specific answer
    /// to the display exchange, and each overture's own outcome can still be a refusal or no answer.
    /// </summary>
    bool MayAnswerDisplayResponse = false,
    /// <summary>
    /// Distinct committed steps already landed for <see cref="OpenActCode"/> in the current open encounter; bounds
    /// <see cref="AgentPolicy.OpenActContinuation"/> against <see cref="DirectorPolicySettings.MaxOpenActContinuationBeats"/>.
    /// </summary>
    int OpenActBeats = 1,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-12-26): the accepted-advance act preference per other man, keyed by agent id; null for
    /// callers that do not assemble it (fixtures/previews), which then use <see cref="MayPreferAct"/> for every man.
    /// </summary>
    IReadOnlyDictionary<string, bool>? MayPreferActByOther = null,
    /// <summary>
    /// D-226 / D-558: the open encounter frame's duration intent (<see cref="DurationIntentKind.Urgent"/> for a brief
    /// quickie, <see cref="DurationIntentKind.Ordinary"/> for some time, <see cref="DurationIntentKind.Lingering"/> for
    /// a long encounter), or null when no encounter frame is open. Combined with live urgency/arousal to prefer the
    /// right act band without restoring a hard ladder.
    /// </summary>
    DurationIntentKind? DurationIntent = null,
    /// <summary>
    /// D-459 / D-558: counts of recently landed act families (<see cref="AgentPolicy.ActFamilyKey"/>) in the rolling
    /// <see cref="DirectorPolicySettings.RecentActFamilyWindow"/> window. Penalizes recently played families when not
    /// in an active D-519 continuation beat so multi-code families (e.g. grinding 1g/2e/4c) do not loop.
    /// </summary>
    IReadOnlyDictionary<string, int>? RecentActFamilyCounts = null,
    /// <summary>D-628: persisted encounter-route thresholds and alignment.</summary>
    RouteSettings? RoutePolicy = null);

/// <summary>What an agent decided: one storylet, its utility and urgency, and the goal it served.</summary>
public sealed record AgentProposal(
    string AgentId,
    AgentCandidate Candidate,
    decimal Utility,
    decimal Urgency,
    AgentGoal Goal);

/// <summary>
/// THE AGENT POLICY (D-168). Pure: the agent's own goal and dimensions, the candidates it can take, and the manager's
/// bias. It returns one proposal or null (the agent chooses to do nothing). It never sees the whole story.
/// <para>
/// utility = goal-alignment × urgency × feasibility × manager bias × continuation preference × crossing bias (D-555:
/// the D-283 multiplier for the named court/direct/invitation sets, 1 otherwise). Feasibility is a risk
/// reading against the agent's risk tolerance for acts (a public act is harder for a cautious agent); the world's
/// eligibility has already removed the illegal actions, so this is preference, not law. The continuation preference
/// keeps the open act from being re-drawn every beat; it does not rank rungs, force an act, or exclude the legal menu.
/// </para>
/// </summary>
public static class AgentPolicy
{
    /// <summary>An agent below this utility would rather do nothing than act.</summary>
    public const decimal DefaultThreshold = 0.15m;

    /// <summary>
    /// D-462/D-518: the open act is continuity, not a rung ladder. It prevents a re-draw of the same act every beat;
    /// it does not make a different act ineligible or force the next act.
    /// </summary>
    public const decimal OpenActContinuation = 1.25m;

    /// <summary>D-476/D-518: the open act's tone is carried with its code; a tone variant is not a new act.</summary>
    public const decimal RegisterContinuation = 1.10m;

    /// <summary>D-458: the RNG stream the equal-utility tiebreak draws come from; its own stream, never the selector's.</summary>
    public const string TiebreakStream = "director.agent-tiebreak";

    /// <summary>
    /// D-458 (operator, 2026-12-18: "seeded tiebreak"): the seeded uniform draw an agent uses to break an equal-utility
    /// tie. The caller passes the state's next index for <see cref="TiebreakStream"/> and journals the returned draw, so
    /// a replay reproduces it and the state's RNG counter advances like every other draw.
    /// </summary>
    public static RngDraw TiebreakDraw(ulong sessionSeed, long index)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent tiebreak: negative draw index {index}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, TiebreakStream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        return new RngDraw(TiebreakStream, index, value, "agent-tiebreak");
    }

    public static AgentProposal? Propose(
        AgentPolicyInput input,
        decimal managerBias = 1m,
        decimal threshold = DefaultThreshold)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Policy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "AgentPolicy: EngineSettings.director is required; director utility and urgency bounds have no code defaults.");
        }

        var maxContinuationBeats = input.Policy.RequireMaxOpenActContinuationBeats();
        var recentActFamilyWindow = input.Policy.RequireRecentActFamilyWindow();
        var recentActFamilyPenalty = input.Policy.RequireRecentActFamilyPenalty();
        var recentActFamilyPenaltyFloor = input.Policy.RequireRecentActFamilyPenaltyFloor();
        var actBandFitSpread = input.Policy.RequireActBandFitSpread();
        var actBandFitFloor = input.Policy.RequireActBandFitFloor();
        _ = input.Policy.RequireHesitantMaxWifeArousal();

        if (input.Candidates.Count == 0)
        {
            return null;
        }

        var urgency = Urgency(input);
        var targetBand = TargetBand(input.DurationIntent, urgency);
        var tied = new List<(AgentCandidate Candidate, decimal Utility, decimal Urgency)>();
        var candidates = input.MayAnswerDisplayResponse
            ? input.Candidates.Where(candidate =>
            {
                var role = candidate.Entry.Payload.Initiator?.Role;
                return role is not null
                    && candidate.Bindings.TryGetValue(role, out var boundId)
                    && string.Equals(boundId, input.AgentId, StringComparison.Ordinal)
                    && DisplayResponseState.WritesAdvanceStarted(candidate.Entry, role);
            }).ToList()
            : input.Candidates;
        if (candidates.Count == 0)
        {
            return null;
        }

        var priced = new List<(AgentCandidate Candidate, decimal BaseUtility, decimal EffectiveUrgency)>(candidates.Count);
        foreach (var candidate in candidates)
        {
            // §12: the manager's goal is a floor for a candidate that SERVES the encounter, so the encounter's urgency
            // (the intent's 0.70) is not outranked by the agent's own pursuit (the other's 0.83). The scheduler's filter
            // is still the guarantee; this is the tiebreaker where the non-act is still legal.
            var effectiveUrgency = candidate.ServesIntent && input.ManagerUrgency is { } managerUrgency
                ? Math.Max(urgency, managerUrgency)
                : urgency;
            priced.Add((
                candidate,
                Alignment(input, candidate) * effectiveUrgency * Feasibility(input, candidate) * managerBias,
                effectiveUrgency));
        }

        // D-522: continuation is a preference among the ACT choices, not a multiplier that overrides the actor's state
        // in a choice between an act and a non-act. In session 703f6f21 the wife's display.pretends base (0.96178) was
        // already above the open touch's base (0.80199); the D-519 continuation (1.25 x 1.10) lifted the touch over it
        // and the second touch won. The state decides act vs display; the open act/register preference is applied only
        // when the act is at least as aligned as the best non-act candidate. An act with a better base still gets the
        // preference; a better-aligned display/approach/conceal beat is not overridden.
        var bestNonAct = 0m;
        var maxActInterest = 0m;
        var maxActPartnerArousal = 0m;
        var maxActPreference = 0m;
        var maxNonActPartnerArousalByStorylet = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var isWife = string.Equals(input.Role, DramaRoles.Wife, StringComparison.Ordinal);
        foreach (var item in priced)
        {
            if (IsAct(item.Candidate.Entry.Payload))
            {
                if (item.Candidate.Interest > maxActInterest)
                {
                    maxActInterest = item.Candidate.Interest;
                }

                var pref = RawActPreference(
                    ActRungs.CodeOf(item.Candidate.Entry.Payload),
                    targetBand,
                    actBandFitSpread,
                    actBandFitFloor,
                    recentActFamilyWindow,
                    recentActFamilyPenalty,
                    recentActFamilyPenaltyFloor,
                    input.RecentActFamilyCounts);
                if (pref > maxActPreference)
                {
                    maxActPreference = pref;
                }

                if (isWife
                    && item.Candidate.PartnerArousal is { } actPartnerArousal
                    && actPartnerArousal > maxActPartnerArousal)
                {
                    maxActPartnerArousal = actPartnerArousal;
                }
            }
            else
            {
                if (item.BaseUtility > bestNonAct)
                {
                    bestNonAct = item.BaseUtility;
                }

                if (isWife && item.Candidate.PartnerArousal is { } nonActPartnerArousal)
                {
                    if (!maxNonActPartnerArousalByStorylet.TryGetValue(item.Candidate.Entry.Id, out var currentMax)
                        || nonActPartnerArousal > currentMax)
                    {
                        maxNonActPartnerArousalByStorylet[item.Candidate.Entry.Id] = nonActPartnerArousal;
                    }
                }
            }
        }

        foreach (var item in priced)
        {
            var candidate = item.Candidate;
            var isAct = IsAct(candidate.Entry.Payload);
            var candidateCode = ActRungs.CodeOf(candidate.Entry.Payload);
            var mayContinue = isAct
                && item.BaseUtility >= bestNonAct
                && input.OpenActBeats <= maxContinuationBeats;
            var continuation = 1m;
            if (mayContinue
                && input.OpenActCode is { Length: > 0 } openCode
                && string.Equals(candidateCode, openCode, StringComparison.Ordinal))
            {
                continuation = OpenActContinuation;
            }

            var registerContinuation = 1m;
            if (mayContinue
                && input.OpenActRegister is { Length: > 0 } openRegister
                && string.Equals(candidateCode, input.OpenActCode, StringComparison.Ordinal)
                && string.Equals(ContractBuilder.RegisterKindOf(candidate.Entry.Payload), openRegister, StringComparison.Ordinal))
            {
                registerContinuation = RegisterContinuation;
            }

            var interestFactor = 1m;
            if (isAct && maxActInterest > 0m)
            {
                var ratio = candidate.Interest / maxActInterest;
                if (ratio < 0m)
                {
                    ratio = 0m;
                }
                else if (ratio > 1m)
                {
                    ratio = 1m;
                }

                interestFactor = 0.95m + (0.05m * ratio);
            }

            var partnerArousalFactor = 1m;
            if (isWife && continuation == 1m)
            {
                if (candidate.PartnerArousal is { } candidatePartnerArousal)
                {
                    var maxPartnerArousal = 0m;
                    if (isAct)
                    {
                        maxPartnerArousal = maxActPartnerArousal;
                    }
                    else if (maxNonActPartnerArousalByStorylet.TryGetValue(candidate.Entry.Id, out var storyletMax))
                    {
                        maxPartnerArousal = storyletMax;
                    }

                    if (maxPartnerArousal > 0m)
                    {
                        var partnerRatio = candidatePartnerArousal / maxPartnerArousal;
                        if (partnerRatio < 0m)
                        {
                            partnerRatio = 0m;
                        }
                        else if (partnerRatio > 1m)
                        {
                            partnerRatio = 1m;
                        }

                        partnerArousalFactor = 0.96m + (0.04m * partnerRatio);
                    }
                }
                else if (candidate.Bindings.TryGetValue(DramaRoles.Other, out var missingPartnerId)
                    && !candidate.Bindings.ContainsKey("other2")
                    && DramaRoles.OtherBindings(candidate.Bindings).Count == 1
                    && (isAct ? maxActPartnerArousal > 0m : maxNonActPartnerArousalByStorylet.ContainsKey(candidate.Entry.Id)))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"AgentPolicy: candidate '{candidate.Entry.Id}' for partner '{missingPartnerId}' is missing 'affect.arousal' while sibling wife candidates supply partner arousal.");
                }
            }

            var actPreferenceFactor = 1m;
            if (isAct && continuation == 1m && maxActPreference > 0m)
            {
                var rawPreference = RawActPreference(
                    candidateCode,
                    targetBand,
                    actBandFitSpread,
                    actBandFitFloor,
                    recentActFamilyWindow,
                    recentActFamilyPenalty,
                    recentActFamilyPenaltyFloor,
                    input.RecentActFamilyCounts);
                actPreferenceFactor = rawPreference / maxActPreference;
            }

            var utility = item.BaseUtility
                * continuation
                * registerContinuation
                * interestFactor
                * partnerArousalFactor
                * actPreferenceFactor
                * candidate.CrossingBias;
            if (tied.Count == 0 || utility > tied[0].Utility)
            {
                tied.Clear();
                tied.Add((candidate, utility, item.EffectiveUrgency));
            }
            else if (utility == tied[0].Utility)
            {
                tied.Add((candidate, utility, item.EffectiveUrgency));
            }
        }

        if (tied.Count == 0 || tied[0].Utility < threshold)
        {
            return null;
        }

        // D-458 (operator, 2026-12-18: "seeded tiebreak"): an equal-utility tie is broken by the seeded agent-tiebreak
        // draw, not by candidate order. The catalog is alphabetical, so the old first-wins loop made the first act win
        // every tie (session d568ec45 step 31: grind/kiss/neck/touch stayed tied across beats). A fixture/preview with no
        // draw keeps the first-wins order.
        var chosen = tied[0];
        if (tied.Count > 1 && input.Tiebreak is { } draw)
        {
            var index = Math.Clamp((int)Math.Floor(draw * tied.Count), 0, tied.Count - 1);
            chosen = tied[index];
        }

        return new AgentProposal(input.AgentId, chosen.Candidate, chosen.Utility, chosen.Urgency, input.Goal);
    }

    /// <summary>
    /// Act goal alignment. The finish is still the top; HIS acts (the ones that open his finish) stay ahead of HER acts.
    /// D-462 removed higher-rung preference. D-518 keeps the D-462/D-476 open-act/register continuity preference (not a
    /// rung lock) and removes only the old every-third-beat forced-act reservation.
    /// </summary>
    private static bool IsAct(Storylet storylet)
        => storylet.Tags.Contains("ladder", StringComparer.Ordinal)
            || storylet.Tags.Contains("finish", StringComparer.Ordinal);

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-12-26): the act preference is a property of the (wife, man) pair, so a candidate binding
    /// exactly one other man is priced against that man, not the single pair the scene is about. Group/multi-partner
    /// candidates keep the scene-pair value; an unassembled map falls back to it.
    /// </summary>
    private static bool MayPreferActFor(AgentPolicyInput input, AgentCandidate candidate)
    {
        if (input.MayPreferActByOther is not { Count: > 0 } byOther)
        {
            return input.MayPreferAct;
        }

        var partners = DramaRoles.OtherBindings(candidate.Bindings);
        if (partners.Count != 1)
        {
            // Group/multi-partner beats keep the scene-pair preference; the per-man map only resolves a single man.
            return input.MayPreferAct;
        }

        return byOther.TryGetValue(partners[0].Value, out var single) ? single : input.MayPreferAct;
    }

    private static decimal Alignment(AgentPolicyInput input, AgentCandidate candidate)
    {
        var storylet = candidate.Entry.Payload;
        var tags = storylet.Tags;
        var isFinish = tags.Contains("finish", StringComparer.Ordinal);
        var isAct = IsAct(storylet);
        var has = (string tag) => tags.Contains(tag, StringComparer.Ordinal);
        var routeCandidate = candidate.Entry.Id is "cover.pair.take"
            or "brief.slip-away.talk"
            or "brief.slip-away"
            or "brief.slip-away.hungry"
            or "brief.slip-away.escaping"
            or "world.commit.a-private-room";
        if (routeCandidate
            && input.RoutePolicy is null
            && string.Equals(storylet.Initiator.Role, DramaRoles.Wife, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Wife route candidate '{candidate.Entry.Id}' requires EngineSettings.routes alignment.");
        }
        if (string.Equals(storylet.Initiator.Role, DramaRoles.Wife, StringComparison.Ordinal)
            && input.RoutePolicy is { } routePolicy)
        {
            var routeAlignment = candidate.Entry.Id switch
            {
                "cover.pair.take" => routePolicy.CoverRouteAlignment,
                "brief.slip-away.talk" => routePolicy.TalkSlipRouteAlignment,
                "brief.slip-away" or "brief.slip-away.hungry" or "brief.slip-away.escaping"
                    => routePolicy.WillingSlipRouteAlignment,
                "world.commit.a-private-room" => routePolicy.PrivateRoomRouteAlignment,
                _ => (decimal?)null,
            };
            if (routeAlignment is { } alignment)
            {
                return alignment;
            }
        }
        return input.Goal.Kind switch
        {
            // D-443/D-467/D-508: either side pursues. An available act is preferred over a SECOND approach only after an
            // accepted advance or the display-clearing overture, and both preferences are scene-scoped (D-560: a close
            // resets them, so the next encounter opens on the pair's lead-up); before that, the non-contact overture
            // keeps its own utility and the opening gate withholds contact. The act is never a universal pre-scene
            // preference.
            AgentGoals.PursueSex => isFinish ? 1.0m
                : isAct && MayPreferActFor(input, candidate) ? 1.10m
                : isAct && !string.IsNullOrWhiteSpace(input.OpenActCode) ? 1.10m
                : isAct ? 0.15m
                : has("agenda:pursue") || has("agenda:opportunity") ? 0.85m
                : 0.15m,
            AgentGoals.OwnPleasure => isAct ? 0.90m
                : has("content:display") ? DisplayAlignment(input.Dimensions, input.Policy)
                : has("agenda:attention-seeking") ? 0.70m
                : has("agenda:conceal") ? 0.60m
                : 0.20m,
            _ => HusbandAlignment(has, candidate.Entry.Id, input.Dimensions, input.Policy),
        };
    }

    /// <summary>
    /// D-613 (2026-12-30, operator: the husband's alignment should scale — his beats reflect his stance). The husband's
    /// aligned base is no longer one flat constant over ten tags. It scales per stance family on the dimension that
    /// family's storylets already read: watching on voyeurism, facilitating (open and covert) on encouragement/compersion,
    /// participating on compersion, couple/presence on attachment, confront on assertiveness/humiliation. The family is
    /// resolved by most-specific wins (a content tag outranks an agenda tag; within the same specificity the family order
    /// decides; stag.joins is the operator-mapped participating special case). A missing dimension must be present in the
    /// agent state. The old flat list's agenda:intimacy is deliberately not an aligned tag here: verified against the
    /// 2026-12-30 pack, no husband-initiated storylet carries it without a content tag that maps it into a family; a
    /// candidate aligned only by it scores unaligned.
    /// </summary>
    private static decimal HusbandAlignment(
        Func<string, bool> has,
        string entryId,
        IReadOnlyDictionary<string, decimal> dims,
        DirectorPolicySettings policy)
    {
        // Most-specific first: content tags outrank agenda tags; within a tier the family order decides.
        // D-621 IG-06: the oblivious interrupt is an authored reserved event. Its utility must not fall through as an
        // unaligned zero; more obliviousness (lower perceptiveness) makes the walk-in more likely.
        if (has("content:interrupt") || has("agenda:oblivious"))
            return Scale(
                policy,
                100m - RequireDimension(dims, "disposition.perceptiveness"),
                policy.HusbandWatchingScale);
        if (has("content:watch"))
            return Scale(policy, RequireDimension(dims, "disposition.voyeurism"), policy.HusbandWatchingScale);
        if (entryId == "stag.joins")                                    // operator map: the join is participating
            return Scale(policy, ParticipateDim(dims), policy.HusbandParticipatingScale);
        if (has("content:facilitate"))
            // Open = the stag arrangement (agenda:encourage). Covert = secret facilitation (agenda:watchful),
            // incl. humiliate.admit-it. theme:stag-vixen is on BOTH families and cannot discriminate.
            return has("agenda:encourage")
                ? Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateOpenScale)
                : Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateCovertScale);
        if (has("content:group"))
            return Scale(policy, ParticipateDim(dims), policy.HusbandParticipatingScale);
        if (has("content:boundary"))
            return Scale(policy, RequireDimension(dims, "disposition.attachment"), policy.HusbandCoupleScale);
        if (has("agenda:watchful"))
            return Scale(policy, RequireDimension(dims, "disposition.voyeurism"), policy.HusbandWatchingScale);
        if (has("agenda:encourage"))                                    // husband.encourage — the covert encourage
            return Scale(policy, FacilitateDim(dims), policy.HusbandFacilitateCovertScale);
        if (has("agenda:couple-time") || has("agenda:guard"))
            return Scale(policy, RequireDimension(dims, "disposition.attachment"), policy.HusbandCoupleScale);
        if (has("agenda:confront"))
            return Scale(policy, ConfrontDim(dims), policy.HusbandConfrontScale);

        return policy.HusbandUnalignedUtility;
    }

    private static decimal FacilitateDim(IReadOnlyDictionary<string, decimal> dims)
        => Math.Max(RequireDimension(dims, "disposition.encouragement"), RequireDimension(dims, "disposition.compersion"));

    private static decimal ParticipateDim(IReadOnlyDictionary<string, decimal> dims)
        => RequireDimension(dims, "disposition.compersion");

    private static decimal ConfrontDim(IReadOnlyDictionary<string, decimal> dims)
        => Math.Max(RequireDimension(dims, "disposition.assertiveness"), RequireDimension(dims, "disposition.humiliation"));

    private static decimal Scale(DirectorPolicySettings policy, decimal dim, decimal scale)
        => Clamp(policy.HusbandAlignedUtility + (scale * (dim / 100m)), 0m, policy.HusbandMaxUtility);

    /// <summary>
    /// D-182 (2026-12-04, operator: "Becky should be proposing the Display in this situation"): for the wife, showing
    /// herself to the other man IS her own pleasure when she is an exhibitionist. The display used to align at a flat 0.70
    /// against a ladder act's 0.90+, so her policy never proposed one — on session `9726c493` she proposed `act.gaze` on
    /// three consecutive beats while the display family was the theme's own focus. The alignment now rises with her own
    /// exhibitionism: 0.70 at 0, 1.00 at 100, crossing the ladder's 0.90 at the engine's HIGH edge (67). A missing
    /// dimension must be present in the agent state.
    /// </summary>
    private static decimal DisplayAlignment(
        IReadOnlyDictionary<string, decimal> dims,
        DirectorPolicySettings policy)
    {
        var exhibitionism = RequireDimension(dims, "disposition.exhibitionism");
        return Clamp(
            policy.DisplayBaseUtility + (policy.DisplayExhibitionismScale * (exhibitionism / 100m)),
            policy.DisplayMinUtility,
            policy.DisplayMaxUtility);
    }

    /// <summary>
    /// D-459 / D-558 / D-597: canonical act-family key for recent-use variety. Multi-code non-penetrative families share
    /// one key (<c>1g/2e/4c -> "grinding"</c>, <c>3a/3b/3c -> "manual"</c>, <c>5a/5b/6a -> "oral"</c>); penetrative
    /// positions (<c>6b..8g</c>) and warm-ups (<c>1c..2d</c>) keep their own position code so distinct penetrative
    /// positions (e.g. missionary -> behind/cowgirl) can flow without penalizing the second position.
    /// </summary>
    public static string? ActFamilyKey(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        if (FinishMoveSelector.ActFamilyOf(code) is { Length: > 0 } family
            && !string.Equals(family, "penetrative", StringComparison.Ordinal))
        {
            return family;
        }

        return code;
    }

    private static decimal? ActBandOf(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var digit = code[0];
        return digit is >= '1' and <= '8' ? (decimal)(digit - '0') : null;
    }

    /// <summary>
    /// D-226 / D-558: soft target act band (1..8) from encounter duration intent + live actor urgency/arousal.
    /// Pure state and authored frame only — no step/turn/act counters (I-18).
    /// </summary>
    private static decimal TargetBand(DurationIntentKind? durationIntent, decimal urgency)
    {
        var heat = Clamp(urgency, 0m, 1m);
        var raw = durationIntent switch
        {
            DurationIntentKind.Urgent => 6.5m + (3.0m * heat),
            DurationIntentKind.Ordinary => 3.5m + (3.5m * heat),
            DurationIntentKind.Lingering => 1.5m + (4.5m * heat),
            _ => 1.0m + (7.0m * heat),
        };
        return Clamp(raw, 1m, 8m);
    }

    private static decimal RawActPreference(
        string? candidateCode,
        decimal targetBand,
        decimal actBandFitSpread,
        decimal actBandFitFloor,
        int recentActFamilyWindow,
        decimal recentActFamilyPenalty,
        decimal recentActFamilyPenaltyFloor,
        IReadOnlyDictionary<string, int>? recentActFamilyCounts)
    {
        var bandFit = 1m;
        if (actBandFitSpread > 0m && ActBandOf(candidateCode) is { } actBand)
        {
            var distance = Math.Abs(actBand - targetBand);
            bandFit = Clamp(1m - (actBandFitSpread * distance), actBandFitFloor, 1m);
        }

        var recentFactor = 1m;
        if (recentActFamilyWindow > 0
            && recentActFamilyPenalty < 1m
            && recentActFamilyCounts is { Count: > 0 } recentCounts
            && ActFamilyKey(candidateCode) is { } familyKey
            && recentCounts.TryGetValue(familyKey, out var recentHits)
            && recentHits > 0)
        {
            var compounded = 1m;
            for (var hit = 0; hit < recentHits; hit++)
            {
                compounded *= recentActFamilyPenalty;
            }

            recentFactor = Clamp(compounded, recentActFamilyPenaltyFloor, 1m);
        }

        return bandFit * recentFactor;
    }

    private static decimal Urgency(AgentPolicyInput input)
    {
        var dims = input.Dimensions;
        decimal Read(string path) => RequireDimension(dims, path);
        var raw = input.Goal.Kind switch
        {
            AgentGoals.PursueSex => Math.Max(Read("drive.pursuit"), Read("need.sexual")),
            AgentGoals.OwnPleasure => Math.Max(Read("affect.arousal"), Read("need.climax")),
            _ => Math.Max(Read("disposition.attentiveness"), Read("need.attention")),
        };
        return Clamp(raw / 100m, input.Policy.UrgencyMin, input.Policy.UrgencyMax);
    }

    private static decimal Clamp(decimal value, decimal min, decimal max)
    {
        if (value < min)
        {
            return min;
        }

        if (value > max)
        {
            return max;
        }

        return value;
    }

    private static decimal Feasibility(AgentPolicyInput input, AgentCandidate candidate)
    {
        var payload = candidate.Entry.Payload;
        if (!payload.Tags.Contains("ladder", StringComparer.Ordinal))
        {
            return 1m;
        }

        // A public act is harder for an agent with low risk tolerance; a risk-taker barely discounts it.
        var risk = RequireDimension(input.Dimensions, "disposition.riskTolerance");
        return 0.5m + (risk / 200m);
    }

    private static decimal RequireDimension(IReadOnlyDictionary<string, decimal> dimensions, string path)
        => dimensions.TryGetValue(path, out var value)
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent policy: missing required dimension '{path}'.");
}
