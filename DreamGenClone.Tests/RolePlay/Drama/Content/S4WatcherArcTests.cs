using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// S4 (SCENE-FRAMING DESIGN D.2/D.3/D.5/D.6/D.10, F.4; pack <c>drama-core@1.5.0</c>): the watcher's own arc, the
/// suspicion/discovery split, the recorded fact and the path (vi)/(vii) boundary rule. Every assertion reads the committed
/// pack or the engine's pure functions, so a hand edit of a generated entry fails it (P9).
/// </summary>
public sealed class S4WatcherArcTests
{
    private const string PackRoot = "content/drama";

    // ── 1. the four archetypes are RANGES over the same five dimensions ───────────────────────────────────────────────

    /// <summary>The five existing dimensions the four legacy husband archetypes range over.</summary>
    private static readonly string[] ArchetypeDimensions =
    [
        "disposition.voyeurism",
        "disposition.compersion",
        "disposition.riskTolerance",
        "disposition.assertiveness",
        "disposition.jealousy",
    ];

    public static TheoryData<string> Archetypes => new()
    {
        "husband.oblivious", "husband.observer", "husband.proud", "husband.participant",
    };

    [Theory]
    [MemberData(nameof(Archetypes))]
    public void EveryArchetype_IsARangeOverTheSameFiveDimensions(string presetId)
    {
        var preset = ReadPreset(presetId);

        Assert.Equal(PresetLayer.Personality, preset.Layer);
        Assert.Contains("role.husband", preset.Roles);
        foreach (var dimension in ArchetypeDimensions)
        {
            var range = Assert.Single(preset.Ranges.Where(range => range.Path == dimension));
            Assert.True(range.Min <= range.Max, $"{presetId} {dimension}: min {range.Min} > max {range.Max}.");
            Assert.InRange(range.Min, 0m, 100m);
            Assert.InRange(range.Max, 0m, 100m);
        }

        // The awareness axis the "oblivious" response reads is a range too (AWARENESS maps to perceptiveness), so
        // "he noticed nothing" is sampled state and not a label.
        Assert.Contains(preset.Ranges, range => range.Path == "disposition.perceptiveness");
    }

    /// <summary>
    /// The archetypes are ORDERED REGIONS, not four labels: each row of the legacy table is a strictly higher acceptance
    /// and risk region than the row below it, and the full participant is the one row that is high-compersion and
    /// LOW-voyeurism (which is why no stat-derived preset could express it).
    /// </summary>
    [Fact]
    public void TheArchetypes_AreOrderedRegionsOfOneSpace()
    {
        var oblivious = Range("husband.oblivious", "disposition.compersion");
        var observer = Range("husband.observer", "disposition.compersion");
        var proud = Range("husband.proud", "disposition.compersion");
        var participant = Range("husband.participant", "disposition.compersion");

        Assert.True(oblivious.Max < observer.Min, "the oblivious husband tolerates less than the curious observer.");
        Assert.True(observer.Max < proud.Min, "the curious observer tolerates less than the proud partner.");
        Assert.True(Range("husband.oblivious", "disposition.riskTolerance").Max
            < Range("husband.observer", "disposition.riskTolerance").Min);
        Assert.True(Range("husband.observer", "disposition.riskTolerance").Max
            < Range("husband.proud", "disposition.riskTolerance").Min);
        Assert.True(Range("husband.proud", "disposition.riskTolerance").Max
            < Range("husband.participant", "disposition.riskTolerance").Min);

        // Watching is what separates the observer/proud pair from the participant: the participant's voyeurism region is
        // DISJOINT and lower than either of theirs.
        Assert.True(Range("husband.participant", "disposition.voyeurism").Max
            < Range("husband.observer", "disposition.voyeurism").Min);
        Assert.True(Range("husband.participant", "disposition.voyeurism").Max
            < Range("husband.proud", "disposition.voyeurism").Min);

        Assert.True(Range("husband.participant", "disposition.compersion").Min > proud.Min);
        Assert.True(Range("husband.participant", "disposition.jealousy").Max
            < Range("husband.observer", "disposition.jealousy").Min);
    }

