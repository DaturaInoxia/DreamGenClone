using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE RETURN TO THE HUSBAND IS A SESSION EXPECTATION (2026-12-07, session c645aadc). The operator's ruling: the brief is
/// meant to end in the composed return — the ordinary surface with Ken over the residue — and the return must put the
/// husband and wife in one room, the wife going to where he is. Measured: at steps 9–12 every return beat failed
/// <c>presence:husband</c> / <c>together(husband, wife)</c> because the pair were in Bunkie One and Ken was in the
/// living-room, and the only concealment beat left eligible was the public-facade slip-aside — whose contract then staged
/// the walk back, which read as "preparing to return" instead of the return.
/// <para>
/// The fix is the mechanism the pack already uses for every other "he comes to her" beat (<c>om.pursue</c>,
/// <c>world.gather</c>): the return declares <c>move_to('wife', 'husband')</c>, so the beat's place resolves to the
/// husband's room, the wife is in the plan's <c>ArrivedAgentIds</c>, and the contract stages the arrival. This class
/// proves the payload/placement half from the real pack; the night (a new session on the republished build) is the
/// acceptance.
/// </para>
/// </summary>
public sealed class ReturnToTheHusbandTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    public static readonly TheoryData<string> ReturnBeats = new()
    {
        "finishresolve.return",
        "brief.return-composed",
        "publicfacade.composed-return",
    };

    /// <summary>
    /// Every return beat brings her to him, whichever residue it follows: the payload declares the movement and the gate
    /// no longer demands the co-location the movement exists to create.
    /// </summary>
    [Theory]
    [MemberData(nameof(ReturnBeats))]
    public void EveryReturnBeat_MovesTheWifeToTheHusband(string entryId)
    {
        var storylet = Storylet(entryId);

        Assert.Contains(
            storylet.Effects,
            effect => string.Equals(effect, "move_to('wife', 'husband')", StringComparison.Ordinal));
        Assert.DoesNotContain("together(", storylet.Preconditions, StringComparison.Ordinal);
    }

    /// <summary>
    /// The placement the selector reads: the beat's room is the husband's, not the room she is leaving, and the wife is
    /// the one the beat brings. A strict reading (every bound role must be in the room or arriving) leaves no missing role.
    /// </summary>
    [Theory]
    [MemberData(nameof(ReturnBeats))]
    public void TheReturn_ResolvesToTheHusbandsRoom_AndBringsHer(string entryId)
    {
        var storylet = Storylet(entryId);
        // A two-room map, not the pack's scenario: the shipped Party ScenarioSetup carries no locations (the operator's
        // edited scenario in the dev DB does), and this class is proving the placement MECHANISM (gather target + the
        // wife's arrival), not the Party's room list.
        var map = LocationMap.From(
        [
            new LocationDefinition("living-room", "Living Room", null, 20m, [], "The party."),
            new LocationDefinition("bunkie-one", "Bunkie One", null, 90m, [], "A bunkie."),
        ]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["husband"] = Husband,
        };
        var agents = new[]
        {
            DramaFixtures.Agent(Wife, "wife", location: "bunkie-one"),
            DramaFixtures.Agent(Other, "other", location: "bunkie-one"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };

        var place = ScenePlacement.TryResolve(storylet, bindings, agents, map, entryId);
        Assert.Equal("living-room", place);

        var movements = ScenePlacement.Movements(storylet, place, relocationApplied: false);
        Assert.Contains(movements, movement => movement.Role == "wife" && movement.Target == "husband");

        Assert.Empty(ScenePlacement.MissingRoles(bindings, agents, place!, movements));
        Assert.Contains(Wife, ScenePlacement.ArrivedAgentIds(
            ScenePlacement.ArrivedRoles(movements, bindings, agents, place!), bindings));
    }

    /// <summary>
    /// The finish return is the session expectation beat and is theme-independent: the return to Ken is not contingent on
    /// the public-facade theme, and its contract carries the duality the operator asked for (what just happened under the
    /// wife's ordinary surface with him). The brief's composed return keeps its public-facade gate (it is a theme focus
    /// act) and gains the same duality clause.
    /// </summary>
    [Fact]
    public void TheFinishReturn_IsThemeIndependent_AndCarriesTheDuality()
    {
        var storylet = Storylet("finishresolve.return");

        Assert.DoesNotContain("theme-ignited", storylet.Preconditions, StringComparison.Ordinal);
        // D-532: the duality is carried, not spoken - the scene clause is the public surface holding over what she is
        // carrying, and the private thought itself belongs to her private (the engine's residue clause), never the room.
        Assert.Contains(storylet.Contract.MustInclude, clause =>
            clause.Contains("carried, not spoken", StringComparison.OrdinalIgnoreCase)
            && clause.Contains("stays in her private", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(storylet.Contract.MustNot, clause =>
            clause.Contains("named in the room's words or dialogue", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The post-encounter facade acts stay at the party. The slip-aside must not fire in the private room: its state is
    /// "the party one room away", and on 2026-12-07 it was the only eligible concealment beat left in Bunkie One, so the
    /// writer had to invent the walk back. The living room (20) is the party; the bunkie (90) is not.
    /// </summary>
    [Fact]
    public void TheFacadeSlipAside_IsRefusedInThePrivateRoom()
    {
        var storylet = Storylet("publicfacade.slip-aside");

        Assert.Contains("location(wife).privacy <= 45", storylet.Preconditions, StringComparison.Ordinal);
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────

    private static Storylet Storylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
