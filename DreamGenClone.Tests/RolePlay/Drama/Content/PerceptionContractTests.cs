using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The live <c>DRAMA-EXT-001</c> from session <c>99ce0d4b-5a42-4f2b-b474-9485561008f3</c> step 2, reproduced against
/// the shipped pack. The step drew <c>husband.socialize</c> version 10, resolved its only check
/// (<c>beat</c>, class <c>Perception</c>) to <c>lands</c>, and failed reconciliation with
/// <c>outcomeUnconfirmed</c>: the branch's effect is <c>noticed{a: husband, b: wife}</c>, but the built contract asked
/// only for the template's social action ("Talk to the people around them…") and its must-not forbade "a character
/// noticing something they were not told about". The extractor could not confirm a perception the contract never
/// requested and explicitly forbade.
/// </summary>
public sealed class PerceptionContractTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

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
    public void LivePerceptionLands_ContractNamesWhoNotices_AndDoesNotForbidIt()
    {
        var storylet = LoadStorylet("husband.socialize");
        var payload = Assert.IsType<Storylet>(storylet.Payload);

        // The two clauses the live step actually carried. Asserting them keeps this test tied to the reproduction: if the
        // storylet's action or branch fact changes, the failure is about the pack, not about a test fixture.
        Assert.Contains(
            payload.Contract.MustInclude,
            clause => clause == "Talk to the people around them and keep the evening moving.");
        var lands = payload.Checks.Single(check => check.Id == "beat").Outcomes.Single(outcome => outcome.Id == "lands");
        Assert.Contains(
            lands.Effects,
            effect => effect.Contains("fact('noticed', {a: husband, b: wife}", StringComparison.Ordinal));

        var contract = BuildLandingContract(storylet);
        var rendered = ContractBuilder.Render(contract);

        // The resolved-outcome lines stay; the branch adds a playable perception that names the actual agents.
        Assert.Contains("Resolved outcome: check 'beat' took branch 'lands'", rendered, StringComparison.Ordinal);
        Assert.Contains("This branch lands", rendered, StringComparison.Ordinal);
        Assert.Contains("Ken notices something about Becky", rendered, StringComparison.Ordinal);

        // The old, unscoped prohibition made the contract unsatisfiable. The pack must now forbid only the unfounded
        // noticing and exempt the resolved perception.
        Assert.DoesNotContain(
            "a character noticing something they were not told about",
            rendered,
            StringComparison.Ordinal);
        Assert.DoesNotContain(contract.MustNot, ForbidsNoticing);
        Assert.Contains(
            contract.MustNot,
            clause => clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
                && clause.Contains("resolved perception is exempt", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Pack_EveryNoticingProhibition_IsScopedToUnfoundedNoticing()
    {
        var offenders = new List<string>();
        foreach (var entry in LoadEntries().Where(entry => entry.Kind == CatalogKinds.Storylet))
        {
            var payload = Assert.IsType<Storylet>(entry.Payload);
            foreach (var clause in payload.Contract.MustNot)
            {
                if (clause.Contains("noticing something", StringComparison.OrdinalIgnoreCase) && !IsScopedNoticing(clause))
                {
                    offenders.Add(entry.EntryId + ": " + clause);
                }
            }

            foreach (var outcome in payload.Checks.SelectMany(check => check.Outcomes))
            {
                foreach (var clause in outcome.Contract.MustNot)
                {
                    if (clause.Contains("noticing something", StringComparison.OrdinalIgnoreCase) && !IsScopedNoticing(clause))
                    {
                        offenders.Add(entry.EntryId + ": " + clause);
                    }
                }
            }
        }

        Assert.Empty(offenders);
    }

    private static BeatContract BuildLandingContract(StoryletEntry storylet)
    {
        var contract = ContractBuilder.Build(new ContractRequest(
            storylet,
            Bindings,
            [
                new ResolvedCheck(
                    "beat",
                    OutcomeClass.Perception,
                    KenAgent,
                    new PropensityTerms(0.5117m, 1m, 0.5117m),
                    0.184279459422880709240644137m,
                    "lands"),
            ],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            Controls,
            Names)).Positions.Single(position => position.AgentId == KenAgent);
        return contract.Contract;
    }

    private static bool ForbidsNoticing(string clause)
        => clause.Contains("notic", StringComparison.OrdinalIgnoreCase) && !IsScopedNoticing(clause);

    private static bool IsScopedNoticing(string clause)
        => clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
            && clause.Contains("resolved perception is exempt", StringComparison.OrdinalIgnoreCase);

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