    /// <summary>
    /// No engine code branches on an archetype (or any preset) name. The four archetype ids appear only in content and in
    /// the converter that authors them; the decision itself reads dimensions (WatcherPass).
    /// </summary>
    [Fact]
    public void NoEngineCode_NamesAnArchetypePreset()
    {
        var root = TestRepositoryRoot.Find();
        var engineDirectories = new[]
        {
            Path.Combine(root, "DreamGenClone.Domain", "RolePlay", "Drama"),
            Path.Combine(root, "DreamGenClone.Web", "Application", "RolePlay", "Drama"),
        };

        var offenders = new List<string>();
        foreach (var directory in engineDirectories)
        {
            Assert.True(Directory.Exists(directory), $"missing engine directory: {directory}");
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                foreach (var archetype in new[]
                {
                    "husband.oblivious", "husband.observer", "husband.proud", "husband.participant",
                })
                {
                    if (text.Contains(archetype, StringComparison.Ordinal))
                    {
                        offenders.Add($"{Path.GetRelativePath(root, file)} names '{archetype}'");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, string.Join("; ", offenders));

        // And the decision function itself is a dimension table: it names no preset and no archetype.
        var watcher = File.ReadAllText(Path.Combine(
            root, "DreamGenClone.Domain", "RolePlay", "Drama", "Journal", "WatcherPass.cs"));
        Assert.Contains("disposition.voyeurism", watcher, StringComparison.Ordinal);
        Assert.Contains("disposition.compersion", watcher, StringComparison.Ordinal);
        Assert.Contains("disposition.riskTolerance", watcher, StringComparison.Ordinal);
        Assert.Contains("disposition.assertiveness", watcher, StringComparison.Ordinal);
        Assert.Contains("disposition.jealousy", watcher, StringComparison.Ordinal);
        Assert.DoesNotContain("\"husband.", watcher, StringComparison.Ordinal);
    }

    // ── 2. suspicion vs discovery: the evidence, and a suspicion never outscores a discovery ──────────────────────────

    public static TheoryData<string, double, int> Evidence => new()
    {
        { "saw", 0.75d, 2 },
        { "found-evidence", 0.80d, 2 },
        { "cover-failure", 0.65d, 1 },
        { "heard", 0.55d, 1 },
        { "told", 0.50d, 1 },
        { "excuse", 0.35d, 1 },
    };

    [Theory]
    [MemberData(nameof(Evidence))]
    public void ASuspicionIsWorthExactlyItsEvidence(string how, double confidence, int level)
    {
        var fact = Fact("suspected", "f1", ("a", "becky"), ("b", "ken"), ("how", how));
        var (scored, scoredLevel, source) = EvidenceScale.Score(fact, FactObservability.Interpretive);

        Assert.Equal((decimal)confidence, scored);
        Assert.Equal(level, scoredLevel);
        Assert.Equal(how, source);
    }

    /// <summary>
    /// The whole point of the split: every suspicion evidence is strictly weaker than a witnessed event, so a suspicion
    /// can never read as a discovery however confident the writing is.
    /// </summary>
    [Fact]
    public void EverySuspicionEvidence_IsStrictlyBelowAWitnessedEvent()
    {
        foreach (var pair in EvidenceScale.Confidence)
        {
            Assert.True(
                pair.Value < EvidenceScale.Observed,
                $"evidence '{pair.Key}' scores {pair.Value}, which is not below the observed {EvidenceScale.Observed}.");
        }

        var discovered = Fact("discovered", "f2", ("a", "ken"), ("b", "becky"));
        Assert.Equal(EvidenceScale.Observed, EvidenceScale.Score(discovered, FactObservability.Observable).Confidence);

        // A fact that records no evidence keeps the pre-S4 reading: Observable 0.9, Interpretive 0.6.
        Assert.Equal(EvidenceScale.Interpreted, EvidenceScale.Score(Fact("noticed", "f3"), FactObservability.Interpretive).Confidence);
        Assert.Equal(EvidenceScale.Observed, EvidenceScale.Score(Fact("noticed", "f4"), FactObservability.Observable).Confidence);
    }

    /// <summary>
    /// The split reaches the belief the committer writes: a prose `suspected` fact with `how: heard` forms a 0.55 belief,
    /// not the old constant 0.6-of-interpretation, and the same fact with `how: saw` forms a 0.75 one.
    /// </summary>
    [Fact]
    public void TheCommitter_ScoresASuspicionFromItsEvidence()
    {
        var suspected = DramaFixtures.MakeFactType(
            "suspected",
            influence:
            [
                new FactInfluence(
                    "a",
                    ["believe(perceiver, fact('suspected', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ]);

        var heard = CommitSuspicion(suspected, "heard");
        var saw = CommitSuspicion(suspected, "saw");

        Assert.Equal(0.55m, Assert.Single(heard.BeliefUpdates).Confidence);
        Assert.Equal(1, Assert.Single(heard.BeliefUpdates).Level);
        Assert.Equal(0.75m, Assert.Single(saw.BeliefUpdates).Confidence);
        Assert.Equal(2, Assert.Single(saw.BeliefUpdates).Level);
    }

    // ── 3. the watcher's response is chosen from state ────────────────────────────────────────────────────────────────

    [Fact]
    public void APerceptuallyObliviousWatcher_NoticesNothing_AndNothingMovesHim()
    {
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 20m, Voyeurism: 90m, Compersion: 90m, Jealousy: 90m, Tension: 90m,
                Discretion: 5m, Assertiveness: 90m),
            willingnessPermits: true, DramaFixtures.HusbandResponsePolicy());

        Assert.Equal("oblivious", verdict.Response);
        Assert.Equal("perceptiveness", verdict.Drive);
        Assert.Empty(verdict.Effects);
        Assert.Null(verdict.Pretence);
    }

    [Fact]
    public void AJealousTenseWatcherWithNoDiscretion_Confronts()
    {
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 80m, Voyeurism: 20m, Compersion: 20m, Jealousy: 85m, Tension: 70m,
                Discretion: 20m, Assertiveness: 70m),
            willingnessPermits: true, DramaFixtures.HusbandResponsePolicy());

        Assert.Equal("confront", verdict.Response);
        Assert.Equal("jealousy", verdict.Drive);
        Assert.Equal(85m, verdict.Reading);
        Assert.Contains("add(agent(watcher).affect.tension, 5)", verdict.Effects);
    }

    [Fact]
    public void ACompersiveAssertiveWatcher_Joins_WhenThePairPermit()
    {
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 80m, Voyeurism: 20m, Compersion: 90m, Jealousy: 10m, Tension: 20m,
                Discretion: 60m, Assertiveness: 80m),
            willingnessPermits: true, DramaFixtures.HusbandResponsePolicy());

        Assert.Equal("join", verdict.Response);
        Assert.Equal("compersion", verdict.Drive);
    }

