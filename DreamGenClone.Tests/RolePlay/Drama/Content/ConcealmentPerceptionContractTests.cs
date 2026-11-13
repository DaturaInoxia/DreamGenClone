using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The live <c>DRAMA-VER-001</c> from step <c>12b950c7-71e9-4ccd-ae77-dc666afee88d:step:2:1</c>, reproduced against the
/// shipped pack. The step drew <c>wife.conceal</c> and resolved its only check (<c>beat</c>, class <c>Perception</c>,
/// subject Becky) to <c>falls-flat</c> with the live propensity 0.5094 and draw 0.6194. The scene showed "her face
/// smoothing and holding pleasant" - the concealment holding, which is exactly what a non-landing Perception branch
/// decides - and the verifier rejected it as <c>[Perception] mustIncludeMissing</c> because the contract told the writer
/// the opposite:
/// <list type="bullet">
/// <item>the branch's must-include was "the attempt is made and it goes nowhere";</item>
/// <item>the playable clause opened with "The attempt IS made and it does not land"; and</item>
/// <item>the Perception clause said "Becky does not notice, though the attempt is made", naming the HIDER as the
///   perceiver when the counterpart (Ken) is who might notice.</item>
/// </list>
/// A Perception branch is not an attempt: <c>lands</c> means the perceiver notices, <c>falls-flat</c> means the perceiver
/// does not notice and the concealment holds. The attempt wording belongs only to the attempt classes (Crossing,
/// Disclosure, Commitment).
/// </summary>
public sealed class ConcealmentPerceptionContractTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string LiveStepId = "12b950c7-71e9-4ccd-ae77-dc666afee88d:step:2:1";

    /// <summary>The wording the converter now writes for a falls-flat Perception branch that commits a concealment.</summary>
    private const string ConcealmentMustInclude = "the noticing does not happen and the concealment holds";

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = BeckyAgent,
        ["husband"] = KenAgent,
    };

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = "Becky",
        [KenAgent] = "Ken",
    };

    private static readonly SortedDictionary<string, AgentControl> Controls = new(StringComparer.Ordinal)
    {
        [BeckyAgent] = AgentControl.Engine,
        [KenAgent] = AgentControl.Engine,
    };

    [Fact]
    public void LiveFallsFlat_ContractHasNoAttemptWording_NamesKenAsThePerceiver_AndStatesTheConcealmentHolds()
    {
        var storylet = LoadStorylet("wife.conceal");
        var payload = Assert.IsType<Storylet>(storylet.Payload);

        // The storylet's own falls-flat branch must not carry the attempt wording for a Perception check, and it must
        // state the decision the dice made.
        var fallsFlat = payload.Checks.Single(check => check.Id == "beat").Outcomes
            .Single(outcome => outcome.Id == "falls-flat");
        Assert.Contains(fallsFlat.Effects, effect => effect.Contains("fact('advance-refused'", StringComparison.Ordinal));
        Assert.Contains(ConcealmentMustInclude, fallsFlat.Contract.MustInclude);
        Assert.DoesNotContain(
            fallsFlat.Contract.MustInclude,
            clause => clause.Contains("attempt", StringComparison.OrdinalIgnoreCase));

        var (contract, _) = LiveFallsFlatContract();
        var rendered = ContractBuilder.Render(contract);

        // No "attempt" wording anywhere in the contract: neither the resolved-outcome line, nor the playable clause,
        // nor the must-include.
        Assert.DoesNotContain("attempt", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            contract.MustInclude,
            clause => clause.Contains("attempt", StringComparison.OrdinalIgnoreCase));

        var outcome = Assert.Single(contract.ResolvedOutcomes!);
        Assert.False(outcome.Lands);
        Assert.NotNull(outcome.PlayableClauses);
        Assert.DoesNotContain(
            outcome.PlayableClauses!,
            clause => clause.Contains("attempt", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            outcome.Clauses!,
            clause => clause.Contains("attempt", StringComparison.OrdinalIgnoreCase));

        // The perceiver is the counterpart (Ken), never the hider the check's subject names (Becky).
        Assert.Contains("Ken does not notice", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("Becky does not notice", rendered, StringComparison.Ordinal);

        // The playable clause states the decision: the noticing does not happen and the concealment holds.
        Assert.Contains(
            outcome.PlayableClauses!,
            clause => clause.Contains("Ken does not notice", StringComparison.Ordinal)
                && clause.Contains("the concealment holds", StringComparison.Ordinal));
        Assert.Contains("the concealment holds", rendered, StringComparison.Ordinal);

        // The must-include and the playable clause agree: both state the concealment, not a failed attempt.
        Assert.Contains(ConcealmentMustInclude, contract.MustInclude);
        Assert.DoesNotContain("goes nowhere", rendered, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The scene of exactly the live shape - "her face smoothing and holding pleasant" - is what the fixed contract asks
    /// for. The suite never calls a model, so this pins the only input the verifier judges by: the verifier prompt for
    /// this contract states that the concealment holding is the decided outcome, carries no attempt requirement, and the
    /// system rules scope the attempt rule to the attempt classes.
    /// </summary>
    [Fact]
    public void LiveSceneOfTheLiveShape_SatisfiesTheVerifierContract()
    {
        var (contract, check) = LiveFallsFlatContract();
        const string liveScene =
            "<public>Becky's face smooths and holds pleasant through the rest of the toast; she asks after the drive home "
            + "and nothing about the evening shows on her.</public>";

        var request = new VerifierRequest(
            "session-12b950c7",
            LiveStepId,
            [new VerifierPosition(BeckyAgent, contract, "<public>She keeps her face still.</public>", "she is at the party")],
            [check],
            new VerifierScene(liveScene, contract));

        var user = VerifierPromptTemplate.BuildUserPrompt(request);
        Assert.Contains(ConcealmentMustInclude, user, StringComparison.Ordinal);
        Assert.Contains("Ken does not notice", user, StringComparison.Ordinal);
        Assert.DoesNotContain("attempt", user, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("render the attempt failing", user, StringComparison.OrdinalIgnoreCase);

        // The blanket "a non-landing branch requires a failed attempt" rule is gone; it is scoped to the attempt classes
        // and the Perception/Presence rules say the opposite for their classes.
        Assert.DoesNotContain(
            "A decided NON-LANDING branch requires the ATTEMPT",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
        Assert.Contains(
            "An ATTEMPT class (Crossing, Disclosure, Commitment)",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
        Assert.Contains(
            "Never demand a failed attempt for a Perception outcome.",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
        Assert.Contains(
            "never demand a failed attempt for a Presence outcome either.",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The other branch of the same class: a landing Perception names who notices and what, and carries no attempt
    /// language either.
    /// </summary>
    [Fact]
    public void PerceptionLands_NamesWhoNoticesAndWhat_WithNoAttemptLanguage()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.watchful",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            tags: ["agenda:watchful"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Perception,
                    propensity: "1",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('noticed', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: ["Watch the room and see who is standing where."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:watchful'}, channel: 'Private')",
                            ],
                            mustInclude: ["the noticing does not happen and the moment passes unremarked"]),
                    ]),
            ],
            contract: new StoryletContract(
                ["Watch the room and see who is standing where."],
                [],
                "Stop when the moment has passed.",
                []));

        var contract = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["husband"] = "ken" },
            [new ResolvedCheck("beat", OutcomeClass.Perception, "becky", new PropensityTerms(1m, 1m, 1m), 0.1m, "lands")],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["ken"] = "Ken" }))
            .Positions.Single(position => position.AgentId == "becky")
            .Contract;

        var rendered = ContractBuilder.Render(contract);
        Assert.DoesNotContain("attempt", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Becky notices something about Ken", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("Ken notices", rendered, StringComparison.Ordinal);
    }

    /// <summary>A Perception check whose subject is the one hiding: the counterpart watches her and never notices.</summary>
    private static (BeatContract Contract, ResolvedCheck Check) LiveFallsFlatContract()
    {
        var storylet = LoadStorylet("wife.conceal");
        var check = new ResolvedCheck(
            "beat",
            OutcomeClass.Perception,
            BeckyAgent,
            new PropensityTerms(0.5094m, 1m, 0.5094m),
            0.6194m,
            "falls-flat");

        var positions = ContractBuilder.Build(new ContractRequest(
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

        return (positions.Single(position => position.AgentId == BeckyAgent).Contract, check);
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
