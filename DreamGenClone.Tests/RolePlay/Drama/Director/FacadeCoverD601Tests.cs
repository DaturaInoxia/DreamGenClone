using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-601 (2026-12-29, session 227283c1): focused regressions across every changed decision and every consumer family
/// of <see cref="RoomGraph.ReadFacadeForAudience"/> — chest/bare-skin/undress/grinding classification, CoverZone
/// DiscoverRisk elimination and viable-cover relocation, single-move cover pinning and posture-consistent ActStaging,
/// clean LLM-ready cover.pair.take/frame.cover.take contracts, and same-room covered facade live discovery risk.
/// </summary>
public sealed class FacadeCoverD601Tests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static StoryletEntry LoadPackStorylet(string id)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", CatalogKinds.Storylet, id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }

    private static LocationDefinition LoadPartyRoom(string dramaId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var room = doc.RootElement.GetProperty("rooms").EnumerateArray()
            .Single(r => r.GetProperty("dramaId").GetString() == dramaId);
        return new LocationDefinition(
            dramaId,
            room.GetProperty("label").GetString()!,
            null,
            20m,
            ["kitchen", "game-room"],
            room.GetProperty("description").GetString()!,
            Surfaces: ["floor", "seat", "wall", "table"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "quiet",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            CoverZones: JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), JsonOptions),
            Vantages: JsonSerializer.Deserialize<List<Vantage>>(room.GetProperty("vantages").GetRawText(), JsonOptions),
            Sightlines: JsonSerializer.Deserialize<List<Sightline>>(room.GetProperty("sightlines").GetRawText(), JsonOptions));
    }

    [Theory]
    [InlineData("act.touch.clothed")]
    [InlineData("act.touch.clothed.hesitant")]
    [InlineData("act.touch.clothed.hungry")]
    [InlineData("act.touch.clothed.performative")]
    [InlineData("act.touch.clothed.other")]
    [InlineData("act.touch.clothed.other.hesitant")]
    [InlineData("act.touch.clothed.other.hungry")]
    [InlineData("act.touch.clothed.other.performative")]
    public void FirstContactUnderActiveFacadeCover_DoesNotRequireAFabricatedDisclosure(string id)
    {
        var wife = DramaFixtures.Agent("becky", DramaRoles.Wife, arousal: 60m);
        var other = DramaFixtures.Agent("dean", DramaRoles.Other, arousal: 60m) with
        {
            Dims = new SortedDictionary<string, decimal>(DramaFixtures.Agent("dean", DramaRoles.Other, arousal: 60m).Dims,
                StringComparer.Ordinal) { ["drive.pursuit"] = 70m },
        };
        var cover = DramaFixtures.MakeFact("cover", "cover", 1200,
            ("a", "becky"), ("b", "dean"), ("kind", "table"), ("scope", "facade")) with { StepIndex = 1 };
        var state = DramaFixtures.State(agents: [wife, other], facts: [cover], stepIndex: 2);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky", ["other"] = "dean",
        };
        var expression = CelParser.Parse(LoadPackStorylet(id).Payload.Preconditions);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, DramaFixtures.View(state), bindings));

        var release = DramaFixtures.MakeFact("release", "cover", 1201,
            ("a", "becky"), ("b", "dean"), ("kind", "none")) with { StepIndex = 2 };
        var released = state with { Facts = [cover, release], StepIndex = 3 };
        Assert.Equal(false, CelEvaluator.Evaluate(expression, DramaFixtures.View(released), bindings));
    }

    [Fact]
    public void FacadeCoverDoesNotOverrideTheTargetsConfiguredRefusal()
    {
        var wife = DramaFixtures.Agent("becky", DramaRoles.Wife, arousal: 0m);
        wife.Dims["sex.libido"] = 0m;
        wife.Dims["disposition.conscience"] = 100m;
        wife.Dims["disposition.boundaryFirmness"] = 100m;
        wife.Dims["affect.guilt"] = 100m;
        var other = DramaFixtures.Agent("dean", DramaRoles.Other, arousal: 60m);
        other.Dims["drive.pursuit"] = 70m;
        var cover = DramaFixtures.MakeFact("cover", "cover", 1200,
            ("a", "becky"), ("b", "dean"), ("kind", "table"), ("scope", "facade"));
        var state = DramaFixtures.State(agents: [wife, other], facts: [cover]);
        var bindings = new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" };

        Assert.NotEmpty(AdvanceMatrix.ActFailures(LoadPackStorylet("act.touch.clothed.other"), bindings,
            state.Facts, DramaFixtures.View(state), DramaFixtures.AdvanceResponsePolicy()));
    }

    [Theory]
    [InlineData("act.breast", "2d", RoomGraph.UpperBodyActFamily)]
    [InlineData("act.bare-skin", "2a", RoomGraph.UpperBodyActFamily)]
    [InlineData("act.undress", "2b", RoomGraph.FullBodyActFamily)]
    [InlineData("act.grind.through-cloth", "1g", RoomGraph.FullBodyActFamily)]
    [InlineData("act.grind.bare", "2e", RoomGraph.FullBodyActFamily)]
    [InlineData("act.kiss", "1c", RoomGraph.FaceLevelWarmUpFamily)]
    [InlineData("act.touch.clothed", "1f", RoomGraph.WarmUpFamily)]
    [InlineData("act.manual.him", "3a", "manual")]
    [InlineData("act.manual.her", "3b", "manual")]
    [InlineData("act.manual.mutual", "3c", "manual")]
    public void FacadeFamily_AndFacadeFamilyForCode_MatchD601CoverClassification(
        string storyletId, string code, string expectedFamily)
    {
        var storylet = LoadPackStorylet(storyletId);
        Assert.Equal(expectedFamily, RoomGraph.FacadeFamily(storylet.Payload));
        Assert.Equal(expectedFamily, RoomGraph.FacadeFamilyForCode(code));
    }

    [Fact]
    public void WaistStandingCover_AdmitsTouchAndManuals_AndRejectsBreastBareSkinUndressAndAllGrinding()
    {
        var living = LoadPartyRoom("living-room");

        // Admitted behind living-room.drinks-sideboard (waist standing cover, risk 25 <= 60).
        foreach (var id in new[] { "act.touch.clothed", "act.manual.him", "act.manual.her", "act.manual.mutual" })
        {
            var family = RoomGraph.FacadeFamily(LoadPackStorylet(id).Payload);
            var reading = RoomGraph.ReadFacadeForAudience(living, ["husband", "guests"], family, 2, maxDiscoverRisk: 60m);
            Assert.NotNull(reading);
            Assert.Equal("living-room.drinks-sideboard", reading!.ZoneId);
        }

        // Rejected behind waist/chest covers — require upper-body or whole-body cover.
        foreach (var id in new[]
        {
            "act.breast", "act.bare-skin", "act.undress",
            "act.grind.through-cloth", "act.grind.bare",
            "act.kiss", "act.neck", "act.hold", "act.oral.him",
        })
        {
            var family = RoomGraph.FacadeFamily(LoadPackStorylet(id).Payload);
            Assert.Null(RoomGraph.ReadFacadeForAudience(living, ["husband", "guests"], family, 2, maxDiscoverRisk: 60m));
        }
    }

    [Fact]
    public void DiscoverRiskCeiling_EliminatesFloorHideBehindCouch_AndMissingRiskFailsFast()
    {
        var living = LoadPartyRoom("living-room");
        var onlyCouch = living with
        {
            CoverZones = living.CoverZones!.Where(z => z.Id == "living-room.couch-back-hearth").ToList(),
        };

        // Floor-hide (discoverRisk 85) is rejected at ceiling 60.
        Assert.Null(RoomGraph.ReadFacadeForAudience(onlyCouch, ["husband", "guests"], RoomGraph.WarmUpFamily, 2, maxDiscoverRisk: 60m));

        // Missing DiscoverRisk fails fast with DRAMA-CFG-002 (no silent fallback).
        var missingRisk = onlyCouch with
        {
            CoverZones = [onlyCouch.CoverZones[0] with { DiscoverRisk = null }],
        };
        var ex = Assert.Throws<DramaConfigurationException>(() =>
            RoomGraph.ReadFacadeForAudience(missingRisk, ["husband", "guests"], RoomGraph.WarmUpFamily, 2, maxDiscoverRisk: 60m));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void CoveredRelocation_MovesRoomsWhenOriginHasNoViableCover_AndEmptyRoomBecomesPrivate()
    {
        var livingNoViable = LoadPartyRoom("living-room");
        livingNoViable = livingNoViable with
        {
            CoverZones = livingNoViable.CoverZones!.Where(z => z.Id == "living-room.couch-back-hearth").ToList(),
        };
        var gameRoom = LoadPartyRoom("game-room");
        var map = LocationMap.From([livingNoViable, gameRoom]);

        var wife = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "living-room");
        var other = DramaFixtures.Agent("other", DramaRoles.Other, location: "living-room");
        var husband = DramaFixtures.Agent("husband", DramaRoles.Husband, location: "living-room");
        var agents = new[] { wife, other, husband };
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "wife", ["other"] = "other" };
        var coverBeat = LoadPackStorylet("cover.pair.take");

        // Origin has only high-risk couch floor-hide (85 > 60), so relocation moves to game-room (bar risk 20).
        var dest = ScenePlacement.TryResolve(
            coverBeat.Payload,
            bindings,
            agents,
            map,
            coverBeat.Id,
            hasViableCover: place => RoomGraph.HasViableCoverZone(
                place,
                place.Id == "living-room" ? ["husband", "guests"] : [],
                2,
                maxDiscoverRisk: 60m));
        Assert.Equal("game-room", dest);
        Assert.True(ScenePlacement.RelocationApplied(coverBeat.Payload, bindings, agents, map, dest));

        // Nobody else is in game-room -> EncounterAxesDerivation classifies it Private, NOT Public+Covered.
        var emptyRoomState = DramaFixtures.State(agents:
        [
            wife with { LocationId = "game-room" },
            other with { LocationId = "game-room" },
            husband,
        ]);
        var participants = new EncounterParticipantSet("wife", ["other"], [], EncounterHusbandRole.Outsider, "husband", [], 2);
        var env = new ScenarioEnvironment("party", "The Party", "high", "normal", "brief", "true");
        var reading = EncounterAxesDerivation.Derive(participants, emptyRoomState, gameRoom, env, EncounterOrigin.Spontaneous, maxCoverDiscoverRisk: 60m);
        Assert.Equal(EncounterSetting.Private, reading.Axes.Setting);
        Assert.Equal(EncounterExposure.None, reading.Axes.Exposure);
    }

    [Fact]
    public void CoverPairTake_ResolvesConcreteZone_StampsCommittedFacts_AndCarriesCleanContract()
    {
        var coverBeat = LoadPackStorylet("cover.pair.take");
        var joinedIncludes = string.Join(" ", coverBeat.Payload.Contract.MustInclude);
        Assert.DoesNotContain("pulls the other down", joinedIncludes, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("back of a sofa", joinedIncludes, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("leaves the room the party is in", joinedIncludes, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("away from the group", coverBeat.Payload.Contract.StopCondition, StringComparison.OrdinalIgnoreCase);

        var living = LoadPartyRoom("living-room");
        var setup = DramaFixtures.Setup() with { Locations = [living] };
        var env = new ScenarioEnvironment("party", "The Party", "high", "normal", "brief", "true");
        var pacing = new PacingBudget(DramaGranularity.Normal, new BeatRange(2, 4), new BeatRange(1, 2), PacingDensity.Scene, 1.0m);
        var brief = SceneBriefBuilder.Build(new SceneFrame(
            setup, living, env, pacing, [coverBeat], ["wife", "other"], ["Guest"],
            HasOpenScene: false, SceneNumber: 1, BeatsCommittedInScene: 0, Rung: 2,
            CoverKind: "none", PairConcealed: false,
            Situation: new ActSituation(ActSituationKind.Facade, 2, true, 0),
            OpensScene: true, Selected: coverBeat, MaxCoverDiscoverRisk: 60m));

        Assert.NotNull(brief.FacadeSightline);
        Assert.Equal("living-room.drinks-sideboard", brief.FacadeSightline!.ZoneId);
        Assert.Equal("sideboard", brief.FacadeSightline.ZoneKind);

        var zone = RoomGraph.Zone(living, brief.FacadeSightline.ZoneId);
        var contracts = ContractBuilder.Build(new ContractRequest(
            coverBeat,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "wife", ["other"] = "other" },
            [], [], new TempoBounds(TempoMode.Scene, new WordRange(150, 350)), "tempo.steady", 2, [],
            new Dictionary<string, AgentControl>(StringComparer.Ordinal) { ["wife"] = AgentControl.Engine, ["other"] = AgentControl.Engine },
            new Dictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "Becky", ["other"] = "Dean" },
            new Dictionary<string, string>(StringComparer.Ordinal),
            Brief: brief,
            RelocationApplied: false,
            FacadeCoverZone: zone));

        Assert.Contains(contracts.Positions[0].Contract.MustInclude,
            c => c.Contains("the tall oak drinks sideboard", StringComparison.Ordinal)
                 && c.Contains("without leaving the room", StringComparison.Ordinal));

        // StateCommitter stamps the resolved ZoneKind ('sideboard') and ZoneId onto cover & cover-change facts.
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("wife", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("other", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("husband", DramaRoles.Husband, location: "living-room"),
        ], dyads:
        [
            new DyadRuntime("wife", "other", null, new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["concealment"] = 0m,
                ["refusalWear"] = 0m,
            }),
        ]);
        var plan = DramaFixtures.Plan(coverBeat.Id, checks: []) with
        {
            Brief = brief,
            RoleBindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "wife", ["other"] = "other" },
        };
        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            coverBeat,
            [
                DramaFixtures.MakeFactType("cover"),
                DramaFixtures.MakeFactType("cover-change"),
                DramaFixtures.MakeFactType("wife-desire-other"),
                DramaFixtures.MakeFactType("desire-spoken"),
                DramaFixtures.MakeFactType("scene-open"),
                DramaFixtures.MakeFactType("scene-close"),
            ],
            Array.Empty<ArcRecognizerEntry>(),
            [coverBeat],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["living-room"] = 20m },
            LocationMap.From([living]),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            "living-room",
            DramaFixtures.FactIds()),
            []);

        var coverFact = Assert.Single(commit.NewFacts, f => f.FactTypeId == "cover");
        Assert.Equal("sideboard", coverFact.Args["kind"]);
        Assert.Equal("living-room.drinks-sideboard", coverFact.Args["zoneId"]);
        Assert.Equal("facade", coverFact.Args["scope"]);

        var changeFact = Assert.Single(commit.NewFacts, f => f.FactTypeId == "cover-change");
        Assert.Equal("sideboard", changeFact.Args["to"]);
        Assert.Equal("living-room.drinks-sideboard", changeFact.Args["zoneId"]);
    }

    [Fact]
    public void OpenFacadeAct_AtCommittedZone_StaysInPlace_AndStagesStandingWithoutMissionary()
    {
        var living = LoadPartyRoom("living-room");
        var sideboard = RoomGraph.Zone(living, "living-room.drinks-sideboard")!;

        // 3b (act.manual.her) behind standing sideboard stages Standing, NOT Missionary.
        var manualHer = LoadPackStorylet("act.manual.her");
        var stagingHer = ActStaging.Select(
            manualHer.Payload, ["floor", "seat", "wall", "table"], "partial", null,
            entryId: manualHer.Id, facadeCoverZone: sideboard);
        Assert.NotNull(stagingHer);
        Assert.Equal("Standing", stagingHer!.Position);

        // 3a (act.manual.him) behind standing sideboard stages Standing Close instead of kneeling at his hip.
        var manualHim = LoadPackStorylet("act.manual.him");
        var stagingHim = ActStaging.Select(
            manualHim.Payload, ["floor", "seat", "wall", "table"], "partial", null,
            entryId: manualHim.Id, facadeCoverZone: sideboard);
        Assert.NotNull(stagingHim);
        Assert.Equal("Standing Close", stagingHim!.Position);

        // AlreadyAtFacadeCover emits FacadeCoverContinuationClause and stay-in-place FacadeCoverClause (no second move).
        var clauses = ActStaging.Clauses(stagingHer, continuesInStaging: false, continuesAtFacadeCover: true);
        Assert.Contains(ActStaging.FacadeCoverContinuationClause, clauses);
        Assert.DoesNotContain(ActStaging.StagingEntryClause, clauses);
    }

    [Fact]
    public void WaistCoverClothedTouch_DoesNotAllowBreastOrUpperBodyCupping()
    {
        var living = LoadPartyRoom("living-room");
        var sideboard = RoomGraph.Zone(living, "living-room.drinks-sideboard")!;
        var storylet = LoadPackStorylet("act.touch.clothed.other");
        var setup = DramaFixtures.Setup() with { Locations = [living] };
        var env = new ScenarioEnvironment("party", "The Party", "high", "normal", "brief", "true");
        var pacing = new PacingBudget(DramaGranularity.Normal, new BeatRange(2, 4), new BeatRange(1, 2), PacingDensity.Scene, 1.0m);
        var brief = SceneBriefBuilder.Build(new SceneFrame(
            setup, living, env, pacing, [storylet], ["wife", "other"], ["Guest"],
            HasOpenScene: false, SceneNumber: 1, BeatsCommittedInScene: 0, Rung: 1,
            CoverKind: "none", PairConcealed: false,
            Situation: new ActSituation(ActSituationKind.Facade, 1, true, 0),
            OpensScene: true, Selected: storylet, MaxCoverDiscoverRisk: 60m));

        Assert.NotNull(brief.FacadeSightline);
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "wife", ["other"] = "other" },
            [], [], new TempoBounds(TempoMode.Scene, new WordRange(150, 350)), "tempo.steady", 1, [],
            new Dictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["wife"] = AgentControl.Engine,
                ["other"] = AgentControl.Engine,
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "Becky",
                ["other"] = "Dean",
            },
            new Dictionary<string, string>(StringComparer.Ordinal),
            Brief: brief,
            RelocationApplied: false,
            FacadeCoverZone: sideboard));

        foreach (var position in contracts.Positions)
        {
            Assert.Contains(
                position.Contract.MustNot,
                clause => clause.Contains("breast", StringComparison.OrdinalIgnoreCase)
                          && clause.Contains("covered lower body", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void FacadeNearCatch_TriggersObservationAndAwarenessPass_WhilePreservingSpatialGrounding()
    {
        var nearCatch = LoadPackStorylet("facade.near-catch");
        var living = LoadPartyRoom("living-room");
        var wife = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "living-room");
        var other = DramaFixtures.Agent("other", DramaRoles.Other, location: "living-room");
        var husband = DramaFixtures.Agent("husband", DramaRoles.Husband, location: "living-room");
        husband.Dims["disposition.attentiveness"] = 30m;
        husband.Dims["disposition.perceptiveness"] = 25m;

        var coverFact = new Fact(
            "f-cov", "cover",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "wife",
                ["b"] = "other",
                ["kind"] = "sideboard",
                ["scope"] = "facade",
                ["zoneId"] = "living-room.drinks-sideboard",
            },
            "Engine", FactChannels.Private, true, 1200, 5, false, null, null);
        var actFact = new Fact(
            "f-act", "intimacy-step",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "wife",
                ["b"] = "other",
                ["code"] = "1f",
                ["scene"] = 1m,
            },
            "Engine", FactChannels.Private, true, 1205, 6, false, null, null);
        var openFact = new Fact(
            "f-open", SceneBoundary.OpenFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "wife",
                ["b"] = "other",
                ["scene"] = 1m,
            },
            "Engine", FactChannels.Private, true, 1200, 5, false, null, null);
        var state = DramaFixtures.State(agents: [wife, other, husband], facts: [openFact, coverFact, actFact]);
        var celBindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "wife",
            ["other"] = "other",
            ["husband"] = "husband",
        };
        Assert.Equal(true, CelEvaluator.Evaluate(CelParser.Parse(nearCatch.Payload.Preconditions), DramaFixtures.View(state), celBindings));

        var nearFact = new Fact(
            "f-near", SceneBoundary.NearDiscoveryFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "husband",
                ["b"] = "wife",
                ["how"] = "saw",
                ["what"] = "movement behind the cover",
            },
            "Engine", FactChannels.Public, true, 1210, 7, false, null, null);
        var plan = DramaFixtures.Plan(nearCatch.Id, checks: []) with
        {
            StepIndex = 7,
            RoleBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "wife",
                ["other"] = "other",
                ["husband"] = "husband",
            },
        };
        var workingLocations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["wife"] = "living-room",
            ["other"] = "living-room",
            ["husband"] = "living-room",
        };

        // Grounded in living-room's authored sightline -> writes observed-interaction!
        var observed = DiscoveryObservation.Apply(
            state, [nearFact], plan, nearCatch.Payload, LocationMap.From([living]),
            workingLocations, ConcealmentState.InForce(state.Facts), DramaFixtures.FactIds());
        var obs = Assert.Single(observed);
        Assert.Equal("saw", obs.Args["how"]);
        Assert.Equal("other", obs.Args["c"]);

        // AwarenessPass raises husband attentiveness (+3) and perceptiveness (+1).
        var awareness = AwarenessPass.Apply(state, [nearFact], plan, DramaFixtures.AwarenessPolicy());
        Assert.NotNull(awareness);
        Assert.Equal(3m, awareness!.AttentivenessDelta);
        Assert.Equal(1m, awareness.PerceptivenessDelta);

        // No authored sightline in room -> DiscoveryObservation still refuses (D-592 preserved).
        var noSightlines = living with { Sightlines = [] };
        var ungrounded = DiscoveryObservation.Apply(
            state, [nearFact], plan, nearCatch.Payload, LocationMap.From([noSightlines]),
            workingLocations, ConcealmentState.InForce(state.Facts), DramaFixtures.FactIds());
        Assert.Empty(ungrounded);
    }

    [Fact]
    public void CoverPairTake_InGuestOccupiedPublicRoomWithHusbandOutside_ResolvesCoverZoneAndInjectsNamedCoverClause()
    {
        // D-637 (session c477a2ba step 7): when Ken is in garden (Situation.Kind == Open) while guests are in living-room,
        // standalone cover.pair.take must still resolve living-room.drinks-sideboard and inject FacadeTakeCoverClause so
        // "the cover spot named in this contract" actually names the spot!
        var living = LoadPartyRoom("living-room");
        var coverTake = LoadPackStorylet("cover.pair.take");
        var setup = DramaFixtures.Setup() with { Locations = [living] };
        var environment = setup.Environments![0];
        var (_, pacing) = DramaFixtures.PacingBudgets().First();

        var brief = SceneBriefBuilder.Build(new SceneFrame(
            setup,
            living,
            environment,
            pacing,
            [coverTake],
            ["becky", "dean"],
            ["Guest 1", "Host"],
            HasOpenScene: false,
            SceneNumber: 0,
            BeatsCommittedInScene: 0,
            Rung: 2,
            CoverKind: null,
            PairConcealed: false,
            Situation: new ActSituation(ActSituationKind.Open, 2, false, 0),
            Selected: coverTake,
            MaxCoverDiscoverRisk: 60m));

        Assert.NotNull(brief.FacadeSightline);
        Assert.Equal("living-room.drinks-sideboard", brief.FacadeSightline!.ZoneId);

        var zone = RoomGraph.Zone(living, brief.FacadeSightline.ZoneId);
        var contracts = ContractBuilder.Build(new ContractRequest(
            coverTake,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief,
            RelocationApplied: false,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            FacadeCoverZone: zone));

        foreach (var pos in contracts.Positions)
        {
            Assert.Contains(pos.Contract.MustInclude, clause =>
                clause.Contains(brief.FacadeSightline.ZoneLabel, StringComparison.Ordinal));
        }
    }
}
