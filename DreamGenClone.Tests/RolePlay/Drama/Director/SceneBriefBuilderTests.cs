using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// S2 unit coverage for the scene brief (SCENE-FRAMING DESIGN A.3-A.6, §C, E.1). These are the properties the rendered
/// acceptance depends on: the budget is pacing intersected with the place's window (never a cap), the four enforceable
/// clauses are driven by the place and the admitted set, the belief header names nobody outside PRESENT, and the section
/// carries no clock time.
/// </summary>
public sealed class SceneBriefBuilderTests
{
    // ── The budget: pacing ∩ the window band ────────────────────────────────────────────────────────────────

    /// <summary>
    /// D-226 (2026-12-07, operator): the ACT budget's primary input is the brief's opportunity/urgency - short 2,
    /// medium 4, long 8. A 2 is the quickie; an 8 the slow encounter. The authored ActSituation budget is the fallback.
    /// </summary>
    [Theory]
    [InlineData(OpportunityBand.Brief, 2)]
    [InlineData(OpportunityBand.Some, 4)]
    [InlineData(OpportunityBand.Long, 8)]
    [InlineData(OpportunityBand.Open, 8)]
    public void TheActBudget_IsTheWindowsQuickieMediumLong(OpportunityBand band, int expected)
        => Assert.Equal(expected, FrameBands.ActBudget(band));

    [Fact]
    public void Budget_TheHallwayAtNormalIsBrief_BecauseThePlaceWindowIsBrief()
    {
        // SCENE-FRAMING §C.2: the corridor is 1-2 beats at any pacing - the place, not the pacing, is the ceiling.
        var brief = Build(Hallway, Party(), Pacing(DramaGranularity.Normal));

        Assert.Equal(1, brief.BudgetMin);
        Assert.Equal(2, brief.BudgetMax);
        Assert.Equal("brief", brief.Opportunity);
        Assert.Equal("Normal", brief.Pacing);
    }

