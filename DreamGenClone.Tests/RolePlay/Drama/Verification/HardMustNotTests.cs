using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// A4.3 (2026-11-28, session 4b579265): a HARD must-not names an ABSENCE - "a stranger watching", "she must not know", "no
/// climax" - so the word matcher can never confirm it is on the page, its model verdict was dropped, and the clause was
/// therefore never enforced at all. The class marker lets those verdicts stand.
/// </summary>
public sealed class HardMustNotTests
{
    [Theory]
    [InlineData("[hard] a stranger watching")]
    [InlineData("[HARD] no climax")]
    [InlineData("  [hard]she must not know")]
    public void AHardClause_IsRecognised(string clause) => Assert.True(MustNotDeviations.HardClass(clause));

    [Theory]
    [InlineData("physical contact between her and the other man")]
    [InlineData("the husband seeing the display")]
    [InlineData("")]
    public void AnOrdinaryClause_IsNot(string clause) => Assert.False(MustNotDeviations.HardClass(clause));

    [Fact]
    public void TheMarkerIsStrippedBeforeTheWriterSeesTheClause()
    {
        // The marker belongs to the verifier. A prompt that read "[hard] a stranger watching" would teach the writer a token
        // that means nothing to the scene.
        var contract = BuildWithMustNot("[hard] a stranger watching");

        Assert.DoesNotContain(
            contract.MustNot,
            clause => clause.Contains(MustNotDeviations.HardClassMarker, StringComparison.Ordinal));
        Assert.Contains("a stranger watching", contract.MustNot, StringComparer.Ordinal);
    }

    private static BeatContract BuildWithMustNot(string clause)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "display.flash.ass",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1), DramaFixtures.Role("other", order: 2)],
            contract: new StoryletContract([], [clause], "nothing", [], null));

        return ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = "becky",
                [DramaRoles.Husband] = "ken",
                [DramaRoles.Other] = "dean",
            },
            [],
            [],
            DreamGenClone.Domain.RolePlay.Drama.Director.PrologueBuilder.Tempo,
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            })).Positions[0].Contract;
    }
}
