using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The one pure function that turns the frame into the brief (SCENE-FRAMING DESIGN A.5, E.4). It reads authored data
/// (the place, the environment, the pacing table), committed state passed in, and the candidate set the selector already
/// admitted; it never re-evaluates willingness, never selects a storylet, never reads a clock and never rolls.
/// <para>
/// <b>What it may not do.</b> The budget is a printed number and a word band, not a cap: nothing here can stop a beat
/// (SCENE-FRAMING D.13). Urgency, interruption odds and exposure odds are descriptions, never probabilities, and never
/// gate anything. Only <see cref="SceneBrief.MustNotClauses"/> has teeth, and it reaches prose through the contract.
/// </para>
/// <para>
/// <b>The one composition rule</b> (A.3, §C.2): <c>opportunity</c> is the NARROWER of the place's band and the
/// environment's; the budget is <c>min(pacing.targetBeats.max, BeatCeiling(opportunity))</c> with
/// <c>min = min(pacing.targetBeats.min, max)</c>. So the corridor stays brief at any pacing, and a room the night has
/// given them keeps PlayOut's 32.
/// </para>
/// </summary>
public static class SceneBriefBuilder
{
    /// <summary>The must-not clause for a place whose undress limit is <c>partial</c> (the hot-tub case).</summary>
    public const string FullyNakedClause = "fully naked";

    /// <summary>The must-not clause for a place whose undress limit is <c>none</c> (the hallway case).</summary>
    public const string NakedClause = "naked";

    /// <summary>The must-not clause when sound carries out of a place and being heard matters.</summary>
    public const string OverheardClause = "someone heard";

    /// <summary>The must-not clause when the pair are in plain sight with no cover in force.</summary>
    public const string PlainSightClause = "in plain sight";

    public static SceneBrief Build(SceneFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(frame.Setup);
        ArgumentNullException.ThrowIfNull(frame.Place);
        ArgumentNullException.ThrowIfNull(frame.Environment);
        ArgumentNullException.ThrowIfNull(frame.Pacing);
        ArgumentNullException.ThrowIfNull(frame.AdmittedStorylets);

        // D-142 (spec v2 §1/§2): the scene kind is a derived, per-beat reading, not a default. A frame without it is the
        // one thing this builder cannot guess — the act-in-progress rule and the face/clause scoping are keyed on it.
        if (frame.Situation is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"SceneFrame for place '{frame.Place.Id}': no ActSituation row. The scene kind is derived from journal facts "
                + "every beat (D-142 spec v2 §2) and the brief has no fallback for it.");
        }

