using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The seven inputs of one scene brief (SCENE-FRAMING DESIGN A.1/E.4). One immutable record assembled by the orchestrator
/// immediately before the contract is built; the brief builder is a pure function of it.
/// <para>
/// The fields are exactly the layers the design names: the PLACE (authored), the ENVIRONMENT (authored declaration,
/// resolved to the first matching entry), the WINDOW (the environment's and the place's opportunity bands), WILLINGNESS
/// (the storylets the selector already admitted — read, never re-evaluated), BELIEF (the visible presence list), PACING
/// (the operator's granularity and its authored budget) and the already-committed BEATS of this scene.
/// </para>
/// </summary>
public sealed record SceneFrame(
    ScenarioSetup Setup,
    LocationDefinition Place,
    ScenarioEnvironment Environment,
    PacingBudget Pacing,
    IReadOnlyList<StoryletEntry> AdmittedStorylets,
    IReadOnlyList<string> PrincipalAgentIds,
    IReadOnlyList<string> PresentDisplayNames,
    bool HasOpenScene,
    int SceneNumber,
    int BeatsCommittedInScene,
    int Rung,
    string? CoverKind,
    bool PairConcealed,
    /// <summary>
    /// S3: the pair's <c>dyad.opportunity</c> reading (0-100), or null when the dimension is absent (a legacy session, a
    /// fixture, a pair genesis never seeded). A missing dimension is NOT an error: the brief falls back to the authored
    /// environment band exactly as S2 read it, so an old journal renders the same brief it always did.
    /// </summary>
    decimal? OpportunityReading = null,
    /// <summary>S3: the pair's <c>dyad.concealment</c> reading (0-100), or null to fall back to the cover fact's lift.</summary>
    decimal? ConcealmentReading = null,
    /// <summary>S3: the pair's <c>dyad.noise</c> reading (0-100), or null to fall back to the S2 sound-plus-heat reading.</summary>
    decimal? NoiseReading = null,
    /// <summary>
    /// S3: the committed facts the frame reads its recorded events from (<c>cover-change</c>, <c>opportunity-change</c>).
    /// The brief prints what MOVED, so a mid-scene window change is visible in the writer's prompt, not just in a number.
    /// </summary>
    IReadOnlyList<Fact>? Facts = null,
    /// <summary>S3: the step this pair's open scene started at, so a mover from an EARLIER scene is not printed as this one's.</summary>
    int SceneOpenedAtStepIndex = 0,
    /// <summary>
    /// 2026-11-21: the recorded place is the marriage bed and her husband is one door away (the affair's place ranking
    /// chose it deliberately). The brief prints the door risk and raises the interruption reading; it never withholds
    /// the place or changes a clause.
    /// </summary>
    bool MaritalRoomRisk = false,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the condition a mid-scene <c>scene-transforming</c> theme added to this scene ("someone
    /// is watching"). The scene's own contract still runs; this is ADDITIVE, printed in the brief and appended to every
    /// position's must-include, never a replacement for the scene's contract.
    /// </summary>
    string? ThemeCondition = null,
    /// <summary>
    /// D-142 (spec v2 §1/§2): the scene kind this beat is in, already derived from the journal facts by the caller
    /// (<see cref="ActSituationDerivation.Derive"/>) — the frame never re-derives it, so the kind the brief prints, the
    /// kind the contract keys its act-in-progress rule on and the kind the plan journals are one value. Required: the
    /// builder fails fast when it is absent, because the contract's suppression rule cannot be built without it.
    /// </summary>
    ActSituation? Situation = null,
    /// <summary>
    /// THE FINISHING MOVES (2026-11-30, D-146): the move catalog the brief derives its admitted acts/positions/places from.
    /// The old source was each finish storylet's own planned <c>finish</c> effect — which the renderers no longer have, so a
    /// pack with the move catalog (every real step) reads here; a fixture that passes none falls back to the storylets' own
    /// effects, which is what a pre-D-146 frame did.
    /// </summary>
    IReadOnlyList<FinishMove>? FinishMoves = null,
    /// <summary>
    /// D-157 (2026-12-01): true when THIS beat opens a new encounter — the pair have no open scene and the selected beat is
    /// an escalation beat (it writes an <c>intimacy-step</c> or is a finish). The frame needs the distinction because
    /// <see cref="HasOpenScene"/> alone cannot describe a beat that is about to open one: a closed pair carries the last
    /// scene's number, which is what made the brief read "the encounter is already open" on a scene's first beat.
    /// </summary>
    bool OpensScene = false,
    /// <summary>
    /// D-157/D-158: the story minute this beat is planned at (the plan's <c>clockStart</c>), so the brief can say how long
    /// ago the last encounter ended. Zero means the caller did not supply a clock (a fixture): no time sentence is printed.
    /// </summary>
    int ClockMinute = 0,
    /// <summary>
    /// CIRCUMSTANCE (2026-12-03): the pair are ALONE at their place — no third party present. The brief reads this as
    /// Hidden concealment, so the place's undress limit lifts: the living-room at 3am with everyone in bed is a window.
    /// </summary>
    bool PairAlone = false,
    /// <summary>
    /// D-239 (2026-12-08): the storylet this beat picked, so the brief can read the act family the room's facade
    /// sightline is judged for. Null on a frame a fixture or a montage builds: the brief then prints no facade reading,
    /// never a guessed act.
    /// </summary>
    StoryletEntry? Selected = null,
    /// <summary>
    /// D-245 (2026-12-08): the pair's <c>intimacy-step</c> beats in the open scene. The act budget and the encounter's
    /// cadence count these, not every committed beat: a world frame or an observer watch sharing the scene must not spend
    /// the encounter's budget. Null on a fixture: the brief then keeps the committed-beat count it was given.
    /// </summary>
    int? ActBeatsInScene = null,
    /// <summary>
    /// D-368 (2026-12-14): the OPEN encounter's resolved act budget. The selector's <c>SceneBudget</c> computes this from
    /// the place/window the scene actually lives in; a world beat in another place may not re-derive a different one.
    /// Null on a standalone/fixture frame, which keeps the pre-D-368 opportunity-band derivation.
    /// </summary>
    int? EncounterActBudget = null,
    /// <summary>
    /// D-368: the OPEN encounter's ActSituation row (kind and finish permission), resolved from the same committed
    /// encounter state as <see cref="EncounterActBudget"/>. Passed together; one without the other is a configuration
    /// error, because the brief has no way to know which kind the budget belongs to.
    /// </summary>
    ActSituation? EncounterSituation = null,
    /// <summary>
    /// D-385 Slice 2: the live place/environment/occupancy/entry/cover reading the exposure gate also consumes. The
    /// orchestrator supplies it for the pair; the brief uses its environment, traffic, walk-in, cover and pair
    /// concealment instead of resolving those readings a second time. Null on a legacy/fixture frame, which keeps the
    /// pre-D-385 frame readings (no production step creates a null context for a pair).
    /// </summary>
    ExposureContext? ExposureContext = null,
    /// <summary>
    /// D-601: configured cover discover-risk ceiling from <c>EngineSettings.exposureRisk.hardCeilings</c>. Null only on
    /// standalone/legacy fixtures that do not supply exposure settings.
    /// </summary>
    decimal? MaxCoverDiscoverRisk = null,
    /// <summary>
    /// D-601: the open facade encounter's committed <see cref="CoverZone.Id"/> in this room, pinning subsequent acts
    /// to the zone the pair already took cover at instead of switching to a second zone mid-encounter.
    /// </summary>
    string? PinnedCoverZoneId = null);

/// <summary>
/// The scene brief: the eight fields and the belief header of SCENE-FRAMING DESIGN A.3, plus the enforceable half of the
/// frame (the <see cref="MustNotClauses"/>) and the reasons each exclusion carries. It is plan data: journalled on the
/// step and compared on replay, never re-derived at render time.
/// <para>
/// Every band is a NAME (the payload's own lower-case spelling) rather than a number, because the design forbids the
/// writer seeing a probability or a duration: <c>urgency</c> is <c>pressing</c>, never <c>0.6</c>, and no field is a
/// clock reading. <see cref="BudgetMin"/>/<see cref="BudgetMax"/> are BEATS, never minutes.
/// </para>
/// </summary>
public sealed record SceneBrief(
    string EnvironmentId,
    string EnvironmentLabel,
    string Opportunity,
    string Pacing,
    string Density,
    int SceneNumber,
    int BeatNumber,
    int BudgetMin,
    int BudgetMax,
    int BeatsRemaining,
    int StagesPerBeatMin,
    int StagesPerBeatMax,
    string Urgency,
    string InterruptionOdds,
    string ExposureOdds,
    string UndressLimit,
    string CoverKind,
    string CoverLift,
    string Audibility,
    string BeliefHeader,
    IReadOnlyList<string> AllowedActs,
    IReadOnlyList<string> ExcludedActs,
    IReadOnlyList<string> AllowedPositions,
    IReadOnlyList<string> ExcludedPositions,
    IReadOnlyList<string> AllowedFinishes,
    IReadOnlyList<string> ExcludedFinishes,
    IReadOnlyList<string> PlaceActs,
    IReadOnlyList<string> MustNotClauses,
    IReadOnlyList<string> AdmissionSource,
    IReadOnlyList<string> Notes,
    /// <summary>S3: the concealment band (exposed / partly / hidden) the brief read and the contract enforced.</summary>
    string Concealment = "exposed",
    /// <summary>S3: the noise band (quiet / muffled / carries) after the place's sound floor.</summary>
    string Noise = "quiet",
    /// <summary>S3: the newest recorded window change in this scene ("brief because a message came"), or null.</summary>
    string? WindowMove = null,
    /// <summary>S3: the newest recorded cover change in this scene ("taken: table" / "failed: none"), or null.</summary>
    string? CoverEvent = null,
    /// <summary>
    /// S4: the RECORDING axis — <c>none</c> or <c>present</c>. A recording is the one proposition that keeps existing after
    /// the moment it records and sees when nobody is in the room, so it is a fourth axis beside cover, audibility and
    /// traffic: cover answers "can a person see them", traffic answers "is a person near", and a camera is indifferent to
    /// both. It is the DIRECTOR's reading (this record is plan data): it is deliberately NOT rendered into the pair's
    /// scene prompt, because a camera they have not found is knowledge they do not have, and the frame may not tell the
    /// writer what they do not know (SCENE-FRAMING DESIGN A.4/D.8).
    /// </summary>
    string Recording = "none",
    /// <summary>S4: who holds the recording and how it was made ("camera, held by Ken"), or null.</summary>
    string? RecordingDetail = null,
    /// <summary>
    /// 2026-11-21: the recorded place is the marriage bed with her husband one door away. Printed as a one-line caution
    /// because the door is the risk, and carried into the contract as the enforceable clause.
    /// </summary>
    bool MaritalRoomRisk = false,
    /// <summary>THEMES-IGNITE: the condition a mid-scene transforming ignition added to the scene, or null.</summary>
    string? ThemeCondition = null,
    /// <summary>
    /// STEP 10 (TIME-AND-OCCASIONS §3.2/§5 "memory"): the one-line summaries of the days already played, oldest first, so
    /// the next day's prose can refer to what came before. It is read from the committed <c>day-summary</c> facts and is
    /// EMPTY for a single-chapter span (the Party has no days). Bounded to the last few days by the builder: a fourteen-day
    /// stay must not grow the frame without limit.
    /// </summary>
    IReadOnlyList<string>? Days = null,
    /// <summary>
    /// D-142 (spec v2 §1/§2): THE SCENE KIND this beat was written under, derived per beat from journal facts and the
    /// authored <c>ActSituation</c> table — <see cref="ActKind"/> is <c>facade</c>, <c>brief</c>, <c>private</c> or
    /// <c>open</c>, and <see cref="ActBudget"/> is how many act beats the kind allows before the matching finish is
    /// promoted. It is plan data, journalled with the plan like every other brief field.
    /// <para>
    /// Null only for a plan written before D-142 (a replay of an older journal, a hand-built fixture). Reading
    /// <see cref="ActKind"/>, <see cref="ActBudget"/> or <see cref="ActFinishAllowed"/> on such a brief THROWS rather than
    /// answering <c>open</c>: the kind is a gate input (it suppresses an act's own clause), and a silent default would be
    /// exactly the fallback the rules forbid. The prompt text simply omits the line for an older plan.
    /// </para>
    /// </summary>
    ActSituation? Situation = null,
    /// <summary>
    /// D-157: the pair's scene is OPEN now (mid-scene). The one truth for every encounter half of this brief; the old code
    /// read <see cref="SceneNumber"/> &gt; 0 for it, but a CLOSED pair also carries a number (the last scene's), so a
    /// scene-opening beat was framed as a continuation.
    /// </summary>
    bool SceneOpen = false,
    /// <summary>D-157: this beat OPENS the encounter (no scene is open and the beat is an escalation beat).</summary>
    bool SceneOpens = false,
    /// <summary>
    /// D-158: a ready-made sentence naming when the last encounter ended ("The last encounter ended 39 minutes ago."),
    /// printed on a beat that opens a new scene after a finish. Null when there is nothing to say.
    /// </summary>
    string? AftermathNote = null,
    /// <summary>
    /// 2026-12-02 (THE STAGING IS DATA): the place's authored SURFACE tags (<c>bed</c>, <c>seat</c>, <c>wall</c>,
    /// <c>floor</c>, ...). <see cref="ActStaging"/> reads them to choose a position the room can actually host, which is
    /// why the brief carries the tags rather than a pre-chosen position: the move catalog's admitted set carries no
    /// positions, so the act side has to do the reading itself. Null on a brief that predates this field (a fixture, a
    /// replay); a null or empty list means no staging clause, never a guessed position.
    /// </summary>
    IReadOnlyList<string>? PlaceSurfaces = null,
    /// <summary>
    /// D-239 (2026-12-08) / D-460 (2026-12-18): the room's facade reading for this beat, when the scene kind is
    /// <c>facade</c> and the picked act has a cover zone that hides its contact from the visible audience. The audience
    /// is the husband and any visible other people present; the reading is the least occluded role's line (a partial
    /// guest line beats a blocked husband line). It names the vantage, the zone, the sightline state and what the viewer
    /// sees; the brief prints it and the verifier reads it. Null means the room offers no such spot (or the place authors
    /// no room graph) - never a guessed vantage.
    /// </summary>
    RoomSightline? FacadeSightline = null,
    /// <summary>
    /// D-239: true when the picked beat is a CONTACT act (it writes an <c>intimacy-step</c> rung or is a finish). The
    /// verifier's facade sightline check reads it: an APPROACH in a facade scene is not a facade act, and the room's
    /// cover is not required for it. False on a non-act beat and on a pre-D-239 brief (the check then stays silent).
    /// </summary>
    bool ContactAct = false,
    /// <summary>
    /// D-251 (2026-12-08, session 090d789d step 12): the PLAN's place, so the writer's page is bound to it. The
    /// location-drift check already refuses a page that opens elsewhere; this line makes the place the page's own
    /// setting instead of leaving the writer to infer it from the previous prose. Null on a fixture that does not
    /// supply it: the brief then prints no place line.
    /// </summary>
    string? PlaceLabel = null,
    /// <summary>
    /// D-368 (2026-12-14): the open encounter's resolved act budget and kind, so a world beat cannot change the scene
    /// budget by virtue of its own location. Null on a standalone fixture/replay where the brief derives both from its
    /// own frame; production passes both together (at the end so existing positional callers keep their meaning).
    /// </summary>
    int? EncounterActBudget = null,
    /// <summary>D-368: the open encounter's ActSituation row (kind and finish permission), paired with the budget above.</summary>
    ActSituation? EncounterSituation = null)
{
    /// <summary>
    /// D-142: the scene kind in the design's own spelling (<c>facade</c>, <c>brief</c>, <c>private</c>, <c>open</c>). A
    /// brief that predates the derivation is a configuration error here, not a default.
    /// </summary>
    public string ActKind => RequireResolvedSituation("actKind").Kind.ToString().ToLowerInvariant();

    /// <summary>
    /// D-142: how many act beats this kind of scene allows before the matching finish is promoted. Production passes the
    /// single value resolved by <c>SceneBudget</c>; a standalone brief reads its resolved <see cref="Situation"/>'s
    /// authored budget directly without re-deriving one from the opportunity band.
    /// </summary>
    public int ActBudget
    {
        get
        {
            if (EncounterActBudget is { } encounterBudget)
            {
                return encounterBudget;
            }

            return RequireResolvedSituation("actBudget").ActBudget;
        }
    }

    /// <summary>D-142: whether this kind of scene may promote a finish at all.</summary>
    public bool ActFinishAllowed => RequireResolvedSituation("finishAllowed").FinishAllowed;

    private ActSituation RequireResolvedSituation(string field)
    {
        if (EncounterSituation is not null)
        {
            return EncounterSituation;
        }

        if (Situation is not null)
        {
            return Situation;
        }

        throw NoSituation(field);
    }

    private static DramaConfigurationException NoSituation(string field)
        => new(
            "DRAMA-CFG-002",
            $"SceneBrief field '{field}': the brief carries no ActSituation row. The scene kind is derived per beat and is "
            + "never defaulted (D-142 spec v2 §1/§2); a plan without one predates the derivation and its prompt must omit "
            + "the line rather than guess a kind.");

    /// <summary>The one-line frame the transcript carries (SCENE-FRAMING DESIGN E.6), and the analyser reads.</summary>
    public string SummaryLine()
        => $"scene {SceneNumber}, environment {EnvironmentId} ({EnvironmentLabel}), opportunity {Opportunity}, "
            + $"urgency {Urgency}, interruption {InterruptionOdds}, exposure {ExposureOdds}, undress {UndressLimit}, "
            + $"concealment {Concealment}, noise {Noise}, cover {CoverKind}, audibility {Audibility}, "
            + $"budget {BeatNumber}/{BudgetMax} ({Pacing}), beats left {BeatsRemaining}, "
            + $"density {StagesPerBeatMin}-{StagesPerBeatMax} stage(s), "
            + $"allowed {AllowedActs.Count} act(s) / {AllowedPositions.Count} position(s) / {AllowedFinishes.Count} finish(es), "
            + $"must-not {MustNotClauses.Count}"
            + (WindowMove is null ? string.Empty : $", window moved: {WindowMove}")
            + (CoverEvent is null ? string.Empty : $", cover event: {CoverEvent}")
            + (RecordingDetail is null ? $", recording {Recording}" : $", recording {Recording} ({RecordingDetail})")
            + (MaritalRoomRisk ? ", marital-room risk (his door)" : string.Empty)
            + (FacadeSightline is null
                ? string.Empty
                : $", facade sightline {FacadeSightline.VantageLabel} -> {FacadeSightline.ZoneLabel} "
                  + FacadeSightline.State)
            + (Situation is null ? string.Empty : $", kind {ActKind}, act budget {ActBudget}");

    /// <summary>
    /// The SCENE FRAME section, in the writer's language. Two properties are load-bearing and tested: it names nobody who
    /// is not in the visible presence list (the D.8 leak test), and it contains no clock time, duration or number of
    /// minutes (SCENE-FRAMING §0.1 — the budget is narrative).
    /// </summary>
    public string Render()
    {
        var text = new StringBuilder(1600);

        text.AppendLine(BeliefHeader);

        // STEP 10: what the previous days of a multi-day stay held. A one-line record per day, read from the committed
        // day-summary facts — the next day's prose can refer to it, and a single-chapter span carries nothing here.
        if (Days is { Count: > 0 })
        {
            text.Append("Previously: ").Append(string.Join(" ", Days)).AppendLine();
        }
        // D-157 (2026-12-01): THREE STATES, not two. An OPEN scene prints its number and budget; a beat that OPENS a scene
        // prints the number it will open (a closed pair carries the LAST scene's number, so +1 is the one this beat
        // creates); an ordinary beat prints only where it sits. The old code read `SceneNumber > 0` for "open", which is
        // true for a closed pair too — so the first beat of every scene after the first was framed as a continuation.
        text.Append("The scene: ");
        if (SceneOpen)
        {
            text.Append("number ").Append(SceneNumber).Append(", beat ").Append(BeatNumber).Append(" of up to ")
                .Append(BudgetMax).Append(" (").Append(Pacing).Append("). ").Append(BeatsRemaining)
                .Append(BeatsRemaining == 1 ? " beat left" : " beats left").AppendLine(
                    BeatsRemaining <= 0
                        ? " — the pacing budget is already spent; report it, never close the scene on it."
                        : " of this encounter. Play it to the finish or to a real interruption; the printed budget is "
                          + "not a stop.");
        }
        else if (SceneOpens)
        {
            text.Append("number ").Append(SceneNumber + 1).Append(", beat 1 of up to ")
                .Append(BudgetMax).Append(" (").Append(Pacing).Append("). ").Append(BeatsRemaining)
                .Append(BeatsRemaining == 1 ? " beat left" : " beats left").AppendLine(
                    " of this encounter. Play it to the finish or to a real interruption; the printed budget is not a stop.");
        }
        else
        {
            text.Append("beat ").Append(BeatNumber).Append(" (").Append(Pacing).AppendLine(").");
        }

        if (SceneOpen)
        {
            // The scene loop (2026-11-20): the operator's measured default night cut away from the escalation to the
            // party every other beat, so the writer is told in the brief that the encounter is already open and that
            // this beat is more of it. The clause is guidance here and an enforceable must-include in the contract
            // (ContractBuilder.ContinueEncounterClause); it is not a gate on what the beat may be.
            text.AppendLine(
                "This encounter is already open: this beat continues the encounter, not a cut back to the "
                + "party and not a restart of the moment. Continue from what just happened; do not skip time forward.");
        }
        else if (SceneOpens)
        {
            // D-157 (2026-12-01): the opening beat of a scene is NOT a continuation of the previous ENCOUNTER. The old
            // "already open" sentence fired here too (a closed pair carries the last scene's number), which ordered the
            // writer to continue an encounter that did not exist - measured on session b08d5e8d step 14, where a card
            // game became an undressing. D-258 (2026-12-08, session a68df937 step 16): the page still continues from the
            // previous page; "not a continuation of the last one" read as a licence to replay the earlier encounter.
            text.AppendLine(
                "This beat opens the encounter: it is the first beat of a new scene, not a replay of the last encounter. "
                + "Continue the night from where the previous page left it; do not re-stage what an earlier scene "
                + "already did.");
        }

        // D-158: how long ago the last encounter ended, so a new scene cannot read as if nothing happened.
        if (AftermathNote is not null)
        {
            text.AppendLine(AftermathNote);
        }

        // D-251 (2026-12-08, session 090d789d step 12): THE PAGE IS BOUND TO THE PLAN'S PLACE. The location-drift
        // check refuses a page that opens elsewhere; this line makes the place the page's own setting so the writer
        // does not have to infer it from the previous prose (the step-12 page opened in the Kitchen while the beat was
        // in the Living and Dining Room).
        if (PlaceLabel is { Length: > 0 })
        {
            text.Append("The place: ").Append(PlaceLabel).Append(". Stay here.").AppendLine();
        }

        text.Append("The window: ").Append(Opportunity switch
        {
            "brief" => "minutes, not an hour",
            "some" => "a little while, and no more than that",
            "long" => "the evening, if nothing calls them away",
            _ => "open: nothing in the world is hurrying them",
        }).Append(". Urgency: ").Append(Urgency).Append(". ")
            // S3: the window is DYNAMIC, and the prompt says what moved it. A window that shrank mid-scene must not read
            // like the opening frame, or the writer cannot carry the change.
            .Append(WindowMove is null
                ? "The window is what it is; nobody has moved it."
                : $"The window has moved: {WindowMove}.")
            .AppendLine();

        text.Append("This beat: ").Append(Density).Append(". ");
        // A2 (2026-11-28, session 4b579265): the budget sentence used to print on EVERY beat, so a non-encounter frame said
        // "cover as much of the encounter as fits in this beat; the encounter keeps its own story time" two lines above "This
        // beat is not an encounter". Two consecutive sentences cannot both be true, and the writer read the first one. The
        // sentence is now part of the encounter half only.
        if (SceneOpen || SceneOpens)
        {
            text.Append(BudgetMax >= 8
                ? "The beat budget is narrative, not a stopwatch: cover as much of the encounter as fits in this beat, and "
                  + "let the encounter take the story time it takes however many beats it is cut into."
                : "Cover as much of the encounter as fits in this beat; the encounter keeps its own story time however many "
                  + "beats it is played in.");
        }

        text.AppendLine();

        // D-142 (spec v2 §1/§2): WHAT KIND OF SCENE THIS IS. The kind is derived per beat from journal facts (a cover or a
        // slip-away, a private place with nobody else in it, the husband in the room, or none of those) and it is what the
        // contract's act-in-progress rule keys on, so the writer is told it in the same words the rule uses. Omitted only
        // for a plan written before the derivation existed.
        if (Situation is not null)
        {
            text.Append("The scene kind: ").Append(ActKind).Append(" — ").Append(ActKindPhrase(ActKind)).Append(". ");
            text.Append(ActFinishAllowed
                ? "This kind allows " + ActBudget + (ActBudget == 1 ? " act beat" : " act beats")
                  + " before the matching finish is promoted, and a finish is permitted here."
                : "This kind allows no act beats and never promotes a finish: contact only, kept in plain sight.");
            text.AppendLine();
        }

        // NO ENCOUNTER FRAME OUTSIDE AN ENCOUNTER (D-015, 2026-11-28; D-157 2026-12-01). The old test was `SceneNumber > 0`,
        // which is TRUE for a closed pair (the last scene's number), so it never fired on the case it was written for. The
        // encounter half now prints only when a scene is open or this beat opens one; an ordinary beat gets the place's own
        // reading (the window, the interruption odds, the noise) and one sentence saying what it is.
        if (!SceneOpen && !SceneOpens)
        {
            text.AppendLine(
                // A2: the word itself is forbidden on this path. "This beat is not an encounter" still told the writer
                // what an encounter was, and the audit test is `^(?!.*\bencounter\b)` on the whole prompt - the frame must
                // read as a beat, not as a refusal of a different kind of beat.
                "This beat opens nothing between them yet: no private moment is open. Play the beat the contract names and "
                + "what the place and the company make of it; do not stage more than it asks for.");
        }
        else
        {
            var acts = AllowedActs.Count == 0
                ? "Nothing yet: no finish is admitted in this scene so far. The place could host: "
                  + FrameBands.List(PlaceActs, "nothing")
                : FrameBands.List(AllowedActs, "nothing");
            text.Append("Possible here: ").Append(acts).Append('.');
            if (ExcludedActs.Count > 0)
            {
                text.Append(" Not here: ").Append(string.Join("; ", ExcludedActs)).Append('.');
            }

            text.AppendLine();

            if (AllowedPositions.Count > 0 || ExcludedPositions.Count > 0)
            {
                text.Append("Positions this scene can reach: ").Append(FrameBands.List(AllowedPositions, "none yet")).Append('.');
                if (ExcludedPositions.Count > 0)
                {
                    text.Append(" Not reachable: ").Append(string.Join("; ", ExcludedPositions)).Append('.');
                }

                text.AppendLine();
            }

            if (AllowedFinishes.Count > 0 || ExcludedFinishes.Count > 0)
            {
                text.Append("Finishes this place permits: ").Append(FrameBands.List(AllowedFinishes, "none yet")).Append('.');
                if (ExcludedFinishes.Count > 0)
                {
                    text.Append(" Not: ").Append(string.Join("; ", ExcludedFinishes)).Append('.');
                }

                text.AppendLine();
            }

            text.Append("Cover here: ").Append(CoverKind).Append(CoverLift switch
            {
                "none" => " (it lifts nothing)",
                "partial" => " (it lifts the undress limit a step)",
                _ => " (it lifts the undress limit all the way)",
            }).Append(". Undress limit: ").Append(UndressLimit switch
            {
                "none" => "nothing comes off below the waist in this place",
                "partial" => "no full nudity in this place",
                _ => "the place permits full nudity",
            }).Append(". If someone looks, they get: ").Append(ExposureOdds).AppendLine(".");
            if (FacadeSightline is { } facade)
            {
                // D-239: the room's own geometry, in the writer's language. It names the viewer, the spot and the split;
                // it never orders a staging the act's contract has not asked for.
                text.Append("Room sightline: from ").Append(facade.VantageLabel).Append(" to ").Append(facade.ZoneLabel)
                    .Append(" the line is ").Append(facade.State).Append(" - ").Append(facade.Reveals).AppendLine(".");
            }

            if (CoverEvent is not null)
            {
                // S3: a cover that was taken or lost mid-scene is a recorded event, and the writer is told which.
                text.Append("The cover has moved: ").Append(CoverEvent).AppendLine(".");
            }
        }

        text.Append("Odds of being walked in on: ").Append(InterruptionOdds).Append('.');
        if (Noise != "quiet")
        {
            text.Append(" Noise: ").Append(Noise).Append(" — ")
                .Append(Noise == "carries" ? "it carries" : "it is heard next door")
                .Append('.');
        }
        else if (Audibility == "carries")
        {
            text.Append(" Sound carries out of this place.");
        }

        text.AppendLine();
        if (MaritalRoomRisk)
        {
            // 2026-11-21: the room she shares with her husband, and he is in the house. The door is the beat's risk.
            text.AppendLine(
                "This is the room she shares with her husband. He is in the house, and he could come to this room at "
                + "any time: the door, the hall outside it and the chance of him are part of this beat.");
        }

        if (!string.IsNullOrWhiteSpace(ThemeCondition))
        {
            // THEMES-IGNITE: a transforming theme ignited mid-scene. It ADDS this condition to the scene; the scene's
            // own contract (its act, its outcomes, its frame) is unchanged and still runs.
            text.AppendLine("A live theme adds this condition to the scene: " + ThemeCondition);
        }

        return text.ToString().TrimEnd();
    }

    /// <summary>
    /// D-142 spec v2 §2: the phrase for a scene kind, in the writer's language. These are the SAME four readings the
    /// derivation names, so the prompt cannot describe a kind the derivation did not reach.
    /// </summary>
    private static string ActKindPhrase(string actKind) => actKind switch
    {
        "facade" => "her husband is present in the room",
        "brief" => "the pair have slipped away, or they are under a cover with the party still going on around them",
        "private" => "a private place with nobody else in it",
        "open" => "a public place, no cover, and nobody in particular watching",
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"SceneBrief field 'actKind': '{actKind}' is not one of facade, brief, private, open."),
    };
}
