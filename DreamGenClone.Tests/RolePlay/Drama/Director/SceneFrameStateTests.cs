using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// S3 (SCENE-FRAMING DESIGN A.3, E.2, E.3, F.3): the frame's DYNAMIC half. These tests pin the three state readings, the
/// precedence of state over the authored bands, the mid-scene recomputation the brief performs, the two recorded events,
/// and the pack entries the whole mechanism needs.
/// </summary>
public sealed class SceneFrameStateTests
{
    // ── The band mapping: the engine's one partition, and the four-band window ─────────────────────────────

    [Theory]
    [InlineData(0, "exposed")]
    [InlineData(33, "exposed")]
    [InlineData(34, "partly")]
    [InlineData(66, "partly")]
    [InlineData(67, "hidden")]
    [InlineData(100, "hidden")]
    public void Concealment_UsesTheEnginePartition(decimal reading, string band)
        => Assert.Equal(band, FrameBands.Name(FrameBands.Concealment(reading)));

    [Theory]
    [InlineData(0, "quiet")]
    [InlineData(33, "quiet")]
    [InlineData(34, "muffled")]
    [InlineData(66, "muffled")]
    [InlineData(67, "carries")]
    [InlineData(100, "carries")]
    public void Noise_UsesTheSamePartition(decimal reading, string band)
        => Assert.Equal(band, FrameBands.Name(FrameBands.Noise(reading)));

    [Theory]
    [InlineData(0, "brief")]
    [InlineData(24, "brief")]
    [InlineData(25, "some")]
    [InlineData(49, "some")]
    [InlineData(50, "long")]
    [InlineData(79, "long")]
    [InlineData(80, "open")]
    [InlineData(100, "open")]
    public void Opportunity_IsTheFourBandWindow(decimal reading, string band)
        => Assert.Equal(band, FrameBands.Name(FrameBands.Opportunity(reading)));

    // ── State wins where it exists; the authored reading is the fallback and never throws ──────────────────