        // D-368: the encounter's budget and kind are one pair. A frame that supplies only one is not a resolved
        // encounter frame; failing here is the explicit diagnostic, never a silent per-beat substitution.
        if ((frame.EncounterActBudget is null) != (frame.EncounterSituation is null))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"SceneFrame for place '{frame.Place.Id}' supplies only one of EncounterActBudget/EncounterSituation. "
                + "The open encounter's budget and kind are resolved together.");
        }

        if (frame.EncounterActBudget is { } suppliedEncounterBudget)
        {
            if (!frame.HasOpenScene && !frame.OpensScene)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"SceneFrame for place '{frame.Place.Id}' supplies EncounterActBudget/EncounterSituation while "
                    + "no scene is open and this beat does not open one.");
            }

            if (suppliedEncounterBudget < 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"SceneFrame for place '{frame.Place.Id}' has negative EncounterActBudget '{suppliedEncounterBudget}'.");
            }
        }

        var place = frame.Place;
        var environment = frame.ExposureContext is not null ? frame.ExposureContext.Environment : frame.Environment;
        var pacing = frame.Pacing;

        // ── The place's authored readings. A missing affordance is impossible here: the catalog rejected it at load. ──
        var placeLimit = frame.ExposureContext is { } capContext
            ? capContext.PlaceCap switch
            {
                0 => UndressLimit.None,
                2 => UndressLimit.Partial,
                3 => UndressLimit.Full,
                _ => throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"SceneBrief: the exposure context for '{place.Id}' has place cap {capContext.PlaceCap}; the place "
                    + "vocabulary is none(0)/partial(2)/full(3)."),
            }
            : Require<UndressLimit>(place.UndressLimit, "undressLimit", place.Id);
        var placeSound = Require<SoundBand>(place.Sound, "sound", place.Id);
        var placeOpportunity = Require<OpportunityBand>(place.Opportunity, "opportunity", place.Id);
        var traffic = frame.ExposureContext is { } liveContext
            ? liveContext.Traffic
            : Require<TrafficBand>(environment.Traffic, "traffic", environment.Id);
        var discretion = Require<DiscretionLevel>(environment.Discretion, "discretion", environment.Id);
        var environmentOpportunity = Require<OpportunityBand>(environment.Opportunity, "opportunity", environment.Id);

        // ── The window. S3: the pair's dyad.opportunity is the WORLD's window reading when it exists, and the authored
        // environment band is the fallback when it does not (a legacy session, a fixture, a pair genesis never seeded).
        // The PLACE's authored band still narrows the result exactly as it did in S2, because a corridor is brief
        // whatever the night is doing — that is a property of the room, not of the window. ──
        var windowBand = frame.OpportunityReading is { } opportunityReading
            ? FrameBands.Opportunity(opportunityReading)
            : environmentOpportunity;
        var opportunity = FrameBands.Narrower(placeOpportunity, windowBand);
        // THE COMPOSITION RULE (SCENE-FRAMING §0.1, §C.2): the budget is the INTERSECTION of the pacing's beat range and
        // the window's [1, ceiling]. When the window is narrower than the pacing's own minimum the window binds and the
        // scene gets the window's band (a hallway at Normal is 1-2, not 2-2); otherwise the pacing is the budget, so
        // PlayOut still reaches its authored 32 in a room the night has given them. Nothing here can ENLARGE the pacing:
        // the window can only narrow it.
        var ceiling = FrameBands.BeatCeiling(opportunity);
        var (budgetMin, budgetMax) = pacing.TargetBeats.Min > ceiling
            ? (1, ceiling)
            : (pacing.TargetBeats.Min, Math.Min(pacing.TargetBeats.Max, ceiling));
        // D-245: the ACT budget counts the pair's acts, not every committed beat. A world frame or an observer watch in
        // the same scene must not spend the encounter's printed budget (session 2f921cd8: the last-guest frame took the
        // second act beat, the brief printed 0 left, and the observer watch filled the beat the pair's act had lost).
        var actBeats = frame.ActBeatsInScene is { } trackedActs ? trackedActs : frame.BeatsCommittedInScene;
        // D-245 counts the pair's ACT beats against the scene's budget. D-368 uses the same ENCOUNTER budget the selector
        // uses, not the interrupting beat's place/window budget (session 668beaf9 step 16: the world beat in the
        // living-room printed budgetMax 2 / beats-left 1 while the den's open encounter was at 8). The printed scene
        // budget is the same encounter budget so the prompt never says "beat 1 of up to 2" beside "7 beats left".
        int beatsBudget;
        if (frame.EncounterActBudget is { } encounterBudget)
        {
            beatsBudget = encounterBudget;
            budgetMax = encounterBudget;
            budgetMin = Math.Min(budgetMin, encounterBudget);
        }
        else
        {
            beatsBudget = budgetMax;
        }

        // The scene may outlive its printed budget. Remaining clamps to 0 for display (SCENE-FRAMING §D.13) and never
        // closes the scene on it.
        var beatsRemaining = EncounterBudgetAccountant.Remaining(beatsBudget, actBeats);

        var beatNumber = frame.BeatsCommittedInScene + 1;

        // ── Cover, audibility, exposure. Three separate readings (decision 28): a cover hides, it does not muffle. ──
        // S3 PRECEDENCE: the concealment BAND is the state when the dimension exists, and the recorded cover kind's lift
        // when it does not. State wins because it is what the frame events write; the cover kind is the label and the
        // pre-S3 fallback. A cover kind can never contradict the state: the content beats write both together.
        var coverKind = frame.ExposureContext is { } coverContext
            ? (string.IsNullOrWhiteSpace(coverContext.CoverKind) ? "none" : coverContext.CoverKind!)
            : string.IsNullOrWhiteSpace(frame.CoverKind) ? "none" : frame.CoverKind!;
        var pairConcealed = frame.ExposureContext is { } pairContext
            ? pairContext.PairConcealed
            : frame.PairConcealed;
        var coverLift = FrameBands.LiftOf(coverKind);
        // D-463: the room-graph cover is the pair's real cover when they have not chosen one. Its band is the room's own
        // least-occluded line to their vantage (the garden path sees the bench, so Partly), and it is at least as strong
        // as the pair's dyad concealment reading; it must not be overridden by that low felt reading.
        var roomCover = frame.ExposureContext is { RoomCover: true };
        var roomBand = roomCover ? FrameBands.BandOf(coverLift) : (ConcealmentBand?)null;
        var stateBand = frame.ConcealmentReading is { } concealmentReading
            ? FrameBands.Concealment(concealmentReading)
            : (ConcealmentBand?)null;
        var concealmentBand = ResolveConcealmentBand(stateBand, roomBand, frame.PairAlone, pairConcealed, coverLift);
        var limit = FrameBands.Lift(placeLimit, FrameBands.LiftOf(concealmentBand));
        // S3: audibility is the dyad's noise floored by the place's sound (a loud room hides sound) when noise exists;
        // the S2 sound-plus-heat reading is the fallback when the dimension is absent.
        var audibility = FrameBands.Audibility(placeSound, frame.NoiseReading, frame.Rung);
        // The band the brief PRINTS as the dyad's noise: the state band when it exists, and (for a pre-S3 frame) the
        // audibility the S2 brief already read, so the analyser column is never blank or invented.
        var noiseBand = frame.NoiseReading is { } noiseReading ? FrameBands.Noise(noiseReading) : audibility;
        // A SINGHTLINE is a place the room can see into: the public rooms (privacy <= 33). A private room is not a
        // sightline even when its door can open - the door is the interruption reading, not the exposure one.
        var plainSight = place.Privacy <= 33m;
        var exposure = Exposure(plainSight, concealmentBand, limit);
        // D-239 (2026-12-08): the room's own facade geometry. When the scene kind is facade and the picked act has a
        // cover zone that hides its contact from a vantage the husband occupies, the pair are not in PLAIN sight: the
        // exposure reading drops from seen to glimpsed. The room describes; it never chooses the beat or refuses one.
        // D-460 (2026-12-18): the audience is the husband AND any visible other people present, and the family is the
        // D-242 capacity match (a kiss/neck needs a face-hiding cover, a lap-level cover cannot hide it).
        var facadeFamily = frame.Selected is { } picked
            ? (FacadeCover.IsCoverTakeBeat(picked) ? RoomGraph.WarmUpFamily : RoomGraph.FacadeFamily(picked.Payload))
            : null;
        // D-242 (2026-12-08, operator's facade brainstorm): A FINISH IN A FACADE is hidden by the cover of the act it
        // ends, so the finish reads the open act's family (the manual/oral/penetrative act in progress) rather than its
        // own null. The finish can then be glimpsed (and the verifier's facade sightline can judge it) when the cover
        // fits the act - the brainstorm's "a finish is rare, not restricted" (the mouth under the blanket, the bar wall).
        if (facadeFamily is null
            && frame.Selected is { } finish
            && finish.Payload.Tags.Contains("finish", StringComparer.Ordinal))
        {
            facadeFamily = OpenActFamily(frame);
        }
        // The verifier's facade check only applies to a CONTACT beat: an approach inside a facade scene is not a facade
        // act and needs no cover.
        var contactAct = frame.Selected is { } beat
            && (ActRungs.CodeOf(beat.Payload) is not null
                || beat.Payload.Tags.Contains("finish", StringComparer.Ordinal));
        var isCoverTake = frame.Selected is { } coverTakeBeat && FacadeCover.IsCoverTakeBeat(coverTakeBeat);
        var audienceRoles = new List<string>(2);
        if (frame.Situation?.Kind == ActSituationKind.Facade)
        {
            audienceRoles.Add(DramaRoles.Husband);
            if (frame.PresentDisplayNames.Count > 0)
            {
                audienceRoles.Add("guests");
            }
        }
        else if (isCoverTake)
        {
            if (frame.PresentDisplayNames.Count > 0)
            {
                audienceRoles.Add("guests");
            }
            else if (place.Vantages is { Count: > 0 })
            {
                foreach (var vantage in place.Vantages)
                {
                    foreach (var role in vantage.OccupiedBy)
                    {
                        if (!audienceRoles.Contains(role, StringComparer.Ordinal))
                        {
                            audienceRoles.Add(role);
                        }
                    }
                }
            }
        }

        var coveredParticipantCount = frame.PrincipalAgentIds.Count < 2 ? 2 : frame.PrincipalAgentIds.Count;
        var facadeSightline = (frame.Situation?.Kind == ActSituationKind.Facade || isCoverTake)
            && facadeFamily is not null
            && audienceRoles.Count > 0
            ? RoomGraph.ReadFacadeForAudience(
                place,
                audienceRoles,
                facadeFamily,
                coveredParticipantCount,
                frame.MaxCoverDiscoverRisk,
                frame.PinnedCoverZoneId)
            : null;
        if (facadeSightline is not null && exposure == ExposureBand.Seen)
        {
            exposure = ExposureBand.Glimpsed;
        }
        var walkIn = frame.ExposureContext is { } entryContext ? entryContext.WalkIn : place.WalkIn is true;
        var interruption = Interruption(traffic, walkIn, audibility, concealmentBand, frame.BeatsCommittedInScene, budgetMax, frame.MaritalRoomRisk);
        var urgency = Urgency(opportunity, traffic, discretion, frame.BeatsCommittedInScene, pacing.TargetBeats.Max);
        var (windowMove, coverEvent) = Movers(frame.Facts, frame.PrincipalAgentIds, frame.HasOpenScene, frame.SceneOpenedAtStepIndex);
        var (recording, recordingDetail) = Recording(frame.Facts, frame.PrincipalAgentIds);

        // ── Willingness: the ADMITTED set, read out of the storylets the selector already admitted (never re-evaluated). ──
        var admitted = frame.FinishMoves is { Count: > 0 } moves
            ? ReadAdmitted(moves)
            : ReadAdmitted(frame.AdmittedStorylets);
        var placeActs = FrameBands.ActFamilies
            .Where(act => FrameBands.Hosts(place, limit, act))
            .ToList();
        var allowedActs = placeActs.Where(act => admitted.Acts.Contains(act, StringComparer.Ordinal)).ToList();
        var excludedActs = admitted.Acts
            .Where(act => !allowedActs.Contains(act, StringComparer.Ordinal))
            .Select(act => $"{act} ({WhyNotAct(place, limit, act)})")
            .ToList();

        var (allowedPositions, excludedPositions) = Positions(place, limit, admitted.Positions);
        var (allowedFinishes, excludedFinishes) = Finishes(place, limit, admitted.Finishes);

        var clauses = Clauses(limit, audibility, discretion, plainSight && !pairConcealed);

        // STEP 10: the day summaries the committed facts carry. Empty on a single-chapter span (the Party has no day
        // facts), so the frame is unchanged for every pre-existing scenario and fixture.
        IReadOnlyList<string> days;
        if (frame.Facts is { } frameFacts)
        {
            days = DreamGenClone.Domain.RolePlay.Drama.Journal.DayCycle.RecentSummaries(
                frameFacts,
                DreamGenClone.Domain.RolePlay.Drama.Journal.DayCycle.PromptSummaryWindow);
        }
        else
        {
            days = [];
        }

        return new SceneBrief(
            environment.Id,
            environment.Label,
            FrameBands.Name(opportunity),
            pacing.Mode.ToString(),
            Density(pacing.StagesPerBeat),
            // The scene identity is the boundary's own number: the open scene, or the number this beat would open.
            frame.SceneNumber,
            beatNumber,
            budgetMin,
            budgetMax,
            beatsRemaining,
            pacing.StagesPerBeat.Min,
            pacing.StagesPerBeat.Max,
            FrameBands.Name(urgency),
            FrameBands.Name(interruption),
            FrameBands.Name(exposure),
            FrameBands.Name(limit),
            coverKind,
            FrameBands.Name(coverLift),
            FrameBands.Name(audibility),
            BeliefHeader(frame),
            allowedActs,
            excludedActs,
            allowedPositions,
            excludedPositions,
            allowedFinishes,
            excludedFinishes,
            placeActs,
            clauses,
            admitted.Source,
            Notes(place, frame),
            FrameBands.Name(concealmentBand),
            FrameBands.Name(noiseBand),
            windowMove,
            coverEvent,
            recording,
            recordingDetail,
            frame.MaritalRoomRisk,
            frame.ThemeCondition,
            days,
            // D-142: the derived scene kind, carried into the plan so the contract, the prompt and a replay read one value.
            frame.Situation,
            // D-157: the three-state scene identity. `HasOpenScene` is the truth for "mid-scene"; `OpensScene` is the beat
            // that starts one. The legacy `SceneNumber > 0` test is gone from the brief for exactly that reason.
            frame.HasOpenScene,
            frame.OpensScene,
            // D-158: on the beat that opens a scene after a finish, say how long ago the encounter ended.
            AftermathNote(frame),
            // 2026-12-02 (THE STAGING IS DATA): the place's authored surfaces, so an act beat's staging can pick a
            // position the room can host instead of one the writer invents.
            place.Surfaces,
            // D-239: the room's facade sightline for this beat (null when the kind is not facade or the room hides nothing).
            facadeSightline,
            // D-239: whether the picked beat is a contact act, so the verifier does not demand cover for an approach.
            contactAct,
            // D-251: the plan's place label, so the page is bound to this place.
            place.Label,
            // D-368: the open encounter's resolved budget and kind, so a world beat cannot re-derive either.
            frame.EncounterActBudget,
            frame.EncounterSituation);
    }

    /// <summary>
    /// D-242 (2026-12-08): the family of the act in progress, read from the newest <c>intimacy-step</c> code in the
    /// frame's facts. A finish in a facade reads this because a finish has no family of its own; the cover must hide the
    /// act it ends for the finish to be a plausible facade beat.
    /// </summary>
    private static string? OpenActFamily(SceneFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Facts is not { } facts)
        {
            return null;
        }

        string? code = null;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && fact.Args.TryGetValue("code", out var value)
                && value is string text
                && text.Length > 0)
            {
                code = text;
            }
        }

        return RoomGraph.FacadeFamilyForCode(code);
    }

    /// <summary>
    /// D-158 (2026-12-01): the gap sentence a scene-opening beat carries after a finish — the newest finish naming the
    /// planned pair, in STORY minutes, from the plan's own clock. Null when the beat is not opening a scene, the caller
    /// supplied no clock (a fixture), or no finish names the pair; the sentence never invents a time it was not given.
    /// </summary>
    internal static string? AftermathNote(SceneFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (!frame.OpensScene || frame.Facts is null || frame.ClockMinute <= 0)
        {
            return null;
        }

        var principals = new HashSet<string>(frame.PrincipalAgentIds, StringComparer.Ordinal);
        if (principals.Count < 2)
        {
            return null;
        }

        Fact? newest = null;
        foreach (var fact in frame.Facts)
        {
            if (!string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var first)
                || !fact.Args.TryGetValue("b", out var second)
                || first is not string a
                || second is not string b
                || !principals.Contains(a)
                || !principals.Contains(b))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        if (newest is null)
        {
            return null;
        }

        var minutes = frame.ClockMinute - newest.ClockMinute;
        if (minutes <= 0)
        {
            return "The last encounter ended moments ago.";
        }

        return $"The last encounter ended {minutes} minute{(minutes == 1 ? string.Empty : "s")} ago.";
    }

    // ── Environment selection ────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The environment in force for this beat: the FIRST declared environment whose <c>when</c> predicate is true over the
    /// committed state. The scenario's <c>defaultEnvironmentId</c> is a load-time guarantee, not a runtime fallback: it
    /// must name an environment declared LAST with a literal <c>true</c> predicate, so a match always exists. A setup that
    /// cannot say which environment it is in is a load error (the validator), and a runtime with no match is a named
    /// <c>DRAMA-CFG-002</c> rather than a silent default.
    /// </summary>
    public static ScenarioEnvironment SelectEnvironment(ScenarioSetup setup, ICelState state)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(state);

        var environments = setup.Environments;
        if (environments is null || environments.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='ScenarioSetup' field 'environments': the scenario declares none. The catalog rejects this at load; "
                + "the frame never invents an ambient state to fall back on.");
        }

        foreach (var environment in environments)
        {
            var expression = CelParser.Parse(environment.When);
            if (CelEvaluator.Evaluate(expression, state, EmptyBindings) is true)
            {
                return environment;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='ScenarioSetup' field 'environments': no environment's 'when' predicate is true for this beat and the "
            + "scenario declares no default that matches. The default environment must be declared last with 'when' = "
            + "true (SCENE-FRAMING DESIGN E.1(b)); the frame never falls back to a silent default.");
    }

    private static readonly SortedDictionary<string, object> EmptyBindings = new(StringComparer.Ordinal);

    // ── The admitted set ─────────────────────────────────────────────────────────────────────────────────────

    private sealed record Admitted(
        IReadOnlyList<string> Acts,
        IReadOnlyList<string> Positions,
        IReadOnlyList<string> Finishes,
        IReadOnlyList<string> Source);

    /// <summary>
    /// The finish options the willingness model already admitted, read from each admitted storylet's own planned
    /// <c>finish</c> effect. This is a READ of the gate's output: no precondition is evaluated here and no tier is
    /// computed, so the brief cannot disagree with the selector about who is willing.
    /// </summary>
    /// <summary>
    /// THE ADMITTED SET FROM THE MOVE CATALOG (2026-11-30, D-146): the acts each move can follow, its landing place, and no
    /// position (positions are a finishing-beat concept the move catalog does not carry; the brief prints none).
    /// </summary>
    private static Admitted ReadAdmitted(IReadOnlyList<FinishMove> moves)
    {
        var acts = new List<string>();
        var finishes = new List<string>();
        foreach (var move in moves)
        {
            foreach (var act in move.Acts)
            {
                Add(acts, act);
            }

            Add(finishes, move.Key);
        }

        return new Admitted(acts, [], finishes, ["move-catalog"]);
    }

    private static Admitted ReadAdmitted(IReadOnlyList<StoryletEntry> storylets)
    {
        var acts = new List<string>();
        var positions = new List<string>();
        var finishes = new List<string>();
        var source = new List<string>();

        foreach (var storylet in storylets)
        {
            var planned = PlannedFinish(storylet);
            if (planned is null)
            {
                continue;
            }

            source.Add(storylet.Id);
            Add(acts, planned.Value.Act);
            Add(positions, planned.Value.Position);
            Add(finishes, planned.Value.Place);
        }

        return new Admitted(acts, positions, finishes, source);
    }

    /// <summary>
    /// The literal a place expression opens with: the first <c>whenTrue</c> of a conditional chain (the primary landing),
    /// or the expression itself when it is already a literal.
    /// </summary>
    private static CelExpression FirstLiteral(CelExpression expression)
    {
        var current = expression;
        while (current is CelConditional conditional)
        {
            current = conditional.WhenTrue;
        }

        return current;
    }

    /// <summary>One admitted storylet's planned finish: the act, place and position its own effect writes.</summary>
    private static (string Act, string Place, string Position)? PlannedFinish(StoryletEntry storylet)    {
        foreach (var effect in storylet.Payload.Effects)
        {
            if (CelParser.Parse(effect) is not CelCall call
                || call.Target is not CelIdentifier name
                || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
                || call.Arguments.Count < 2
                || call.Arguments[0].Value is not CelString factType
                || !string.Equals(factType.Value, "finish", StringComparison.Ordinal)
                || call.Arguments[1].Value is not CelObject args)
            {
                continue;
            }

            string? act = null;
            string? place = null;
            string? position = null;
            foreach (var field in args.Fields)
            {
                // THEMES-IGNITE / FINISH-VARIATION (2026-11-21): the place is now a per-scene rotation expression
                // (`count(finish) == 0 ? 'On Thighs' : ...`), so the brief reads the PRIMARY branch it opens with; the
                // committed value is the plan's (StepPlan.FinishPlace), which evaluates the same expression.
                var value = field.Value is CelConditional conditional ? FirstLiteral(conditional) : field.Value;
                if (value is not CelString text)
                {
                    continue;
                }

                switch (field.Name)
                {
                    case "act":
                        act = text.Value;
                        break;
                    case "place":
                        place = text.Value;
                        break;
                    case "position":
                        position = text.Value;
                        break;
                }
            }

            if (act is not null && place is not null)
            {
                if (position is null)
                {
                    return (act, place, string.Empty);
                }

                return (act, place, position);
            }
        }

        return null;
    }

    // ── The readings ─────────────────────────────────────────────────────────────────────────────────────────

    private static ConcealmentBand ResolveConcealmentBand(
        ConcealmentBand? stateBand,
        ConcealmentBand? roomBand,
        bool pairAlone,
        bool pairConcealed,
        CoverLift coverLift)
    {
        if (stateBand is { } readBand)
        {
            if (roomBand is { } coverBand && readBand < coverBand)
            {
                return coverBand;
            }

            return readBand;
        }

        if (roomBand is { } roomCoverBand)
        {
            return roomCoverBand;
        }

        if (pairAlone)
        {
            return ConcealmentBand.Hidden;
        }

        if (pairConcealed)
        {
            return FrameBands.BandOf(coverLift);
        }

        return ConcealmentBand.Exposed;
    }

    private static ExposureBand Exposure(
        bool plainSight,
        ConcealmentBand concealment,
        UndressLimit limit)
    {
        if (concealment == ConcealmentBand.Hidden)
        {
            return ExposureBand.Safe;
        }

        if (concealment == ConcealmentBand.Partly)
        {
            return ExposureBand.Glimpsed;
        }

        return plainSight || limit == UndressLimit.Full ? ExposureBand.Seen : ExposureBand.Glimpsed;
    }

    private static InterruptionBand Interruption(
        TrafficBand traffic,
        bool walkIn,
        SoundBand audibility,
        ConcealmentBand concealment,
        int beatsCommitted,
        int budgetMax,
        bool maritalRoomRisk)
    {
        var score = (int)traffic;
        if (walkIn)
        {
            score++;
        }

        // 2026-11-21: the marriage bed with her husband one door away is a higher interruption risk than the same room
        // with nobody in the house: he can come to it at any moment, and the brief says so.
        if (maritalRoomRisk)
        {
            score++;
        }

        // S3: audibility is read from the dyad's noise (floored by the place) instead of the beat's heat; a carrying
        // sound is worth one band, a muffled one adds nothing on its own (the hallway's problem is that it carries).
        if (audibility == SoundBand.Carries)
        {
            score++;
        }

        // The cover the pair actually hold reduces the odds; being exposed adds the band a concealed pair does not have.
        if (concealment == ConcealmentBand.Exposed)
        {
            score++;
        }
        else if (concealment == ConcealmentBand.Partly)
        {
            score += 0;
        }

        if (beatsCommitted >= budgetMax)
        {
            score++;
        }

        return score switch
        {
            <= 1 => InterruptionBand.Low,
            <= 3 => InterruptionBand.Moderate,
            <= 5 => InterruptionBand.High,
            _ => InterruptionBand.Imminent,
        };
    }

    private static UrgencyBand Urgency(
        OpportunityBand opportunity,
        TrafficBand traffic,
        DiscretionLevel discretion,
        int beatsCommitted,
        int pacingMax)
    {
        var urgency = opportunity switch
        {
            OpportunityBand.Brief => UrgencyBand.Now,
            OpportunityBand.Some => UrgencyBand.Pressing,
            OpportunityBand.Long => UrgencyBand.Soft,
            _ => UrgencyBand.None,
        };

        if (traffic == TrafficBand.High)
        {
            urgency = Raise(urgency);
        }

        if (discretion == DiscretionLevel.Critical)
        {
            urgency = Raise(urgency);
        }

        if (beatsCommitted > pacingMax / 2)
        {
            urgency = Raise(urgency);
        }

        return urgency;
    }

    private static UrgencyBand Raise(UrgencyBand urgency)
        => urgency == UrgencyBand.Now ? UrgencyBand.Now : (UrgencyBand)((int)urgency + 1);

    private static (IReadOnlyList<string> Allowed, IReadOnlyList<string> Excluded) Positions(
        LocationDefinition place,
        UndressLimit limit,
        IReadOnlyList<string> admitted)
    {
        var allowed = new List<string>();
        var excluded = new List<string>();
        foreach (var position in admitted)
        {
            var rule = FrameBands.Positions.FirstOrDefault(candidate =>
                string.Equals(candidate.Key, position, StringComparison.Ordinal));
            if (rule is null)
            {
                // A position the pack names but this table does not know: the place cannot be said to host it.
                excluded.Add($"{position} (this place's surfaces are not modelled for it)");
                continue;
            }

            var surfaceOk = FrameBands.HasAny(place.Surfaces, rule.Surfaces);
            var actOk = rule.HostedActs.Any(act => FrameBands.Hosts(place, limit, act));
            if (surfaceOk && actOk)
            {
                allowed.Add(position);
            }
            else
            {
                excluded.Add($"{position} ({(!surfaceOk ? "no " + FrameBands.List(rule.Surfaces, "surface") + " here" : "the acts it needs are not possible here")})");
            }
        }

        return (allowed, excluded);
    }

    private static (IReadOnlyList<string> Allowed, IReadOnlyList<string> Excluded) Finishes(
        LocationDefinition place,
        UndressLimit limit,
        IReadOnlyList<string> admitted)
    {
        var allowed = new List<string>();
        var excluded = new List<string>();

        // NO LANDING IS FORBIDDEN BY THE MOMENT (2026-11-30, operator: remove it). S3's "a brief window forbids an inside
        // finish, there is no time to deal with the aftermath" was the last rule of this class: it made a twenty-minute
        // window carry a must-not about where he could come. The window is a duration the writer paces; it is not a
        // prohibition, and the mess is part of the scene rather than a reason to ban it.
        foreach (var finish in admitted)
        {
            if (FrameBands.HostsFinish(place, limit, finish, out var reason))
            {
                allowed.Add(finish);
                continue;
            }

            excluded.Add($"{finish} ({reason})");
        }

        return (allowed, excluded);
    }

    private static string WhyNotAct(LocationDefinition place, UndressLimit limit, string act)
    {
        if (string.Equals(act, "penetrative", StringComparison.Ordinal))
        {
            return limit == UndressLimit.None
                ? "nothing below the waist comes off here"
                : "no surface to be against or on";
        }

        return "the place does not host it";
    }

    // ── The frame state (S3) ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads one of the three frame dimensions for a pair, or null when it is absent. It resolves the SAME keys the CEL
    /// reader does — the ordinal-sorted key first (all three are symmetric), then the exact direction, then the reverse —
    /// but it NEVER throws: a missing dimension is a pre-S3 frame, and the brief must fall back to the authored reading
    /// rather than fail a step (SCENE-FRAMING DESIGN E.2: "a missing dimension must not throw").
    /// </summary>
    public static decimal? ReadDyadReading(
        IReadOnlyDictionary<string, DyadRuntime> dyads,
        string a,
        string b,
        string dimension)
    {
        ArgumentNullException.ThrowIfNull(dyads);
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return null;
        }

        var orderedKey = string.CompareOrdinal(a, b) <= 0 ? $"{a}|{b}" : $"{b}|{a}";
        if (dyads.TryGetValue(orderedKey, out var ordered) && ordered.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        if (dyads.TryGetValue($"{a}|{b}", out var exact) && exact.Dims.TryGetValue(dimension, out value))
        {
            return value;
        }

        if (dyads.TryGetValue($"{b}|{a}", out var reversed) && reversed.Dims.TryGetValue(dimension, out value))
        {
            return value;
        }

        return null;
    }

    // ── The recorded events (S3): what moved the window and the cover ────────────────────────────────────────

    /// <summary>
    /// The newest <c>opportunity-change</c> and <c>cover-change</c> facts of THIS scene, as the line the writer reads.
    /// The brief prints events, not just numbers (SCENE-FRAMING DESIGN §D.4/E.3): a window that shrank mid-scene says so,
    /// and a cover that was taken or lost says which. Only facts at or after the scene's opening step count, so a mover
    /// from an earlier encounter cannot be presented as this one's; a fact is pair-scoped when it names the pair (an
    /// <c>opportunity-change</c> may name nobody, which is what an environment event looks like).
    /// </summary>
    private static (string? WindowMove, string? CoverEvent) Movers(
        IReadOnlyList<Fact>? facts,
        IReadOnlyList<string> principals,
        bool hasOpenScene,
        int openedAtStepIndex)
    {
        if (facts is null || facts.Count == 0 || !hasOpenScene || principals.Count == 0)
        {
            return (null, null);
        }

        Fact? window = null;
        Fact? cover = null;
        foreach (var fact in facts)
        {
            if (fact.StepIndex < openedAtStepIndex || !IsPairFact(fact, principals))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "opportunity-change", StringComparison.Ordinal))
            {
                window = fact;
            }
            else if (string.Equals(fact.FactTypeId, "cover-change", StringComparison.Ordinal))
            {
                cover = fact;
            }
        }

        return (window is null ? null : WindowMove(window), cover is null ? null : CoverMove(cover));
    }

    private static bool IsPairFact(Fact fact, IReadOnlyList<string> principals)
    {
        if (!fact.Args.TryGetValue("a", out var a) || a is not string first
            || !fact.Args.TryGetValue("b", out var b) || b is not string second)
        {
            // A world event names nobody; it is still about this pair's window.
            return true;
        }

        foreach (var principal in principals)
        {
            if (!string.Equals(principal, first, StringComparison.Ordinal)
                && !string.Equals(principal, second, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// S4: the RECORDING axis. A <c>recorded</c> fact naming this pair is a standing proposition — it does not expire with
    /// the beat, the scene or even the location — so the read is over the whole committed history and the NEWEST one
    /// wins (a second recording supersedes the first as a statement of what exists). The detail is the <c>how</c> key
    /// only: the holder's id would be noise on a one-line report, and the fact itself carries it.
    /// </summary>
    private static (string Recording, string? Detail) Recording(
        IReadOnlyList<Fact>? facts,
        IReadOnlyList<string> principals)
    {
        if (facts is null || facts.Count == 0 || principals.Count == 0)
        {
            return ("none", null);
        }

        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "recorded", StringComparison.Ordinal)
                && IsRecordingOf(fact, principals))
            {
                newest = fact;
            }
        }

        if (newest is null)
        {
            return ("none", null);
        }

        var how = newest.Args.TryGetValue("how", out var value) && value is string kind ? kind : "recording";
        return ("present", how);
    }

    /// <summary>
    /// Whether a <c>recorded</c> fact is about the pair. Both named subjects must be principals (in either order), and a
    /// fact naming nobody is about the pair too. It is deliberately NOT <see cref="IsPairFact"/>: that asks "does this
    /// fact name EVERY principal", which is right for a pair-only event and wrong here, because a beat staged through the
    /// husband binds three principals and the recording names only the pair.
    /// </summary>
    private static bool IsRecordingOf(Fact fact, IReadOnlyList<string> principals)
    {
        if (!fact.Args.TryGetValue("a", out var a) || a is not string first
            || !fact.Args.TryGetValue("b", out var b) || b is not string second)
        {
            return true;
        }

        return principals.Contains(first, StringComparer.Ordinal)
            && principals.Contains(second, StringComparer.Ordinal);
    }

    private static string WindowMove(Fact fact)
    {
        var to = fact.Args.TryGetValue("to", out var value) && value is string band ? band : "changed";
        var why = fact.Args.TryGetValue("why", out var reason) && reason is string key ? WhyPhrase(key) : "something moved it";
        return $"{why}; the window is now {to}";
    }

    private static string WhyPhrase(string why) => why switch
    {
        "phone-message" => "a message on her phone",
        "last-guest-left" => "the last guest has gone",
        "husband-left" => "he has gone out",
        "speech-announced" => "a speech is being announced",
        "car-pulled-in" => "a car has pulled into the drive",
        "near-miss" => "someone nearly saw them",
        "approach" => "someone is coming toward the room",
        "lock-turned" => "a key has turned in the lock",
        _ => why.Replace('-', ' '),
    };

    private static string CoverMove(Fact fact)
    {
        var to = fact.Args.TryGetValue("to", out var value) && value is string kind ? kind : "none";
        var how = fact.Args.TryGetValue("how", out var method) && method is string word ? word : "changed";
        return $"{how} ({to})";
    }

    // ── The enforceable half (the four clauses) ──────────────────────────────────────────────────────────────

    /// <summary>
    /// The four must-not clauses — the only part of the brief the verifier can check. Each is authored as the FORBIDDEN
    /// PHRASE (the pack's must-not convention), not as a rule sentence, so the deterministic verifier's content-word
    /// match has something to match: "naked" fires when the prose undresses her where she may not be, "someone heard"
    /// when the prose says they were heard, "in plain sight" when it stages them uncovered in a public place, and
    /// "spilling inside her" when it ends the scene in the one place the room forbids.
    /// </summary>
    private static IReadOnlyList<string> Clauses(
        UndressLimit limit,
        SoundBand audibility,
        DiscretionLevel discretion,
        bool plainSight)
    {
        var clauses = new List<string>(4);
        if (limit == UndressLimit.None)
        {
            clauses.Add(NakedClause);
        }
        else if (limit == UndressLimit.Partial)
        {
            clauses.Add(FullyNakedClause);
        }

        if (audibility == SoundBand.Carries && discretion == DiscretionLevel.Critical)
        {
            clauses.Add(OverheardClause);
        }

        if (plainSight)
        {
            clauses.Add(PlainSightClause);
        }

        return clauses;
    }

    /// <summary>
    /// The belief header. It is built from the SAME visible presence list the scene's PRESENT section renders, so it can
    /// never name an agent PRESENT omits (SCENE-FRAMING A.4/D.8): a watcher who is elsewhere, or concealed from the room,
    /// is not in it and is not named. The pair's belief may still be wrong in the engine's eyes — that disagreement is the
    /// point — but it cannot contradict the scene it is printed on.
    /// </summary>
    private static string BeliefHeader(SceneFrame frame)
    {
        // The orchestrator passes the names of the visible present agents BEYOND the staged pair; an empty list means the
        // pair are the only people the scene's PRESENT section names.
        var others = new List<string>();
        foreach (var name in frame.PresentDisplayNames)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                others.Add(name);
            }
        }

        // A1/A5 (2026-11-28, session 4b579265): THE HEADER IS NOT ADDRESSED TO ONE PERSON. The prompt is a SCENE with
        // several people in it, and `## PRESENT` already names them, so any sentence built around "you" and "alone" is a
        // claim the same frame contradicts — first "you are alone" (D-016's round), then "no one else is in this room"
        // (beat 1 of the audit session: PRESENT listed Becky AND Ken under exactly that line). It is now a neutral list
        // that cannot imply an absent principal, and it is OMITTED entirely when the pair are the only people present,
        // because then `## PRESENT` has already said everything true.
        return others.Count switch
        {
            0 => string.Empty,
            1 => "Also here: " + others[0] + ".",
            _ => "Also here: " + string.Join(", ", others) + ".",
        };
    }

    private static IReadOnlyList<string> Notes(LocationDefinition place, SceneFrame frame)
    {
        var notes = new List<string>(2);
        if (frame.OpportunityReading is null && frame.ConcealmentReading is null && frame.NoiseReading is null)
        {
            // Only a pre-S3 frame (a legacy journal, a fixture, a pair genesis never seeded) reaches this.
            notes.Add("the window is read from the authored place and environment; no dyad frame state is recorded");
        }
        else
        {
            notes.Add("the window and the cover are read from the pair's own state where it exists; the authored bands are the fallback");
        }

        if (frame.Rung >= 4 && frame.NoiseReading is null)
        {
            notes.Add("audibility is read from the place's sound and this beat's heat; no dyad noise is recorded");
        }

        if (place.WalkIn is null)
        {
            notes.Add("the place declares no walk-in reading");
        }

        if (frame.MaritalRoomRisk)
        {
            notes.Add("the recorded place is the marriage bed and her husband is in the house: the interruption reading includes the door");
        }

        return notes;
    }

    private static string Density(BeatRange stagesPerBeat)
        => stagesPerBeat.Max <= 1 ? "one stage in this beat"
            : stagesPerBeat.Max <= 3 ? "two or three stages in this beat"
            : "several stages in this beat";

    private static void Add(List<string> target, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !target.Contains(value, StringComparer.Ordinal))
        {
            target.Add(value);
        }
    }

    private static T Require<T>(string? authored, string field, string placeId)
        where T : struct, Enum
    {
        if (Enum.TryParse<T>(authored, ignoreCase: true, out var value) && Enum.IsDefined(value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Location '{placeId}' field '{field}': '{authored ?? "(absent)"}' is not one of the authored values "
            + $"({string.Join(", ", Enum.GetNames<T>().Select(name => name.ToLowerInvariant()))}). The catalog rejects this "
            + "at load; the brief never defaults an affordance.");
    }
}
