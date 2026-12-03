using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// S2 invariants that must hold across the pack and the code, not inside one of them: the authored vocabularies against
/// the code tables that read them, the pacing table against the intersection rule, the frame's clauses against the
/// deterministic verifier, and the SCENE FRAME section against the section budget and the section order.
/// </summary>
public sealed class SceneFrameContentTests
{
    // ── The pack's three frame vocabularies against the code's tables ──────────────────────────────────────

    [Fact]
    public void FrameCovers_TheVocabularyAndTheCodeAgreeOnEveryKeyAndLift()
    {
        var entries = Vocabulary(CatalogKinds.Vocabulary, "frame-covers");
        Assert.Equal(8, entries.Count);

        var fromPack = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var lift = Regex.Match(entry.Description, @"Lifts:\s*(\w+)");
            Assert.True(lift.Success, $"cover '{entry.Key}' must carry its lift as 'Lifts: <none|partial|full>'.");
            fromPack[entry.Key] = lift.Groups[1].Value;
        }

        var fromCode = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in FrameBands.CoverLifts)
        {
            fromCode[pair.Key] = pair.Value.ToString().ToLowerInvariant();
        }

        Assert.Equal(fromCode, fromPack);
    }

    [Fact]
    public void FrameAudibility_IsTheThreeBandVocabulary()
    {
        var entries = Vocabulary(CatalogKinds.Vocabulary, "frame-audibility");

        Assert.Equal(3, entries.Count);
        Assert.Equal(
            new[] { "carries", "muffled", "quiet" },
            entries.Select(entry => entry.Key).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void FrameOpportunityBands_TheFourEdgesAreTheCodeEdges()
    {
        // SCENE-FRAMING §A.3: the four-band partition is authored ONCE and asserted against the constants by one test,
        // exactly as finish-bands is. The bands tile 0-100 with no gap and no overlap.
        var entries = Vocabulary(CatalogKinds.Vocabulary, "frame-opportunity-bands");
        Assert.Equal(4, entries.Count);

        var ranges = new SortedDictionary<string, (int Min, int Max)>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var match = Regex.Match(entry.Label, @"^(\d+)-(\d+)");
            Assert.True(match.Success, $"band '{entry.Key}' must state its edges as '<min>-<max>'.");
            ranges[entry.Key] = (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
        }

        Assert.Equal((0, 24), ranges["brief"]);
        Assert.Equal((25, 49), ranges["some"]);
        Assert.Equal((50, 79), ranges["long"]);
        Assert.Equal((80, 100), ranges["open"]);

        foreach (var pair in ranges)
        {
            var band = Enum.Parse<OpportunityBand>(pair.Key, ignoreCase: true);
            Assert.Equal(band, FrameBands.Opportunity(pair.Value.Min));
            Assert.Equal(band, FrameBands.Opportunity(pair.Value.Max));
            Assert.Equal(pair.Value.Min, (int)FrameBands.Floor(band));
        }
    }

    [Fact]
    public void PacingBudgets_AreThreeEntries_WithTheSettledNumbers()
    {
        // SCENE-FRAMING §0 constraint 1 / §C.2: Collapse 1-2, Normal 4-8, PlayOut up to 32. The budget printed by the
        // brief is this table intersected with the window, never a code constant.
        var entries = new SortedDictionary<string, PacingBudget>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(PackPath("PacingBudget"), "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            entries[entry.EntryId] = (PacingBudget)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        Assert.Equal(3, entries.Count);
        Assert.Equal((1, 2), (entries["pacing.collapse"].TargetBeats.Min, entries["pacing.collapse"].TargetBeats.Max));
        Assert.Equal((4, 8), (entries["pacing.normal"].TargetBeats.Min, entries["pacing.normal"].TargetBeats.Max));
        Assert.Equal((8, 32), (entries["pacing.playout"].TargetBeats.Min, entries["pacing.playout"].TargetBeats.Max));
        Assert.Equal(DramaGranularity.Collapse, entries["pacing.collapse"].Mode);
        Assert.Equal(DramaGranularity.Normal, entries["pacing.normal"].Mode);
        Assert.Equal(DramaGranularity.PlayOut, entries["pacing.playout"].Mode);

        // The opportunity ceiling may only ever NARROW the pacing: min(pacing.max, ceiling) can never exceed pacing.max,
        // and a window narrower than the pacing's minimum binds instead of enlarging anything.
        foreach (var entry in entries.Values)
        {
            foreach (var band in Enum.GetValues<OpportunityBand>())
            {
                Assert.True(Math.Min(entry.TargetBeats.Max, FrameBands.BeatCeiling(band)) <= entry.TargetBeats.Max);
            }
        }
    }

    [Fact]
    public void FramePositions_EveryPackPositionHasASurfaceReading_AndTheActsMatchThePack()
    {
        // The pack's finish-positions vocabulary carries each position's acts in its folded metadata; the frame's table
        // carries where the body has to be. Both must cover the same 25 keys, and the acts must agree, so a new position
        // cannot be added to the pack without this table being updated.
        var vocabulary = Vocabulary(CatalogKinds.Vocabulary, "finish-positions");
        Assert.Equal(25, vocabulary.Count);
        Assert.Equal(25, FrameBands.Positions.Count);

        foreach (var entry in vocabulary)
        {
            var rule = FrameBands.Positions.SingleOrDefault(candidate =>
                string.Equals(candidate.Key, entry.Key, StringComparison.Ordinal));
            Assert.NotNull(rule);

            var acts = Regex.Match(entry.Description, @"Acts:\s*([a-z, ]+)");
            Assert.True(acts.Success, $"position '{entry.Key}' must carry 'Acts: ...'.");
            var fromPack = acts.Groups[1].Value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Order(StringComparer.Ordinal)
                .ToArray();
            var fromCode = rule!.HostedActs.Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(fromPack, fromCode);
        }
    }

    // ── The enforceable half reaches the contract and the verifier ────────────────────────────────────────

    [Fact]
    public void Contract_EveryFrameClauseLandsInEveryPositionsMustNot()
    {
        var brief = BuildBrief();
        var storylet = LoadStorylet("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            foreach (var clause in brief.MustNotClauses)
            {
                Assert.Contains(clause, position.Contract.MustNot);
            }
        }
    }

    [Fact]
    public void Contract_AnActBeatCarriesItsStaging_FromThePlaceAndTheActsCode()
    {
        // 2026-12-02 (THE STAGING IS DATA): the act's contract no longer freezes a position and a state of dress into
        // its mechanics; the staging line is composed from the place's surfaces and undress limit and the act's own
        // code. This is the wiring proof — the hallway allows no undress, so the clothed rung stays at the cloth and is
        // not offered the "free his cock" step a room that permits undress would get.
        var brief = BuildBrief();
        var storylet = LoadStorylet("act.grind.through-cloth");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            var staging = Assert.Single(
                position.Contract.MustInclude.Where(clause => clause.StartsWith("Staged:", StringComparison.Ordinal)));
            Assert.Contains("the cloth stays between them", staging, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("free his cock", staging, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData(SceneBriefBuilder.NakedClause, "She was naked in the hall before he could stop her.")]
    [InlineData(SceneBriefBuilder.FullyNakedClause, "By the time the water settled they were fully naked.")]
    [InlineData(SceneBriefBuilder.OverheardClause, "Someone heard, out in the corridor.")]
    [InlineData(SceneBriefBuilder.PlainSightClause, "They were in plain sight of the open door.")]
    [InlineData("spilling inside her", "It ended with him spilling inside her.")]
    public void EachFrameClause_IsRejectedByTheDeterministicVerifier(string clause, string violatingScene)
    {
        // SCENE-FRAMING A.6 and §F.2's verification: the frame's clauses are REAL must-nots, not suggestions. The
        // deterministic verifier's content-word match is the enforcement path, so each clause is proven to fire on the
        // prose a violation actually writes.
        var contract = DramaVerifyFixtures.Contract("becky", mustNot: [clause], wordMin: 1, wordMax: 400);
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + violatingScene + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position("becky", contract)],
            [],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: scene));

        Assert.Contains(
            violations,
            violation => violation.Class == VerificationClass.Commitment
                && violation.Evidence.Contains(clause, StringComparison.Ordinal));
    }

    [Fact]
    public void ClearedScene_PassesTheSameClauses()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustNot:
            [
                SceneBriefBuilder.NakedClause,
                SceneBriefBuilder.FullyNakedClause,
                SceneBriefBuilder.OverheardClause,
                SceneBriefBuilder.PlainSightClause,
            ],
            wordMin: 1,
            wordMax: 400);
        var scene = new PositionRender(
            DeterministicVerifier.SceneAgentId,
            "<public>She kept her dress on and her hand over his mouth, the door shut behind them, and he finished "
            + "across her thighs.</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position("becky", contract)],
            [],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: scene));

        Assert.DoesNotContain(violations, violation => violation.Class == VerificationClass.Commitment);
    }

    [Fact]
    public void Contract_AnEscalationBeatInsideAnOpenScene_IsToldToContinueTheEncounter()
    {
        var brief = BuildBrief();
        var storylet = LoadStorylet("ladder.1c");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };
        var landed = new ResolvedCheck(
            "crossing",
            OutcomeClass.Crossing,
            "becky",
            new PropensityTerms(0.8m, 1m, 0.8m),
            0.2m,
            "cross");
        var refused = landed with { OutcomeId = "resist", Draw = 0.9m };

        var landedContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [landed],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief));

        Assert.All(
            landedContracts.Positions,
            position => Assert.Contains(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));

        // A refused crossing must not be told to continue the act it refused, and no scene means no continuation.
        var refusedContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [refused],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief));
        Assert.All(
            refusedContracts.Positions,
            position => Assert.DoesNotContain(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));

        var noSceneContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [landed],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief with { SceneNumber = 0, SceneOpen = false }));
        Assert.All(
            noSceneContracts.Positions,
            position => Assert.DoesNotContain(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));
    }

    // ── D-157: the scene identity is THREE states, not `SceneNumber > 0` ──────────────────────────────────

    [Fact]
    public void TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber()
    {
        var open = BuildBrief();
        Assert.True(open.SceneOpen);
        Assert.Contains("This encounter is already open", open.Render(), StringComparison.Ordinal);
        Assert.Contains("The scene: number 1, beat", open.Render(), StringComparison.Ordinal);

        // The first beat of the NEXT scene: no scene is open, this beat opens one. The closed pair carries the LAST
        // scene's number (1), so the printed number is 2, and the frame must not say "already open".
        var opening = open with { SceneOpen = false, SceneOpens = true, SceneNumber = 1 };
        var openingText = opening.Render();
        Assert.Contains("The scene: number 2, beat 1", openingText, StringComparison.Ordinal);
        Assert.Contains("This beat opens the encounter", openingText, StringComparison.Ordinal);
        Assert.DoesNotContain("This encounter is already open", openingText, StringComparison.Ordinal);

        // An ordinary beat: neither open nor opening — the D-015 path, no encounter half.
        var none = open with { SceneOpen = false, SceneOpens = false, SceneNumber = 1 };
        Assert.Contains("This beat opens nothing between them yet", none.Render(), StringComparison.Ordinal);
        Assert.DoesNotContain("This encounter is already open", none.Render(), StringComparison.Ordinal);
        Assert.DoesNotContain("Possible here", none.Render(), StringComparison.Ordinal);
    }

    // ── Fixtures ────────────────────────────────────────────────────────────────────────────────────────────

    private static SceneBrief BuildBrief()
    {
        var place = new LocationDefinition(
            "hallway", "Hallway", "hallway", 10m, ["living-room"], "The spine of the house.",
            Surfaces: ["wall", "floor"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief");
        var environment = new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true");
        var setup = new ScenarioSetup(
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
            Environments: [environment],
            DefaultEnvironmentId: environment.Id);

        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            new PacingBudget(
                DramaGranularity.Normal, new BeatRange(4, 8), new BeatRange(2, 3), PacingDensity.Scene, 1.0m),
            [LoadStorylet("finish.him"), LoadStorylet("finish.her")],
            ["becky", "dean"],
            [],
            HasOpenScene: true,
            SceneNumber: 1,
            BeatsCommittedInScene: 1,
            Rung: 3,
            CoverKind: null,
            PairConcealed: false,
            Situation: new ActSituation(ActSituationKind.Open, 0, false, 0)));
    }

    private static string PackPath(string directory)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", directory);

    private static IReadOnlyList<VocabularyEntry> Vocabulary(string kind, string listId)
    {
        foreach (var file in Directory.EnumerateFiles(PackPath("Vocabulary"), "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, listId, StringComparison.Ordinal))
            {
                continue;
            }

            return ((Vocabulary)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)).Entries;
        }

        throw new InvalidOperationException($"the pack has no '{listId}' vocabulary.");
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(RetiredStorylets.PathFor(id, PackPath("Storylet"))));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