    [Fact]
    public void TheSameWatcher_DoesNotJoin_WhenThePairHaveStatedALimit()
    {
        var facts = new List<Fact>
        {
            Fact("boundary-asserted", "f1", ("a", "becky"), ("b", "dean")),
        };

        Assert.False(WatcherPass.WillingnessPermits(facts, Witness()));

        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 80m, Voyeurism: 20m, Compersion: 90m, Jealousy: 10m, Tension: 20m,
                Discretion: 60m, Assertiveness: 80m),
            willingnessPermits: WatcherPass.WillingnessPermits(facts, Witness()), DramaFixtures.HusbandResponsePolicy());

        // Without the pair's willingness the same state falls through to the next reading, and with a low voyeurism that
        // is the pretence.
        Assert.Equal("pretend", verdict.Response);
        Assert.Equal(WatcherPass.PretenceText, verdict.Pretence);
    }

    [Fact]
    public void AHighVoyeur_Watches()
    {
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 80m, Voyeurism: 85m, Compersion: 30m, Jealousy: 20m, Tension: 30m,
                Discretion: 60m, Assertiveness: 40m, RiskTolerance: 70m),
            willingnessPermits: true, DramaFixtures.HusbandResponsePolicy());

        Assert.Equal("watch", verdict.Response);
        Assert.Equal("voyeurism", verdict.Drive);
        Assert.Contains("add(agent(watcher).affect.arousal, 3)", verdict.Effects);
    }

    [Fact]
    public void TheSharedResponsePolicy_ChangesTheWatcherResponse()
    {
        // D-621 R2-04 (Option 3): the watcher pass reads the authored husbandResponse thresholds. Raising the watch
        // voyeurism floor above the watcher's voyeurism turns watch into the fallthrough pretence.
        var policy = DramaFixtures.HusbandResponsePolicy() with { WatchVoyeurism = 100m };
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 80m, Voyeurism: 85m, Compersion: 30m, Jealousy: 20m, Tension: 30m,
                Discretion: 60m, Assertiveness: 40m, RiskTolerance: 70m),
            willingnessPermits: true,
            policy);

        Assert.Equal("pretend", verdict.Response);
    }

    [Fact]
    public void Otherwise_HePretends_AndTheBeliefCarriesThePretence()
    {
        var verdict = WatcherPass.Decide(
            Witness(),
            new WatcherPass.WatcherReadings(
                Perceptiveness: 60m, Voyeurism: 40m, Compersion: 30m, Jealousy: 40m, Tension: 40m,
                Discretion: 60m, Assertiveness: 40m),
            willingnessPermits: true, DramaFixtures.HusbandResponsePolicy());

        Assert.Equal("pretend", verdict.Response);
        Assert.Equal(WatcherPass.PretenceText, verdict.Pretence);
        Assert.NotEmpty(verdict.Effects);
    }

    // ── 4. the covert presence in one room: concealment, co-location and sight ────────────────────────────────────────

    [Fact]
    public void AWitness_NeedsConcealmentCoLocationAndSight()
    {
        var intimacy = Fact("intimacy-step", "f1", ("a", "becky"), ("b", "dean"), ("code", "2b"));
        var locations = Locations(ken: "room", becky: "room", dean: "room");

        // Concealed, co-located, the pair uncovered: he sees them.
        var concealed = ConcealmentState.InForce([Fact("concealed", "c1", ("agent", "ken"), ("cover", "dark"))]);
        var witness = Assert.Single(WatcherPass.Witnesses([intimacy], locations, concealed));
        Assert.Equal("ken", witness.WatcherId);
        Assert.Equal("becky", witness.WatchedAgentId);

        // Not concealed: he is just a man in the room, and the watch effect is not his.
        Assert.Empty(WatcherPass.Witnesses([intimacy], locations, ConcealmentState.InForce([])));

        // The pair under their OWN cover: he cannot see them, so there is nothing to witness.
        var pairCovered = ConcealmentState.InForce([Fact("cover", "c2", ("a", "becky"), ("b", "dean"), ("kind", "table"))]);
        Assert.Empty(WatcherPass.Witnesses([intimacy], locations, pairCovered));

        // Concealed but in another room: he sees nothing.
        var elsewhere = Locations(ken: "hall", becky: "room", dean: "room");
        Assert.Empty(WatcherPass.Witnesses([intimacy], elsewhere, concealed));
    }

    /// <summary>
    /// The engine half, at commit level: a concealed observer who witnesses an intimacy step gets a recorded response and
    /// his OWN arousal and tension move — the "watch effect" that did not exist before S4.
    /// </summary>
    [Fact]
    public void TheCommitter_MovesTheWatchersBody_AndRecordsHisResponse()
    {
        var concealed = DramaFixtures.MakeFact("c1", "concealed", 1000, ("agent", "ken"), ("cover", "dark"));
        var state = DramaFixtures.State(facts: [concealed]);

        var result = CommitBeat(state);

        var response = Assert.Single(result.NewFacts.Where(fact => fact.FactTypeId == WatcherPass.ResponseFactType));
        Assert.Equal("ken", response.Args["a"]);
        Assert.Equal("becky", response.Args["b"]);
        Assert.Equal("pretend", response.Args["response"]);

        var arousal = Assert.Single(result.DimensionUpdates.Where(update => update.Path == "agent.ken.affect.arousal"));
        Assert.True(arousal.After > arousal.Before, "watching must move the watcher's own arousal.");
        Assert.Contains(result.DimensionUpdates, update => update.Path == "agent.ken.affect.tension");

        // "Notices and pretends": the belief says what he knows AND what he shows the world (the Pretence field the pack
        // has always carried and no content ever filled).
        var belief = Assert.Single(result.BeliefUpdates.Where(update => update.Pretence.Length > 0));
        Assert.Equal("ken", belief.HolderId);
        Assert.Equal(WatcherPass.PretenceText, belief.Pretence);
        Assert.Equal(EvidenceScale.Observed, belief.Confidence);
        Assert.Equal("becky", belief.AboutAgentId);
    }

    /// <summary>
    /// D-316 W12.1 (operator 2026-12-11: "no fluff — his view is in the act, his reaction is in his private"): a watcher
    /// who keeps watching or pretends KNOWS and conceals it. The fact used to be `watch.pretend`'s monopoly, so retiring
    /// that beat without moving the fact would leave the engine believing he never learned anything — his later scenes,
    /// stances and the D-163 knowledge coupling all read it.
    /// </summary>
    [Fact]
    public void TheCommitter_RecordsThatTheWatcherHidesWhatHeKnows()
    {
        var concealed = DramaFixtures.MakeFact("c1", "concealed", 1000, ("agent", "ken"), ("cover", "dark"));
        var state = DramaFixtures.State(facts: [concealed]);

        var result = CommitBeat(state);

        var hides = Assert.Single(result.NewFacts.Where(fact => fact.FactTypeId == SituationKnowledge.HidesKnows));
        Assert.Equal("ken", hides.Args["a"]);
        Assert.Equal("becky", hides.Args["b"]);
        Assert.Equal(FactChannels.Private, hides.Channel);
    }

    // ── 5. the recorded fact and the fourth axis ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheRecordedFact_IsAStandingProposition_AndTheBriefReportsItWithoutTellingThePair()
    {
        var recorded = DramaFixtures.MakeFact(
            "r1",
            "recorded",
            1200,
            ("a", "becky"),
            ("b", "dean"),
            ("how", "camera"),
            ("holder", "ken"));
        var frame = new SceneFrame(
            Setup(GuestRoom),
            GuestRoom,
            new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
            new PacingBudget(DramaGranularity.Normal, new BeatRange(4, 8), new BeatRange(2, 3), PacingDensity.Scene, 1m),
            [],
            ["becky", "dean"],
            [],
            HasOpenScene: true,
            SceneNumber: 1,
            BeatsCommittedInScene: 2,
            Rung: 2,
            CoverKind: "none",
            PairConcealed: false,
            Facts: [recorded],
            Situation: new ActSituation(ActSituationKind.Open, 0, false, 0));

        var brief = SceneBriefBuilder.Build(frame);

        // The DIRECTOR's reading: a recording exists whether or not anyone is in the room, and it is the fourth axis.
        Assert.Equal("present", brief.Recording);
        Assert.Equal("camera", brief.RecordingDetail);
        Assert.Contains("recording present (camera)", brief.SummaryLine(), StringComparison.Ordinal);

        // ... and the pair are NOT told: a camera they have not found is knowledge they do not have (A.4/D.8). Neither the
        // section nor its absence may name the camera or the man holding it.
        var rendered = brief.Render();
        Assert.DoesNotContain("recording", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("camera", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Ken", rendered, StringComparison.Ordinal);

        // Without a recording the axis reads none, and no detail is printed.
        var none = SceneBriefBuilder.Build(frame with { Facts = [] });
        Assert.Equal("none", none.Recording);
        Assert.Null(none.RecordingDetail);
        Assert.Contains("recording none", none.SummaryLine(), StringComparison.Ordinal);
    }

    // ── 6. the pack entries themselves ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheWatcherResponseFactType_HasTheDesignedShape()
    {
        var payload = ReadFactType(WatcherPass.ResponseFactType);
        Assert.Equal(FactCategory.Texture, payload.Category);
        Assert.Equal(FactObservability.Observable, payload.Observability);
        Assert.Empty(payload.Effects);
        Assert.Empty(payload.Influence);
        Assert.Equal(["a", "b", "response", "drive", "reading"], payload.Args.Select(arg => arg.Name));
        Assert.True(payload.Args.Single(arg => arg.Name == "a").Required);
        Assert.True(payload.Args.Single(arg => arg.Name == "response").Required);
        Assert.True(payload.Args.Single(arg => arg.Name == "drive").Required);
        Assert.True(payload.Args.Single(arg => arg.Name == "reading").Required);
        Assert.Contains("Never extracted", payload.ExtractionHint, StringComparison.Ordinal);
        foreach (var response in WatcherPass.Responses)
        {
            Assert.Contains(response, payload.ExtractionHint, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheCameraDeviceFactType_IsThePlantedObject_NotTheRecording()
    {
        var payload = ReadFactType("camera-planted");
        Assert.Equal(FactCategory.Texture, payload.Category);
        Assert.Equal(["holder", "loc"], payload.Args.Select(arg => arg.Name));
        Assert.Contains("Never extracted", payload.ExtractionHint, StringComparison.Ordinal);
        Assert.Contains("camera_plant", payload.ExtractionHint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCameraViewedMarker_IsTheCameraSpecificOnceGate()
    {
        var payload = ReadFactType("camera-viewed");
        Assert.Equal(FactCategory.Texture, payload.Category);
        Assert.Equal(["holder"], payload.Args.Select(arg => arg.Name));
        Assert.Contains("Never extracted", payload.ExtractionHint, StringComparison.Ordinal);
        Assert.Contains("camera-specific viewed marker", payload.ExtractionHint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRecordedFactType_IsTheFourthAxis_AndNeverExtracted()
    {
        var payload = ReadFactType("recorded");
        Assert.Equal(FactCategory.Texture, payload.Category);
        Assert.Equal(["a", "b", "how", "holder", "loc", "source"], payload.Args.Select(arg => arg.Name));
        Assert.Contains("Never extracted", payload.ExtractionHint, StringComparison.Ordinal);
        Assert.Contains("standing", payload.ExtractionHint, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheThreeWatchBeats_AreGatedOnTheRecordedResponse_AndRenderOnlyTheWatcher()
    {
        // D-316/P5 (operator 2026-12-11: "no fluff"): `watch.watch` retired — its scene was the act's own POV again and
        // its effects duplicated the verdict's. What remains are the beats that change the world: the pretence (his
        // knowledge held behind his teeth), joining, and the confrontation.
        foreach (var (id, response) in new[]
        {
            ("watch.pretend", "pretend"), ("watch.join", "join"), ("watch.confront", "confront"),
        })
        {
            var storylet = ReadStorylet(id);
            Assert.Contains(
                $"exists(fact('watch-response', {{a: husband, response: '{response}'}}))",
                storylet.Preconditions,
                StringComparison.Ordinal);
            Assert.Contains("concealed", storylet.Preconditions, StringComparison.Ordinal);

            // Only the watcher renders: the pair are bound (their roles feed the effects and the CEL) but have no
            // position, so no pair-side prompt can carry his contract.
            Assert.Equal(["husband"], storylet.Roles.Where(role => role.Renders).Select(role => role.Name));
            Assert.Contains(storylet.Roles, role => role.Name == "wife" && !role.Renders);
            Assert.Contains(storylet.Roles, role => role.Name == "other" && !role.Renders);
        }
    }

    /// <summary>
    /// Path (vi): the confront beat is the finish AND the discovery, on one beat line. Path (vii)'s near miss is a
    /// risk raiser and commits no discovery (the boundary's rule is the other half, pinned in SceneBoundaryTests).
    /// </summary>
    [Fact]
    public void TheConfrontBeat_CommitsAFinishAndADiscoveryTogether_AndTheNearMissOnlyRaisesRisk()
    {
        var confront = ReadStorylet("watch.confront");
        Assert.Contains(confront.Effects, effect => effect.Contains("fact('finish'", StringComparison.Ordinal));
        Assert.Contains(confront.Effects, effect => effect.Contains("fact('discovered'", StringComparison.Ordinal));
        Assert.Contains("together(husband, wife)", confront.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('discovered'", confront.Preconditions, StringComparison.Ordinal);

        var nearMiss = ReadStorylet("frame.near.miss");
        Assert.Contains(
            nearMiss.Effects,
            effect => effect.Contains("fact('near-discovery'", StringComparison.Ordinal)
                && effect.Contains("how: 'heard'", StringComparison.Ordinal));
        Assert.Contains(
            nearMiss.Effects,
            effect => effect.Contains("opportunity-change", StringComparison.Ordinal)
                && effect.Contains("why: 'near-miss'", StringComparison.Ordinal));
        Assert.Contains(nearMiss.Effects, effect => effect.Contains("set(dyad(wife, other).concealment", StringComparison.Ordinal));
        Assert.DoesNotContain(nearMiss.Effects, effect => effect.Contains("fact('discovered'", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCameraBeats_PlantAnArmedDevice_AndTheViewRequiresActualCapture()
    {
        // D-565: the plant is an armed device, not footage. It must be available before the encounter (no existing
        // intimacy step, no co-location requirement) and must not write the recorded fact.
        var plant = ReadStorylet("frame.camera.plant");
        Assert.Contains(plant.Effects, effect => effect.Contains("camera_plant(husband)", StringComparison.Ordinal));
        Assert.DoesNotContain(plant.Effects, effect => effect.Contains("fact('recorded'", StringComparison.Ordinal));
        Assert.DoesNotContain(plant.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
        Assert.DoesNotContain(plant.Effects, effect => effect.Contains("scene-open", StringComparison.Ordinal));
        Assert.DoesNotContain("intimacy-step", plant.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("fact('recorded'", plant.Preconditions, StringComparison.Ordinal);
        Assert.Contains("content:camera", plant.Tags);
        Assert.Contains("not exists(fact('camera-planted'", plant.Preconditions, StringComparison.Ordinal);
        // D-570: the plant goes to the expected place (evidence plan, else a guess), not to the holder's room by default.
        Assert.Equal(StoryletRelocations.AnticipatedPlace, plant.Relocation);

        // The view is the separate beat: it needs the holder at his own camera and actual captured footage before it
        // can write evidence-found. D-569: the once-gate is the camera's own viewed marker, not a generic evidence-found
        // (a prior note already in the state must not make the footage unwatchable). The camera is not discovered by
        // the pair in this beat.
        var found = ReadStorylet("frame.camera.found");
        Assert.Contains("camera_here(husband)", found.Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('recorded'", found.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("not exists(fact('evidence-found'", found.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('camera-viewed'", found.Preconditions, StringComparison.Ordinal);
        Assert.Contains(found.Effects, effect => effect.Contains("fact('camera-viewed'", StringComparison.Ordinal));
        Assert.Contains(found.Effects, effect => effect.Contains("fact('evidence-found'", StringComparison.Ordinal));
        Assert.Contains("content:camera", found.Tags);
    }

    /// <summary>
    /// D-589 (session ec027a37 step 5): the camera plant belongs to a husband who at least suspects his wife is cheating.
    /// The gate is the husband-stance moving off unaware, a `suspected` fact, or actual evidence on the pair; the display
    /// witness's `hides-knows` alone is not a suspicion of the affair.
    /// </summary>
    [Theory]
    [InlineData("frame.camera.plant")]
    [InlineData("frame.camera.plant.proving")]
    [InlineData("frame.camera.plant.watching")]
    public void EveryCameraPlant_RequiresTheHusbandToSuspectTheAffair(string id)
    {
        var plant = ReadStorylet(id);

        Assert.Contains("fact('suspected'", plant.Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('evidence-found'", plant.Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('discovered'", plant.Preconditions, StringComparison.Ordinal);
        Assert.Contains("fact('husband-stance'", plant.Preconditions, StringComparison.Ordinal);
        Assert.Contains("stance: 'unaware'", plant.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("fact('hides-knows'", plant.Preconditions, StringComparison.Ordinal);
    }

    // ── fixtures ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static Fact Fact(string type, string id, params (string Key, object Value)[] args)
        => DramaFixtures.MakeFact(id, type, 1200, args);

    private static WatchWitness Witness() => new("ken", "becky", "f1", "intimacy-step");

    private static IReadOnlyDictionary<string, string?> Locations(string ken, string becky, string dean)
        => new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            ["ken"] = ken,
            ["becky"] = becky,
            ["dean"] = dean,
        };

    private static CommitResult CommitSuspicion(FactTypeEntry suspected, string how)
    {
        var state = DramaFixtures.State();
        var plan = DramaFixtures.Plan("ladder.2b", checks: []);
        var fact = new Fact(
            "prose-" + how,
            "suspected",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "ken",
                ["how"] = how,
            },
            "Prose",
            FactChannels.Private,
            true,
            300,
            1,
            false,
            null,
            null);

        return StateCommitter.Commit(
            new CommitInput(
                state,
                plan,
                DramaFixtures.MakeStorylet("ladder.2b", checks: []),
                [suspected],
                Array.Empty<ArcRecognizerEntry>(),
                [DramaFixtures.MakeStorylet("ladder.2b", checks: [])],
                Array.Empty<ResolvedNoticing>(),
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds(),
                HusbandResponse: DramaFixtures.HusbandResponsePolicy()),
            [fact]);
    }

    private static CommitResult CommitBeat(DramaState state)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.2b",
            checks:
            [
                DramaFixtures.Check(
                    "crossing",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "cross",
                            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')"]),
                        DramaFixtures.Outcome("resist"),
                    ]),
            ]);

        // A plan with two rendering positions: the watcher's pass (like the sighting writer) only runs for a beat that
        // was actually staged, so "the engine recorded a witness" must be a rendered beat and not a bookkeeping one.
        var plan = new StepPlan(
            "step-1",
            1,
            240,
            300,
            "ladder.2b",
            1,
            DramaFixtures.LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [new ResolvedCheck("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(1m, 1m, 1m), 0.1m, "cross")],
            [Position("becky"), Position("dean")],
            2,
            "tempo.steady",
            []);

        return StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [
                DramaFixtures.MakeFactType(
                    "intimacy-step",
                    influence:
                    [
                        new FactInfluence(
                            "AnyPerceiver",
                            ["believe(perceiver, fact('intimacy-step', {a: a, b: b}), value: true, confidence: 0.9, level: 2, pretence: '')"]),
                    ]),
                DramaFixtures.MakeFactType(WatcherPass.ResponseFactType),
            ],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds(),
            HusbandResponse: DramaFixtures.HusbandResponsePolicy()));
    }

    private static PositionPlan Position(string agentId)
        => new(
            agentId,
            AgentControl.Engine,
            new BeatContract(
                agentId,
                MustInclude: [],
                MustNot: [],
                StopCondition: "stop",
                TempoId: "tempo.steady",
                IntensityCeiling: 2,
                WordTarget: new WordRange(200, 400),
                CovertActionIds: [],
                NoticedActionIds: [],
                BoundaryRuleIds: []));

    // ── pack readers ─────────────────────────────────────────────────────────────────────────────────────────────────

    private static DimensionRange Range(string presetId, string path)
    {
        var preset = ReadPreset(presetId);
        return Assert.Single(preset.Ranges.Where(range => range.Path == path));
    }

    private static CharacterPreset ReadPreset(string presetId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "CharacterPreset", presetId + ".md");
        Assert.True(File.Exists(file), $"missing preset '{presetId}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<CharacterPreset>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static FactType ReadFactType(string id)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "FactType", id + ".md");
        Assert.True(File.Exists(file), $"missing fact type '{id}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static Storylet ReadStorylet(string id)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Storylet", id + ".md");
        Assert.True(File.Exists(file), $"missing storylet '{id}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static ScenarioSetup Setup(LocationDefinition place)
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
            Environments: [new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true")],
            DefaultEnvironmentId: "party");

    private static readonly LocationDefinition GuestRoom = new(
        "guest-room", "Guest room", "guest-room", 75m, ["hallway"], "A low double bed, a sticking window.",
        Surfaces: ["bed", "wall", "floor", "seat"],
        UndressLimit: "full",
        Facilities: ["mirror", "lock"],
        Sound: "muffled",
        WalkIn: true,
        Opportunity: "long");
}
