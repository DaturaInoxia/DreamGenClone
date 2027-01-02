using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>One boundary event the pass wrote, so the commit log names it (ARCH-7's ordered steps).</summary>
public sealed record SceneEvent(string Kind, string Detail);

/// <summary>The inputs of one boundary pass (FINISH-SYSTEM-DESIGN A.1, decision 10).</summary>
/// <param name="StateFacts">The facts committed before this step (the guard's history).</param>
/// <param name="StepFacts">This step's facts — engine effects, accepted extraction facts and sightings.</param>
/// <param name="Locations">Every agent's location AFTER the step's presence stage (the "are they together" test).</param>
/// <param name="Moves">This step's presence moves (an arrival is a possible interruption).</param>
/// <param name="RoleBindings">The plan's role bindings, used to evaluate the pack's satiety predicate.</param>
/// <param name="SatietyExpression">The scenario's authored <c>sceneSatiety</c> CEL expression, or null.</param>
/// <param name="SatietyView">The post-effects state the satiety predicate reads, or null when unavailable.</param>
/// <param name="EndsEncounter">True when the committed outcome declares it ends the encounter.</param>
public sealed record SceneBoundaryRequest(
    IReadOnlyList<Fact> StateFacts,
    IReadOnlyList<Fact> StepFacts,
    IReadOnlyDictionary<string, string?> Locations,
    IReadOnlyList<MoveUpdate> Moves,
    IReadOnlyDictionary<string, string> RoleBindings,
    string? SatietyExpression,
    ICelState? SatietyView,
    bool EndsEncounter,
    int StepIndex,
    int ClockMinute,
    Func<string> NextFactId,
    /// <summary>
    /// The authored id of the place the beat happened in (the plan's recorded scene). Written into a scene-open as
    /// <c>loc</c> (2026-11-21): a confession is grounded in where the encounter actually happened, and the committed
    /// scene is the record of it.
    /// </summary>
    string? SceneLocationId = null,
    /// <summary>
    /// D-242 (2026-12-08): the authored place of this beat, so the boundary can read its D-239 room graph. Null on a
    /// caller that does not assemble one (a fixture, a legacy path): the room-graph interruption is then a no-op.
    /// </summary>
    LocationDefinition? ScenePlace = null,
    /// <summary>
    /// D-242: every agent's authored role (wife/other/husband/guest/host), so a presence move can be resolved to a
    /// vantage the room graph knows. Null for a fixture: the room-graph interruption is then a no-op.
    /// </summary>
    IReadOnlyDictionary<string, string>? AgentRoles = null,
    /// <summary>
    /// D-379/D-379B: the encounter frame the opening beat resolved (the plan's own), written as the sibling
    /// <c>encounter-frame</c> fact when THIS pass opens the scene — stamped with the scene number this pass records, so
    /// the frame's identity is the boundary's truth and never a plan-time prediction. Null on a beat that resolved no
    /// frame (a world beat never mints a budget) and on fixtures: the open then writes no frame.
    /// </summary>
    EncounterFrame? PendingFrame = null,
    /// <summary>
    /// D-379 S2: the private relocation policy the committed beat declares, and whether THIS step's own placement
    /// recorded it as applied. A beat that declares a private policy and actually moved the pair is THE route: the
    /// boundary appends the successor <c>encounter-frame</c> (destination, current place, completion step) beside the
    /// open scene it happened in. A refused, suppressed or non-private movement carries false and writes nothing;
    /// a caller that does not assemble the pair's plan (a fixture) leaves both null/false.
    /// </summary>
    string? RouteRelocation = null,
    bool RouteApplied = false,
    /// <summary>
    /// D-437 (§0 ruling 5): the per-actor speech modes the opening beat drew (the plan's own), written as the sibling
    /// <c>speech-mode</c> facts when THIS pass opens the scene — one fact per actor, stamped with the scene number this
    /// pass records, exactly like the frame. Null on a beat that resolved no modes and on fixtures: the open then
    /// writes no mode.
    /// </summary>
    IReadOnlyList<SpeechMode>? PendingSpeechModes = null,
    /// <summary>
    /// A frame already resolved from configured policy for each encounter whose membership changes in this step.
    /// The boundary owns identity and revision stamping; it never invents or copies policy values.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<EncounterFrame>>? MaterialChangeFrames = null,
    /// <summary>The selected v2 encounter id; null only for an explicitly compatible v1 plan.</summary>
    EncounterId? EncounterId = null,
    IReadOnlyDictionary<string, AgentRuntime>? AgentRuntimes = null,
    int? MaxOtherMen = null,
    EncounterPolicyContext? PolicyContext = null,
    StoryletEntry? Storylet = null);

/// <summary>
/// The result of one boundary pass: the step's facts with every scene-scoped fact STAMPED, the boundary facts this pass
/// wrote, and the events for the commit log.
/// </summary>
public sealed record SceneBoundaryResult(
    IReadOnlyList<Fact> StepFacts,
    IReadOnlyList<Fact> NewFacts,
    IReadOnlyList<SceneEvent> Events);

/// <summary>
/// FINISH-SYSTEM-DESIGN A.1 / decision 10, S1b: the derived scene boundary. One idempotent writer that runs at the commit
/// stage, after the step's effects and before the facts are journaled. It records identity; it never gates (decision 14).
/// <para>
/// <b>Open.</b> The first opening <c>intimacy-step</c> for a pair, when no scene is open for that pair, opens one.
/// Slice 1 (2026-12-18): 1a gaze and 1b hand-brush still play, but they do not open the encounter.
/// <c>scene-open(a, b, scene = count(fact('scene-open')) + 1)</c> — a SINGLE GLOBAL ordinal, so the new fact's <c>scene</c>
/// equals <c>world.scene.number</c> immediately after the write, and per-scene counting is
/// <c>count(fact('finish', {a: wife, scene: n}))</c>. A <c>finish</c> opens one too when no scene is open for the pair,
/// so a finish is always inside the scene it caused even when no <c>intimacy-step</c> preceded it (a separation closed
/// the previous scene and the pair reunited with only a move: the measured <c>finish-outside-scene</c> gap of
/// 2026-11-20, where the session-scoped act evidence still admitted the finish). The pair-scoped guard is the fact store,
/// not a flag: open only when <c>count(open for pair) == count(close for pair)</c>, close only when
/// <c>count(open for pair) == count(close for pair) + 1</c>. A retried step commits nothing on the failed attempt, so the
/// retry opens exactly once; a session-wide flag would let pair A suppress pair B (A.1).
/// </para>
/// <para>
/// A finish's own open does not require the post-step locations to still agree: the finish IS the proof the pair were
/// together in that beat, and a move in the same beat may separate them afterwards. Requiring <c>together</c> there
/// would leave a finish stamped <c>0</c> in exactly the case this trigger exists to close.
/// </para>
/// <para>
/// <b>Close.</b> Four event/state triggers, never the clock: separation (the pair are no longer together), satiety (the
/// pack-authored predicate, her terms until S4), an interruption (<c>discovered</c>, or a PUBLIC <c>near-discovery</c>
/// that records <c>how: 'saw'</c> — being looked at on the shared page ends it, being heard does not: S4's path
/// (vi)/(vii) rule; a Covert/Private watcher near-discovery is risk/knowledge, never the pair's scene end (D-553)),
/// and a beat whose committed outcome declares <see cref="StoryletOutcome.EndsEncounter"/>.
/// </para>
/// <para>
/// <b>Stamp.</b> Every scene-scoped fact of the step carries the scene it happened in — <c>finish</c>, <c>intimacy-step</c>,
/// <c>position-change</c>, <c>boundary-asserted</c> and <c>advance-refused</c> (the two refusals are stamped because the
/// finish gate reads them scene-scoped, decision 24). A fact committed while no scene is open for its pair carries
/// <c>0</c>: a refusal before the first encounter is not "this scene", and a fact whose arguments name no pair cannot be
/// scene-stamped at all. A well-formed <c>finish</c> never carries <c>0</c> — it opens the scene it caused — so the
/// analyser's <c>finish-outside-scene</c> deviation can no longer be produced silently by this writer.
/// A step that both opens and finishes opens FIRST, so the finish carries the new number (A.1's normative order).
/// </para>
/// <para>
/// <b>Occasion.</b> One <c>climax-event</c> per step that committed one or more finishes (decision 6): the per-finisher
/// <c>finish</c> facts are the events, the wrapper is the occasion an arc counts once. <c>a</c> is the wife when she is a
/// participant.
/// </para>
/// Pure: the fact list and the locations are everything; no clock read decides anything, no randomness, no I/O.
/// </summary>
public static class SceneBoundary
{
    public const string OpenFactType = "scene-open";

    /// <summary>
    /// D-589 (operator, 2026-12-27): the fact a ROUTE beat commits to open the encounter. ``brief.slip-away`` writes
    /// ``slipped-away`` and opens a PRIVATE encounter; ``cover.pair.take`` writes ``cover`` and opens a PUBLIC + COVERED
    /// one. An act never opens - the acts before the route are pre-encounter beats, the acts after it are inside.
    /// </summary>
    public const string RouteOpenerFactType = "slipped-away";

    public const string CloseFactType = "scene-close";

    public const string FinishFactType = "finish";

    public const string IntimacyStepFactType = "intimacy-step";

    public const string PositionChangeFactType = "position-change";

    public const string BoundaryAssertedFactType = "boundary-asserted";

    public const string AdvanceRefusedFactType = "advance-refused";

    public const string DiscoveredFactType = "discovered";

    public const string NearDiscoveryFactType = "near-discovery";

    public const string ClimaxEventFactType = "climax-event";

    /// <summary>
    /// GROUP SCENES (2026-11-23): the engine-written fact that says who was in the room for a three-principal beat. It is
    /// also the boundary's GROUP OPEN trigger: one <c>group-scene</c> fact opens ONE encounter for the whole group
    /// (a <c>scene-open</c> whose third participant is the group's remaining member), instead of one encounter per pair.
    /// </summary>
    public const string GroupFactType = "group-scene";

    /// <summary>The scene number a fact carries when the pair has no open scene: never silently counted into a scene.</summary>
    public const decimal NoScene = 0m;

    /// <summary>The four close reasons (A.1's table). There is deliberately no time-based reason.</summary>
    public const string SeparationReason = "separation";

    public const string SatietyReason = "satiety";

    public const string InterruptionReason = "interruption";

    public const string DeclaredReason = "declared";

    /// <summary>
    /// The scene a pair is in, read from committed facts only (S2's brief needs the identity and the beats already spent,
    /// and this is the one reader of both). <see cref="BeatsInScene"/> counts the committed beats from the opening beat to
    /// <c>headStepIndex</c> inclusive, i.e. the beat that opened the scene is beat 1. <see cref="ActBeatsInScene"/> counts
    /// only the pair's <c>intimacy-step</c> beats: the encounter's act budget and cadence count ACTS, not the world/frame
    /// texture beats that share the scene (D-245, 2026-12-08).
    /// </summary>
    public sealed record PairSceneState(
        bool IsOpen,
        int SceneNumber,
        int OpenedAtStepIndex,
        int BeatsInScene,
        int ActBeatsInScene = 0,
        EncounterId? EncounterId = null);

    /// <summary>The pair's scene state at <paramref name="headStepIndex"/> (the last committed step), from the facts.</summary>
    public static PairSceneState PairState(
        IReadOnlyList<Fact> facts,
        string a,
        string b,
        int headStepIndex)
    {
        ArgumentNullException.ThrowIfNull(facts);
        RequireV2Lifecycle(facts, headStepIndex);
        return DurablePairState(facts, a, b, headStepIndex);
    }

    public static void RequireV2Lifecycle(IReadOnlyList<Fact> facts, int headStepIndex)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var boundaries = facts.Where(fact => fact.StepIndex <= headStepIndex
            && (fact.FactTypeId is OpenFactType or CloseFactType or EncounterFrame.FactType
                    or ActiveEncounterRegistry.JoinedFactType or ActiveEncounterRegistry.LeftFactType or FinishFactType
                // D-590: an act carries the encounter id only when it is INSIDE the encounter. The boundary stamps every
                // scene-scoped fact with `scene`, using 0 for "no scene open", so the test is a NON-ZERO scene (or an
                // explicit encounter arg): an act before the route beat belongs to no encounter.
                || (fact.FactTypeId == IntimacyStepFactType
                    && (fact.Args.TryGetValue("scene", out var sceneValue)
                        && sceneValue is decimal sceneNumber && sceneNumber > 0m
                        || fact.Args.ContainsKey(EncounterFrame.Args.Encounter)))));
        foreach (var fact in boundaries)
        {
            if (!fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var raw)
                || raw is not string id || string.IsNullOrWhiteSpace(id))
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"V2 lifecycle fact '{fact.FactId}' (type '{fact.FactTypeId}', step {fact.StepIndex}) "
                    + "requires a durable encounter id.");
            _ = EncounterId.Parse(id);
        }
    }

    /// <summary>Read-only compatibility projection through the requested head for journals without durable encounter lifecycle identities.</summary>
    public static PairSceneState LegacyPairState(IReadOnlyList<Fact> facts, string a, string b, int headStepIndex)
    {
        var committed = facts.Where(fact => fact.StepIndex <= headStepIndex).ToList();
        var opens = 0;
        var closes = 0;
        var scene = 0;
        var openedAt = 0;
        var totalOpens = 0;
        EncounterId? encounterId = null;
        foreach (var fact in committed)
        {
            if (!string.Equals(fact.FactTypeId, OpenFactType, StringComparison.Ordinal)
                && !string.Equals(fact.FactTypeId, CloseFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!Covers(fact, a, b))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, OpenFactType, StringComparison.Ordinal))
            {
                totalOpens++;
                opens++;
                scene = (int)SceneOf(fact);
                openedAt = fact.StepIndex;
                encounterId = fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawId)
                    && rawId is string id
                    ? EncounterId.Parse(id)
                    : null;
            }
            else
            {
                closes++;
                openedAt = 0;
                encounterId = null;
            }
        }

        // The scene NUMBER is the global open count (the boundary's identity), not this pair's local ordinal.
        var isOpen = opens > closes;
        var beats = 0;
        var actBeats = 0;
        var openScene = totalOpens;
        var openedAtStep = 0;
        if (isOpen && openedAt > 0)
        {
            beats = headStepIndex - openedAt + 1;
            if (beats < 1)
            {
                beats = 1;
            }

            // D-245: the encounter's act budget counts the pair's intimacy-step beats, not every committed beat. A world
            // frame or an observer beat in the same scene must not spend the act budget (session 2f921cd8 steps 7-8: the
            // last-guest frame used the second act beat and the observer watch took the beat the pair's act had lost).
            // 2026-12-13: count DISTINCT ACT-PRODUCING STEPS, not every rung fact in the step. One planned act can carry
            // an authored engine rung and (before extraction filtering) a prose-read rival; that must not spend two budget
            // units (session 093d0854 and 52e13422). The selector's ActsLandedInKind uses the same unit.
            if (encounterId is not null)
            {
                actBeats = EncounterBudgetAccountant.ActsLanded(committed, encounterId);
            }
            else
            {
                var scopedActs = new List<Fact>();
                foreach (var fact in committed)
                {
                    if (string.Equals(fact.FactTypeId, IntimacyStepFactType, StringComparison.Ordinal)
                        && fact.Truth
                        && fact.StepIndex >= openedAt
                        && Covers(fact, a, b))
                    {
                        scopedActs.Add(fact);
                    }
                }

                actBeats = EncounterBudgetAccountant.SumDistinctStepCosts(
                    scopedActs,
                    $"legacy scene {scene.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            }

            openScene = scene;
            openedAtStep = openedAt;
        }

        return new PairSceneState(isOpen, openScene, openedAtStep, beats, actBeats, encounterId);
    }

    private static PairSceneState DurablePairState(IReadOnlyList<Fact> facts, string a, string b, int head)
    {
        var committed = facts.Where(fact => fact.StepIndex <= head).ToList();
        var pairs = new Dictionary<string, PairScene>(StringComparer.Ordinal);
        var groups = new Dictionary<string, PairScene>(StringComparer.Ordinal);
        var total = 0;
        foreach (var fact in committed)
        {
            if (ReadEncounterId(fact) is not null)
                Count(fact, pairs, groups, ref total);
        }

        var histories = pairs.Values.Concat(groups.Values)
            .Where(scene => scene.ParticipantsEver.Contains(a, StringComparer.Ordinal)
                && scene.ParticipantsEver.Contains(b, StringComparer.Ordinal))
            .Select(scene => (Scene: scene, Opening: committed.Single(fact =>
                fact.FactTypeId == OpenFactType && ReadEncounterId(fact) == scene.EncounterId)))
            .OrderByDescending(item => item.Opening.StepIndex)
            .ThenByDescending(item => SceneOf(item.Opening)).ToList();
        if (histories.Count == 0)
            return new PairSceneState(false, 0, 0, 0);

        var latest = histories[0];
        var number = checked((int)SceneOf(latest.Opening));
        if (!latest.Scene.IsOpen || !latest.Scene.Contains(a) || !latest.Scene.Contains(b))
            return new PairSceneState(false, number, 0, 0);

        var openedAt = latest.Opening.StepIndex;
        if (latest.Scene.EncounterId is not { } encounterId)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open durable scene {number} has no durable encounter id.");
        }

        var acts = EncounterBudgetAccountant.ActsLanded(committed, encounterId);
        return new PairSceneState(true, number, openedAt, head - openedAt + 1, acts, encounterId);
    }

    /// <summary>The fact types stamped with the scene in force when they commit.</summary>
    public static readonly IReadOnlySet<string> SceneScopedFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        FinishFactType,
        IntimacyStepFactType,
        PositionChangeFactType,
        BoundaryAssertedFactType,
        AdvanceRefusedFactType,
        // COHESION STAGE 1: the thread facts are scene-scoped — a thread belongs to the scene it was started or
        // continued in, and the stamp is what lets the reader end it when that scene closes.
        SceneThread.StartFactType,
        SceneThread.ContinueFactType,
        SceneThread.ResolveFactType,
        // GROUP SCENES (2026-11-23): the engine's "who was in the room" record carries the encounter it belongs to, so a
        // replay can tell a group beat of scene 4 from one of scene 7 without re-deriving the room.
        GroupFactType,
        ActiveEncounterRegistry.JoinedFactType,
        ActiveEncounterRegistry.LeftFactType,
        "cover",
        // THE CHEATING GRADIENT (2026-11-23): the per-act record and her self-justification belong to the encounter they
        // happened in, so "what she did in this scene" is a scene-scoped read like every other act fact.
        "betrayal-act",
        "self-justified",
        // D-142 (spec v2 §9): the act record belongs to the encounter it happened in. The stamp is what makes "is the act
        // still open in THIS scene" a scene-scoped read instead of a history of every act of the night, and it is what
        // gives the record the same scene number the intimacy-step it describes carries.
        ActContinuity.InProgressFactType,
        ActContinuity.ClosedFactType,
    };

    public static SceneBoundaryResult Apply(SceneBoundaryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.StateFacts);
        ArgumentNullException.ThrowIfNull(request.StepFacts);
        ArgumentNullException.ThrowIfNull(request.Locations);
        ArgumentNullException.ThrowIfNull(request.Moves);
        ArgumentNullException.ThrowIfNull(request.RoleBindings);
        ArgumentNullException.ThrowIfNull(request.NextFactId);
        ValidateRouteRequest(request);

        var pairs = new Dictionary<string, PairScene>(StringComparer.Ordinal);
        var groups = new Dictionary<string, PairScene>(StringComparer.Ordinal);
        var totalOpens = 0;

        // The guard and the current scene number are read from the facts committed BEFORE this step. The step's own facts
        // are never boundary facts, so counting them would be a re-commit artefact, not history.
        foreach (var fact in request.StateFacts)
        {
            Count(fact, pairs, groups, ref totalOpens);
        }

        if (request.PolicyContext is not null)
        {
            foreach (var fact in request.StepFacts)
            {
                if (fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType)
                {
                    Count(fact, pairs, groups, ref totalOpens);
                }
            }
        }

        var newFacts = new List<Fact>();
        var events = new List<SceneEvent>();

        // GROUP SCENES (2026-11-23): the encounter cover of a three-principal beat. The group's facts are stamped with
        // the scene in force for its PRIMARY pair (the wife and the first other participant) and no pair inside the group
        // opens a second scene, so one group encounter is one scene number. The cover is re-declared by every group beat
        // (the engine writes a `group-scene` fact per group beat), which is what makes it a per-beat reading of a room
        // rather than a mutable flag.
        var cover = new SortedDictionary<string, decimal>(StringComparer.Ordinal);

        // --- ORDER (normative, and the reason a rendered finish carried scene 0 before it was fixed). A beat's facts
        // belong to the scene they happened IN:
        //   1. open — a step that opens a scene writes the open FIRST, so its own facts carry the NEW number;
        //   2. stamp — with the scene in force for the pair (the new one if it opened, the one it walked into otherwise);
        //   3. close — the trigger ends the scene AFTER the step's facts have been stamped with it. A finish in the same
        //      step as the separation that ends the encounter therefore carries the scene it happened in, not 0.
        // The previous order (close → open → stamp) put a same-step finish outside every scene, which the analyser
        // correctly reported as a `finish-outside-scene` deviation on two beats of the 2026-11-20 render. ---

        // --- Stage 1a: GROUP OPENERS (group scenes). One `group-scene` fact opens ONE encounter for the whole group when
        //     its primary pair has no scene open. When the primary pair's encounter is already open the group JOINS it:
        //     no new scene is written, and the group's pairs are stamped with that scene. Either way the scene number is
        //     one per encounter, not one per pair. ---
        foreach (var fact in request.StepFacts)
        {
            if (!string.Equals(fact.FactTypeId, GroupFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var participants = Participants(fact);
            if (participants.Count < 3 || !AllTogether(request.Locations, participants))
            {
                continue;
            }

            // A group fact alone does not start an encounter: the scene boundary opens on the ROUTE beat, exactly as the
            // pair rule does (D-590; amended by D-628). The step must also carry a route fact or a finish naming two of
            // the group's participants, so a group beat that merely gathers the three (a wife bringing the second man
            // into the room) records who was present without inventing an encounter.
            if (!HasGroupIntimacy(request.StepFacts, participants))
            {
                continue;
            }

            var primary = (participants[0], participants[1]);
            var existing = FindPairScene(pairs, groups, primary.Item1, primary.Item2);
            decimal scene;
            if (existing is { IsOpen: true })
            {
                scene = existing.Scene;
            }
            else
            {
                var number = totalOpens + 1;
                scene = number;
                var third = new List<string>();
                for (var index = 2; index < participants.Count; index++)
                {
                    third.Add(participants[index]);
                }

                var group = new PairScene(ParticipantsKey(participants), participants[0], participants[1], third)
                {
                    Opens = 1,
                    Scene = scene,
                    EncounterId = EncounterIdForOpening(request, scene),
                };
                groups[group.Key] = group;
                newFacts.Add(BoundaryFact(
                    request,
                    OpenFactType,
                    participants[0],
                    participants[1],
                    scene,
                    reason: null,
                    locationId: request.SceneLocationId,
                    third: third,
                    encounterId: group.EncounterId));
                if (request.PendingFrame is { } groupFrame)
                {
                    newFacts.Add(FrameFact(request, OpeningFrame(request, groupFrame), scene, group.EncounterId,
                        materialChangeSeq: 0));
                }
                newFacts.AddRange(SpeechModeFacts(request, scene, group.EncounterId));
                totalOpens = number;
                events.Add(new SceneEvent(OpenFactType, $"{group.Key}:{scene}:group"));
            }

            for (var first = 0; first < participants.Count; first++)
            {
                for (var second = first + 1; second < participants.Count; second++)
                {
                    cover[PairKey(participants[first], participants[second])] = scene;
                }
            }
        }

        // --- Stage 1: openers. D-589 (operator, 2026-12-27: "act.touch.clothed.other does not start the encounter, a
        //     brief.slip-away or take-cover does"): the ROUTE beat opens the scene, never an act. The openers are the
        //     route facts the starter beats commit - `slipped-away` (brief.slip-away, which opens a PRIVATE encounter)
        //     and `cover` (cover.pair.take, which opens a PUBLIC + COVERED encounter) - plus a finish, which proves the
        //     pair were together within the beat. An intimacy-step no longer opens: the acts before the route are
        //     pre-encounter beats in the room, and the acts after it are inside the encounter (session b1f653e0 step 6
        //     had an act open the encounter and the route beat merely re-frame it). Each opener is a fact the step
        //     committed, so the same pair-scoped count guard makes it idempotent. A pair already covered by a group's
        //     encounter opens nothing. ---
        var openedThisStep = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in request.StepFacts)
        {
            var isFinish = string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal);
            var isPrivateCommitment = string.Equals(fact.FactTypeId, "private-room-committed", StringComparison.Ordinal);
            var isWillingSlip = string.Equals(fact.FactTypeId, RouteOpenerFactType, StringComparison.Ordinal)
                && IsWillingSlipFact(fact);
            var isActOpener = string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && TryPair(fact, out var wifeId, out var otherId)
                && HasActiveIndependentRoutePosition(
                    request.StateFacts.Concat(request.StepFacts).ToList(),
                    wifeId,
                    otherId);
            if (!isFinish
                && !isPrivateCommitment
                && !isWillingSlip
                && !isActOpener)
            {
                continue;
            }

            if (!TryPair(fact, out var a, out var b))
            {
                continue;
            }

            var key = PairKey(a, b);
            if (cover.ContainsKey(key))
            {
                continue;
            }

            // A pair inside an OPEN GROUP encounter (this step's or an earlier step's) opens nothing: the group is one
            // scene, and a later pair-only beat inside it (a finish with one of the men) must not start a second one.
            if (FindPairScene(pairs, groups, a, b) is { IsOpen: true })
            {
                continue;
            }

            if (!pairs.TryGetValue(key, out var pair))
            {
                // A pair with no boundary history has no entry yet: it is closed/open-count zero, i.e. no scene open.
                pair = new PairScene(key, a, b);
                pairs[key] = pair;
            }

            // An act is only meaningful for a pair the step staged together; a finish proves they were together within the
            // beat, so it opens even when a same-beat move leaves them in different rooms afterwards.
            if (pair.IsOpen || openedThisStep.Contains(key) || (!isFinish && !Together(request.Locations, a, b)))
            {
                continue;
            }

            var scene = totalOpens + 1;
            var encounterId = EncounterIdForOpening(request, scene);
            var third = OpeningThirdParticipants(request, a, b);
            newFacts.Add(BoundaryFact(
                request,
                OpenFactType,
                a,
                b,
                scene,
                reason: null,
                locationId: request.SceneLocationId,
                encounterId: encounterId,
                third: third));
            if (request.PendingFrame is { } pendingFrame)
            {
                newFacts.Add(FrameFact(request, OpeningFrame(request, pendingFrame), scene, encounterId,
                    materialChangeSeq: 0));
            }
            newFacts.AddRange(SpeechModeFacts(request, scene, encounterId));
            totalOpens = scene;
            if (third.Count > 0)
            {
                var participants = new[] { a, b }.Concat(third).ToList();
                var group = new PairScene(ParticipantsKey(participants), a, b, third)
                {
                    Opens = 1,
                    Scene = scene,
                    EncounterId = encounterId,
                };
                groups[group.Key] = group;
                openedThisStep.Add(group.Key);
            }
            else
            {
                pair.Opens++;
                pair.Scene = scene;
                pair.EncounterId = encounterId;
                pair.ParticipantsEver = [a, b];
            }
            openedThisStep.Add(key);
            events.Add(new SceneEvent(OpenFactType, $"{key}:{scene}"));
        }

        // --- Stage 2: stamp every scene-scoped fact with the scene in force for ITS pair (0 when none is open). ---
        var stamped = new List<Fact>(request.StepFacts.Count);
        foreach (var fact in request.StepFacts)
        {
            if (!SceneScopedFactTypes.Contains(fact.FactTypeId) || !TryPair(fact, out var a, out var b))
            {
                stamped.Add(fact);
                continue;
            }

            var key = PairKey(a, b);
            decimal scene;
            if (cover.TryGetValue(key, out var covered))
            {
                scene = covered;
            }
            else
            {
                scene = FindPairScene(pairs, groups, a, b) is { IsOpen: true } open ? open.Scene : NoScene;
            }

            var encounter = FindPairScene(pairs, groups, a, b) is { IsOpen: true } openScene
                ? openScene.EncounterId
                : null;
            int? budgetCost = null;
            if (scene > NoScene
                && request.Storylet is { Payload.ParticipantSpec: not null } storylet
                && string.Equals(fact.FactTypeId, IntimacyStepFactType, StringComparison.Ordinal)
                && string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
            {
                budgetCost = EncounterBudgetAccountant.CostOf(storylet);
            }

            stamped.Add(Stamp(fact, scene, encounter, budgetCost));
            events.Add(new SceneEvent(
                "scene-stamp",
                $"{fact.FactTypeId}:{fact.FactId}:{scene.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
        }

        if (request.PolicyContext is not null)
        {
            foreach (var fact in stamped)
            {
                if (fact.FactTypeId == ActiveEncounterRegistry.LeftFactType)
                {
                    Count(fact, pairs, groups, ref totalOpens);
                }
            }
        }

        // --- Stage 3: closers. A close requires an open (the pair-scoped alternation invariant), and it is counted AFTER
        //     the step's facts are stamped, so the facts of this step belong to the scene it closes. The groups close
        //     first: a group encounter is one scene, so its pairs must not be closed by the pair loop underneath it. ---
        var releasedCoverGroups = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups.Values)
        {
            if (!group.IsOpen)
            {
                continue;
            }

            var reason = GroupCloseReason(group, request with { StepFacts = stamped });
            if (reason is null)
            {
                continue;
            }

            var groupParticipants = ClosingParticipants(request, stamped, newFacts, group);
            newFacts.Add(BoundaryFact(
                request,
                CloseFactType,
                groupParticipants[0],
                groupParticipants[1],
                group.Scene,
                reason,
                third: groupParticipants.Skip(2).ToList(),
                encounterId: group.EncounterId));
            for (var first = 0; first < groupParticipants.Count; first++)
            {
                for (var second = first + 1; second < groupParticipants.Count; second++)
                {
                    if (SceneClosedActClose(
                        request with { StepFacts = stamped },
                        groupParticipants[first],
                        groupParticipants[second],
                        group.Scene,
                        reason,
                        group.EncounterId) is { } groupClose)
                    {
                        newFacts.Add(groupClose);
                    }
                }
            }

            ReleaseEncounterCovers(
                request,
                stamped,
                newFacts,
                releasedCoverGroups,
                groupParticipants,
                group.Scene,
                group.EncounterId);

            group.Closes++;
            events.Add(new SceneEvent(
                CloseFactType,
                $"{group.Key}:{group.Scene}:{reason}:group"));
        }

        foreach (var pair in pairs.Values)
        {
            if (!pair.IsOpen)
            {
                continue;
            }

            var reason = CloseReason(pair, request with { StepFacts = stamped }, openedThisStep.Contains(pair.Key));
            if (reason is null)
            {
                continue;
            }

            var pairParticipants = ClosingParticipants(request, stamped, newFacts, pair);
            newFacts.Add(BoundaryFact(
                request,
                CloseFactType,
                pairParticipants[0],
                pairParticipants[1],
                pair.Scene,
                reason,
                third: pairParticipants.Skip(2).ToList(),
                encounterId: pair.EncounterId));
            for (var first = 0; first < pairParticipants.Count; first++)
            {
                for (var second = first + 1; second < pairParticipants.Count; second++)
                {
                    if (SceneClosedActClose(request with { StepFacts = stamped }, pairParticipants[first],
                        pairParticipants[second], pair.Scene, reason, pair.EncounterId) is { } pairClose)
                        newFacts.Add(pairClose);
                }
            }

            ReleaseEncounterCovers(
                request,
                stamped,
                newFacts,
                releasedCoverGroups,
                pairParticipants,
                pair.Scene,
                pair.EncounterId);

            pair.Closes++;
            events.Add(new SceneEvent(
                CloseFactType,
                $"{pair.Key}:{pair.Scene}:{reason}"));
        }

        // --- Stage 3b: the committed route's successor frame (D-379 S2). A beat whose own private relocation policy
        //     actually fired IS the route: the pair moved through the beat's declared movement, and the successor
        //     `encounter-frame` records it — the route destination, the current place, the completion step. Every
        //     policy field is copied from the latest frame of the scene the route happened in, so a route never
        //     re-resolves a policy, and the open scene carries the routed place for every later reader. The write is
        //     placed AFTER the closers so a scene this pass ends (separation, satiety, interruption) takes no route:
        //     a frame whose encounter is over has nothing left to route. ---
        var routeWifeBeforeApply = request.RoleBindings.TryGetValue(DramaRoles.Wife, out var releaseWifeId)
            ? releaseWifeId
            : null;
        var routeOtherBeforeApply = DramaRoles.OtherBinding(request.RoleBindings)?.Value;
        var routePairBeforeApply = routeWifeBeforeApply is not null && routeOtherBeforeApply is not null
            ? FindPairScene(pairs, groups, routeWifeBeforeApply, routeOtherBeforeApply)
            : null;
        var storyletRelocatesPrivate = (request.Storylet is not null
                && StoryletRelocations.IsPrivatePolicy(request.Storylet.Payload.Relocation))
            || StoryletRelocations.IsPrivatePolicy(request.RouteRelocation);
        var talkSlipBeforeApply = request.StepFacts.Any(fact =>
            string.Equals(fact.FactTypeId, RouteOpenerFactType, StringComparison.Ordinal)
            && fact.Args.TryGetValue("how", out var how)
            && how is string howText
            && string.Equals(howText, "talk", StringComparison.Ordinal));
        var pairMovedOnStep = request.RouteApplied
            || talkSlipBeforeApply
            || request.Moves.Any(move =>
                string.Equals(move.AgentId, routeWifeBeforeApply, StringComparison.Ordinal)
                || string.Equals(move.AgentId, routeOtherBeforeApply, StringComparison.Ordinal));
        if (routeWifeBeforeApply is not null
            && routeOtherBeforeApply is not null
            && (storyletRelocatesPrivate || talkSlipBeforeApply)
            && pairMovedOnStep)
        {
            decimal releaseScene = 0m;
            EncounterId? releaseEncounterId = null;
            if (routePairBeforeApply is not null)
            {
                releaseScene = routePairBeforeApply.Scene;
                releaseEncounterId = routePairBeforeApply.EncounterId;
            }

            ReleaseFacadeCoverOnRoute(
                request,
                stamped,
                newFacts,
                routeWifeBeforeApply,
                routeOtherBeforeApply,
                releaseScene,
                releaseEncounterId);
        }

        if (request.RouteApplied)
        {
            if (request.PolicyContext is null)
            {
                if (request.RouteRelocation is null
                    || !StoryletRelocations.IsPrivatePolicy(request.RouteRelocation))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step {request.StepIndex}: the plan declares a committed route with relocation "
                        + $"'{request.RouteRelocation ?? "(absent)"}', which is not a private policy. A route is a "
                        + "private-policy beat; no successor frame is invented for anything else.");
                }

                if (string.IsNullOrWhiteSpace(request.SceneLocationId))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step {request.StepIndex}: the committed route '{request.RouteRelocation}' recorded no scene "
                        + "location, so there is no destination to journal. No successor frame is invented.");
                }
            }

            var routeWife = request.RoleBindings.TryGetValue(DramaRoles.Wife, out var routeWifeId) ? routeWifeId : null;
            var routeOther = DramaRoles.OtherBinding(request.RoleBindings)?.Value;
            var routePair = routeWife is not null && routeOther is not null
                ? FindPairScene(pairs, groups, routeWife, routeOther)
                : null;
            if (routePair is { IsOpen: true } && !openedThisStep.Contains(routePair.Key))
            {
                if (request.PolicyContext is null)
                {
                    var frame = routePair.EncounterId is { } routeEncounterId
                        ? EncounterFrame.LatestFor(request.StateFacts, routeEncounterId)
                        : EncounterFrame.LatestFor(request.StateFacts, (int)routePair.Scene);
                    if (frame is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-003",
                            $"Scene {routePair.Scene} (pair '{routePair.Key}') is open with no 'encounter-frame' fact, so "
                            + $"the committed route '{request.RouteRelocation}' has no policy to succeed. An open "
                            + "encounter carries the frame its opening beat resolved; no route frame is invented.");
                    }
                    newFacts.Add(FrameFact(
                        request,
                        frame.Routed(request.SceneLocationId!, request.StepIndex),
                        routePair.Scene,
                        routePair.EncounterId,
                        routePair.EncounterId is null
                            ? null
                            : checked((frame.MaterialChangeSeq
                                ?? throw new DramaConfigurationException(
                                    "DRAMA-CFG-003",
                                    $"Encounter frame for '{routePair.EncounterId.Value}' has no "
                                    + $"{EncounterFrame.Args.MaterialChangeSeq}."))
                                + 1)));
                    events.Add(new SceneEvent(
                        EncounterFrame.FactType,
                        $"{routePair.Key}:{routePair.Scene}:route:{request.SceneLocationId}"));
                }
            }
        }

        if (request.PolicyContext is { } policyContext)
            AppendPolicySuccessorFrames(request, policyContext, stamped, newFacts, events);
        else
            AppendMembershipSuccessorFrames(request, stamped, newFacts, events);

        AppendJoinerSpeechModes(request, stamped, newFacts, events);

        // --- Stage 4: the occasion wrapper (decision 6). One climax-event per step that committed finishes. ---
        var occasion = Occasion(stamped, request, events);
        if (occasion is not null)
        {
            newFacts.Add(occasion);
        }

        var result = new SceneBoundaryResult(stamped, newFacts, events);
        var committedV2LifecycleFacts = result.StepFacts
            .Concat(result.NewFacts)
            .Where(fact =>
                string.Equals(fact.FactTypeId, OpenFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, CloseFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal))
            .Any(fact => fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value) && value is string);
        if (committedV2LifecycleFacts && request.EncounterId is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step {request.StepIndex} commits v2 encounter state without a durable encounter id on its plan.");
        }

        if (request.EncounterId is { } expectedEncounterId)
        {
            if (request.AgentRuntimes is null || request.MaxOtherMen is not { } maxOtherMen)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"V2 encounter '{expectedEncounterId.Value}' requires agent runtimes and scenario-configured "
                    + "MaxOtherMen for committed-state validation.");
            }

            var committedFacts = request.StateFacts
                .Concat(result.StepFacts)
                .Concat(result.NewFacts)
                .ToList();
            _ = ActiveEncounterRegistry.ValidateCommittedState(
                committedFacts,
                request.AgentRuntimes,
                request.StepIndex,
                maxOtherMen,
                expectedEncounterId);
        }

        return result;
    }

    /// <summary>
    /// The finish-gate expression a scene-scoped read of a pair fact is written with, in one place so the generator and
    /// the tests cannot drift: <c>not exists(fact('&lt;type&gt;', {a: &lt;first&gt;, b: &lt;second&gt;, scene: world.scene.number}))</c>.
    /// <c>world.scene.number</c> is a derived, read-only path (<c>count(fact('scene-open'))</c>), and the fact pattern's
    /// object literal is EVALUATED (CelEvaluator.EvaluateObject), so the current scene number is what the pattern binds.
    /// </summary>
    public static string SceneScopedAbsence(string factTypeId, string firstRole, string secondRole)
        => $"not exists(fact('{factTypeId}', {{a: {firstRole}, b: {secondRole}, scene: world.scene.number}}))";

    /// <summary>
    /// The close triggers of a GROUP encounter (2026-11-23). It is the same four-event table as the pair's, read over the
    /// whole group: separation is "everyone is no longer in one room", an interruption is a discovery / a sighting naming
    /// ANY participant, and satiety is evaluated only when the group holds the wife and the beat's other man (the
    /// scenario's predicate is authored for that pair). The group closes FIRST, so its pairs do not close underneath it.
    /// </summary>
    private static string? GroupCloseReason(PairScene group, SceneBoundaryRequest request)
    {
        if (request.PolicyContext is not null && group.EncounterId is not null)
            return PolicyCloseReason(group, request, openedThisStep: !request.StateFacts.Any(fact =>
                fact.FactTypeId == OpenFactType && ReadEncounterId(fact) == group.EncounterId));
        var participants = new List<string>(group.Third.Count + 2) { group.A, group.B };
        participants.AddRange(group.Third);

        if (!AllTogether(request.Locations, participants))
        {
            return SeparationReason;
        }

        if (request.EndsEncounter
            || (request.Storylet is not null && Director.StoryletSelector.IsEncounterEnd(request.Storylet)))
        {
            return DeclaredReason;
        }

        if (AnyNamesAny(request.StepFacts, DiscoveredFactType, participants))
        {
            return InterruptionReason;
        }

        if (AnyNamesAny(request.StepFacts, NearDiscoveryFactType, participants) && NearDiscoverySeenAny(request.StepFacts, participants))
        {
            return InterruptionReason;
        }

        if (request.RoleBindings.TryGetValue("wife", out var wife)
            && DramaRoles.OtherBinding(request.RoleBindings) is { } otherBinding
            && group.Contains(wife)
            && group.Contains(otherBinding.Value)
            && IsSatiated(new PairScene(PairKey(wife, otherBinding.Value), wife, otherBinding.Value), request))
        {
            return SatietyReason;
        }

        return null;
    }

    private static string? PolicyCloseReason(PairScene scene, SceneBoundaryRequest request, bool openedThisStep)
    {
        if (openedThisStep)
            return null;
        var frame = EncounterFrame.LatestFor(request.StateFacts, scene.EncounterId!)
            ?? throw new DramaConfigurationException("DRAMA-CFG-003",
                $"Encounter '{scene.EncounterId!.Value}' has no policy frame.");
        if (frame.FinishPolicy is null || frame.AllowPartialDepartureContinuation is null)
            throw new DramaConfigurationException("DRAMA-CFG-003",
                $"Encounter '{scene.EncounterId!.Value}' has no D-527 finish/departure policy.");
        var facts = request.StateFacts.Concat(request.StepFacts).ToList();
        if (request.StepFacts.Any(fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType
            && ReadEncounterId(fact) == scene.EncounterId))
            frame = request.PolicyContext!.Successor(frame, facts, force: true);
        var members = request.PolicyContext!.Participants(frame, facts);
        var men = members.ActiveOtherManIds.Union(members.FinishedOtherManIds)
            .Except(members.DepartedOtherManIds).ToList();
        if (!request.Locations.TryGetValue(members.WifeId, out var wifePlace) || wifePlace is null
            || men.Count == 0 || men.Any(man => !request.Locations.TryGetValue(man, out var place) || place != wifePlace))
            return SeparationReason;
        if (request.StepFacts.Any(fact => fact.FactTypeId == ActiveEncounterRegistry.LeftFactType
                && ReadEncounterId(fact) == scene.EncounterId) && !frame.AllowPartialDepartureContinuation.Value)
            return SeparationReason;
        var participants = members.InnerCircleAgentIds.ToList();
        // D-621 Slice 4: the oblivious interrupt is an interruption of the open encounter. In a covered Facade the
        // cover still holds (the husband saw nothing); an uncovered/Private pair closes interruption, preserving D-283
        // unfinished in the committer's own pass.
        if (AnyNamesAny(request.StepFacts, "interrupted", participants))
        {
            if (CoverFact(scene, request) is null)
            {
                return InterruptionReason;
            }
        }

        if (AnyNamesAny(request.StepFacts, DiscoveredFactType, participants)
            || (AnyNamesAny(request.StepFacts, NearDiscoveryFactType, participants)
                && NearDiscoverySeenAny(request.StepFacts, participants)))
            return InterruptionReason;
        if (RoomInterruption(scene, request with
            { Moves = request.Moves.Where(move => !members.InnerCircleAgentIds.Contains(move.AgentId)).ToList() }))
            return InterruptionReason;
        var terminalThisStep = request.StepFacts.Any(fact => fact.FactTypeId == FinishFactType
            && ReadEncounterId(fact) == scene.EncounterId && !FinishTerminal.IsInAct(fact));
        var satisfied = frame.FinishPolicy switch
        {
            EncounterFinishPolicy.SingleFinishEnds => members.FinishedOtherManIds.Count > 0,
            EncounterFinishPolicy.AllActiveMenMustFinish => men.All(members.FinishedOtherManIds.Contains),
            _ => throw new DramaConfigurationException("DRAMA-CFG-003", $"Unknown finish policy '{frame.FinishPolicy}'."),
        };
        if (satisfied)
            return SatietyReason;
        if ((request.EndsEncounter
                || (request.Storylet is not null && Director.StoryletSelector.IsEncounterEnd(request.Storylet)))
            && !terminalThisStep)
            return DeclaredReason;
        foreach (var man in members.ActiveOtherManIds)
        {
            var pair = new PairScene(PairKey(members.WifeId, man), members.WifeId, man);
            if ((PairNames(request.StepFacts, BoundaryAssertedFactType, pair)
                    || PairNames(request.StepFacts, AdvanceRefusedFactType, pair))
                && !PairLandedActThisStep(request.StepFacts, pair))
                return DeclaredReason;
        }
        return null;
    }

    private static bool AnyNamesAny(IReadOnlyList<Fact> facts, string factTypeId, IReadOnlyList<string> participants)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var participant in participants)
            {
                if (Names(fact, participant))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The pair's OWN fact: the fact must name BOTH of the pair. A refusal naming only one of the pair — the husband's
    /// falls-flat watch refusal (`{a: husband, b: wife}`) — does not close the pair's scene (harness iteration 10,
    /// session eb550c83 beat 8). See <see cref="CloseReason"/>.
    /// </summary>
    /// <summary>
    /// D-513: True when this step itself committed an engine <c>intimacy-step</c> (the act fact) for the pair. A plan
    /// that both lands the act and writes a refusal is internally contradictory; the landed act is the state truth, so
    /// the refusal cannot close the scene. A genuine refusal step contains no such act fact, and a prose-extracted rung
    /// is never allowed to stand in for the planned act.
    /// </summary>
    private static bool PairLandedActThisStep(IReadOnlyList<Fact> facts, PairScene pair)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, IntimacyStepFactType, StringComparison.Ordinal)
                && string.Equals(fact.Provenance, "Engine", StringComparison.Ordinal)
                && Names(fact, pair.A)
                && Names(fact, pair.B))
            {
                return true;
            }
        }

        return false;
    }

    private static bool PairNames(IReadOnlyList<Fact> facts, string factTypeId, PairScene pair)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (Names(fact, pair.A) && Names(fact, pair.B))
            {
                return true;
            }
        }

        return false;
    }

    private static bool PairNamesTerminalFinish(IReadOnlyList<Fact> facts, PairScene pair)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal)
                || FinishTerminal.IsInAct(fact))
            {
                continue;
            }

            if (Names(fact, pair.A) && Names(fact, pair.B))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NearDiscoverySeenAny(IReadOnlyList<Fact> facts, IReadOnlyList<string> participants)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, NearDiscoveryFactType, StringComparison.Ordinal)
                || !SharedPage(fact))
            {
                continue;
            }

            var names = false;
            foreach (var participant in participants)
            {
                if (Names(fact, participant))
                {
                    names = true;
                    break;
                }
            }

            if (!names)
            {
                continue;
            }

            if (fact.Args.TryGetValue(EvidenceScale.HowArgument, out var how)
                && how is string evidence
                && string.Equals(evidence, EvidenceScale.Saw, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? CloseReason(PairScene pair, SceneBoundaryRequest request, bool openedThisStep)
    {
        if (request.PolicyContext is not null && pair.EncounterId is not null)
            return PolicyCloseReason(pair, request, openedThisStep);
        if (!Together(request.Locations, pair.A, pair.B))
        {
            return SeparationReason;
        }

        // A FINISH ENDS THE ENCOUNTER (2026-12-07, D-122 change 5 and session c645aadc): the finish IS the encounter's
        // satiety. The scenario's authored predicate has to name each finish act family to fire, and the Party's names
        // only manual/oral, so a grinding/facial finish left the scene OPEN while the same finish closed the ladder
        // (`ladder:closed-by-finish`) — the state was acts-shut/scene-open, the return family could not restructure, and
        // the night re-slipped inside its own encounter. The finish fact is the event, whatever its act family, so a
        // finish that lands in an ALREADY OPEN pair scene closes it here. A finish that OPENED the scene this step keeps
        // it open: the open is the finish's own scene (S1b's finish-opens rule), and the pair-scoped open/close count
        // guard must stay idempotent on a retry. The authored satiety predicate still closes its own cases below.
        if (!openedThisStep && PairNamesTerminalFinish(request.StepFacts, pair))
        {
            return SatietyReason;
        }

        if (request.EndsEncounter
            || (request.Storylet is not null && Director.StoryletSelector.IsEncounterEnd(request.Storylet)))
        {
            return DeclaredReason;
        }

        // SHE REFUSED, THE ENCOUNTER ENDS (2026-11-29, operator session 25b8846b): a boundary assertion or a refused
        // advance is a DECLARED end, not a noise the scene can continue under. It used to only block the acts'
        // preconditions, and those read `scene: world.scene.number` — the count of scene OPENS — so the assertion still
        // matched the closed scene, every act stayed ineligible, and no act could open the next scene: the session was
        // locked until a non-ladder fling beat happened to write a rung and bump the number. The refusal now closes the
        // encounter in the same step, which is also what the reader sees ("she stopped him; that was the end of it") and
        // what lets the next act open the next scene.
        // PAIR-SCOPED (2026-12-07, harness iteration 10, session eb550c83 beat 8): the refusal must name BOTH the pair.
        // The either-name test let the husband's falls-flat watch refusal (`{a: husband, b: wife}`) close the
        // wife/other scene — the husband is not a participant of the encounter, and the act chain stopped at the
        // bare-skin. A discovery keeps the either-name rule below (a sighting by anyone ends the scene).
        if (PairNames(request.StepFacts, BoundaryAssertedFactType, pair)
            || PairNames(request.StepFacts, AdvanceRefusedFactType, pair))
        {
            // D-513 (session 4f9d522b step 12): a refusal written by the SAME plan that also lands this pair's act is
            // not a genuine refusal — it is a contradictory plan record, and its act must not close the scene it
            // opened. A real refusal has no same-step intimacy-step for the pair.
            if (PairLandedActThisStep(request.StepFacts, pair))
            {
                return AnyNamesPair(request.StepFacts, DiscoveredFactType, pair)
                    ? InterruptionReason
                    : null;
            }

            return DeclaredReason;
        }

        // D-621 IG-11: Private closes as interruption; a covered Facade falls through to RoomInterruption so the
        // authored sightline decides whether the walk-in actually saw them.
        if (AnyNamesPair(request.StepFacts, "interrupted", pair)
            && CoverFact(pair, request) is null)
        {
            return InterruptionReason;
        }

        if (AnyNamesPair(request.StepFacts, DiscoveredFactType, pair))
        {
            return InterruptionReason;
        }

        // S4 (SCENE-FRAMING DESIGN D.10, the path (vi)/(vii) rule). A near miss is a RISK RAISER, not an ending: it
        // closes the scene only when the fact records that they were SEEN (`how: 'saw'`), because being looked at is what
        // interrupts an encounter. A near miss by sound, by hearsay or by a piece of evidence — and a near miss that
        // records no evidence at all — leaves the pair free to carry on with the risk raised (path vii), which is the
        // operator's "nearly caught and concealed, continuing with risk raised".
        if (AnyNamesPair(request.StepFacts, NearDiscoveryFactType, pair) && NearDiscoverySeen(request.StepFacts, pair))
        {
            return InterruptionReason;
        }

        // D-242 (2026-12-08, operator's facade brainstorm): THE ROOM CAN END IT. A character who moves into the beat's
        // place and takes a vantage with a CLEAR sightline to the pair's cover has seen them - the D-239 sightline is
        // the sighting, so the scene closes as an interruption. A partial sightline only raises the risk; a blocked one
        // is nothing. This is the room's own cause for the operator's "someone approaches the bar/the fire/the fridge".
        if (RoomInterruption(pair, request))
        {
            return InterruptionReason;
        }

        if (IsSatiated(pair, request))
        {
            return SatietyReason;
        }

        return null;
    }

    /// <summary>
    /// The pack-authored satiety predicate, evaluated only for the pair the beat staged: the expression is authored in the
    /// roles (<c>agent(wife)…</c>), so it has no meaning for a pair the plan did not bind, and evaluating it for another
    /// pair would close the wrong scene. A predicate that names a role the beat does not bind cannot fire; it is not an
    /// error, because the same scenario is played by beats that bind no roles at all.
    /// </summary>
    private static bool IsSatiated(PairScene pair, SceneBoundaryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SatietyExpression) || request.SatietyView is null)
        {
            return false;
        }

        if (!request.RoleBindings.TryGetValue("wife", out var wife)
            || DramaRoles.OtherBinding(request.RoleBindings) is not { } otherBinding)
        {
            return false;
        }

        // MULTIPLE OTHER MEN (2026-11-23): the authored satiety expression says `agent(other)`, and the beat may have
        // bound the pool slot `other2`. The pair is still the wife and the one other man the beat staged, so his id is
        // evaluated under the expression's own role name — never a second expression and never the wrong man.
        var other = otherBinding.Value;

        if (!string.Equals(PairKey(wife, other), pair.Key, StringComparison.Ordinal))
        {
            return false;
        }

        // The pack loaded, so the expression parses and type-checks (CatalogValidator). Parsing per boundary pass is the
        // cost of keeping the pass a pure function of its request; it is one short expression, once per committed step.
        var expression = CelParser.Parse(request.SatietyExpression);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = wife,
            ["other"] = other,
        };

        return CelEvaluator.Evaluate(expression, request.SatietyView, bindings) is true;
    }

    /// <summary>
    /// D-553: only a fact the shared page states (the Public channel) can be a pair-facing interruption. A Covert or
    /// Private watcher near-discovery is the watcher's risk/knowledge — the pair do not perceive it — so it must never
    /// close their encounter. A genuine interruption on the shared page still closes.
    /// </summary>
    private static bool SharedPage(Fact fact)
        => string.Equals(fact.Channel, FactChannels.Public, StringComparison.Ordinal);

    /// <summary>
    /// Whether a near miss of this pair was a SIGHTING on the shared page: at least one PUBLIC <c>near-discovery</c> fact
    /// naming the pair carries <c>how: 'saw'</c>. It is the only near miss that ends a scene (S4's path (vi)/(vii) rule);
    /// every other evidence key, a near miss that records no evidence, and a Covert/Private watcher near-discovery
    /// (D-553) only raise the risk.
    /// </summary>
    private static bool NearDiscoverySeen(IReadOnlyList<Fact> facts, PairScene pair)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, NearDiscoveryFactType, StringComparison.Ordinal)
                || !SharedPage(fact))
            {
                continue;
            }

            if (!Names(fact, pair.A) && !Names(fact, pair.B))
            {
                continue;
            }

            if (fact.Args.TryGetValue(EvidenceScale.HowArgument, out var how)
                && how is string evidence
                && string.Equals(evidence, EvidenceScale.Saw, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// D-242: does a character this step move into the beat's place and take a vantage from which the room's own graph
    /// gives a CLEAR sightline to the pair's cover? The pair's cover is the <c>cover</c> fact naming them (the zone by
    /// its kind, else the room's best facade zone from the husband's vantage); the approacher is any non-pair move into
    /// the scene place, resolved to a vantage by their authored role (a guest/host reads as <c>guests</c>). A partial
    /// line is the risk, not an ending; a blocked line is nothing. Fixtures without a place or roles are a no-op.
    /// </summary>
    private static bool RoomInterruption(PairScene pair, SceneBoundaryRequest request)
    {
        if (request.ScenePlace is not { } place
            || request.AgentRoles is null
            || !RoomGraph.IsComplete(place))
        {
            return false;
        }

        var cover = CoverFact(pair, request);
        if (cover is null)
        {
            return false;
        }

        var zone = PairCoverZone(place, cover);
        if (zone is null)
        {
            return false;
        }

        foreach (var move in request.Moves)
        {
            if (!string.Equals(move.LocationId, request.SceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(move.AgentId, pair.A, StringComparison.Ordinal)
                || string.Equals(move.AgentId, pair.B, StringComparison.Ordinal))
            {
                continue;
            }

            if (!request.AgentRoles.TryGetValue(move.AgentId, out var role))
            {
                continue;
            }

            foreach (var vantage in RoomGraph.VantagesOf(place, VantageRole(role)))
            {
                if (RoomGraph.Between(place, vantage.Id, zone.Id) is { State: "clear" })
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Fact? CoverFact(PairScene pair, SceneBoundaryRequest request)
    {
        for (var i = request.StepFacts.Count - 1; i >= 0; i--)
        {
            var fact = request.StepFacts[i];
            if (string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal) && CoversPair(fact, pair))
            {
                return IsCoverRelease(fact) ? null : fact;
            }
        }

        for (var i = request.StateFacts.Count - 1; i >= 0; i--)
        {
            var fact = request.StateFacts[i];
            if (string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal) && CoversPair(fact, pair))
            {
                return IsCoverRelease(fact) ? null : fact;
            }
        }

        return null;
    }

    private static bool IsCoverRelease(Fact fact)
        => fact.Args.TryGetValue("kind", out var kindValue)
            && kindValue is string kind
            && string.Equals(kind, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase);

    private static bool CoversPair(Fact fact, PairScene pair)
        => fact.Args.TryGetValue("a", out var a)
            && fact.Args.TryGetValue("b", out var b)
            && a is string first
            && b is string second
            && ((string.Equals(first, pair.A, StringComparison.Ordinal)
                    && string.Equals(second, pair.B, StringComparison.Ordinal))
                || (string.Equals(first, pair.B, StringComparison.Ordinal)
                    && string.Equals(second, pair.A, StringComparison.Ordinal)));

    private static CoverZone? PairCoverZone(LocationDefinition place, Fact cover)
    {
        var zones = place.CoverZones ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"Room interruption for place '{place.Id}' requires its complete room graph's cover zones.");

        if (cover.Args.TryGetValue("kind", out var kindValue)
            && kindValue is string kind
            && !string.IsNullOrWhiteSpace(kind))
        {
            foreach (var zone in zones)
            {
                if (string.Equals(zone.Kind, kind, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(zone.Id, kind, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(zone.Label, kind, StringComparison.OrdinalIgnoreCase))
                {
                    return zone;
                }
            }
        }

        var best = RoomGraph.ReadFacade(place, DramaRoles.Husband, "warm-up");
        return best is null ? null : RoomGraph.Zone(place, best.ZoneId);
    }

    private static string VantageRole(string role)
        => role is "guest" or "host" ? "guests" : role;

    private static bool AnyNamesPair(IReadOnlyList<Fact> facts, string factTypeId, PairScene pair)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (Names(fact, pair.A) || Names(fact, pair.B))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Names(Fact fact, string agentId)
    {
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && string.Equals(value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static Fact? Occasion(List<Fact> stamped, SceneBoundaryRequest request, List<SceneEvent> events)
    {
        var finishes = new List<Fact>();
        foreach (var fact in stamped)
        {
            if (string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal))
            {
                finishes.Add(fact);
            }
        }

        if (finishes.Count == 0)
        {
            return null;
        }

        // The participants, in ordinal order, with the wife first when she is one (B.2: `a` is the wife when she is a
        // participant, so an arc's count(fact('climax-event', {a: wife})) is her occasion count).
        var participants = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var finish in finishes)
        {
            foreach (var name in new[] { "a", "b" })
            {
                if (finish.Args.TryGetValue(name, out var value) && value is string agentId)
                {
                    participants.Add(agentId);
                }
            }
        }

        if (participants.Count < 2)
        {
            return null;
        }

        var ordered = new List<string>(participants);
        var wife = string.Empty;
        if (request.RoleBindings.TryGetValue("wife", out var wifeId) && participants.Contains(wifeId))
        {
            ordered.Remove(wifeId);
            ordered.Insert(0, wifeId);
            wife = wifeId;
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = ordered[0],
            ["b"] = ordered[1],
            ["finishes"] = (decimal)finishes.Count,
        };
        if (ordered.Count > 2)
        {
            args["c"] = ordered[2];
        }

        var occasion = new Fact(
            request.NextFactId(),
            ClimaxEventFactType,
            args,
            StateCommitter.Provenance,
            FactChannels.Public,
            Truth: true,
            request.ClockMinute,
            request.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

        events.Add(new SceneEvent(
            ClimaxEventFactType,
            $"{string.Join("|", ordered)}:{finishes.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            + (wife.Length == 0 ? string.Empty : ":wife=" + wife)));
        return occasion;
    }

    private static IReadOnlyList<string> ClosingParticipants(
        SceneBoundaryRequest request,
        IReadOnlyList<Fact> stamped,
        IReadOnlyList<Fact> newFacts,
        PairScene scene)
    {
        if (scene.EncounterId is not { } id)
            return new[] { scene.A, scene.B }.Concat(scene.Third).ToList();

        var facts = request.StateFacts.Concat(stamped).Concat(newFacts)
            .Where(fact => ReadEncounterId(fact) == id).ToList();
        var openings = facts.Where(fact => fact.FactTypeId == OpenFactType).ToList();
        if (openings.Count != 1)
            throw new DramaConfigurationException("DRAMA-CFG-003",
                $"Encounter '{id.Value}' requires exactly one opening to close; found {openings.Count}.");

        var participants = ActiveEncounterRegistry.ParticipantIds(openings[0]).ToList();
        foreach (var join in facts.Where(fact => fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType))
        {
            if (!join.Args.TryGetValue("agent", out var value) || value is not string agent
                || string.IsNullOrWhiteSpace(agent) || participants.Contains(agent, StringComparer.Ordinal))
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Join fact '{join.FactId}' requires a distinct participant for encounter '{id.Value}'.");
            participants.Add(agent);
        }

        var current = new[] { scene.A, scene.B }.Concat(scene.Third).ToList();
        if (current.Any(agent => !participants.Contains(agent, StringComparer.Ordinal)))
            throw new DramaConfigurationException("DRAMA-CFG-003",
                $"Encounter '{id.Value}' contains a participant absent from its opening and joins.");
        return current.Concat(participants.Where(agent => !current.Contains(agent, StringComparer.Ordinal))).ToList();
    }

    private static void Count(
        Fact fact,
        Dictionary<string, PairScene> pairs,
        Dictionary<string, PairScene> groups,
        ref int totalOpens)
    {
        if (fact.FactTypeId is "encounter-joined" or "encounter-left"
            && ReadEncounterId(fact) is { } membershipId)
        {
            var current = pairs.Values.Concat(groups.Values)
                .SingleOrDefault(value => value.IsOpen && value.EncounterId == membershipId);
            if (current is null || !fact.Args.TryGetValue("agent", out var rawAgent) || rawAgent is not string agent)
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Membership fact '{fact.FactId}' has no open encounter or agent.");
            var members = new[] { current.A, current.B }.Concat(current.Third);
            var changed = fact.FactTypeId == "encounter-joined"
                ? members.Append(agent).Distinct(StringComparer.Ordinal).ToList()
                : members.Where(id => id != agent).ToList();
            if (changed.Count < 2) return;
            pairs.Remove(current.Key);
            groups.Remove(current.Key);
            var membershipKey = changed.Count > 2 ? ParticipantsKey(changed) : PairKey(changed[0], changed[1]);
            var updated = new PairScene(membershipKey, changed[0], changed[1], changed.Skip(2).ToList())
            {
                Opens = current.Opens, Closes = current.Closes, Scene = current.Scene, EncounterId = membershipId,
                ParticipantsEver = fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType
                    ? current.ParticipantsEver.Append(agent).ToList()
                    : current.ParticipantsEver,
            };
            (changed.Count > 2 ? groups : pairs)[membershipKey] = updated;
            return;
        }
        if (!string.Equals(fact.FactTypeId, OpenFactType, StringComparison.Ordinal)
            && !string.Equals(fact.FactTypeId, CloseFactType, StringComparison.Ordinal))
        {
            return;
        }

        if (fact.FactTypeId == CloseFactType && ReadEncounterId(fact) is { } closeId)
        {
            var current = pairs.Values.Concat(groups.Values)
                .SingleOrDefault(value => value.IsOpen && value.EncounterId == closeId)
                ?? throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Close fact '{fact.FactId}' has no open encounter '{closeId.Value}'.");
            if (!current.ParticipantsEver.ToHashSet(StringComparer.Ordinal)
                .SetEquals(ActiveEncounterRegistry.ParticipantIds(fact)))
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Close fact '{fact.FactId}' does not name every participant of encounter '{closeId.Value}'.");
            current.Closes++;
            current.Scene = NoScene;
            return;
        }

        var participants = Participants(fact);
        if (participants.Count < 2)
        {
            return;
        }

        // GROUP SCENES (2026-11-23): a `scene-open` that names a THIRD participant is a group encounter's open, and it is
        // counted in its own map so a pair drawn from the group can read it as open (see FindPairScene). A pair open is
        // counted exactly as before, so no pre-existing fact changes meaning.
        var groupFact = participants.Count > 2;
        var key = groupFact ? ParticipantsKey(participants) : PairKey(participants[0], participants[1]);
        var map = groupFact ? groups : pairs;
        if (!map.TryGetValue(key, out var pair))
        {
            pair = groupFact
                ? new PairScene(key, participants[0], participants[1], participants.Skip(2).ToList())
                : new PairScene(key, participants[0], participants[1]);
            map[key] = pair;
        }

        if (string.Equals(fact.FactTypeId, OpenFactType, StringComparison.Ordinal))
        {
            totalOpens++;
            pair.Opens++;
            pair.Scene = SceneOf(fact);
            pair.ParticipantsEver = participants.ToList();
            if (fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawId))
            {
                if (rawId is not string encounterText)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Fact '{fact.FactId}' has a non-string durable encounter id.");
                }

                var encounterId = EncounterId.Parse(encounterText);
                if (pair.Scene < 1m || pair.Scene != decimal.Truncate(pair.Scene) || pair.Scene > int.MaxValue)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Fact '{fact.FactId}' has invalid scene number '{pair.Scene}' for its encounter id.");
                }

                if (encounterId != EncounterId.ForOpening(fact.StepIndex, checked((int)pair.Scene)))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Fact '{fact.FactId}' encounter id '{encounterId.Value}' does not match its opening step "
                        + $"and scene ({fact.StepIndex}, {pair.Scene}).");
                }

                pair.EncounterId = encounterId;
            }
            else
            {
                pair.EncounterId = null;
            }

            return;
        }

        pair.Closes++;
        pair.Scene = NoScene;
    }

    /// <summary>
    /// The scene in force for a pair: the first open GROUP encounter that contains both of them, else the pair's own
    /// entry. This is what makes a group encounter one scene for every pair inside it.
    /// </summary>
    private static PairScene? FindPairScene(
        Dictionary<string, PairScene> pairs,
        Dictionary<string, PairScene> groups,
        string a,
        string b)
    {
        foreach (var group in groups.Values)
        {
            if (group.IsOpen && group.Contains(a) && group.Contains(b))
            {
                return group;
            }
        }

        return pairs.TryGetValue(PairKey(a, b), out var pair) ? pair : null;
    }

    private static decimal SceneOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value) && value is decimal scene ? scene : NoScene;

    private static Fact Stamp(Fact fact, decimal scene, EncounterId? encounterId, int? budgetCost = null)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            if (!string.Equals(pair.Key, "scene", StringComparison.Ordinal)
                && !string.Equals(pair.Key, EncounterFrame.Args.Encounter, StringComparison.Ordinal)
                && !(budgetCost.HasValue
                    && string.Equals(pair.Key, EncounterBudgetAccountant.BudgetCostArg, StringComparison.Ordinal)))
            {
                args[pair.Key] = pair.Value;
            }
        }

        args["scene"] = scene;
        if (encounterId is not null)
        {
            args[EncounterFrame.Args.Encounter] = encounterId.Value;
        }

        if (budgetCost.HasValue)
        {
            args[EncounterBudgetAccountant.BudgetCostArg] = (decimal)budgetCost.Value;
        }

        return fact with { Args = args };
    }

    /// <summary>
    /// D-142 (spec v2 §9): the act record a scene close ends. When this step's close takes the encounter away under an open
    /// act, the act is over — nothing is still happening — so the boundary appends <c>act-closed</c> for the pair, with
    /// <c>how: separated</c> when the reason was a separation and <c>how: scene-closed</c> for every other reason. It is
    /// appended AFTER the <c>scene-close</c>, and it reads BOTH the state's facts and this step's, so a beat that closed its
    /// own act (a finish, an escalation) is already superseded and is not closed twice.
    /// </summary>
    private static Fact? SceneClosedActClose(
        SceneBoundaryRequest request,
        string a,
        string b,
        decimal scene,
        string? closeReason,
        EncounterId? encounterId)
    {
        var facts = new List<Fact>(request.StateFacts.Count + request.StepFacts.Count);
        facts.AddRange(request.StateFacts);
        facts.AddRange(request.StepFacts);
        var open = ActContinuity.Open(facts, a, b);
        if (open is null)
        {
            return null;
        }

        var how = string.Equals(closeReason, SeparationReason, StringComparison.Ordinal)
            ? ActContinuity.SeparatedHow
            : ActContinuity.SceneClosedHow;

        // A FINISH IN THE SAME STEP IS THE ACT'S END, NOT THE SCENE'S (measured on night 0a8b2607, 2026-11-29: `act.grind.her`
        // and `act.oral.mutual` carry a finish in a COMMITTED OUTCOME branch, so the orchestrator's own `finished` close
        // never ran and the boundary wrote `scene-closed` for a beat that had just finished). The step's own facts are the
        // truth: a `finish` naming this pair means the act ended at its end.
        foreach (var fact in request.StepFacts)
        {
            if (!string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var finisher) && finisher is string first
                && fact.Args.TryGetValue("b", out var partner) && partner is string second
                && (IsEitherOrder(first, second, open.A, open.B)))
            {
                how = ActContinuity.FinishedHow;
                break;
            }
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = open.A,
            ["b"] = open.B,
            ["code"] = open.Code,
            ["how"] = how,
            ["scene"] = scene,
        };
        if (encounterId is not null)
        {
            args[EncounterFrame.Args.Encounter] = encounterId.Value;
        }

        return new Fact(
            request.NextFactId(),
            ActContinuity.ClosedFactType,
            args,
            StateCommitter.Provenance,
            FactChannels.Private,
            Truth: true,
            request.ClockMinute,
            request.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }

    /// <summary>
    /// Releases every active encounter <c>cover</c> fact naming any participant of the encounter closing in this step,
    /// leaving single-agent watcher <c>concealed</c> facts untouched. Appends an Engine <c>cover</c> fact with
    /// <c>kind: none</c> (preserving <c>participants</c> for 3+ covered agents) so post-encounter perception and later
    /// steps do not leave the pair or group stuck concealed under a closed encounter's cover.
    /// </summary>
    private static void ReleaseEncounterCovers(
        SceneBoundaryRequest request,
        IReadOnlyList<Fact> stampedStepFacts,
        List<Fact> newFacts,
        HashSet<string> releasedCoverGroups,
        IReadOnlyList<string> closingParticipants,
        decimal scene,
        EncounterId? encounterId)
    {
        if (closingParticipants.Count == 0)
        {
            return;
        }

        var closingSet = new HashSet<string>(closingParticipants, StringComparer.Ordinal);
        var committedFactsSoFar = new List<Fact>(
            request.StateFacts.Count + stampedStepFacts.Count + newFacts.Count);
        committedFactsSoFar.AddRange(request.StateFacts);
        committedFactsSoFar.AddRange(stampedStepFacts);
        committedFactsSoFar.AddRange(newFacts);

        var concealment = ConcealmentState.InForce(committedFactsSoFar);
        if (concealment.Records.Count == 0)
        {
            return;
        }

        var hasBoundWife = request.RoleBindings.TryGetValue(DramaRoles.Wife, out var boundWife)
            && !string.IsNullOrWhiteSpace(boundWife);

        foreach (var record in concealment.Records)
        {
            if (!string.Equals(record.FactTypeId, ConcealmentState.DyadCoverFactType, StringComparison.Ordinal)
                || string.Equals(record.Cover, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase)
                || record.Agents.Count == 0
                || releasedCoverGroups.Contains(record.GroupId))
            {
                continue;
            }

            var sourceFact = record.Order >= 1 && record.Order <= committedFactsSoFar.Count
                ? committedFactsSoFar[record.Order - 1]
                : null;
            var matchedClosingEncounter = false;
            if (sourceFact is not null)
            {
                if (sourceFact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var encValue)
                    && encValue is string sourceEncounter
                    && !string.IsNullOrWhiteSpace(sourceEncounter))
                {
                    if (encounterId is not null)
                    {
                        if (!string.Equals(sourceEncounter, encounterId.Value, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        matchedClosingEncounter = true;
                    }
                }
                else if (encounterId is null)
                {
                    var sourceScene = SceneOf(sourceFact);
                    if (sourceScene > 0m && sourceScene != scene)
                    {
                        continue;
                    }
                }
            }

            if (!matchedClosingEncounter)
            {
                var allInClosing = true;
                foreach (var agentId in record.Agents)
                {
                    if (!closingSet.Contains(agentId))
                    {
                        allInClosing = false;
                        break;
                    }
                }

                if (!allInClosing)
                {
                    continue;
                }
            }

            string first;
            string second;
            if (record.Agents.Count == 1)
            {
                first = record.Agents[0];
                second = record.Agents[0];
            }
            else if (hasBoundWife
                && boundWife is not null
                && record.Agents.Contains(boundWife, StringComparer.Ordinal))
            {
                first = boundWife;
                second = record.Agents.First(agent => !string.Equals(agent, boundWife, StringComparison.Ordinal));
            }
            else
            {
                first = record.Agents[0];
                second = record.Agents[1];
            }

            var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = first,
                ["b"] = second,
                ["kind"] = ConcealmentState.NoCover,
                ["scene"] = scene,
            };
            if (record.Agents.Count >= 3)
            {
                args[ConcealmentState.ParticipantsArg] = string.Join(";", record.Agents);
            }

            if (encounterId is not null)
            {
                args[EncounterFrame.Args.Encounter] = encounterId.Value;
            }

            newFacts.Add(new Fact(
                request.NextFactId(),
                ConcealmentState.DyadCoverFactType,
                args,
                StateCommitter.Provenance,
                FactChannels.Private,
                Truth: true,
                request.ClockMinute,
                request.StepIndex,
                IsMilestone: false,
                PlannedCheckId: null,
                EvidenceSpan: null));
            releasedCoverGroups.Add(record.GroupId);
        }
    }

    /// <summary>
    /// D-540: a facade-scoped room cover belongs to the facade, not to the pair's brief/private place. When the pair's
    /// committed route moves them away, release that cover for the pair and record the cover-change, so a concealed
    /// watcher who has followed them is not still hidden from them by the sofa they left behind. An ordinary pair
    /// cover (no facade scope) is left alone.
    /// </summary>
    private static void ReleaseFacadeCoverOnRoute(
        SceneBoundaryRequest request,
        IReadOnlyList<Fact> stampedStepFacts,
        List<Fact> newFacts,
        string wifeId,
        string otherId,
        decimal scene,
        EncounterId? encounterId)
    {
        var committedFactsSoFar = new List<Fact>(
            request.StateFacts.Count + stampedStepFacts.Count + newFacts.Count);
        committedFactsSoFar.AddRange(request.StateFacts);
        committedFactsSoFar.AddRange(stampedStepFacts);
        committedFactsSoFar.AddRange(newFacts);

        if (!FacadeCover.IsFacadeScopedCover(committedFactsSoFar, wifeId, otherId))
        {
            return;
        }

        var releaseArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = wifeId,
            ["b"] = otherId,
            ["kind"] = ConcealmentState.NoCover,
            ["scene"] = scene,
        };
        if (encounterId is not null)
        {
            releaseArgs[EncounterFrame.Args.Encounter] = encounterId.Value;
        }

        newFacts.Add(new Fact(
            request.NextFactId(),
            ConcealmentState.DyadCoverFactType,
            releaseArgs,
            StateCommitter.Provenance,
            FactChannels.Private,
            Truth: true,
            request.ClockMinute,
            request.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null));

        var changeArgs = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = wifeId,
            ["b"] = otherId,
            ["to"] = ConcealmentState.NoCover,
            ["how"] = FacadeCover.LeftHow,
            ["scene"] = scene,
            [FacadeCover.ScopeArg] = FacadeCover.FacadeScope,
        };
        if (encounterId is not null)
        {
            changeArgs[EncounterFrame.Args.Encounter] = encounterId.Value;
        }

        newFacts.Add(new Fact(
            request.NextFactId(),
            FacadeCover.CoverChangeFactType,
            changeArgs,
            StateCommitter.Provenance,
            FactChannels.Public,
            Truth: true,
            request.ClockMinute,
            request.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null));
    }

    /// <summary>True when the two names are the pair in either order: the facts of a beat may name them the other way round.</summary>
    private static bool IsEitherOrder(string first, string second, string a, string b)
        => (string.Equals(first, a, StringComparison.Ordinal) && string.Equals(second, b, StringComparison.Ordinal))
            || (string.Equals(first, b, StringComparison.Ordinal) && string.Equals(second, a, StringComparison.Ordinal));

    /// <summary>
    /// D-379/D-379B: the encounter frame, persisted beside the <c>scene-open</c> it belongs to — the boundary stamps it
    /// with ITS scene number (the encounter and the scene share the open ordinal for a pair scene), so the frame's
    /// identity is this pass's truth and never the plan's prediction. The frame's payload is canonical
    /// string/numeric fact arguments (booleans 0/1); a malformed frame is the resolver's <c>DRAMA-CFG-003</c>.
    /// </summary>
    private static Fact FrameFact(
        SceneBoundaryRequest request,
        EncounterFrame frame,
        decimal scene,
        EncounterId? encounterId,
        int? materialChangeSeq)
        => EncounterFrame.ToFact(
            request.NextFactId(),
            frame with
            {
                EncounterNumber = (int)scene,
                SceneNumber = (int)scene,
                EncounterId = encounterId,
                MaterialChangeSeq = materialChangeSeq,
            },
            scene,
            StateCommitter.Provenance,
            request.ClockMinute,
            request.StepIndex);

    private static EncounterId? EncounterIdForOpening(SceneBoundaryRequest request, decimal scene)
    {
        if (request.EncounterId is not { } encounterId)
        {
            return null;
        }

        if (scene < 1m || scene != decimal.Truncate(scene) || scene > int.MaxValue)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step {request.StepIndex} cannot open an encounter with scene number '{scene}'.");
        }

        var expected = EncounterId.ForOpening(request.StepIndex, checked((int)scene));
        if (encounterId != expected)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Opening encounter id '{encounterId.Value}' does not match expected id '{expected.Value}'.");
        }

        return encounterId;
    }

    private static void AppendMembershipSuccessorFrames(
        SceneBoundaryRequest request,
        IReadOnlyList<Fact> stampedStepFacts,
        List<Fact> newFacts,
        List<SceneEvent> events)
    {
        var changes = stampedStepFacts
            .Where(fact => string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal))
            .Select(fact => (Fact: fact, EncounterId: ReadEncounterId(fact)))
            .ToList();
        if (changes.Any(change => change.EncounterId is null))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step {request.StepIndex} has an encounter membership fact without a durable encounter id.");
        }

        foreach (var changeGroup in changes
            .GroupBy(change => change.EncounterId!.Value)
            .ToList())
        {
            var encounterId = EncounterId.Parse(changeGroup.Key);
            if (request.EncounterId is { } selectedId && selectedId != encounterId)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {request.StepIndex} commits membership for '{encounterId.Value}' but its plan names "
                    + $"'{selectedId.Value}'.");
            }

            if (newFacts.Any(fact => string.Equals(fact.FactTypeId, CloseFactType, StringComparison.Ordinal)
                && string.Equals(ReadEncounterId(fact)?.Value, encounterId.Value, StringComparison.Ordinal)))
            {
                continue;
            }

            var scene = changeGroup.Select(change => SceneOf(change.Fact)).Distinct().Single();
            var history = request.StateFacts.Concat(newFacts).ToList();
            var previous = EncounterFrame.LatestFor(history, encounterId)
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Membership change for encounter '{encounterId.Value}' has no current frame.");
            if (previous.MaterialChangeSeq is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Membership change for encounter '{encounterId.Value}' has no frame revision.");
            }

            if (request.MaterialChangeFrames is null
                || !request.MaterialChangeFrames.TryGetValue(encounterId.Value, out var successors))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Membership change for encounter '{encounterId.Value}' at step {request.StepIndex} requires a "
                    + "policy-resolved successor frame.");
            }

            if (successors.Count < changeGroup.Count())
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Encounter '{encounterId.Value}' has {changeGroup.Count()} committed membership changes but "
                    + $"only {successors.Count} policy-resolved successor frames.");
            }

            var revision = previous.MaterialChangeSeq.Value;
            foreach (var successor in successors.Take(changeGroup.Count()))
            {
                if (successor.EncounterId is not null && successor.EncounterId != encounterId)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Successor frame for encounter '{encounterId.Value}' carries a different encounter id.");
                }

                if (successor.SceneNumber != (int)scene || successor.EncounterNumber != (int)scene)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Successor frame for encounter '{encounterId.Value}' must match scene {scene}.");
                }

                revision = checked(revision + 1);
                newFacts.Add(FrameFact(
                    request,
                    successor,
                    scene,
                    encounterId,
                    revision));
                events.Add(new SceneEvent(
                    EncounterFrame.FactType,
                    $"{encounterId.Value}:{scene}:membership-revision:{revision}"));
            }
        }
    }

    private static void AppendPolicySuccessorFrames(SceneBoundaryRequest request, EncounterPolicyContext context,
        IReadOnlyList<Fact> stamped, List<Fact> newFacts, List<SceneEvent> events)
    {
        var facts = request.StateFacts.Concat(stamped).Concat(newFacts).ToList();
        foreach (var open in facts.Where(fact => fact.FactTypeId == OpenFactType && ReadEncounterId(fact) is not null).ToList())
        {
            var id = ReadEncounterId(open)!;
            if (open.StepIndex == request.StepIndex
                || facts.Any(fact => fact.FactTypeId == CloseFactType && ReadEncounterId(fact) == id))
                continue;
            var frame = EncounterFrame.LatestFor(facts, id)
                ?? throw new DramaConfigurationException("DRAMA-CFG-003", $"Encounter '{id.Value}' has no frame.");
            if (frame.Axes is null)
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Encounter '{id.Value}' lacks D-527 policy axes; explicitly re-pin and start a new session.");
            if (frame.Disposition is null)
                throw new DramaConfigurationException("DRAMA-CFG-003",
                    $"Encounter '{id.Value}' lacks the persisted policy disposition.");
            var membership = stamped.Where(fact => ReadEncounterId(fact) == id
                && (fact.FactTypeId == ActiveEncounterRegistry.JoinedFactType
                    || fact.FactTypeId == ActiveEncounterRegistry.LeftFactType)).ToList();
            var revisions = membership.Count == 0 ? 1 : membership.Count;
            for (var index = 0; index < revisions; index++)
            {
                var excluded = membership.Skip(index + 1).Select(fact => fact.FactId).ToHashSet(StringComparer.Ordinal);
                var currentFacts = facts.Where(fact => !excluded.Contains(fact.FactId)).ToList();
                var successor = context.Successor(frame, currentFacts, membership.Count > 0);
                var route = request.RouteApplied && request.EncounterId == id;
                if (successor == frame && !route)
                    continue;
                if (route)
                    successor = successor.Routed(request.SceneLocationId
                        ?? throw new DramaConfigurationException("DRAMA-CFG-003", "Committed route has no destination."),
                        request.StepIndex);
                var revision = checked((frame.MaterialChangeSeq
                    ?? throw new DramaConfigurationException("DRAMA-CFG-003", $"Encounter '{id.Value}' has no revision.")) + 1);
                var fact = FrameFact(request, successor, frame.SceneNumber, id, revision);
                newFacts.Add(fact);
                facts.Add(fact);
                frame = EncounterFrame.FromFact(fact)!;
                events.Add(new SceneEvent(EncounterFrame.FactType, $"{id.Value}:material-revision:{revision}:{frame.PolicyId}"));
            }
        }
    }

    private static EncounterFrame OpeningFrame(SceneBoundaryRequest request, EncounterFrame frame)
        => request.RouteApplied
            ? frame.Routed(
                request.SceneLocationId
                    ?? throw new DramaConfigurationException("DRAMA-CFG-003",
                        "A committed opening route has no recorded destination."),
                request.StepIndex)
            : frame;

    private static void ValidateRouteRequest(SceneBoundaryRequest request)
    {
        if (!request.RouteApplied)
            return;
        if (!StoryletRelocations.IsPrivatePolicy(request.RouteRelocation))
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {request.StepIndex}: the plan declares a committed route with relocation "
                + $"'{request.RouteRelocation ?? "(absent)"}', which is not a private policy. A route is a "
                + "private-policy beat; no successor frame is invented.");
        if (string.IsNullOrWhiteSpace(request.SceneLocationId))
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {request.StepIndex}: the committed route '{request.RouteRelocation}' recorded no scene "
                + "location, so there is no destination to journal. No successor frame is invented.");
        if (request.PolicyContext is null)
            return;
        if (request.EncounterId is not { } encounterId)
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step {request.StepIndex} commits a policy-backed route without a durable encounter id.");
        var previous = EncounterFrame.LatestFor(request.StateFacts, encounterId);
        if (previous?.RouteCompletedAtStep is not null)
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter '{encounterId.Value}' already completed its configured route at step "
                + $"{previous.RouteCompletedAtStep}; a second route cannot be committed.");
    }

    private static EncounterId? ReadEncounterId(Fact fact)
        => fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value) && value is string id
            ? EncounterId.Parse(id)
            : null;

    /// <summary>
    /// D-437 (§0 ruling 5): the opening beat's per-actor speech modes, persisted beside the <c>scene-open</c> they
    /// belong to — each stamped with ITS scene number (the encounter and the scene share the open ordinal for a pair
    /// scene), so the modes' identity is this pass's truth and never the plan's prediction. Empty when the beat drew
    /// none.
    /// </summary>
    /// <summary>
    /// D-527 Phase 4: when an accepted <c>advance:join</c> beat adds a man to an already-open encounter, commit his
    /// seeded <c>speech-mode</c> baseline from <see cref="SceneBoundaryRequest.PendingSpeechModes"/> so the very next
    /// beat's <c>SpeechBandsFor</c> finds his committed speech mode without inventing one.
    /// </summary>
    private static void AppendJoinerSpeechModes(
        SceneBoundaryRequest request,
        IReadOnlyList<Fact> stampedStepFacts,
        List<Fact> newFacts,
        List<SceneEvent> events)
    {
        if (request.PendingSpeechModes is not { Count: > 0 } pendingModes)
        {
            return;
        }

        var history = request.StateFacts.Concat(newFacts).ToList();
        var emitted = new HashSet<(string EncounterId, string AgentId)>();
        foreach (var fact in stampedStepFacts)
        {
            if (!string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var encounterId = ReadEncounterId(fact);
            if (encounterId is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {request.StepIndex} committed '{ActiveEncounterRegistry.JoinedFactType}' without a durable encounter id.");
            }

            if (newFacts.Any(candidate =>
                string.Equals(candidate.FactTypeId, CloseFactType, StringComparison.Ordinal)
                && ReadEncounterId(candidate) == encounterId))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("agent", out var rawAgent)
                || rawAgent is not string joinerId
                || string.IsNullOrWhiteSpace(joinerId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {request.StepIndex} committed '{ActiveEncounterRegistry.JoinedFactType}' without a joining agent id.");
            }

            if (SpeechMode.LatestFor(history, encounterId, joinerId) is not null)
            {
                continue;
            }

            var mode = pendingModes.FirstOrDefault(candidate =>
                string.Equals(candidate.AgentId, joinerId, StringComparison.Ordinal));
            if (mode is null)
            {
                continue;
            }

            if (!emitted.Add((encounterId.Value, joinerId)))
            {
                continue;
            }

            var scene = SceneOf(fact);
            if (scene <= NoScene)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {request.StepIndex} committed '{ActiveEncounterRegistry.JoinedFactType}' for encounter "
                    + $"'{encounterId.Value}' without a positive scene number.");
            }

            var speechFact = SpeechMode.ToFact(
                request.NextFactId(),
                mode with { SceneNumber = checked((int)scene), EncounterId = encounterId },
                StateCommitter.Provenance,
                request.ClockMinute,
                request.StepIndex);
            newFacts.Add(speechFact);
            history.Add(speechFact);
            events.Add(new SceneEvent(
                SpeechMode.FactType,
                $"{encounterId.Value}:{scene}:join:{joinerId}"));
        }
    }

    private static IEnumerable<Fact> SpeechModeFacts(SceneBoundaryRequest request, decimal scene, EncounterId? encounterId)
    {
        if (request.PendingSpeechModes is not { Count: > 0 } modes)
        {
            return [];
        }

        return modes.Select(mode =>
            SpeechMode.ToFact(
                request.NextFactId(),
                mode with { SceneNumber = (int)scene, EncounterId = encounterId },
                StateCommitter.Provenance,
                request.ClockMinute,
                request.StepIndex));
    }

    private static Fact BoundaryFact(        SceneBoundaryRequest request,
        string factTypeId,
        string a,
        string b,
        decimal scene,
        string? reason,
        IReadOnlyList<string> third,
        string? locationId = null,
        EncounterId? encounterId = null)
    {
        if (third is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Step {request.StepIndex} cannot write '{factTypeId}': the additional participant list is missing.");
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = a,
            ["b"] = b,
            ["scene"] = scene,
        };
        if (encounterId is not null)
        {
            args[EncounterFrame.Args.Encounter] = encounterId.Value;
        }
        if (reason is not null)
        {
            args["reason"] = reason;
        }
        if (encounterId is not null)
            args["participants"] = string.Join(";", new[] { a, b }.Concat(third));

        if (!string.IsNullOrWhiteSpace(locationId))
        {
            args["loc"] = locationId;
        }

        // GROUP SCENES (2026-11-23): a group encounter's open/close names its remaining participants. `c` is the
        // established third-participant argument (`climax-event` already carries one), and the extra names are `d`, `e`…
        // for a group larger than three, so the fact always names everyone who was in the room.
        if (third is { Count: > 0 })
        {
            args["c"] = third[0];
            for (var index = 1; index < third.Count; index++)
            {
                args[((char)('c' + index)).ToString()] = third[index];
            }
        }

        return new Fact(
            request.NextFactId(),
            factTypeId,
            args,
            StateCommitter.Provenance,
            FactChannels.Private,
            Truth: true,
            request.ClockMinute,
            request.StepIndex,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }

    /// <summary>
    /// Every participant an open/close fact names, in argument order (<c>a</c>, <c>b</c>, <c>c</c>, …). A pair fact has
    /// two; a group encounter's fact has three or more.
    /// </summary>
    private static IReadOnlyList<string> OpeningThirdParticipants(
        SceneBoundaryRequest request,
        string a,
        string b)
    {
        ArgumentNullException.ThrowIfNull(request);
        var participants = new HashSet<string>(StringComparer.Ordinal) { a, b };
        var third = new List<string>();
        foreach (var pair in request.RoleBindings)
        {
            if (!DramaRoles.IsOtherMan(pair.Key))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {request.StepIndex} cannot open an encounter: bound role '{pair.Key}' has no agent identity.");
            }

            if (!participants.Add(pair.Value))
            {
                continue;
            }

            third.Add(pair.Value);
        }
        return third;
    }

    private static IReadOnlyList<string> Participants(Fact fact)
    {
        if (fact.Args.ContainsKey("participants"))
            return ActiveEncounterRegistry.ParticipantIds(fact);
        var participants = new List<string>(3);
        foreach (var name in Enumerable.Range('a', 26).Select(code => ((char)code).ToString()))
        {
            if (fact.Args.TryGetValue(name, out var value) && value is string agentId && agentId.Length > 0)
            {
                participants.Add(agentId);
            }
        }

        return participants;
    }

    /// <summary>True when the fact names both agents among its participants (a pair fact names exactly those two).</summary>
    private static bool Covers(Fact fact, string a, string b)
    {
        var participants = Participants(fact);
        return participants.Contains(a, StringComparer.Ordinal) && participants.Contains(b, StringComparer.Ordinal);
    }

    private static string ParticipantsKey(IReadOnlyList<string> participants)
    {
        var sorted = new List<string>(participants);
        sorted.Sort(StringComparer.Ordinal);
        return string.Join("|", sorted);
    }

    /// <summary>
    /// True when the step committed an opening intimate act naming two of the group's participants: an opening
    /// <c>intimacy-step</c> or a <c>finish</c> whose two participants are both in the group. Slice 1: 1a/1b do not
    /// open. It is the group's half of the boundary's open rule ("a scene opens on intimacy"), so a group beat that only
    /// gathers people opens no encounter.
    /// </summary>
    private static bool HasGroupIntimacy(IReadOnlyList<Fact> facts, IReadOnlyList<string> participants)
    {
        foreach (var fact in facts)
        {
            // D-589: the group encounter opens on the ROUTE beat, exactly as the pair rule does - never on an act.
            var isFinish = string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal);
            if (!isFinish
                && !string.Equals(fact.FactTypeId, RouteOpenerFactType, StringComparison.Ordinal)
                && !string.Equals(fact.FactTypeId, "cover", StringComparison.Ordinal))
            {
                continue;
            }

            if (!TryPair(fact, out var a, out var b))
            {
                continue;
            }

            if (participants.Contains(a, StringComparer.Ordinal) && participants.Contains(b, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? CodeOf(Fact fact)
        => fact.Args.TryGetValue("code", out var value) ? value as string : null;

    private static bool AllTogether(IReadOnlyDictionary<string, string?> locations, IReadOnlyList<string> participants)
    {
        string? shared = null;
        foreach (var participant in participants)
        {
            if (!locations.TryGetValue(participant, out var location) || location is null)
            {
                return false;
            }

            if (shared is null)
            {
                shared = location;
            }
            else if (!string.Equals(shared, location, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return shared is not null;
    }

    private static bool Together(IReadOnlyDictionary<string, string?> locations, string a, string b)
        => locations.TryGetValue(a, out var locationA)
            && locationA is not null
            && locations.TryGetValue(b, out var locationB)
            && string.Equals(locationA, locationB, StringComparison.Ordinal);

    private static bool IsWillingSlipFact(Fact fact)
    {
        if (!string.Equals(fact.FactTypeId, RouteOpenerFactType, StringComparison.Ordinal))
        {
            return false;
        }
        return !fact.Args.TryGetValue("how", out var how)
            || how is not string text
            || !string.Equals(text, "talk", StringComparison.Ordinal);
    }

    public static bool HasActiveIndependentRoutePosition(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherId);

        if (FacadeCover.HasCoverInForce(facts, wifeId, otherId))
        {
            return true;
        }

        var latestClose = -1;
        var latestTalkSlip = -1;
        var latestTalkRelease = -1;
        foreach (var fact in facts)
        {
            if (!TryPair(fact, out var a, out var b)
                || !string.Equals(a, wifeId, StringComparison.Ordinal)
                || !string.Equals(b, otherId, StringComparison.Ordinal))
            {
                continue;
            }
            if (string.Equals(fact.FactTypeId, CloseFactType, StringComparison.Ordinal))
            {
                latestClose = Math.Max(latestClose, fact.StepIndex);
            }
            else if (string.Equals(fact.FactTypeId, "returned-composed", StringComparison.Ordinal)
                || (string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                    && fact.Args.TryGetValue("kind", out var kind)
                    && kind is string kindText
                    && string.Equals(kindText, "return", StringComparison.Ordinal)))
            {
                latestTalkRelease = Math.Max(latestTalkRelease, fact.StepIndex);
            }
            else if (string.Equals(fact.FactTypeId, RouteOpenerFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("how", out var how)
                && how is string howText
                && string.Equals(howText, "talk", StringComparison.Ordinal))
            {
                latestTalkSlip = Math.Max(latestTalkSlip, fact.StepIndex);
            }
        }
        return latestTalkSlip > latestClose
            && latestTalkSlip > latestTalkRelease;
    }

    private static bool TryPair(Fact fact, out string a, out string b)
    {
        a = string.Empty;
        b = string.Empty;
        if (!fact.Args.TryGetValue("a", out var first) || first is not string firstId
            || !fact.Args.TryGetValue("b", out var second) || second is not string secondId)
        {
            return false;
        }

        a = firstId;
        b = secondId;
        return true;
    }

    private static string PairKey(string a, string b)
        => string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;

    private sealed class PairScene(string key, string a, string b, IReadOnlyList<string>? third = null)
    {
        private static readonly IReadOnlyList<string> NoThird = Array.Empty<string>();

        public string Key { get; } = key;

        public string A { get; } = a;

        public string B { get; } = b;

        /// <summary>
        /// GROUP SCENES (2026-11-23): the participants beyond the primary pair. A pair scene has none; a group encounter
        /// can have one (the third person) or more. <see cref="Contains"/> is the one membership test, so a pair drawn
        /// from the group reads the same encounter.
        /// </summary>
        public IReadOnlyList<string> Third { get; } = third is null ? NoThird : third;

        public IReadOnlyList<string> ParticipantsEver { get; set; }
            = new[] { a, b }.Concat(third is null ? NoThird : third).ToList();

        public int Opens { get; set; }

        public int Closes { get; set; }

        public decimal Scene { get; set; } = NoScene;

        public EncounterId? EncounterId { get; set; }

        public bool Contains(string agentId)
            => string.Equals(A, agentId, StringComparison.Ordinal)
                || string.Equals(B, agentId, StringComparison.Ordinal)
                || Third.Contains(agentId, StringComparer.Ordinal);

        /// <summary>
        /// Open means more opens than closes for THIS pair (the alternation invariant is
        /// <c>count(open) - count(close) ∈ {0, 1}</c>; a malformed history with a surplus open is still open, so the
        /// writer never opens a second scene in front of a history it cannot explain).
        /// </summary>
        public bool IsOpen => Opens > Closes;
    }
}

