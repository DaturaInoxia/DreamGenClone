using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The scene state selection is allowed to read (SCENE-FRAMING DESIGN Ã‚Â§A/Ã‚Â§B; the scene loop, 2026-11-20). It is not a
/// second willingness model and not a gate on the narrative: it answers two questions the measured default night
/// needed. <see cref="IsOpen"/> + <see cref="PairTogether"/> say whether the escalation family is inside its scene, so
/// the ordinary pool can be damped; <see cref="GapActive"/> says the previous beat closed a scene, so the escalation
/// family takes exactly one beat off before it may open the next. The gap is a STEP rule over committed facts, never a
/// clock read.
/// </summary>
public sealed record SceneSelectionContext(bool IsOpen, bool PairTogether, bool GapActive)
{
    /// <summary>No scene information (fixtures, previews that do not assemble a frame): no cap and no gap.</summary>
    public static readonly SceneSelectionContext None = new(false, false, false);

    /// <summary>
    /// PASS 2: state that belongs to a concrete other man, never to the whole cast. Deferred and rebuffed checks exclude
    /// only candidates bound to one of these men; another eligible other man remains available.
    /// </summary>
    public IReadOnlySet<string> DeferredOtherIds { get; init; } = new HashSet<string>(StringComparer.Ordinal);
    public IReadOnlySet<string> RebuffedOtherIds { get; init; } = new HashSet<string>(StringComparer.Ordinal);
    public IReadOnlySet<string> RefractoryOtherIds { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Ã‚Â§12 (ENCOUNTER-STATE-MACHINE-DESIGN): the encounter's phase, derived from committed facts in <see cref="For"/>.
    /// The default <see cref="EncounterPhase.None"/> is the pre-Ã‚Â§12 behaviour for fixtures/previews that do not assemble
    /// one; the selector's pre-scene act envelope runs only when the phase is <see cref="EncounterPhase.None"/> or the
    /// scene is open, so a finish's aftermath is never excluded.
    /// </summary>
    public EncounterPhase Phase { get; init; }

    /// <summary>
    /// D-298 (2026-12-09): the pending deferred appointment's minute, 0 when none. The orchestrator uses it for the
    /// declared skip: after the social window has had its beats, the next beat jumps to this minute.
    /// </summary>
    public int DeferredAtMinute { get; init; }

    /// <summary>D-298: the step the pending appointment was made, or null when none, so the skip waits for the social window.</summary>
    public int? DeferredSinceStep { get; init; }

    /// <summary>
    /// D-223 (2026-12-07): THE encounter identity this beat is selected in Ã¢â‚¬â€ the pair's scene number, its open state, and
    /// the night's encounter epoch (<see cref="EncounterIdentity"/>). One value replaces the old <c>SceneNumber</c> init
    /// property: a closed pair still carries the last encounter's number, so the round's walk-back is stable across a
    /// <c>scene-close</c> instead of reading "0" where the committed plan reads "N". A caller that does not assemble one
    /// (a fixture, a preview) leaves <see cref="EncounterIdentity.None"/>.
    /// </summary>
    public EncounterIdentity Encounter { get; init; } = EncounterIdentity.None;

    /// <summary>
    /// The durable id of the encounter this beat belongs to. V2 facts and frames are read by this id; null is retained
    /// only for pre-v2 journal/fixture compatibility, where readers may use the explicitly documented scene-number path.
    /// </summary>
    public EncounterId? EncounterId { get; init; }

    /// <summary>The committed beats in the open scene, the opening beat counting as 1. Zero when no scene is open.</summary>
    public int BeatsInScene { get; init; }

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): how far up the escalation ladder this scene has climbed Ã¢â‚¬â€ the ordinal of the
    /// DEEPEST rung whose <c>intimacy-step</c> landed in it (the leading digit of the rung's code, 1-8; 0 when no rung
    /// landed yet). It is read from committed facts stamped with the open scene, never from a counter, and it is the
    /// number the escalation reservation compares with the permitted intensity ceiling (see
    /// <see cref="StoryletSelector.EscalationReservationCeilingReached"/>). It is the same digit
    /// <c>LadderConverter.BandOf</c> turns into the rung's content level, so "depth" and "the band the rung can render
    /// at" are one number by construction rather than two that can drift.
    /// </summary>
    public int LadderDepth { get; init; }

    /// <summary>
    /// D-158 (2026-12-01): the reason the pair's LAST scene closed (<c>separation</c>, <c>declared</c>, <c>interruption</c>,
    /// <c>satiety</c>), or null when no scene has closed. The opening gate carries the encounter's floor only across a
    /// <c>declared</c> close Ã¢â‚¬â€ a separation or an interruption is a real end, and a new encounter may start over.
    /// </summary>
    public string? LastCloseReason { get; init; }

    /// <summary>D-158: the deepest code the pair's last closed scene recorded, or null when it recorded none.</summary>
    public string? LastClosedAnchorCode { get; init; }

    /// <summary>
    /// D-158 (a): beats since HIS newest finish (the same <c>state.StepIndex - fact.StepIndex</c> the finish renderer's own
    /// refractory reads), or null when no finish names the pair. The selector compares it with
    /// <see cref="FinishRefractory.BeatsOf"/>.
    /// </summary>
    public decimal? BeatsSinceHisFinish { get; init; }

    /// <summary>D-158 (a): the man whose finish set the refractory (the finish fact's <c>a</c>), or null.</summary>
    public string? FinishedOtherId { get; init; }

    /// <summary>
    /// The finishes the OPEN scene has already committed (2026-11-21 night). The variation rule reads this list to keep
    /// the same finish variant from repeating while another admitted variant is available; an empty list is the rule's
    /// no-op, so a caller that does not assemble one (a fixture, a preview) is never silently different.
    /// </summary>
    public IReadOnlyList<SceneFinish> Finishes { get; init; } = [];

    /// <summary>
    /// FINISH-RESOLVE RESERVATION (2026-12-03): a finish has landed and nothing has resolved it yet. The next beat is
    /// reserved for a <c>content:finish-resolve</c> storylet while one is eligible (see
    /// <see cref="StoryletSelector.ApplyFinishResolveReservation"/>): the facial aftermath may not be skipped.
    /// </summary>
    public bool FinishUnresolved { get; init; }

    /// <summary>
    /// FINISH-RETURN RESERVATION (2026-12-03): the finish has been resolved, but she has not returned to the ordinary
    /// world yet. The next beat is reserved for a <c>content:finish-return</c> beat while one is eligible: the return
    /// that names what just happened instead of letting the party resume as if it had not.
    /// </summary>
    public bool FinishReturnPending { get; init; }

        /// <summary>
        /// D-378 (session a0ea005b steps 15-16): the terminal finish is closed and resolved, the concealed watcher still has
        /// a sighting to return to, and his rendered return beat has not committed. While true, the watcher-return storylet
        /// owns the next beat and <see cref="FinishReturnPending"/> is held false â€” a synthetic return must not fire before
        /// the rendered one. Once the marker exists this is false and the wife's return resumes.
        /// </summary>
        public bool WatcherReturnPending { get; init; }

    /// <summary>The newest finish's landing place (<c>On Face</c>, <c>Creampie</c>, ...), or null when no finish exists.</summary>
    public string? FinishPlace { get; init; }

    /// <summary>
    /// D-142 (spec v2 Ã‚Â§4/Ã‚Â§5): the ACTS LANDED in the open scene Ã¢â‚¬â€ the count the scene kind's act budget is measured
    /// against. It is the number of <c>intimacy-step</c> facts stamped with the open scene, read by the caller from
    /// committed facts (never a counter). Zero for a caller that does not assemble one, which is the pre-budget selector:
    /// with <see cref="ActBudget"/> zero the budget never fires.
    /// </summary>
    public int ActsLanded { get; init; }

    /// <summary>
    /// D-142: the act budget of the scene kind in force (<c>ActSituation.actBudget</c>). A promotion, never a gate: it
    /// cannot make an ineligible finish eligible, and zero means the kind never promotes one.
    /// </summary>
    public int ActBudget { get; init; }

    /// <summary>D-142: whether the scene kind may promote a finish at all (<c>ActSituation.finishAllowed</c>).</summary>
    public bool ActFinishAllowed { get; init; }

    /// <summary>
    /// D-379 S2: the open encounter's latest frame, as the caller read it from the committed facts. It is the route
    /// policy's one source: <see cref="StoryletSelector.ApplyPrivateRouteReservation"/> reads the frame's
    /// <c>locationPolicy</c>/<c>routeRequired</c>/<c>routeCompletedAtStep</c>/<c>privacyFloor</c> and its situation kind
    /// from here and nowhere else. Null when no encounter is open or the caller does not assemble one (a fixture, a
    /// preview): the reservation and the completed-route exclusion then have nothing to read and stay no-ops.
    /// </summary>
    public EncounterFrame? Frame { get; init; }

    /// <summary>
    /// Legacy D-379 field: the frame's start-rung mode, journaled for the plan. D-462 removed its effect from selection
    /// and the agent policy; it no longer ranks or forces an act.
    /// </summary>
    public StartRungMode? StartRung { get; init; }

    /// <summary>
    /// D-466 (2026-12-19): the post-encounter state the phase and the phase lanes are read from. Null for a caller
    /// that does not assemble one (a fixture or preview): the post-encounter window is then not active and the
    /// pre-D-466 behaviour is unchanged.
    /// </summary>
    public PostEncounterState? PostEncounter { get; init; }

    /// <summary>D-517: the other man the scene loop is about, and where he is. The post-encounter world movement
    /// window reads <see cref="OtherManLocationId"/> so a world movement beat cannot carry the wife to the man who is
    /// supposed to be away (D-478); null for a caller that does not assemble a pair.</summary>
    public string? OtherAgentId { get; init; }

    /// <summary>D-517: the other man's location at the head, used by the post-encounter world movement filter.</summary>
    public string? OtherManLocationId { get; init; }

    /// <summary>D-142: the scene kind in force, in the design's spelling (<c>facade</c>, <c>brief</c>, <c>private</c>, <c>open</c>).</summary>
    public string ActKind { get; init; } = "open";

    /// <summary>
    /// THE FINISH FOLLOWS THE ACT (2026-11-29): the intimacy-step code of the act the scene has OPEN (the newest
    /// <c>act-in-progress</c> the caller read from committed facts), or null when no act is recorded open. While it is set,
    /// the finish family is restricted to the finishes whose own code list ends that act Ã¢â‚¬â€ the operator's
    /// <c>act.manual.him Ã¢â€ â€™ finish.manual.him</c>. A caller that does not assemble an act record (a fixture, a preview)
    /// leaves it null, which is the pre-act-record selector: no finish is restricted, exactly as before.
    /// </summary>
    public string? OpenActCode { get; init; }

    /// <summary>
    /// D-476 (operator, session c3bc9d81 step 6, 2026-12-19): the open act's tone (the newest <c>act-register</c> kind:
    /// hesitant/hungry/performative), so the agent policy can prefer continuing that tone instead of letting the D-458
    /// tiebreak swap the register variants. Null when the open act is a base act or no register is recorded.
    /// </summary>
    public string? OpenActRegister { get; init; }

    /// <summary>
        /// D-508: the selected pair's display-answer state. <c>taken</c> is not accepted consent; while the other man's
        /// own overture is owed, physical contact is withheld by the opening gate.
        /// </summary>
        public DisplayResponseSnapshot DisplayResponse { get; init; } = DisplayResponseSnapshot.None;

    /// <summary>D-527: independently tracked display-response debt for every wife/viewer pair in the cast.</summary>
    public DisplayResponseMap DisplayResponses { get; init; } = DisplayResponseMap.Empty;

    /// <summary>
    /// D-508: whether the pair's advance state lets the other man prefer an act over a second approach. It is true
    /// after his own display-clearing overture or another accepted advance, <b>within the scene</b>: D-560 (2026-12-25)
    /// scene-scopes the display-clearing preference exactly like the accepted advance, so a close resets it and the next
    /// encounter opens on the pair's lead-up again. Before that, his phase menu must keep the non-contact overture
    /// available rather than turning "an act exists" into a global act preference.
    /// </summary>
    public bool MayPreferAct { get; init; }

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-12-26): the accepted-advance act preference is per MAN, keyed by other-man agent id.
    /// <see cref="MayPreferAct"/> above is the pair the scene is about; a candidate that binds another other man must
    /// price its act against that man's own accepted advance / display-clearing overture, not the scene's pair.
    /// Null for callers that do not assemble it (fixtures/previews): the policy then uses <see cref="MayPreferAct"/>.
    /// </summary>
    public IReadOnlyDictionary<string, bool>? MayPreferActByOther { get; init; }

        /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator: *"the engine needs to keep the next step for the finish Ã¢â‚¬Â¦ it
    /// needs to include the finish"*). True when the scene's act budget is spent and NO finish has landed in it, so the beat
    /// being planned is the one that must end the encounter. While it is true the selector RESERVES the beat for the his-
    /// finish that ends the open act (no theme, thread, escalation or variety competition), and the orchestrator pins the
    /// place and refuses prose-originated moves, so the finish cannot become ineligible because the pair drifted into
    /// different rooms. A caller that does not assemble a budget leaves it false (the pre-reservation selector).
    /// </summary>
    public bool FinishPending { get; init; }

    /// <summary>
    /// Derives the selector's scene context from committed facts and the cast. <paramref name="stepIndex"/> is the step
    /// being planned; the gap looks only at the IMMEDIATELY previous step, so it is a one-beat gap rather than a
    /// cooldown. Returns null when the cast has no wife/other pair (the scene loop has nothing to be about).
    /// </summary>
    public static SceneSelectionContext? For(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int stepIndex,
        PostEncounterSettings postEncounter)
    {
        if (postEncounter is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.postEncounter is required for scene selection context; post-encounter window bounds have no code defaults.");
        }

        SceneBoundary.RequireV2Lifecycle(facts, stepIndex - 1);
        return ForCore(facts, agents, stepIndex, SceneBoundary.PairState, postEncounter);
    }

    /// <summary>Read-only scene projection for explicitly legacy historical journals, never live selection.</summary>
    public static SceneSelectionContext? ForLegacy(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int stepIndex,
        PostEncounterSettings postEncounter)
    {
        if (postEncounter is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.postEncounter is required for legacy scene selection context; post-encounter window bounds have no code defaults.");
        }

        return ForCore(facts, agents, stepIndex, SceneBoundary.LegacyPairState, postEncounter);
    }

    private static SceneSelectionContext? ForCore(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int stepIndex,
        Func<IReadOnlyList<Fact>, string, string, int, SceneBoundary.PairSceneState> readPair,
        PostEncounterSettings postEncounterSettings)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        var others = new List<AgentRuntime>();
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wife = agent;
            }

            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                others.Add(agent);
            }
        }

        if (wife is null || others.Count == 0)
        {
            return null;
        }

        // MULTIPLE OTHER MEN (2026-11-23): the scene loop used to pick "the" other man by cast order. With a pool the
        // pair the scene is about is the one whose pair state is OPEN, else the man who has an unresolved terminal
        // finish or pending finish return, else the man who is actually in her room, else the first in ordinal id
        // order â€” a deterministic choice that never depends on which suitor happened to be cast last.
        others.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));
        var head = stepIndex - 1;
        // D-378: on the concealment path, the resolve makes the watcher's RENDERED return the next beat. The wife's
        // return stays suppressed until that beat has committed its marker. Non-watcher paths have no pending state
        // and keep the exact D-289 ordering.
        var husbandId = agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))?.AgentId;
        var watcherReturnPending = husbandId is not null
            && WatcherReturn.AwaitingReturn(facts, husbandId, wife.AgentId, head)
            && WatcherReturn.BelievedPlace(facts, wife.AgentId, husbandId) is not null;

        var other = others[0];
        var pair = readPair(facts, wife.AgentId, other.AgentId, head);
        foreach (var candidate in others)
        {
            var candidatePair = readPair(facts, wife.AgentId, candidate.AgentId, head);
            if (candidatePair.IsOpen && !pair.IsOpen)
            {
                other = candidate;
                pair = candidatePair;
                continue;
            }

            if (candidatePair.IsOpen == pair.IsOpen
                && !string.IsNullOrWhiteSpace(candidate.LocationId)
                && string.Equals(candidate.LocationId, wife.LocationId, StringComparison.Ordinal)
                && !string.Equals(other.LocationId, wife.LocationId, StringComparison.Ordinal))
            {
                other = candidate;
                pair = candidatePair;
            }
        }

        if (!pair.IsOpen)
        {
            AgentRuntime? pendingFinishOther = null;
            SceneBoundary.PairSceneState? pendingFinishPair = null;
            Fact? pendingFinishFact = null;
            var pendingIsUnresolved = false;
            foreach (var candidate in others)
            {
                var candidateFinish = NewestFinishOf(facts, wife.AgentId, candidate.AgentId, terminalOnly: true);
                if (candidateFinish is null)
                {
                    continue;
                }

                var candidateResolved = ResolvedAfter(facts, candidateFinish, wife.AgentId, candidate.AgentId);
                var candidateReturned = ReturnedAfter(facts, candidateFinish, wife.AgentId);
                var candidateUnresolved = !candidateResolved && !candidateReturned;
                var candidateReturnPending = head - candidateFinish.StepIndex <= 3
                    && candidateResolved
                    && !candidateReturned
                    && !watcherReturnPending;
                if (!candidateUnresolved && !candidateReturnPending)
                {
                    continue;
                }

                var better = pendingFinishFact is null
                    || (candidateUnresolved && !pendingIsUnresolved)
                    || (candidateUnresolved == pendingIsUnresolved
                        && (candidateFinish.StepIndex > pendingFinishFact.StepIndex
                            || (candidateFinish.StepIndex == pendingFinishFact.StepIndex
                                && string.CompareOrdinal(candidate.AgentId, pendingFinishOther!.AgentId) < 0)));
                if (better)
                {
                    pendingFinishOther = candidate;
                    pendingFinishPair = readPair(facts, wife.AgentId, candidate.AgentId, head);
                    pendingFinishFact = candidateFinish;
                    pendingIsUnresolved = candidateUnresolved;
                }
            }

            if (pendingFinishOther is not null && pendingFinishPair is not null)
            {
                other = pendingFinishOther;
                pair = pendingFinishPair;
            }
        }
        var gap = false;
        if (!pair.IsOpen)
        {
            foreach (var fact in facts)
            {
                if (fact.StepIndex != head)
                {
                    continue;
                }

                if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
                {
                    gap = true;
                    break;
                }
            }
        }

        var together = !string.IsNullOrWhiteSpace(wife.LocationId)
            && string.Equals(wife.LocationId, other.LocationId, StringComparison.Ordinal);
        var finishes = new List<SceneFinish>();
        var beatsInScene = 0;
        var ladderDepth = 0;
        if (pair.IsOpen)
        {
            finishes.AddRange(FinishesOfScene(facts, pair.SceneNumber));
            // D-245 (2026-12-08, session 2f921cd8): the escalation/finish cadence counts the pair's ACTS, not every
            // committed beat. A world frame or an observer watch in the same scene must not spend the encounter's cadence
            // (the last-guest frame used the second act beat and the observer watch took the beat the pair had lost).
            beatsInScene = pair.ActBeatsInScene;
            ladderDepth = LadderDepthOf(facts, pair.SceneNumber);
        }

        // D-223 (2026-12-07): the night's encounter ordinal Ã¢â‚¬â€ the committed scene-open facts at or before this beat. It is
        // stable across a scene-close and changes on the next open, so the one-reaction round is keyed to the ENCOUNTER,
        // never to a pair's open/closed spelling. A close ends the scene, not the night's encounter run.
        var encounterEpoch = 0;
        foreach (var fact in facts)
        {
            if (fact.StepIndex <= head
                && string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                encounterEpoch++;
            }
        }

        // D-158 (2026-12-01): what the beat that OPENS the next scene must remember from the one that just closed Ã¢â‚¬â€ the
        // close reason (a declared close keeps the encounter's floor; a separation or interruption resets it), the deepest
        // code the closed scene reached, and the beats since his finish (the finish renderer's own refractory, applied to
        // the act that would start the next encounter).
        string? lastCloseReason = null;
        string? lastClosedAnchorCode = null;
        decimal? beatsSinceHisFinish = null;
        string? finishedOtherId = null;
        if (!pair.IsOpen && pair.SceneNumber > 0)
        {
            lastCloseReason = LastCloseReasonOf(facts, wife.AgentId, other.AgentId, pair.SceneNumber);
            lastClosedAnchorCode = DeepestCodeOf(facts, pair.SceneNumber);
            if (NewestFinishOf(facts, wife.AgentId, other.AgentId) is { } newestFinish)
            {
                beatsSinceHisFinish = Math.Max(0, head - newestFinish.StepIndex);
                finishedOtherId = newestFinish.Args.TryGetValue("a", out var who) && who is string id ? id : null;
            }
        }

        var newestResolveFinish = NewestFinishOf(facts, wife.AgentId, other.AgentId, terminalOnly: true);
        var finishReturned = newestResolveFinish is not null
            && ReturnedAfter(facts, newestResolveFinish, wife.AgentId);
        var finishUnresolved = newestResolveFinish is not null
            && !ResolvedAfter(facts, newestResolveFinish, wife.AgentId, other.AgentId)
            && !finishReturned;
        var finishReturnPending = newestResolveFinish is not null
            && head - newestResolveFinish.StepIndex <= 3
            && ResolvedAfter(facts, newestResolveFinish, wife.AgentId, other.AgentId)
                    && !finishReturned
                    && !watcherReturnPending;
        var finishPlace = newestResolveFinish is not null
            && newestResolveFinish.Args.TryGetValue("place", out var placeValue)
            && placeValue is string placeText
                ? placeText
                : null;

        // Ã‚Â§12: the phase, from the same facts the finish reservations read. The open scene wins (the finish inside it is
        // the scene's own beat); otherwise the unresolved terminal finish is the resolve, the resolved-but-not-returned
        // is the return, and everything else is the pre-scene.
        // D-298 (2026-12-09): a DEFERRED appointment holds the approach until its minute. The current minute is the head
        // step's clock end (the newest committed fact's ClockMinute); the appointment is live while the clock is before
        // it and no scene has opened since (a scene-open is the appointment kept).
        var currentMinute = 0;
        foreach (var fact in facts)
        {
            if (fact.StepIndex <= head && fact.ClockMinute > currentMinute)
            {
                currentMinute = fact.ClockMinute;
            }
        }

        Fact? earliestDeferredFact = null;
        var deferredOtherIds = new HashSet<string>(StringComparer.Ordinal);
        var rebuffedOtherIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in others)
        {
            if (DeferredAppointment(facts, wife.AgentId, candidate.AgentId, head, currentMinute) is { } candDeferred)
            {
                deferredOtherIds.Add(candidate.AgentId);
                if (earliestDeferredFact is null || AtMinuteOf(candDeferred) < AtMinuteOf(earliestDeferredFact))
                {
                    earliestDeferredFact = candDeferred;
                }
            }
            if (RebuffWindow(facts, wife.AgentId, candidate.AgentId, head))
            {
                rebuffedOtherIds.Add(candidate.AgentId);
            }
        }
        var deferredFact = earliestDeferredFact;
        var allOthersDeferred = others.Count > 0 && others.All(candidate => deferredOtherIds.Contains(candidate.AgentId));
        var allOthersRebuffed = others.Count > 0
            && !allOthersDeferred
            && others.All(candidate => deferredOtherIds.Contains(candidate.AgentId) || rebuffedOtherIds.Contains(candidate.AgentId));
        // D-466: after the return and before the realization the night is in the post-encounter window, not the closed
        // encounter's hold and not a fresh pre-scene. The state is derived from the return/aftermath, the composure, the
        // world/timetable window, the wife's realization and the real knowledge state.
        var postEncounter = PostEncounterState.Of(facts, agents, head, postEncounterSettings);
        var phase = pair.IsOpen
            ? EncounterPhase.Act
            : finishUnresolved
                ? EncounterPhase.Finished
                        : watcherReturnPending || finishReturnPending
                    ? EncounterPhase.Resolved
                    : allOthersDeferred
                        ? EncounterPhase.Deferred
                        : allOthersRebuffed
                            ? EncounterPhase.Rebuffed
                            : postEncounter is { Active: true }
                                ? EncounterPhase.PostEncounter
                                : EncounterPhase.None;

        var displayResponse = DisplayResponseState.Read(facts, wife.AgentId, other.AgentId);
        var displayResponses = DisplayResponseState.ReadAll(
            facts,
            wife.AgentId,
            others.Select(candidate => candidate.AgentId));
        var mayPreferActByOther = new SortedDictionary<string, bool>(StringComparer.Ordinal);
        foreach (var candidate in others)
        {
            mayPreferActByOther[candidate.AgentId] =
                AcceptedAdvanceGate.HasAccepted(facts, wife.AgentId, candidate.AgentId)
                || AcceptedAdvanceGate.HasDisplayClearingOvertureSinceClose(facts, wife.AgentId, candidate.AgentId);
        }

        var mayPreferAct = mayPreferActByOther[other.AgentId];

                return new SceneSelectionContext(pair.IsOpen, together, gap)
        {
            Phase = phase,
            DeferredOtherIds = deferredOtherIds,
            RebuffedOtherIds = rebuffedOtherIds,
            PostEncounter = postEncounter,
            OtherAgentId = other.AgentId,
            OtherManLocationId = other.LocationId,
            Finishes = finishes,
            FinishUnresolved = finishUnresolved,
            FinishReturnPending = finishReturnPending,
                        WatcherReturnPending = watcherReturnPending,
            FinishPlace = finishPlace,
            Encounter = new EncounterIdentity(pair.SceneNumber, pair.IsOpen, encounterEpoch),
            BeatsInScene = beatsInScene,
            LadderDepth = ladderDepth,
            LastCloseReason = lastCloseReason,
            LastClosedAnchorCode = lastClosedAnchorCode,
            BeatsSinceHisFinish = beatsSinceHisFinish,
            FinishedOtherId = finishedOtherId,
            EncounterId = pair.EncounterId,
            // D-298: the pending appointment's minute and the step it was made, so the orchestrator can skip to it after
            // the social window has had its beats.
            DeferredAtMinute = deferredFact is null ? 0 : AtMinuteOf(deferredFact),
            DeferredSinceStep = deferredFact?.StepIndex,
                        DisplayResponse = displayResponse,
                        DisplayResponses = displayResponses,
                                    MayPreferAct = mayPreferAct,
                                    MayPreferActByOther = mayPreferActByOther,
        };
    }

    /// <summary>
    /// D-298 (2026-12-09): a DEFERRED appointment holds the approach until its minute. The newest <c>secret-meeting</c>
    /// with an <c>atMinute</c> is the appointment; it is live while the clock is before that minute and no scene has
    /// opened since (the opened scene is the appointment kept). A plain secret meeting (no <c>atMinute</c>) is not a
    /// deferral and never enters this phase.
    /// </summary>
    private static Fact? DeferredAppointment(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        int head,
        int currentMinute)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (fact.StepIndex > head
                || !string.Equals(fact.FactTypeId, SecretMeeting.FactType, StringComparison.Ordinal)
                || !NamesPair(fact, wifeId, otherId)
                || !fact.Args.TryGetValue("atMinute", out _))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        if (newest is null || currentMinute >= AtMinuteOf(newest))
        {
            return null;
        }

        foreach (var fact in facts)
        {
            if (fact.StepIndex > newest.StepIndex
                && string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                && NamesPair(fact, wifeId, otherId))
            {
                return null;
            }
        }

        return newest;
    }

    private static int AtMinuteOf(Fact fact)
    {
        if (!fact.Args.TryGetValue("atMinute", out var value))
        {
            return 0;
        }

        return value switch
        {
            decimal number => (int)number,
            int number => number,
            long number => (int)number,
            double number => (int)number,
            // A replayed/snapshot state may carry an untyped JSON number for a Number argument.
            System.Text.Json.JsonElement element when element.ValueKind == System.Text.Json.JsonValueKind.Number
                => element.GetInt32(),
            _ => 0,
        };
    }

    /// <summary>
    /// D-299 (2026-12-10): a refused explicit approach holds the party/husband beats for <see cref="Rebuff.HoldBeats"/>
    /// beats. The marker is the engine-written <c>advance-refused</c> with the approach beat tag; the deniable flirts keep
    /// their ordinary refusal and do not hold the phase.
    /// </summary>
    private static bool RebuffWindow(IReadOnlyList<Fact> facts, string wifeId, string otherId, int head)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (fact.StepIndex > head
                || !string.Equals(fact.FactTypeId, "advance-refused", StringComparison.Ordinal)
                || !fact.Args.TryGetValue("beat", out var beat)
                || beat is not string beatText
                || !string.Equals(beatText, Rebuff.ApproachBeat, StringComparison.Ordinal)
                || !NamesPair(fact, wifeId, otherId))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest is not null && head - newest.StepIndex <= Rebuff.HoldBeats;
    }

    /// <summary>D-158: a fact's scene stamp, or null when it has none.</summary>
    private static int? SceneNumberOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value)
            && decimal.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out var scene)
                ? (int)scene
                : null;

    /// <summary>D-158: true when the finish is HIS (its <c>a</c> is not the wife).</summary>
    private static bool IsHisFinish(Fact fact, string wifeId)
        => !(fact.Args.TryGetValue("a", out var who) && who is string id && string.Equals(id, wifeId, StringComparison.Ordinal));

    /// <summary>D-158: the newest close reason recorded for the pair's scene, or null.</summary>
    private static string? LastCloseReasonOf(IReadOnlyList<Fact> facts, string a, string b, int sceneNumber)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                || SceneNumberOf(fact) != sceneNumber
                || !NamesPair(fact, a, b))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest is not null
            && newest.Args.TryGetValue("reason", out var reason)
            && reason is string text
                ? text
                : null;
    }

    /// <summary>D-158: the deepest code the pair's scene recorded, or null when it recorded none.</summary>
    private static string? DeepestCodeOf(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        string? anchor = null;
        var best = -1;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || SceneNumberOf(fact) != sceneNumber
                || !fact.Args.TryGetValue("code", out var value)
                || value is not string code)
            {
                continue;
            }

            var index = ActRungs.IndexOf(code);
            if (index > best)
            {
                best = index;
                anchor = code;
            }
        }

        return anchor;
    }

    /// <summary>D-158: the newest HIS finish naming the pair, or null.</summary>
    /// <summary>True when a <c>finish-resolved</c> fact for the pair is committed at or after the finish.</summary>
    /// <summary>True when an <c>aftermath{kind:'return'}</c> fact for her is committed at or after the finish.</summary>
    private static bool ReturnedAfter(IReadOnlyList<Fact> facts, Fact finish, string wifeId)
    {
        foreach (var fact in facts)
        {
            if (fact.StepIndex < finish.StepIndex
                || !string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var a) && a is string subject
                && string.Equals(subject, wifeId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var kind) && kind is string k
                && string.Equals(k, "return", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ResolvedAfter(IReadOnlyList<Fact> facts, Fact finish, string a, string b)
    {
        foreach (var fact in facts)
        {
            if (fact.StepIndex < finish.StepIndex
                || !string.Equals(fact.FactTypeId, "finish-resolved", StringComparison.Ordinal))
            {
                continue;
            }

            if (NamesPair(fact, a, b))
            {
                return true;
            }
        }

        return false;
    }

    internal static Fact? NewestFinishOf(IReadOnlyList<Fact> facts, string wifeId, string otherId, bool terminalOnly = false)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || !NamesPair(fact, wifeId, otherId)
                || !IsHisFinish(fact, wifeId))
            {
                continue;
            }

            // RULING A (2026-12-06): the resolve/return reservation reads the TERMINAL finish only. The refractory
            // (line 234) still reads every finish: the prose orgasm happened.
            if (terminalOnly && FinishTerminal.IsInAct(fact))
            {
                continue;
            }

            if (newest is null || fact.StepIndex > newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest;
    }

    /// <summary>True when the fact's <c>a</c>/<c>b</c> are exactly this pair (either order).</summary>
    private static bool NamesPair(Fact fact, string a, string b)
    {
        if (!fact.Args.TryGetValue("a", out var first)
            || !fact.Args.TryGetValue("b", out var second)
            || first is not string x
            || second is not string y)
        {
            return false;
        }

        return (string.Equals(x, a, StringComparison.Ordinal) && string.Equals(y, b, StringComparison.Ordinal))
            || (string.Equals(x, b, StringComparison.Ordinal) && string.Equals(y, a, StringComparison.Ordinal));
    }

    /// <summary>
    /// The deepest ladder rung that LANDED in <paramref name="sceneNumber"/>: the leading digit of the deepest
    /// <c>intimacy-step</c> code stamped with that scene (<c>'1a'</c> -&gt; 1, <c>'5a'</c> -&gt; 5), 0 when none landed.
    /// Only LANDED steps count: a refused crossing writes <c>intimacy-attempt</c>, which is progress up the chain but not
    /// a rung the scene reached, so it must not move the depth (and must not lift the reservation's ceiling gate).
    /// </summary>
    public static int LadderDepthOf(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (sceneNumber <= 0)
        {
            return 0;
        }

        var depth = 0;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("scene", out var sceneValue)
                || sceneValue is not decimal scene
                || scene != sceneNumber
                || !fact.Args.TryGetValue("code", out var codeValue)
                || codeValue is not string code)
            {
                continue;
            }

            var rung = LadderRungOf(code);
            if (rung > depth)
            {
                depth = rung;
            }
        }

        return depth;
    }

    /// <summary>The rung ordinal a ladder code names (<c>'2c'</c> -&gt; 2); 0 for a code that names none.</summary>
    public static int LadderRungOf(string? code)
    {
        if (string.IsNullOrEmpty(code) || code[0] < '1' || code[0] > '9')
        {
            return 0;
        }

        return code[0] - '0';
    }

    /// <summary>
    /// The finish facts committed inside one derived scene, in commit order. A finish carries the derived
    /// <c>scene</c> arg (SceneBoundary stamps it), so the identity is the fact's own and never a re-count of step
    /// windows.
    /// </summary>
    public static IReadOnlyList<SceneFinish> FinishesOfScene(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var finishes = new List<SceneFinish>();
        if (sceneNumber <= 0)
        {
            return finishes;
        }

        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("scene", out var scene)
                || scene is not decimal sceneValue
                || sceneValue != sceneNumber)
            {
                continue;
            }

            var key = FinishVariation.VariantKey(fact);
            if (key is null)
            {
                continue;
            }

            var split = key.Split('|', 2);
            finishes.Add(new SceneFinish(split[0], split[1], FinishVariation.Place(fact)));
        }

        return finishes;
    }
}

/// <summary>The inputs of one storylet selection (stage 4, ARCHITECTURE-V2 section 11 items 1-3).</summary>
/// <param name="Agents">
/// The scenario cast in its declared cast order. Other-man pool slots use this order for deterministic slot identity;
/// ordinary role traversal is separately sorted by agent id.
/// </param>
/// <param name="Locations">
/// The scenario's declared places (ARCHITECTURE-V2 section 16.1). Selection resolves the beat's place once from the
/// chosen binding and the storylet's optional declared <c>location</c>, and rejects a candidate whose bound roles are not
/// co-present there (<c>presence:&lt;role&gt;</c>) instead of teleporting them into the scene.
/// </param>
public sealed record SelectionRequest(
    IReadOnlyList<StoryletEntry> Candidates,
    IReadOnlyList<AgentRuntime> Agents,
    IntentionsSnapshot Intentions,
    ICelState State,
    IReadOnlyDictionary<string, Cooldown> Cooldowns,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    SessionSettings Settings,
    decimal TendencyInfluenceCap,
    IntensityWindow IntensityWindow,
    string ScenarioId,
    string? PickedStoryletId,
    int StepIndex,
    ulong SessionSeed,
    long SelectDrawIndex,
    long TiebreakDrawIndex,
    IReadOnlyList<LocationDefinition> Locations,
    /// <summary>The scene state, or null when the caller does not assemble one (fixtures, previews, legacy callers).</summary>
    SceneSelectionContext? Scene = null,
    /// <summary>
    /// The affair's ambient place-ranking state (2026-11-21): where the husband is, the world's window and traffic, and
    /// the wife's reckless-state readings. Null means the owner still ranks a place but no husband information is read
    /// (a fixture, an editor preview), which never excludes a place.
    /// </summary>
    AffairContext? Affair = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the live slots and cooldown heads read from committed facts by the caller. Null means
    /// the caller does not run the ignition model (a fixture, a preview); theme entries are then left on the ordinary
    /// path exactly as they were, so old callers keep their behaviour.
    /// </summary>
    ThemeState? Themes = null,
    /// <summary>
    /// THEME-ARC (2026-11-21): the committed arc instances, read by the per-family ignition gate and by the live theme's
    /// release. Null means a caller with no arc state (a fixture); no spark is then refused on its arc.
    /// </summary>
    /// <summary>
    /// COHESION STAGE 1 (2026-11-22): the scene's live thread, read from committed facts by the caller
    /// (<see cref="SceneThread.Read"/>). Null means the caller does not run the thread model (a fixture, a preview);
    /// every candidate is then evaluated exactly as it was before the thread pass existed.
    /// </summary>
    SceneThreadState? Threads = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the scenario's activities that are LIVE at the clock the beat is
    /// planned at, read by the caller through <see cref="ArenaSchedule.LiveAt"/>. Null/empty means the scenario declares
    /// no schedule (the campground, a fixture): no arena bias is applied and nothing else changes. It is the timetable's
    /// only input to selection Ã¢â‚¬â€ what is available when Ã¢â‚¬â€ and it never gates a candidate.
    /// </summary>
    IReadOnlyList<ActivityArena>? LiveArenas = null,
    /// <summary>
    /// THE BEATS JUST PLAYED (D-048/D-049, 2026-11-26), OLDEST FIRST, read from the committed journal by the caller. This
    /// is what the alternation and principal-rotation passes read: a beat's act kind and the roles it bound. Null/empty
    /// means the caller supplies no history (a fixture, a preview, the first beat), which turns both passes off Ã¢â‚¬â€ they
    /// have no run to measure.
    /// </summary>
    IReadOnlyList<RecentBeat>? Recent = null,
    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the finishing-move catalog, so a finish-renderer beat is a candidate only
    /// when a move is permitted in this state (her limits, the act in progress, his intensity). Empty for callers that do not
    /// assemble one (fixtures, previews), which is the pre-move selector: the renderer is then offered as authored.
    /// </summary>
    IReadOnlyList<FinishMove>? FinishMoves = null,
    /// <summary>
    /// D-168 (2026-12-03): storylets the director has vetoed this beat (the manager's hard conditions). They are removed
    /// from the candidate pool before any pass runs, so the re-selection cannot return the vetoed beat. Null/empty keeps
    /// every candidate, exactly as before.
    /// </summary>
    IReadOnlyCollection<string>? ExcludedStoryletIds = null,
    /// <summary>
    /// D-180 (2026-12-04, operator: "go with recommended"): the manager-first cast condition. The encounter's roles the
    /// manager requires to have a candidate. The theme's reservation may not exclude a storylet whose initiator is one
    /// of these roles, so the theme's window cannot silence the encounter's cast. Null (a fixture/preview) means the
    /// condition is absent, not that every role is required.
    /// </summary>
    IReadOnlyList<string>? RequiredCastRoles = null,
    /// <summary>
    /// D-194/D-012 (2026-12-07, session `efa0d961`) narrowed by D-260 (2026-12-08, operator ruling): the display families
    /// the wife has already shown since the last scene close. The display is the invitation, not the loop: the
    /// exhibitionism family's theme reservation may not force a display of a family she has already used over the ladder.
    /// The per-`what` fact already stops the SAME display repeating; this reading lets a DIFFERENT family show again in
    /// the same encounter. Null/empty keeps the pre-2026-12-07 behaviour for fixtures and callers that do not assemble
    /// the fact.
    /// </summary>
    IReadOnlySet<string>? DisplayConsumedFamilies = null,
    /// <summary>
    /// D-315 (2026-12-11), narrowed by D-316/P5 (operator: "no fluff"): the head step just committed a
    /// <c>watch-response</c> and this is its value. Only a response that CHANGES THE WORLD reserves the next beat â€”
    /// <c>join</c> (he steps in) and <c>confront</c> (the discovery). <c>watch</c> and <c>pretend</c> are his reaction,
    /// and after D-316 the act itself carries his sight (the covert) and his reaction (the private), so reserving a beat
    /// for them would only stall the pair's ladder for a re-telling. Null means no response is pending.
    /// </summary>
    string? WatchResponse = null,
    /// <summary>
    /// D-316 option A+B (2026-12-11, session `9ca16636`): the head step committed a <c>slipped-away</c> (the pair left
    /// unnoticed) and the watcher has not hidden yet. The next beat is reserved for the catch-up
    /// (<see cref="WatcherTrailId"/>) so a slip-first night can still put him in the act's room. A caller that does not
    /// assemble the fact (a fixture, a preview) leaves it false.
    /// </summary>
    bool WatcherTrailPending = false,
    /// <summary>
    /// ENCOUNTER EXPOSURE Slice 2: the scenario setup whose environment/traffic the live exposure gate reads. Null is
    /// legal for callers that never admit an exposure-gated act; an exposure act with no setup fails by name.
    /// </summary>
    ScenarioSetup? Setup = null,
    /// <summary>
    /// ENCOUNTER EXPOSURE Slice 2: the authored actor-risk configuration (EngineSettings.exposureRisk). Null is legal
    /// only when no exposure-gated act is admitted; the gate never substitutes defaults.
    /// </summary>
    ExposureRiskSettings? ExposureRisk = null,
    /// <summary>
    /// D-458 (2026-12-18): the state's next index in <see cref="AgentPolicy.TiebreakStream"/>, from which the
    /// agent-directed selection takes one seeded equal-utility tiebreak draw per agent. Null for callers that do not run
    /// the agent-director path; the agent-directed path fails loudly if it is missing.
    /// </summary>
    long? AgentTiebreakDrawIndex = null,
    /// <summary>
    /// D-513: the persisted <c>EngineSettings.advanceResponse</c> per-band floor table used by
    /// <see cref="AcceptedAdvanceGate"/> when a candidate act/immediate contact needs its target response evaluated
    /// during selection. Required for that evaluation; null for callers whose candidate set has no advance that needs
    /// it. A needed-but-missing policy is a named <c>DRAMA-CFG-002</c> at the gate, never a code default.
    /// </summary>
    AdvanceResponseSettings? AdvanceResponsePolicy = null,
    FinishSettings? FinishPolicy = null,
    string? PickedInitiatorAgentId = null,
    string? PickedPartnerAgentId = null,
    DirectorPolicySettings? DirectorPolicy = null,
    /// <summary>D-621 Slice 4: the authored oblivious-husband interrupt event policy. Required when the interrupt
    /// candidate is eligible; null on callers whose pool cannot contain it.</summary>
    HusbandInterruptSettings? HusbandInterruptPolicy = null,
    /// <summary>D-621 IG-06: the journaled draw index of the husband-interrupt stream.</summary>
    long HusbandInterruptDrawIndex = 0,
    /// <summary>D-628: persisted route-policy thresholds and alignment. Missing policy fails when route readiness is evaluated.</summary>
    RouteSettings? RoutePolicy = null)
{
    /// <summary>The scenario's declared places, the one answer existence and adjacency come from.</summary>
    public LocationMap Places { get; } = LocationMap.From(Locations);
}

/// <summary>
/// ONE COMMITTED BEAT as the director remembers it (D-048/D-049, 2026-11-26): the kind its tags declare (null for a world
/// beat) and the role names it bound. The caller builds these from the committed journal, oldest first, because the one
/// thing selection could not see was a RUN Ã¢â‚¬â€ which family had played three times, and when the husband was last on the page.
/// </summary>
public sealed record RecentBeat(
    string StoryletId,
    string? Kind,
    IReadOnlyList<string> Roles,
    int? StepIndex = null,
    string? InitiatorRole = null);

/// <summary>The chosen storylet, its role binding, the place its beat happens in, and the full eligibility report/// (journaled, DATA-MODEL 8). <see cref="ArrivedAgentIds"/> names the bound agents the beat itself brings into the scene
/// through a declared <c>move</c>/<c>move_to</c> effect (ARCHITECTURE-V2 section 16.1 rule 3): the scene's cast includes
/// them because the movement commits with the beat.</summary>
public sealed record SelectionResult(
    StoryletEntry Storylet,
    SortedDictionary<string, string> Bindings,
    decimal IntentionStrength,
    IReadOnlyList<string> BoundaryRuleIds,
    EligibilityReport Report,
    IReadOnlyList<RngDraw> Draws,
    string SceneLocationId,
    IReadOnlyList<string> ArrivedAgentIds,
    /// <summary>
    /// THEMES-IGNITE: the beat's ignition journal (every spark tested, its probability, roll, whether it caught and why,
    /// the theme that took a slot, the live themes' next stages and the expiries). Null when the caller did not run the
    /// model. It is plan data: serialized with the step and read by the transcript and the acceptance measurements.
    /// </summary>
    ThemeIgnitionReport? Ignition = null,
    /// <summary>THEMES-IGNITE: the engine effects the ignition committed this beat (the <c>theme-ignited</c> fact).</summary>
    IReadOnlyList<string>? IgnitionEffects = null,
    /// <summary>THEMES-IGNITE: the condition a mid-scene transforming ignition adds to the scene brief and contracts.</summary>
    string? SceneCondition = null,
    /// <summary>
    /// D-142 spec v2 Ã‚Â§5/Ã‚Â§10.10: what the scene kind's act budget did on this beat (whether it was spent, whether an
    /// eligible finish was promoted, and whether the finish was exempted from the escalation reservation). Plan data, so a
    /// replay and the analyser read the same record the draw used. Null for a pinned beat or a caller with no scene.
    /// </summary>
    BudgetPromotion? Budget = null,
    /// <summary>D-168 (2026-12-04): the agent director's decision, when the caller ran it (proposals, pick, verdict).</summary>
    AgentTurnJournal? AgentDirection = null,
    /// <summary>
    /// D-444 (2026-12-18): the thread pass that shaped the pre-manager candidate pool. It is carried through a manager
    /// re-selection (which is pinned and skips the pass) so the inspect page can show the classification and exclusions
    /// the manager actually saw, rather than the pinned report's post-pass view. Null when there was no live thread or
    /// the beat was a pin before the pass.
    /// </summary>
    ThreadSelectionReport? Thread = null);

/// <summary>
/// The outcome of one selection attempt: the chosen storylet and its report, or <c>null</c> plus the eligibility
/// report when nothing was selectable. The headless simulator records the report as a stall instead of throwing;
/// <see cref="StoryletSelector.Select"/> turns <c>null</c> back into <c>DRAMA-SEL-001</c>.
/// </summary>
public sealed record SelectionOutcome(SelectionResult? Result, EligibilityReport Report);

/// <summary>
/// D-142 spec v2 Ã‚Â§4/Ã‚Â§5/Ã‚Â§10.10: WHAT THE ACT BUDGET DID ON THIS BEAT, journaled as plan data and emitted as the
/// <c>budget-spent</c> / <c>budget-finish-exempt</c> debug event. It records the scene kind, the kind's budget, the acts
/// already landed, and the two decisions the spec separates: whether the budget was SPENT (promotion allowed) and whether
/// an eligible finish was actually promoted (finding 2: promotion is not eligibility). Nothing here can make an
/// ineligible finish eligible.
/// </summary>
public sealed record BudgetPromotion(
    string ActKind,
    int ActBudget,
    int ActsLanded,
    bool Spent,
    bool FinishAllowed,
    bool FinishPromoted,
    bool FinishExempted);

/// <summary>
/// D-444 (2026-12-18): the thread pass's own journal. The final eligibility report can be a pinned re-selection that
/// skips the coherence passes, so it cannot show why the manager did not receive a candidate. This report is taken at
/// the moment <c>ApplyThread</c> shapes the pre-manager pool: the live thread, the classifier's kind for every
/// candidate, its decision, and the before/after eligibility the manager actually saw.
/// </summary>
public sealed record ThreadSelectionReport(
    string LiveKind,
    int LiveScene,
    int LiveStartedAtStep,
    int LiveBeats,
    bool CanResolve,
    bool EscapeHatch,
    IReadOnlyList<ThreadCandidateDecision> Candidates);

/// <summary>One candidate in the thread pass, with the kind the classifier derived and the pass's disposition.</summary>
public sealed record ThreadCandidateDecision(
    string StoryletId,
    string? Kind,
    string Decision,
    string? Reason,
    bool EligibleBefore,
    decimal SalienceBefore,
    bool EligibleAfter,
    decimal SalienceAfter,
    decimal? InterestMultiplier = null);

/// <summary>
/// B-170 T-S2-31 / ARCHITECTURE-V2 section 11 items 1-3, 5, 8: the storylet selector. It gathers the candidates, binds
/// their roles, evaluates eligibility (role binding, the initiator's own intention, preconditions, hard boundaries,
/// hard limits, cooldowns), scores salience (the exact five-term product of ARCHITECTURE-V2 section 11.2: intention
/// strength x interest x intensity-envelope fit x tendency bias), and draws a WEIGHTED candidate on
/// <c>director.select</c>.
/// The weighted draw is the design's variety mechanism (ARCHITECTURE-V2 line 320); salience sets the weights, it does not
/// veto. It never reads an arc recognizer, a step count, or a turn count (I-18). When nothing is eligible Ã¢â‚¬â€ or nothing
/// eligible has positive salience Ã¢â‚¬â€ it throws <c>DRAMA-SEL-001</c> with the eligibility report.
/// </summary>
public static class StoryletSelector
{
    /// <summary>B-170 DATA-MODEL 6.2: the weighted selection stream.</summary>
    public const string SelectStream = "director.select";

    /// <summary>B-170 DATA-MODEL 6.2: the role-binding tie-break stream.</summary>
    public const string TiebreakStream = "director.tiebreak";

    /// <summary>The intention strength a <c>World</c>-initiated storylet carries: the world needs no character's intention.</summary>
    public const decimal WorldIntentionStrength = 1m;

    /// <summary>The tag the escalation ladder carries, and the one the finish family carries.</summary>
    private const string LadderTag = "ladder";

    private const string FinishTag = "finish";

    /// <summary>
    /// THE FINISH IS HIS ORGASM (2026-11-29, operator): a finish beat that writes <c>finish{a: wife, Ã¢â‚¬Â¦}</c> is HER peak, not
    /// the encounter's end. See <see cref="IsHisFinish"/>.
    /// </summary>
    private const string FinishHerTag = "finish-her";

    /// <summary>
    /// THE GENERIC FINISH (2026-11-29): a finish that ends ANY act Ã¢â‚¬â€ its own precondition requires an act in progress, and
    /// its place is derived from the act's family. It is the fallback that guarantees every encounter can end; a specific
    /// finish is preferred whenever one matches the open act (see <see cref="ApplyFinishReservation"/>).
    /// </summary>
    private const string GenericFinishTag = "finish-generic";

    /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): the named failure a candidate carries when a reserved finish beat
    /// displaced it. It reads in the eligibility journal exactly like the other pass failures.
    /// </summary>
    private const string FinishReservedFailure = "finish:reserved-for-the-encounter";

    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the named failure a finish-renderer carries when no finishing move is
    /// permitted in this state (her limits, the act family, his intensity). It is an eligibility failure, never a penalty.
    /// </summary>
    private const string FinishNoPermittedMoveFailure = "finish:no-permitted-move";

    /// <summary>
    /// D-242 (2026-12-08, operator's facade brainstorm): the named failure a facade CONTACT act carries when the room's
    /// authored cover cannot hide its contact from the people who can see it. D-460 (2026-12-18) makes the audience the
    /// husband and any visible other people present, and the cover capacity is matched to the act family. The cover is
    /// the capacity, not a wall: the act stays eligible when a cover zone fits it (`RoomGraph.ReadFacadeForAudience`),
    /// and the pair's route when none does is the cover/slip, not the act. A display/approach (no contact family) is
    /// untouched.
    /// </summary>
    private const string FacadeNoCoverFailure = "facade:no-cover";

    /// <summary>D-460: the same cover failure for a contact act in an open scene with a visible guest audience.</summary>
    private const string ContactNoCoverFailure = "contact:no-cover";

    /// <summary>
    /// D-535 (session 9f3b8f38): a Public + Exposed encounter frame admits only contact acts authored
    /// <c>publicContact == Open</c> (D-527 handoff 01 policy row 10). A Covered contract under an Exposed frame is
    /// excluded by name; before this gate the engine opened the covered living-room acts as Exposed because the
    /// frame's policy gate was never implemented.
    /// </summary>
    public const string ExposedContactFailure = "exposure:exposed-contact";

    /// <summary>The tag that marks the single ending beat (2026-11-30): the move catalog stages it, not a per-act variant.</summary>
    private const string FinishRendererTag = "finish-renderer";

    /// <summary>
    /// THE BUDGET MUST BE SPENDABLE (2026-11-29): the named failure a warm-up act carries on the last act beat the scene's
    /// budget allows, when a finishable act is available. It reads in the journal exactly like the other pass failures.
    /// </summary>
    private const string FinishableLastActFailure = "budget:must-end-finishable";



    /// <summary>
    /// How much of its interest an ORDINARY candidate keeps while a scene is open and the pair are together. The
    /// measured default night spent 20 of 24 beats on party, husband and background agendas around 4 ladder rungs: the
    /// pool was not hostile, it was flat, and a scene never formed. Inside a scene the scene IS the story, so the
    /// ordinary pool is damped to a fifth of its authored interest while ladder and finish keep theirs. This is a
    /// multiplier on the existing interest term (one of the five salience terms), not a sixth term; the interrupted
    /// families (frame, watch, concealment) keep full interest because an interruption must still be able to win.
    /// </summary>
    public const decimal SceneOrdinaryInterestCap = 0.2m;

    /// <summary>
    /// D-306 (2026-12-11): the near-catch is likelier when the husband is ONE ROOM AWAY. A preference, never a gate: the
    /// interest term gains this multiplier when his place is adjacent to the pair's; nothing is excluded by it.
    /// </summary>
    public const decimal NearCatchAdjacencyInterestBonus = 1.25m;

    /// <summary>The near-catch storylet id.</summary>
    public const string NearCatchId = "discovery.near-catch";

    /// <summary>D-588: the take-cover storylet id - the encounter's starter.</summary>
    public const string CoverStarterId = "cover.pair.take";

    /// <summary>D-588: the named refusal the promoted cover beat places on every other eligible candidate.</summary>
    public const string CoverStarterFailure = "encounter:the-cover-starter-opens";

    /// <summary>
    /// The failure a between-scenes gap adds: the escalation family is INELIGIBLE for exactly the beat after a scene
    /// closes, then free to open the next one. It is not a cooldown and reads no clock Ã¢â‚¬â€ the caller derives
    /// <see cref="SceneSelectionContext.GapActive"/> from committed facts and the previous step index.
    /// </summary>
    public const string SceneGapFailure = "scene-gap";

    /// <summary>
    /// The failure an ordinary candidate carries while an open scene has an eligible escalation beat: the scene runs
    /// to its finish or to a real interruption, not to a cut back to the party. It is conditional (only when escalation
    /// can actually continue) and never applies to the interrupted families.
    /// </summary>
    public const string SceneContinuityFailure = "scene-continuity";

    /// <summary>
    /// D-518: retained for journal/history compatibility. No selection pass forces a beat on this cadence.
    /// </summary>
    public const int EscalationReservationEveryBeats = 3;

    /// <summary>
    /// D-518: retained for journal/history compatibility. No selection pass emits this failure any longer.
    /// </summary>
    public const string EscalationReservedFailure = "escalation:reserved";

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): how much of its interest an eligible FINISH keeps once the ladder has reached the
    /// permitted intensity ceiling (<c>ladder depth &gt;= window ceiling</c>). At that point the ladder cannot render
    /// hotter Ã¢â‚¬â€ a deeper rung has the same band and the same register Ã¢â‚¬â€ so the finish is the only escalation the scene
    /// still has, and without the multiplier the rung's interest (which saturates the authored 80 cap) outdraws a finish
    /// the scene's own state already admitted. Measured defect it answers: the operator's default night (seed 7, 25
    /// beats) reached 5a with ZERO finishes, and the reservation was forcing the highest-salience rung on every third
    /// beat of the whole scene. It scales the existing interest term (like the thread bias and the scene cap), not a new
    /// salience term.
    /// </summary>
    public const decimal FinishAtCeilingInterestMultiplier = 3m;

    /// <summary>
    /// D-142 spec v2 Ã‚Â§5 (Amendment 1, reviewer-required): how much MORE an eligible finish keeps on a beat whose scene
    /// kind's act budget is spent. It multiplies <see cref="FinishAtCeilingInterestMultiplier"/>, it is never stacked with
    /// itself, and it applies BELOW the intensity ceiling as well as at it: a brief at depth 1-2 never reaches the window
    /// ceiling, so a ceiling-only term would be dead code in the promotion's primary case.
    /// <para>
    /// <b>I-18 (no script).</b> This is a counter that PROMOTES an already-eligible outcome; it cannot make an ineligible
    /// finish eligible (the finish's own gates are untouched) and it demands no action. Measured rationale: the audit
    /// (<c>D142-ELIGIBILITY-AUDIT.md</c>) shows the four <c>finish.*.her</c> variants are eligible a beat after the act,
    /// while a rung's interest saturates the authored 80 cap Ã¢â‚¬â€ 3x alone loses that draw on the beats the reservation does
    /// not own, 4.5x wins it on the beat the budget names.
    /// </para>
    /// </summary>
    public const decimal BudgetFinishBonus = 1.5m;

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the tag a scenario's ARRIVAL beat carries. While a beat carrying it
    /// is eligible, the beat is reserved for it (see <see cref="ApplyArrivalReservation"/>): the night must begin with the
    /// cast in one room before anything else can happen, because every theme's spark needs the three co-present and the
    /// measured default night (pack 1.6.11) never put them there.
    /// </summary>
    public const string ArrivalTag = "content:arrival";

    /// <summary>
    /// THE ENCOUNTER'S OWN RELOCATION (D-284, 2026-12-09): the tag the slip-away / private-room beats carry. They are the
    /// pair's route out of a place that cannot hold the next act (the facade whose cover hides only the clothed rungs), so
    /// they are the ESCALATION CONTINUING ELSEWHERE, never a competing thread: `SceneThread.KindOf` maps the tag to
    /// Escalation before the conceal rule, the open-scene continuity pass spares them, and when the scene's budget is spent
    /// with no finish and no finishable act eligible, the scene-exit reservation hands the beat to them instead of letting
    /// the ladder cycle the rungs the place admits. A route, never a forced scene: when no route is eligible the
    /// reservation does nothing.
    /// </summary>
    public const string RelocationTag = "content:relocation";

    public const string EncounterPolicyRouteOrBlockFailure = "encounter-policy:route-or-block";

    public const string EncounterPolicyFinishNotAllowedFailure = "encounter-policy:finish-not-allowed";
    public const string NonFinishEndFailure = "encounter:non-finish-end-reserved";
    public const string EncounterEndTag = "content:encounter-end";

    /// <summary>The failure every other candidate carries on the beat the scene's own exit route owns.</summary>
    public const string SceneExitFailure = "scene:route-out";

    /// <summary>
    /// D-372 (2026-12-14, session a83efe65 step 11): an open encounter must never have no act/finish available. The
    /// "leave the pool alone" fallback let world.movement.husband-cards take an encounter beat when a bad state
    /// transition made the ladder impossible, and the night fell to om.flirt and a location drift next. This is the
    /// explicit blocker when no ladder act, finish, or designed transition survives.
    /// </summary>
    public const string OpenEncounterNoActFailure = "encounter:no-act-or-finish";

    /// <summary>
    /// FINISH-RESOLVE RESERVATION (2026-12-03): the tag a resolve beat carries (the facial aftermath, the creampie
    /// cleanup, the wipe). While one is eligible after an unresolved finish, every other candidate is excluded.
    /// </summary>
    public const string FinishResolveTag = "content:finish-resolve";

    /// <summary>The failure every other candidate carries on the beat an eligible finish-resolve owns.</summary>
    public const string FinishResolveFailure = "finish:resolve-reserved";

    /// <summary>FINISH-RETURN RESERVATION (2026-12-03): the tag the return beat carries.</summary>
    public const string FinishReturnTag = "content:finish-return";

    /// <summary>The failure every other candidate carries on the beat an eligible finish-return owns.</summary>
    public const string FinishReturnFailure = "finish:return-reserved";

    /// <summary>
    /// D-378: the tag the rendered watcher-return storylet carries. It is the content half of the watcher lifecycle â€”
    /// the beat that shows him leaving the dark and getting back before the wife's return.
    /// </summary>
    public const string WatcherReturnTag = WatcherReturnFacts.WatcherReturnTag;

    /// <summary>The failure every other candidate carries on the beat the watcher-return owns.</summary>
    public const string WatcherReturnFailure = "watcher:return-reserved";

    /// <summary>
    /// D-289 (2026-12-09, session a3290526 steps 13-14): after a finish has returned her to her husband, the return
    /// SETTLES before the story takes her away again - her composure (and, when he is attentive, his read) owns the beat.
    /// The tag is on <c>wife.composes</c> and <c>husband.reads</c>; the entries' own gates bound the window.
    /// </summary>
    public const string ReturnSettleTag = "content:return-settle";

    /// <summary>D-466: the wife's post-encounter realization beat. It is the post-encounter window's exit.</summary>
    public const string RealizationTag = "content:realization";

    public const string ReturnSettleFailure = "return:settle-reserved";

    /// <summary>
    /// D-629 (2027-01-01): the watcher-follow family. The base row is the voyeurism follow; the
    /// <c>.hunting</c> and <c>.ashamed</c> rows are the same reserved beat's jealousy and humiliation registers.
    /// The owner check must recognize the whole family, not only the base id.
    /// </summary>
    public const string WatcherFollowId = "conceal.watcher.follow";

    /// <summary>
    /// D-315 (2026-12-11): the couple relocated away from the concealed watcher, so the beat is reserved for
    /// <c>conceal.watcher.follow</c> (the watcher's own move) before the finish. The finish can wait one beat; the
    /// watcher cannot follow after the act is already over.
    /// </summary>
    public const string WatcherFollowFailure = "watcher:follow-reserved";

    /// <summary>D-621 Slice 2: the non-concealed watcher had no perceived departure/overheard cue.</summary>
    public const string WatcherFollowCueFailure = "watcher:follow-cue-missing";

    /// <summary>D-621 R9: a compersion no-watch marker excludes the watcher and watch lanes for this encounter.</summary>
    public const string HusbandNoWatchFailure = "husband:no-watch";

    /// <summary>
    /// D-315 (2026-12-11): the head step wrote the watcher's <c>watch-response</c>; the next beat is reserved for the
    /// matching <c>watch.*</c> beat so the response reaches the page before the pair's next act/finish.
    /// </summary>
    public const string WatcherResponseFailure = "watcher:response-reserved";

    /// <summary>The failure every other candidate carries on the beat an eligible arrival owns.</summary>
    /// <summary>
    /// NO SILENT BEATS' sibling (D-048/D-049, 2026-11-26): the number of consecutive committed beats of ONE act kind after
    /// which that kind is no longer a candidate. The measured night played EIGHT consecutive ladder beats and then twenty
    /// beats in which only two principal roles were ever bound; nothing in selection could see the run, because the only
    /// history a beat received was a bag of tags and a tension number.
    /// </summary>
    public const int AlternationRun = 3;

    /// <summary>The eligibility failure a candidate earns when its act kind has just run <see cref="AlternationRun"/> beats.</summary>
    public const string AlternationFailurePrefix = "alternation:";

    /// <summary>
    /// PRINCIPAL ROTATION (D-049, 2026-11-26): if the husband has not been bound for this many consecutive beats he is due,
    /// and a beat that does not bind him is not a candidate while a beat that does is available. Four is the plan's number
    /// ("bound at least once in every 4 beats").
    /// </summary>
    public const int HusbandRotationBeats = 4;

    /// <summary>The eligibility failure a candidate earns when the husband is due and it does not bind him.</summary>
    public const string HusbandDueFailure = "husband:due";

    /// <summary>B10: the fact type a stated intention is committed as.</summary>
    public const string IntentionFactType = "intention";

    /// <summary>The named refusal a beat that does not bind a live stated intention carries.</summary>
    public const string IntentionFailure = "intention:due";

    public const string ArrivalReservedFailure = "arrival:reserved";

    /// <summary>
    /// NO SILENT BEATS (D-035/D-036, 2026-11-27): the eligibility failure a storylet earns when none of its roles renders
    /// Ã¢â‚¬â€ it would be a beat with no prose at all. The plan's option (b): it may not be the WHOLE of a beat while a beat
    /// that can render one is available.
    /// </summary>
    public const string DisplayInEncounterFailure = "display:act-open";

    /// <summary>
    /// D-357 (2026-12-13, session 16ca3505 step 11): a camera frame is not the encounter. While the scene has an open act, a
    /// frame-family candidate is excluded BY NAME while a non-frame candidate is available - the operator's ruling: "they are
    /// in an encounter, next beat should be act". A night whose only drawable content is a frame still plays.
    /// </summary>
    public const string FrameInEncounterFailure = "frame:act-open";

    public const string SilentBeatFailure = "silent:no-render";

    /// <summary>
    /// D-048 (2026-11-28): how far back a storylet is refused a second time. Six beats is about one scene, so the same beat
    /// may come round again once the night has moved on but not twice inside the same stretch of it.
    /// </summary>
    public const int RecentRepeatWindow = 6;

    /// <summary>The named refusal a storylet that was chosen too recently carries.</summary>
    public const string RepeatFailure = "repeat:recent";

    /// <summary>
    /// THE FINISH FOLLOWS THE ACT (2026-11-29): the named refusal a finish carries when its own code list does not end the
    /// act recorded open. It is an eligibility failure, not a penalty: a finish that does not end the act on the page is not
    /// a candidate at all.
    /// </summary>
    public const string FinishNotTheOpenActFailure = "finish:not-the-open-act";

    /// <summary>
    /// True when at least one role of the storylet is staged by the writer (<see cref="StoryletRole.Renders"/>). A
    /// storylet with none of them produces no rendering position, so its step would render nothing: the night would jump
    /// time, journal facts and leave a hole in the page.
    /// </summary>
    public static bool RendersAnyRole(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        foreach (var role in storylet.Roles)
        {
            if (role.Renders)
            {
                return true;
            }
        }

        return false;
    }

    public static SelectionResult Select(SelectionRequest request)
        => RequireResult(TrySelect(request));

    /// <summary>Returns the selected result or reports the original selection's eligibility failures.</summary>
    public static SelectionResult RequireResult(SelectionOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        if (outcome.Result is null)
        {
            throw new DramaConfigurationException("DRAMA-SEL-001", Describe(outcome.Report.Candidates));
        }

        return outcome.Result;
    }

    /// <summary>
    /// The non-throwing selection path: identical evaluation and draws, but a request with nothing selectable returns
    /// <c>null</c> plus the eligibility report instead of <c>DRAMA-SEL-001</c>. Invalid catalog configuration and CEL
    /// errors still throw, because those are bugs, not an expected empty moment.
    /// </summary>
    public static SelectionOutcome TrySelect(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Candidates);
        ArgumentNullException.ThrowIfNull(request.Agents);
        ArgumentNullException.ThrowIfNull(request.Intentions);
        if (request.ExcludedStoryletIds is { Count: > 0 } excludedIds)
        {
            request = request with
            {
                Candidates = request.Candidates
                    .Where(candidate => !excludedIds.Contains(candidate.Id, StringComparer.Ordinal))
                    .ToList(),
            };
        }

        ArgumentNullException.ThrowIfNull(request.State);
        ArgumentNullException.ThrowIfNull(request.Cooldowns);
        ArgumentNullException.ThrowIfNull(request.BoundaryRules);
        ArgumentNullException.ThrowIfNull(request.Tendencies);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.IntensityWindow);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ScenarioId);

        if (request.RequiredCastRoles is { } requiredCastRoles)
        {
            for (var index = 0; index < requiredCastRoles.Count; index++)
            {
                if (string.IsNullOrWhiteSpace(requiredCastRoles[index]))
                {
                    throw ConfigError($"RequiredCastRoles[{index}] must be a non-blank role.");
                }
            }
        }

        var agents = new List<AgentRuntime>(request.Agents);
        var castIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in agents)
        {
            if (!castIds.Add(agent.AgentId))
            {
                throw ConfigError(
                    $"Kind='ScenarioSetup', EntryId='{request.ScenarioId}' field 'cast': "
                    + $"duplicate agent id '{agent.AgentId}'.");
            }
        }

        agents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var byId = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var candidate in request.Candidates)
        {
            if (!byId.TryAdd(candidate.Id, candidate))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{candidate.Id}': duplicate candidate.");
            }
        }

        var draws = new List<RngDraw>();
        var tiebreakIndex = request.TiebreakDrawIndex;
        var evaluations = new List<Evaluation>();

        if (request.PickedStoryletId is not null)
        {
            if (!byId.TryGetValue(request.PickedStoryletId, out var picked))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='Storylet', EntryId='{request.PickedStoryletId}': the picked storylet is not in the pinned catalog.");
            }

            var pinnedEvaluation = Evaluate(
                picked,
                request,
                agents,
                ref tiebreakIndex,
                draws,
                constrainedInitiatorAgentId: request.PickedInitiatorAgentId,
                constrainedPartnerAgentId: request.PickedPartnerAgentId);
            evaluations.Add(pinnedEvaluation);

            // D-273 (2026-12-09): THE PIN'S REPORT CARRIES EVERY CANDIDATE. The pin exists so the manager's pick is not
            // flipped; it is not a reason for the journal to forget what else was evaluated and why it lost. Evaluate the
            // rest for the REPORT only, on a scratch tiebreak stream so the pin's own draws are unchanged.
            var reportIndex = tiebreakIndex;
            var reportDraws = new List<RngDraw>();
            var reportRequest = request with
            {
                PickedInitiatorAgentId = null,
                PickedPartnerAgentId = null,
            };
            foreach (var entry in byId.Values)
            {
                if (string.Equals(entry.Id, picked.Id, StringComparison.Ordinal))
                {
                    continue;
                }

                EvaluateForEntry(entry, reportRequest, agents, ref reportIndex, reportDraws, evaluations);
            }

            // D-610: a pinned selection is still journaled with the crossed-pair baseline utility. The pin overrides
            // selection only; it must not omit the crossing multiplier from the report that explains the director's
            // other candidates. Apply the live report shift after all candidates are evaluated, before constructing
            // the pinned report.
            ApplyCrossingBias(evaluations, request);

            // D-190 (operator, 2026-12-05): THE PIN IS THE LAW. The coherence passes below (the thread/the scene
            // continuity/the escalation share/the alternation/the rotation/the repeat/the finish variation) exist to
            // shape an ordinary DRAW among many candidates. A pin is an explicit override, so it skips them - the same
            // way ApplyArrivalReservation already exempts a pinned beat. Without this, an eligible pinned beat could be
            // flipped to Eligible=false by a pacing rule that has no draw to shape, and the manager's pick silently lost.
            // D-191 (operator, 2026-12-05): THE MANAGER'S PICK IS COMMITTED, UNCONDITIONALLY. The envelope (envelopeFit
            // zeroing salience) and the coherence passes are BUGS when they block a legit pick: the wife's willingness
            // is the state's, and the manager chose this beat. The pin returns regardless of eligibility/salience; the
            // eligibility report keeps the facts (for the journal) but never refuses the pin.
            var pinnedReport = new EligibilityReport(
                evaluations.Select(evaluation => evaluation.Report).ToList(),
                picked.Id);
            return new SelectionOutcome(
                new SelectionResult(
                    pinnedEvaluation.Storylet,
                    pinnedEvaluation.Bindings,
                    pinnedEvaluation.Report.IntentionStrength,
                    pinnedEvaluation.BoundaryRuleIds,
                    pinnedReport,
                    draws,
                    pinnedEvaluation.SceneLocationId
                        ?? throw new DramaConfigurationException(
                            "DRAMA-SEL-001",
                            $"Storylet '{picked.Id}' is pinned but has no scene location: its place resolves to "
                            + "nowhere where its roles are (no declared location, no relocation destination, and no "
                            + "bound role on stage). A beat must happen somewhere (ARCHITECTURE-V2 section 16.1); "
                            + "the pin cannot be staged and the step is refused by name instead of being written at "
                            + "an empty place."),
                    pinnedEvaluation.ArrivedAgentIds),
                pinnedReport);
        }
        else
        {
            foreach (var entry in byId.Values)
            {
                EvaluateForEntry(entry, request, agents, ref tiebreakIndex, draws, evaluations);
            }
        }

        // NO SILENT BEATS (D-035/D-036, 2026-11-27). A storylet that stages nobody renders nothing, so its beat is a hole
        // in the page: the night jumps time, journals facts and the reader gets no prose. Measured twice in real nights Ã¢â‚¬â€
        // session 3a05e13a steps 33 (`world.gather`) and 39 (`world.arrival`), session abe001ae steps 34 (`world.gather`)
        // and 43 (`world.hot-tub-opens`). The plan's option (b): such a storylet may not be the WHOLE of a beat while a
        // beat that CAN render one is available.
        // <para>
        // The "while an alternative remains" guard is what made the first attempt at this wrong: refusing every silent
        // storylet outright broke twenty-odd orchestrator tests, because the fixtures' own beat is a zero-render world
        // beat and it is their ONLY candidate. A night whose only drawable content stages nobody must still play.
        // </para>
        ApplySilentBeatExclusion(evaluations);
        ApplyNoWatchExclusion(evaluations, request);

        // D-379 S3 (2026-12-15): STATE-AWARE EXPOSURE. An exposed act is judged on its own authored exposure requirement
        // against the LIVE place's undress cap (lifted by visible occupancy/cover), the open frame's own privacyFloor and
        // the live committed state â€” never a bare slipped-away fact, never a hardcoded private/public split and never a
        // second router. Ineligible by named exposure reason where the place cannot host the act.
        ApplyExposureRequirement(evaluations, request);

        // THE LADDER OWNS AN OPEN ENCOUNTER (D-334, 2026-12-13, session 45e7a979 step 12). The exhibitionism display family
        // is the invitation to the encounter, not an intermission inside it: the wife's own-pleasure proposal picked
        // `display.bend` at 0.954 in the middle of an oral act and the page broke its flow. While an act is OPEN a display
        // family is excluded BY NAME, and only while a non-display beat is available (the rule shape this file uses).
        ApplyDisplayOutOfEncounterExclusion(evaluations, request);
        ApplyFrameOutOfEncounterExclusion(evaluations, request);
        ApplyEncounterPolicyRules(evaluations, request);

        // D-462 (2026-12-18): the act ladder's one-drawing-per-rung pass is removed. The base act and its three
        // registers are all legal candidates; the open-act continuation preference in the agent policy lets the
        // chosen act repeat/vary/escalate without the rung siblings being suppressed.

        // THE FACADE COVER IS THE CAPACITY (D-242, 2026-12-08, operator's facade brainstorm; D-460 2026-12-18: the
        // audience is the husband AND any visible other people, and a kiss/neck needs a face-hiding cover). A contact act
        // is drawable only when the room's authored cover can hide its family from the people who can see it; when no
        // cover fits, the act is not the beat - the cover/slip is the route, and the manager's pick is still law for
        // whatever remains. It is an eligibility failure (`facade:no-cover` / `contact:no-cover`), the same shape as the
        // other pass failures, and it runs before the theme pass so a theme's family capability sees the truth.
        ApplyFacadeCover(evaluations, request);
        ApplyExposedContactGate(evaluations, request);
        ApplyRegisterProgression(evaluations, request);

        // THE SITUATION MODEL (D-271): the SHAPE of the encounter is the scene's, not a theme's. A shape-exclusive act whose
        // shape is not this beat's shape is not a candidate - a brief's quickie does not play in a long night's room, and the
        // facade acts do not play after they slipped away. The fling is neutral: its first-time history gates it.
        ApplyShapeGate(evaluations, request);

        // D-306 (2026-12-11): a preference, not a gate - the near-catch is likelier when the husband is one room away.
        ApplyNearCatchAdjacency(evaluations, request);

        // D-275 (2026-12-09): THE CONSENT FRAME gates its own families. The husband''s disposition decides stag vs cuckold and
        // neither frame may borrow the other's beats: the permission set is stag-only, the humiliation set cuckold-only.
        ApplyConsentFrame(evaluations, request);

        // D-278 (2026-12-09): THE MODE BIASES, IT NEVER FORCES. When the reawakening has armed this session, the high rungs
        // (3x and up) are likelier - the NSFW dial to 11 - but every candidate stays a draw.
        ApplyModeBias(evaluations, request);

        // POST-CROSSING (2026-12-09): THE CROSSING CHANGES THE ACTORS, NOT THE RULES. For a pair that has crossed, the
        // other man's courtship moves keep existing but lose their pull and the direct moves and her invitations gain it
        // (a multiplier on the existing interest). No candidate is excluded and no family is retired: the same pool, the
        // same gates, a different draw.
        ApplyCrossingBias(evaluations, request);

        // D-462 (2026-12-18): the start-rung preference is removed from selection. The frame's StartRungMode remains in
        // plan data for now, but it no longer ranks or scales acts; the act's own state/place/consent gates decide what
        // is admitted. The rung codes are identity/history only for this cut.

        // THE IGNITION PASS (2026-11-21, THEMES-IGNITE): themes leave the selection draw. Every eligible spark is tested
        // on its own stream, at most one takes a free slot, and the live themes' stage beats are then gated and biased.
        // It runs before the continuity pass so a spark that did not ignite is not a selectable escalation beat.
        var ignition = ApplyThemes(evaluations, request, agents, draws);

        // THEME-ARC (2026-11-21): the retired theme machine (D-06). The 40 theme.<family>.{spark,pattern,risk,peak,after}
        // entries are still evaluated (the ignition pass needs their spark eligibility) but they are never candidates:
        // every content:theme entry is excluded here, by tag, with the named failure. The pack keeps the entries.
        RetireThemeChain(evaluations);

        // THE SCENE'S END AND ITS AFTERMATH ARE RESERVED BEFORE THE STORY PASSES (2026-12-06, session abb4649d step 43).
        // These three ran last, after the thread/theme/continuity/alternation/rotation passes. A live escalation thread
        // excluded every resolve beat with `thread:escalation` (and a live theme would use `theme:reserved`), so the
        // finish-resolve reservation was a no-op and a theme beat played instead of the aftermath. They are the scene's
        // legal end, so they reserve the beat first; the later passes only shape what remains.
        // D-397 (2026-12-16, session f093d9bb steps 12-13): the post-slip trail is a SPECIFIC one-shot catch-up, not
        // the ordinary follow. The pair slipped away at step 12 while an act was still open; at step 13
        // `conceal.watcher.trail` was eligible, but D-363/D-365's open-act ownership ran first and zeroed it, so the
        // trail did not fire until step 24 - after the second encounter had already finished. The watcher never caught
        // the first act. D-316's catch-up must therefore run BEFORE the open-act ownership; the open act still owns the
        // beat against the ordinary follow/response reservations below.
        ApplyWatcherTrailReservation(evaluations, request);
        // D-621 Slice 4: the oblivious interrupt is an authored seeded event, not a proposal race, and must own the beat
        // before the open-act and seam passes.
        ApplyHusbandInterruptEvent(evaluations, request, draws);

        // D-363 (2026-12-14, session 6064da8e steps 8-9): THE OPEN ACT OWNS THE BEAT, before the watcher's follow.
        // In the measured session `act.gaze` opened 1a at step 8; step 9 still had `act.kiss` (1c) eligible, but D-315's
        // D-609 (2026-12-29, session b032be24): a private-relocation follow is the first watcher move after the pair
        // leaves for the private room. It must own that beat; it is never displaced by an eligible ladder act and never
        // re-fires after scene-close/watcher-return. The follow reservation also retains D-315's finish-before-follow
        // boundary only while the encounter scene is open.
        ApplyWatcherFollowReservation(evaluations, request);
        ApplyWatchResponseReservation(evaluations, request);

        // D-363 remains the ladder's ownership rule, but it runs after the relocation follow and watcher response
        // reservations. If the follow reserved the beat, it excludes the ladder and its alternatives already.
        ApplyLadderOwnsTheOpenAct(evaluations, request);

        ApplyFinishReservation(evaluations, request);
        ApplyFinishResolveReservation(evaluations, request);
                ApplyWatcherReturnReservation(evaluations, request);
        ApplyFinishReturnReservation(evaluations, request);
        ApplyReturnSettleReservation(evaluations, request);

        // D-379 S2 (2026-12-15): THE PRIVATE ROUTE IS A SELECTED BEAT, ONCE. The frame's own route policy (its
        // `locationPolicy`/`routeRequired`/`routeCompletedAtStep`) is the one trigger source: a required frame whose
        // current place fails its own `privacyFloor` reserves its named producer, and an open encounter whose ladder is
        // stuck in the current place (no eligible real ladder act, no finish pending or reserved) reserves the route
        // the frame owes. Both fire only while no route has completed in this frame, only for the frame's own named
        // producer, and only when the earlier reservations have not already taken the beat. D-284 stays the
        // cannot-finish route-out; this pass never widens it. A completed frame never routes again: the pass excludes
        // the route producers from the ordinary draw (except when D-284's terminal case owns the beat, which keeps its
        // own trigger and may still use the same relocation beats to reach a finishable place).
        ApplyRouteOpenerPreEncounterGate(evaluations, request);
        ApplyRouteReadinessGate(evaluations, request);

        ApplyPrivateRouteReservation(evaluations, request);

        // D-284 (2026-12-09): A SCENE THAT CANNOT REACH A FINISHABLE ACT TAKES THE PAIR'S ROUTE OUT. When the scene's
        // budget is spent, no his-finish is eligible and no FINISHABLE act is eligible (the only acts the place admits
        // cannot end the encounter), the beat is reserved for the pair's own relocation/slip -- the escalation continues
        // in the place that can hold it -- instead of letting the ladder cycle the rungs the old place admits. The route
        // is the cover/slip the plan already names (D-242); when no route is eligible the pass does nothing.
        ApplySceneExitReservation(evaluations, request);

        // COHESION STAGE 1 (2026-11-22): the scene's thread. While a thread is live a beat that continues it keeps 3x its
        // interest, a beat that RESOLVES it keeps 2x, a world beat keeps 0.35x, and an ordinary beat of another kind is
        // not a candidate at all. Escalation and a live theme's beats are exempt (the scene's spine and the theme's own
        // life, see the reasons on ApplyThread). No live thread (or no SceneThreadState supplied) is a no-op.
        var threadReport = ApplyThread(evaluations, request);

        // D-466: the post-encounter window's own serial and exit. It runs after the thread pass because the phase's
        // realization is allowed to resolve a live conceal thread; it runs before the theme/escalation reservations so
        // the new approach (the public facade, the display, the invitations) cannot claim the post-encounter beat.
        ApplyPostEncounterPhase(evaluations, request);

        // THEME-ARC (2026-11-21): the act reservation. While a theme is live, one beat slot is reserved for one of its own
        // acts. D-518 removed the every-third-beat escalation reservation, so there is no forced ladder claim for a
        // theme reservation to outrank; the theme's own reservation remains the live-theme rule.
        var reservation = ApplyThemeActReservation(evaluations, request, ignition.Live);

        // THE BUDGET MUST BE SPENDABLE (2026-11-29, operator: "if there is only 3 beats allowed then it needs to escalate
        // quicker to higher band, handjob, oral, penetrative then there is should be able to orgasm and finish"). A warm-up
        // act (bare skin 2a, undress 2b, his cock out 2c, her breast 2d) is in NO finish's code list, so a short encounter
        // that spends its last allowed act on one can never end: the promotion fires and finds nothing (session b0655892
        // stopped at 2b). The LAST act beat the budget allows must therefore be one a finish can end, whenever such an act
        // is eligible; otherwise the pass does nothing and the beat plays as before.
        ApplyFinishableLastAct(evaluations, request);

        // THE SCENE CONTINUITY PASS (2026-11-20): while a scene is open, the pair are together, and an escalation beat is
        // actually eligible, the ordinary pool is not merely damped Ã¢â‚¬â€ it is not a candidate. "Runs to a finish or a real
        // interruption" cannot be left to a 3-4% draw when the measured failure was the scene never forming at all; the
        // interrupted families keep full eligibility, so the scene can still be seen, heard, covered or interrupted.
        // THEMES-LIVE (2026-11-21): a live theme's own beats are exempt too when they are SEX ACTS (they write a rung or
        // are a finish). A non-act theme beat is not: session abb4649d step 43 played `reawaken.attention-lands` after an
        // act because the exemption admitted the whole theme family. Ruling B: while the act is in progress, do sex acts.
        // Ã‚Â§12 (2026-12-06): the stand-down is not only for an OPEN scene. When an act is eligible and the pair are
        // together in the PRE-scene (Phase None), the seduction/world beats are not the beat: the act opens the scene
        // (session 2d7b6513 step 26: the act was eligible and the proposition was picked). The Finished/Resolved phases
        // do not run this pass, so the finish's resolve/return is never excluded.
        // PRE-SCENE TRIGGER (2026-12-06, session 8b4584cf step 9): in the PRE-scene the trigger is the GATED act Ã¢â‚¬â€ the
        // ladder/finish the encounter opens on Ã¢â‚¬â€ not every beat that writes a rung. A story fact that mints a rung
        // (`fling.first-time` 2b, `affair.meets-again`, the group family) is NOT that act: the operator's own ruling
        // calls it "a story fact, not a sex act" (the LadderGate note, 2026-11-29) and the arc-content sort lists it as
        // an act violation. Nor is a display: her warm-up move must be able to be followed by his pursuit (the D-181
        // shape). Counting either as the trigger let the stand-down exclude the whole `om.*` family and leave the
        // ungated story fact as the only beat, so the wife proposed it at the 0.20 policy floor and the encounter opened
        // at 2b. The KEEP-SET below stays `IsSexAct` in both phases, so the display and the theme act are never the
        // ones excluded.
        var preScene = request.Scene is { IsOpen: false, Phase: EncounterPhase.None };
        var husbandSeam = EncounterSeam.Of(request) is EncounterSeamKind.S1PreEncounter
            or EncounterSeamKind.S2EncounterOpen
            or EncounterSeamKind.S3Departure;
        var standDownTrigger = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && (preScene ? IsEscalation(evaluation.Storylet) : IsSexAct(evaluation.Storylet)))
            {
                standDownTrigger = true;
                break;
            }
        }

        if (standDownTrigger
            && request.Scene is { PairTogether: true, GapActive: false }
            && (request.Scene.IsOpen || request.Scene.Phase is EncounterPhase.None))
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                var evaluation = evaluations[index];
                if (!evaluation.Report.Eligible
                    || IsSexAct(evaluation.Storylet)
                    || IsSceneInterruption(evaluation.Storylet)
                    || IsApproach(evaluation.Storylet)
                    || IsEncounterRelocation(evaluation.Storylet)
                    || IsRouteBeat(evaluation.Storylet)
                    || IsEncounterEnd(evaluation.Storylet)
                    || (husbandSeam && EncounterSeam.IsHusbandMove(evaluation.Storylet)))
                {
                    continue;
                }

                var failed = new List<string>(evaluation.Report.Failed) { SceneContinuityFailure };
                evaluations[index] = evaluation with
                {
                    Report = evaluation.Report with
                    {
                        Eligible = false,
                        Failed = failed,
                        Interest = 0m,
                        Salience = 0m,
                    },
                };
            }
        }

        // D-518 (2026-12-20, session 9dedd982): the encounter budget only. It records the authored act budget and, once
        // spent, promotes an ALREADY ELIGIBLE his-finish. The old every-third-beat escalation reservation forced one
        // highest-salience rung and excluded the rest of the legal menu, so touch/grind could remain the only choice
        // even after manual/oral/penetrative acts opened. No act is forced or excluded by this pass now.
        ApplyBudgetAllocation(evaluations, request, reservation, out var budgetPromotion);

        // ALTERNATION (D-048, 2026-11-26): no more than AlternationRun consecutive beats of one act kind. Measured night
        // 12caf9d3 played EIGHT consecutive ladder beats (19-26) with nothing in selection able to see the run. The cap
        // is checked before the finish variation because it is the coarser rule, and it may override the escalation
        // reservation: "the chooser's novelty/pacing must be able to override a high storyFit" is the plan's own words.
        ApplyAlternation(evaluations, request);

        // PRINCIPAL ROTATION (D-049, 2026-11-26): the husband is a principal of the night, and after beat 18 he was never
                // bound again. If he has been off the page for HusbandRotationBeats beats he is due, and a beat that does not bind
                // him is not a candidate while one that does is available.
                ApplyHusbandRotation(evaluations, request);

                // ORDER MATTERS: rotation is a COVERAGE rule (a principal who has been off the page must come back), so it runs
                // before anti-repetition. A beat forced due is not displaced by the recency window - it is the beat the night needs.
                ApplyRecentRepeatExclusion(evaluations, request);

                // B10 (2026-11-28, session 4b579265): A STATED INTENTION IS DUE. Beat 8 ended with Becky saying she would choose - but
        // after she had pushed him - and beat 9 never bound Ken, never staged the push, and returned her to the other men. The
        // intention is now a committed `intention` fact (pack: FactType/intention), and while it is live - committed on the
        // immediately previous step - a beat that binds the person it names is preferred over one that does not.
        ApplyStatedIntention(evaluations, request);

        // D-628 Q5: cover, slip-away and private-room routes compete through the normal proposal race.
        // Soft recent-opener damping is the only preference; it never reserves or displaces a route beat.
        ApplyRouteVarietyDamping(evaluations, request);

        // THE FINISH-VARIATION PASS (2026-11-21 night): the same finish variant may not repeat within a scene while
        // another admitted variant is available, and a repeated landing place is excluded while another place is
        // available. It runs after the continuity pass (which may already have removed ordinary candidates) and before
        // the report is built, so an excluded repeat is journaled with its named failure instead of disappearing.
        ApplyFinishVariation(evaluations, request);

        // THE ARRIVAL RESERVATION (2026-11-23): the night has to start with the cast in one room. It runs after every
        // other pass so nothing can exclude the arrival itself first, and before the report so the beats it displaced are
        // journaled with their named failure. A PINNED beat is an explicit override and is never displaced.
        ApplyArrivalReservation(evaluations, request);

        // D-446 (operator ruling, 2026-12-18): the response to an accepted advance is path data. A compromise withholds
        // the highest available act band so the lower counter-act is the one proposed (the higher act is never rendered
        // first); when an accepted advance is owed a place the pair's current room cannot host, the plan route is
        // reserved instead of being eligible-but-never-proposed (the 9cc8eeaa defect).
        ApplyAdvanceCompromiseCeiling(evaluations, request);
        ApplyPlanNeededReservation(evaluations, request);


        // THE ENCOUNTER ENDS ON THE FINISH / THE AFTERMATH (2026-11-29, 2026-12-03): the finish, finish-resolve and
        // finish-return reservations ran here originally; they are now applied BEFORE the thread/theme/continuity passes
        // (see the block after RetireThemeChain), because those passes could exclude the reserved family first.


        ApplyNonFinishEndReservation(evaluations, request);

        var report = new List<EligibilityCandidate>(evaluations.Count);
        foreach (var evaluation in evaluations)
        {
            report.Add(evaluation.Report);
        }

        EnforceOpenEncounterHasAction(evaluations, request);

        var selectable = new List<Evaluation>();
        var bestByStoryletId = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (bestByStoryletId.TryGetValue(evaluation.Storylet.Id, out var existingIndex))
            {
                var existing = selectable[existingIndex];
                if (evaluation.Report.Salience > existing.Report.Salience
                    || (evaluation.Report.Salience == existing.Report.Salience
                        && CompareEvaluationPoolCastOrder(evaluation, existing, request.Agents) < 0))
                {
                    selectable[existingIndex] = evaluation;
                }
            }
            else
            {
                bestByStoryletId.Add(evaluation.Storylet.Id, selectable.Count);
                selectable.Add(evaluation);
            }
        }

        if (selectable.Count == 0)
        {
            return new SelectionOutcome(null, new EligibilityReport(report, null));
        }

        var chosen = selectable[0];
        if (request.PickedStoryletId is null)
        {
            // ARCHITECTURE-V2 line 320: a WEIGHTED DRAW over the eligible candidates, with salience as the weight. The
            // seeded director.select draw is journaled; equal weights therefore give every tied candidate its share and
            // different seeds produce different sessions. Salience sets the weights; it does not veto.
            var draw = NextDraw(SelectStream, request.SelectDrawIndex, request.SessionSeed, "select");
            draws.Add(draw);

            var total = 0m;
            foreach (var evaluation in selectable)
            {
                total += evaluation.Report.Salience;
            }

            var target = draw.Value * total;
            var cumulative = 0m;
            foreach (var evaluation in selectable)
            {
                cumulative += evaluation.Report.Salience;
                if (target < cumulative)
                {
                    chosen = evaluation;
                    break;
                }
            }
        }

        var finalReport = new EligibilityReport(report, chosen.Report.StoryletId);
        var effects = new List<string>(ignition.Effects);
        // THEME-ARC: a drawn theme act commits its family's arc milestone with the beat (a code mapping table, no content
        // edit; the milestone effect is the declared explicit-milestone record).
        effects.AddRange(ThemeActMilestoneEffects(chosen.Storylet));
        effects.AddRange(ThemeWindowEffects(
            evaluations,
            ignition.Live,
            chosen.Storylet,
            request.StepIndex,
            request.Themes is not null));

        // LIVENESS (2026-11-22): the beat's theme counters. The running totals come from the caller (the previous beat's
        // journaled counters, threaded through ThemeState.Counters); this beat adds one ignition at most, the duds its
        // read released, the no-act refusals its spark journal carries, and the act it drew Ã¢â‚¬â€ counted only while the
        // family is live, which is exactly the honoured-window record the milestone commits with.
        ThemeIgnitionReport? themeReport = null;
        if (ignition.Report is { } ignitionReport)
        {
            var prior = ThemeCounters.None;
            var duds = 0;
            if (request.Themes is { } themeState)
            {
                prior = themeState.Counters;
                duds = themeState.DudReleases.Count;
            }

            var noAct = 0;
            foreach (var spark in ignitionReport.Sparks)
            {
                if (string.Equals(spark.Blocked, ThemeIgnition.NoActFailure, StringComparison.Ordinal))
                {
                    noAct++;
                }
            }

            var ignited = 0;
            if (ignitionReport.IgnitedTheme is not null)
            {
                ignited = 1;
            }

            // SECONDARY-THEMES (2026-11-23): the act's family list (the existing counter arm) plus the slot/reason records,
            // and the secondary-act arm the operator asked to see beside the dominant's.
            var actRecords = ChosenActRecords(chosen.Storylet, ignition.Live, reservation);
            var actFamilies = new List<string>(actRecords.Count);
            var secondaryActs = 0;
            foreach (var record in actRecords)
            {
                actFamilies.Add(record.Family);
                if (record.IsSecondary)
                {
                    secondaryActs++;
                }
            }

            themeReport = ignitionReport with
            {
                Reservation = reservation,
                ActFamilies = actFamilies,
                ActRecords = actRecords,
                Counters = prior.Add(ignited, noAct, duds, actFamilies, secondaryActs),
            };
        }
        return new SelectionOutcome(
            new SelectionResult(
                chosen.Storylet,
                chosen.Bindings,
                chosen.Report.IntentionStrength,
                chosen.BoundaryRuleIds,
                finalReport,
                draws,
                chosen.SceneLocationId
                    ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Storylet '{chosen.Storylet.Id}' was drawn with no scene location; a beat always happens "
                        + "somewhere (ARCHITECTURE-V2 section 16.1)."),
                chosen.ArrivedAgentIds,
                themeReport,
                effects,
                ignition.SceneCondition,
                budgetPromotion,
                Thread: threadReport),
            finalReport);
    }

    /// <summary>
    /// THE ARRIVAL RESERVATION (2026-11-23): while an ELIGIBLE candidate carries <see cref="ArrivalTag"/>, every other
    /// candidate is excluded with <see cref="ArrivalReservedFailure"/> and the arrival is drawn alone.
    /// <para>
    /// <b>Why a reservation and not only interest.</b> The measured default night never gathered the three: the arrival
    /// beat is World-initiated, so its salience is interest x envelope (intention strength is 1) against a pool of
    /// character beats whose intention strength scales to tens Ã¢â‚¬â€ authored at the interest ceiling of 80 it was still drawn
    /// about one beat in seven, and four beats of a seeded run missed it every time. Generous interest alone therefore made
    /// "the first beats bring them together" a dice roll that fails a third of all nights. The reservation makes it exact
    /// while keeping the rule a STATE gate, not a slot order: the content's own no-repeat fact (the beat's `scene-beat`
    /// trace) ends the window, so once the night has begun in one room this pass does nothing for the rest of the night,
    /// and a scenario with no `content:arrival` beat is untouched.
    /// </para>
    /// <para>
    /// A PINNED beat (an operator or harness pick) is an explicit override and is never displaced: the pass returns
    /// without touching the pool.
    /// </para>
    /// </summary>
    /// <summary>
    /// D-036 (2026-11-27): a storylet that stages nobody is not the whole of a beat when a beat that stages someone is
    /// available. It is refused by name (<see cref="SilentBeatFailure"/>) so the eligibility report says why, and it is
    /// left in the pool when it is the ONLY thing the night could play Ã¢â‚¬â€ a hole is bad, a step that cannot select is worse.
    /// </summary>
    /// <summary>
    /// D-334 (2026-12-13, session 45e7a979 step 12): a display is the invitation, not an intermission. The exhibitionism
    /// family stayed drawable through an open act - the wife's own-pleasure proposal picked "display.bend" at 0.954 while
    /// the pair were mid-act and the page lost its flow. While the scene has an open act, a display-family candidate is
    /// excluded BY NAME, and only while a non-display candidate is available: a night whose only drawable content is a
    /// display must still play.
    /// </summary>
    private static void ApplyDisplayOutOfEncounterExclusion(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { OpenActCode: { Length: > 0 } })
        {
            return;
        }

        var alternative = false;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && DisplayFamilies.FamilyOfStorylet(evaluation.Storylet.Payload) is null)
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || DisplayFamilies.FamilyOfStorylet(evaluation.Storylet.Payload) is null)
            {
                continue;
            }

            Exclude(evaluations, index, DisplayInEncounterFailure);
        }
    }

    /// <summary>
    /// D-357 (2026-12-13, session 16ca3505 step 11): a camera frame fired while the pair were mid-69 and she had just come.
    /// While an act is open, the frame family is excluded BY NAME, and only while a non-frame candidate is available.
    /// </summary>
    /// <summary>
    /// D-363 (2026-12-13, session 31fead6b steps 12-15): THE OPEN ENCOUNTER OWNS EVERY BEAT. While an act is open and a ladder
    /// beat is eligible, only the ladder plays: an act, a finish, or the watcher's own response/hiding family. The per-family
    /// exclusions (display D-334, frame D-357) were patches over the same hole - a `facilitate.look-away` took step 12 in the
    /// middle of a penetrative act, then the world moved the pair and the watcher had to follow. One rule instead of six.
    /// </summary>
    private static bool ApplyLadderOwnsTheOpenAct(List<Evaluation> evaluations, SelectionRequest request)
    {
        // D-364 (2026-12-14): the terminal finish owns its cleanup/resolve/return chain after the act. While those
        // reservations are pending, an open-act remembered from before the finish must not keep ladder/watcher beats
        // eligible and steal the cleanup beat. A HER in-act finish never sets these terminal flags, so the open act
        // continues and ActContinuity still owns it.
        // D-590 (harness f0ba0e67): the ladder owns the beat of an OPEN ENCOUNTER, not only of an open act. The route
        // beat opens the encounter and no act has landed yet, so gating on an open act left the encounter's beats to a
        // camera plant, a watcher and a display while acts were eligible - the encounter spent 0 of its 2 beats on acts.
        // This is the private encounter's concept: the frame owes its route, the route takes a beat, and the ladder
        // plays the rest.
        // D-590: an open encounter with no act landed yet still owes its ladder a beat, so the pass runs on the open
        // encounter; an encounter whose budget admits no act has no ladder to protect and is left alone.
        if (request.Scene is not
            {
                IsOpen: true,
                FinishUnresolved: false,
                FinishReturnPending: false,
            })
        {
            return false;
        }

        if (request.Scene.OpenActCode is not { Length: > 0 } && request.Scene.ActBudget <= 0)
        {
            return false;
        }

        // R3-02 + D-628 Q7: FinishPending is a budget state, not a guarantee that a finish or route can actually take
        // the beat. Hand ownership out of the ladder pass when an eligible promoted finish, an eligible D-284/D-535
        // exit, or a D-559 spent-budget non-finish end owns the beat.
        if (request.Scene.FinishPending)
        {
            var promotedFinishAvailable = evaluations.Any(evaluation =>
                evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && FinishVariation.IsFinish(evaluation.Storylet));
            var sceneExitAvailable = SceneExitRouteNeeded(evaluations, request)
                || CoverBlockedEscalationNeeded(evaluations, request);
            var nonFinishEndAvailable = NonFinishSpentBudgetExitNeeded(evaluations, request)
                && evaluations.Any(evaluation =>
                    evaluation.Report.Eligible
                    && evaluation.Report.Salience > 0m
                    && IsEncounterEnd(evaluation.Storylet));
            if (promotedFinishAvailable || sceneExitAvailable || nonFinishEndAvailable)
            {
                return false;
            }
        }

        var ladderAvailable = false;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && IsLadderActReady(evaluation.Storylet))
            {
                ladderAvailable = true;
                break;
            }
        }

        if (!ladderAvailable)
        {
            return false;
        }

        // THE ACT'S OWN BEAT IS NOT A FINISH BEAT. While a real ladder act is available and the budget has not spent
        // itself, a finish is not a rival beat (session 6064da8e step 9: keeping every finish drawable let
        // finish.manual.him take the act's beat in the ordinary draw). The budget's `FinishPending` is the one condition
        // that promotes a finish; until then the ladder owns the beat. D-363's report contract is unchanged: the
        // watcher family stays eligible/visible, but is not drawable while the real act is.
        // D-590: the budget promotion owns the beat on a spent beat even when FinishPending is not set (the fixture
        // that pins it has no open act), so a finish must not be zeroed as an unpromoted rival there.
        var finishIsPromoted = request.Scene is { FinishPending: true }
            || (request.Scene.ActBudget > 0
                && request.Scene.ActsLanded >= request.Scene.ActBudget
                && request.Scene.ActFinishAllowed);
        // D-372/D-284: the open-act ownership is the act's beat ONLY while the act can still finish the encounter. When
        // the budget is spent and no finish/finishable act is eligible, the scene needs its D-284 route out. Preserve the
        // relocation candidates so that reservation can take the beat; otherwise this pass marks them
        // `encounter:the-open-act-owns-the-beat` and the scene loops on the one low act the place admits (session
        // 64fcc280 evidence: act.gaze/act.grind.through-cloth only, brief.slip-away excluded).
        var sceneExitNeeded = SceneExitRouteNeeded(evaluations, request);
        // D-535: the facade cover could not host an escalation the pair are eligible for. Preserve the frame's route
        // producer (the slip) for the private-route reservation; otherwise this pass marks it
        // `encounter:the-open-act-owns-the-beat` and the pair settle for a lower lap act instead of slipping.
        var coverBlockedEscalation = CoverBlockedEscalationNeeded(evaluations, request);
        // D-621 Slice 3/IG-09: S2 (encounter open, no act landed, budget not spent, no husband move in this encounter)
        // and S3 (fresh departure, when the follow reservation did not take the beat) keep the husband's seam move as
        // an eligibility-window candidate instead of letting D-363'S open-act ownership zero it.
        var husbandSeamOpen = EncounterSeam.Of(request) is EncounterSeamKind.S2EncounterOpen
            or EncounterSeamKind.S3Departure;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (IsLadderActReady(evaluation.Storylet))
            {
                continue;
            }

            // D-379 S2 (2026-12-15, session c4d1f1fe step 10): the budget promotion preserves the finish FIRST.
            // IsLadderBeat includes a finish, so the general "zero the ladder beat" branch below used to erase the
            // promoted finish before the preserve branch could run; every later pass then saw salience 0 and the
            // encounter looped through lateral acts forever. Preserve the finish here, then zero an UNpromoted finish
            // explicitly: an ordinary act beat must not let a finish steal the beat.
            if (FinishVariation.IsFinish(evaluation.Storylet))
            {
                if (!finishIsPromoted)
                {
                    evaluations[index] = evaluation with
                    {
                        Report = evaluation.Report with { Salience = 0m },
                    };
                }

                continue;
            }

            if (IsLadderBeat(evaluation.Storylet))
            {
                evaluations[index] = evaluation with
                {
                    Report = evaluation.Report with { Salience = 0m },
                };
                continue;
            }

            if ((sceneExitNeeded || coverBlockedEscalation) && IsEncounterRelocation(evaluation.Storylet))
            {
                // The D-284 cannot-finish route out, or D-535's cover-blocked escalation route, is the designed
                // continuation; it is not the open act's rival.
                continue;
            }

            // D-580: the cover/concealment family is the pair's own risk beat â€” taking cover DURING an act is the
            // designed continuation ("being nearly seen is what makes this better"), not the act's rival. Preserved
            // like the watcher family and the D-284/D-535 relocations.
            if (IsConcealmentBeat(evaluation.Storylet))
            {
                continue;
            }

            if (husbandSeamOpen && EncounterSeam.IsHusbandMove(evaluation.Storylet))
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, "encounter:the-open-act-owns-the-beat"],
                },
            };
        }

        return true;
    }

    /// <summary>
    /// D-363's trigger is a REAL LADDER ACT, not a finish and not the watcher family. A finish is the encounter's own next
    /// move once the budget is spent, so it must not count as an "act beat available" that excludes the watcher's designed
    /// catch-up before the finish. A watcher-only pool likewise cannot own the beat through this rule.
    /// </summary>
    private static bool IsLadderActReady(StoryletEntry storylet)
        => ActRungs.CodeOf(storylet.Payload) is not null;

    /// <summary>
    /// D-580: the cover/concealment family â€” the pair's own risk beat. A beat carrying the <c>content:concealment</c>
    /// or <c>agenda:conceal</c> tag is preserved by the open-act ownership pass instead of being zeroed.
    /// </summary>
    private static bool IsConcealmentBeat(StoryletEntry storylet)
        => storylet.Payload.Tags.Contains("content:concealment", StringComparer.Ordinal)
            || storylet.Payload.Tags.Contains("agenda:conceal", StringComparer.Ordinal);

    /// <summary>D-363: the beats the open encounter keeps - an act (a rung code), a finish, or the watcher's own family.</summary>
    private static bool IsLadderBeat(StoryletEntry storylet)
        => ActRungs.CodeOf(storylet.Payload) is not null
            || FinishVariation.IsFinish(storylet)
            || storylet.Id.StartsWith("watch.", StringComparison.Ordinal)
            || storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal);
    private static void ApplyFrameOutOfEncounterExclusion(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { OpenActCode: { Length: > 0 } })
        {
            return;
        }

        var alternative = false;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && !IsFrameStorylet(evaluation.Storylet))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || !IsFrameStorylet(evaluation.Storylet))
            {
                continue;
            }

            Exclude(evaluations, index, FrameInEncounterFailure);
        }
    }

    private static bool IsFrameStorylet(StoryletEntry storylet)
        => storylet.Id.StartsWith("frame.", StringComparison.Ordinal);
    private static void ApplySilentBeatExclusion(List<Evaluation> evaluations)
    {
        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && RendersAnyRole(evaluation.Storylet.Payload))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || RendersAnyRole(evaluation.Storylet.Payload))
            {
                continue;
            }

            Exclude(evaluations, index, SilentBeatFailure);
        }
    }

    /// <summary>
    /// D-048's second half, measured on a real night (2026-11-28): the director may repeat the SAME storylet within a few
    /// beats even though it never plays four of one KIND in a row. Night <c>11b1053a</c> ran <c>husband.confront</c> five
    /// times and <c>ambient.more-guests</c> four times in 43 beats, alternating with each other so the consecutive-family cap
    /// never fired (the second is ambient with a 0-step cooldown, the first a 1-step cooldown). The night reads as a loop of
    /// two scenes, which is the defect this workstream exists for, in a shape the kind cap cannot see.
    /// <para>
    /// A storylet chosen in the last <see cref="RecentRepeatWindow"/> beats is refused while anything else is available.
    /// Refused BY NAME (<see cref="RepeatFailure"/>) so the eligibility report says why, and left in the pool when it is the
    /// only thing the night could play: a repeat is bad, a step that cannot select is worse.
    /// </para>
    /// </summary>
    /// <summary>
    /// B10 (2026-11-28, session 4b579265): the newest live <c>intention</c> fact names a person the next beat should reach. The
    /// pass prefers a candidate that binds that agent, by the same guarded rule as the husband rotation: it never empties the
    /// pool, so a night whose only drawable content does not bind them plays on rather than dying with DRAMA-SEL-001.
    /// </summary>
    /// <summary>
    /// D-588 (operator, 2026-12-26): the take-cover beat is the encounter's STARTER, so a willing, unobserved pair whose
    /// encounter has not opened yet gets it promoted rather than left to the weighted lottery. The measured defect: the
    /// actor's stats were at ceiling (arousal/thrill/libido 100, venturesome 90.8 of a 75-95 band) and the beat was
    /// eligible at 5-10% of the draw for four consecutive beats without ever being selected - willingness alone never
    /// converted into selection. The promotion fires only when the pair are together, no third party can see them, and no
    /// scene is open for them; the beat still has to be eligible (the display-response debt and the privacy clause still
    /// apply). It also survives the director's pin: a proposal for a rival beat is refused like any other, so the
    /// reserved beat is the law rather than a tie-breaker the manager can override (session 31f5c09b steps 3-6: the
    /// conditions held every beat, the reservation recorded no displacement, and the proposal always won the re-selection).
    /// </summary>
    /// <summary>D-597: hesitant register variant is superseded once wife arousal exceeds the authored ceiling or a non-hesitant act has already landed in the encounter.</summary>
    public const string HesitantSupersededFailure = "register:hesitant-superseded";

    private static void ApplyRegisterProgression(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.DirectorPolicy is not { } directorPolicy || request.State is not StateCelView celView)
        {
            return;
        }

        var maxArousal = directorPolicy.RequireHesitantMaxWifeArousal();
        var wife = request.Agents.FirstOrDefault(agent => string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal));
        if (wife is null)
        {
            return;
        }

        var arousalSuperseded = wife.Dims.TryGetValue("affect.arousal", out var wifeArousal) && wifeArousal > maxArousal;
        var encounterSuperseded = false;
        if (!arousalSuperseded && request.Scene is { IsOpen: true, EncounterId: { } encounterId })
        {
            var openStep = encounterId.OpenedAtStep;
            var hesitantSteps = new HashSet<int>();
            for (var i = 0; i < celView.State.Facts.Count; i++)
            {
                var fact = celView.State.Facts[i];
                if (fact.Truth
                    && fact.StepIndex >= openStep
                    && string.Equals(fact.FactTypeId, "act-register", StringComparison.Ordinal)
                    && fact.Args.TryGetValue("kind", out var rawKind)
                    && rawKind is string kind
                    && string.Equals(kind, "hesitant", StringComparison.Ordinal))
                {
                    hesitantSteps.Add(fact.StepIndex);
                }
            }

            for (var i = 0; i < celView.State.Facts.Count; i++)
            {
                var fact = celView.State.Facts[i];
                if (fact.Truth
                    && fact.StepIndex >= openStep
                    && string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)
                    && string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                    && !hesitantSteps.Contains(fact.StepIndex))
                {
                    encounterSuperseded = true;
                    break;
                }
            }
        }

        if (!arousalSuperseded && !encounterSuperseded)
        {
            return;
        }

        // Guard: never empty the eligible act pool.
        var hasNonHesitantAct = false;
        for (var i = 0; i < evaluations.Count; i++)
        {
            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsLadderActReady(evaluation.Storylet)
                && !string.Equals(ContractBuilder.RegisterKindOf(evaluation.Storylet.Payload), "hesitant", StringComparison.Ordinal))
            {
                hasNonHesitantAct = true;
                break;
            }
        }

        if (!hasNonHesitantAct)
        {
            return;
        }

        for (var i = 0; i < evaluations.Count; i++)
        {
            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (IsLadderActReady(evaluation.Storylet)
                && string.Equals(ContractBuilder.RegisterKindOf(evaluation.Storylet.Payload), "hesitant", StringComparison.Ordinal))
            {
                Exclude(evaluations, i, HesitantSupersededFailure);
            }
        }
    }

    /// <summary>D-598: an encounter route opener cannot fire while a taken display still owes the other man's overture.</summary>
    public const string RouteDisplayResponseOwedFailure = "route:display-response-owed";

    /// <summary>D-598: an encounter route opener requires an Engine-committed pre-encounter step since the last scene close.</summary>
    public const string RoutePreEncounterRequiredFailure = "route:pre-encounter-required";

    /// <summary>D-612: the slip-away was excluded because the party had not yet played its minimum committed beats.</summary>
    public const string RouteMinBeatsUnmetFailure = "route:min-beats-unmet";
    public const string RouteNotWillingFailure = "route:not-willing-for-encounter";

    private static bool IsTalkSlipRoute(StoryletEntry entry)
        => string.Equals(entry.Id, "brief.slip-away.talk", StringComparison.Ordinal);

    private static bool IsWillingSlipRoute(StoryletEntry entry)
        => IsFrameRouteProducer(entry, "brief.slip-away")
            && !IsTalkSlipRoute(entry);

    private static bool IsPrivateRoomRoute(StoryletEntry entry)
        => string.Equals(entry.Id, "world.commit.a-private-room", StringComparison.Ordinal);

    private static bool IsCoverRoute(StoryletEntry entry)
        => string.Equals(entry.Id, CoverStarterId, StringComparison.Ordinal);

    private static void ApplyRouteReadinessGate(List<Evaluation> evaluations, SelectionRequest request)
    {
        if ((request.Scene?.IsOpen == true
                && request.Scene.Frame?.SituationKind == ActSituationKind.Private)
            || request.PickedStoryletId is not null
            || request.State is not StateCelView stateView)
        {
            return;
        }
        var hasWillingRoute = evaluations.Any(evaluation =>
            evaluation.Report.Eligible
            && evaluation.Report.Salience > 0m
            && (IsPrivateRoomRoute(evaluation.Storylet)
                || IsWillingSlipRoute(evaluation.Storylet)));
        if (!hasWillingRoute)
        {
            return;
        }
        if (request.RoutePolicy is not { } policy)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Willing encounter routes require EngineSettings.routes; readiness has no code default.");
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }
            if (!IsPrivateRoomRoute(evaluation.Storylet)
                && !IsWillingSlipRoute(evaluation.Storylet))
            {
                continue;
            }

            if (!evaluation.Bindings.TryGetValue(DramaRoles.Wife, out _))
            {
                continue;
            }
            var partner = DramaRoles.OtherBindings(evaluation.Bindings).FirstOrDefault();
            if (partner.Key is null)
            {
                continue;
            }

            var destination = World.ScenePlacement.TryResolve(
                evaluation.Storylet.Payload,
                evaluation.Bindings,
                stateView.State,
                request.Places,
                evaluation.Storylet.Id,
                request.Affair);
            if (destination is null)
            {
                Exclude(evaluations, index, RouteNotWillingFailure);
                continue;
            }

            var minBand = IsPrivateRoomRoute(evaluation.Storylet)
                ? policy.PrivateRoomMinAdmittedBand
                : policy.WillingSlipMinAdmittedBand;
            var readiness = RouteReadiness.Evaluate(
                evaluation.Storylet,
                evaluation.Bindings,
                destination,
                request,
                minBand);
            if (!readiness.Ready)
            {
                Exclude(evaluations, index, RouteNotWillingFailure);
            }
        }
    }

    private static void ApplyRouteOpenerPreEncounterGate(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene?.IsOpen == true
            || request.PickedStoryletId is not null
            || request.State is not StateCelView celView)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            var isTalkSlip = IsTalkSlipRoute(evaluation.Storylet);
            var isWillingSlip = IsWillingSlipRoute(evaluation.Storylet);
            var isPrivateRoom = IsPrivateRoomRoute(evaluation.Storylet);
            var isCover = IsCoverRoute(evaluation.Storylet);
            if (!isCover && !isWillingSlip && !isTalkSlip && !isPrivateRoom)
            {
                continue;
            }

            if (!evaluation.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
            {
                continue;
            }

            string? otherId = null;
            foreach (var pair in evaluation.Bindings)
            {
                if (DramaRoles.IsOtherMan(pair.Key))
                {
                    otherId = pair.Value;
                    break;
                }
            }

            if (otherId is null)
            {
                continue;
            }

            var displayDebtOwed = request.Scene?.DisplayResponses?.IsOwed(wifeId, otherId) == true
                || (request.Scene?.DisplayResponse is { Owed: true }
                    && (request.Scene.OtherAgentId is null
                        || string.Equals(request.Scene.OtherAgentId, otherId, StringComparison.Ordinal)))
                || DisplayResponseState.Read(celView.State.Facts, wifeId, otherId).Owed;
            if (displayDebtOwed)
            {
                Exclude(evaluations, index, RouteDisplayResponseOwedFailure);
                continue;
            }

            // D-628 Q4/Q11/Q12: a talk-only slip-away waits on unpaid display debt so the other man still answers her
            // display, but is an early social/warm-up move exempt from Engine pre-encounter and willing-route beat floors.
            if (isTalkSlip)
            {
                continue;
            }

            if (!HasEnginePreEncounterStepSinceClose(celView.State.Facts, request.Recent, wifeId, otherId))
            {
                Exclude(evaluations, index, RoutePreEncounterRequiredFailure);
                continue;
            }

            // D-612 / D-628 Q11-A: willing slip-away and private-room routes require the configured minimum party beats;
            // standalone cover and talk-slip are exempt.
            if (isWillingSlip || isPrivateRoom)
            {
                if (request.RoutePolicy is not { } routePolicy)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "Willing route openers require EngineSettings.routes.minPartyBeatsBeforeWillingRoute.");
                }

                if (CountCommittedBeatsSinceClose(celView.State.Facts) < routePolicy.MinPartyBeatsBeforeWillingRoute)
                {
                    Exclude(evaluations, index, RouteMinBeatsUnmetFailure);
                }
            }
        }
    }

    /// <summary>D-612: the number of committed <c>scene-beat</c> beats since the last scene close — the beats the pair has
    /// played in the current scene window. The scene-beat fact carries no dyad address, so every committed scene-beat in
    /// the window counts; the prologue and genesis carry no scene-beat and are never counted.</summary>
    private static int CountCommittedBeatsSinceClose(IReadOnlyList<Fact> facts)
    {
        var lastCloseStep = 0;
        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (fact.Truth
                && string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && fact.StepIndex > lastCloseStep)
            {
                lastCloseStep = fact.StepIndex;
            }
        }

        var beats = new HashSet<int>();
        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (fact.Truth
                && fact.StepIndex > lastCloseStep
                && string.Equals(fact.FactTypeId, "scene-beat", StringComparison.Ordinal))
            {
                beats.Add(fact.StepIndex);
            }
        }

        return beats.Count;
    }

    private static bool HasEnginePreEncounterStepSinceClose(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<RecentBeat>? recent,
        string wifeId,
        string otherId)
    {
        var lastCloseStep = 0;
        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (fact.Truth
                && string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && DyadHistory.Names(fact, wifeId, otherId)
                && fact.StepIndex > lastCloseStep)
            {
                lastCloseStep = fact.StepIndex;
            }
        }

        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (!fact.Truth
                || fact.StepIndex <= lastCloseStep
                || !string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal)
                || !DyadHistory.Names(fact, wifeId, otherId))
            {
                continue;
            }

            if (fact.FactTypeId is "advance-started" or "asked" or "secret-meeting" or "courted" or "desire-spoken" or "wife-desire-other")
            {
                return true;
            }

            if (string.Equals(fact.FactTypeId, AdvanceResponse.FactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("verdict", out var verdictRaw)
                && verdictRaw is string verdictText
                && (string.Equals(verdictText, AdvanceResponse.Accept, StringComparison.Ordinal)
                    || string.Equals(verdictText, AdvanceResponse.Compromise, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        // Direct post-crossed move `om.assumes` writes stat deltas only (no fact); recognize it when played after the
        // last post-encounter / finish beat.
        if (recent is { Count: > 0 })
        {
            for (var i = recent.Count - 1; i >= 0; i--)
            {
                var id = recent[i].StoryletId;
                if (string.Equals(id, "om.assumes", StringComparison.Ordinal))
                {
                    return true;
                }

                if (id.StartsWith("finish", StringComparison.Ordinal)
                    || string.Equals(id, "wife.composes", StringComparison.Ordinal)
                    || string.Equals(id, "wife.realizes", StringComparison.Ordinal))
                {
                    break;
                }
            }
        }

        return false;
    }

    private static void ApplyRouteVarietyDamping(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.DirectorPolicy is not { } directorPolicy
            || request.State is not StateCelView celView)
        {
            return;
        }
        var damping = directorPolicy.RequireRecentRouteOpenerDamping();
        if (damping >= 1m)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var candidate = evaluations[index];
            if (!candidate.Report.Eligible
                || candidate.Report.Salience <= 0m
                || !candidate.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
            {
                continue;
            }

            var family = RouteFamilyOf(candidate.Storylet);
            if (family is null)
            {
                continue;
            }

            var partner = DramaRoles.OtherBindings(candidate.Bindings).FirstOrDefault();
            if (partner.Key is null)
            {
                continue;
            }

            var lastFamily = LatestRouteOpenerFamily(celView.State.Facts, wifeId, partner.Value);
            if (lastFamily is null || !string.Equals(family, lastFamily, StringComparison.Ordinal))
            {
                continue;
            }

            evaluations[index] = candidate with
            {
                Report = candidate.Report with
                {
                    Salience = candidate.Report.Salience * damping,
                },
            };
        }
    }

    private static string? RouteFamilyOf(StoryletEntry entry)
    {
        if (string.Equals(entry.Id, CoverStarterId, StringComparison.Ordinal))
        {
            return "cover";
        }
        if (IsTalkSlipRoute(entry))
        {
            return "talk-slip";
        }
        if (IsWillingSlipRoute(entry))
        {
            return "slip";
        }
        if (IsPrivateRoomRoute(entry))
        {
            return "private-room";
        }
        return null;
    }

    private static string? LatestRouteOpenerFamily(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        Fact? newest = null;
        string? family = null;
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!fact.Truth || !DyadHistory.Names(fact, wifeId, otherId))
            {
                continue;
            }

            string? candidateFamily = null;
            if (string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var rawKind)
                && rawKind is string kind
                && !string.Equals(kind, "none", StringComparison.OrdinalIgnoreCase))
            {
                candidateFamily = "cover";
            }
            else if (string.Equals(fact.FactTypeId, "private-room-committed", StringComparison.Ordinal))
            {
                candidateFamily = "private-room";
            }
            else if (string.Equals(fact.FactTypeId, "slipped-away", StringComparison.Ordinal))
            {
                var isTalk = fact.Args.TryGetValue("how", out var rawHow)
                    && rawHow is string howText
                    && string.Equals(howText, "talk", StringComparison.Ordinal);
                candidateFamily = isTalk ? "talk-slip" : "slip";
            }

            if (candidateFamily is not null && (newest is null || fact.StepIndex >= newest.StepIndex))
            {
                newest = fact;
                family = candidateFamily;
            }
        }

        return family;
    }

    private static void ApplyStatedIntention(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        var commitment = StatedIntention.Live(request.State, request.StepIndex);
        if (commitment is null)
        {
            return;
        }

        // D-161 T0.3: the commitment is addressed only by a beat that binds EVERYONE it names - the declarer and the
        // person it was promised to. Binding the declarer alone is not a discharge (session 9373e52d step 10).
        // D-600: while an encounter is open, the alternative that justifies excluding every other candidate must also
        // be a candidate the open encounter can legally play (matching ApplyHusbandRotation / ApplyRecentRepeatExclusion).
        var encounterIsOpen = request.Scene is { IsOpen: true };
        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && StatedIntention.Addresses(commitment, evaluation.Bindings.Values)
                && (!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request)))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || StatedIntention.Addresses(commitment, evaluation.Bindings.Values))
            {
                continue;
            }

            Exclude(evaluations, index, IntentionFailure);
        }
    }

    /// <summary>Whether the evaluated candidate fills any role with the named agent.</summary>
    private static bool BindsAgent(Evaluation evaluation, string agentId)
    {
        foreach (var pair in evaluation.Bindings)
        {
            if (string.Equals(pair.Value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void ApplyRecentRepeatExclusion(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Recent is not { Count: > 0 })
        {
            return;
        }

        var recent = new HashSet<string>(StringComparer.Ordinal);
        var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);
        for (var index = from; index < request.Recent.Count; index++)
        {
            var beat = request.Recent[index];
            if (!string.IsNullOrWhiteSpace(beat.StoryletId))
            {
                recent.Add(beat.StoryletId);
            }
        }

        if (recent.Count == 0)
        {
            return;
        }

        // D-590: while the encounter is open, the alternative that justifies a repeat exclusion must be a candidate the
                // encounter can actually play. A world/closing beat is report-eligible but the open-encounter guard refuses it;
                // counting it here excluded the pair's only entry acts as `repeat:recent` and left DRAMA-SEL-002.
                var encounterIsOpen = request.Scene is { IsOpen: true };
                var alternative = false;
        foreach (var evaluation in evaluations)
        {
                    if (evaluation.Report.Eligible
                        && evaluation.Report.Salience > 0m
                        && !recent.Contains(evaluation.Storylet.Id)
                        && (!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request)))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || !recent.Contains(evaluation.Storylet.Id))
            {
                continue;
            }

            Exclude(evaluations, index, RepeatFailure);
        }
    }

    private static void ApplyArrivalReservation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.PickedStoryletId is not null)
        {
            return;
        }

        var arrival = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !evaluation.Storylet.Payload.Tags.Contains(ArrivalTag, StringComparer.Ordinal))
            {
                continue;
            }

            if (arrival < 0 || evaluation.Report.Salience > evaluations[arrival].Report.Salience)
            {
                arrival = index;
            }
        }

        if (arrival < 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index == arrival || !evaluations[index].Report.Eligible)
            {
                // An already-ineligible candidate keeps its own failures: "arrival:reserved" describes a beat the arrival
                // DISPLACED, not one that was never in the draw.
                continue;
            }

            Exclude(evaluations, index, ArrivalReservedFailure);
        }
    }

    private sealed record Evaluation(
        StoryletEntry Storylet,
        EligibilityCandidate Report,
        SortedDictionary<string, string> Bindings,
        IReadOnlyList<string> BoundaryRuleIds,
        string? SceneLocationId,
        IReadOnlyList<string> ArrivedAgentIds);

    /// <summary>
    /// ALTERNATION (D-048, 2026-11-26): no more than <see cref="AlternationRun"/> consecutive committed beats of one act
    /// kind. The run is read from <see cref="SelectionRequest.Recent"/> oldest-first; only the TAIL matters, because the
    /// rule is about a run and not about a count.
    /// <para>
    /// The cap excludes a candidate only while at least one candidate of another kind remains (the same guard the
    /// finish-variation rule uses). A night whose only drawable content is the family that has just run three times must
    /// still play something: refusing every candidate would fail the step with DRAMA-SEL-001, which is a worse night than
    /// a fourth ladder beat Ã¢â‚¬â€ and the plan's own acceptance is about the run, not about dying on it.
    /// </para>
    /// </summary>
    private static void ApplyAlternation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        // D-590 (divergence night, `om.nice-guy`): the ROUTE beat opens the encounter, so the encounter's OPENING beat
        // owes its first act and the approach tier's three-beat run must not cap it - the run belongs to the pre-
        // encounter beats, not to the encounter's ladder. Without this the just-opened encounter's only eligible
        // candidates were the ambient world beats, which the dead-end guard forbids. The exemption covers the pair's
        // first two beats in the encounter - the opening beat and the first act beat - and no further: a later act-less
        // beat is capped like any other, so the encounter cannot burn its whole budget on its opening beats (the
        // divergence night's baseline burned six acts by head 10 and closed, leaving the night without a mid-scene
        // window).
        if (request.Scene is { IsOpen: true, ActsLanded: 0, BeatsInScene: <= 2 })
        {
            return;
        }

        if (request.Recent is not { Count: >= AlternationRun } recent)
        {
            return;
        }

        // The kind of the run: the last AlternationRun beats must all carry the SAME non-null kind.
        string? runKind = null;
        for (var offset = 1; offset <= AlternationRun; offset++)
        {
            var kind = recent[recent.Count - offset].Kind;
            if (kind is null || (runKind is not null && !string.Equals(runKind, kind, StringComparison.Ordinal)))
            {
                return;
            }

            runKind = kind;
        }

        // A candidate of another kind must remain; otherwise the cap would empty the pool.
        // D-600 (session 1c4895ea step 8): while an encounter is open, that alternative must also be a candidate the
        // open encounter can legally play (IsOpenEncounterActionCandidate, matching ApplyHusbandRotation and
        // ApplyRecentRepeatExclusion). A preserved concealment beat like `cover.pair.slip` (D-580) or a world beat is
        // report-eligible, but when no matching live thread exists EnforceOpenEncounterHasAction refuses it; counting
        // it here excluded the encounter's remaining finishable acts as `alternation:escalation` and threw DRAMA-SEL-002.
        var encounterIsOpen = request.Scene is { IsOpen: true };
        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (!string.Equals(SceneThread.KindOf(evaluation.Storylet), runKind, StringComparison.Ordinal)
                && (!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request)))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        var failure = AlternationFailurePrefix + runKind;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || !string.Equals(
                    SceneThread.KindOf(evaluation.Storylet),
                    runKind,
                    StringComparison.Ordinal))
            {
                continue;
            }

            Exclude(evaluations, index, failure);
        }
    }

    /// <summary>
    /// PRINCIPAL ROTATION (D-049, 2026-11-26): the husband is one of the night's three principals, and the measured night
    /// stopped binding him after beat 18 Ã¢â‚¬â€ twenty consecutive beats in which the page had two people in it and the engine
    /// had two roles. If the last <see cref="HusbandRotationBeats"/> beats bound no husband, and this session has an
    /// engine-controlled husband to bind, he is DUE: a candidate that does not bind him is excluded while one that does is
    /// available.
    /// <para>
    /// Two conditions are deliberate. The husband must be ENGINE-controlled Ã¢â‚¬â€ an operator-controlled husband is the
    /// player's own character and the engine does not write him. And the rule needs a candidate that actually binds him:
    /// when the pack has nothing for him this beat, the night plays on rather than dying (the same guard as the
    /// alternation cap). "Awake" from the plan is NOT read here: nothing in the state models it, and inventing a proxy
    /// would be the silent default this programme forbids Ã¢â‚¬â€ see the backlog note on D-049.
    /// </para>
    /// </summary>
    private static void ApplyHusbandRotation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Recent is not { Count: >= HusbandRotationBeats } recent)
        {
            return;
        }

        for (var offset = 1; offset <= HusbandRotationBeats; offset++)
        {
            foreach (var role in recent[recent.Count - offset].Roles)
            {
                if (string.Equals(role, DramaRoles.Husband, StringComparison.Ordinal))
                {
                    return;
                }
            }
        }

        // Is there an engine-controlled husband in this cast at all? No husband, no rotation.
        var hasHusband = false;
        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && agent.Control == AgentControl.Engine)
            {
                hasHusband = true;
                break;
            }
        }

        if (!hasHusband)
        {
            return;
        }

        // A candidate that binds him must remain; otherwise there is nothing to rotate TO. D-590: while an encounter is
                // open, the candidate must also be one the encounter can legally play. A world/closing storylet with a husband
                // role is not a husband beat for this rule: counting it excluded the pair's only entry acts, and the open
                // encounter then had no action at all (DRAMA-SEL-002).
                var encounterIsOpen = request.Scene is { IsOpen: true };
        var alternatives = 0;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                        && BindsRole(evaluation, DramaRoles.Husband)
                        && (!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request)))
            {
                alternatives++;
            }
        }

        if (alternatives == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (!BindsRole(evaluation, DramaRoles.Husband))
            {
                Exclude(evaluations, index, HusbandDueFailure);
            }
        }
    }

    /// <summary>True when the evaluated candidate's chosen binding fills the named role.</summary>
    private static bool BindsRole(Evaluation evaluation, string role)
        => evaluation.Bindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId);

        /// <summary>
        /// D-590: the two reclassified ladder-entry families (D-443 slice 2). <c>act.gaze</c> (the old 1a) and
        /// <c>act.hand-brush</c> (the old 1b) are pre-encounter <c>content:flirt</c> beats now: they carry no ladder tag and
        /// write no <c>intimacy-step</c>, so <see cref="AdvanceResponse.KindOf"/> and <see cref="IsLadderActReady"/>
        /// both miss them. They are still the encounter's first legal contact beats after the route opens it, and the
        /// open-encounter guard must treat them as the act they are. Other <c>content:flirt</c> beats (wife/om flirts and
        /// overtures) are NOT acts and do not get this classification.
        /// </summary>
        private static bool IsEntryAct(StoryletEntry entry)
            => string.Equals(entry.Id, "act.gaze", StringComparison.Ordinal)
                || entry.Id.StartsWith("act.gaze.", StringComparison.Ordinal)
                || string.Equals(entry.Id, "act.hand-brush", StringComparison.Ordinal)
                || entry.Id.StartsWith("act.hand-brush.", StringComparison.Ordinal);

        /// <summary>
        /// The candidate kinds the open encounter's own guard accepts as its beat: an act (any contact beat, not only a
        /// rung-coded one), a finish, or the live thread's own non-world continuation. D-590 uses the same predicate for
        /// the husband-rotation alternative, so the coverage pass cannot count a world/closing candidate that the guard
        /// would then reject. The route/watcher/finish-specific reservations are handled separately in both places.
        /// </summary>
        private static bool IsOpenEncounterActionCandidate(Evaluation evaluation, SelectionRequest request)
        {
            // The open encounter cannot be fed a world beat: it interrupts the pair's encounter rather than continuing it,
            // and a world storylet's bound role does not make it an encounter action (D-590: the closing arcs all bind the
            // husband, so counting them as the husband's rotation alternative emptied the entry-act pool).
            if (SceneThread.IsWorldBeat(evaluation.Storylet.Payload)) return false;

            if (AdvanceResponse.KindOf(evaluation.Storylet.Payload) == AdvanceResponse.Act
                || IsLadderActReady(evaluation.Storylet)
                            || IsEntryAct(evaluation.Storylet)
                || FinishVariation.IsFinish(evaluation.Storylet))
            {
                return true;
            }

            // D-621 Slice 3 / R2-03: a husband seam move at S2 (encounter open) or S3 (fresh departure) is a recognized
            // open-encounter beat (the SeamHusbandMoveOwnsThePool exemption mirrors ReservedWatcherBeatOwnsThePool; a
            // won seam beat must never throw DRAMA-SEL-002). The D-590/D-600 alternative passes read this same
            // predicate so they count the S3 move the guard accepts (and never empty the pool around it).
            if ((EncounterSeam.Of(request) is EncounterSeamKind.S2EncounterOpen or EncounterSeamKind.S3Departure)
                && EncounterSeam.IsHusbandMove(evaluation.Storylet))
            {
                return true;
            }

            return request.Threads?.Live is { } liveThread
                && string.Equals(SceneThread.KindOf(evaluation.Storylet), liveThread.Kind, StringComparison.Ordinal);
        }

    /// <summary>
    /// The finish-variation rule in one place: excluding the variant that already finished, then the landing place that
    /// already happened, but only while a genuinely different admitted variant remains. When the repeat is the only
    /// admitted variant it is left in the draw ("if only one is admitted, allow the repeat") and the place rotation the
    /// generated effect carries makes it land somewhere else.
    /// </summary>
    private static void ApplyFinishVariation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Scene is not { IsOpen: true } scene || scene.Finishes.Count == 0)
        {
            return;
        }

        var finishIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && FinishVariation.IsFinish(evaluation.Storylet))
            {
                finishIndices.Add(index);
            }
        }

        if (finishIndices.Count <= 1)
        {
            return;
        }

        var usedVariants = new HashSet<string>(StringComparer.Ordinal);
        foreach (var finish in scene.Finishes)
        {
            usedVariants.Add(finish.VariantKey);
        }

        var repeats = new List<int>();
        var novelVariants = 0;
        foreach (var index in finishIndices)
        {
            var key = FinishVariation.VariantKey(evaluations[index].Storylet);
            if (key is not null && usedVariants.Contains(key))
            {
                repeats.Add(index);
            }
            else
            {
                novelVariants++;
            }
        }

        // Only exclude a repeat when a different admitted variant remains. With one variant admitted the repeat is the
        // rule's allowed case and the place rotation is what varies.
        if (novelVariants > 0)
        {
            foreach (var index in repeats)
            {
                Exclude(evaluations, index, FinishVariation.VariantRepeatFailure);
            }
        }

        var remaining = new List<int>();
        foreach (var index in finishIndices)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                remaining.Add(index);
            }
        }

        if (remaining.Count <= 1)
        {
            return;
        }

        var usedPlaces = new HashSet<string>(StringComparer.Ordinal);
        foreach (var finish in scene.Finishes)
        {
            if (!string.IsNullOrWhiteSpace(finish.Place))
            {
                usedPlaces.Add(finish.Place);
            }
        }

        if (usedPlaces.Count == 0)
        {
            return;
        }

        var plannedPlaces = new Dictionary<int, string?>();
        var novelPlaces = 0;
        foreach (var index in remaining)
        {
            var place = FinishVariation.PlannedPlace(
                evaluations[index].Storylet,
                request.State,
                AsBindings(evaluations[index].Bindings));
            plannedPlaces[index] = place;
            if (place is null || !usedPlaces.Contains(place))
            {
                novelPlaces++;
            }
        }

        if (novelPlaces == 0)
        {
            return;
        }

        foreach (var index in remaining)
        {
            if (plannedPlaces[index] is { } place && usedPlaces.Contains(place))
            {
                Exclude(evaluations, index, FinishVariation.PlaceRepeatFailure);
            }
        }
    }

    /// <summary>The ignition pass's output: the journal, the engine effects, the additive scene condition, and the live
    /// slots AFTER this beat's ignition (a just-ignited theme is included so the theme-life exemption sees it).</summary>
    private sealed record IgnitionOutcome(
        ThemeIgnitionReport? Report,
        IReadOnlyList<string> Effects,
        string? SceneCondition,
        IReadOnlyList<LiveTheme> Live)
    {
        public static readonly IgnitionOutcome None = new(null, [], null, []);
    }

    /// <summary>
    /// THEMES-IGNITE, inside the selector so both callers (the real orchestrator and the headless simulator) get exactly
    /// one implementation: run the spark rolls, then bias the live themes' acts. The retired chain entries are excluded
    /// by <see cref="RetireThemeChain"/> afterwards, so a spark is never selectable here: it exists only to be tested for
    /// ignition. The bias is the 40% consumer of the tendency table and a multiplier on the existing tendency term (not a
    /// sixth salience term).
    /// <para>
    /// LIVENESS (2026-11-22): before a spark is offered to the ignition pass, the selector answers the capability question
    /// the ignition model now requires Ã¢â‚¬â€ can this family act? <see cref="FamilyActAvailable"/> checks the beat's own
    /// evaluated acts (and, for an act whose preconditions only the ignition fact is missing, re-evaluates them against
    /// <see cref="IgnitionFactView"/>). The answer rides on the <see cref="SparkCandidate"/>; the ignition pass refuses a
    /// spark without it by the name <see cref="ThemeIgnition.NoActFailure"/>.
    /// </para>
    /// </summary>
    private static IgnitionOutcome ApplyThemes(
        List<Evaluation> evaluations,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        List<RngDraw> draws)
    {
        if (request.Themes is not { } themeState)
        {
            return IgnitionOutcome.None;
        }

        var themeIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (ThemeArc.IsChainEntry(evaluations[index].Storylet.Payload))
            {
                themeIndices.Add(index);
            }
        }

        if (themeIndices.Count == 0)
        {
            // No chain entry is a candidate this beat, but a theme may already be live: its acts still get the live bias.
            return new IgnitionOutcome(null, [], null, themeState.Live);
        }

        var weights = ThemeIgnition.ThemeWeights(request.Tendencies, request.Settings);
        var influence = Math.Min(request.Settings.TendencyInfluence, request.TendencyInfluenceCap);

        // An operator pin is not a draw: it must not roll ignition, or a replay of the same pinned beat would change the
        // live slots. The arc gate still runs against the state that is already live.
        if (request.PickedStoryletId is null)
        {
            // One capability answer per family per beat: the probe re-evaluates an act, so it is not paid twice for two
            // sparks that share a family (never shipped) or for the same family across a multi-spark pool.
            var capability = new SortedDictionary<string, ActCapability>(StringComparer.Ordinal);
            // D-087: the families this session may not ignite, taken from the bundles that declare themselves disabled.
            var disabledFamilies = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bundle in request.Tendencies)
            {
                if (!bundle.Payload.Disabled)
                {
                    continue;
                }

                foreach (var tagWeight in bundle.Payload.TagWeights)
                {
                    // ONLY THE POSITIVE TAGS ARE THE BUNDLE'S OWN THEMES. A bundle also carries a NEGATIVE weight against the
                    // themes it competes with (awakening is `theme:exhibitionism -0.3`), and treating those as disabled switched
                    // exhibitionism off as collateral - its spark vanished from the pool and its acts were admissible 0/30.
                    if (tagWeight.Weight <= 0m)
                    {
                        continue;
                    }

                    if (tagWeight.Tag.StartsWith("theme:", StringComparison.Ordinal) && tagWeight.Tag.Length > 6)
                    {
                        disabledFamilies.Add(tagWeight.Tag[6..]);
                    }
                }
            }

            var sparks = new List<SparkCandidate>();
            var sparkIndexByStoryletId = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var index in themeIndices)
            {
                var evaluation = evaluations[index];
                var payload = evaluation.Storylet.Payload;
                var family = ThemeIgnition.FamilyOf(payload);
                // D-087: a DISABLED bundle's family may not be collected as a spark. The test is the bundle's own flag, not the
                // weight table: a session that declares no tendencies has an empty table (every theme weighs zero) and every
                // theme must still emerge from the cast, so keying this on the table would have switched the whole night off.
                if (family is null
                    || !string.Equals(payload.ThemeStage, "spark", StringComparison.Ordinal)
                    || disabledFamilies.Contains(family))
                {
                    continue;
                }

                if (!capability.TryGetValue(family, out var actCapability))
                {
                    actCapability = FamilyActCapability(evaluations, family, request, agents);
                    capability[family] = actCapability;
                }

                evaluation.Bindings.TryGetValue("wife", out var wifeId);
                evaluation.Bindings.TryGetValue("other", out var otherId);
                evaluation.Bindings.TryGetValue("other2", out var other2Id);
                evaluation.Bindings.TryGetValue("husband", out var husbandId);
                // SPARK PRESENCE FIX (2026-11-24): a SPARK is a test, not a rendered beat. The selector's scene-placement
                // gate is the SECOND presence gate the spark used to carry (the first was the spark's own precondition, now
                // stripped in the pack): `presence:<role>` / `presence:scene` refuse a storylet whose bound roles are not in
                // the beat's room. For the spark, the act's own placement is what the capability gate judges Ã¢â‚¬â€ an act
                // whose only unmet condition is scene/place/tableau is Expected and may take the slot Ã¢â‚¬â€ so the spark
                // drops the placement failures and keeps every other failure (preconditions, intention, boundary, limit,
                // cooldown). The act still has to be playable or expected; this is not a bypass of the capability gate.
                var sparkCandidate = new SparkCandidate(
                    evaluation.Storylet,
                    family,
                    ThemeIgnition.ClassLabel(ThemeIgnition.ClassOf(payload)),
                    payload.ThemeCondition,
                    SparkEligible(evaluation.Report),
                    SparkFailure(evaluation.Report),
                    wifeId,
                    otherId,
                    husbandId,
                    actCapability,
                    other2Id);
                if (sparkIndexByStoryletId.TryGetValue(evaluation.Storylet.Id, out var existingSparkIndex))
                {
                    if (sparkCandidate.Eligible && !sparks[existingSparkIndex].Eligible)
                    {
                        sparks[existingSparkIndex] = sparkCandidate;
                    }
                }
                else
                {
                    sparkIndexByStoryletId.Add(evaluation.Storylet.Id, sparks.Count);
                    sparks.Add(sparkCandidate);
                }
            }

            if (sparks.Count > 0)
            {
                var plan = ThemeIgnition.Plan(
                    sparks,
                    themeState,
                    request.State,
                    request.Scene is { IsOpen: true },
                    weights,
                    request.StepIndex,
                    request.SessionSeed,
                    [],
                    // D-246 (2026-12-08): the scene's own situation theme (the public-facade label for a facade
                    // scene) is exempt from the dominant's class incompatibility and is forced on, so the facade can
                    // actually label itself when the husband is present.
                    situationTheme: null);
                draws.AddRange(plan.Draws);

                var live = new List<LiveTheme>(themeState.Live);
                if (plan.Report.IgnitedTheme is { } ignited && plan.Report.IgnitedSlot is { } slot)
                {
                    var themeClass = "scene-transforming";
                    foreach (var spark in sparks)
                    {
                        if (string.Equals(spark.Theme, ignited, StringComparison.Ordinal))
                        {
                            themeClass = spark.ThemeClass;
                        }
                    }

                    live.Add(new LiveTheme(
                        ignited,
                        slot,
                        themeClass,
                        request.StepIndex,
                        ThemeIgnition.IgnitedStage,
                        request.StepIndex));
                }

                BiasLiveThemeActs(evaluations, live, weights, influence);
                return new IgnitionOutcome(plan.Report, plan.ExtraEffects, plan.Report.SceneCondition, live);
            }
        }

        BiasLiveThemeActs(evaluations, themeState.Live, weights, influence);
        return new IgnitionOutcome(null, [], null, themeState.Live);
    }

    /// <summary>
    /// LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the capability gate's question Ã¢â‚¬â€ can <paramref name="family"/>
    /// act, now or on a later beat?
    /// <para>
    /// <b>The rule.</b> <see cref="ActCapability.Now"/> when at least one storylet that is one of the family's ACTS
    /// (<see cref="ThemeArc.IsAct"/>), or would be if the family were live, is eligible with positive salience. An act the
    /// beat evaluated as ineligible is re-evaluated against <see cref="IgnitionFactView"/> Ã¢â‚¬â€ the committed state plus the
    /// <c>theme-ignited</c> fact the spark itself would write Ã¢â‚¬â€ and counts when that reading is eligible and drawable. That half is the "or would be within the window" of
    /// the liveness rule: the four families whose acts are gated on <c>exists(fact('theme-ignited'))</c> can never be
    /// eligible before ignition, and refusing every one of them would turn the gate into "the four families can never
    /// ignite". The probe changes nothing but that one fact, and it is the same CEL and the same bindings the act would
    /// face on the next beat.
    /// </para>
    /// <para>
    /// <b>The new second leg (<see cref="ActCapability.Expected"/>).</b> When no act is eligible now, but one is ineligible
    /// for a <i>scene reason only</i> Ã¢â‚¬â€ the only failure the act's evaluation carries is its precondition expression, and
    /// that expression is satisfiable by a change of scene/place/tableau state with every cast-state reading held at its
    /// current value (<see cref="SceneTableau.MaySatisfy"/>) Ã¢â‚¬â€ the family is <see cref="ActCapability.Expected"/> and its
    /// spark may take the slot. That is the operator's decision that a higher-scoring theme must not lose to a
    /// lower-scoring one purely because its tableau is one beat later: the facade's entry act needs the evening's table,
    /// and the table used to arrive after the display that took the slot. A family whose acts are blocked by a CAST-state
    /// reading (a display the wife's disposition cannot support, or D-108's bound role in another room) stays
    /// <see cref="ActCapability.None"/> and is still refused <c>no-act-available</c>. The <c>presence:&lt;role&gt;</c>
    /// placement failure is the cast half of that rule Ã¢â‚¬â€ see <see cref="OnlyThePreconditionFailed"/>.
    /// </para>
    /// <para>
    /// <b>Why re-evaluating is safe.</b> <see cref="Evaluate"/> is pure over the request and the state; its only writes are
    /// the throwaway draw list and the local tiebreak index passed here, so the beat's real draws, indices and report are
    /// untouched. A family with no act in the pool at all answers <see cref="ActCapability.None"/>: it cannot hold a slot
    /// it has no beat for.
    /// </para>
    /// </summary>
    private static ActCapability FamilyActCapability(
        List<Evaluation> evaluations,
        string family,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents)
    {
        // The probe view is built once per family per beat: the hypothetical ignition fact is the same for every act of
        // the family, and building it eagerly is cheaper than a lazy null check on a per-act path that usually needs it.
        var probe = IgnitionFactView.For(request.State, family, request.StepIndex, request.State.ClockMinute);
        var expected = false;
        foreach (var evaluation in evaluations)
        {
            var payload = evaluation.Storylet.Payload;
            if (!ThemeArc.IsAct(payload)
                || !ThemeArc.FamiliesOf(payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                return ActCapability.Now;
            }

            var tiebreak = request.TiebreakDrawIndex;
            var wouldBe = Evaluate(evaluation.Storylet, request with { State = probe }, agents, ref tiebreak, []);
            if (wouldBe.Report.Eligible && wouldBe.Report.Salience > 0m)
            {
                return ActCapability.Now;
            }

            if (expected || !OnlyThePreconditionFailed(wouldBe))
            {
                continue;
            }

            var bindings = AsBindings(wouldBe.Bindings);
            if (SceneTableau.MaySatisfy(CelParser.Parse(evaluation.Storylet.Payload.Preconditions), probe, bindings))
            {
                expected = true;
            }
        }

        return expected ? ActCapability.Expected : ActCapability.None;
    }

    /// <summary>
    /// SPARK PRESENCE FIX (2026-11-24): the spark's scene-placement failures are not spark failures. The spark is a test
    /// over the cast's state and the family's formula; its acts carry the placement, and the capability gate refuses an act
    /// whose placement cannot be met or expected. Every other failure is preserved.
    /// </summary>
    private static bool SparkEligible(EligibilityCandidate report)
        => report.Eligible || report.Failed.All(IsSparkPlacementFailure);

    /// <summary>The spark's journaled failure text without the placement clauses (null when nothing else failed).</summary>
    private static string? SparkFailure(EligibilityCandidate report)
    {
        var failed = report.Failed.Where(failure => !IsSparkPlacementFailure(failure)).ToList();
        return failed.Count == 0 ? null : string.Join(",", failed);
    }

    private static bool IsSparkPlacementFailure(string failure)
        => failure.StartsWith("presence:", StringComparison.Ordinal);

    /// <summary>
    /// SECONDARY-THEMES: true when the only conditions the probe reading left unmet are the act's own precondition
    /// expression and the SCENE-PLACEMENT clauses that expression/capability gate judges as movable. A failure of any
    /// OTHER gate Ã¢â‚¬â€ intention, a boundary rule, a hard limit, a cooldown, the scene/arena placement it cannot move Ã¢â‚¬â€ is
    /// not "the tableau will arrive", so the act is not counted as expected.
    /// <para>
    /// CAST IS NOT TABLEAU (D-108, 2026-12-04). <c>presence:&lt;role&gt;</c> means a bound role is not at the beat's place.
    /// A person is not a table: the scene's tableau may change, but the capability gate may not promise that a man in
    /// another room will walk in. Treating it as movable let a theme take a slot while its family could not act Ã¢â‚¬â€ the
    /// measured night ignited <c>public-facade</c> with the husband in the kitchen, and <c>fling</c> with the other man
    /// absent, every act refused <c>presence:...</c> on the beat it ignited and every beat after it. The Expected branch
    /// is therefore only for conditions the SCENE can supply; a <c>presence:&lt;role&gt;</c> failure disqualifies the
    /// act and the family is refused <c>no-act-available</c>.
    /// </para>
    /// <para>
    /// <c>presence:scene</c> (no place was resolved for the act) is not a cast reading: it is the tableau unresolved, and
    /// it stays movable. This is the one presence failure the Expected branch still admits.
    /// </para>
    /// <para>
    /// SPARK PRESENCE FIX (2026-11-24) removed the presence check for the co-presence case; that release had no theme
    /// whose cast was absent, and the night it was written for was starving on a TABLEAU. D-108 restores the
    /// cast/tableau distinction the right way: the TABLEAU stays expected (the 2026-11-23 fix), the CAST does not.
    /// </para>
    /// </summary>
    private static bool OnlyThePreconditionFailed(Evaluation evaluation)
    {
        var failed = evaluation.Report.Failed;
        if (failed.Count == 0)
        {
            return false;
        }

        var precondition = false;
        foreach (var item in failed)
        {
            if (string.Equals(item, "preconditions", StringComparison.Ordinal))
            {
                precondition = true;
                continue;
            }

            // D-108 (2026-12-04): every other presence failure is `presence:<role>` Ã¢â‚¬â€ a bound role away from the beat's
            // place. That is CAST, not tableau, so it falls through to the refusal below with every other non-scene gate.
            if (string.Equals(item, "presence:scene", StringComparison.Ordinal))
            {
                continue;
            }

            return false;
        }

        return precondition;
    }

    /// <summary>
    /// THEME-ARC (2026-11-21): a live theme's ACTS carry the live-beat bias Ã¢â‚¬â€ the 40% share of the theme weight,
    /// multiplied by the slot's advance bias Ã¢â‚¬â€ instead of the ordinary tag sum, exactly as the retired chain's next-stage
    /// entry used to. Only a non-chain <c>theme:&lt;family&gt;</c> entry of a live family is touched; every other
    /// candidate keeps the ordinary bias.
    /// </summary>
    private static void BiasLiveThemeActs(
        List<Evaluation> evaluations,
        IReadOnlyList<LiveTheme> live,
        IReadOnlyDictionary<string, decimal> weights,
        decimal influence)
    {
        if (live.Count == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            var payload = evaluation.Storylet.Payload;
            if (!ThemeArc.IsAct(payload))
            {
                continue;
            }

            LiveTheme? entry = null;
            foreach (var candidate in live)
            {
                if (ThemeArc.FamiliesOf(payload).Contains(candidate.Theme, StringComparer.Ordinal)
                    && (entry is null || candidate.Slot == ThemeSlot.Dominant))
                {
                    entry = candidate;
                }
            }

            if (entry is null)
            {
                continue;
            }

            weights.TryGetValue(entry.Theme, out var weight);
            var bias = ThemeIgnition.LiveTendencyBias(weight, influence)
                * (entry.Slot == ThemeSlot.Dominant ? ThemeIgnition.DominantAdvanceBias : ThemeIgnition.SecondaryAdvanceBias);
            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    TendencyBias = bias,
                    Salience = evaluation.Report.IntentionStrength
                        * evaluation.Report.Interest
                        * evaluation.Report.EnvelopeFit
                        * bias,
                },
            };
        }
    }

    /// <summary>
    /// THEME-ARC Ã‚Â§1 (D-06): the retired theme machine leaves selection. Every <c>content:theme</c> entry that was
    /// evaluated this beat is excluded by tag with <see cref="ThemeArc.ChainRetiredFailure"/>; the entries stay in the
    /// pack (another owner's content) and never become drawable again. It runs AFTER the ignition pass, because the spark
    /// entries are the ignition vehicles and their eligibility must still be measured.
    /// </summary>
    private static void RetireThemeChain(List<Evaluation> evaluations)
    {
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (ThemeArc.IsChainEntry(evaluations[index].Storylet.Payload))
            {
                Exclude(evaluations, index, ThemeArc.ChainRetiredFailure);
            }
        }
    }

    /// <summary>
    /// D-271 (2026-12-09): the SHAPE GATE. The encounter has one shape at a time (quick / brief / long / extended),
    /// derived from the scene kind and the pair's history in <see cref="SituationShapes.Of"/>; an act that is exclusive to
    /// another shape is excluded by name (<c>shape:&lt;name&gt;</c>). The shape is state, so it can change mid-encounter:
    /// the slip moves the brief's acts in, the return moves them out.
    /// </summary>
    private static void ApplyShapeGate(List<Evaluation> evaluations, SelectionRequest request)
    {
        var hadEachOtherBefore = false;
        foreach (var fact in request.State.AllFacts())
        {
            if (string.Equals(fact.FactTypeId, "lovers-before", StringComparison.Ordinal))
            {
                hadEachOtherBefore = true;
                break;
            }
        }

        var shape = SituationShapes.Of(request.Scene?.ActKind, hadEachOtherBefore);
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (SituationShapes.IsTransitionAct(evaluation.Storylet.Id))
            {
                continue;
            }

            if (SituationShapes.ExclusiveShapeOf(evaluation.Storylet.Id, evaluation.Storylet.Payload.Tags) is { } exclusive && exclusive != shape)
            {
                Exclude(evaluations, index, ShapeFailure(SituationShapes.Label(shape)));
            }
        }
    }

    /// <summary>The named failure a shape-exclusive act carries when the encounter is in another shape.</summary>
    public static string ShapeFailure(string shape) => "shape:" + shape;
    /// <summary>
    /// D-275 (2026-12-09): THE CONSENT FRAME. The husband's compersion/humiliation decides which consented frame the night
    /// is in (SituationModifiers.Consent), and the frame gates its own families: the permission set (facilitate/stag) is
    /// stag-only, the humiliation set is cuckold-only. The frame is a live flag, not a slot, and it never forces a beat -
    /// it excludes the other frame's beats by name.
    /// </summary>
    private static void ApplyConsentFrame(List<Evaluation> evaluations, SelectionRequest request)
    {
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoleNames.Husband, StringComparison.Ordinal));
        if (husband is null)
        {
            return;
        }

        var compersion = RequiredDimension.Read(
            husband.Dims,
            "disposition.compersion",
            $"agent '{husband.AgentId}'");
        var humiliation = RequiredDimension.Read(
            husband.Dims,
            "disposition.humiliation",
            $"agent '{husband.AgentId}'");
        var frame = SituationModifiers.Consent(compersion, humiliation);

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            var id = evaluation.Storylet.Id;
            if (id.StartsWith("humiliate.", StringComparison.Ordinal) && frame != ConsentFrame.Cuckold)
            {
                Exclude(evaluations, index, ConsentFailure(frame));
            }
            else if ((id.StartsWith("stag.", StringComparison.Ordinal) || id.StartsWith("facilitate.", StringComparison.Ordinal))
                && frame != ConsentFrame.Stag)
            {
                Exclude(evaluations, index, ConsentFailure(frame));
            }
        }
    }

    /// <summary>The named failure a consent family carries when the night is in another frame.</summary>
    public static string ConsentFailure(ConsentFrame frame) => "consent:" + frame.ToString().ToLowerInvariant();
    /// <summary>
    /// D-278 (2026-12-09): the mode's effect. When <c>mode(wife-reawakening)</c> is committed for this session, the high
    /// rungs (code 3x and up) carry a small salience nudge. The mode raises the reachable bar; it never forces a beat and
    /// never makes an ineligible act eligible.
    /// </summary>
    private static void ApplyModeBias(List<Evaluation> evaluations, SelectionRequest request)
    {
        var armed = false;
        foreach (var fact in request.State.AllFacts())
        {
            if (string.Equals(fact.FactTypeId, "mode", StringComparison.Ordinal)
                && fact.Args.TryGetValue("name", out var name)
                && name is string value
                && string.Equals(value, "wife-reawakening", StringComparison.Ordinal))
            {
                armed = true;
                break;
            }
        }

        if (!armed)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            // 2026-12-09 (UI crash 051617a2): CodeOf returns NULL for a storylet that is not an act (an omen, a display,
            // a closing); reading .Length on it threw the NullReferenceException that killed the next-step click.
            var code = ActRungs.CodeOf(evaluation.Storylet.Payload);
            if (string.IsNullOrEmpty(code) || code[0] < '3')
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with { Salience = evaluation.Report.Salience * 1.20m },
            };
        }
    }
    /// <summary>
    /// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` Â§3): THE CROSSING CHANGES THE ACTORS, NOT THE RULES. A pair that has
    /// crossed no longer needs the seduction: his courtship moves keep existing but lose their pull, and the direct moves
    /// and her invitations gain it. It is a UTILITY shift on the existing interest (never a gate, never a removal): an
    /// ineligible or zero-salience candidate is untouched, a beat that does not bind a crossed man is untouched, and the
    /// weighted draw still decides. It runs before the ignition pass so the theme's own reservation sees the shifted pool.
    /// </summary>
    private static void ApplyCrossingBias(List<Evaluation> evaluations, SelectionRequest request)
    {
        var wife = WifeIdOf(request);
        if (wife is null)
        {
            return;
        }

        var crossed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in request.State.AllFacts())
        {
            if (!string.Equals(fact.FactTypeId, PostCrossing.CrossedFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var a)
                || a is not string wifeId
                || !string.Equals(wifeId, wife, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("b", out var b)
                || b is not string otherId)
            {
                continue;
            }

            crossed.Add(otherId);
        }

        if (crossed.Count == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            var multiplier = CrossingUtility.MultiplierFor(evaluation.Storylet.Id);
            if (multiplier == 1m)
            {
                continue;
            }

            var bindsCrossedMan = false;
            foreach (var binding in DramaRoles.OtherBindings(evaluation.Bindings))
            {
                if (crossed.Contains(binding.Value))
                {
                    bindsCrossedMan = true;
                    break;
                }
            }

            if (bindsCrossedMan)
            {
                ScaleInterest(evaluations, index, multiplier);
                // D-555: carry the same multiplier on the report candidate so the live agent utility (which does not
                // read non-act interest) applies the crossing shift too. Journaled on EligibilityCandidate.CrossingBias.
                evaluations[index] = evaluations[index] with
                {
                    Report = evaluations[index].Report with { CrossingBias = multiplier },
                };
            }
        }
    }

    /// <summary>
    /// D-379 S3 (2026-12-15): STATE-AWARE EXPOSURE. For each ELIGIBLE candidate whose payload carries the authored
    /// exposure window arm, the act's required exposure depth (full undress for <c>2b</c>, bare contact for the exposed
    /// ladder) is checked against the LIVE place the beat would happen in:
    /// <list type="bullet">
    /// <item>the place's authored <c>undressLimit</c>, lifted by the pair's live concealment (visible-alone = hidden, a
    /// dyad cover lifts by its own kind) â€” the same cap the brief prints;</item>
    /// <item>the open encounter frame's frozen <c>privacyFloor</c>, when a frame is open;</item>
    /// <item>visible occupancy ignores a concealed watcher, so the pair's belief of being alone is the reading.</item>
    /// </list>
    /// The failure is named (<see cref="ExposurePolicy"/>); a place that cannot host the act is excluded, and the frame's
    /// S2 route remains the only thing that can move the pair to a place that can. The live place is the candidate's own
    /// resolved place (the pair's current place for an act), never the frame's stored location â€” a world beat preserves
    /// the frame while exposure follows the live place and wardrobe state.
    /// </summary>
    private static void ApplyExposureRequirement(List<Evaluation> evaluations, SelectionRequest request)
    {
        var outcome = EncounterLegalityEvaluator.EvaluateExposureAndRoute(
            ToLegalityCandidates(evaluations),
            request);
        foreach (var (index, failure) in outcome.ExposureFailures)
        {
            Exclude(evaluations, index, failure);
        }

        foreach (var routeIndex in outcome.RoutePromotions)
        {
            var route = evaluations[routeIndex];
            evaluations[routeIndex] = route with
            {
                Report = route.Report with { ServesRouteForBlockedAct = true },
            };
        }
    }

    /// <summary>
    /// D-242 (2026-12-08, operator's facade brainstorm): THE COVER IS THE CAPACITY. In a facade scene a contact act (a
    /// warm-up rung, a grind, a manual/oral/penetrative act) is drawable only when the room's authored cover can hide its
    /// family from the people who can see it. D-460 (2026-12-18, operator: "kissing in plain sight of the husband and
    /// other people"): the audience is the husband AND any visible other people present, and the cover's capacity is
    /// matched to the act's family (a kiss/neck needs a face-hiding cover; a lap-level cover cannot hide it). The same
    /// check the brief prints and the verifier's `facadeInPlainSight` enforces, moved to the selection so the pair's
    /// route when no cover fits is the cover/slip, not a beat the verifier will refuse. A display/approach has no contact
    /// family and is untouched; the finished act's family is the open act's and is checked by the verifier's own
    /// sightline rule. The pass never invents a cover and never invents an audience.
    /// </summary>
    private static void ApplyFacadeCover(List<Evaluation> evaluations, SelectionRequest request)
    {
        var outcome = EncounterLegalityEvaluator.EvaluateSharedCover(
            ToLegalityCandidates(evaluations),
            request,
            FacadeNoCoverFailure,
            ContactNoCoverFailure);
        foreach (var (index, failure) in outcome.CoverFailures)
        {
            Exclude(evaluations, index, failure);
        }
    }

    /// <summary>
    /// D-537: the authored gate of `policy.public.exposed.exhibition`: under a Public + Exposed frame only a contact
    /// act authored `publicContact == Open` is legal (display/approach carry no exposure reading and are untouched).
    /// The D-527 handoff 01 row 10 said this policy is "gated by act publicContact == Open"; no code read it, so the
    /// session opened covered living-room acts under the Exposed frame. A missing exposure metadata pair on an
    /// encounter act still fails loudly through <see cref="ActExposure.For"/>.
    /// </summary>
    private static void ApplyExposedContactGate(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene?.Frame?.Axes?.Exposure != EncounterExposure.Exposed)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (ActExposure.For(evaluation.Storylet) is { Contact: not PublicContact.Open })
            {
                Exclude(evaluations, index, ExposedContactFailure);
            }
        }
    }

    private static List<ExposureLegalityCandidate> ToLegalityCandidates(List<Evaluation> evaluations)
    {
        var candidates = new List<ExposureLegalityCandidate>(evaluations.Count);
        foreach (var evaluation in evaluations)
        {
            candidates.Add(new ExposureLegalityCandidate(
                evaluation.Storylet,
                evaluation.Bindings,
                evaluation.SceneLocationId,
                evaluation.Report.Eligible,
                evaluation.Report.Salience));
        }

        return candidates;
    }

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): the thread pass. While a thread is live (<see cref="SceneThread.Read"/>):
    /// <list type="bullet">
    /// <item>a beat of the thread's own kind keeps <see cref="SceneThread.ContinueInterestMultiplier"/>Ãƒâ€” its interest, and
    /// that is the ONLY thing a beat of the same kind can do: it never resolves its own thread;</item>
    /// <item>a beat whose kind RESOLVES the thread's kind keeps <see cref="SceneThread.ResolveInterestMultiplier"/>Ãƒâ€” Ã¢â‚¬â€ it
    /// earns the interruption by ending the thread Ã¢â‚¬â€ but only once the thread has served
    /// <see cref="SceneThread.MinBeats"/>. Before that it is a candidate on the ordinary path, at its authored weight and
    /// with no resolve bonus; if it is drawn the writer starts it without resolving the young thread.</item>
    /// <item>a world beat keeps <see cref="SceneThread.WorldInterestCap"/>Ãƒâ€” (the world may interrupt, but not outdraw);</item>
    /// <item>an ordinary beat of another kind (or an unthreaded ordinary beat) is EXCLUDED with
    /// <c>thread:&lt;live kind&gt;</c>. That now includes the escalation family: stage 1 exempted it so "the scene can
    /// always run to its next rung", and the measured consequence was that no other thread could ever hold a beat Ã¢â‚¬â€ a
    /// rung interrupted every thread on the very next step. The reservation (below) is what still guarantees the ladder
    /// its share; once it stops at the band's ceiling, every family competes on its authored weight.</item>
    /// <item>a LIVE theme's beats are exempt (the theme machine's own life), and the chain entries are left to the
    /// ignition pass, exactly as before.</item>
    /// </list>
    /// If the exclusions would leave NO selectable candidate the pass keeps every candidate eligible and applies only the
    /// multipliers: a thread that dead-ends the selector is worse than an incoherent beat. The escape hatch is
    /// deterministic (it depends only on the eligible counts) and is recorded in the decisions log.
    /// </summary>
    private static ThreadSelectionReport? ApplyThread(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Threads is not { Live: { } live })
        {
            return null;
        }

        // An operator (or harness) pin is an explicit override, not a draw: it is never thread-excluded and never biased.
        // The pin's own thread consequence is handled at commit (a pinned beat does not become the scene's thread).
        if (request.PickedStoryletId is not null)
        {
            return null;
        }

        var canResolve = SceneThread.CanResolve(request.Threads);
        var exclusions = new List<int>();
        var exclusionReasons = new Dictionary<int, string>();
        var multipliers = new Dictionary<int, decimal>();
        var rows = new List<ThreadRow>();
        var survivors = 0;

        // D-463 (2026-12-18, session 707bef99 step 6): a CONCEALED husband who has already found his angle is the watcher of
        // the pair's next act (D-316's trail -> act). While an act is eligible, the generic household watch is not the
        // beat's substitute; the act survives the watch lane and carries the watcher POV as its covert channel.
        var concealment = ConcealmentState.InForce(request.State.AllFacts());
        var concealedHusband = request.Agents.Any(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal)
            && concealment.IsConcealed(agent.AgentId));
        var pairActEligible = evaluations.Any(evaluation =>
            evaluation.Report.Eligible && IsEscalation(evaluation.Storylet));
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            var row = new ThreadRow
            {
                Index = index,
                StoryletId = evaluation.Storylet.Id,
                Kind = SceneThread.KindOf(evaluation.Storylet),
                EligibleBefore = evaluation.Report.Eligible,
                SalienceBefore = evaluation.Report.Salience,
            };
            rows.Add(row);

            if (IsContentTheme(evaluation.Storylet)
                || IsLiveThemeBeat(evaluation.Storylet, request.Themes?.Live))
            {
                row.Decision = "live-theme";
                row.Reason = "content theme or live theme";
                survivors++;
                continue;
            }

            // D-621 Slice 3: the husband's seam move is an eligibility-window candidate; a live thread does not exclude it
            // at S1-S3. The regular race and the manager still decide.
            if (EncounterSeam.IsHusbandMove(evaluation.Storylet)
                && !HusbandConcealed(request)
                && EncounterSeam.Of(request) is EncounterSeamKind.S1PreEncounter
                    or EncounterSeamKind.S2EncounterOpen
                    or EncounterSeamKind.S3Departure)
            {
                row.Decision = "husband-seam";
                row.Reason = "the husband's seam move is eligible at S1-S3";
                survivors++;
                continue;
            }

            // D-565: a camera action is a standing object action. It is not the live watcher's lane and it does not
            // open/continue/resolve a scene thread; a live escalation, watch or conceal thread must not suppress the
            // plant or the later view. The device and footage facts decide its stage.
            if (SceneThread.IsCameraBeat(evaluation.Storylet))
            {
                row.Decision = "camera-lane";
                row.Reason = "camera actions are a standing object lane; no scene thread";
                survivors++;
                continue;
            }

            // D-621 Slice 4: the oblivious interrupt is an authored event; a live thread cannot exclude it.
            if (string.Equals(evaluation.Storylet.Id, HusbandInterruptId, StringComparison.Ordinal))
            {
                row.Decision = "husband-interrupt";
                row.Reason = "the oblivious interrupt event owns its beat";
                survivors++;
                continue;
            }

            // D-466: the post-encounter realization is the phase's exit. A live watch/conceal/social thread is the
            // night's own past; it may not lock the wife out of taking in that she got away with it. The phase pass then
            // reserves this beat and the next approach starts from a fresh pre-scene.
            if (request.Scene is { Phase: EncounterPhase.PostEncounter }
                && evaluation.Storylet.Payload.Tags.Contains(RealizationTag, StringComparer.Ordinal))
            {
                row.Decision = "post-encounter-realization";
                row.Reason = "the post-encounter realization owns the exit and survives a live thread";
                survivors++;
                continue;
            }

            // THE LADDER MUST BE ABLE TO OPEN ITS FIRST SCENE (D-142 night 368f2886, 2026-11-29): with NO scene open, an
            // escalation beat is never excluded by the thread. D-593 (2026-12-27, session 96fee7d5 beat 15): inside an
            // open scene, a live Conceal thread (near miss / cover slip) must likewise never lock ladder acts out of the
            // open encounter — concealment is risk texture around the act, not a substitute for the encounter's acts.
            if (IsEscalation(evaluation.Storylet)
                && (request.Scene is not { IsOpen: true }
                    || string.Equals(live.Kind, SceneThread.Conceal, StringComparison.Ordinal)))
            {
                row.Decision = request.Scene is not { IsOpen: true }
                    ? "pre-scene-escalation"
                    : "open-scene-escalation-under-conceal";
                row.Reason = request.Scene is not { IsOpen: true }
                    ? "no scene open; an escalation beat is not thread-excluded"
                    : "open scene; a live conceal thread does not exclude escalation acts";
                survivors++;
                continue;
            }

            var kind = SceneThread.KindOf(evaluation.Storylet);
            row.Kind = kind;
            if (kind is null)
            {
                if (SceneThread.IsWorldBeat(evaluation.Storylet.Payload))
                {
                    // D-466: in the post-encounter window the regular life is the subject, not the thread's interruption.
                    var worldCap = request.Scene is { Phase: EncounterPhase.PostEncounter }
                        ? SceneThread.PostEncounterWorldCap
                        : SceneThread.WorldInterestCap;
                    row.Decision = "world";
                    row.Reason = request.Scene is { Phase: EncounterPhase.PostEncounter }
                        ? "post-encounter world/timetable beat keeps its authored weight"
                        : "world beat capped while a thread is live";
                    row.InterestMultiplier = worldCap;
                    multipliers[index] = worldCap;
                    survivors++;
                }
                else
                {
                    row.Decision = "unthreaded";
                    row.Reason = SceneThread.MismatchFailurePrefix + live.Kind;
                    exclusions.Add(index);
                }

                continue;
            }

            // D-463: the trail is the pre-act sibling; the pair's eligible act is the next beat. The generic household
            // watch yields to it while a concealed watcher has an act to see. This must run before the general watch-lane
            // exemptions below or it is unreachable (the old position after the general IsHusbandWatchful branch made
            // the test-only safeguard dead code).
            if (string.Equals(live.Kind, SceneThread.Watch, StringComparison.Ordinal)
                && concealedHusband
                && pairActEligible
                && SceneThread.IsHusbandWatchful(evaluation.Storylet))
            {
                row.Decision = "watch-yields-to-act";
                row.Reason = SceneThread.WatchYieldsToActFailure;
                exclusionReasons[index] = SceneThread.WatchYieldsToActFailure;
                exclusions.Add(index);
                continue;
            }

            // A WATCH IS A CONCURRENT LANE (2026-12-08, operator): the husband secretly watching the encounter is not the
            // scene's subject and must not stop the wife/other encounter. A live watch thread therefore never excludes an
            // eligible escalation beat; the watch keeps its own beats and the ladder survives at its authored weight.
            // (The camera is its own object lane under D-565 and is handled above; this exemption covers the live watch.)
            // D-563 (2026-12-25, operator: the second encounter needs the same lead-up as the first): the lane exemption
            // widened from the ladder to the pair's WHOLE lead-up. The pair's own approach/display/invitation/direct
            // beats are the encounter's entry, not a competing household thread; the watch must not suppress them (session
            // 5e1e9345 had the watch thread exclude every display/flirt/direct beat and the act jump in). The exemption is
            // pair-only (wife + the primary other, initiated by one of them): multi-other/group/watcher beats stay out, so
            // another viewer's overture is still not the watched pair's lead-up.
            // D-284 (2026-12-09): the pair's own relocation is the escalation continuing elsewhere, so the same concurrent
            // lane rule keeps it legal under a live watch.
            if (string.Equals(live.Kind, SceneThread.Watch, StringComparison.Ordinal)
                            && (IsEscalation(evaluation.Storylet)
                                || IsPairLeadUpBeat(evaluation.Storylet, evaluation.Bindings, request)
                                || IsDisplayResponseOverture(evaluation.Storylet, evaluation.Bindings, request)
                                || IsEncounterRelocation(evaluation.Storylet)
                                || SceneThread.IsHusbandWatchful(evaluation.Storylet)))
            {
                row.Decision = "watch-lane";
                            row.Reason = "escalation / the pair's own lead-up / display-response overture / relocation / the husband's watch is independent of the husband's watch";
                survivors++;
                continue;
            }

            // D-619: the husband's watch is a concurrent lane under ANY live thread. The husband is in the room and
            // sees what the pair does; his watch beat is not the scene's subject and must not stop the escalation.
            // (The watch-thread exemption above covers the watch thread; this covers escalation/exposure/conceal.)
            if (SceneThread.IsHusbandWatchful(evaluation.Storylet))
            {
                row.Decision = "watch-lane";
                row.Reason = "the husband's watch is independent of the live thread";
                survivors++;
                continue;
            }

            if (string.Equals(kind, live.Kind, StringComparison.Ordinal))
            {
                row.Decision = "continue";
                row.InterestMultiplier = SceneThread.ContinueInterestMultiplier;
                multipliers[index] = SceneThread.ContinueInterestMultiplier;
                survivors++;
                continue;
            }

            // D-241 IN BOTH DIRECTIONS (2026-12-11, session 6b17084d step 13). The watch is a concurrent lane: the
            // ladder survives under a live watch (the rule above), and the watcher's own take/follow/response survives
            // under the pair's live escalation or conflict. Without this, the pair's `act.penetrative.lap` started an
            // escalation thread that excluded `conceal.watcher.follow`, so the husband could only follow after the
            // finish. A watcher beat is never the pair's scene's subject and never loses its own beat to the thread.
            if (SceneThread.IsWatcherLane(evaluation.Storylet))
            {
                row.Decision = "watcher-lane";
                row.Reason = "a watcher beat keeps its own beat under another live thread";
                survivors++;
                continue;
            }

            if (SceneThread.Resolves(kind).Contains(live.Kind, StringComparer.Ordinal))
            {
                if (canResolve)
                {
                    row.Decision = "resolve";
                    row.InterestMultiplier = SceneThread.ResolveInterestMultiplier;
                    multipliers[index] = SceneThread.ResolveInterestMultiplier;
                }
                else
                {
                    row.Decision = "resolve-young";
                    row.Reason = "minimum life not reached; no resolve bonus";
                    // MINIMUM LIFE: the interruption is legal, but not yet. It stays a candidate at its authored weight
                    // (the beat is not lost, and a different kind may still be drawn) but earns no resolve bonus; when it
                    // is drawn the writer starts its own thread WITHOUT a `thread-resolve` for the young one, because the
                    // young thread was never allowed to have an ending (SceneThread.PlanChange).
                }

                survivors++;
                continue;
            }

            row.Decision = "mismatch";
            row.Reason = SceneThread.MismatchFailurePrefix + live.Kind;
            exclusions.Add(index);
        }

        var escapeHatch = survivors == 0;
        foreach (var index in exclusions)
        {
            var row = rows.First(candidate => candidate.Index == index);
            if (escapeHatch)
            {
                // The thread cannot be continued and nothing else may interrupt it: keep the beat and pay only the world
                // cap if it is one (it is not, by construction). A no-op here is deliberate.
                row.Decision = "escape-hatch";
                row.Reason = "no continuing candidate; the thread exclusion is released";
                continue;
            }

            row.Decision = "excluded";
            var reason = exclusionReasons.TryGetValue(index, out var named) ? named : SceneThread.MismatchFailurePrefix + live.Kind;
            row.Reason = reason;
            Exclude(evaluations, index, reason);
        }

        foreach (var pair in multipliers)
        {
            ScaleInterest(evaluations, pair.Key, pair.Value);
        }

        return new ThreadSelectionReport(
            live.Kind,
            live.Scene,
            live.StartedAtStep,
            live.BeatsInThread,
            canResolve,
            escapeHatch,
            rows.Select(row => new ThreadCandidateDecision(
                row.StoryletId,
                row.Kind,
                row.Decision,
                row.Reason,
                row.EligibleBefore,
                row.SalienceBefore,
                evaluations[row.Index].Report.Eligible,
                evaluations[row.Index].Report.Salience,
                row.InterestMultiplier)).ToList());
    }

    /// <summary>
    /// D-518 (2026-12-20, session 9dedd982): the encounter budget only. A budget record is written on every open-scene
    /// beat; once ActsLanded >= ActBudget and the frame permits finishing, an ALREADY ELIGIBLE his-finish receives
    /// FinishAtCeilingInterestMultiplier x BudgetFinishBonus. The terminal finish reservation then owns the beat through
    /// ApplyFinishReservation. At/above the intensity ceiling an eligible finish keeps
    /// FinishAtCeilingInterestMultiplier x its interest.
    /// <para>
    /// The old every-third-beat escalation reservation is removed. It forced one highest-salience rung and excluded the
    /// rest of the legal menu, which made touch/grind the only drawable act even after manual/oral/penetrative acts had
    /// opened. No act is now excluded or forced by this method: the actor's state/place/consent gates and the manager's
    /// pick choose from the legal menu. The last-act finishability protection remains a separate pass.
    /// </para>
    /// <para>An operator pin (<see cref="SelectionRequest.PickedStoryletId"/>) never reserves: a pin is not a draw.</para>
    /// <para>
    /// A live theme's reservation is still honoured. The theme reservation is applied before this pass and has already
    /// excluded every non-act; D-518 means there is no forced ladder claim for it to outrank.
    /// </para>
    /// </summary>
    private static void ApplyBudgetAllocation(
        List<Evaluation> evaluations,
        SelectionRequest request,
        ThemeReservation? themeReservation,
        out BudgetPromotion? budgetPromotion)
    {
        budgetPromotion = null;
        if (request.PickedStoryletId is not null
            || request.Scene is not { IsOpen: true, PairTogether: true } scene)
        {
            return;
        }

        // D-142: the budget is a record on EVERY open-scene beat. D-518 (session 9dedd982): the budget only promotes an
        // ALREADY ELIGIBLE finish once the authored acts are spent; it no longer forces one act or excludes the rest of
        // the legal menu. The old every-third-beat "escalation share" did exactly that and produced grind-only beats.
        var budgetSpent = scene.ActBudget > 0
            && scene.ActFinishAllowed
            && scene.ActsLanded >= scene.ActBudget;
        var promoted = false;
        budgetPromotion = new BudgetPromotion(
            scene.ActKind,
            scene.ActBudget,
            scene.ActsLanded,
            Spent: budgetSpent,
            FinishAllowed: scene.ActFinishAllowed,
            FinishPromoted: false,
            FinishExempted: false);
        if (budgetSpent)
        {
            promoted = ApplyFinishAtBudget(evaluations);
            budgetPromotion = budgetPromotion with { FinishPromoted = promoted };
        }

        // A theme-reserved beat still belongs to the open encounter; it must carry the same budget record.
        if (themeReservation is { Honoured: true })
        {
            return;
        }

        if (EscalationReservationCeilingReached(scene, request.IntensityWindow))
        {
            // The ceiling term and the budget term are never stacked: a budget-spent beat already carries the product.
            if (!budgetSpent)
            {
                ApplyFinishAtCeiling(evaluations);
            }
        }
    }

    private static void ApplyEncounterPolicyRules(List<Evaluation> evaluations, SelectionRequest request)
    {
        var frame = request.Scene?.Frame;
        if (frame is null)
            return;
        if (frame.EncounterId is not null && (frame.Axes is null || frame.Disposition is null))
            throw new DramaConfigurationException("DRAMA-CFG-003",
                $"Encounter '{frame.EncounterId.Value}' frame is missing required D-527 policy fields.");

        for (var index = 0; index < evaluations.Count; index++)
        {
            var storylet = evaluations[index].Storylet;
            if (!frame.FinishAllowed && FinishVariation.IsFinish(storylet))
            {
                Exclude(evaluations, index, EncounterPolicyFinishNotAllowedFailure);
                continue;
            }

            if (frame.Disposition == EncounterDisposition.RouteOrBlock
                && PhysicalContact.IsContact(storylet.Payload))
                Exclude(evaluations, index, EncounterPolicyRouteOrBlockFailure);
        }
    }

    /// <summary>
    /// True when the finish fact names the MAN as the one who came. His finish writes <c>{a: other, b: wife}</c>; hers writes
    /// <c>{a: wife, b: other}</c>. With no wife bound in the request the check cannot be made and every finish counts as his
    /// (the pre-2026-11-29 behaviour), so a fixture with no cast is unchanged.
    /// </summary>
    public static bool IsHisFinishFact(Fact fact, string? wifeId)
    {
        ArgumentNullException.ThrowIfNull(fact);

        if (wifeId is null)
        {
            return true;
        }

        return !(fact.Args.TryGetValue("a", out var a) && a is string who
            && string.Equals(who, wifeId, StringComparison.Ordinal));
    }

    /// <summary>The wife's agent id from the request's cast, or null when no agent carries the wife role.</summary>
    public static string? WifeIdOf(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static string? OtherIdOf(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, "other", StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    /// <summary>
    /// THE BUDGET MUST BE SPENDABLE (2026-11-29, operator). On the LAST act beat the scene's budget allows
    /// (<c>ActsLanded + 1 &gt;= ActBudget</c>), an eligible act whose code NO his-finish can end is excluded with
    /// <c>budget:must-end-finishable</c> Ã¢â‚¬â€ provided a finishable act is eligible. That is what makes a short encounter
    /// climb fast instead of spending its last beat on "hands on bare skin": the beat that must be the last act is one a
    /// finish can follow, and the finish reservation then holds the next beat for it.
    /// <para>
    /// No finishable act eligible means the pass does NOTHING. A scene whose only legal act is a warm-up still plays it;
    /// the encounter then ends the way the state says (an interruption, a refusal), and the journal shows why.
    /// </para>
    /// </summary>
    private static void ApplyFinishableLastAct(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { IsOpen: true } scene || scene.ActBudget <= 0)
        {
            return;
        }

        if (scene.ActsLanded + 1 < scene.ActBudget)
        {
            return;
        }

        var finishable = FinishableCodes(request);
        if (finishable.Count == 0)
        {
            return;
        }

        var available = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m
                && ActRungs.CodeOf(evaluation.Storylet.Payload) is { } code
                && finishable.Contains(code))
            {
                available = true;
                break;
            }
        }

        if (!available)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || ActRungs.CodeOf(evaluation.Storylet.Payload) is not { } code
                || finishable.Contains(code))
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, FinishableLastActFailure],
                },
            };
        }
    }

    /// <summary>
    /// The rung codes at least one HIS finish can end Ã¢â‚¬â€ read from the finish storylets' own preconditions
    /// (<see cref="FinishCodes.Of"/>), which is the same list the finish family gates itself on. A code in this set means
    /// "an encounter that reaches me can still end"; a code outside it is a warm-up the budget cannot afford to stop on.
    /// </summary>
    private static HashSet<string> FinishableCodes(SelectionRequest request)
    {
        // THE MOVE CATALOG DECIDES WHAT CAN FINISH (2026-11-30): a rung is finishable when at least one authored move lists
        // its act family. The 1c-1f warm-ups belong to no family, so they are not finishable Ã¢â‚¬â€ that is the operator's design
        // (a scene at that band must climb), and it no longer depends on a code list inside a finish beat.
        var codes = new HashSet<string>(StringComparer.Ordinal);
        if (request.FinishMoves is not { Count: > 0 } moves)
        {
            return codes;
        }

        foreach (var move in moves)
        {
            foreach (var family in move.Acts)
            {
                foreach (var code in FinishMoveSelector.CodesOfFamily(family))
                {
                    codes.Add(code);
                }
            }
        }

        return codes;
    }

    /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator). A reserved beat: while the scene's budget is spent and no
    /// finish has landed, an eligible his-finish that ends the open act is the ONLY selectable candidate.
    /// <para>
    /// It is the strongest form of the D-142 promotion for one beat, and it exists because a Ãƒâ€”4.5 interest bonus is still a
    /// vote in a draw: the encounter could spend its ending on a display, on party chatter, or on a finish that then failed
    /// because the prose had walked the pair into different rooms. The reservation is state-derived (budget spent + no
    /// finish), it is released the moment a finish lands, and when nothing eligible remains it does nothing at all.
    /// </para>
    /// </summary>
    /// <summary>
    /// FINISH-RESOLVE RESERVATION (2026-12-03): when a finish has landed and nothing resolved it, an eligible
    /// <c>content:finish-resolve</c> beat owns the next beat. Every other candidate is excluded by name; if no resolve
    /// beat is eligible the pass changes nothing (a scene that cannot resolve still moves on, journaled by its gates).
    /// </summary>
    /// <summary>
    /// FINISH-RETURN RESERVATION (2026-12-03): after the residue is resolved, the return to the ordinary world owns the
    /// next beat while an eligible <c>content:finish-return</c> beat exists. The return is where the surface holds and
    /// the private thought names what just happened; it may not be skipped.
    /// </summary>
    /// <summary>
    /// D-289 (2026-12-09): THE RETURN SETTLES. The finish-return beat brings her back to her husband, and on the next beat
    /// her composure (or, when he is present and attentive, his read) owns the beat before any pursuit takes her away
    /// again. Session a3290526: the return committed at step 13 with her back beside Ken, and step 14 was `om.follow-her` -
    /// the pair left before she had composed and the read never had a beat. This pass reserves the beat for the tagged
    /// settle candidate while one is eligible; the entries' gates (crossed + the return aftermath, or returned-composed +
    /// an attentive husband) bound the window, so with no settle obligation the pass is a no-op.
    /// </summary>
    private static void ApplyReturnSettleReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        // D-466: the post-encounter phase owns the composure ordering. Its serial (settle -> regular life/world ->
        // realization) is in ApplyPostEncounterPhase; the old reservation must not starve the world/timetable beats or
        // the realization while a composure check is still eligible. The pre-window return-settle behaviour is unchanged.
        if (request.Scene is { Phase: EncounterPhase.PostEncounter })
        {
            return;
        }

        var index = -1;
        var best = decimal.MinValue;
        for (var i = 0; i < evaluations.Count; i++)
        {
            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible
                || !evaluation.Storylet.Payload.Tags.Contains(ReturnSettleTag, StringComparer.Ordinal)
                || evaluation.Report.Salience <= best)
            {
                continue;
            }

            index = i;
            best = evaluation.Report.Salience;
        }

        if (index < 0)
        {
            return;
        }

        for (var i = 0; i < evaluations.Count; i++)
        {
            if (i == index)
            {
                continue;
            }

            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            evaluations[i] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, ReturnSettleFailure],
                },
            };
        }
    }

    /// <summary>
    /// D-466 (2026-12-19): the post-encounter phase's serial and exit. The window is: composure/read (until the wife
    /// has composed or the husband has noticed) -&gt; the scenario's generic regular life/timetable/world/ambient beat
    /// -&gt; the realization that she got away with it. The realization is the exit; the next approach is a fresh
    /// pre-scene chosen by the derived state/intents and the scenario, never forced to a card table or game room.
    /// This pass runs after the thread pass (the realization may resolve the conceal thread) and before the theme/
    /// escalation reservations, so the next approach cannot claim the post-encounter beat.
    /// </summary>
    private static void ApplyPostEncounterPhase(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { Phase: EncounterPhase.PostEncounter } scene)
        {
            return;
        }

        var post = scene.PostEncounter;
        for (var i = 0; i < evaluations.Count; i++)
        {
            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (EncounterPhasePolicy.IsSoloWifeWorldMovement(evaluation.Storylet))
            {
                Exclude(evaluations, i, EncounterPhasePolicy.PostCounterWifeAloneFailure);
                continue;
            }

            if (!post.Composed
                && !EncounterPhasePolicy.ServesInPostEncounter(evaluation.Storylet))
            {
                Exclude(evaluations, i, EncounterPhasePolicy.PostEncounterNotServingFailure);
                continue;
            }
            if (post.Composed
                && IsBackToBackCandidate(evaluation, post)
                && !EncounterPhasePolicy.ServesInPostEncounter(evaluation.Storylet))
            {
                continue;
            }
            if (post.Composed
                && !IsBackToBackCandidate(evaluation, post)
                && !EncounterPhasePolicy.ServesInPostEncounter(evaluation.Storylet))
            {
                Exclude(evaluations, i, EncounterPhasePolicy.PostEncounterNotServingFailure);
                continue;
            }

            // D-466 (operator scope correction): the other man is AWAY for the return/compose (Settling) part. It is
            // an explicit phase rule, not a proposal accident. World/ambient beats (initiator null) can bring him back
            // for the world; the world/realization ends the absence for the next approach.
            //
            // D-517 / D-527 DQ-7b: only other men who actually participated in the closed encounter are in
            // post.OtherMenAway; uninvolved cast other men remain free for ordinary party/world beats.
            if (post is { OtherManAway: true }
                && !SceneThread.IsCameraBeat(evaluation.Storylet)
                && (BindsAwayOtherMan(evaluation, post)
                    || (EncounterPhasePolicy.IsWorldMovement(evaluation.Storylet)
                        && IsAtAwayOtherManLocation(evaluation.SceneLocationId, request.Agents, post))))
            {
                Exclude(evaluations, i, EncounterPhasePolicy.PostCounterOtherManAwayFailure);
            }
        }

        if (post is null)
        {
            return;
        }

        // PASS 2: after she has composed, the post-encounter serial reservation yields to a concrete
        // uninvolved/non-participant other-man approach, route, or act. With no such candidate, the existing
        // world/realization ordering remains intact.
        if (post.Composed
            && evaluations.Any(evaluation =>
                evaluation.Report.Eligible
                && IsBackToBackCandidate(evaluation, post)))
        {
            return;
        }

        if (!post.Composed
            && !post.Noticed
            && ReservePostEncounterBeat(
                evaluations,
                evaluation => evaluation.Storylet.Payload.Tags.Contains(ReturnSettleTag, StringComparer.Ordinal),
                EncounterPhasePolicy.PostEncounterSettleFailure))
        {
            return;
        }

        // D-473 (session 2348bd2d step 14, 2026-12-19): the world beat comes BEFORE the realization. The old order
        // reserved the realization first while its content precondition (`exists(scene-beat)` etc.) could be
        // satisfied by a pre-return world beat, so the realization jumped the queue on the return beat and the
        // world/timetable beat never happened. The post state's WorldWindow is the after-return window.
        if (!post.WorldWindow)
        {
            for (var i = 0; i < evaluations.Count; i++)
            {
                if (evaluations[i].Report.Eligible
                    && evaluations[i].Storylet.Payload.Tags.Contains(RealizationTag, StringComparer.Ordinal))
                {
                    Exclude(evaluations, i, EncounterPhasePolicy.PostEncounterWorldFailure);
                }
            }

            ReservePostEncounterBeat(
                evaluations,
                evaluation => SceneThread.IsWorldBeat(evaluation.Storylet.Payload),
                EncounterPhasePolicy.PostEncounterWorldFailure);
            return;
        }

        ReservePostEncounterBeat(
            evaluations,
            evaluation => evaluation.Storylet.Payload.Tags.Contains(RealizationTag, StringComparer.Ordinal),
            EncounterPhasePolicy.PostEncounterRealizationFailure);
    }

    private static bool BindsAwayOtherMan(Evaluation evaluation, PostEncounterState post)
    {
        foreach (var agentId in evaluation.Bindings.Values)
        {
            if (post.IsOtherManAway(agentId))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBackToBackCandidate(Evaluation evaluation, PostEncounterState post)
        => evaluation.Report.Eligible
            && (post.Composed || post.Noticed)
            && EncounterPhasePolicy.IsUninvolvedBackToBackCandidate(evaluation.Storylet, evaluation.Bindings, post);

    private static bool IsAtAwayOtherManLocation(
        string? sceneLocationId,
        IReadOnlyList<AgentRuntime> agents,
        PostEncounterState post)
    {
        if (string.IsNullOrWhiteSpace(sceneLocationId))
        {
            return false;
        }

        foreach (var agent in agents)
        {
            if (post.IsOtherManAway(agent.AgentId)
                && !string.IsNullOrWhiteSpace(agent.LocationId)
                && string.Equals(agent.LocationId, sceneLocationId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>D-466: keep the highest-salience eligible beat of one family and exclude the rest for this beat.</summary>
    private static bool ReservePostEncounterBeat(
        List<Evaluation> evaluations,
        Func<Evaluation, bool> match,
        string failure)
    {
        var index = -1;
        var best = decimal.MinValue;
        for (var i = 0; i < evaluations.Count; i++)
        {
            var evaluation = evaluations[i];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= best
                || !match(evaluation))
            {
                continue;
            }

            index = i;
            best = evaluation.Report.Salience;
        }

        if (index < 0)
        {
            return false;
        }

        for (var i = 0; i < evaluations.Count; i++)
        {
            if (i == index || !evaluations[i].Report.Eligible)
            {
                continue;
            }

            Exclude(evaluations, i, failure);
        }

        return true;
    }

    /// <summary>
        /// D-378 (session a0ea005b steps 15-16): the watcher's rendered return owns the beat after the resolve. The old
        /// D-376 release made state only, so the reader saw him suddenly where he was supposed to be. This reservation makes
        /// the departing/returning page exist, and its <c>watcher-returned</c> fact is the only release trigger.
        /// </summary>
        private static void ApplyWatcherReturnReservation(List<Evaluation> evaluations, SelectionRequest request)
        {
            if (request.Scene is not { WatcherReturnPending: true })
            {
                return;
            }

            var available = false;
            foreach (var evaluation in evaluations)
            {
                if (evaluation.Report.Eligible
                    && evaluation.Storylet.Payload.Tags.Contains(WatcherReturnTag, StringComparer.Ordinal))
                {
                    available = true;
                    break;
                }
            }

            if (!available)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    "Watcher return pending after the finish and its resolve, but no eligible storylet carries "
                    + $"'{WatcherReturnTag}'. The rendered return is required; silently skipping it would teleport the "
                    + "husband into the wife's return.");
            }

            for (var index = 0; index < evaluations.Count; index++)
            {
                var evaluation = evaluations[index];
                if (!evaluation.Report.Eligible
                    || evaluation.Storylet.Payload.Tags.Contains(WatcherReturnTag, StringComparer.Ordinal))
                {
                    continue;
                }

                Exclude(evaluations, index, WatcherReturnFailure);
            }
        }

        private static void ApplyFinishReturnReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { FinishReturnPending: true })
        {
            return;
        }

        var available = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Storylet.Payload.Tags.Contains(FinishReturnTag, StringComparer.Ordinal))
            {
                available = true;
                break;
            }
        }

        if (!available)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Storylet.Payload.Tags.Contains(FinishReturnTag, StringComparer.Ordinal))
            {
                continue;
            }

            Exclude(evaluations, index, FinishReturnFailure);
        }
    }

    /// <summary>The failure a candidate carries when the S2 private-route reservation took the beat.</summary>
    public const string PrivateRouteFailure = "route:private-reserved";

    /// <summary>The failure a candidate carries when the open frame's route has already completed (the route is once).</summary>
    public const string RouteCompletedFailure = "route:completed";

    /// <summary>The failure every other candidate carries on the beat the closed pair's route reservation owns.</summary>
    public const string RouteReservedFailure = "route:reserved-after-close";

    /// <summary>
    /// D-379 S2 (2026-12-15): the private route is a SELECTED BEAT, once per open encounter, and the open frame's own
    /// route fields are the one trigger source. Two branches, both named, neither a fallback:
    /// <list type="number">
    /// <item><b>The policy branch</b> â€” the frame's <c>routeRequired</c> is set and the pair's current place is below
    /// the frame's own <c>privacyFloor</c>: the encounter's continuation requires the private place the policy names,
    /// so the frame's producer takes the beat. (A <c>RouteIfNeeded</c> frame never reserves: its route is the manager's
    /// optional preference, per design Â§13.3.)</item>
    /// <item><b>The stuck branch</b> â€” the encounter must continue and cannot: the scene is open, the budget is not
    /// spent, no finish is pending or reserved, no watcher return is pending, and NO real ladder act is eligible. The
    /// route the frame owes is then the encounter's designed continuation, and its producer takes the beat.</item>
    /// </list>
    /// The producer is the frame's OWN named route beat â€” the slip-away family for a <c>Brief</c> encounter, the
    /// private-room commitment for a <c>Private</c> one â€” and it must already be eligible: the pass never makes an
    /// ineligible route eligible and never substitutes another route. A frame whose route has completed never routes
    /// again: the producers are excluded from the ordinary draw (named, so the report says why), except when D-284's
    /// terminal cannot-finish case owns the beat â€” that reservation keeps its own trigger and its own place in the
    /// order. The pass runs after the finish/return/watcher reservations, so a beat they reserved is never beaten by
    /// the route.
    /// </summary>
    private static void ApplyPrivateRouteReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        var frame = request.Scene?.Frame;

        // D-590: a closed pair's next route is reserved by the late pass below, after every coherence pass has run.
                // The OPEN frame's own route reservation is separate and must not run for a closed scene: with no frame there
                // is no open-frame route to reserve here.
        if (frame is null)
        {
            return;
        }


        if (frame.RouteCompletedAtStep is not null)
        {
            // THE ROUTE RAN ONCE. SceneBoundary.ValidateRouteRequest forbids committing a second route for an
            // encounter whose route already completed (regardless of LocationPolicy or FinishPending), so exclude every
            // route producer before it can be proposed or drawn.
            for (var index = 0; index < evaluations.Count; index++)
            {
                if (evaluations[index].Report.Eligible
                    && (IsEncounterRelocation(evaluations[index].Storylet)
                        || StoryletRelocations.IsPrivatePolicy(evaluations[index].Storylet.Payload.Relocation)))
                {
                    Exclude(evaluations, index, RouteCompletedFailure);
                }
            }

            return;
        }

        if (frame.SituationKind == ActSituationKind.Private
            && request.Scene is { IsOpen: true }
            && evaluations.Any(evaluation =>
                evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && IsLadderActReady(evaluation.Storylet)))
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                if (!evaluations[index].Report.Eligible)
                {
                    continue;
                }

                var storylet = evaluations[index].Storylet;
                if (storylet.Id == "world.commit.a-private-room"
                    || storylet.Id == "brief.slip-away"
                    || storylet.Id == "brief.slip-away.hungry"
                    || storylet.Id == "brief.slip-away.escaping"
                    || storylet.Id == "brief.slip-away.talk"
                    || storylet.Id == "cover.pair.take"
                    || storylet.Id == "cover.pair.leave")
                {
                    Exclude(evaluations, index, "route:private-frame-ladder-owns");
                }
            }
            return;
        }

        if (frame.LocationPolicy == EncounterLocationPolicy.CurrentOnly)
        {
            return;
        }

        var producers = ProducersForFrame(frame);
        if (producers.Count == 0)
        {
            return;
        }

        var routeOwesPolicy = false;
        if (frame.RouteRequired)
        {
            // The policy branch: the frame demands the private place its floor names, and the pair are not in it. The
            // place is the pair's own current place â€” where the acts would stage â€” not a re-derivation of the frame.
            var pairPlace = PairPlace(request);
            routeOwesPolicy = pairPlace is not null
                && request.Places.Require(pairPlace, "the private route's floor check").Privacy < frame.PrivacyFloor;
        }

        var routeOwesStuck = false;
        if (!routeOwesPolicy)
        {
            // The stuck branch: the encounter must continue and cannot â€” no real ladder act is eligible, no finish is
            // pending or reserved, and the frame still owes its route. A Brief frame's cover (or its live slip) keeps
            // its private acts eligible, so this branch never forces a route the pair do not need: when the acts can
            // play where the pair are, the ladder owns the beat and this pass does nothing.
            routeOwesStuck = request.Scene is
                {
                    IsOpen: true,
                    FinishPending: false,
                    FinishUnresolved: false,
                    FinishReturnPending: false,
                    WatcherReturnPending: false,
                }
                && !evaluations.Any(evaluation =>
                    evaluation.Report.Eligible
                    && evaluation.Report.Salience > 0m
                    && IsLadderActReady(evaluation.Storylet));
        }

        // D-535 (session 9f3b8f38): the facade's cover cannot host an escalation the pair is eligible for (a ladder act
        // excluded by `facade:no-cover`). D-242: when the cover cannot support the next escalation, the pair slip. The
        // old route only fired when the ladder was totally stuck, so a legal lower act kept the pair in the living-room
        // forever. The frame's own named producer (the slip) owns the beat.
        var routeOwesCover = !routeOwesPolicy
            && !routeOwesStuck
            && frame.SituationKind == ActSituationKind.Facade
            && request.Scene is
                {
                    IsOpen: true,
                    FinishPending: false,
                    FinishUnresolved: false,
                    FinishReturnPending: false,
                    WatcherReturnPending: false,
                }
            && evaluations.Any(evaluation =>
                evaluation.Report.Failed.Contains(FacadeNoCoverFailure, StringComparer.Ordinal)
                && IsLadderActReady(evaluation.Storylet));

        if (!routeOwesPolicy && !routeOwesStuck && !routeOwesCover)
        {
            return;
        }

        var routeIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (!producers.Any(producer =>
                    IsFrameRouteProducer(evaluation.Storylet, producer)))
            {
                continue;
            }

            routeIndices.Add(index);
        }

        // D-385: the S2 private route's selection now goes through the shared ExposureRoutePlanner too. The frame's
        // policy/stuck need is the planner's demand; the named producer family is the candidate set; the highest
        // salience eligible producer wins. An ineligible producer is still not promoted.
        var reserved = RouteIndexViaPlanner(
            evaluations,
            routeIndices,
            framePolicyNeedsPrivate: routeOwesPolicy || routeOwesCover,
            stuckNeed: routeOwesStuck);
        if (reserved < 0)
        {
            return;
        }

        evaluations[reserved] = evaluations[reserved] with
        {
            Report = evaluations[reserved].Report with
            {
                Salience = Math.Max(evaluations[reserved].Report.Salience, 1m),
            },
        };

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != reserved && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, PrivateRouteFailure);
            }
        }
    }

    /// <summary>
    /// D-385: the shared route decision for the S2 private route and the D-284 scene exit. The candidate list is already
    /// restricted to the frame's named producer family (or the D-284 relocation family); the planner owns the demand,
    /// the named-producer guard, and the once-only decision. The destination cap check is completed by the placement /
    /// orchestrator route path when the producer resolves its destination; this selector decision is the route's pick.
    /// </summary>
    private static int RouteIndexViaPlanner(
        List<Evaluation> evaluations,
        IReadOnlyList<int> candidateIndices,
        bool framePolicyNeedsPrivate,
        bool stuckNeed)
    {
        var ordered = candidateIndices
            .OrderByDescending(index => evaluations[index].Report.Salience)
            .ThenBy(index => index)
            .ToList();
        var seenRouteIds = new HashSet<string>(StringComparer.Ordinal);
        var uniqueOrdered = new List<int>(ordered.Count);
        foreach (var index in ordered)
        {
            if (seenRouteIds.Add(evaluations[index].Storylet.Id))
            {
                uniqueOrdered.Add(index);
            }
        }

        var candidates = uniqueOrdered
            .Select(index => new ExposureRouteCandidate(
                evaluations[index].Storylet.Id,
                string.Empty,
                Gate: null,
                ProducerAllowed: true))
            .ToList();
        var plan = ExposureRoutePlanner.Plan(
            selectedAct: null,
            currentGate: null,
            candidates,
            routeAlreadyUsed: false,
            framePolicyNeedsPrivate,
            stuckNeed);
        if (!plan.Routed || plan.RouteStoryletId is null)
        {
            return -1;
        }

        foreach (var index in uniqueOrdered)
        {
            if (string.Equals(evaluations[index].Storylet.Id, plan.RouteStoryletId, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// D-590 (2026-12-27): the ROUTE beat opens the encounter, so after a pair's encounter has closed the next route
    /// must be able to win the beat again. A closed pair with an eligible route producer gets that producer reserved;
    /// without this the route is an ordinary candidate and loses the draw to the acts (the divergence night's baseline
    /// ran 37 closed beats after its first encounter ended).
    /// <para>
    /// The trigger is deliberately narrow:
    /// <list type="bullet">
    /// <item>an encounter has already opened in this NIGHT (<see cref="SceneSelectionContext.Encounter"/> Epoch > 0),
    /// <summary>
    /// The frame's own named route producers (design §13.2; widened by D-628 Q2/D-535): a covered public (<c>Facade</c>)
    /// frame may chain to either willing <c>brief.slip-away</c> or <c>world.commit.a-private-room</c>; a <c>Brief</c>
    /// frame uses willing <c>brief.slip-away</c>; a <c>Private</c> frame uses <c>world.commit.a-private-room</c>. Talk
    /// slip-aways (<c>brief.slip-away.talk</c>) are non-encounter social routes and never match here.
    /// </summary>
    private static IReadOnlyList<string> ProducersForFrame(EncounterFrame frame)
        => frame.SituationKind switch
        {
            ActSituationKind.Facade => ["brief.slip-away", "world.commit.a-private-room"],
            ActSituationKind.Brief => ["brief.slip-away"],
            ActSituationKind.Private => ["world.commit.a-private-room"],
            _ => [],
        };

    /// <summary>The named producer match: the exact id, or a willing variant of the producer's family (never talk-slip).</summary>
    private static bool IsFrameRouteProducer(StoryletEntry entry, string producer)
        => !IsTalkSlipRoute(entry)
            && (string.Equals(entry.Id, producer, StringComparison.Ordinal)
                || entry.Id.StartsWith(producer + ".", StringComparison.Ordinal));

    /// <summary>The pair's current place for the frame's floor check: the wife's recorded location.</summary>
    private static string? PairPlace(SelectionRequest request)
    {
        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                return agent.LocationId;
            }
        }

        return null;
    }

    /// <summary>
    /// D-535 (session 9f3b8f38): true when the open covered public (facade) frame cannot host an escalation the pair
    /// are eligible for â€” a ladder act was excluded by `facade:no-cover` â€” and the frame's own route producer is
    /// available. D-242: when the cover cannot support the next escalation, the pair slip.
    /// </summary>
    private static bool CoverBlockedEscalationNeeded(List<Evaluation> evaluations, SelectionRequest request)
    {
        var scene = request.Scene;
        if (scene is not { IsOpen: true, Frame: { } frame }
            || frame.SituationKind != ActSituationKind.Facade
            || frame.LocationPolicy == EncounterLocationPolicy.CurrentOnly
            || ProducersForFrame(frame).Count == 0)
        {
            return false;
        }

        if (scene.FinishPending
            || scene.FinishUnresolved
            || scene.FinishReturnPending
            || scene.WatcherReturnPending)
        {
            return false;
        }

        return evaluations.Any(evaluation =>
            evaluation.Report.Failed.Contains(FacadeNoCoverFailure, StringComparer.Ordinal)
            && IsLadderActReady(evaluation.Storylet));
    }

    /// <summary>
    /// D-284 (2026-12-09): THE SCENE'S OWN EXIT. A scene can be unable to end where it is: the budget is spent, no
    /// his-finish is eligible, and no FINISHABLE act is eligible either â€” the place's cover admits only the clothed rungs
    /// (the facade deadlock of session `9e544698`: `facade:no-cover` on all 18 contact acts, `finish:no-permitted-move` on
    /// the open bare-skin act). Left alone the ladder cycles the two rungs the place admits (Ruling B allows a lower rung
    /// after a higher one; only the immediate repeat is denied). The beat is then reserved for the pair's own
    /// relocation/slip (`content:relocation`): the escalation continues in the place that can hold it, which is exactly the
    /// cover/slip route D-242 names. It is a reservation over an already-eligible route, never a forced scene: with no
    /// eligible route the pass does nothing, and an eligible finish or finishable act keeps the beat (the finish
    /// reservation above owns it).
    /// </summary>
    /// <summary>
    /// D-284/D-372: true when the open encounter has spent its budget and no eligible his-finish or finishable act can
    /// end it. The scene needs the pair's route out. The open-act ownership pass reads this same predicate so it does
    /// not mark the relocation candidates ineligible before the reservation can take the beat.
    /// </summary>
    private static bool SceneExitRouteNeeded(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { IsOpen: true, FinishPending: true })
        {
            return false;
        }

        if (request.Scene.Frame?.RouteCompletedAtStep is not null)
        {
            return false;
        }

        // A caller with no finishing-move catalog (a fixture/preview) cannot say an act is unfinishable; the D-284 route
        // is not forced on a catalog the caller did not assemble. A real session always carries the move catalog.
        if (request.FinishMoves is not { Count: > 0 })
        {
            return false;
        }

        var finishableCodes = FinishableCodes(request);
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsFinishFamily(evaluation.Storylet) && IsHisFinish(evaluation.Storylet))
            {
                return false;
            }

            if (ActRungs.CodeOf(evaluation.Storylet.Payload) is { } code && finishableCodes.Contains(code))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-446: a compromise answer withholds the highest act band still eligible, so the lower act is the counter the
    /// manager can propose. The ceiling stays while the compromise is pending (no act has landed since it).
    /// </summary>
    private static void ApplyAdvanceCompromiseCeiling(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.PickedStoryletId is not null
            || request.Scene is not { PairTogether: true })
        {
            return;
        }

        var highestByTarget = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m
                || FinishVariation.IsFinish(evaluation.Storylet))
            {
                continue;
            }

            if (ActRungs.CodeOf(evaluation.Storylet.Payload) is not { } code)
            {
                continue;
            }

            var band = AdvanceResponse.BandOf(evaluation.Storylet.Payload);
            foreach (var (wifeId, otherId) in AdvanceMatrix.ActPairsFor(evaluation.Storylet, evaluation.Bindings))
            {
                if (!AdvanceResponse.HasPendingCompromise(request.State.AllFacts(), wifeId, otherId))
                {
                    continue;
                }

                if (!highestByTarget.TryGetValue(otherId, out var highest) || band > highest)
                {
                    highestByTarget[otherId] = band;
                }
            }
        }

        if (highestByTarget.Count == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m
                || FinishVariation.IsFinish(evaluation.Storylet)
            || ActRungs.CodeOf(evaluation.Storylet.Payload) is not { } code)
            {
                continue;
            }

            var band = AdvanceResponse.BandOf(evaluation.Storylet.Payload);
            foreach (var (wifeId, otherId) in AdvanceMatrix.ActPairsFor(evaluation.Storylet, evaluation.Bindings))
            {
            if (highestByTarget.TryGetValue(otherId, out var highest)
                && band == highest
                && AdvanceResponse.HasPendingCompromise(request.State.AllFacts(), wifeId, otherId))
            {
                Exclude(evaluations, index, "advance:compromise-ceiling:" + otherId);
                break;
            }
            }
        }
    }

    /// <summary>
    /// D-446: an accepted advance that cannot become an immediate act has a plan owed. When no real act is eligible
    /// and a pair route the manager can actually propose is available, reserve that route and name every other
    /// candidate `plan:needed`; this is the plan-needed priority the 9cc8eeaa review found missing.
        /// D-516: an old accepted advance does not count while a later taken display still owes the other man's overture
        /// (AcceptedAdvanceGate.HasAccepted is false), so the route cannot consume the beat before that answer.
    /// </summary>
    private static void ApplyPlanNeededReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.PickedStoryletId is not null
            || request.Scene is not { IsOpen: false, Phase: EncounterPhase.None, PairTogether: true })
        {
            return;
        }

        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && IsEscalation(evaluation.Storylet))
            {
                return;
            }
        }

        var route = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m
                || !IsEncounterRelocation(evaluation.Storylet)
                || IsTalkSlipRoute(evaluation.Storylet)
                || evaluation.Storylet.Payload.Initiator?.Role is null)
            {
                continue;
            }
            if (!evaluation.Bindings.TryGetValue(DramaRoles.Wife, out var routeWifeId))
            {
                continue;
            }
            var routePartner = DramaRoles.OtherBindings(evaluation.Bindings).FirstOrDefault();
            if (routePartner.Key is null)
            {
                continue;
            }
            var facts = request.State.AllFacts();
            if (!AcceptedAdvanceGate.HasAccepted(facts, routeWifeId, routePartner.Value))
            {
                continue;
            }
            if (request.Scene?.DisplayResponses?.IsOwed(routeWifeId, routePartner.Value) == true
                || DisplayResponseState.Read(facts, routeWifeId, routePartner.Value).Owed)
            {
                continue;
            }

            if (route < 0
                || evaluation.Report.Salience > evaluations[route].Report.Salience
                || (evaluation.Report.Salience == evaluations[route].Report.Salience
                    && string.CompareOrdinal(evaluation.Storylet.Id, evaluations[route].Storylet.Id) < 0))
            {
                route = index;
            }
        }

        if (route < 0)
        {
            return;
        }

        evaluations[route] = evaluations[route] with
        {
            Report = evaluations[route].Report with
            {
                Salience = Math.Max(evaluations[route].Report.Salience, 1m),
            },
        };

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != route && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, "plan:needed");
            }
        }
    }

    private static void ApplySceneExitReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (!SceneExitRouteNeeded(evaluations, request))
        {
            return;
        }

        var routeIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !IsEncounterRelocation(evaluation.Storylet))
            {
                continue;
            }

            routeIndices.Add(index);
        }

        // D-385: D-284's terminal scene exit is the same shared route decision. The relocation family is the candidate
        // set; the planner owns the named-producer guard and the pick. No route -> the existing invariant fails loudly.
        var route = RouteIndexViaPlanner(
            evaluations,
            routeIndices,
            framePolicyNeedsPrivate: false,
            stuckNeed: true);
        if (route < 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != route && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, SceneExitFailure);
            }
        }
    }

    /// <summary>
    /// D-372 (2026-12-14, session a83efe65 step 11): "there must never be no act available" is an invariant of an
    /// open encounter, not a fallback. A previous beat may not leave the pair in a state where every ladder act and
    /// finish is ineligible. The legal exceptions are the DESIGNED transitions: D-284's route reservation, even when
    /// the reservation itself leaves the route with salience; and the terminal finish's resolve/return chain (which
    /// exits before this check). The watcher's own beat is legitimate only while a real act/finish owns the pair's
    /// encounter; it cannot make a dead ladder legal. Everything else fails with the eligibility report instead of
    /// letting a world beat consume the encounter's beat.
    /// </summary>
    private static void EnforceOpenEncounterHasAction(List<Evaluation> evaluations, SelectionRequest request)
    {
        // D-590 (harness f0ba0e67): the invariant is the OPEN ENCOUNTER's, not an open act's. An encounter opened by a
        // route with no act landed yet must still never be left with no act available.
        // A pinned INITIATOR is NOT an exemption: DramaStepPlanner sets `PickedInitiatorAgentId` from the director's
        // ordinary proposal, so exempting it let every agent-directed beat bypass the guard.
        if (request.PickedStoryletId is not null
            || request.Scene is not
            {
                IsOpen: true,
                PairTogether: true,
                FinishUnresolved: false,
                FinishReturnPending: false,
            })
        {
            return;
        }

        // D-590: an encounter opened by a route with no act landed yet is still an open encounter. Leaving the guard
        // gated on an open act let a route-opened encounter sit at beat 1 for eighteen beats while world beats played
        // around it (divergence night, baseline profile, steps 12-29).
        if (request.Scene.OpenActCode is not { Length: > 0 } && request.Scene.ActBudget <= 0)
        {
            return;
        }

        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsOpenEncounterActionCandidate(evaluation, request))
            {
                return;
            }
        }

        if (request.Scene is { FinishPending: true })
        {
            // D-284 runs earlier in the same selection and reserves a route only when the budget is spent and no
            // finishable act/finish can end the encounter. Its route is the one non-ladder candidate left eligible.
            foreach (var evaluation in evaluations)
            {
                if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
                {
                    continue;
                }

                if (IsEncounterRelocation(evaluation.Storylet)
                    && !evaluation.Report.Failed.Contains(SceneExitFailure, StringComparer.Ordinal))
                {
                    return;
                }
            }
        }

        // D-379 S2 (2026-12-15): the private-route reservation is the same designed transition when the open frame owes
        // a route â€” the reserved producer is the one eligible relocation left, and every other candidate carries its
        // named exclusion. Recognise the exact pool that pass produced, so the invariant is met by the route and the
        // beat is not thrown away as a dead ladder.
        if (request.Scene?.Frame is { } owedFrame
            && owedFrame.LocationPolicy != EncounterLocationPolicy.CurrentOnly
            && ProducersForFrame(owedFrame) is { Count: > 0 } routeProducers)
        {
            foreach (var evaluation in evaluations)
            {
                if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
                {
                    continue;
                }

                if (routeProducers.Any(routeProducer =>
                        IsFrameRouteProducer(evaluation.Storylet, routeProducer))
                    && !evaluation.Report.Failed.Contains(PrivateRouteFailure, StringComparer.Ordinal))
                {
                    return;
                }
            }
        }

        // D-315 (2026-12-11): a fresh join/confront response is the watcher's own designed one-beat transition before
        // the pair's next act/finish. The reservation already ran earlier in this method and reserved exactly the
        // matching watch.join/confront (other candidates carry watcher:response-reserved). Recognise that exact state:
        // a pending response with no existing candidate is not enough â€” during an open act the reservation may be
        // deliberately skipped while the real act owns the beat, and then this guard must have no effect.
        if (request.WatchResponse is "join" or "confront"
            && ReservedWatcherBeatOwnsThePool(evaluations, "watch." + request.WatchResponse))
        {
            return;
        }

        // D-315: the same designed one-beat transition for the follow. It runs only while the pair have relocated away
        // from the concealed watcher and the finish waits one beat for him. It does not license ordinary watcher beats.
        if (ReservedWatcherBeatOwnsThePool(evaluations, WatcherFollowId))
        {
            return;
        }

        // D-397: the post-slip trail is D-316's designed one-shot catch-up. When its reservation owns the pool, it is
        // the open encounter's pre-act beat, not an unlicensed watcher beat; the guard must not throw over the act it
        // deliberately displaced.
        if (ReservedWatcherBeatOwnsThePool(evaluations, WatcherTrailId))
        {
            return;
        }

        // D-621 Slice 4 (G18): the oblivious interrupt event is a designed interruption of the open encounter. Without
        // this exemption a won interrupt that excluded the acts would throw DRAMA-SEL-002.
        if (ReservedInterruptEventOwnsThePool(evaluations))
        {
            return;
        }

        // D-621 Slice 3 (R3): a won S2 husband seam beat is the pool's recognized owner, mirroring the watcher
        // reservations above. Without this the open-encounter invariant threw DRAMA-SEL-002 even though the seam beat
        // was the designed pre-act move.
        if (SeamHusbandMoveOwnsThePool(evaluations, request))
        {
            return;
        }

        if (NonFinishEndOwnsThePool(evaluations))
        {
            return;
        }

        throw new DramaConfigurationException(
            "DRAMA-SEL-002",
            $"Open encounter has no eligible ladder act, finish, or route-out "
            + $"(act '{request.Scene.OpenActCode}', scene {request.Scene.Encounter.Number}, "
            + $"kind '{request.Scene.ActKind}', budget {request.Scene.ActsLanded}/{request.Scene.ActBudget}). "
            + $"{OpenEncounterNoActFailure}; world/social beats may not take the encounter's beat. "
            + Describe(evaluations.Select(evaluation => evaluation.Report).ToList()));
    }

    /// <summary>
    /// True when the reservation pass has already given the beat to exactly this watcher storylet: it is the only
    /// eligible candidate, and every other candidate carries the corresponding reservation failure. A pending response
    /// or a loose watcher candidate alone is not enough.
    /// </summary>
    /// <summary>D-621 Slice 3: true when an eligible husband seam move owns the S2/S3 open-encounter pool.</summary>
    private static bool SeamHusbandMoveOwnsThePool(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (EncounterSeam.Of(request) is not (EncounterSeamKind.S2EncounterOpen or EncounterSeamKind.S3Departure))
        {
            return false;
        }

        return evaluations.Any(evaluation =>
            evaluation.Report.Eligible
            && evaluation.Report.Salience > 0m
            && EncounterSeam.IsHusbandMove(evaluation.Storylet));
    }

    internal static bool IsEncounterEnd(StoryletEntry entry)
        => entry.Payload.Tags.Contains(EncounterEndTag, StringComparer.Ordinal);

    private static bool NonFinishSpentBudgetExitNeeded(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.RoutePolicy?.NonFinishEndEnabled != true
            || request.Scene is not
            {
                IsOpen: true,
                PairTogether: true,
                FinishPending: true,
                FinishUnresolved: false,
                FinishReturnPending: false,
            })
        {
            return false;
        }

        // If D-284 has an eligible relocation route to take the spent-budget encounter to a finishable place, let D-284 own it.
        if (SceneExitRouteNeeded(evaluations, request)
            && evaluations.Any(evaluation =>
                evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && IsEncounterRelocation(evaluation.Storylet)))
        {
            return false;
        }

        var finishableCodes = request.FinishMoves is { Count: > 0 }
            ? FinishableCodes(request)
            : null;
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsFinishFamily(evaluation.Storylet) && IsHisFinish(evaluation.Storylet))
            {
                return false;
            }

            if (ActRungs.CodeOf(evaluation.Storylet.Payload) is { } code
                && (finishableCodes is null || finishableCodes.Contains(code)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasOpenEncounterTransitionOwner(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene?.Frame is { } owedFrame
            && owedFrame.LocationPolicy != EncounterLocationPolicy.CurrentOnly
            && ProducersForFrame(owedFrame) is { Count: > 0 } routeProducers)
        {
            foreach (var evaluation in evaluations)
            {
                if (evaluation.Report.Eligible
                    && evaluation.Report.Salience > 0m
                    && routeProducers.Any(routeProducer => IsFrameRouteProducer(evaluation.Storylet, routeProducer))
                    && !evaluation.Report.Failed.Contains(PrivateRouteFailure, StringComparer.Ordinal))
                {
                    return true;
                }
            }
        }

        if (request.Scene is { FinishPending: true })
        {
            foreach (var evaluation in evaluations)
            {
                if (evaluation.Report.Eligible
                    && evaluation.Report.Salience > 0m
                    && IsEncounterRelocation(evaluation.Storylet)
                    && !evaluation.Report.Failed.Contains(SceneExitFailure, StringComparer.Ordinal))
                {
                    return true;
                }
            }
        }

        if (request.WatchResponse is "join" or "confront"
            && ReservedWatcherBeatOwnsThePool(evaluations, "watch." + request.WatchResponse))
        {
            return true;
        }

        if (ReservedWatcherBeatOwnsThePool(evaluations, WatcherFollowId)
            || ReservedWatcherBeatOwnsThePool(evaluations, WatcherTrailId)
            || ReservedInterruptEventOwnsThePool(evaluations)
            || SeamHusbandMoveOwnsThePool(evaluations, request))
        {
            return true;
        }

        return false;
    }

    private static bool MatchesOpenScenePair(Evaluation evaluation, SelectionRequest request)
    {
        if (request.Scene?.OtherAgentId is not { Length: > 0 } sceneOtherId)
        {
            return true;
        }

        foreach (var pair in evaluation.Bindings)
        {
            if (DramaRoles.IsOtherMan(pair.Key))
            {
                return string.Equals(pair.Value, sceneOtherId, StringComparison.Ordinal);
            }
        }

        return true;
    }

    private static void ApplyNonFinishEndReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.PickedStoryletId is not null
            || request.Scene is not
            {
                IsOpen: true,
                PairTogether: true,
                FinishUnresolved: false,
                FinishReturnPending: false,
            })
        {
            return;
        }

        if (request.RoutePolicy?.NonFinishEndEnabled != true)
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                if (evaluations[index].Report.Eligible && IsEncounterEnd(evaluations[index].Storylet))
                {
                    Exclude(evaluations, index, "encounter:non-finish-end-disabled");
                }
            }
            return;
        }

        var hasEligibleAction = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && IsOpenEncounterActionCandidate(evaluation, request))
            {
                hasEligibleAction = true;
                break;
            }
        }

        var transitionOwnsBeat = HasOpenEncounterTransitionOwner(evaluations, request);
        var branchASpentWarmUp = !transitionOwnsBeat && NonFinishSpentBudgetExitNeeded(evaluations, request);
        var branchBNoAction = !transitionOwnsBeat && !hasEligibleAction;
        if (!branchASpentWarmUp && !branchBNoAction)
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                if (evaluations[index].Report.Eligible && IsEncounterEnd(evaluations[index].Storylet))
                {
                    Exclude(evaluations, index, "encounter:active-progression-available");
                }
            }
            return;
        }

        var stepBack = -1;
        var withoutFinish = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !MatchesOpenScenePair(evaluation, request))
            {
                continue;
            }
            if (string.Equals(evaluation.Storylet.Id, "encounter.end.step-back", StringComparison.Ordinal))
            {
                stepBack = index;
            }
            if (string.Equals(evaluation.Storylet.Id, "encounter.end.without-finish", StringComparison.Ordinal))
            {
                withoutFinish = index;
            }
        }

        var reserved = request.Scene.ActsLanded > 0
            ? (withoutFinish >= 0 ? withoutFinish : stepBack)
            : (stepBack >= 0 ? stepBack : withoutFinish);
        if (reserved < 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index == reserved || !evaluations[index].Report.Eligible)
            {
                continue;
            }
            Exclude(evaluations, index, NonFinishEndFailure);
        }
    }

    private static bool NonFinishEndOwnsThePool(List<Evaluation> evaluations)
    {
        var exitFound = false;
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }
            if (!IsEncounterEnd(evaluation.Storylet))
            {
                return false;
            }
            exitFound = true;
        }
        return exitFound;
    }

    /// <summary>D-621 Slice 4: true when the eligible interrupt event owns the pool.</summary>
    private static bool ReservedInterruptEventOwnsThePool(List<Evaluation> evaluations)
    {
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && string.Equals(evaluation.Storylet.Id, HusbandInterruptId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ReservedWatcherBeatOwnsThePool(List<Evaluation> evaluations, string storyletId)
    {
        var reserved = false;
        var failure = storyletId.StartsWith("watch.", StringComparison.Ordinal)
            ? WatcherResponseFailure
            : string.Equals(storyletId, WatcherTrailId, StringComparison.Ordinal)
                ? WatcherTrailFailure
                : WatcherFollowFailure;
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsReservedWatcherBeat(evaluation.Storylet.Id, storyletId)
                && !evaluation.Report.Failed.Contains(failure, StringComparer.Ordinal))
            {
                reserved = true;
                continue;
            }

            if (!evaluation.Report.Failed.Contains(failure, StringComparer.Ordinal))
            {
                return false;
            }
        }

        return reserved;
    }

    /// <summary>
    /// D-629: the follow lane reserves one row from the <c>conceal.watcher.follow</c> family (base, <c>.hunting</c>,
    /// <c>.ashamed</c>). The exact-id check only recognized the base row and threw DRAMA-SEL-002 at the variant. Keep
    /// exact matching for watch responses and the trail; the follow family is the one with register variants.
    /// </summary>
    private static bool IsReservedWatcherBeat(string candidateId, string storyletId)
        => string.Equals(candidateId, storyletId, StringComparison.Ordinal)
            || (string.Equals(storyletId, WatcherFollowId, StringComparison.Ordinal)
                && candidateId.StartsWith(WatcherFollowId + ".", StringComparison.Ordinal));

    private static void ApplyFinishResolveReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { FinishUnresolved: true })
        {
            return;
        }

        var finishedOtherId = request.Scene.OtherAgentId;
        var available = false;
        var matchingFinishedOtherAvailable = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Storylet.Payload.Tags.Contains(FinishResolveTag, StringComparer.Ordinal))
            {
                available = true;
                if (finishedOtherId is not null
                    && evaluation.Bindings.TryGetValue(DramaRoles.Other, out var boundOther)
                    && string.Equals(boundOther, finishedOtherId, StringComparison.Ordinal))
                {
                    matchingFinishedOtherAvailable = true;
                }
            }
        }

        if (!available)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (evaluation.Storylet.Payload.Tags.Contains(FinishResolveTag, StringComparer.Ordinal))
            {
                if (!matchingFinishedOtherAvailable
                    || (evaluation.Bindings.TryGetValue(DramaRoles.Other, out var boundOther)
                        && string.Equals(boundOther, finishedOtherId, StringComparison.Ordinal)))
                {
                    continue;
                }
            }

            Exclude(evaluations, index, FinishResolveFailure);
        }
    }

    /// <summary>
    /// D-315 (2026-12-11, session 6b17084d step 13). The pair's private relocation (`act.penetrative.lap` here) takes them
    /// away from the concealed watcher; the follow is the watcher's designed response and its only eligibility window is
    /// `hidden(husband) + not together(husband, wife)`. The finish reservation used to run first and exclude the follow,
    /// so the watcher could only follow after the finish (and at step 14 the page turned it into a discovery). When an
    /// eligible `conceal.watcher.follow` exists, reserve the beat for it and let the finish wait one beat.
    /// </summary>
    /// <summary>
    /// D-621 R9: a compersion no-watch beat is a distinct state. `facilitated{mode:'no-watch'}` excludes the watcher and
    /// watch lanes for the current encounter; it never writes a stance that would be clobbered by a later permits.
    /// </summary>
    /// <summary>The D-621 interrupt storylet id.</summary>
    public const string HusbandInterruptId = "husband.interrupt-unaware";

    /// <summary>The exclusion every other candidate carries on the beat the oblivious interrupt owns.</summary>
    public const string InterruptReservedFailure = "interrupt:reserved";

    /// <summary>Named stream for the oblivious-husband interrupt event.</summary>
    public const string HusbandInterruptStream = "husband-interrupt";

    /// <summary>
    /// D-621 Slice 4 (R2 Option A): the oblivious interrupt is a seeded event driven by the current place's WalkIn,
    /// high Traffic, EncounterRisk, and the authored EngineSettings.husbandInterrupt block. It is not a proposal race;
    /// when it fires it owns the beat before the open-act pass. When it does not fire, the candidate is removed this
    /// beat (the ordinary race cannot pick it as if it were a normal proposal).
    /// </summary>
    private static void ApplyHusbandInterruptEvent(
        List<Evaluation> evaluations,
        SelectionRequest request,
        List<RngDraw> draws)
    {
        var interrupt = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (evaluations[index].Report.Eligible
                && evaluations[index].Report.Salience > 0m
                && string.Equals(evaluations[index].Storylet.Id, HusbandInterruptId, StringComparison.Ordinal))
            {
                interrupt = index;
                break;
            }
        }

        if (interrupt < 0)
        {
            return;
        }

        if (request.HusbandInterruptPolicy is not { } policy)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.husbandInterrupt is required when the oblivious interrupt event is eligible; no code "
                + "chance defaults exist.");
        }

        // The interrupt is an event of an open encounter (the walk-in that can end or hold it), not a pre-encounter
        // social beat. Outside an open encounter the ordinary candidate is removed rather than allowed to stall setup.
        if (request.Scene is not { IsOpen: true })
        {
            Exclude(evaluations, interrupt, InterruptReservedFailure);
            return;
        }

        // The event fires at most once per scene: interrupted facts since the latest scene boundary suppress it.
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        var wife = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal));
        if (husband is null || wife is null)
        {
            return;
        }

        // D-621 IG-06: the authored ceiling is the eligibility gate, so the UI knob is live instead of the retired
        // static `perceptiveness <= 30` CEL clause.
        if (!husband.Dims.TryGetValue("disposition.perceptiveness", out var perceptiveness))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Husband interrupt: agent '{husband.AgentId}' has no disposition.perceptiveness.");
        }

        if (perceptiveness > policy.ObliviousPerceptivenessCeiling)
        {
            Exclude(evaluations, interrupt, InterruptReservedFailure);
            return;
        }

        var facts = request.State.AllFacts();
        var lastBoundary = LatestSceneBoundaryStep(facts, request.StepIndex);
        if (facts.Any(fact => fact.StepIndex >= lastBoundary
                && string.Equals(fact.FactTypeId, "interrupted", StringComparison.Ordinal)))
        {
            Exclude(evaluations, interrupt, InterruptReservedFailure);
            return;
        }

        var wifeLocation = request.State.LocationOf(wife.AgentId);
        var location = request.Setup?.Locations.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, wifeLocation, StringComparison.Ordinal));
        if (location is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Husband interrupt: the wife's place is not an authored Setup location; the walk-in cannot be scored.");
        }

        // D-621 IG-06: an Absent/Unknown husband cannot walk in; only a known audience position qualifies.
        var presence = request.Affair is null
            ? HusbandPresence.Unknown
            : AffairPlacement.PresenceFor(
                location,
                request.Affair,
                LocationMap.From(request.Locations));
        if (presence is HusbandPresence.Absent or HusbandPresence.Unknown)
        {
            Exclude(evaluations, interrupt, InterruptReservedFailure);
            return;
        }

        if (request.Setup is not { } setup
            || setup.Environments is not { Count: > 0 } environments)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Husband interrupt: the authored environment table is required; traffic has no code default.");
        }

        var environment = environments.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, setup.DefaultEnvironmentId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Husband interrupt: Setup.DefaultEnvironmentId '{setup.DefaultEnvironmentId}' names no authored environment.");
        var highTraffic = string.Equals(environment.Traffic, "high", StringComparison.OrdinalIgnoreCase);
        var risk = (location.EncounterRisk ?? 0m) / 100m;
        var chance = policy.BaseChance
            + (location.WalkIn == true ? policy.WalkInChance : 0m)
            + (highTraffic ? policy.TrafficChance : 0m)
            + (policy.EncounterRiskChance * risk);
        chance = Math.Clamp(chance, 0m, 1m);
        var draw = RandomStreams.Uniform(RandomStreams.Draw(
            RandomStreams.StreamSeed(request.SessionSeed, HusbandInterruptStream),
            request.HusbandInterruptDrawIndex));
        draws.Add(new RngDraw(
            HusbandInterruptStream,
            request.HusbandInterruptDrawIndex,
            draw,
            "husband-interrupt"));
        if (draw >= chance)
        {
            Exclude(evaluations, interrupt, InterruptReservedFailure);
            return;
        }

        evaluations[interrupt] = evaluations[interrupt] with
        {
            Report = evaluations[interrupt].Report with
            {
                Salience = Math.Max(evaluations[interrupt].Report.Salience, 1m),
            },
        };
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != interrupt && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, InterruptReservedFailure);
            }
        }
    }

    private static int LatestSceneBoundaryStep(IReadOnlyList<Fact> facts, int beforeStep)
    {
        var latest = -1;
        foreach (var fact in facts)
        {
            if (fact.StepIndex < beforeStep
                && fact.FactTypeId is "scene-open" or "scene-close"
                && fact.StepIndex > latest)
            {
                latest = fact.StepIndex;
            }
        }

        return latest;
    }

    private static void ApplyNoWatchExclusion(List<Evaluation> evaluations, SelectionRequest request)
    {
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        if (husband is null
            || !EncounterSeam.HasNoWatchMarker(request.State.AllFacts(), husband.AgentId, request.StepIndex))
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (evaluation.Storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
                || evaluation.Storylet.Id.StartsWith("watch.", StringComparison.Ordinal)
                // D-621 IG-03: the covert voyeur form is the third no-watch lane; the encounter-scoped marker owns it.
                || evaluation.Storylet.Id.StartsWith("facilitate.arrange-to-watch.covert", StringComparison.Ordinal)
                || (request.Scene is { IsOpen: true }
                    && (evaluation.Storylet.Id.Equals("husband.look-for-wife", StringComparison.Ordinal)
                        || evaluation.Storylet.Id.Equals("husband.hears-something", StringComparison.Ordinal)
                        || evaluation.Storylet.Id.Equals("husband.watchful", StringComparison.Ordinal))))
            {
                Exclude(evaluations, index, HusbandNoWatchFailure);
            }
        }
    }

    private static void ApplyWatcherFollowReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        // D-621 Slice 2 / R5: the non-concealed consumer may follow only on a perceived departure/destination cue. The
        // already-concealed watcher keeps the D-609/D1-a take -> slip -> follow chain (the carve-out). The cue is
        // engine-owned; content eligibility alone cannot force a follow on an unperceived relocation.
        var follow = -1;
        var followCue = HasPerceivedDepartureCue(request);
        var concealed = HusbandConcealed(request);
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (evaluation.Storylet.Id.StartsWith(WatcherFollowId, StringComparison.Ordinal))
            {
                if (!concealed && !followCue)
                {
                    Exclude(evaluations, index, WatcherFollowCueFailure);
                    continue;
                }

                follow = index;
                break;
            }
        }

        if (follow < 0)
        {
            return;
        }

        evaluations[follow] = evaluations[follow] with
        {
            Report = evaluations[follow].Report with
            {
                Salience = Math.Max(evaluations[follow].Report.Salience, 1m),
            },
        };

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != follow && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, WatcherFollowFailure);
            }
        }
    }

    /// <summary>
    /// D-316 option A+B (2026-12-11, session `9ca16636`): the pair slipped away unnoticed on the previous step and the
    /// husband is still free to follow them (the catch-up's own eligibility decides whether he is disposed). The
    /// catch-up takes the beat, because the alternative is the pair's next act in a room he never reaches: the designed
    /// order (take while together, then follow when they leave) cannot start after a slip, and the follow needs
    /// `concealed` which only the take writes. One-shot: the caller sets <see cref="SelectionRequest.WatcherTrailPending"/>
    /// only for the step after the slip.
    /// </summary>
    /// <summary>
    /// D-621 Slice 2, amended by the operator ruling D-621n (f16be111 step 11): the husband's perceived departure cue is
    /// an engine-authored <c>observed-interaction</c> with <c>kind=departure</c> (the destination need not be in the
    /// cue -- a heard departure grounds the non-concealed follow/trail; the contracts' how-he-knows clause states the
    /// pursuit), or a covert <c>overheard</c>. The husband must be the holder (a); mere co-location is never a cue.
    /// </summary>
    private static bool HasPerceivedDepartureCue(SelectionRequest request)
    {
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        var wife = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal));
        if (husband is null || wife is null)
        {
            return false;
        }

        var cutoff = DepartureCueCutoff(request.State.AllFacts(), request.StepIndex);
        foreach (var fact in request.State.AllFacts())
        {
            // D-621 IG-03: an old departure/overheard cue from an earlier encounter is not a cue for this one.
            if (fact.StepIndex <= cutoff)
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var a)
                && a is string holder
                && string.Equals(holder, husband.AgentId, StringComparison.Ordinal)
                && string.Equals(fact.FactTypeId, "observed-interaction", StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var b)
                && b is string target
                && string.Equals(target, wife.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var kind)
                && kind is string kindText
                && string.Equals(kindText, "departure", StringComparison.Ordinal))
            {
                return true;
            }

            if (string.Equals(fact.FactTypeId, "overheard", StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var heardKind)
                && heardKind is string heardKindText
                && string.Equals(heardKindText, "encounter", StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var heardPartner)
                && heardPartner is string partnerId
                && request.Agents.Any(agent => DramaRoles.IsOtherMan(agent.Role)
                    && string.Equals(agent.AgentId, partnerId, StringComparison.Ordinal))
                && fact.Args.TryGetValue("a", out var heard)
                && heard is string speaker
                && string.Equals(speaker, wife.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("by", out var listener)
                && listener is string listenerId
                && string.Equals(listenerId, husband.AgentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>D-621 IG-03: the latest scene-close or wife-return step; cues at/before it are history.</summary>
    private static int DepartureCueCutoff(IReadOnlyList<Fact> facts, int beforeStep)
    {
        var cutoff = -1;
        foreach (var fact in facts)
        {
            if (fact.StepIndex >= beforeStep)
            {
                continue;
            }

            var isClose = string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal);
            var isReturn = string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                && fact.Args.TryGetValue("kind", out var kind)
                && kind is string kindText
                && string.Equals(kindText, "return", StringComparison.Ordinal);
            if ((isClose || isReturn) && fact.StepIndex > cutoff)
            {
                cutoff = fact.StepIndex;
            }
        }

        return cutoff;
    }

    private static bool HusbandConcealed(SelectionRequest request)
    {
        var husband = request.Agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        return husband is not null
            && ConcealmentState.InForce(request.State.AllFacts(), request.StepIndex).IsConcealed(husband.AgentId);
    }

    private static void ApplyWatcherTrailReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        for (var index = 0; index < evaluations.Count; index++)
        {
            var candidate = evaluations[index];
            if (candidate.Report.Eligible && candidate.Storylet.Id == WatcherTrailId
                && candidate.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
                && DramaRoles.OtherBindings(candidate.Bindings).Any(other =>
                    FacadeCover.HasCoverInForce(request.State.AllFacts(), wifeId, other.Value)))
            {
                Exclude(evaluations, index, "watcher:public-cover-not-departure");
            }
        }

        // D-621 R2-05: the non-concealed trail is grounded on the perceived departure/overheard cue, not on any
        // historical slipped-away. Exclude an eligible trail even when the one-shot cue is not pending, so an
        // unperceived slip cannot leak into the ordinary AgentDirector proposal pool. The concealed watcher keeps the
        // D-609 carve-out (his take -> slip -> follow chain is the watcher lane's own cue).
        if (!HusbandConcealed(request) && !HasPerceivedDepartureCue(request))
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                if (evaluations[index].Report.Eligible
                    && string.Equals(evaluations[index].Storylet.Id, WatcherTrailId, StringComparison.Ordinal))
                {
                    Exclude(evaluations, index, WatcherFollowCueFailure);
                }
            }

            return;
        }

        if (!request.WatcherTrailPending)
        {
            return;
        }

        var trail = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (string.Equals(evaluation.Storylet.Id, WatcherTrailId, StringComparison.Ordinal))
            {
                trail = index;
                break;
            }
        }

        if (trail < 0)
        {
            // He is not disposed, already hidden, or the pair did not stay together: no catch-up, ordinary draw.
            return;
        }

        evaluations[trail] = evaluations[trail] with
        {
            Report = evaluations[trail].Report with
            {
                Salience = Math.Max(evaluations[trail].Report.Salience, 1m),
            },
        };

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index == trail || !evaluations[index].Report.Eligible)
            {
                continue;
            }

            Exclude(evaluations, index, WatcherTrailFailure);
        }
    }

    /// <summary>D-316 option A: the catch-up storylet's id.</summary>
    public const string WatcherTrailId = "conceal.watcher.trail";

    /// <summary>The exclusion a candidate carries when the catch-up took the beat.</summary>
    public const string WatcherTrailFailure = "watcher:trail-reserved";

    /// <summary>
    /// D-315 (2026-12-11, session 6b17084d), narrowed by D-316/P5 (2026-12-11, operator: "no fluff"): the S4 watcher
    /// pass wrote the husband's response after he witnessed the act. Only a response that CHANGES THE WORLD takes the
    /// next beat â€” <c>join</c> (he steps into the act) and <c>confront</c> (the discovery) â€” because those cannot be
    /// folded into the act he watched. <c>watch</c> and <c>pretend</c> are his reaction: the act's own covert carries
    /// what he saw and its private carries how it landed, so a reserved beat for them would only stall the pair's ladder
    /// for a re-telling. The pass is one-shot: the caller sets <see cref="SelectionRequest.WatchResponse"/> only for the
    /// step after the response fact.
    /// </summary>
    private static void ApplyWatchResponseReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.WatchResponse is not { Length: > 0 } pendingResponse)
        {
            return;
        }

        if (!string.Equals(pendingResponse, "join", StringComparison.Ordinal)
            && !string.Equals(pendingResponse, "confront", StringComparison.Ordinal))
        {
            return;
        }

        var reservedId = "watch." + pendingResponse;
        var response = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            if (string.Equals(evaluation.Storylet.Id, reservedId, StringComparison.Ordinal))
            {
                response = index;
                break;
            }
        }

        if (response < 0)
        {
            return;
        }

        evaluations[response] = evaluations[response] with
        {
            Report = evaluations[response].Report with
            {
                Salience = Math.Max(evaluations[response].Report.Salience, 1m),
            },
        };

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index != response && evaluations[index].Report.Eligible)
            {
                Exclude(evaluations, index, WatcherResponseFailure);
            }
        }
    }

    private static void ApplyFinishReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { FinishPending: true })
        {
            return;
        }

        var open = request.Scene.OpenActCode;
        var reserved = false;
        var specific = false;
        foreach (var evaluation in evaluations)
        {
            if (IsReservedFinish(evaluation, open))
            {
                reserved = true;
                if (!evaluation.Storylet.Payload.Tags.Contains(GenericFinishTag, StringComparer.Ordinal))
                {
                    specific = true;
                }
            }
        }

        // THE SPECIFIC FINISH WINS when it matches: the generic one exists to guarantee an ending, not to replace the
        // richer authored prose (`finish.manual.him` beats `finish.him` whenever 3a is the open act).
        if (specific)
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                var evaluation = evaluations[index];
                if (IsReservedFinish(evaluation, open)
                    && evaluation.Storylet.Payload.Tags.Contains(GenericFinishTag, StringComparer.Ordinal))
                {
                    evaluations[index] = evaluation with
                    {
                        Report = evaluation.Report with
                        {
                            Eligible = false,
                            Salience = 0m,
                            Interest = 0m,
                            Failed = [.. evaluation.Report.Failed, FinishReservedFailure],
                        },
                    };
                }
            }
        }

        if (!reserved)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (IsReservedFinish(evaluation, open))
            {
                continue;
            }

            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, FinishReservedFailure],
                },
            };
        }
    }

    /// <summary>An eligible his-finish beat whose own code list ends <paramref name="open"/> (or any his finish when no act
    /// is recorded open, so a scene that opened on a finish is not blocked by a missing anchor).</summary>
    private static bool IsReservedFinish(Evaluation evaluation, string? open)
    {
        if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
        {
            return false;
        }

        var entry = evaluation.Storylet;
        if (!IsFinishFamily(entry) || !IsHisFinish(entry))
        {
            return false;
        }

        // THE RENDERER IS THE ENDING (2026-11-30): it has no code list Ã¢â‚¬â€ the move catalog already decided that a move is
        // permitted for the open act (that is why it is eligible at all), so it is the reserved ending for any anchor.
        if (entry.Payload.Tags.Contains(FinishRendererTag, StringComparer.Ordinal))
        {
            return true;
        }

        return open is null || FinishCodes.Ends(entry.Payload, open);
    }

    /// <summary>
    /// D-142 spec v2 Ã‚Â§5 (Amendment 1): the matching finish keeps
    /// <see cref="FinishAtCeilingInterestMultiplier"/> x <see cref="BudgetFinishBonus"/> on a budget-spent beat, below the
    /// ceiling as well as at it. Every eligible finish already MATCHES Ã¢â‚¬â€ its own precondition requires the recorded
    /// <c>intimacy-step</c> code Ã¢â‚¬â€ so "the matching finish family" is exactly the eligible finish family here.
    /// </summary>
    private static bool ApplyFinishAtBudget(List<Evaluation> evaluations)
    {
        var promoted = false;
        var multiplier = FinishAtCeilingInterestMultiplier * BudgetFinishBonus;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !IsFinishFamily(evaluation.Storylet)
                // THE FINISH IS HIS ORGASM (2026-11-29, operator): the budget promotes the finish that ENDS the encounter,
                // and that is the man's. A `.her` beat is her peak inside the encounter, not its end - promoting it would
                // spend the budget on a beat after which the encounter still has not finished.
                || !IsHisFinish(evaluation.Storylet))
            {
                continue;
            }

            ScaleInterest(evaluations, index, multiplier);
            promoted = true;
        }

        return promoted;
    }

    /// <summary>
    /// True when the storylet is a finish whose own fact names the MAN as the one who came Ã¢â‚¬â€ the pack's data, not the id:
    /// his finishes carry the <c>finish-him</c> tag (they write <c>finish{a: other, b: wife, place: Ã¢â‚¬Â¦}</c>), hers carry
    /// <c>finish-her</c> (<c>finish{a: wife, b: other, type: clitoral}</c>). An untagged finish is treated as his, which is
    /// what every finish was before the split.
    /// </summary>
    public static bool IsHisFinish(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return !entry.Payload.Tags.Contains(FinishHerTag, StringComparer.Ordinal);
    }

    /// <summary>True when the storylet is a finish-family beat (the bare <c>finish</c> tag).</summary>
    private static bool IsFinishFamily(StoryletEntry entry)
        => entry.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal);

    /// <summary>
    /// True when the scene's ladder has reached (or passed) the intensity ceiling in force, so the escalation reservation
    /// must stop. <c>D &gt;= C</c>; a caller with no scene or a zero depth never reaches it.
    /// <para>
    /// THE CHEATING GRADIENT (2026-11-23): a scene that has ALREADY finished at the hand or the mouth has reached its
    /// legitimate end, whatever the intensity ceiling is. The operator's model is that a handjob or a blowjob is a
    /// complete scene, not a rung on the way to intercourse - so the reservation must not spend its every-third-beat slot
    /// pushing the pair deeper past it. The seconds half of this rule is the boundary's <c>sceneSatiety</c>, which closes
    /// the encounter on the finish's own step; this reading covers any same-scene beat between the finish and the close
    /// (and any caller whose boundary runs later). A penetrative finish is NOT included: that act already IS the ceiling.
    /// </para>
    /// </summary>
    public static bool EscalationReservationCeilingReached(SceneSelectionContext scene, IntensityWindow window)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(window);
        return scene.IsOpen && (scene.LadderDepth >= window.Ceiling || FinishEndsTheSceneAtHandOrOral(scene));
    }

    /// <summary>
    /// True when the open scene has already committed a manual or oral finish (her or his). The finish family records its
    /// act on the fact, so the reading is the committed record rather than a re-derivation; grinding and penetrative are
    /// deliberately not "ends at hand/oral".
    /// </summary>
    private static bool FinishEndsTheSceneAtHandOrOral(SceneSelectionContext scene)
    {
        foreach (var finish in scene.Finishes)
        {
            if (string.Equals(finish.Act, "manual", StringComparison.Ordinal)
                || string.Equals(finish.Act, "oral", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// At/above the ceiling the finish family keeps <see cref="FinishAtCeilingInterestMultiplier"/>Ã— its interest: it is
    /// the only escalation the intensity band still permits (D-518: a finish-only salience adjustment, never an act
    /// menu exclusion).
    /// </summary>
    private static void ApplyFinishAtCeiling(List<Evaluation> evaluations)
    {
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !evaluation.Storylet.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal))
            {
                continue;
            }

            ScaleInterest(evaluations, index, FinishAtCeilingInterestMultiplier);
        }
    }

    /// <summary>
    /// Multiplies one evaluated candidate's interest by <paramref name="multiplier"/> and recomputes its salience from the
    /// same five-term product. It is the shared helper for the scene cap's sibling passes (the thread bias), so
    /// the journaled interest and the journaled salience can never disagree about what the draw used.
    /// </summary>
    private static void ScaleInterest(List<Evaluation> evaluations, int index, decimal multiplier)
    {
        var evaluation = evaluations[index];
        var interest = evaluation.Report.Interest * multiplier;
        evaluations[index] = evaluation with
        {
            Report = evaluation.Report with
            {
                Interest = interest,
                Salience = evaluation.Report.IntentionStrength
                    * interest
                    * evaluation.Report.EnvelopeFit
                    * evaluation.Report.TendencyBias,
            },
        };
    }

    /// <summary>
    /// D-306 (2026-12-11) &amp; D-592 (2026-12-27): near-catch requires an actually OPEN act between the bound wife and
    /// other man (<see cref="ActContinuity.Open"/> — a closed historical <c>act-in-progress</c> does not qualify) AND an
    /// authored audible sound path from the pair's room to the husband's adjacent room
    /// (<see cref="DiscoveryObservation.HasAudibleActPath"/>). When eligible, the adjacent-room interest bonus still applies.
    /// </summary>
    private static void ApplyNearCatchAdjacency(List<Evaluation> evaluations, SelectionRequest request)
    {
        var allFacts = request.State.AllFacts();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            var hearing = string.Equals(evaluation.Storylet.Id, "husband.hears-something", StringComparison.Ordinal);
            var failurePrefix = hearing ? "hearing" : "near-catch";
            if (!evaluation.Report.Eligible
                || (!hearing && !string.Equals(evaluation.Storylet.Id, NearCatchId, StringComparison.Ordinal)))
            {
                continue;
            }

            if (!evaluation.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
                || !evaluation.Bindings.TryGetValue(DramaRoles.Other, out var otherId)
                || !evaluation.Bindings.TryGetValue(DramaRoles.Husband, out var husbandId))
            {
                Exclude(evaluations, index, $"{failurePrefix}:missing-roles");
                continue;
            }

            var openAct = ActContinuity.Open(allFacts, wifeId, otherId);
            if (openAct is null)
            {
                Exclude(evaluations, index, $"{failurePrefix}:no-open-act");
                continue;
            }

            var wife = request.Agents.FirstOrDefault(agent => string.Equals(agent.AgentId, wifeId, StringComparison.Ordinal));
            var husband = request.Agents.FirstOrDefault(agent => string.Equals(agent.AgentId, husbandId, StringComparison.Ordinal));
            if (wife?.LocationId is not { } pairPlace
                || husband?.LocationId is not { } husbandPlace)
            {
                Exclude(evaluations, index, $"{failurePrefix}:no-sound-path");
                continue;
            }

            decimal? dyadNoise = request.State.TryDyadDimension(wifeId, otherId, "noise", out var noise)
                ? noise
                : null;
            if (hearing && !FrameBands.TryParseSound(
                request.Places.Require(pairPlace, "encounter hearing sound path").Sound, out _))
            {
                throw new DramaConfigurationException("DRAMA-CFG-002",
                    $"Location '{pairPlace}' requires a valid sound setting for encounter hearing.");
            }
            if (ActRungs.BandOf(openAct.Code) is not { } rung
                || !DiscoveryObservation.HasAudibleActPath(request.Places, husbandPlace, pairPlace, dyadNoise, rung))
            {
                Exclude(evaluations, index, $"{failurePrefix}:no-sound-path");
                continue;
            }

            if (!hearing)
            {
                ScaleInterest(evaluations, index, NearCatchAdjacencyInterestBonus);
            }
        }
    }

    /// <summary>
    /// THEME-ARC Ã‚Â§2, LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the act reservation. A live theme's acts own
    /// one beat slot while the theme is live and has not acted: the window is ARMED FROM THE IGNITION BEAT and re-arms
    /// every beat (<see cref="ThemeArc.ReservationEveryBeats"/> = 1) until the theme acts or duds. The retired rule opened
    /// it three beats after ignition and let it expire after three beats without an eligible act Ã¢â‚¬â€ measured over five-seed
    /// sweeps, that is why a live theme committed one act across five nights. While the window is armed and at least one
    /// of the theme's acts is eligible and drawable, every other candidate is excluded
    /// (<c>theme:reserved:&lt;family&gt;</c>) so the beat is a theme act; the act itself is still chosen by the weighted
    /// draw, so which act, when and with whom stays state-driven. A beat with no eligible act leaves the beat ordinary and
    /// is journaled <c>open</c>; the theme's dud deadline is the only thing that ends the window, and it is read in
    /// <see cref="ThemeIgnition.Read"/>.
    /// <para>
    /// <b>Both slots may act (SECONDARY-THEMES, 2026-11-23).</b> The order is the operator's:
    /// <list type="number">
    /// <item>The DOMINANT keeps first refusal. While it has an eligible act and has not acted, only its acts are reserved
    /// (<see cref="ThemeActReason.Dominant"/>), and a secondary act can never displace one.</item>
    /// <item>When the dominant has ALREADY acted this scene, the beat may be the live SECONDARY's
    /// (<see cref="ThemeActReason.Secondary"/>): the dominant's reservation is fulfilled, so the secondary's window is the
    /// only one still armed.</item>
    /// <item>When the dominant is live and still idle but has NO eligible act on this beat, the secondary's eligible act
    /// takes the beat (<see cref="ThemeActReason.NoDominantActEligible"/>) instead of the night getting an idle
    /// dominant and an unused secondary. This is the measured case: exhibitionism held the dominant slot, its display was
    /// playable every beat, and the secondary's own acts Ã¢â‚¬â€ which needed no tableau Ã¢â‚¬â€ were never reserved.</item>
    /// </list>
    /// Nothing here gives a THIRD theme an act: the reservation only ever names the dominant or the secondary slot, and
    /// every candidate that is not a reserved act is excluded by name.
    /// </para>
    /// </summary>
    private static ThemeReservation? ApplyThemeActReservation(
        List<Evaluation> evaluations,
        SelectionRequest request,
        IReadOnlyList<LiveTheme> live)
    {
        if (request.Themes is null || request.PickedStoryletId is not null || live.Count == 0)
        {
            return null;
        }

        var ladderActsOnly = request.Scene is { OpenActCode: { Length: > 0 } };

        if (request.DisplayConsumedFamilies is { Count: > 0 } consumed)
        {
            // D-194/D-012, narrowed by D-260: the exhibitionism family's reservation is the display ENTRY's slot. Once the
            // wife has shown a display FAMILY in this encounter (since the last scene close), the theme stays live for
            // the report but its reservation may not force THAT family's display over the ladder. A different family may
            // still show - the operator's "the display repeats per family". The display is the invitation, not the loop.
            var remaining = new List<LiveTheme>(live.Count);
            foreach (var liveTheme in live)
            {
                if (!string.Equals(liveTheme.Theme, "exhibitionism", StringComparison.Ordinal))
                {
                    remaining.Add(liveTheme);
                    continue;
                }

                // The family's own acts are the ones the reservation would force; the family is read from the act's
                // fact, not from the theme tag, so the lineup (all displays under one theme) stays one reservation.
                var stillAvailable = EligibleActIndices(evaluations, liveTheme.Theme, ladderActsOnly).Any(index =>
                    DisplayFamilies.FamilyOfStorylet(evaluations[index].Storylet.Payload) is { } family
                    && !consumed.Contains(family));
                if (stillAvailable)
                {
                    remaining.Add(liveTheme);
                }
            }

            live = remaining;
            // D-266 (2026-12-08): filtering the facilitator is not "no live theme". Returning null here cancelled the
            // DOMINANT's own reservation window whenever the only remaining live theme was the facilitator - the display
            // family kept playing through the ordinary draw while the situation's act could never be reserved.
        }

        LiveTheme? dominant = null;
        LiveTheme? secondary = null;
        foreach (var candidate in live)
        {
            if (candidate.Slot == ThemeSlot.Dominant)
            {
                if (dominant is null)
                {
                    dominant = candidate;
                }
            }
            else if (secondary is null)
            {
                secondary = candidate;
            }
        }

        // An act that landed on or after the ignition beat already fulfils that theme's reservation: the ignition beat
        // itself can carry one (a family act may be the beat that drew the theme in), and the reservation exists to
        // guarantee the theme an act, not a particular beat.
        var dominantActed = dominant is not null && AlreadyActed(request.Themes, dominant);
        var secondaryActed = secondary is not null && AlreadyActed(request.Themes, secondary);
        var dominantActs = dominant is null || dominantActed
            ? new List<int>()
            : EligibleActIndices(evaluations, dominant.Theme, ladderActsOnly);

        // 1. The dominant keeps first refusal.
        if (dominant is not null && dominantActs.Count > 0)
        {
            return Honour(evaluations, request, dominant, ThemeActReason.Dominant, ThemeSlot.Dominant, dominantActs);
        }

        // 2. The secondary may act: the dominant has already acted, or it has no eligible act on this beat.
        if (secondary is not null && !secondaryActed)
        {
            var secondaryActs = EligibleActIndices(evaluations, secondary.Theme, ladderActsOnly);
            if (secondaryActs.Count > 0)
            {
                var reason = dominant is null || dominantActed
                    ? ThemeActReason.Secondary
                    : ThemeActReason.NoDominantActEligible;
                return Honour(evaluations, request, secondary, reason, ThemeSlot.Secondary, secondaryActs);
            }
        }

        // 3. Nothing to reserve on this beat. The record names the theme whose window is the one being read Ã¢â‚¬â€ the dominant
        // when there is one (a fulfilled reservation, or an armed window with no playable act), else the secondary (a
        // fixture where a secondary theme is the only live one).
        var theme = dominant;
        if (theme is null)
        {
            theme = live[0];
        }
        var opens = theme.IgnitedStep;
        // STALL (2026-11-24): the dud deadline is sliding from the theme's last act, so the reservation window ends one
        // beat before max(ignition, last act) + DudBeats. The no-act case is unchanged (ignition + DudBeats - 1).
        var lastAct = request.Themes.LastActStep.TryGetValue(theme.Theme, out var lastKnownAct)
            ? lastKnownAct
            : theme.IgnitedStep;
        var ends = Math.Max(theme.IgnitedStep, lastAct) + ThemeArc.DudBeats - 1;
        var arc = ThemeArc.ArcOf(theme.Theme);
        if (AlreadyActed(request.Themes, theme))
        {
            return new ThemeReservation(
                theme.Theme, arc, opens, ends, ThemeReservationDecision.Fulfilled, []);
        }

        // The window stays armed and this beat is ordinary: there is no expiry decision any more, only the dud deadline
        // (which the caller has already read from committed facts before selection ran). TABLEAU-REACH (2026-11-23): the
        // line also names the clauses that kept the family's acts off the beat, so "a live theme with nothing to play" is
        // diagnosable from the transcript.
        return new ThemeReservation(theme.Theme, arc, opens, ends, ThemeReservationDecision.Open, [])
        {
            Ineligible = IneligibleClauses(evaluations, request, theme.Theme),
        };
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the clauses that kept a live family's acts off this beat Ã¢â‚¬â€ the union, in authored order
    /// and deduplicated, of every act's false top-level precondition conjuncts. Only acts that got as far as their
    /// precondition (it is the one failure they carry) and bound at least one role are read: an act that failed on its
    /// intention or its cooldown has no bindings to evaluate, and naming clauses there would be a guess.
    /// </summary>
    private static IReadOnlyList<string> IneligibleClauses(
        List<Evaluation> evaluations,
        SelectionRequest request,
        string family)
    {
        var clauses = new List<string>(4);
        var probe = IgnitionFactView.For(request.State, family, request.StepIndex, request.State.ClockMinute);
        foreach (var evaluation in evaluations)
        {
            var payload = evaluation.Storylet.Payload;
            if (evaluation.Report.Eligible
                || evaluation.Report.Salience > 0m
                || evaluation.Bindings.Count == 0
                || !evaluation.Report.Failed.Contains("preconditions", StringComparer.Ordinal)
                || !ThemeArc.IsAct(payload)
                || !ThemeArc.FamiliesOf(payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            var bindings = AsBindings(evaluation.Bindings);
            foreach (var clause in SceneTableau.FailingClauses(
                CelParser.Parse(payload.Preconditions),
                probe,
                bindings))
            {
                if (!clauses.Contains(clause, StringComparer.Ordinal))
                {
                    clauses.Add(clause);
                }
            }
        }

        return clauses;
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the bound roles the beat deliberately keeps OUT of its room. A role qualifies when the
    /// beat binds it, does NOT render it, and its own precondition asserts <c>not together(&lt;role&gt;, &lt;other bound
    /// role&gt;)</c> Ã¢â‚¬â€ the adjacent-space mode (<c>publicfacade.slip-aside</c>: "the husband stays in the party room") and
    /// the concealed follower (<c>conceal.watcher.follow</c>: he is hidden and not with her). Measured: those beats were
    /// structurally unreachable, because the placement rule required every bound role to be at the beat's place and the
    /// beat's place is HER room, while the gate required the husband present and NOT with her. Nothing else is relaxed: a
    /// role the precondition does not put apart must still be co-located, and the packed world beats keep the strict rule.
    /// </summary>
    /// <summary>
    /// The bound roles a beat deliberately keeps in another place: the precondition says <c>not together(role, other)</c>.
    /// A non-rendering role has no position to place; a RENDERING role is still exempt (CUCKOLD COMPLETE, 2026-11-23) Ã¢â‚¬â€
    /// the husband waiting in the hall is staged by the beat, in the hall, while the scene happens in the room. The
    /// exclusion is a state, so the placement gate must not silently require the one placement the act forbids.
    /// </summary>
    private static IReadOnlySet<string> OffSceneRoles(Storylet storylet, IReadOnlyDictionary<string, string> bindings)
    {
        var offScene = new HashSet<string>(StringComparer.Ordinal);
        var parsed = false;
        CelExpression? expression = null;
        foreach (var role in storylet.Roles)
        {
            if (!bindings.ContainsKey(role.Name))
            {
                continue;
            }

            if (!parsed)
            {
                expression = CelParser.Parse(storylet.Preconditions);
                parsed = true;
            }

            if (DeclaresApart(expression!, role.Name, bindings))
            {
                offScene.Add(role.Name);
            }
        }

        return offScene;
    }

    /// <summary>True when the expression contains <c>not together(&lt;role&gt;, &lt;bound role&gt;)</c> either way round.</summary>
    private static bool DeclaresApart(
        CelExpression expression,
        string role,
        IReadOnlyDictionary<string, string> bindings)
    {
        switch (expression)
        {
            case CelUnary unary when string.Equals(unary.Operator, "not", StringComparison.Ordinal):
                if (unary.Operand is CelCall call
                    && call.Target is CelIdentifier identifier
                    && string.Equals(identifier.Name, "together", StringComparison.Ordinal)
                    && call.Arguments.Count == 2
                    && call.Arguments[0].Value is CelIdentifier first
                    && call.Arguments[1].Value is CelIdentifier second)
                {
                    if (string.Equals(first.Name, role, StringComparison.Ordinal) && bindings.ContainsKey(second.Name))
                    {
                        return true;
                    }

                    return string.Equals(second.Name, role, StringComparison.Ordinal) && bindings.ContainsKey(first.Name);
                }

                return false;
            case CelBinary binary:
                return DeclaresApart(binary.Left, role, bindings) || DeclaresApart(binary.Right, role, bindings);
            case CelUnary other:
                return DeclaresApart(other.Operand, role, bindings);
            default:
                return false;
        }
    }

    /// <summary>LIVENESS: true when <paramref name="theme"/> has landed an act on or after its ignition beat.</summary>
    private static bool AlreadyActed(ThemeState state, LiveTheme theme)
        => state.LastActStep.TryGetValue(theme.Theme, out var lastAct) && lastAct >= theme.IgnitedStep;

    /// <summary>
    /// The indices of the beat's evaluations that are this family's eligible, drawable ACTS Ã¢â‚¬â€ the candidates a reservation
    /// may hand the beat to.
    /// </summary>
    private static List<int> EligibleActIndices(List<Evaluation> evaluations, string family, bool ladderActsOnly = false)
    {
        var indices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !ThemeArc.IsAct(evaluation.Storylet.Payload)
                || !ThemeArc.FamiliesOf(evaluation.Storylet.Payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            // D-334 (2026-12-13, session 45e7a979 step 12): while an act is OPEN the ladder owns the encounter. The
            // exhibitionism theme counts its display family as an "act" for the reservation, and a different display
            // family is not blocked by the one-per-family rule - so the wife's own-pleasure proposal picked
            // `display.bend` at 0.954 in the middle of an oral act and the flow broke. A display is the invitation, not
            // an intermission; with an open act only real ladder acts (a rung code) may be reserved.
            if (ladderActsOnly && ActRungs.CodeOf(evaluation.Storylet.Payload) is null)
            {
                continue;
            }

            indices.Add(index);
        }

        return indices;
    }

    /// <summary>
    /// SECONDARY-THEMES: the reserved set is the acting slot's acts; every other candidate is excluded by name and the
    /// reservation journals the slot and the reason the family was allowed to act.
    /// </summary>
    private static ThemeReservation Honour(
        List<Evaluation> evaluations,
        SelectionRequest request,
        LiveTheme theme,
        string reason,
        ThemeSlot slot,
        IReadOnlyList<int> actIndices)
    {
        var actIds = new List<string>(actIndices.Count);
        var seenActIds = new HashSet<string>(StringComparer.Ordinal);
        var reserved = new HashSet<int>();
        foreach (var index in actIndices)
        {
            var id = evaluations[index].Storylet.Id;
            if (seenActIds.Add(id))
            {
                actIds.Add(id);
            }

            reserved.Add(index);
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (reserved.Contains(index))
            {
                continue;
            }

            // THE LADDER MUST BE ABLE TO OPEN ITS FIRST SCENE (D-142 night 368f2886, 2026-11-29): with NO scene open, a live
            // theme's reservation may not exclude an eligible escalation beat. Inside a scene the theme keeps its priority
            // (the every-third-beat escalation reservation still guarantees the ladder its share), but before the first
            // act there is no such guarantee, and the reservation re-arms every beat - so excluding the ladder here is not
            // "one beat for the theme", it is "no act at all". The measured night had all eleven entry acts excluded by
            // `theme:reserved:public-facade` on the beats where they fit, and zero acts in 40 beats.
            if (request.Scene is not { IsOpen: true }
                && evaluations[index].Report.Eligible
                && evaluations[index].Report.Salience > 0m
                && IsEscalation(evaluations[index].Storylet))
            {
                continue;
            }

            // D-180 (2026-12-04, operator: "go with recommended"): the reservation reserves the ACT SLOT, not the beat.
            // Only a competing ACT is excluded; the non-act storylets (social, story, seduction, the background beats)
            // stay eligible so the theme's window cannot silence the encounter's cast. The theme's act keeps its act
            // slot; a non-act beat may take the round. This is the manager-first design: the manager's cast condition
            // (see SelectionRequest.RequiredCastRoles) guarantees each encounter role a candidate.
            if (!evaluations[index].Storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal))
            {
                continue;
            }

            // D-180: the manager's cast condition. A role the encounter requires keeps its candidate even when the
            // theme's reservation would exclude it: the theme reserves the act slot, not the cast.
            if (request.RequiredCastRoles is { Count: > 0 } requiredRoles
                && evaluations[index].Storylet.Payload.Initiator.Role is { } initiatorRole
                && requiredRoles.Contains(initiatorRole, StringComparer.Ordinal))
            {
                continue;
            }

            Exclude(evaluations, index, ThemeArc.ReservedFailure(theme.Theme));
        }

        return new ThemeReservation(
            theme.Theme,
            ThemeArc.ArcOf(theme.Theme),
            theme.IgnitedStep,
            theme.IgnitedStep + ThemeArc.DudBeats - 1,
            ThemeReservationDecision.Honoured,
            actIds)
        {
            ActSlot = slot == ThemeSlot.Dominant ? "dominant" : "secondary",
            ActReason = reason,
        };
    }

    /// <summary>
    /// THEME-ARC Ã‚Â§3: the engine effects a drawn theme act commits (its family's milestone). Empty for a non-act, so an
    /// ordinary beat's effect list is unchanged.
    /// </summary>
    private static IReadOnlyList<string> ThemeActMilestoneEffects(StoryletEntry entry)
        => ThemeArc.MilestoneEffects(entry.Payload);

    /// <summary>
    /// LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the LIVE themes whose act this beat drew Ã¢â‚¬â€ the counter's "a
    /// theme acted" reading, with the slot each act came from and the reason it was allowed. It is the same predicate
    /// <see cref="ThemeWindowEffects"/> uses for <c>reservation: 'honoured'</c> (an act, tagged with a live family), so the
    /// journal, the counter and the committed record can never disagree; an act of a family that is not live is not a
    /// theme act and is not counted.
    /// <para>
    /// The reason is the reservation's own when the beat was reserved for that family (<c>dominant</c>, <c>secondary</c> or
    /// <c>no-dominant-act-eligible</c>). An act of a live family drawn by the ORDINARY draw Ã¢â‚¬â€ a theme that already acted
    /// keeps some weight on its own beats Ã¢â‚¬â€ is journaled by its slot's default reason (<c>dominant</c> /
    /// <c>secondary</c>), because it was not the reservation that handed it the beat.
    /// </para>
    /// </summary>
    private static IReadOnlyList<ThemeActRecord> ChosenActRecords(
        StoryletEntry chosen,
        IReadOnlyList<LiveTheme> live,
        ThemeReservation? reservation)
    {
        if (live.Count == 0 || !ThemeArc.IsAct(chosen.Payload))
        {
            return [];
        }

        var acts = new List<ThemeActRecord>(2);
        foreach (var family in ThemeArc.FamiliesOf(chosen.Payload))
        {
            foreach (var theme in live)
            {
                if (!string.Equals(theme.Theme, family, StringComparison.Ordinal))
                {
                    continue;
                }

                var reason = theme.Slot == ThemeSlot.Dominant
                    ? ThemeActReason.Dominant
                    : ThemeActReason.Secondary;
                if (reservation is { Honoured: true } honoured
                    && honoured.ActReason is { } reservedReason
                    && string.Equals(honoured.Theme, family, StringComparison.Ordinal))
                {
                    reason = reservedReason;
                }

                acts.Add(new ThemeActRecord(family, theme.Slot, reason));
                break;
            }
        }

        return acts;
    }

    private static void Exclude(List<Evaluation> evaluations, int index, string failure)    {
        var evaluation = evaluations[index];
        var failed = new List<string>(evaluation.Report.Failed) { failure };
        evaluations[index] = evaluation with
        {
            Report = evaluation.Report with
            {
                Eligible = false,
                Failed = failed,
                Interest = 0m,
                Salience = 0m,
            },
        };
    }

    private static void EvaluateForEntry(
        StoryletEntry entry,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws,
        List<Evaluation> evaluations)
    {
        if (request.PickedInitiatorAgentId is not null || request.PickedPartnerAgentId is not null)
        {
            var constrainedInitiator = request.PickedInitiatorAgentId is not null
                && entry.Payload.Initiator is { Role: not null, World: not true }
                ? request.PickedInitiatorAgentId
                : null;
            var constrainedPartner = request.PickedPartnerAgentId is not null
                && IsSingleOtherRoleStorylet(entry)
                ? request.PickedPartnerAgentId
                : null;
            evaluations.Add(Evaluate(
                entry,
                request,
                agents,
                ref tiebreakIndex,
                draws,
                constrainedInitiator,
                constrainedPartner));
            return;
        }

        if (entry.Payload.Initiator is { Role: { } initiatorRole, World: not true }
            && DramaRoles.IsOtherMan(initiatorRole))
        {
            var matchingInitiators = new List<AgentRuntime>();
            foreach (var agent in request.Agents)
            {
                if (DramaRoles.SlotMatches(initiatorRole, agent.Role)
                    && request.Intentions.TryGetStrength(agent.AgentId, entry.Id, out _))
                {
                    matchingInitiators.Add(agent);
                }
            }

            if (matchingInitiators.Count >= 2)
            {
                var perInitiator = new List<(AgentRuntime Man, Evaluation Eval, List<RngDraw> LocalDraws)>(matchingInitiators.Count);
                var eligibleCount = 0;
                foreach (var man in matchingInitiators)
                {
                    var localTiebreak = tiebreakIndex;
                    var localDraws = new List<RngDraw>();
                    var evaluation = Evaluate(entry, request, agents, ref localTiebreak, localDraws, man.AgentId);
                    perInitiator.Add((man, evaluation, localDraws));
                    if (evaluation.Report.Eligible)
                    {
                        eligibleCount++;
                    }
                }

                if (eligibleCount >= 2)
                {
                    var anyDraws = false;
                    foreach (var item in perInitiator)
                    {
                        if (item.Eval.Report.Eligible && item.LocalDraws.Count > 0)
                        {
                            anyDraws = true;
                            break;
                        }
                    }

                    foreach (var item in perInitiator)
                    {
                        if (!item.Eval.Report.Eligible)
                        {
                            continue;
                        }

                        if (anyDraws)
                        {
                            evaluations.Add(Evaluate(entry, request, agents, ref tiebreakIndex, draws, item.Man.AgentId));
                        }
                        else
                        {
                            evaluations.Add(item.Eval);
                        }
                    }

                    AddIneligibleReports(evaluations, perInitiator);
                    return;
                }

                if (eligibleCount == 1)
                {
                    foreach (var item in perInitiator)
                    {
                        if (!item.Eval.Report.Eligible)
                        {
                            continue;
                        }

                        if (item.LocalDraws.Count > 0)
                        {
                            evaluations.Add(Evaluate(entry, request, agents, ref tiebreakIndex, draws, item.Man.AgentId));
                        }
                        else
                        {
                            evaluations.Add(item.Eval);
                        }

                        break;
                    }

                    AddIneligibleReports(evaluations, perInitiator);
                    return;
                }

                // MULTIPLE OTHER MEN (2026-12-25): no initiator met the gate. Keep the unconstrained evaluation for
                // its draw consumption, but report every man's own binding and failed clauses rather than only the
                // single cast-order fallback row.
                foreach (var item in perInitiator)
                {
                    evaluations.Add(item.Eval);
                }

                _ = Evaluate(entry, request, agents, ref tiebreakIndex, draws);
                return;
            }
        }
        else if (entry.Payload.Initiator is { Role: { } wifeInitiatorRole, World: not true }
            && string.Equals(wifeInitiatorRole, DramaRoles.Wife, StringComparison.Ordinal)
            && IsSingleOtherRoleStorylet(entry))
        {
            var wifeHasIntention = false;
            var matchingPartners = new List<AgentRuntime>();
            foreach (var agent in request.Agents)
            {
                if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal)
                    && request.Intentions.TryGetStrength(agent.AgentId, entry.Id, out _))
                {
                    wifeHasIntention = true;
                }
                else if (string.Equals(agent.Role, DramaRoles.Other, StringComparison.Ordinal))
                {
                    matchingPartners.Add(agent);
                }
            }

            if (wifeHasIntention
                && request.Scene is { Phase: EncounterPhase.PostEncounter, PostEncounter: { OtherManAway: true } awayPost })
            {
                var presentPartners = new List<AgentRuntime>(matchingPartners.Count);
                foreach (var partner in matchingPartners)
                {
                    if (!awayPost.IsOtherManAway(partner.AgentId))
                    {
                        presentPartners.Add(partner);
                    }
                }

                if (presentPartners.Count > 0)
                {
                    matchingPartners = presentPartners;
                }
            }

            if (wifeHasIntention && matchingPartners.Count >= 2)
            {
                var perPartner = new List<(AgentRuntime Man, Evaluation Eval, List<RngDraw> LocalDraws)>(matchingPartners.Count);
                var eligibleCount = 0;
                foreach (var man in matchingPartners)
                {
                    var localTiebreak = tiebreakIndex;
                    var localDraws = new List<RngDraw>();
                    var evaluation = Evaluate(
                        entry,
                        request,
                        agents,
                        ref localTiebreak,
                        localDraws,
                        constrainedInitiatorAgentId: null,
                        constrainedPartnerAgentId: man.AgentId);
                    perPartner.Add((man, evaluation, localDraws));
                    if (evaluation.Report.Eligible)
                    {
                        eligibleCount++;
                    }
                }

                if (eligibleCount >= 2)
                {
                    var anyDraws = false;
                    foreach (var item in perPartner)
                    {
                        if (item.Eval.Report.Eligible && item.LocalDraws.Count > 0)
                        {
                            anyDraws = true;
                            break;
                        }
                    }

                    foreach (var item in perPartner)
                    {
                        if (!item.Eval.Report.Eligible)
                        {
                            continue;
                        }

                        if (anyDraws)
                        {
                            evaluations.Add(Evaluate(
                                entry,
                                request,
                                agents,
                                ref tiebreakIndex,
                                draws,
                                constrainedInitiatorAgentId: null,
                                constrainedPartnerAgentId: item.Man.AgentId));
                        }
                        else
                        {
                            evaluations.Add(item.Eval);
                        }
                    }

                    AddIneligibleReports(evaluations, perPartner);
                    return;
                }

                if (eligibleCount == 1)
                {
                    foreach (var item in perPartner)
                    {
                        if (!item.Eval.Report.Eligible)
                        {
                            continue;
                        }

                        if (item.LocalDraws.Count > 0)
                        {
                            evaluations.Add(Evaluate(
                                entry,
                                request,
                                agents,
                                ref tiebreakIndex,
                                draws,
                                constrainedInitiatorAgentId: null,
                                constrainedPartnerAgentId: item.Man.AgentId));
                        }
                        else
                        {
                            evaluations.Add(item.Eval);
                        }

                        break;
                    }

                    AddIneligibleReports(evaluations, perPartner);
                    return;
                }

                // MULTIPLE OTHER MEN (2026-12-25): no partner met the gate. Keep the unconstrained evaluation for
                // its draw consumption, but report every partner's own binding and failed clauses rather than only
                // the single cast-order fallback row.
                foreach (var item in perPartner)
                {
                    evaluations.Add(item.Eval);
                }

                _ = Evaluate(entry, request, agents, ref tiebreakIndex, draws);
                return;
            }
        }

        evaluations.Add(Evaluate(entry, request, agents, ref tiebreakIndex, draws));
    }

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-12-25): a single-other-role beat evaluated per partner/initiator must journal the
    /// ineligible men as well as the eligible one, so the inspector can show why the second suitor failed. These
    /// evaluations ran on local tiebreak copies; adding them to the report consumes no global draw and does not
    /// change selection.
    /// </summary>
    private static void AddIneligibleReports(
        List<Evaluation> evaluations,
        IReadOnlyList<(AgentRuntime Man, Evaluation Eval, List<RngDraw> LocalDraws)> perMan)
    {
        foreach (var item in perMan)
        {
            if (!item.Eval.Report.Eligible)
            {
                evaluations.Add(item.Eval);
            }
        }
    }

    private static bool IsSingleOtherRoleStorylet(StoryletEntry entry)
    {
        var projection = EncounterBinder.Project(entry);
        return projection.Mode == EncounterBindingMode.Exact1
            && projection.OtherManRoles.Count == 1
            && string.Equals(projection.OtherManRoles[0], DramaRoles.Other, StringComparison.Ordinal);
    }

    private static int CompareEvaluationPoolCastOrder(
        Evaluation left,
        Evaluation right,
        IReadOnlyList<AgentRuntime> scenarioCast)
    {
        var castOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < scenarioCast.Count; index++)
        {
            castOrder[scenarioCast[index].AgentId] = index;
        }

        var orderedRoles = new List<StoryletRole>(left.Storylet.Payload.Roles);
        orderedRoles.Sort(CompareRoles);
        foreach (var role in orderedRoles)
        {
            if (!DramaRoles.IsOtherMan(role.Name))
            {
                continue;
            }

            if (!left.Bindings.TryGetValue(role.Name, out var leftAgentId)
                || !right.Bindings.TryGetValue(role.Name, out var rightAgentId)
                || !castOrder.TryGetValue(leftAgentId, out var leftIndex)
                || !castOrder.TryGetValue(rightAgentId, out var rightIndex))
            {
                continue;
            }

            if (leftIndex != rightIndex)
            {
                return leftIndex.CompareTo(rightIndex);
            }
        }

        return 0;
    }

    private static Evaluation Evaluate(
        StoryletEntry entry,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws,
        string? constrainedInitiatorAgentId = null,
        string? constrainedPartnerAgentId = null)
    {
        var storylet = entry.Payload;
        if (storylet.Initiator is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': required.");
        }

        var initiatorRole = storylet.Initiator.Role;
        var world = storylet.Initiator.World == true;
        if (initiatorRole is not null && world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is allowed.");
        }

        if (initiatorRole is null && !world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is required.");
        }

        var failed = new List<string>();

        // WHY (2026-11-29): the false top-level conjuncts behind a `preconditions` failure, so the journal names the gate.
        IReadOnlyList<string> failedClauses = [];

        // D-122 change 5 (2026-11-28): MONOTONIC WITHIN A SCENE, AND A FINISH CLOSES THE LADDER - delegated to LadderPolicy, which
        // is unit-tested on its own. Scene-context callers only; a fixture with no scene has nothing to be monotonic inside.
        var deferMultiManOpeningGate = request.Scene is not { IsOpen: true }
            && constrainedInitiatorAgentId is null
            && constrainedPartnerAgentId is null
            && CountOtherMen(request.Agents) >= 2;
        if (!deferMultiManOpeningGate
            && LadderGateForInitiator(entry, request, constrainedInitiatorAgentId, constrainedPartnerAgentId) is { } ladderFailure)
        {
            failed.Add(ladderFailure);
        }

        // THE FINISH FOLLOWS THE ACT (2026-11-29, operator: "act.manual.him -> finish in the next step"). While an act is
        // recorded open, only the finishes whose own code list ends THAT act are candidates. Without this the draw can end a
        // handjob with a grinding finish (measured on night 316170b2: `finish.grinding` drawn at step 13 because 1c-1g were
        // recorded earlier in the scene, while the act open at that moment was 1d) Ã¢â‚¬â€ a finish that is eligible for the
        // SCENE's history but not for the act on the page.
        if (request.Scene?.OpenActCode is { Length: > 0 } openCode
            && storylet.Tags.Contains(FinishTag, StringComparer.Ordinal)
            // THE RENDERER ENDS ANY ACT (2026-11-29, D-146): it carries no code list, so there is nothing to match against the
            // open act Ã¢â‚¬â€ the MOVE CATALOG decides whether a landing is permitted, and `finish:no-permitted-move` closes the
            // gate when it is not. Exempting only the retired 'finish-generic' tag meant the live renderers were refused with
            // 'finish:not-the-open-act' on every beat with an act open (measured in session 5e926fee: the renderer was never
            // selectable, so every encounter closed without a finish).
            && !storylet.Tags.Contains(FinishRendererTag, StringComparer.Ordinal)
            && !FinishCodes.Ends(storylet, openCode))
        {
            failed.Add(FinishNotTheOpenActFailure + " (open act " + openCode + ")");
        }

        // FINISH-LOCATIONS IS THE FINISH (2026-11-30): a finish-renderer beat is a candidate only when a finishing move is
        // permitted Ã¢â‚¬â€ its own precondition cannot know her limits or the act family, so the move catalog decides.
        var boundaryIds = new List<string>();
        var intentionStrength = WorldIntentionStrength;
        string? sceneLocationId = null;
        IReadOnlyList<string> arrivedAgentIds = [];
        var initiatorAgents = new List<(AgentRuntime Agent, decimal Strength)>();

        if (initiatorRole is not null)
        {
            foreach (var agent in agents)
            {
                // MULTIPLE OTHER MEN (2026-11-23): an `other`-initiated beat may be initiated by ANY other man.
                if (!DramaRoles.SlotMatches(initiatorRole, agent.Role))
                {
                    continue;
                }

                if (constrainedInitiatorAgentId is not null
                    && !string.Equals(agent.AgentId, constrainedInitiatorAgentId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (request.Intentions.TryGetStrength(agent.AgentId, entry.Id, out var strength))
                {
                    initiatorAgents.Add((agent, strength));
                }
            }

            if (initiatorAgents.Count == 0)
            {
                failed.Add("intention");
                intentionStrength = 0m;
            }
            else
            {
                initiatorAgents.Sort(CompareInitiatorCandidates);
                intentionStrength = initiatorAgents[0].Strength;
            }
        }

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (failed.Count == 0)
        {
            var chosen = ChooseBinding(
                entry,
                initiatorRole,
                initiatorAgents,
                request,
                agents,
                ref tiebreakIndex,
                draws,
                failed,
                constrainedPartnerAgentId);
            if (chosen is null)
            {
                if (initiatorRole is not null)
                {
                    intentionStrength = 0m;
                }

                return new Evaluation(entry, 
                    new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m, failedClauses),
                    bindings,
                    boundaryIds,
                    SceneLocationId: null,
                    ArrivedAgentIds: []);
            }

            bindings = chosen;

            if (request.Scene is not { IsOpen: true })
            {
                var boundOtherMen = DramaRoles.OtherBindings(bindings);
                if (boundOtherMen.Count > 0)
                {
                    foreach (var (_, boundOtherId) in boundOtherMen)
                    {
                        if (string.Equals(boundOtherId, constrainedInitiatorAgentId, StringComparison.Ordinal)
                            || string.Equals(boundOtherId, constrainedPartnerAgentId, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        if (LadderGateForInitiator(
                                entry,
                                request,
                                constrainedInitiatorAgentId: null,
                                constrainedPartnerAgentId: boundOtherId) is { } otherOpeningFailure)
                        {
                            failed.Add(otherOpeningFailure);
                            break;
                        }
                    }
                }
                else if (deferMultiManOpeningGate
                    && LadderGateForInitiator(entry, request, constrainedInitiatorAgentId, constrainedPartnerAgentId) is { } unbackedOpeningFailure)
                {
                    failed.Add(unbackedOpeningFailure);
                }
            }
            else if (constrainedInitiatorAgentId is null
                && initiatorRole is not null
                && DramaRoles.IsOtherMan(initiatorRole)
                && bindings.TryGetValue(initiatorRole, out var boundOtherInitiator)
                && LadderGateForInitiator(entry, request, boundOtherInitiator, constrainedPartnerAgentId) is { } boundLadderFailure)
            {
                failed.Add(boundLadderFailure);
            }
            else if (constrainedPartnerAgentId is null
                && string.Equals(initiatorRole, DramaRoles.Wife, StringComparison.Ordinal)
                && IsSingleOtherRoleStorylet(entry)
                && bindings.TryGetValue(DramaRoles.Other, out var boundOtherPartner)
                && LadderGateForInitiator(entry, request, constrainedInitiatorAgentId, boundOtherPartner) is { } partnerLadderFailure)
            {
                failed.Add(partnerLadderFailure);
            }

            if (storylet.Tags.Contains(FinishRendererTag, StringComparer.Ordinal)
                && request.FinishMoves is { Count: > 0 } finishMoves)
            {
                var wifeId = bindings.TryGetValue(DramaRoles.Wife, out var boundWife) ? boundWife : null;
                var finisherId = initiatorRole is not null
                    && DramaRoles.IsOtherMan(initiatorRole)
                    && bindings.TryGetValue(initiatorRole, out var boundInitiator)
                        ? boundInitiator
                        : DramaRoles.OtherBinding(bindings)?.Value;
                var ownerMoves = FinishMoveSelector.ForOwner(entry.Id, finishMoves);
                string? finisherOpenActCode = null;
                if (wifeId is not null && finisherId is not null)
                {
                    var pairOpenAct = ActContinuity.Open(request.State.AllFacts(), wifeId, finisherId);
                    if (pairOpenAct is not null)
                    {
                        finisherOpenActCode = pairOpenAct.Code;
                    }
                    else if (string.Equals(finisherId, request.Scene?.OtherAgentId, StringComparison.Ordinal))
                    {
                        finisherOpenActCode = request.Scene!.OpenActCode;
                    }
                }

                var finishRequest = wifeId is not null && finisherId is not null
                    ? FinishMoveSelector.ForState(
                        agents,
                        wifeId,
                        finisherId,
                        finisherOpenActCode,
                        ownerMoves)
                    : null;
                var finishPermitted = ownerMoves.Count > 0 && finishRequest is not null;
                if (finishPermitted)
                {
                    var wifeHeat = FinishSelectionPolicy.WifeHeat(
                        request.State,
                        wifeId!,
                        finisherId!,
                        request.State.LocationPrivacy(wifeId!));
                    finishPermitted = FinishSelectionPolicy.PermittedMoves(
                        finishRequest!,
                        wifeHeat,
                        request.FinishPolicy ?? throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            "EngineSettings.finish is required to evaluate the intense-finish menu; there is no code threshold."))
                        .Count > 0;
                }

                if (!finishPermitted)
                {
                    failed.Add(FinishNoPermittedMoveFailure);
                }
            }

            if (AdvanceMatrix.DisplayDebtFailure(entry, bindings, request.State.AllFacts()) is { } displayDebtFailure)
            {
                failed.Add(displayDebtFailure);
            }

            var advanceKind = AdvanceResponse.KindOf(storylet);
            if (advanceKind is AdvanceResponse.Act or AdvanceResponse.Join)
            {
                var responsePolicy = request.AdvanceResponsePolicy
                    ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "EngineSettings.advanceResponse is required to evaluate advance participants; there is no code default.");
                if (advanceKind == AdvanceResponse.Act)
                {
                    failed.AddRange(AdvanceMatrix.ActFailures(
                        entry,
                        bindings,
                        request.State.AllFacts(),
                        request.State,
                        responsePolicy));
                }
                else if (request.Scene is { IsOpen: true } openScene)
                {
                    if (openScene.Frame?.EncounterId is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-003",
                            $"Join storylet '{entry.Id}' requires an open encounter with a durable id.");
                    }
                }
                else
                {
                    failed.Add(AdvanceMatrix.JoinRequiresOpenEncounterFailure);
                }
            }

            if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var chosenInitiator))
            {
                foreach (var candidate in initiatorAgents)
                {
                    if (string.Equals(candidate.Agent.AgentId, chosenInitiator, StringComparison.Ordinal))
                    {
                        intentionStrength = candidate.Strength;
                    }
                }
            }

            // 2026-12-02 (the b27823f8 read): A PRIVATE ACT IS JUDGED WHERE IT TAKES THEM, NOT WHERE THEY STAND. The
            // window arm asks for privacy that the act's own relocation is about to create; judged against the origin
            // room it made the act ineligible in exactly the state the move exists for (session b27823f8: the pair
            // ground through five clothed beats in a public living room because the manual/oral rungs were "refused"
            // by the room the act would have left). When the relocation fires into a private-enough place, that place is
            // the beat's room and satisfies the arm. Every other clause is still judged as it stands.
            var affair = request.Affair is { } ambient
                ? AffairPlacement.ForBeat(ambient, bindings)
                : null;
            var preconditionText = storylet.Preconditions;
            if (PreconditionWindow.HasArm(preconditionText)
                && PreconditionWindow.SatisfiedByRelocation(storylet, bindings, agents, request.Places, entry.Id, affair))
            {
                preconditionText = PreconditionWindow.WithoutArm(preconditionText);
            }

            var preconditions = CelEvaluator.Evaluate(
                CelParser.Parse(preconditionText),
                request.State,
                AsBindings(bindings));

            if (preconditions is not bool holds)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{entry.Id}' field 'preconditions': expected Bool, got {preconditions.GetType().Name}.");
            }

            if (!holds)
            {
                // WHY (2026-11-29): "preconditions" alone cannot answer "why is there no orgasm / no act". Name the false
                // top-level conjuncts in authored order, so the eligibility journal says which gate refused instead of the
                // bare word. The clause list is bounded (the authored conjunction is short) and it is only computed for a
                // candidate that already failed, so the selection cost is unchanged for everything eligible.
                failed.Add("preconditions");
                failedClauses = SceneTableau.FailingClauses(
                    CelParser.Parse(preconditionText),
                    request.State,
                    AsBindings(bindings));
            }

            boundaryIds.AddRange(EvaluateBoundaries(entry, bindings, agents, request, failed));
            EvaluateHardLimits(entry, bindings, agents, failed);
            EvaluateCooldowns(entry, bindings, initiatorRole, request, failed);
                        EvaluateScene(entry, request, bindings, failed);

            // ARCHITECTURE-V2 section 16.1 rule 3: the beat's place is resolved from the declared location, a declared
            // relocation policy (the scenario's most private place), the role the beat's own movements gather everyone
            // to, or the initiator; and every bound role must be there OR be brought there by a movement the storylet
            // itself declares (move/move_to, or the relocation's movement of its own roles). A role that would have to be
            // teleported makes the candidate INELIGIBLE instead; that movement is not silent, it commits with the beat.
            //
            // THE PARTY AS CONCURRENT ARENAS (2026-11-23): a storylet that declares an `arena` happens where the
            // TIMETABLE says that arena is at this minute, and the beat moves its roles there. An arena that is not live
            // (or that this scenario does not declare) makes the candidate ineligible by the arena's own name â€” never a
            // fallback to some other room, and never a configuration failure for a scenario with no schedule.
            var arenaLocationId = storylet.Arena is null
                ? null
                : ArenaSchedule.LocationIdOf(request.LiveArenas, storylet.Arena);
            var arenaApplied = storylet.Arena is not null && arenaLocationId is not null;
                        var believedPlace = storylet.Relocation == StoryletRelocations.BelievedPlace
                            && bindings.TryGetValue(DramaRoles.Wife, out var wifeForReturn)
                            && bindings.TryGetValue(DramaRoles.Husband, out var husbandForReturn)
                                ? WatcherReturn.BelievedPlace(request.State.AllFacts(), wifeForReturn, husbandForReturn)
                                : null;
            var anticipatedPlace = string.Equals(storylet.Relocation, StoryletRelocations.AnticipatedPlace, StringComparison.Ordinal)
                ? CameraPlacement.AnticipatedPlace(
                    request.State,
                    request.Places,
                    bindings.TryGetValue(DramaRoles.Husband, out var cameraHolder) ? cameraHolder : null,
                    bindings.TryGetValue(DramaRoles.Wife, out var cameraWife) ? cameraWife : null,
                    bindings.TryGetValue(DramaRoles.Other, out var cameraOther) ? cameraOther : null)
                : null;
            if (storylet.Arena is not null && arenaLocationId is null)
            {
                failed.Add($"arena:{storylet.Arena}");
            }
            else
            {
                Func<LocationDefinition, bool>? hasViableCover = null;
                if (string.Equals(storylet.Relocation, StoryletRelocations.Covered, StringComparison.Ordinal))
                {
                    var maxDiscoverRisk = request.ExposureRisk?.HardCeilings?.RequireMaxCoverDiscoverRisk();
                    var concealment = ConcealmentState.InForce(request.State.AllFacts());
                    var boundParticipants = new HashSet<string>(bindings.Values, StringComparer.Ordinal);
                    hasViableCover = place =>
                    {
                        var audiences = EncounterLegalityEvaluator.ContactAudienceRoles(
                            place,
                            request,
                            concealment,
                            boundParticipants);
                        var participantCount = boundParticipants.Count < 2 ? 2 : boundParticipants.Count;
                        return RoomGraph.HasViableCoverZone(
                            place,
                            audiences,
                            participantCount,
                            maxDiscoverRisk);
                    };
                }

                sceneLocationId = ScenePlacement.TryResolve(
                    storylet,
                    bindings,
                    agents,
                    request.Places,
                    entry.Id,
                    affair: affair,
                                arenaLocationId: arenaLocationId,
                                believedPlace: believedPlace,
                                anticipatedPlace: anticipatedPlace,
                                hasViableCover: hasViableCover);
                var relocationApplied = ScenePlacement.RelocationApplied(
                    storylet,
                    bindings,
                    agents,
                    request.Places,
                    sceneLocationId,
                    affair: affair);
                var movements = ScenePlacement.Movements(storylet, sceneLocationId, relocationApplied, arenaApplied);
                if (sceneLocationId is null)
                {
                    failed.Add("presence:scene");
                }
                else
                {
                    // TABLEAU-REACH (2026-11-23): a role the beat deliberately keeps OUT of its room does not have to be
                    // in it. Only roles the precondition itself puts apart (`not together(<role>, <other>)`) qualify Ã¢â‚¬â€ the
                    // adjacent-space facade mode, the concealed follower, and (CUCKOLD COMPLETE, 2026-11-23) the husband
                    // waiting in the hall: the exclusion is the STATE the beat fires in, so he must not have to be in the
                    // room it happens in. Every other bound role must still be at the beat's place, exactly as before.
                    var offScene = OffSceneRoles(storylet, bindings);
                    var required = new List<string>(storylet.Roles.Count);
                    foreach (var role in storylet.Roles)
                    {
                                            // D-378: the watcher-return beat binds the wife and the other man only as referenced roles
                                            // (preconditions); its rendered cast is the husband alone, and ScenePlacement.Movements moves
                                            // only him. Requiring the pair in his alibi room would make the return ineligible forever.
                                            if (string.Equals(storylet.Relocation, StoryletRelocations.BelievedPlace, StringComparison.Ordinal)
                                                && !string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal))
                                            {
                                                continue;
                                            }

                        // D-569: the camera's plant/view binds the wife/other as REFERENCE roles (the recorded footage's
                        // pair, the precondition's subjects), never as people who must be in the room. The holder is the
                        // only required presence: requiring the pair made the view impossible once they had left (and the
                        // plant only possible while they were already in the room).
                        if (SceneThread.IsCameraBeat(storylet)
                            && !string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        if (!offScene.Contains(role.Name))
                        {
                            required.Add(role.Name);
                        }
                    }

                    foreach (var missing in ScenePlacement.MissingRoles(bindings, agents, sceneLocationId, movements, required))
                    {
                        failed.Add($"presence:{missing}");
                    }

                    arrivedAgentIds = ScenePlacement.ArrivedAgentIds(
                                            ScenePlacement.ArrivedRoles(movements, bindings, agents, sceneLocationId),
                                            bindings);

                    // TABLEAU-REACH (2026-11-23): a declared place affordance is a placement fact, checked here with the
                    // other placement facts. `world.at-the-table` needs a table; the living room and the game room declare
                    // one, the kitchen does not. Refused by name so the reservation journal can say which clause failed.
                    if (storylet.RequiresSurface is { } surface
                        && !ScenePlacement.HasSurface(request.Places, sceneLocationId, surface))
                    {
                        failed.Add("surface:" + surface);
                    }
                }
            }
        }

        if (failed.Count > 0)
        {
            return new Evaluation(entry, 
                new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m, failedClauses),
                bindings,
                boundaryIds,
                sceneLocationId,
                arrivedAgentIds);
        }

        // Interest is evaluated PER CANDIDATE under the candidate's own role bindings, which is what makes a
        // state-scaled rung weight possible: the same storylet expression resolves differently depending on whom the
        // roles bind and what their needs are. A constant payload ("10") is simply a literal expression.
        var interestValue = CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Interest),
            request.State,
            AsBindings(bindings));

        if (interestValue is not decimal interest)
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"Kind='Storylet', EntryId='{entry.Id}' field 'interest': expected Number, got {interestValue.GetType().Name}.");
        }

        // Interest may be authored as a function of live state (W7 Option A), so a candidate's expression can evaluate
        // below zero for some bindings even though the catalog is valid. Clamp to zero instead of rejecting the whole
        // selection: salience already treats zero as "not drawable", and the clamp keeps the expression total over the
        // whole legal state range. It is never negative and the clamped value is what the journal reports.
        if (interest < 0m)
        {
            interest = 0m;
        }

        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): a live arena is what is AVAILABLE at this minute, and the beat's
        // own place is what decides whether this candidate is in it. The draw scales the EXISTING interest term (like the
        // scene cap and the thread bias do) Ã¢â‚¬â€ it is not a sixth salience term and it never excludes: a beat outside
        // every arena is exactly as eligible as before.
        var arenaBias = ArenaSchedule.BiasAt(request.LiveArenas, agents, sceneLocationId, arrivedAgentIds);
        if (arenaBias != 1m)
        {
            interest *= arenaBias;
        }

        // The scene loop (2026-11-20): while a scene is open and the pair are together, the ordinary pool is damped so
        // the next beat is more of the scene. The cap is applied to interest, so the journaled interest is the value the
        // draw actually used; escalation, the interrupted families and a live theme's own beats are exempt (see
        // SceneOrdinaryInterestCap). A content:theme entry keeps full interest too: its eligibility is the ignition gate's
        // to decide, and damping a just-ignited spark here would weaken the very beat the theme exists to play.
        if (request.Scene is { IsOpen: true, PairTogether: true }
            && !IsEscalation(entry)
            && !IsSceneInterruption(entry)
            && !IsContentTheme(entry)
            && !IsLiveThemeBeat(entry, request.Themes?.Live))
        {
            interest *= SceneOrdinaryInterestCap;
        }

        var envelopeFit = IntensityExecutor.EnvelopeFit(storylet.IntensityBand, request.IntensityWindow);
        var tendencyBias = TendencyBias(entry, request);
        // ARCHITECTURE-V2 section 11.2: exactly the five-term product. A sixth term is a design change, not a bug fix.
        var salience = intentionStrength * interest * envelopeFit * tendencyBias;

        return new Evaluation(entry, 
            new EligibilityCandidate(
                entry.Id,
                bindings,
                true,
                [],
                intentionStrength,
                interest,
                envelopeFit,
                tendencyBias,
                salience,
                [])
            {
                ArenaBias = arenaBias,
            },
            bindings,
            boundaryIds,
            sceneLocationId
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{entry.Id}' is eligible with no scene location; a beat always happens somewhere "
                    + "(ARCHITECTURE-V2 section 16.1)."),
            arrivedAgentIds);
    }

    private static SortedDictionary<string, string>? ChooseBinding(
        StoryletEntry entry,
        string? initiatorRole,
        IReadOnlyList<(AgentRuntime Agent, decimal Strength)> initiatorAgents,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws,
        List<string> failed,
        string? constrainedPartnerAgentId = null)
    {
        var orderedRoles = new List<StoryletRole>(entry.Payload.Roles);
        orderedRoles.Sort(CompareRoles);

        var slots = new List<(string Name, string Eligibility)>(orderedRoles.Count);
        foreach (var role in orderedRoles)
        {
            slots.Add((role.Name, role.Eligibility));
        }

        var bindingProjection = EncounterBinder.Project(entry);
        var activeParticipants = bindingProjection.Mode == EncounterBindingMode.AllCurrent
            ? ActiveParticipantsForBinding(entry, request)
            : null;
        var seeds = new List<SortedDictionary<string, string>>();
        if (initiatorRole is null)
        {
            seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal));
        }
        else
        {
            foreach (var candidate in initiatorAgents)
            {
                seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal)
                {
                    [initiatorRole] = candidate.Agent.AgentId,
                });
            }
        }

        if (constrainedPartnerAgentId is not null
            && bindingProjection.Mode == EncounterBindingMode.Exact1
            && bindingProjection.OtherManRoles.Count == 1
            && string.Equals(bindingProjection.OtherManRoles[0], DramaRoles.Other, StringComparison.Ordinal))
        {
            var constrainedSeeds = new List<SortedDictionary<string, string>>(seeds.Count);
            foreach (var seed in seeds)
            {
                if (seed.TryGetValue(DramaRoles.Other, out var existingOther))
                {
                    if (string.Equals(existingOther, constrainedPartnerAgentId, StringComparison.Ordinal))
                    {
                        constrainedSeeds.Add(seed);
                    }
                }
                else
                {
                    seed[DramaRoles.Other] = constrainedPartnerAgentId;
                    constrainedSeeds.Add(seed);
                }
            }

            seeds = constrainedSeeds;
        }

        var results = new List<SortedDictionary<string, string>>();
        var blocked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var seed in seeds)
        {
            var search = EncounterBinder.Enumerate(
                entry,
                slots,
                seed,
                request.Agents,
                request.State,
                activeParticipants);
            results.AddRange(search.Bindings);
            foreach (var role in search.BlockedRoles)
            {
                blocked.Add(role);
            }
        }

        if (results.Count == 0)
        {
            if (blocked.Count == 0)
            {
                failed.Add("binding");
                return null;
            }

            var names = new List<string>(blocked);
            names.Sort(StringComparer.Ordinal);
            foreach (var name in names)
            {
                failed.Add($"role:{name}");
            }

            return null;
        }

        // MULTIPLE OTHER MEN (2026-11-23): the binder used to return ONE binding dictionary and the beat was then
        // evaluated against it, so a beat that COULD have fitted an eligible suitor was marked ineligible because the
        // tie-break had picked the other one. Two rules now decide, in this order:
        //  1. prefer an assignment whose PRECONDITIONS already hold (the state is available here, before the boundary,
        //     cooldown and placement gates, exactly as the beat's own gate reads it);
        //  2. prefer the assignment whose pool men are PRESENT with the beat's anchor (the wife when bound), then the one
        //     with the stronger wife-to-him dyad (attraction / familiarity / trust), slot by slot in role order Ã¢â‚¬â€ so a
        //     beat binding `other` and `other2` gives the stronger suitor `other` and the second man `other2`.
        // The RNG tie-break still decides between assignments the rules cannot separate, so the draw stream is unchanged.
        // D-527 DQ-7b: during PostEncounter, prefer bindings that do not bind a participating away man so an
        // uninvolved cast other man remains bindable for ordinary party/world beats.
        if (request.Scene is { Phase: EncounterPhase.PostEncounter, PostEncounter: { OtherManAway: true } awayPost })
        {
            var presentMenBindings = results
                .Where(binding => !binding.Values.Any(awayPost.IsOtherManAway))
                .ToList();
            if (presentMenBindings.Count > 0)
            {
                results = presentMenBindings;
            }
        }

        var preferred = PreferPreconditions(entry, results, request);
        if (preferred.Count > 0)
        {
            results = preferred;
        }

        var ranked = RankPoolBindings(entry, orderedRoles, results, request);
        if (ranked.Count == 1)
        {
            return ranked[0];
        }

        if (ranked.Count == 0)
        {
            return results[0];
        }

        var draw = NextDraw(TiebreakStream, tiebreakIndex, request.SessionSeed, "binding-tiebreak");
        draws.Add(draw);
        tiebreakIndex++;

        var index = (int)(draw.Value * ranked.Count);
        if (index >= ranked.Count)
        {
            index = ranked.Count - 1;
        }

        return ranked[index];
    }

    private static EncounterParticipantSet? ActiveParticipantsForBinding(
        StoryletEntry entry,
        SelectionRequest request)
    {
        if (request.Scene is not { IsOpen: true } scene)
        {
            return null;
        }

        var frame = scene.Frame
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open scene for storylet '{entry.Id}' has no encounter frame for AllCurrent binding.");
        var maxOtherMen = request.Setup?.MaxOtherMen
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Storylet '{entry.Id}' requires scenario-configured maxOtherMen for AllCurrent binding.");
        var agents = request.Agents.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);
        return EncounterPolicyContext.ParticipantsFor(
            frame,
            request.State.AllFacts(),
            agents,
            maxOtherMen);
    }

    /// <summary>
    /// MULTIPLE OTHER MEN: the assignments whose precondition is TRUE on the shared state, or an empty list when none is
    /// (the beat then reports its precondition failure exactly as before). Evaluated per assignment because a pool beat's
    /// gate names the bound men (`fact('courted', {a: other, b: wife})`), so the orientation is part of the question.
    /// </summary>
    private static List<SortedDictionary<string, string>> PreferPreconditions(
        StoryletEntry entry,
        List<SortedDictionary<string, string>> results,
        SelectionRequest request)
    {
        if (results.Count < 2)
        {
            return results;
        }

        var expression = CelParser.Parse(entry.Payload.Preconditions);
        var passing = new List<SortedDictionary<string, string>>(results.Count);
        foreach (var bindings in results)
        {
            var value = CelEvaluator.Evaluate(expression, request.State, AsBindings(bindings));
            if (value is not bool holds)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{entry.Id}' field 'preconditions': expected Bool, got {value.GetType().Name}.");
            }

            if (holds)
            {
                passing.Add(bindings);
            }
        }

        return passing;
    }

    /// <summary>
    /// Ranks candidate pool bindings by their explicit scenario-cast order. Slot assignments are never re-ranked by
    /// location or dyad values, so a score cannot exchange the agents occupying authored semantic slots.
    /// </summary>
    private static List<SortedDictionary<string, string>> RankPoolBindings(
        StoryletEntry entry,
        IReadOnlyList<StoryletRole> orderedRoles,
        List<SortedDictionary<string, string>> results,
        SelectionRequest request)
    {
        if (results.Count < 2)
        {
            return results;
        }

        var poolSlots = new List<string>(2);
        foreach (var role in orderedRoles)
        {
            if (DramaRoles.IsOtherMan(role.Name))
            {
                poolSlots.Add(role.Name);
            }
        }

        if (poolSlots.Count == 0)
        {
            return results;
        }

        var castOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < request.Agents.Count; index++)
        {
            var agentId = request.Agents[index].AgentId;
            if (!castOrder.TryAdd(agentId, index))
            {
                throw ConfigError(
                    $"Kind='ScenarioSetup', EntryId='{request.ScenarioId}' field 'cast': "
                    + $"duplicate agent id '{agentId}'.");
            }
        }

        var scored = new List<(SortedDictionary<string, string> Bindings, List<int> Score)>(results.Count);
        foreach (var bindings in results)
        {
            var score = new List<int>(poolSlots.Count);
            foreach (var slot in poolSlots)
            {
                if (!bindings.TryGetValue(slot, out var agentId))
                {
                    throw ConfigError(
                        $"Kind='Storylet', EntryId='{entry.Id}' field 'bindings': "
                        + $"semantic pool slot '{slot}' is missing.");
                }

                if (!castOrder.TryGetValue(agentId, out var castIndex))
                {
                    throw ConfigError(
                        $"Kind='ScenarioSetup', EntryId='{request.ScenarioId}' field 'cast': "
                        + $"bound agent id '{agentId}' is not in the ordered scenario cast.");
                }

                score.Add(castIndex);
            }

            scored.Add((bindings, score));
        }

        scored.Sort((left, right) => CompareCastOrder(left.Score, right.Score));
        var best = scored[0].Score;
        var ranked = new List<SortedDictionary<string, string>>(scored.Count);
        foreach (var (bindings, score) in scored)
        {
            if (CompareCastOrder(score, best) != 0)
            {
                break;
            }

            ranked.Add(bindings);
        }

        return ranked;
    }

    private static int CompareCastOrder(IReadOnlyList<int> left, IReadOnlyList<int> right)
    {
        for (var index = 0; index < left.Count && index < right.Count; index++)
        {
            if (left[index] != right[index])
            {
                return left[index].CompareTo(right[index]);
            }
        }

        return 0;
    }

    private static IReadOnlyList<string> EvaluateBoundaries(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        SelectionRequest request,
        List<string> failed)
    {
        var rules = new List<BoundaryRuleEntry>(request.BoundaryRules);
        rules.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var applied = new List<string>();
        foreach (var rule in rules)
        {
            if (!ScopeMatches(rule, bindings, agents, request.ScenarioId))
            {
                continue;
            }

            applied.Add(rule.Id);
            if (Blocks(rule, entry, bindings, request))
            {
                failed.Add($"boundary:{rule.Id}");
                return applied;
            }
        }

        return applied;
    }

    private static bool ScopeMatches(
        BoundaryRuleEntry rule,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        string scenarioId)
    {
        switch (rule.Payload.Scope)
        {
            case GlobalBoundaryScope:
                return true;

            case ScenarioBoundaryScope scenario:
                return string.Equals(scenario.Scenario, scenarioId, StringComparison.Ordinal);

            case CharacterBoundaryScope character:
                foreach (var pair in bindings)
                {
                    var agent = FindAgent(agents, pair.Value);
                    if (string.Equals(agent.AgentId, character.Character, StringComparison.Ordinal)
                        || (agent.CharacterDefinitionId is not null
                            && string.Equals(agent.CharacterDefinitionId, character.Character, StringComparison.Ordinal)))
                    {
                        return true;
                    }
                }

                return false;

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'scope': unknown scope '{rule.Payload.Scope.GetType().Name}'.");
        }
    }

    private static bool Blocks(
        BoundaryRuleEntry rule,
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        SelectionRequest request)
    {
        switch (rule.Payload.Kind)
        {
            case BoundaryKind.Tag:
            {
                var tags = rule.Payload.Tags;
                if (tags is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'tags': required for a Tag boundary.");
                }

                foreach (var tag in tags)
                {
                    if (entry.Payload.Tags.Contains(tag, StringComparer.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            case BoundaryKind.Predicate:
            {
                var source = rule.Payload.Predicate;
                if (source is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': required for a Predicate boundary.");
                }

                var value = CelEvaluator.Evaluate(CelParser.Parse(source), request.State, AsBindings(bindings));
                if (value is bool blocked)
                {
                    return blocked;
                }

                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': expected Bool, got {value.GetType().Name}.");
            }

            case BoundaryKind.Lexicon:
            {
                var lexicon = rule.Payload.Lexicon;
                if (lexicon is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'lexicon': required for a Lexicon boundary.");
                }

                foreach (var term in lexicon)
                {
                    if (ContractMentions(entry, term))
                    {
                        return true;
                    }
                }

                return false;
            }

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'kind': unknown kind '{rule.Payload.Kind}'.");
        }
    }

    private static bool ContractMentions(StoryletEntry entry, string term)
    {
        var contract = entry.Payload.Contract;
        if (Mentions(contract.MustInclude, term)
            || Mentions(contract.MustNot, term)
            || contract.StopCondition.Contains(term, StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var action in contract.CovertActions)
        {
            if (action.Description.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var check in entry.Payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                if (Mentions(outcome.Contract.MustInclude, term) || Mentions(outcome.Contract.MustNot, term))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Mentions(IReadOnlyList<string> clauses, string term)
    {
        foreach (var clause in clauses)
        {
            if (clause.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The between-scenes gap: when the previous beat closed a scene, the escalation family sits out exactly one beat.
    /// The rule is a fact about committed state and step indices, supplied by the caller; it is not a story-time or
    /// wall-clock cooldown (SCENE-FRAMING Ã‚Â§0.1's "the clock never decides this"). Inside an open scene it never fires,
    /// which is what allows consecutive escalation beats.
    /// </summary>
    private static void EvaluateScene(
            StoryletEntry entry,
            SelectionRequest request,
            IReadOnlyDictionary<string, string> bindings,
            List<string> failed)
    {
        if (request.Scene is not { } scene)
        {
            return;
        }

        // D-300 (2026-12-10): the approach-over phases are a SELECTION law, not only a director filter. When the selector
        // runs alone (headless/non-directed), an act/display/approach/route/finish beat must not be drawn in Deferred or
        // Rebuffed - the same law the director applies through EncounterPhasePolicy.Serves.
        var boundOtherIds = DramaRoles.OtherBindings(bindings)
            .Select(binding => binding.Value)
            .ToHashSet(StringComparer.Ordinal);
        var hasPerManApproachOver = scene.DeferredOtherIds.Count > 0 || scene.RebuffedOtherIds.Count > 0;
        var boundManApproachOver = hasPerManApproachOver && boundOtherIds.Count > 0
            ? (boundOtherIds.Overlaps(scene.DeferredOtherIds) || boundOtherIds.Overlaps(scene.RebuffedOtherIds))
            : scene.Phase is EncounterPhase.Deferred or EncounterPhase.Rebuffed;
        if (boundManApproachOver && !EncounterPhasePolicy.ServesInApproachOver(entry))
        {
            failed.Add("phase:not-the-encounter");
        }

            // D-590 (multi-other-man): a route opener belongs to the pair it opens. While another pair's encounter is open,
            // a route bound to a DIFFERENT suitor is not a legal beat: it would open a second pair scene while the plan and
            // boundary carry the open pair's durable encounter id, so the commit fails the identity check.
            if (scene is { IsOpen: true, OtherAgentId: { Length: > 0 } sceneOtherId }
                && (ActRungs.WritesRouteOpener(entry.Payload)
                    || string.Equals(entry.Id, "world.commit.a-private-room", StringComparison.Ordinal)
                    || string.Equals(entry.Id, "brief.slip-away.talk", StringComparison.Ordinal)))
            {
                var boundOtherMen = DramaRoles.OtherBindings(bindings);
                if (boundOtherMen.Count > 0
                    && boundOtherMen.All(binding =>
                        !string.Equals(binding.Value, sceneOtherId, StringComparison.Ordinal)))
                {
                    failed.Add("route:not-the-open-pair");
                }
            }

        if (!IsEscalation(entry))
        {
            return;
        }

        if (!scene.IsOpen && scene.GapActive)
        {
            failed.Add(SceneGapFailure);
        }
    }

    private static bool IsEscalation(StoryletEntry entry)
        => entry.Payload.Tags.Contains(LadderTag, StringComparer.Ordinal)
            || entry.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal);

    /// <summary>
    /// A beat that performs a sex act: a ladder/finish beat, or any storylet whose own effects write an
    /// <c>intimacy-step</c> (a theme/arc act that stages the act without the ladder tag). Ruling B (2026-12-06): while an
    /// encounter is open, the beat is a sex act; a flirt or a theme's social beat is not, even when its family is live.
    /// </summary>
    private static bool IsSexAct(StoryletEntry entry)
    {
        if (IsEscalation(entry))
        {
            return true;
        }

        // The display/exposure acts are the exhibitionism library's sex acts: while an encounter is open they belong on
        // the page (a display is the act), unlike a social theme beat such as reawaken.attention-lands.
        if (entry.Payload.Tags.Contains("content:display", StringComparer.Ordinal))
        {
            return true;
        }

        foreach (var effect in entry.Payload.Effects)
        {
            if (effect.Contains("intimacy-step", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The families whose point is the interruption, the observation or the cover change: they keep full interest inside
    /// a scene, because a scene that cannot be interrupted or seen is not the design's scene. Everything else is the
    /// ordinary pool the cap damps.
    /// </summary>
    internal static bool IsSceneInterruption(StoryletEntry entry)
    {
        var tags = entry.Payload.Tags;
        return tags.Contains("content:frame", StringComparer.Ordinal)
            || tags.Contains("content:watch", StringComparer.Ordinal)
            || tags.Contains("content:concealment", StringComparer.Ordinal)
            || tags.Contains("agenda:watchful", StringComparer.Ordinal)
            || tags.Contains("agenda:confront", StringComparer.Ordinal)
            || tags.Contains("content:interrupt", StringComparer.Ordinal);
    }

    /// <summary>
    /// The other man's approach family Ã¢â‚¬â€ the flirt, the pursuit, the proposition, the opportunity. The pre-scene
    /// stand-down exists to keep the ORDINARY pool (ambient/world/social beats) from taking the beat while an escalation
    /// is eligible; the pursuer's own move is the encounter's entry, not ordinary pool (DECISIONS D-011; the D-181 shape
    /// "her display is answerable by his pursuit"). Spared exactly as the display and the watchful beats are.
    /// </summary>
    internal static bool IsApproach(StoryletEntry entry)
    {
        var tags = entry.Payload.Tags;
        return tags.Contains("agenda:pursue", StringComparer.Ordinal)
            || tags.Contains("agenda:opportunity", StringComparer.Ordinal);
    }

        /// <summary>
        /// D-516 (session 9d5555aa steps 9-10): the other man's own answer to a TAKEN display. While that debt is owed, the
        /// required overture must stay legal under a live watch: it is the encounter's entry, not a competing household
        /// thread. The predicate is intentionally narrow: the exact other-to-wife display debt must still be owed AND this
        /// storylet must author the <c>advance-started</c> fact that clears it. Ordinary pursue beats are not privileged.
        /// </summary>
        private static bool IsDisplayResponseOverture(
            StoryletEntry entry,
            IReadOnlyDictionary<string, string> bindings,
            SelectionRequest request)
        {
            var wifeId = WifeIdOf(request);
            var initiatorRole = entry.Payload.Initiator?.Role;
            if (wifeId is null
                || initiatorRole is null
                || !bindings.TryGetValue(initiatorRole, out var initiatorId))
            {
                return false;
            }

            foreach (var (role, viewerId) in DramaRoles.OtherBindings(bindings))
            {
                if (string.Equals(viewerId, initiatorId, StringComparison.Ordinal)
                    && DisplayResponseState.Read(request.State.AllFacts(), wifeId, viewerId).Owed
                    && DisplayResponseState.WritesAdvanceStarted(entry, role))
                {
                    return true;
                }
            }

            return false;
        }

    /// <summary>
    /// D-563 (2026-12-25, operator: the second encounter needs the same lead-up as the first): the pair's OWN lead-up
    /// beats are the encounter's entry and are independent of the husband's watch. A pair beat is one bound to exactly
    /// the wife and the primary other man and initiated by one of them (his courtship/direct moves, her displays and
    /// invitations, the touches between them); multi-other, group and watcher beats stay out of the exemption, and the
    /// ladder/finish acts keep their own D-241 exemption. Under a live watch this keeps the same lead-up the first
    /// encounter had: display / word beats / proposition / direct move before the act.
    /// </summary>
    private static bool IsPairLeadUpBeat(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        SelectionRequest request)
    {
        var wifeId = WifeIdOf(request);
        if (wifeId is null
            || bindings.Count != 2
            || !bindings.TryGetValue(DramaRoles.Wife, out var boundWife)
            || !string.Equals(boundWife, wifeId, StringComparison.Ordinal))
        {
            return false;
        }

        var boundOther = DramaRoles.OtherBindings(bindings).FirstOrDefault().Value;
        if (string.IsNullOrWhiteSpace(boundOther))
        {
            return false;
        }

        var initiatorRole = entry.Payload.Initiator?.Role;
        if (!string.Equals(initiatorRole, DramaRoles.Wife, StringComparison.Ordinal)
            && !string.Equals(initiatorRole, DramaRoles.Other, StringComparison.Ordinal))
        {
            return false;
        }

        return request.Agents.Any(agent =>
            string.Equals(agent.AgentId, boundOther, StringComparison.Ordinal)
            && DramaRoles.IsOtherMan(agent.Role));
    }

    /// <summary>
    /// D-284 (2026-12-09): the pair's own route out of the place the scene is in â€” the slip-away and the private-room
    /// commitment (the <see cref="RelocationTag"/>). It is an escalation step, not an interruption and not a competing
    /// thread, so the selector keeps it under a live escalation thread, spares it from the open-scene continuity pass, and
    /// hands it the beat when the scene cannot reach a finishable act (see <see cref="ApplySceneExitReservation"/>).
    /// </summary>
    internal static bool IsEncounterRelocation(StoryletEntry entry)
        => entry.Payload.Tags.Contains(RelocationTag, StringComparer.Ordinal);

    private static bool IsRouteBeat(StoryletEntry entry)
        => entry.Payload.Tags.Contains("content:route", StringComparer.Ordinal);

    /// <summary>The ignition model's own entries: their eligibility is gated on the live slots, never by the scene loop.</summary>
    private static bool IsContentTheme(StoryletEntry entry)
        => entry.Payload.Tags.Contains("content:theme", StringComparer.Ordinal);

    /// <summary>
    /// THEMES-LIVE (2026-11-21): a beat that belongs to a LIVE theme family Ã¢â‚¬â€ the stage entries (<c>content:theme</c>) AND
    /// the family's focus acts (tagged <c>theme:&lt;family&gt;</c>, e.g. the exhibition display acts). These are the class
    /// designed to act inside a scene, so the scene loop must not exclude them; a family that is not live is ordinary.
    /// </summary>
    private static bool IsLiveThemeBeat(StoryletEntry entry, IReadOnlyList<LiveTheme>? live)
    {
        if (live is null || live.Count == 0)
        {
            return false;
        }

        var tags = entry.Payload.Tags;
        foreach (var tag in tags)
        {
            if (!tag.StartsWith(ThemeIgnition.ThemeTagPrefix, StringComparison.Ordinal)
                || tag.Length <= ThemeIgnition.ThemeTagPrefix.Length)
            {
                continue;
            }

            var family = tag[ThemeIgnition.ThemeTagPrefix.Length..];
            foreach (var theme in live)
            {
                if (string.Equals(theme.Theme, family, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// THEME-ARC (2026-11-21): the committed window fact per live theme. The theme's ACT is "active" when at least one of
    /// its acts was eligible and drawable this beat, "paused" when none was (a precondition or class gate). The window
    /// fact also records the reservation: <c>reservation: 'honoured'</c> on the beat the drawn storylet is that theme's
    /// act, which is the committed record that frees the reservation and dates the theme's last act.
    /// </summary>
    private static IReadOnlyList<string> ThemeWindowEffects(
        IReadOnlyList<Evaluation> evaluations,
        IReadOnlyList<LiveTheme> live,
        StoryletEntry chosen,
        int stepIndex,
        bool themeModelActive)
    {
        if (!themeModelActive || live.Count == 0)
        {
            return [];
        }

        var chosenFamilies = ThemeArc.FamiliesOf(chosen.Payload);
        var effects = new List<string>(live.Count);
        foreach (var theme in live)
        {
            if (string.Equals(theme.Stage, "after", StringComparison.Ordinal))
            {
                continue;
            }

            var active = false;
            foreach (var evaluation in evaluations)
            {
                if (!evaluation.Report.Eligible
                    || evaluation.Report.Salience <= 0m
                    || !ThemeArc.IsAct(evaluation.Storylet.Payload)
                    || !ThemeArc.FamiliesOf(evaluation.Storylet.Payload).Contains(theme.Theme, StringComparer.Ordinal))
                {
                    continue;
                }

                active = true;
                break;
            }

            var honoured = chosenFamilies.Contains(theme.Theme, StringComparer.Ordinal) && ThemeArc.IsAct(chosen.Payload);
            effects.Add(
                $"fact('{ThemeIgnition.WindowFactType}', {{theme: '{theme.Theme}', window: '"
                + (active ? ThemeIgnition.WindowActive : ThemeIgnition.WindowPaused)
                + $"', {ThemeIgnition.ReservationArg}: '"
                + (honoured ? ThemeIgnition.ReservationHonoured : "none")
                + $"', step: {stepIndex}}}, channel: 'Private')");
        }

        return effects;
    }

    private static void EvaluateHardLimits(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        List<string> failed)
    {
        foreach (var pair in bindings)
        {
            var agent = FindAgent(agents, pair.Value);
            foreach (var limit in agent.Limits)
            {
                if (limit.Hard && entry.Payload.Tags.Contains(limit.Tag, StringComparer.Ordinal))
                {
                    failed.Add($"hard-limit:{limit.Tag}");
                }
            }
        }
    }

    private static void EvaluateCooldowns(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        string? initiatorRole,
        SelectionRequest request,
        List<string> failed)
    {
        var cooldown = entry.Payload.Cooldown;
        if (cooldown is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'cooldown': required.");
        }

        string? initiatorAgentId = null;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var bound))
        {
            initiatorAgentId = bound;
        }

        foreach (var key in CooldownKeys.For(cooldown, entry.Id, initiatorAgentId))
        {
            if (!request.Cooldowns.TryGetValue(key, out var active))
            {
                continue;
            }

            if (active.UntilMinute is not null && request.State.ClockMinute < active.UntilMinute.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }

            if (active.UntilStep is not null && request.StepIndex < active.UntilStep.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }
        }
    }

    private static decimal TendencyBias(StoryletEntry entry, SelectionRequest request)
    {
        var influence = request.Settings.TendencyInfluence < request.TendencyInfluenceCap
            ? request.Settings.TendencyInfluence
            : request.TendencyInfluenceCap;

        if (influence < 0m || influence > 1m)
        {
            throw ConfigError($"session tendency influence {influence} is outside 0..1.");
        }

        var bundles = new SortedDictionary<string, TendencyBundleEntry>(StringComparer.Ordinal);
        foreach (var bundle in request.Tendencies)
        {
            if (!bundles.TryAdd(bundle.Id, bundle))
            {
                throw ConfigError($"Kind='TendencyBundle', EntryId='{bundle.Id}': duplicate entry.");
            }
        }

        var raw = 0m;
        foreach (var setting in request.Settings.Tendencies)
        {
            if (!bundles.TryGetValue(setting.TendencyId, out var bundle))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='TendencyBundle', EntryId='{setting.TendencyId}': no resolved tendency bundle.");
            }

            var weight = 0m;
            foreach (var tagWeight in bundle.Payload.TagWeights)
            {
                if (entry.Payload.Tags.Contains(tagWeight.Tag, StringComparer.Ordinal))
                {
                    weight += tagWeight.Weight;
                }
            }

            raw += setting.Weight * weight;
        }

        if (raw > influence)
        {
            raw = influence;
        }

        if (raw < -influence)
        {
            raw = -influence;
        }

        return 1m + raw;
    }

    private static RngDraw NextDraw(string stream, long index, ulong sessionSeed, string purpose)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"stream '{stream}': negative draw index {index}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, stream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        return new RngDraw(stream, index, value, purpose);
    }

    private static SortedDictionary<string, object> AsBindings(IReadOnlyDictionary<string, string> bindings)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        return values;
    }

    private static AgentRuntime FindAgent(IReadOnlyList<AgentRuntime> agents, string agentId)
    {
        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        throw new DramaConfigurationException("DRAMA-CFG-002", $"agent '{agentId}' is not in the cast.");
    }

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static int CompareInitiatorCandidates((AgentRuntime Agent, decimal Strength) left, (AgentRuntime Agent, decimal Strength) right)
    {
        var strength = right.Strength.CompareTo(left.Strength);
        return strength != 0 ? strength : string.CompareOrdinal(left.Agent.AgentId, right.Agent.AgentId);
    }

    private static string Describe(IReadOnlyList<EligibilityCandidate> candidates)
    {
        var parts = new List<string>(candidates.Count);
        foreach (var candidate in candidates)
        {
            parts.Add($"'{candidate.StoryletId}' failed [{string.Join(", ", candidate.Failed)}]");
        }

        if (parts.Count == 0)
        {
            return "no eligible storylet: no candidate storylets were supplied.";
        }

        return "no eligible storylet: " + string.Join("; ", parts);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
    /// <summary>
    /// D-122 change 5 (2026-11-28): the ladder is MONOTONIC inside a scene. The highest <c>intimacy-step</c> recorded in this
    /// scene is the anchor; a ladder act is eligible only at <c>anchor + 1</c>. A <c>finish</c> closes the ladder: no act or finish
    /// may follow it in the same scene. Null means the candidate is not on the ladder at all, or it is the next rung.
    /// </summary>
    /// <summary>
    /// D-122 change 5: reads this scene's recorded rungs and hands the decision to <see cref="LadderPolicy"/> (which is unit-tested
    /// on its own, so the monotonic rule cannot drift from the selector).
    /// </summary>
    /// <summary>
    /// D-158 (2026-12-01, operator ruling (c)): the rule for a beat that would OPEN the next scene.
    /// <para>
    /// (a) REFRACTORY: inside the window after HIS finish (the same recovery-derived clamp the finish renderer carries) no
    /// escalation beat may start a new encounter; the night plays an aftermath or an ordinary beat instead.
    /// </para>
    /// <para>
    /// (b) FLOOR: when the pair's last scene closed as <c>declared</c> while they stay together (her refusal, a beat's own
    /// stop point Ã¢â‚¬â€ not a separation), the new encounter may start at or above the deepest code that scene reached. Without
    /// it a scene could reopen at foreplay after sex (session b08d5e8d: 2a then 1a).
    /// </para>
    /// </summary>
    private static string? OpeningGate(
        Storylet storylet,
        SelectionRequest request,
        bool isFinish,
        string? constrainedInitiatorAgentId = null,
        string? constrainedPartnerAgentId = null)
    {
        // D-226 (2026-12-07, operator): "it does not have to start at 1, it can start at 5. It can start anywhere." The
        // first act of a new scene is whatever the state admits - a 2-budget quickie may open at a high rung, a 6/8 low.
        // The D-213 band-1 opening check is retired; the state's act gates and the budget pace the trend, not a counter.
        var scene = request.Scene;
        if (scene is null)
        {
            return null;
        }

        string? targetOtherId;
        if (constrainedInitiatorAgentId is not null
            && DramaRoles.IsOtherMan(storylet.Initiator?.Role))
        {
            targetOtherId = constrainedInitiatorAgentId;
        }
        else if (constrainedPartnerAgentId is not null)
        {
            targetOtherId = constrainedPartnerAgentId;
        }
        else
        {
            targetOtherId = OtherIdOf(request);
        }

        var wifeId = WifeIdOf(request);
        var pairTogether = PairIsTogether(request.Agents, wifeId, targetOtherId, scene);

        // D-508: the accepted-advance/contact gate is applied to the opening pre-scene and to physical contact in every
        // phase. A non-ladder contact beat whose intimacy-step lives in a check outcome (om.touch) reaches it through
        // the entry check below; non-contact beats keep their ordinary gates. The act's own target response remains
        // authoritative inside the gate.
        if (pairTogether
            && (scene.Phase is EncounterPhase.None || PhysicalContact.IsContact(storylet)))
        {
            var gateFailure = AcceptedAdvanceGate.Fail(
                request.State.AllFacts(),
                wifeId,
                targetOtherId,
                storylet);
            if (gateFailure is not null)
            {
                return gateFailure;
            }
        }

        decimal? refractoryBeats = null;
        string? refractoryOtherId = null;
        if (targetOtherId is not null && wifeId is not null)
        {
            if (SceneSelectionContext.NewestFinishOf(request.State.AllFacts(), wifeId, targetOtherId) is { } newestFinish)
            {
                var head = request.StepIndex - 1;
                var elapsed = head - newestFinish.StepIndex;
                if (elapsed < 0)
                {
                    elapsed = 0;
                }

                refractoryBeats = elapsed;
                refractoryOtherId = targetOtherId;
            }
        }
        else if (targetOtherId is null
            && scene.BeatsSinceHisFinish is { } sceneBeats
            && scene.FinishedOtherId is { } sceneOtherId)
        {
            refractoryBeats = sceneBeats;
            refractoryOtherId = sceneOtherId;
        }

        if (refractoryBeats is { } beats
            && refractoryOtherId is { } otherId
            && pairTogether)
        {
            var finishPolicy = request.FinishPolicy
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "EngineSettings.finish is required to evaluate the post-finish refractory window; there is no code default.");
            var recovery = request.State.AgentDimension(otherId, "sex.recovery");
            var window = FinishRefractory.BeatsOf(recovery, finishPolicy);
            if (beats < window)
            {
                return $"ladder:aftermath ({beats:0.#} beat(s) since his finish, refractory {window:0.#})";
            }
        }

        // RULING 2 (operator, 2026-12-06): "lower than last scene allowed." The D-158 opening floor is retired; the
        // refractory below still applies (his recovery is a state, not a ladder order).

        return null;
    }

    private static int CountOtherMen(IReadOnlyList<AgentRuntime> agents)
    {
        var count = 0;
        foreach (var agent in agents)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                count++;
            }
        }

        return count;
    }

    private static bool PairIsTogether(
        IReadOnlyList<AgentRuntime> agents,
        string? wifeId,
        string? targetOtherId,
        SceneSelectionContext scene)
    {
        if (wifeId is null || targetOtherId is null)
        {
            return scene.PairTogether;
        }

        AgentRuntime? wife = null;
        AgentRuntime? other = null;
        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, wifeId, StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (string.Equals(agent.AgentId, targetOtherId, StringComparison.Ordinal))
            {
                other = agent;
            }
        }

        if (wife is null || other is null)
        {
            return scene.PairTogether;
        }

        if (string.IsNullOrWhiteSpace(wife.LocationId) && string.IsNullOrWhiteSpace(other.LocationId))
        {
            return scene.PairTogether;
        }

        return !string.IsNullOrWhiteSpace(wife.LocationId)
            && string.Equals(wife.LocationId, other.LocationId, StringComparison.Ordinal);
    }

    private static string? LadderGate(StoryletEntry entry, SelectionRequest request)
        => LadderGateForInitiator(entry, request, constrainedInitiatorAgentId: null, constrainedPartnerAgentId: null);

    private static string? LadderGateForInitiator(
        StoryletEntry entry,
        SelectionRequest request,
        string? constrainedInitiatorAgentId,
        string? constrainedPartnerAgentId = null)
    {
        var storylet = entry.Payload;
        var isFinish = storylet.Tags.Contains("finish", StringComparer.Ordinal);
        // THE LADDER GATES ANY BEAT THAT WRITES A RUNG (2026-11-29, operator: "fling.first-time is not a sex act it is a
        // story fact"). Before this only the `ladder` tag was gated, so any other storylet whose effects wrote an
        // `intimacy-step` bypassed the monotonic rule Ã¢â‚¬â€ session b0655892 got `2b` twice in one scene, first from
        // `act.undress` and then from `fling.first-time`.
        var isLadder = storylet.Tags.Contains("ladder", StringComparer.Ordinal);
        if (!isLadder)
        {
            foreach (var effect in storylet.Effects)
            {
                if (effect.Contains("intimacy-step", StringComparison.Ordinal))
                {
                    isLadder = true;
                    break;
                }
            }
        }
        // D-508: contact written by a non-ladder storylet (om.touch) must reach the opening gate when no scene is open.
                // It is NOT made a ladder act: the monotonic rule below still belongs only to ladder/finish and storylets that
                // write their own rung.
                if (!isFinish && !isLadder)
        {
            return PhysicalContact.IsContact(storylet) && request.Scene is not { IsOpen: true }
                ? OpeningGate(storylet, request, isFinish: false, constrainedInitiatorAgentId, constrainedPartnerAgentId)
                : null;
        }

        // The rule is about a SCENE THAT IS OPEN: a fixture with no scene, or a context that is not open, has no encounter to be
        // monotonic inside, so the monotonic gate does not apply. D-158 (2026-12-01) adds the OPENING rule: a beat that would
        // start the next scene is checked against the encounter it just left (his refractory, and the code floor across a
        // declared close while the pair stay together).
        if (request.Scene is not { IsOpen: true })
        {
            return OpeningGate(storylet, request, isFinish, constrainedInitiatorAgentId, constrainedPartnerAgentId);
        }

        var facts = request.State.AllFacts();
        var sceneNumber = facts.Count(fact => string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal));

        // THE FINISH IS HIS ORGASM (2026-11-29, operator: "the finish is supposed to be the male orgasm and where he
        // cums"). The fact's `a` is the one who came Ã¢â‚¬â€ his finishes write `{a: other, b: wife, place: 'On Tits'}`, hers
        // write `{a: wife, b: other, type: 'clitoral'}` Ã¢â‚¬â€ so only a finish that names the man closes the ladder. Her peak
        // is a beat inside the encounter, not its end; before this, her `.her` finish closed the scene and the man's orgasm
        // became unreachable in it.
        var wifeId = WifeIdOf(request);
        if (request.Scene.Frame?.FinishPolicy == EncounterFinishPolicy.AllActiveMenMustFinish)
        {
            var closedByFinish = IsClosedByFinishForAllActiveMen(
                facts,
                request,
                sceneNumber,
                wifeId,
                constrainedInitiatorAgentId,
                constrainedPartnerAgentId);
            return LadderPolicy.Deny(closedByFinish);
        }

        var sceneFinished = facts.Any(fact =>
            string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
            && SceneOf(fact) is { } scope
            && scope == sceneNumber
            && IsHisFinishFact(fact, wifeId)
            // RULING A (2026-12-06): a prose orgasm recorded in-act is not the terminal finish; it must not close the
            // ladder or the encounter.
            && !FinishTerminal.IsInAct(fact));

        return LadderPolicy.Deny(sceneFinished);
    }

    private static bool IsClosedByFinishForAllActiveMen(
        IReadOnlyList<Fact> facts,
        SelectionRequest request,
        int sceneNumber,
        string? wifeId,
        string? constrainedInitiatorAgentId,
        string? constrainedPartnerAgentId = null)
    {
        var encounterId = request.Scene!.EncounterId;
        if (encounterId is null && request.Scene.Frame is not null)
        {
            encounterId = request.Scene.Frame.EncounterId;
        }

        var otherManIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in request.Agents)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                otherManIds.Add(agent.AgentId);
            }
        }

        var participatingMen = new HashSet<string>(StringComparer.Ordinal);
        var departedMen = new HashSet<string>(StringComparer.Ordinal);
        var finishedMen = new HashSet<string>(StringComparer.Ordinal);
        var anyHisFinish = false;

        foreach (var fact in facts)
        {
            if (!fact.Truth || !FactMatchesOpenEncounter(fact, encounterId, sceneNumber))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                foreach (var participantId in ActiveEncounterRegistry.ParticipantIds(fact))
                {
                    if (otherManIds.Contains(participantId))
                    {
                        participatingMen.Add(participantId);
                    }
                }
            }
            else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal))
            {
                if (fact.Args.TryGetValue("agent", out var rawJoined)
                    && rawJoined is string joinedId
                    && otherManIds.Contains(joinedId))
                {
                    participatingMen.Add(joinedId);
                    departedMen.Remove(joinedId);
                }
            }
            else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal))
            {
                if (fact.Args.TryGetValue("agent", out var rawLeft)
                    && rawLeft is string leftId
                    && otherManIds.Contains(leftId))
                {
                    departedMen.Add(leftId);
                }
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                && IsHisFinishFact(fact, wifeId)
                && !FinishTerminal.IsInAct(fact))
            {
                anyHisFinish = true;
                if (fact.Args.TryGetValue("a", out var rawFinisher)
                    && rawFinisher is string finisherId
                    && !string.IsNullOrWhiteSpace(finisherId))
                {
                    finishedMen.Add(finisherId);
                }
            }
        }

        participatingMen.ExceptWith(departedMen);
        if (participatingMen.Count == 0)
        {
            return anyHisFinish;
        }

        if (participatingMen.All(finishedMen.Contains))
        {
            return true;
        }

        if (constrainedInitiatorAgentId is not null
            && finishedMen.Contains(constrainedInitiatorAgentId))
        {
            return true;
        }

        return constrainedPartnerAgentId is not null
            && finishedMen.Contains(constrainedPartnerAgentId);
    }

    private static bool FactMatchesOpenEncounter(Fact fact, EncounterId? encounterId, int sceneNumber)
    {
        if (encounterId is not null
            && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEncounter)
            && rawEncounter is string factEncounterId)
        {
            return string.Equals(factEncounterId, encounterId.Value, StringComparison.Ordinal);
        }

        return SceneOf(fact) is { } scope && scope == sceneNumber;
    }


    private static int? SceneOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value)
            && decimal.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out var scene)
                ? (int)scene
                : null;

    /// <summary>The mutable working row behind <see cref="ThreadSelectionReport"/>, built before the pass mutates reports.</summary>
    private sealed class ThreadRow
    {
        public int Index { get; init; }
        public string StoryletId { get; init; } = string.Empty;
        public string? Kind { get; set; }
        public bool EligibleBefore { get; init; }
        public decimal SalienceBefore { get; init; }
        public string Decision { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public decimal? InterestMultiplier { get; set; }
    }
}