    [Fact]
    public void TheWindow_ReadsTheStateBand_WhenTheDimensionExists()
    {
        // The room and the environment both say 'long'; the pair's own window says brief. The STATE wins.
        var brief = Build(GuestRoom, Party(), opportunity: 10m);

        Assert.Equal("brief", brief.Opportunity);
        Assert.Equal(1, brief.BudgetMin);
        Assert.Equal(2, brief.BudgetMax);
        Assert.Equal("now", brief.Urgency);
        Assert.Contains("minutes, not an hour", brief.Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWindow_FallsBackToTheAuthoredBand_WhenTheDimensionIsAbsent()
    {
        // A pre-S3 frame (no dyad dimensions). The environment says long and the place says long: the brief is S2's.
        var brief = Build(GuestRoom, Party(), opportunity: null);

        Assert.Equal("long", brief.Opportunity);
        Assert.Equal(4, brief.BudgetMin);
        Assert.Equal(8, brief.BudgetMax);
        Assert.Contains("nobody has moved it", brief.Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingDimension_DoesNotThrow_AndEveryReadingIsOptional()
    {
        // This is the design's "seed all pairs at genesis" safety net: a frame with NO state still builds.
        var frame = new SceneFrame(
            Setup(GuestRoom, [Party()]),
            GuestRoom,
            Party(),
            Pacing(DramaGranularity.Normal),
            [],
            ["becky", "dean"],
            [],
            false,
            0,
            0,
            3,
            null,
            false);

        var brief = SceneBriefBuilder.Build(frame);

        Assert.Equal("long", brief.Opportunity);
        Assert.Equal("exposed", brief.Concealment);
        Assert.NotNull(brief.Render());
    }

    [Fact]
    public void ThePlaceStillNarrowsTheStateWindow_ACorridorIsBriefWhateverTheNightIsDoing()
    {
        // S2's measured claim survives S3: the place is a ceiling on the room, not on the night.
        var brief = Build(Hallway, Party(), opportunity: 95m);

        Assert.Equal("brief", brief.Opportunity);
        Assert.Equal(2, brief.BudgetMax);
    }

    [Fact]
    public void Concealment_StateOverridesTheCoverFact_AndLiftsTheUndressLimitAndExposure()
    {
        // A hidden pair in the hallway: the cover lifts 'none' to 'full', and a look gets nothing.
        var hidden = Build(Hallway, Party(), concealment: 80m);
        var partly = Build(Hallway, Party(), concealment: 50m);
        var exposed = Build(Hallway, Party(), concealment: 10m);

        Assert.Equal("full", hidden.UndressLimit);
        Assert.Equal("hidden", hidden.Concealment);
        Assert.Equal("safe", hidden.ExposureOdds);
        Assert.DoesNotContain(SceneBriefBuilder.NakedClause, hidden.MustNotClauses);

        Assert.Equal("partial", partly.UndressLimit);
        Assert.Equal("glimpsed", partly.ExposureOdds);
        Assert.Equal("partly", partly.Concealment);

        Assert.Equal("none", exposed.UndressLimit);
        Assert.Equal("seen", exposed.ExposureOdds);
        Assert.Contains(SceneBriefBuilder.NakedClause, exposed.MustNotClauses);
    }

    [Fact]
    public void Noise_IsFlooredByThePlace_ALoudRoomCannotHideItsOwnNoise()
    {
        // quiet dyad in a carrying room still carries; a muffled room with loud pair carries.
        var quietHallway = Build(Hallway, Party(), noise: 10m);
        var loudGuestRoom = Build(GuestRoom, Party(), noise: 75m);

        Assert.Equal("quiet", quietHallway.Noise);
        Assert.Equal("carries", quietHallway.Audibility);
        Assert.Equal("carries", loudGuestRoom.Noise);
        Assert.Equal("carries", loudGuestRoom.Audibility);
    }

    // ── The mid-scene recomputation: the four readings move with the state ─────────────────────────────────

    [Fact]
    public void TheWholeBriefIsRecomputed_WhenTheWindowShrinksMidScene()
    {
        // Same place, same environment, same pacing, same admitted set: only the pair's window changed. This environment
        // is a quiet house, so urgency has somewhere to rise TO; under the party's high traffic and critical discretion it
        // is already `now` at either band (an honest limit of the fixture, not of the reading).
        var wide = Build(GuestRoom, QuietHouse(), opportunity: 70m, admitted: AdmittedFinishStorylets());
        var narrow = Build(GuestRoom, QuietHouse(), opportunity: 15m, admitted: AdmittedFinishStorylets());

        Assert.Equal("long", wide.Opportunity);
        Assert.Equal("brief", narrow.Opportunity);
        Assert.NotEqual(wide.BudgetMax, narrow.BudgetMax);
        Assert.Equal("soft", wide.Urgency);
        Assert.Equal("now", narrow.Urgency);

        // The window is a mandatory clause too: an inside finish needs a moment to deal with afterwards, and brief is not.
        Assert.DoesNotContain(SceneBriefBuilder.InsideFinishClause, wide.MustNotClauses);
        Assert.Contains(SceneBriefBuilder.InsideFinishClause, narrow.MustNotClauses);
        Assert.Contains("no time to deal with the aftermath", narrow.Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void ExposureAndInterruption_AreRecomputed_WhenTheCoverFails()
    {
        // A quiet private room, so the cover is the only thing that moves: hidden -> low, exposed -> moderate.
        var covered = Build(GuestRoom, QuietHouse(), concealment: 70m);
        var failed = Build(GuestRoom, QuietHouse(), concealment: 10m);

        Assert.Equal("hidden", covered.Concealment);
        Assert.Equal("safe", covered.ExposureOdds);
        Assert.Equal("low", covered.InterruptionOdds);

        Assert.Equal("exposed", failed.Concealment);
        Assert.Equal("seen", failed.ExposureOdds);
        Assert.Equal("moderate", failed.InterruptionOdds);
        Assert.Equal(1, InterruptionRank(failed.InterruptionOdds) - InterruptionRank(covered.InterruptionOdds));

        // The undress lift is the concealment reading's third reader: hidden lifts a partial place all the way.
        var coveredHotTub = Build(HotTub, QuietHouse(), concealment: 70m);
        var failedHotTub = Build(HotTub, QuietHouse(), concealment: 10m);
        Assert.Equal("full", coveredHotTub.UndressLimit);
        Assert.Equal("partial", failedHotTub.UndressLimit);
    }

    [Fact]
    public void ABriefWindow_ForbidsAnInsideFinish_InAPlaceThatWouldHostOne_EvenWithNothingAdmitted()
    {
        // The window's one mandatory clause is a property of the SITUATION, not a projection of this beat's admitted set:
        // a guest room at a brief window forbids an inside finish whether or not one was on offer.
        var wide = Build(GuestRoom, Party(), opportunity: 60m);
        var brief = Build(GuestRoom, Party(), opportunity: 10m);

        Assert.Empty(wide.MustNotClauses);
        Assert.Contains(SceneBriefBuilder.InsideFinishClause, brief.MustNotClauses);

        // A place that cannot host an inside finish anyway (the hallway) gains nothing from the window rule.
        var hallway = Build(Hallway, Party(), opportunity: 10m);
        Assert.DoesNotContain(SceneBriefBuilder.InsideFinishClause, hallway.MustNotClauses);
    }

    // ── The recorded events ─────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AWindowChange_IsPrintedAsAnEvent_NotJustANumber()
    {
        var facts = new List<Fact>
        {
            Fact("opportunity-change", 5, 3, ("a", "becky"), ("b", "dean"), ("to", "brief"), ("why", "phone-message")),
        };
        var brief = Build(GuestRoom, Party(), opportunity: 15m, facts: facts, openedAtStep: 3);

        Assert.Equal("a message on her phone; the window is now brief", brief.WindowMove);
        Assert.Contains("The window has moved: a message on her phone; the window is now brief.", brief.Render(), StringComparison.Ordinal);
        Assert.Contains("window moved: a message on her phone", brief.SummaryLine(), StringComparison.Ordinal);
    }

    [Fact]
    public void ACoverChange_IsPrintedAsAnEvent_AndTheNewestWins()
    {
        var facts = new List<Fact>
        {
            Fact("cover-change", 4, 3, ("a", "becky"), ("b", "dean"), ("to", "table"), ("how", "taken")),
            Fact("cover-change", 6, 4, ("a", "becky"), ("b", "dean"), ("to", "none"), ("how", "failed")),
        };
        var brief = Build(Hallway, Party(), concealment: 10m, facts: facts, openedAtStep: 3);

        Assert.Equal("failed (none)", brief.CoverEvent);
        Assert.Contains("The cover has moved: failed (none).", brief.Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void AMoverFromAnEarlierScene_IsNotPrintedAsThisScenes()
    {
        var facts = new List<Fact>
        {
            Fact("opportunity-change", 2, 2, ("a", "becky"), ("b", "dean"), ("to", "open"), ("why", "last-guest-left")),
        };
        // The scene opened at step 5; the only mover happened at step 2, in a scene that already closed.
        var brief = Build(GuestRoom, Party(), opportunity: 60m, facts: facts, openedAtStep: 5);

        Assert.Null(brief.WindowMove);
        Assert.Contains("nobody has moved it", brief.Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void AWorldWindowChange_ThatNamesNobody_IsStillAboutThePairsWindow()
    {
        var facts = new List<Fact>
        {
            Fact("opportunity-change", 5, 3, ("to", "open"), ("why", "last-guest-left")),
        };
        var brief = Build(GuestRoom, Party(), opportunity: 85m, facts: facts, openedAtStep: 3);

        Assert.Equal("the last guest has gone; the window is now open", brief.WindowMove);
    }

    // ── The pack: the dimensions, the drift, the facts and the eight beats ─────────────────────────────────

    [Fact]
    public void ThePackDeclaresTheThreeFrameDimensions_WithTheirRangesWriteSetsAndBands()
    {
        var expected = new Dictionary<string, (string Label, string[] Writable, string Band)>(StringComparer.Ordinal)
        {
            ["dyad.opportunity"] = ("The window", ["Effect"], "0-24 brief, 25-49 some, 50-79 long, 80-100 open"),
            ["dyad.concealment"] = ("Cover", ["Effect"], "<=33 exposed, 34-66 partly, >=67 hidden"),
            ["dyad.noise"] = ("Noise", ["Effect", "Drift"], "<=33 quiet, 34-66 muffled, >=67 carries"),
        };

        foreach (var pair in expected)
        {
            var payload = Dimension(pair.Key);
            Assert.Equal(DimensionOwner.Dyad, payload.Owner);
            Assert.Equal(0m, payload.Min!.Value);
            Assert.Equal(100m, payload.Max!.Value);
            Assert.Equal(2, payload.Precision!.Value);
            Assert.True(payload.Symmetric);
            Assert.Equal(pair.Value.Label, payload.Label);
            Assert.Equal(pair.Value.Writable, payload.WritableBy.Select(context => context.ToString()).ToArray());
            Assert.Contains(pair.Value.Band, payload.Help, StringComparison.Ordinal);
        }

        // ...and the registry agrees, so a content write canonicalises and a CEL read resolves.
        foreach (var path in new[] { "opportunity", "concealment", "noise" })
        {
            Assert.Contains(path, DimensionRegistry.SymmetricDyadDimensions);
            Assert.NotNull(DimensionRegistry.Resolve("dyad", [path]));
            Assert.NotNull(DimensionRegistry.ResolveNumericSpec("dyad", [path]));
        }
    }

    [Fact]
    public void ThePackDeclaresOneNoiseDrift_AndNoDriftOnTheWindowOrTheCover()
    {
        var rule = Drift("drift.dyad.noise");
        Assert.Equal(DriftOwner.Dyad, rule.Owner);
        Assert.Equal("true", rule.Applies);
        Assert.Equal(["add(dyad(a, b).noise, -25)"], rule.PerHour);

        // A drifting window would be a timer; a drifting cover would relieve the pair of the failure event.
        Assert.False(File.Exists(PackFile("DriftRule", "drift.dyad.opportunity.md")));
        Assert.False(File.Exists(PackFile("DriftRule", "drift.dyad.concealment.md")));
    }

    [Fact]
    public void ThePackDeclaresTheTwoChangeFacts_WithTheirArgsAndTheEventVocabularies()
    {
        var cover = FactType("cover-change");
        Assert.Equal(["a", "b", "to", "how", "scene"], cover.Args.Select(arg => arg.Name).ToArray());
        Assert.Equal([true, true, true, true, false], cover.Args.Select(arg => arg.Required).ToArray());
        Assert.Equal(OutcomeClass.Presence, cover.OutcomeClass);

        var window = FactType("opportunity-change");
        Assert.Equal(["a", "b", "to", "why", "scene"], window.Args.Select(arg => arg.Name).ToArray());
        Assert.Equal([false, false, true, true, false], window.Args.Select(arg => arg.Required).ToArray());

        // The `why` vocabulary is events, never times; the `how` vocabulary is the four cover transitions.
        foreach (var key in new[] { "phone-message", "last-guest-left", "approach", "lock-turned" })
        {
            Assert.Contains(key, window.ExtractionHint, StringComparison.Ordinal);
        }

        foreach (var key in new[] { "taken", "slipped", "failed", "recovered" })
        {
            Assert.Contains(key, cover.ExtractionHint, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ThePackDeclaresTheEightFrameStateBeats_EachWritesStateAndCarriesAContractClause()
    {
        // S3's eight frame.* beats. S4 (SCENE-FRAMING DESIGN D.6/D.10) adds three more entries under the same prefix —
        // frame.near.miss and the two frame.camera.* — but they are NOT environment events with a dyad-dimension write:
        // the near miss writes a near-discovery and the camera pair writes the standing `recorded` fact, and the cameras
        // are staged through the husband. They are asserted by S4WatcherArcTests, so this test names its eight by id
        // instead of listing the directory.
        var expected = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["frame.cover.take"] = "concealment",
            ["frame.cover.fail"] = "concealment",
            ["frame.noise.quieter"] = "noise",
            ["frame.noise.louder"] = "noise",
            ["frame.window.shrinks.phone"] = "opportunity",
            ["frame.window.opens.last-guest"] = "opportunity",
            ["frame.window.shrinks.approach"] = "opportunity",
            ["frame.window.ends.lock"] = "opportunity",
        };

        var storylets = expected.Keys.ToDictionary(
            id => id,
            id => LoadStorylet(Path.Combine(PackPath("Storylet"), id + ".md")),
            StringComparer.Ordinal);

        foreach (var pair in expected)
        {
            var payload = storylets[pair.Key].Payload;
            Assert.True(payload.Initiator.World is true, $"{pair.Key} is an environment event");
            Assert.Single(payload.Contract.MustInclude);
            Assert.NotEmpty(payload.Contract.MustNot);
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains($"dyad(wife, other).{pair.Value}", StringComparison.Ordinal));
            // Eligible inside a scene: the boundary's own pair-scoped open guard.
            Assert.Contains("scene-open", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains("scene-close", payload.Preconditions, StringComparison.Ordinal);
        }

        // ... and the S4 additions are present in the same directory, so the family record is complete.
        foreach (var id in new[] { "frame.near.miss", "frame.camera.plant", "frame.camera.found" })
        {
            Assert.True(File.Exists(Path.Combine(PackPath("Storylet"), id + ".md")), $"missing S4 beat '{id}'.");
        }

        // The two cover beats and the four window beats record the event as well as the number.
        Assert.Contains(storylets["frame.cover.take"].Payload.Effects, e => e.Contains("'cover-change'", StringComparison.Ordinal));
        Assert.Contains(storylets["frame.cover.fail"].Payload.Effects, e => e.Contains("'cover-change'", StringComparison.Ordinal));
        foreach (var id in new[]
                 {
                     "frame.window.shrinks.phone", "frame.window.opens.last-guest",
                     "frame.window.shrinks.approach", "frame.window.ends.lock",
                 })
        {
            var effects = storylets[id].Payload.Effects;
            Assert.Contains(effects, e => e.Contains("'opportunity-change'", StringComparison.Ordinal));
            Assert.Contains(effects, e => e.Contains("world.scene.number", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void GenesisSeedsEveryDyadWithTheThreeFrameDimensions()
    {
        // The design's "seed all pairs at genesis or the first read throws": build a real draft and look at its dyad
        // vectors. Every dyad carries all three — the GenesisValidator requires every symmetric dimension in every dyad,
        // and this is the direct evidence that the builder writes them, not just that the registry lists them.
        var draft = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisDraftBuilder.Build(
            DreamGenClone.Tests.RolePlay.Drama.Genesis.GenesisTestData.Input());

        Assert.NotEmpty(draft.Seed.Dyads);
        foreach (var dyad in draft.Seed.Dyads)
        {
            foreach (var dimension in new[] { "opportunity", "concealment", "noise" })
            {
                Assert.True(
                    dyad.Vector.ContainsKey(dimension),
                    $"genesis dyad {dyad.A}->{dyad.B} has no '{dimension}' seed");
            }

            // The window opens at the default environment's band (the fixture authors none: the neutral 50).
            Assert.Equal(50m, dyad.Vector["opportunity"]);
            Assert.Equal(0m, dyad.Vector["concealment"]);
            Assert.Equal(0m, dyad.Vector["noise"]);
        }

        Assert.Equal(
            // REFUSAL-WEAR (2026-11-22): the wife-other wear joined the symmetric state dimensions, so genesis seeds it in
            // every dyad beside the three frame readings.
            ["familiarity", "access", "friction", "stakes", "peakFinishIntensity", "opportunity", "concealment", "noise", "refusalWear"],
            DimensionRegistry.SymmetricDyadDimensions);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────────────────────────────────

    private static int InterruptionRank(string band) => band switch
    {
        "low" => 0, "moderate" => 1, "high" => 2, _ => 3,
    };

    private static Fact Fact(string type, int clock, int step, params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            values[pair.Key] = pair.Value;
        }

        return new Fact(type + ":" + step, type, values, "Content", "Private", true, clock, step, false, null, null);
    }

    private static SceneBrief Build(
        LocationDefinition place,
        ScenarioEnvironment environment,
        decimal? opportunity = null,
        decimal? concealment = null,
        decimal? noise = null,
        IReadOnlyList<StoryletEntry>? admitted = null,
        IReadOnlyList<Fact>? facts = null,
        int openedAtStep = 0,
        int beatsCommitted = 1)
    {
        var setup = Setup(place, [environment]);
        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            Pacing(DramaGranularity.Normal),
            admitted ?? [],
            ["becky", "dean"],
            [],
            HasOpenScene: beatsCommitted > 0,
            SceneNumber: 1,
            BeatsCommittedInScene: beatsCommitted,
            Rung: 3,
            CoverKind: null,
            PairConcealed: false,
            opportunity,
            concealment,
            noise,
            facts,
            openedAtStep));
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

    /// <summary>A quiet house: no traffic and ordinary discretion, so the window's band is the only pressure on urgency.</summary>
    private static ScenarioEnvironment QuietHouse() => new("house-asleep", "The house is asleep", "none", "normal", "long", "true");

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

    private static IReadOnlyList<StoryletEntry> AdmittedFinishStorylets()
    {
        var result = new List<StoryletEntry>(2);
        foreach (var id in new[] { "finish.grinding", "finish.penetrative" })
        {
            result.Add(LoadStorylet(PackFile("Storylet", id + ".md")));
        }

        return result;
    }

    private static StoryletEntry LoadStorylet(string file)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static DimensionDefinition Dimension(string path)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(PackFile("DimensionDefinition", path + ".md")));
        return (DimensionDefinition)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static DriftRule Drift(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(PackFile("DriftRule", id + ".md")));
        return (DriftRule)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static FactType FactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(PackFile("FactType", id + ".md")));
        return (FactType)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static string PackFile(string kind, string name)
        => Path.Combine(PackPath(kind), name);

    private static string PackPath(string kind)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", kind);
}
