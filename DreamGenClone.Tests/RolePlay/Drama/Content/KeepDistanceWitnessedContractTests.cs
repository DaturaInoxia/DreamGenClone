using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The witnessed variant <c>wife.keep-distance.witnessed</c> is the SAME temptation as the ordinary two-hander, with the
/// husband in the room: Dean is near, she can close the distance without letting Ken see, or keep it. The third role is
/// what makes the engine require all three co-present; the concealment is in the authored action and on both branches,
/// and the check is still her decision (a Crossing step), not a perception check belonging to Ken.
/// <para>
/// The check must never read as "does Ken catch her": that would make the husband's noticing the beat and his
/// attentiveness the decision, when the operator's principle is that SHE decides. The witnessed variant enacts
/// <c>near-discovery</c>, so its generated propensity reads the dimensions that event moves (Desire+, Loyalty-,
/// SelfRespect-) over HER state. Ken's perceptiveness is a reaction to her act - a later stage's reaction branch - so it
/// is not a propensity term.
/// </para>
/// </summary>
public sealed class KeepDistanceWitnessedContractTests
{
    private const string WitnessedId = "wife.keep-distance.witnessed";
    private const string TwoHanderId = "wife.keep-distance";

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    /// <summary>
    /// The witnessed temptation's gate. Ken must be IN THE ROOM ("in front of him" is not a temptation if he is
    /// elsewhere); the other man only has to be on stage, because the beat itself brings him to her - the same declared
    /// gathering every escalation beat now carries (measured defect: the prose relocates a principal, the presence stage
    /// follows it, and a <c>together</c>-gated temptation was then ineligible on 20 of 25 beats of session
    /// <c>3f322045</c>).
    /// </summary>
    private const string CoPresenceGate = "together(wife, husband) and present(other)";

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

    [Fact]
    public void Pack_WitnessedVariant_StagesTheHusband_AndKeepsTheWifesDecision()
    {
        var payload = Payload(WitnessedId);

        // Three rendering roles: the husband must be staged, which is what makes the engine require co-presence.
        Assert.Equal(3, payload.Roles.Count);
        Assert.Contains(payload.Roles, role => role.Name == "husband" && role.Renders);
        Assert.Equal(CoPresenceGate, payload.Preconditions);

        // The check belongs to the wife: the same temptation, decided by her stats. Its appetite term is GENERATED from
        // the near-discovery stat mappings over her dimensions (Desire+, Loyalty-, SelfRespect-); on top of it sits the
        // CURATED resistance term (boundaryFirmness and conscience at 1-q) that makes "does she allow it" read
        // willingness. Ken is a staging role, not a propensity term and not the subject of the check.
        var check = Assert.Single(payload.Checks);
        Assert.Equal("wife", check.SubjectRole);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        Assert.Equal("wife", payload.Initiator.Role);
        Assert.NotNull(payload.Intention);
        Assert.Contains("agent(wife).need.attention", payload.Intention!.Strength, StringComparison.Ordinal);
        Assert.StartsWith("clamp(", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).sex.libido", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.conscience", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.selfRegard", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.boundaryFirmness", check.Propensity, StringComparison.Ordinal);
        Assert.DoesNotContain("agent(husband)", check.Propensity, StringComparison.Ordinal);
        Assert.DoesNotContain("need.attention / 100", check.Propensity, StringComparison.Ordinal);

        var lands = check.Outcomes.Single(outcome => outcome.Id == "lands");
        Assert.Contains("fact('tension-spike', {a: wife, b: other}, channel: 'Private')", lands.Effects);

        var fallsFlat = check.Outcomes.Single(outcome => outcome.Id == "falls-flat");
        Assert.Contains(
            "fact('advance-refused', {a: wife, b: other, beat: 'agenda:keep-distance'}, channel: 'Private')",
            fallsFlat.Effects);

        // The action describes the situation with the concealment in it; it is not a display and not an instruction.
        var action = Assert.Single(payload.Contract.MustInclude);
        Assert.Contains("Ken is in the room", action, StringComparison.Ordinal);
        Assert.Contains("without letting him see", action, StringComparison.Ordinal);
        Assert.Contains("can close the distance", action, StringComparison.Ordinal);
        Assert.DoesNotContain("display", action, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("do not", action, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Lands_ContractSaysSheClosesWithoutBeingSeen()
    {
        var (contract, outcome) = Build("lands");
        var rendered = ContractBuilder.Render(contract);

        Assert.Contains("without letting Ken see it", rendered, StringComparison.Ordinal);
        Assert.Contains("crosses the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("display", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("shown to him", rendered, StringComparison.OrdinalIgnoreCase);

        Assert.NotNull(outcome.PlayableClauses);
        var clause = Assert.Single(outcome.PlayableClauses!);
        Assert.Contains("crosses the line with Dean", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void FallsFlat_ContractSaysSheChoosesToKeepTheDistance_AndKenSeesNothing()
    {
        var (contract, outcome) = Build("falls-flat");
        var rendered = ContractBuilder.Render(contract);

        Assert.Contains("chooses to keep her distance", rendered, StringComparison.Ordinal);
        Assert.Contains("nothing for Ken to see", rendered, StringComparison.Ordinal);
        Assert.Contains("does not cross the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("is refused", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("display", rendered, StringComparison.OrdinalIgnoreCase);

        var clause = Assert.Single(outcome.PlayableClauses!, playable => playable.Contains("the line holds", StringComparison.Ordinal));
        Assert.Contains("does not cross the line with Dean", clause, StringComparison.Ordinal);
        Assert.DoesNotContain(
            outcome.PlayableClauses!,
            playable => playable.Contains("is refused", StringComparison.Ordinal));
    }

    [Fact]
    public void OrdinaryTwoHander_IsASeparateStorylet_WithoutTheWitnessedWording()
    {
        var payload = Payload(TwoHanderId);
        Assert.Equal("present(wife) and present(other)", payload.Preconditions);
        // The beat gathers: it is the spark, and it cannot be gated on the co-presence it exists to create.
        Assert.Contains("move_to('other', 'wife')", payload.Effects);
        Assert.DoesNotContain(payload.Roles, role => role.Name == "husband");
        var action = Assert.Single(payload.Contract.MustInclude);
        Assert.Equal("She is aware of him beside her; she can close the distance or keep it.", action);
        Assert.DoesNotContain("Ken is in the room", action, StringComparison.OrdinalIgnoreCase);
    }

    private static (BeatContract Contract, ContractOutcome Outcome) Build(string outcomeId)
    {
        var storylet = LoadStorylet(WitnessedId);
        var check = new ResolvedCheck(
            "beat",
            OutcomeClass.Crossing,
            BeckyAgent,
            new PropensityTerms(0.5m, 1m, 0.5m),
            outcomeId == "lands" ? 0.1m : 0.9m,
            outcomeId);
        var contract = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [check],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            Controls,
            Names)).Positions.Single(position => position.AgentId == BeckyAgent).Contract;
        return (contract, Assert.Single(contract.ResolvedOutcomes!));
    }

    private static Storylet Payload(string entryId)
        => Assert.IsType<Storylet>(LoadStorylet(entryId).Payload);

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var entry = LoadEntries().Single(item => item.Kind == CatalogKinds.Storylet && item.EntryId == entryId);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(entry.Payload));
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadEntries()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