    [Fact]
    public void Budget_TheGuestRoomAtNormalIsFourToEight_PacingIsTheBudget()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal));

        Assert.Equal(4, brief.BudgetMin);
        Assert.Equal(8, brief.BudgetMax);
        Assert.Equal("long", brief.Opportunity);
    }

    [Fact]
    public void Budget_PlayOutUpToThirtyTwo_IsReachableInTheGuestRoom_AndNeverInTheHallway()
    {
        // The "32 beats is not eight hours" claim: PlayOut's authored ceiling survives in a room the night has given them
        // (guest room: 8-32) and is narrowed by the corridor (2-2), with no duration anywhere in the reading.
        var guest = Build(GuestRoom, Party(), Pacing(DramaGranularity.PlayOut));
        var hall = Build(Hallway, Party(), Pacing(DramaGranularity.PlayOut));

        Assert.Equal(8, guest.BudgetMin);
        Assert.Equal(32, guest.BudgetMax);
        Assert.Equal(2, hall.BudgetMax);
        Assert.True(hall.BudgetMax < guest.BudgetMax);
    }

    [Fact]
    public void Budget_CollapseIsOneToTwo_AndTheWindowCanOnlyNarrowIt()
    {
        var guest = Build(GuestRoom, Party(), Pacing(DramaGranularity.Collapse));
        var hall = Build(Hallway, Party(), Pacing(DramaGranularity.Collapse));

        Assert.Equal(new[] { 1, 2 }, new[] { guest.BudgetMin, guest.BudgetMax });
        Assert.Equal(new[] { 1, 2 }, new[] { hall.BudgetMin, hall.BudgetMax });
    }

    [Fact]
    public void Budget_BeatsRemainingNeverGoesNegative_AndTheBriefReportsTheOverrunInsteadOfClosing()
    {
        // SCENE-FRAMING §D.13: the budget is a report. Beat 9 of up to 8 is legal and printed as 0 beats left.
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), beatsCommittedInScene: 8);

        Assert.Equal(8, brief.BudgetMax);
        Assert.Equal(0, brief.BeatsRemaining);
        Assert.Equal(9, brief.BeatNumber);
        Assert.Contains("already spent", brief.Render());
    }

    // ── The four enforceable clauses ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Clauses_TheHallwayAtAPartyCarriesItsThree()
    {
        // undress none + sound carries + critical discretion + a public place with no cover. Three independent clauses, each
        // a forbidden phrase the deterministic verifier's content-word match can fire on. There is NO inside-finish clause
        // (2026-11-30, operator): the window no longer forbids a landing.
        var brief = Build(Hallway, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        Assert.Equal(
            new[]
            {
                SceneBriefBuilder.NakedClause,
                SceneBriefBuilder.OverheardClause,
                SceneBriefBuilder.PlainSightClause,
            },
            brief.MustNotClauses);
    }

    [Fact]
    public void Clauses_TheGuestRoomCarriesNone_NoNudityLimitNoCarryingSoundNoSightlineNoForbiddenFinish()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        Assert.Empty(brief.MustNotClauses);
    }

    [Fact]
    public void Clauses_TheHotTubForbidsFullNudity_ButAllowsTheInsideFinish()
    {
        // The operator's hot tub: "they could have sex but not get fully naked". The water facility is why the inside
        // finish is permitted there and the undress clause is the one that survives.
        var brief = Build(HotTub, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        Assert.Contains(SceneBriefBuilder.FullyNakedClause, brief.MustNotClauses);
        Assert.Equal("partial", brief.UndressLimit);
    }

    [Fact]
    public void Clauses_ACoverLiftsTheUndressLimit_AndTheNakedClauseGoesAway()
    {
        // SCENE-FRAMING A.3/decision 28: cover lifts the limit. A dark corner in the same hallway lifts none all the way
        // to full, which is the whole point of a cover being chosen.
        var brief = Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            AdmittedFinishStorylets(),
            coverKind: "dark",
            concealed: true);

        Assert.Equal("full", brief.UndressLimit);
        Assert.DoesNotContain(SceneBriefBuilder.NakedClause, brief.MustNotClauses);
        Assert.Equal("safe", brief.ExposureOdds);
    }

    [Fact]
    public void Clauses_AloneLiftsTheUndressLimit_EvenWithNoCover()
    {
        // CIRCUMSTANCE (2026-12-03): the living-room at 3am with everyone in bed is not "the room on its own" — being
        // alone with her is the window, and it lifts a no-undress room the same way a cover does.
        var brief = Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            AdmittedFinishStorylets(),
            alone: true);

        Assert.Equal("full", brief.UndressLimit);
        Assert.DoesNotContain(SceneBriefBuilder.NakedClause, brief.MustNotClauses);
    }

    // ── The allowed set is read, not re-evaluated ───────────────────────────────────────────────────────────

    [Fact]
    public void AllowedFinishes_AreTheAdmittedSetIntersectedWithThePlace()
        {
        var hallway = Build(Hallway, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());
        var hotTub = Build(HotTub, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        // THE PLACE ONLY KNOWS ABOUT POSTURE (2026-11-30, operator): a landing on bare skin needs no garment count — pants
        // down and a dress hiked up are not "undressed" — so the hallway allows the skin landings it used to refuse. Both
        // places are at a brief window here, so the window (time, not cleanliness) still excludes the inside finish.
        Assert.Contains("On Thighs", hallway.AllowedFinishes);
        Assert.Contains("On Thighs", hotTub.AllowedFinishes);
        Assert.Contains("Creampie", hallway.AllowedFinishes);
        Assert.Equal("none", hallway.UndressLimit);
    }

    [Fact]
    public void AllowedActs_ExcludePenetrativeInAPlaceWithNoUndressAndNoSurface()
    {
        var hallway = Build(Hallway, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        Assert.DoesNotContain("penetrative", hallway.AllowedActs);
        Assert.Contains("manual", hallway.AllowedActs);
        Assert.Contains("grinding", hallway.AllowedActs);
        Assert.Contains(hallway.ExcludedActs, entry => entry.StartsWith("penetrative", StringComparison.Ordinal));
    }

    [Fact]
    public void AdmittedSet_WithNoFinishAdmitted_IsEmpty_AndThePlaceCeilingIsStillPrinted()
    {
        // A prologue or an ambient beat admits no finish. The brief says so instead of inventing an allowed set, and the
        // place's own ceiling is still on the page (the "what this place could host" half).
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), admitted: [], finishMoves: []);

        Assert.Empty(brief.AllowedActs);
        Assert.Empty(brief.AllowedFinishes);
        Assert.NotEmpty(brief.PlaceActs);
        Assert.Contains("Nothing yet", brief.Render());
    }

    /// <summary>
    /// A2 (2026-11-28, session 4b579265): a beat with no scene open prints NONE of the encounter frame - not the budget
    /// sentence, not the acts, not the undress limit, and not even the word. Beat 1 of the audit session carried
    /// "cover as much of the encounter as fits in this beat; the encounter keeps its own story time" two lines above
    /// "This beat is not an encounter", which is two contradictory sentences in one prompt.
    /// </summary>
    [Fact]
    public void AnOrdinaryBeat_NeverMentionsAnEncounter()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), sceneNumber: 0);

        var text = brief.Render();

        Assert.DoesNotContain("encounter", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Undress limit", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Possible here", text, StringComparison.Ordinal);
        Assert.Contains("no private moment is open", text, StringComparison.Ordinal);
    }

    /// <summary>And an OPEN scene still carries the budget sentence, or the writer loses the pacing instruction.</summary>
    [Fact]
    public void AnOpenScene_CarriesTheBudgetSentence()
    {
        var text = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), sceneNumber: 1).Render();

        Assert.Contains("story time", text, StringComparison.Ordinal);
    }

    // ── The belief header may not contradict PRESENT ───────────────────────────────────────────────────────

    /// <summary>
    /// A1/A5 (2026-11-28, session 4b579265): the header is a NEUTRAL list and never a claim about who is absent. Session
    /// 4b579265 beat 1 printed "You believe no one else is in this room" on a frame whose `## PRESENT` listed Becky AND Ken;
    /// beat 4 printed "You believe you are not alone: Marcus is here with you" on a scene that also held Dean and Ken, so the
    /// principals read as absent.
    /// </summary>
    [Fact]
    public void BeliefHeader_WithNobodyButThePair_PrintsNothingAtAll()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal));

        Assert.Equal(string.Empty, brief.BeliefHeader);
        Assert.DoesNotContain("alone", brief.BeliefHeader, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("no one else", brief.BeliefHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(new[] { "Graham" }, "Also here: Graham.")]
    [InlineData(new[] { "Graham", "Marcus" }, "Also here: Graham, Marcus.")]
    [InlineData(new[] { "Graham", "Marcus", "Priya" }, "Also here: Graham, Marcus, Priya.")]
    public void BeliefHeader_NamesEveryVisiblePresentOther_AndNeverClaimsSolitude(string[] present, string expected)
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), presentNames: present);

        Assert.Equal(expected, brief.BeliefHeader);
        Assert.DoesNotContain("alone", brief.BeliefHeader, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("no one else", brief.BeliefHeader, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Ken", brief.BeliefHeader, StringComparison.Ordinal);
    }

    // ── The rendered section ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Render_CarriesTheBudgetAsBeatsAndNeverAsAClockTimeOrADuration()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.PlayOut));
        var text = brief.Render();

        Assert.Contains("beat 1 of up to 32", text, StringComparison.Ordinal);
        Assert.Contains("The beat budget is narrative, not a stopwatch", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\b\d{1,2}:\d{2}\b", text);
        Assert.DoesNotMatch(@"\b\d+\s*(minutes?|hours?)\b", text);
        Assert.DoesNotContain("clock", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Render_IsDeterministic()
    {
        var first = Build(Hallway, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());
        var second = Build(Hallway, Party(), Pacing(DramaGranularity.Normal), AdmittedFinishStorylets());

        Assert.Equal(first.Render(), second.Render());
        Assert.Equal(first.SummaryLine(), second.SummaryLine());
        Assert.Equal(first.MustNotClauses, second.MustNotClauses);
        Assert.Equal(first.AllowedFinishes, second.AllowedFinishes);
    }

    [Fact]
    public void Environment_SelectionIsFirstMatch_AndTheDefaultIsTheLastDeclaration()
    {
        var setup = Setup(Hallway, [
            new ScenarioEnvironment("asleep", "Asleep", "none", "critical", "open", "world.clock.hour >= 2"),
            new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
        ]);

        var early = SceneBriefBuilder.SelectEnvironment(
            setup,
            new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState { ClockMinute = 0 });
        var late = SceneBriefBuilder.SelectEnvironment(
            setup,
            new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState { ClockMinute = 180 });

        Assert.Equal("party", early.Id);
        Assert.Equal("asleep", late.Id);
    }

    [Fact]
    public void Environment_WithNoMatchAndNoTrueDefault_IsANamedFailure_NeverASilentDefault()
    {
        var setup = Setup(Hallway, [
            new ScenarioEnvironment("asleep", "Asleep", "none", "critical", "open", "world.clock.hour >= 2"),
        ]);

        var ex = Assert.Throws<DramaConfigurationException>(() => SceneBriefBuilder.SelectEnvironment(
            setup,
            new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState { ClockMinute = 0 }));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("no environment", ex.Message, StringComparison.Ordinal);
    }

    // ── Fixtures ────────────────────────────────────────────────────────────────────────────────────────────


    /// <summary>
    /// NO ENCOUNTER FRAME OUTSIDE AN OPEN SCENE (D-015, 2026-11-28). The audit prologue carried "beat 1 of up to 2
    /// (Normal). 2 beats left to reach the finish", "Possible here: ... the place could host: clothed, grinding, manual,
    /// oral" and "Undress limit: nothing comes off below the waist in this place" — on two people arriving at a party with
    /// their coats on. It invited escalation into an opening, and real night 51000933 still showed the shape on a beat with
    /// sceneNumber 0.
    /// </summary>
    [Fact]
    public void AnOrdinaryBeat_CarriesNoEncounterFrame()
    {
        var frame = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), sceneNumber: 0).Render();

        Assert.DoesNotContain("beats left", frame, StringComparison.Ordinal);
        Assert.DoesNotContain("Possible here:", frame, StringComparison.Ordinal);
        Assert.DoesNotContain("Undress limit:", frame, StringComparison.Ordinal);
        Assert.DoesNotContain("Finishes this place permits:", frame, StringComparison.Ordinal);
        Assert.DoesNotContain("Cover here:", frame, StringComparison.Ordinal);
        // A2: the phrase itself is gone from the non-scene path, so the word cannot appear anywhere in the prompt.
        Assert.Contains("no private moment is open", frame, StringComparison.Ordinal);
    }

    /// <summary>The other half: an OPEN scene keeps the whole frame — the budget, the acts, the limits of the place.</summary>
    [Fact]
    public void AnOpenScene_StillCarriesTheEncounterFrame()
    {
        var frame = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal), sceneNumber: 2).Render();

        Assert.Contains("beats left", frame, StringComparison.Ordinal);
        Assert.Contains("Possible here:", frame, StringComparison.Ordinal);
        Assert.Contains("Undress limit:", frame, StringComparison.Ordinal);
        Assert.Contains("Cover here:", frame, StringComparison.Ordinal);
        Assert.DoesNotContain("no private moment is open", frame, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-239 (2026-12-08): a facade beat in a room that authors a cover spot is not in plain sight. The brief drops the
    /// exposure reading from <c>seen</c> to <c>glimpsed</c>, carries the reading (vantage, zone, state, what he sees) and
    /// prints it in the writer's frame. The reading is a description: the beat itself is still the manager's pick.
    /// </summary>
    [Fact]
    public void TheRoomGraph_TurnsAFacadeBeatFromSeenToGlimpsed_AndPrintsTheSightline()
    {
        var brief = Build(
            GameRoomWithGraph,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 4, false, 0),
            selected: PenetrativeAct());

        Assert.Equal("seen", Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 4, false, 0),
            selected: PenetrativeAct()).ExposureOdds); // no room graph: the old plain-sight reading stands
        Assert.Equal("glimpsed", brief.ExposureOdds);
        var sightline = Assert.IsType<RoomSightline>(brief.FacadeSightline);
        Assert.Equal("game-room.card-chair", sightline.VantageId);
        Assert.Equal("partial", sightline.State);
        Assert.Contains("Room sightline:", brief.Render(), StringComparison.Ordinal);
        Assert.Contains("faces and hands above the table", brief.Render(), StringComparison.Ordinal);
    }

    /// <summary>
    /// D-460 (2026-12-18): the brief's facade reading is for the visible audience. A guest with a clear line to the
    /// cover takes the facade reading away even when the husband's own line is partial.
    /// </summary>
    [Fact]
    public void TheGuestsVantage_IsReadInTheFacadeSightline_WhenTheyArePresent()
    {
        var partyRoom = GameRoomWithGraph with
        {
            Vantages =
            [
                .. GameRoomWithGraph.Vantages!,
                new Vantage(
                    "game-room.guest-side",
                    "the guest side of the room",
                    "chair",
                    "standing",
                    ["guests"],
                    "the table",
                    "the north wall"),
            ],
            Sightlines =
            [
                .. GameRoomWithGraph.Sightlines!,
                new Sightline(
                    "game-room.guest-side->card-table",
                    "game-room.guest-side",
                    "game-room.card-table",
                    [],
                    "clear",
                    "the whole table from the side",
                    "Standing at the north wall."),
            ],
        };

        var onlyHusband = Build(
            partyRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 4, false, 0),
            selected: PenetrativeAct());
        var withGuest = Build(
            partyRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            presentNames: ["priya"],
            situation: new ActSituation(ActSituationKind.Facade, 4, false, 0),
            selected: PenetrativeAct());

        Assert.NotNull(onlyHusband.FacadeSightline);
        Assert.Null(withGuest.FacadeSightline);
    }

    private static readonly LocationDefinition GameRoomWithGraph = new(
        "game-room", "Game room", "game-room", 25m, ["hallway"], "A converted back room.",
        Surfaces: ["table", "seat", "floor", "wall"],
        UndressLimit: "partial",
        Facilities: [],
        Sound: "carries",
        WalkIn: true,
        Opportunity: "some",
        OwnerRole: "shared",
        CoverZones:
        [
            new CoverZone(
                "game-room.card-table",
                "the card table",
                "table",
                "waist",
                "opaque",
                "fixed",
                ["lap", "lower-body", "seated-act"],
                "by the window",
                "Thirty inches; the pair on its far side is hidden to the waist.",
                MaxCoveredParticipants: 2),
        ],
        Vantages:
        [
            new Vantage(
                "game-room.card-chair",
                "the chair at the card table",
                "chair",
                "seated",
                ["husband"],
                "the table",
                "the east wall"),
        ],
        Sightlines:
        [
            new Sightline(
                "game-room.card-chair->card-table",
                "game-room.card-chair",
                "game-room.card-table",
                ["game-room.card-table"],
                "partial",
                "faces and hands above the table; the lap hidden",
                "Seated eye about four feet, the table thirty inches at three feet."),
        ]);

    private static StoryletEntry PenetrativeAct() => DramaFixtures.MakeStorylet(
        "act.test.penetrative",
        roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
        effects: ["fact('intimacy-step', {a: wife, b: other, code: '8f', scene: world.scene.number}, channel: 'Private')"]);

    [Fact]
    public void StandingPenetrative_IsNotHiddenBySeatedCardTableCover()
    {
        var standingPenetrative = DramaFixtures.MakeStorylet(
            "act.test.bent-over",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '7a', scene: world.scene.number}, channel: 'Private')"]);

        var brief = Build(
            GameRoomWithGraph,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 4, false, 0),
            selected: standingPenetrative);

        Assert.Null(brief.FacadeSightline);
        Assert.Equal("seen", brief.ExposureOdds);
    }

    /// <summary>
    /// D-242 (2026-12-08, operator's facade brainstorm): a finish in a facade is hidden by the cover of the act it ends,
    /// so the finish reads the open act's family (here the manual 3a) and the room's cover gives it a non-clear
    /// sightline - the exposure drops to glimpsed. That is what lets the brainstorm's "a finish is rare, not restricted"
    /// (the mouth under the blanket) be staged at all.
    /// </summary>
    [Fact]
    public void AFinishInAFacade_ReadsTheOpenActsCover()
    {
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            tags: ["finish"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var facts = new List<Fact>
        {
            new(
                "step-3",
                "intimacy-step",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = "becky",
                    ["b"] = "dean",
                    ["code"] = "3a",
                    ["scene"] = 1,
                },
                "Engine",
                "Private",
                true,
                300,
                3,
                false,
                null,
                null),
        };

        var brief = Build(
            CoverPlace(),
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 2, true, 0),
            selected: finish,
            facts: facts);

        Assert.NotNull(brief.FacadeSightline);
        Assert.Equal("glimpsed", brief.ExposureOdds);
    }

    [Theory]
    [InlineData("6a")]
    [InlineData("7a")]
    [InlineData("8a")]
    public void AFinishEndingAFullBodyAct_ReadsWholeBodyCoverZone(string openCode)
    {
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            tags: ["finish"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var facts = new List<Fact>
        {
            new(
                "step-3",
                "intimacy-step",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = "becky",
                    ["b"] = "dean",
                    ["code"] = openCode,
                    ["scene"] = 1,
                },
                "Engine",
                "Private",
                true,
                300,
                3,
                false,
                null,
                null),
        };

        var alcove = CoverPlace() with
        {
            CoverZones =
            [
                new CoverZone(
                    "alcove",
                    "The chimney alcove",
                    "alcove",
                    "full",
                    "opaque",
                    "fixed",
                    ["whole-body"],
                    "behind the chimney",
                    MaxCoveredParticipants: 2),
            ],
            Sightlines =
            [
                new Sightline("chair-alcove", "husband-chair", "alcove", ["alcove"], "blocked", "only the wall edge"),
            ],
        };

        // Waist-high counter does NOT hide a full-body act's finish; a whole-body alcove DOES.
        var counterBrief = Build(
            CoverPlace(),
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 2, true, 0),
            selected: finish,
            facts: facts);
        Assert.Null(counterBrief.FacadeSightline);

        var alcoveBrief = Build(
            alcove,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Facade, 2, true, 0),
            selected: finish,
            facts: facts);
        Assert.NotNull(alcoveBrief.FacadeSightline);
        Assert.Equal("glimpsed", alcoveBrief.ExposureOdds);
    }

    private static LocationDefinition CoverPlace()
        => new(
            "living-room",
            "Living room",
            null,
            20m,
            [],
            "A long low room.",
            Surfaces: ["floor", "seat"],
            UndressLimit: "partial",
            Facilities: [],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "some",
            OwnerRole: "shared",
            CoverZones:
            [
                new CoverZone(
                    "counter",
                    "The counter",
                    "counter",
                    "waist",
                    "opaque",
                    "fixed",
                    ["lap", "lower-body", "standing-grope", "seated-act"],
                    "behind the counter",
                    MaxCoveredParticipants: 2),
            ],
            Vantages:
            [
                new Vantage("husband-chair", "The chair", "chair", "seated", ["husband"], "the counter", "by the fire"),
            ],
            Sightlines:
            [
                new Sightline("chair-counter", "husband-chair", "counter", [], "partial", "the counter hides her hands"),
            ]);

    [Fact]
    public void TheActBudget_CountsThePairsActs_NotTheWorldBeats()
    {
        // D-245 (2026-12-08, session 2f921cd8 steps 7-8): the last-guest frame consumed the second act beat and the brief
        // printed 0 left, so the observer watch took the beat the pair's act had lost. The act budget now counts the
        // pair's intimacy-step beats; the narrative beat number still counts every committed beat.
        var withWorldBeat = Build(
            CoverPlace(),
            Party(),
            Pacing(DramaGranularity.Normal),
            beatsCommittedInScene: 2);
        var withActsOnly = Build(
            CoverPlace(),
            Party(),
            Pacing(DramaGranularity.Normal),
            beatsCommittedInScene: 2,
            actBeats: 1);

        Assert.Equal(withWorldBeat.BeatsRemaining + 1, withActsOnly.BeatsRemaining);
        Assert.Equal(withWorldBeat.BeatNumber, withActsOnly.BeatNumber);
    }

    /// <summary>
    /// D-368 (2026-12-14, session 668beaf9 steps 15-16): the beat is a world beat in the living-room, while the open
    /// encounter is the den's long brief window. The brief must keep the ENCOUNTER's budget and act count; using the
    /// world beat's place/window gave 8 -> 2 and 7 -> 1 on a scene whose act happened in the den.
    /// </summary>
    [Fact]
    public void AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace() 
    {
        var encounterBrief = Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            actBeats: 1,
            encounterActBudget: 8,
            encounterSituation: new ActSituation(ActSituationKind.Brief, 2, true, 0));

        Assert.Equal("brief", encounterBrief.ActKind);
        Assert.Equal(8, encounterBrief.ActBudget);
        Assert.Equal(7, encounterBrief.BeatsRemaining);
        Assert.True(encounterBrief.ActFinishAllowed);
    }

    [Fact]
    public void OpenEncounter_EncounterBudgetAndSituation_OverrideWorldBeatPlaceSituationAndBudgetMax()
    {
        // D-368: a world beat in the brief hallway (budgetMax 2) with an Open place situation must keep the open
        // encounter's Private situation and 6-act budget, overriding both Situation and printed budgetMax.
        var expanded = Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            beatsCommittedInScene: 4,
            situation: new ActSituation(ActSituationKind.Open, 0, false, 0),
            actBeats: 2,
            encounterActBudget: 6,
            encounterSituation: new ActSituation(ActSituationKind.Private, 3, true, 0));

        Assert.Equal("private", expanded.ActKind);
        Assert.True(expanded.ActFinishAllowed);
        Assert.Equal(6, expanded.ActBudget);
        Assert.Equal(6, expanded.BudgetMax);
        Assert.Equal(1, expanded.BudgetMin);
        Assert.Equal(4, expanded.BeatsRemaining);
        Assert.Equal(5, expanded.BeatNumber);

        // And in the other direction: a world beat in a long room (Normal budget 4-8) must clamp printed budgetMin/Max
        // down to the open encounter's 2-act budget and keep the encounter's Facade situation.
        var narrowed = Build(
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Private, 8, true, 0),
            actBeats: 1,
            encounterActBudget: 2,
            encounterSituation: new ActSituation(ActSituationKind.Facade, 2, false, 0));

        Assert.Equal("facade", narrowed.ActKind);
        Assert.False(narrowed.ActFinishAllowed);
        Assert.Equal(2, narrowed.ActBudget);
        Assert.Equal(2, narrowed.BudgetMax);
        Assert.Equal(2, narrowed.BudgetMin);
        Assert.Equal(1, narrowed.BeatsRemaining);
    }

    [Fact]
    public void OpenEncounter_SupplyingOnlyOneOfBudgetOrSituation_ThrowsCfg002()
    {
        var onlyBudget = Assert.Throws<DramaConfigurationException>(() => Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            encounterActBudget: 4,
            encounterSituation: null));

        Assert.Equal("DRAMA-CFG-002", onlyBudget.Code);
        Assert.Contains("EncounterActBudget/EncounterSituation", onlyBudget.Message, StringComparison.Ordinal);

        var onlySituation = Assert.Throws<DramaConfigurationException>(() => Build(
            Hallway,
            Party(),
            Pacing(DramaGranularity.Normal),
            encounterActBudget: null,
            encounterSituation: new ActSituation(ActSituationKind.Brief, 2, true, 0)));

        Assert.Equal("DRAMA-CFG-002", onlySituation.Code);
        Assert.Contains("EncounterActBudget/EncounterSituation", onlySituation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SceneBrief_MissingBothEncounterSituationAndSituation_ThrowsCfg002ForActProperties()
    {
        var brief = Build(GuestRoom, Party(), Pacing(DramaGranularity.Normal)) with
        {
            Situation = null,
            EncounterSituation = null,
            EncounterActBudget = null,
        };

        var kindError = Assert.Throws<DramaConfigurationException>(() => _ = brief.ActKind);
        Assert.Equal("DRAMA-CFG-002", kindError.Code);
        Assert.Contains("actKind", kindError.Message, StringComparison.Ordinal);

        var budgetError = Assert.Throws<DramaConfigurationException>(() => _ = brief.ActBudget);
        Assert.Equal("DRAMA-CFG-002", budgetError.Code);
        Assert.Contains("actBudget", budgetError.Message, StringComparison.Ordinal);

        var finishError = Assert.Throws<DramaConfigurationException>(() => _ = brief.ActFinishAllowed);
        Assert.Equal("DRAMA-CFG-002", finishError.Code);
        Assert.Contains("finishAllowed", finishError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void StandaloneBrief_ActBudgetUsesSituationBudgetDirectly_NotOpportunityBand()
    {
        // GuestRoom has opportunity "long" (old FrameBands.ActBudget(Long) == 8), while Situation.ActBudget is 3.
        var standalone = Build(
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Private, 3, true, 67));

        Assert.Equal("long", standalone.Opportunity);
        Assert.Equal(3, standalone.ActBudget);

        var withEncounterBudget = Build(
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            situation: new ActSituation(ActSituationKind.Private, 3, true, 67),
            encounterActBudget: 6,
            encounterSituation: new ActSituation(ActSituationKind.Private, 3, true, 67));

        Assert.Equal(6, withEncounterBudget.ActBudget);
    }

    [Fact]
    public void OpenEncounter_EncounterBudgetWithClosedSceneOrNegativeBudget_ThrowsCfg002()
    {
        var closedError = Assert.Throws<DramaConfigurationException>(() => Build(
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            sceneNumber: 0,
            hasOpenScene: false,
            encounterActBudget: 2,
            encounterSituation: new ActSituation(ActSituationKind.Brief, 2, true, 0)));
        Assert.Equal("DRAMA-CFG-002", closedError.Code);
        Assert.Contains("no scene is open", closedError.Message, StringComparison.Ordinal);

        var negativeError = Assert.Throws<DramaConfigurationException>(() => Build(
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            encounterActBudget: -1,
            encounterSituation: new ActSituation(ActSituationKind.Brief, 2, true, 0)));
        Assert.Equal("DRAMA-CFG-002", negativeError.Code);
        Assert.Contains("negative EncounterActBudget", negativeError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBrief_BindsThePageToThePlansPlace()
    {
        // D-251 (2026-12-08, session 090d789d step 12): the page opened in the Kitchen while the plan's place was the
        // Living and Dining Room. The brief now names the place as the page's setting.
        var brief = Build(CoverPlace(), Party(), Pacing(DramaGranularity.Normal));

        Assert.Contains("The place: Living room", brief.Render(), StringComparison.Ordinal);
        Assert.Contains("Stay here", brief.Render(), StringComparison.Ordinal);
    }

    private static SceneBrief Build(
        LocationDefinition place,
        ScenarioEnvironment environment,
        PacingBudget pacing,
        IReadOnlyList<StoryletEntry>? admitted = null,
        IReadOnlyList<string>? presentNames = null,
        string? coverKind = null,
        bool concealed = false,
        bool alone = false,
        int beatsCommittedInScene = 0,
        int rung = 3,
        int sceneNumber = 1,
        IReadOnlyList<FinishMove>? finishMoves = null,
        bool? hasOpenScene = null,
        ActSituation? situation = null,
        StoryletEntry? selected = null,
        IReadOnlyList<Fact>? facts = null,
        int? actBeats = null,
        int? encounterActBudget = null,
        ActSituation? encounterSituation = null)
    {
        var setup = Setup(place, [environment]);
        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            pacing,
            admitted ?? [],
            ["becky", "dean"],
            presentNames ?? [],
            // D-157 (2026-12-01): "is a scene open" is `HasOpenScene`, not `SceneNumber > 0` (a closed pair carries the last
            // number). This fixture's `sceneNumber` param says which scene the beat is in, so >0 means open unless a test
            // says otherwise.
            HasOpenScene: hasOpenScene ?? sceneNumber > 0,
            SceneNumber: sceneNumber,
            BeatsCommittedInScene: beatsCommittedInScene,
            Rung: rung,
            CoverKind: coverKind,
            PairConcealed: concealed,
            // D-142: the scene kind is a derived, required frame input; this fixture is a public room, so it is `open`.
            Situation: situation ?? new ActSituation(ActSituationKind.Open, 0, false, 0),
            PairAlone: alone,
            // D-239: the picked beat, so the facade sightline can read the act family.
            Selected: selected,
            // D-242: the committed facts the brief reads the open act's family from (a finish in a facade).
            Facts: facts,
            // D-245: the pair's act beats, so the act budget counts acts and not the world/frame beats.
            ActBeatsInScene: actBeats,
            // D-368: the open encounter's resolved budget and kind, when the caller supplies them.
            EncounterActBudget: encounterActBudget,
            EncounterSituation: encounterSituation,
            // 2026-11-30 (D-146): the brief now reads the admitted acts/places from the move catalog. The fixture defaults
            // to the three landings its tests exercise; a test that means "nothing admitted" passes an empty list.
            FinishMoves: finishMoves ??
            [
                new FinishMove("finish-locations", "On Thighs", ["manual", "grinding"], "nothing", 1, false, "him", null, null),
                new FinishMove("finish-locations", "On Tits", ["manual", "oral", "penetrative", "grinding"], "nothing", 2, false, "him", null, null),
                new FinishMove("finish-locations", "Creampie", ["penetrative"], "penetration", 3, false, "him", null, null),
            ]));
    }

    private static ScenarioSetup Setup(LocationDefinition place, IReadOnlyList<ScenarioEnvironment> environments)
        => new(
            "timeframe.test",
            "style.test",
            [],
            [],
            [],
            null,
            [place],
            [],
            [],
            [],
            [],
            null,
            "A party in a house, on the night it begins.",
            Environments: environments,
            DefaultEnvironmentId: environments[^1].Id);

    private static ScenarioEnvironment Party() => new("party", "The party", "high", "critical", "long", "true");

    private static PacingBudget Pacing(DramaGranularity granularity) => granularity switch
    {
        DramaGranularity.Collapse => new PacingBudget(
            DramaGranularity.Collapse, new BeatRange(1, 2), new BeatRange(4, 8), PacingDensity.Summary, 0.5m),
        DramaGranularity.PlayOut => new PacingBudget(
            DramaGranularity.PlayOut, new BeatRange(8, 32), new BeatRange(1, 1), PacingDensity.Scene, 0.75m),
        _ => new PacingBudget(
            DramaGranularity.Normal, new BeatRange(4, 8), new BeatRange(2, 3), PacingDensity.Scene, 1.0m),
    };

    private static readonly LocationDefinition Hallway = new(
        "hallway", "Hallway", "hallway", 10m, ["living-room"], "The spine of the house.",
        Surfaces: ["wall", "floor"],
        UndressLimit: "none",
        Facilities: [],
        Sound: "carries",
        WalkIn: true,
        Opportunity: "brief");

    private static readonly LocationDefinition GuestRoom = new(
        "guest-room", "Guest room", "guest-room", 75m, ["hallway"], "A low double bed, a sticking window.",
        Surfaces: ["bed", "wall", "floor", "seat"],
        UndressLimit: "full",
        Facilities: ["mirror", "lock"],
        Sound: "muffled",
        WalkIn: true,
        Opportunity: "long");

    private static readonly LocationDefinition HotTub = new(
        "hot-tub", "Hot tub", "hot-tub", 85m, ["garden"], "Steam off the water at the far end of the garden.",
        Surfaces: ["water", "ledge", "floor"],
        UndressLimit: "partial",
        Facilities: ["water"],
        Sound: "carries",
        WalkIn: false,
        Opportunity: "some");

    /// <summary>
    /// The finish storylets the pack generates for the admitted set: grinding (On Thighs), manual (His Fingers) and
    /// penetrative (Creampie). Loaded from the real pack so the test reads the same effects the selector admits.
    /// </summary>
    private static IReadOnlyList<StoryletEntry> AdmittedFinishStorylets()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var result = new List<StoryletEntry>(3);
        foreach (var id in new[] { "finish.him", "finish.her" })
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
            var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            result.Add(new StoryletEntry(entry.EntryId, 1, payload));
        }

        return result;
    }
}
