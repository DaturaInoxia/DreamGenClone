using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D (2026-12-10, operator ruling after session `b7ed8b7b`): THE DISPLAY'S HUSBAND SIDE IS DECIDED, NOT FORBIDDEN. The
/// kneel pivot carries a <c>Perception</c> check on the husband; these compose the real pack payload through
/// <see cref="ContractBuilder"/> and assert what the writer is actually told in each branch:
/// <list type="bullet">
/// <item><b>lands</b> — he sees it and gives no sign; his position is told to render the sighting, and nothing forbids it;</item>
/// <item><b>falls-flat</b> — the moment passes and he explains it away; the blindness clause lives here, on HIS position;</item>
/// <item>the top-level contract is NEUTRAL, so the scene (built from position zero, the wife) never states his perception
/// either way — the night that made the blindness contractual (step 3 of `b7ed8b7b`) is what this replaces.</item>
/// </list>
/// </summary>
public sealed class DisplayPerceptionDecisionTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = BeckyAgent,
        ["other"] = DeanAgent,
        ["husband"] = KenAgent,
    };

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = "Becky",
        [DeanAgent] = "Dean",
        [KenAgent] = "Ken",
    };

    private static readonly SortedDictionary<string, AgentControl> Controls = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = AgentControl.Engine,
        [DeanAgent] = AgentControl.Engine,
        [KenAgent] = AgentControl.Engine,
    };

    private const string SeesClausePrefix = "The husband sees the display and gives no sign at all";
    private const string ExplainAwayPrefix = "the noticing does not happen: the moment passes and he explains it away";
    private const string BlindnessClause = "the husband seeing the display";

    [Fact]
    public void Lands_TheHusbandSeesAndGivesNoSign_AndNothingForbidsIt()
    {
        var positions = Build("lands");
        var husband = positions.Single(position => position.AgentId == KenAgent).Contract;

        var outcome = Assert.Single(husband.ResolvedOutcomes!);
        Assert.True(outcome.Lands);
        Assert.Contains(husband.MustInclude, clause => clause.StartsWith(SeesClausePrefix, StringComparison.Ordinal));
        Assert.Contains(husband.MustNot, clause => clause.Contains("the husband giving any sign that he saw", StringComparison.Ordinal));
        Assert.DoesNotContain(husband.MustNot, clause => clause.Contains(BlindnessClause, StringComparison.Ordinal));
    }

    [Fact]
    public void FallsFlat_HeMissesItAndExplainsItAway_AndTheBlindnessIsOnHisPositionOnly()
    {
        var positions = Build("falls-flat");
        var husband = positions.Single(position => position.AgentId == KenAgent).Contract;

        var outcome = Assert.Single(husband.ResolvedOutcomes!);
        Assert.False(outcome.Lands);
        Assert.Contains(husband.MustInclude, clause => clause.StartsWith(ExplainAwayPrefix, StringComparison.Ordinal));
        Assert.Contains(husband.MustNot, clause => clause.Contains(BlindnessClause, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("lands")]
    [InlineData("falls-flat")]
    public void TheScenePosition_IsNeutral_ItNeverStatesTheHusbandsPerception(string branch)
    {
        var positions = Build(branch);
        // BuildScenePrompt reads positions[0] (the wife) as the scene contract.
        var scene = positions[0].Contract;

        Assert.DoesNotContain(scene.MustNot, clause => clause.Contains(BlindnessClause, StringComparison.Ordinal));
        Assert.DoesNotContain(scene.MustInclude, clause => clause.Contains(SeesClausePrefix, StringComparison.Ordinal));
        Assert.DoesNotContain(scene.MustInclude, clause => clause.Contains(ExplainAwayPrefix, StringComparison.Ordinal));

        // The B13 clause defers the husband's part to the resolved outcome instead of calling him background.
        Assert.Contains(
            scene.MustInclude,
            clause => clause.Contains("except her husband, whose part in it is whatever this beat's own resolved outcome says",
                StringComparison.Ordinal));
    }

    private static IReadOnlyList<PositionPlan> Build(string branch)
    {
        var storylet = LoadStorylet("display.kneel");
        var check = new ResolvedCheck(
            "beat",
            OutcomeClass.Perception,
            KenAgent,
            new PropensityTerms(0.62m, 1m, 0.62m),
            branch == "lands" ? 0.11m : 0.93m,
            branch);

        return ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [check],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            Controls,
            Names)).Positions;
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            return new StoryletEntry(entry.EntryId, 10, payload);
        }

        throw new InvalidOperationException("storylet not in the pack: " + entryId);
    }
}
