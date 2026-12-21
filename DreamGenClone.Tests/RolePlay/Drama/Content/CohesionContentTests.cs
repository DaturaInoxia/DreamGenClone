using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// COHESION STAGE 1 (2026-11-22), defects 2, 4 and E, asserted on the REAL generated pack: the humiliation receiver is
/// bound in words and in the planned pair; the confession/conceal/confront siblings require a crossing rung; the Party's
/// eight equal tendency weights are replaced by a small lean that a session can still override (2 / 2 / 1 / 1 since
/// PUBLIC-FACADE-ACTS, 2026-11-23: the composite joined so it is selectable in the session options panel).
/// </summary>
public sealed class CohesionContentTests
{
    private const string WifeAgent = "becky";
    private const string OtherAgent = "dean";
    private const string HusbandAgent = "ken";

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = WifeAgent,
        ["other"] = OtherAgent,
        ["husband"] = HusbandAgent,
    };

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [WifeAgent] = "Becky",
        [OtherAgent] = "Dean",
        [HusbandAgent] = "Ken",
    };

    private static readonly SortedDictionary<string, AgentControl> Controls = new(StringComparer.Ordinal)
    {
        [WifeAgent] = AgentControl.Engine,
        [OtherAgent] = AgentControl.Engine,
        [HusbandAgent] = AgentControl.Engine,
    };

    /// <summary>
    /// CUCKOLD COMPLETE (2026-11-23, changed expectation): the family has TEN acts and the room-of-three rule is no longer
    /// universal. The in-room register acts keep it; the structural-exclusion acts (<c>wait-in-the-hall</c>,
    /// <c>listen-at-the-door</c>) require the husband present and OUT of the room, and the told-after acts bind only the
    /// couple. The lists below are the three shapes the ContractBuilder names differently, and every act of the family is
    /// in exactly one of them (asserted below).
    /// </summary>
    private static readonly string[] HumiliationRoomOfThreeEntries =
    [
        "humiliate.compare",
        "humiliate.compare.proud",
        "humiliate.compare.ashamed",
        "humiliate.serve-them",
        "humiliate.thank-him",
        "humiliate.thank-him.grateful",
        "humiliate.thank-him.resentful",
        "humiliate.watch-and-dismiss",
        "humiliate.watch-not-touch",
    ];

    private static readonly string[] HumiliationExcludedEntries =
    [
        "humiliate.listen-at-the-door",
        "humiliate.wait-in-the-hall",
        "humiliate.wait-in-the-hall.eager",
        "humiliate.wait-in-the-hall.dreading",
    ];

    private static readonly string[] HumiliationDuoEntries =
    [
        "humiliate.tell-him",
        "humiliate.told-blind",
    ];

    [Fact]
    public void EveryHumiliationContract_NamesTheSpeakerReceiverAndTheShapeOfTheRoom()
    {
        foreach (var entryId in HumiliationRoomOfThreeEntries)
        {
            foreach (var position in Positions(entryId))
            {
                var include = string.Join(" ", position.Contract.MustInclude);
                Assert.Contains("belongs to Becky and lands on Ken", include, StringComparison.Ordinal);
                Assert.Contains("Becky is the one who speaks and acts", include, StringComparison.Ordinal);
                Assert.Contains("Ken is the one it is done to", include, StringComparison.Ordinal);
                Assert.Contains("Dean is in the room and does not act", include, StringComparison.Ordinal);
                Assert.Contains("The three of them are together in this room", include, StringComparison.Ordinal);

                var forbidden = string.Join(" ", position.Contract.MustNot);
                Assert.Contains("Dean is never the one humiliated", forbidden, StringComparison.Ordinal);
                Assert.Contains("the humiliation belongs to Ken alone", forbidden, StringComparison.Ordinal);
            }
        }

        // The structural exclusion: he is named, and the clause keeps him OUT of the room instead of claiming the three
        // are together. This is the prose-side half of the "the exclusion is structural" gate.
        foreach (var entryId in HumiliationExcludedEntries)
        {
            foreach (var position in Positions(entryId))
            {
                var include = string.Join(" ", position.Contract.MustInclude);
                Assert.Contains("belongs to Becky and lands on Ken", include, StringComparison.Ordinal);
                Assert.Contains("Ken is NOT in the room", include, StringComparison.Ordinal);
                Assert.Contains("Dean is in the room with Becky", include, StringComparison.Ordinal);
                Assert.DoesNotContain("The three of them are together in this room", include, StringComparison.Ordinal);
            }
        }

        // The told-after forms: the couple alone, so no third person is invented as a witness.
        foreach (var entryId in HumiliationDuoEntries)
        {
            foreach (var position in Positions(entryId))
            {
                var include = string.Join(" ", position.Contract.MustInclude);
                Assert.Contains("belongs to Becky and lands on Ken", include, StringComparison.Ordinal);
                Assert.Contains("The beat is the two of them", include, StringComparison.Ordinal);
                Assert.DoesNotContain("Dean", include, StringComparison.Ordinal);
                Assert.DoesNotContain("The three of them are together in this room", include, StringComparison.Ordinal);
            }
        }

        // Every act of the family is in exactly one shape, and the admission is in none of them (it is not a humiliation).
        var family = StoryletIds("humiliate.");
        var covered = HumiliationRoomOfThreeEntries
            .Concat(HumiliationExcludedEntries)
            .Concat(HumiliationDuoEntries)
            .ToHashSet(StringComparer.Ordinal);
        // CUCKOLD COMPLETE: ten acts; EROTIC-ARC PHASE 3 (2026-12-02) adds six opposed register rows (two each for the
        // comparison, the thanks and the waiting), so the family is sixteen and fifteen of them are humiliation shapes.
        Assert.Equal(16, family.Count);
        Assert.Equal(15, covered.Count);
        foreach (var id in family.Where(id => !string.Equals(id, "humiliate.admit-it", StringComparison.Ordinal)))
        {
            Assert.Contains(id, covered);
        }
    }

    private static IReadOnlyList<PositionPlan> Positions(string entryId)
        => ContractBuilder.Build(new ContractRequest(
            LoadStorylet(entryId),
            Bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.linger",
            2,
            [],
            Controls,
            Names)).Positions;

    [Fact]
    public void EveryHumiliationPrecondition_RequiresTheRoomItsShapeClaims()
    {
        foreach (var entryId in HumiliationRoomOfThreeEntries)
        {
            var preconditions = LoadStorylet(entryId).Payload.Preconditions;
            Assert.Contains("together(husband, wife)", preconditions, StringComparison.Ordinal);
            Assert.Contains("together(wife, other)", preconditions, StringComparison.Ordinal);
            Assert.Contains("present(other)", preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("not together(husband, wife)", preconditions, StringComparison.Ordinal);
        }

        // The structural exclusion is IN THE GATE: he is present, the couple are together, and he is not with them. A
        // husband inside the room cannot make either act eligible — the exclusion is not a prose instruction.
        foreach (var entryId in HumiliationExcludedEntries)
        {
            var preconditions = LoadStorylet(entryId).Payload.Preconditions;
            Assert.Contains("present(husband)", preconditions, StringComparison.Ordinal);
            Assert.Contains("together(wife, other)", preconditions, StringComparison.Ordinal);
            Assert.Contains("not together(husband, wife)", preconditions, StringComparison.Ordinal);
        }

        // The told-after forms: the couple, not a room of three.
        foreach (var entryId in HumiliationDuoEntries)
        {
            var preconditions = LoadStorylet(entryId).Payload.Preconditions;
            Assert.Contains("present(husband) and present(wife) and together(husband, wife)", preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("present(other)", preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheWrongReceiver_CannotCommitTheWrongHumiliationFact()
    {
        var payload = LoadStorylet("humiliate.wait-in-the-hall").Payload;
        var planned = PlannedFactPairs.Of(payload, Bindings);

        // The beat PLANS humiliation(wife -> husband). That is the pair the reconciler holds every extracted fact to.
        Assert.Contains(
            planned,
            pair => pair.FactTypeId == "humiliation" && pair.AgentA == WifeAgent && pair.AgentB == HusbandAgent);

        var wrong = Extracted("humiliation", WifeAgent, OtherAgent);
        Assert.True(PlannedFactPairs.Contradicts(planned, wrong, out var contradicted));
        Assert.Equal(HusbandAgent, contradicted.AgentB);

        var right = Extracted("humiliation", WifeAgent, HusbandAgent);
        Assert.False(PlannedFactPairs.Contradicts(planned, right, out _));
    }

    [Theory]
    [InlineData("wife.confess")]
    [InlineData("wife.conceal")]
    [InlineData("husband.confront")]
    public void BeatsThatPresumeAnAffair_RequireACrossingRung_NotAPreTouchStep(string entryId)
    {
        var preconditions = LoadStorylet(entryId).Payload.Preconditions;

        // The old gate counted ANY intimacy-step, which a single ladder.1a (pre-touch) satisfies. The new gate is the
        // explicit crossing set: 1c or deeper.
        Assert.DoesNotContain("count(fact('intimacy-step'", preconditions, StringComparison.Ordinal);
        Assert.Contains(AgendaStoryletConverter.CrossingRungCodes[0], preconditions, StringComparison.Ordinal);
        Assert.Contains("'1c'", preconditions, StringComparison.Ordinal);
        Assert.Contains("'8g'", preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("'1a'", preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("'1b'", preconditions, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1a", false)]
    [InlineData("1b", false)]
    [InlineData("1c", true)]
    [InlineData("2a", true)]
    [InlineData("8g", true)]
    public void TheCrossingEvidence_AnswersPerRung(string code, bool expected)
    {
        var state = new FakeCelState();
        state.SetPresence(WifeAgent, "guest-room");
        state.SetPresence(HusbandAgent, "guest-room");
        state.AddFact(
            "intimacy-step",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = WifeAgent,
                ["b"] = OtherAgent,
                ["code"] = code,
            },
            clockMinute: 1200);

        var value = CelEvaluator.Evaluate(
            CelParser.Parse(AgendaStoryletConverter.AffairEvidence),
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["wife"] = WifeAgent });

        Assert.Equal(expected, value);
    }

    [Fact]
    public void ThePartyDeclaresNoTendencies_AndASessionMayStillChooseOne()
    {
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the Party's four-family lean is GONE. The model picks the
        // theme emergently from the cast, so the scenario's honest payload is the empty list — nothing is promoted, and
        // every theme is still tested every beat. The operator may still declare a nudge on the session; the list is not
        // a gate.
        var party = LoadScenarioSetup("a3f6e87d-a6b0-4161-9888-efec7db35039");
        Assert.Empty(party.Tendencies);

        // The Campground keeps the optional nudge: all nine themes at equal weight.
        var campground = LoadScenarioSetup("135a9237-bcc1-45ee-afa1-ff2f14c49e50");
        Assert.Equal(9, campground.Tendencies.Count);
        Assert.All(campground.Tendencies, tendency => Assert.Equal(1m, tendency.Weight));
        Assert.DoesNotContain(campground.Tendencies, tendency => tendency.TendencyId.Contains("public-discovery", StringComparison.Ordinal));
        Assert.DoesNotContain(campground.Tendencies, tendency => tendency.TendencyId.Contains("brief-disappearance", StringComparison.Ordinal));
        Assert.DoesNotContain(campground.Tendencies, tendency => tendency.TendencyId.Contains("public-facade-exhibition", StringComparison.Ordinal));

        // A session override: the operator's own list can still promote a family. The exhibitionism bundle's own tag
        // weight is 0.5, so a session weight of 2 is raw 1.0 and the maximum 1.5 bias at influence 0.5 (the raw is clamped
        // to the influence cap); the empty list is exactly 1.0.
        var tagged = DramaFixtures.MakeStorylet(
            "theme.x",
            tags: ["theme:exhibitionism", "agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")]);
        var bundles = LoadTendencyBundles();

        var chosen = Select(
            tagged,
            bundles,
            [new TendencySetting("tendency.exhibitionism", 2m)],
            tendencyInfluence: 0.5m);
        Assert.Equal(1.5m, chosen.Report.Candidates.Single().TendencyBias);

        var none = Select(tagged, bundles, [], tendencyInfluence: 0.5m);
        Assert.Equal(1m, none.Report.Candidates.Single().TendencyBias);
    }

    private static ExtractedFact Extracted(string factTypeId, string a, string b)
        => new(
            WifeAgent,
            factTypeId,
            FactProvenance.Prose,
            FactChannels.Private,
            null,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = a,
                ["b"] = b,
            },
            0.9m,
            "she made him wait");

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, Assert.IsType<Storylet>(payload));
    }

    private static ScenarioSetup LoadScenarioSetup(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", entryId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<ScenarioSetup>(payload);
    }

    private static IReadOnlyList<string> StoryletIds(string prefix)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        return Directory.EnumerateFiles(directory, prefix + "*.md")
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyList<TendencyBundleEntry> LoadTendencyBundles()
    {
        var results = new List<TendencyBundleEntry>();
        foreach (var file in Directory.EnumerateFiles(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "TendencyBundle"),
            "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            results.Add(new TendencyBundleEntry(entry.EntryId, Assert.IsType<TendencyBundle>(payload)));
        }

        return results;
    }

    private static SelectionOutcome Select(
        StoryletEntry storylet,
        IReadOnlyList<TendencyBundleEntry> bundles,
        IReadOnlyList<TendencySetting> tendencies,
        decimal tendencyInfluence)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(WifeAgent, "wife", arousal: 20),
            DramaFixtures.Agent(OtherAgent, "other"),
            DramaFixtures.Agent(HusbandAgent, "husband"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state, DramaFixtures.Settings(tendencies, tendencyInfluence));
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            bundles,
            DramaFixtures.Settings(tendencies, tendencyInfluence),
            0.5m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }
}
