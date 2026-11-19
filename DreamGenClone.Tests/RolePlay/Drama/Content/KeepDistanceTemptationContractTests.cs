using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// <c>wife.keep-distance</c> is a TEMPTATION, not a prohibition, and this pins the authored shape of both variants.
/// <para>
/// Until this re-author the beat's action was an instruction ("Stay on the far side of the room and do not let the
/// conversation turn"), and the check asked a generic question off the shared whatever-the-beat need, so the scene
/// could only obey or disobey. The operator's principle is that she decides: the situation is that the other man is
/// near and she can close the distance or keep it, and the check decides which from her stats.
/// </para>
/// <para>
/// The contract must therefore (a) carry an ACTION that describes the situation and leaves the decision to the outcome,
/// (b) never read as an instruction, and (c) state her CHOICE on both branches: the lands branch has her closing (and
/// its condition, in her stats), the falls-flat branch has her keeping away of her own resolve - not a failed attempt
/// and not a refusal by someone else. The witnessed variant is the same temptation with the concealment under the
/// husband's presence in the action and on both branches.
/// </para>
/// </summary>
public sealed class KeepDistanceTemptationContractTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string TwoHanderId = "wife.keep-distance";
    private const string WitnessedId = "wife.keep-distance.witnessed";

    internal const string SituationAction = "She is aware of him beside her; she can close the distance or keep it.";
    internal const string CloseClause =
        "She chooses to close the distance: she wants him, and the reasons she keeps away have gone quiet.";
    internal const string KeepAwayClause =
        "She feels the pull and chooses to keep her distance: her reasons hold and she stays where she is.";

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

    /// <summary>Becky is married to Ken; Dean is the man she keeps her distance from.</summary>
    private static readonly SortedDictionary<string, string> Spouses = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = KenAgent,
        [KenAgent] = BeckyAgent,
    };

    [Fact]
    public void TwoHander_ActionDescribesTheSituation_AndNeverReadsAsAnInstruction()
    {
        var payload = Payload(TwoHanderId);

        var action = Assert.Single(payload.Contract.MustInclude);
        Assert.Equal(SituationAction, action);

        // The old prohibition is gone, and the action does not tell her what to do.
        Assert.DoesNotContain("do not", action, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stay on the far side", action, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("can close the distance or keep it", action, StringComparison.Ordinal);

        // The check is the decision (Crossing: a physical boundary step), taken by HER. Its appetite term is GENERATED
        // from the tension-spike stat mappings (Restraint-, SelfRespect-, Tension+) over her own dimensions - not a
        // shared need default and not a hand-authored formula. On top of it sits the CURATED resistance term
        // (boundaryFirmness and conscience at 1-q), because "does she cross" must read willingness as well as appetite:
        // the mapping describes the event's effects and cannot name its causes.
        var check = Assert.Single(payload.Checks);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        Assert.Equal("wife", check.SubjectRole);
        Assert.DoesNotContain("need.attention / 100", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.impulseControl", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.selfRegard", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).affect.tension", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.boundaryFirmness", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.conscience", check.Propensity, StringComparison.Ordinal);
        Assert.StartsWith("clamp(", check.Propensity, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoHander_BothBranchesRenderHerChoice()
    {
        var lands = Branch(TwoHanderId, "lands");
        var keeps = Branch(TwoHanderId, "falls-flat");

        Assert.Equal(CloseClause, Assert.Single(lands.Contract.MustInclude));
        Assert.Contains(SituationAction, keeps.Contract.MustInclude);
        Assert.Contains(KeepAwayClause, keeps.Contract.MustInclude);
        Assert.Contains("chooses to close", lands.Contract.MustInclude[0], StringComparison.Ordinal);
        Assert.Contains("chooses to keep her distance", Assert.Single(keeps.Contract.MustInclude, clause => clause == KeepAwayClause), StringComparison.Ordinal);

        // She closes: the physical step lands, in a Crossing fact.
        Assert.Contains("fact('tension-spike', {a: wife, b: other}", string.Join(';', lands.Effects), StringComparison.Ordinal);
        // She keeps away: her refusal is recorded, so the beat still changes the state (a beaten beat is not nothing).
        Assert.Contains("fact('advance-refused', {a: wife, b: other", string.Join(';', keeps.Effects), StringComparison.Ordinal);
    }

    [Fact]
    public void TwoHander_FallsFlat_ContractIsHerDecision_NotARefusalBySomeoneElse()
    {
        var (contract, outcome) = Build(TwoHanderId, "falls-flat");
        var rendered = ContractBuilder.Render(contract);

        Assert.Contains(KeepAwayClause, contract.MustInclude);
        Assert.Contains(SituationAction, rendered, StringComparison.Ordinal);
        Assert.Contains(KeepAwayClause, rendered, StringComparison.Ordinal);

        // The branch states the line held, and never claims somebody refused her advance.
        Assert.Contains("does not cross the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("is refused", rendered, StringComparison.Ordinal);

        Assert.NotNull(outcome.PlayableClauses);
        var clause = Assert.Single(outcome.PlayableClauses!, playable => playable.Contains("the line holds", StringComparison.Ordinal));
        Assert.Contains("does not cross the line with Dean", clause, StringComparison.Ordinal);
        Assert.DoesNotContain(
            outcome.PlayableClauses!,
            playable => playable.Contains("is refused", StringComparison.Ordinal));
    }

    [Fact]
    public void TwoHander_Lands_ContractHasHerClosingOnThePage()
    {
        var (contract, outcome) = Build(TwoHanderId, "lands");
        var rendered = ContractBuilder.Render(contract);

        Assert.Contains(SituationAction, rendered, StringComparison.Ordinal);
        Assert.Contains(CloseClause, rendered, StringComparison.Ordinal);
        Assert.Contains("crosses the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("does not cross the line", rendered, StringComparison.Ordinal);

        var clause = Assert.Single(outcome.PlayableClauses!);
        Assert.Contains("crosses the line with Dean", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void Witnessed_IsTheSameTemptation_WithTheConcealmentAuthoredOnBothBranches()
    {
        var payload = Payload(WitnessedId);

        var action = Assert.Single(payload.Contract.MustInclude);
        Assert.Contains("Ken is in the room", action, StringComparison.Ordinal);
        Assert.Contains("without letting him see", action, StringComparison.Ordinal);
        Assert.Contains("can close the distance", action, StringComparison.Ordinal);
        Assert.Contains(payload.Roles, role => role.Name == "husband" && role.Renders);
        // Ken must be in the room; the other man only has to be on stage, because this beat brings him to her.
        Assert.Equal("together(wife, husband) and present(other)", payload.Preconditions);
        Assert.Contains("move_to('other', 'wife')", payload.Effects);

        var check = Assert.Single(payload.Checks);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        Assert.Equal("wife", check.SubjectRole);
        Assert.DoesNotContain("need.attention / 100", check.Propensity, StringComparison.Ordinal);
        // The witnessed variant enacts near-discovery: its derived terms are her libido, conscience and self-regard.
        // Ken's perceptiveness is a reaction to the act, not a dimension of the event, so it is not a propensity term.
        Assert.Contains("agent(wife).sex.libido", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.conscience", check.Propensity, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.selfRegard", check.Propensity, StringComparison.Ordinal);
        Assert.DoesNotContain("agent(husband)", check.Propensity, StringComparison.Ordinal);

        var lands = Branch(WitnessedId, "lands");
        var keeps = Branch(WitnessedId, "falls-flat");
        Assert.Contains("without letting Ken see it", Assert.Single(lands.Contract.MustInclude), StringComparison.Ordinal);
        var keepAway = Assert.Single(
            keeps.Contract.MustInclude,
            clause => clause.Contains("chooses to keep her distance", StringComparison.Ordinal));
        Assert.Contains("nothing for Ken to see", keepAway, StringComparison.Ordinal);

        var rendered = ContractBuilder.Render(Build(WitnessedId, "lands").Contract);
        Assert.Contains("crosses the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("display", rendered, StringComparison.OrdinalIgnoreCase);
    }

    private static StoryletOutcome Branch(string entryId, string outcomeId)
        => Assert.Single(Payload(entryId).Checks).Outcomes.Single(outcome => outcome.Id == outcomeId);

    private static Storylet Payload(string entryId)
        => Assert.IsType<Storylet>(LoadStorylet(entryId).Payload);

    private static (BeatContract Contract, ContractOutcome Outcome) Build(string entryId, string landedBranch)
    {
        var storylet = LoadStorylet(entryId);
        var check = new ResolvedCheck(
            "beat",
            OutcomeClass.Crossing,
            BeckyAgent,
            new PropensityTerms(0.5m, 1m, 0.5m),
            landedBranch == "lands" ? 0.1m : 0.9m,
            landedBranch);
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
            Names,
            Spouses)).Positions.Single(position => position.AgentId == BeckyAgent).Contract;
        return (contract, Assert.Single(contract.ResolvedOutcomes!));
    }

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
