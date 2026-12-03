using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FINISH-SYSTEM-DESIGN §H.8.1 bugs 1 and 2, proven on The Party as shipped: the wife's marriage dyad is more familiar
/// than any new man's, and a symmetric dimension reads the same in both id orders. Before the fix the marriage started at
/// 0 (so the husband's novelty term was 1.0, the maximum) and <c>dyad(ken, becky).familiarity</c> threw DRAMA-CEL-003
/// because the exact direction held only the directed dimensions.
/// </summary>
public sealed class GenesisDyadFamiliarityTests
{
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    /// <summary>
    /// A shipped origin pair with low familiarity (<c>origin.random-man</c>, 0-0) is the "new man" the novelty term is
    /// about; <c>origin.husband-best-friend</c> would make every other man familiar too and cannot prove the contrast.
    /// </summary>
    private const string LowFamiliarityProposal = """""
        {"origins":[{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.random-man","rationale":"A stranger who joined the party late."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.friends-husband","rationale":"Ken counts him a friend."}],"backstory":[],"couples":[],"climate":"A quiet party with a stranger at the door."}
        """"";

    [Fact]
    public async Task TheParty_MarriageIsMoreFamiliarThanANewMan_AndNoveltyInvertsCorrectly()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var input = await LoadPartyInputAsync(db);
        var proposal = GenesisProposalParser.Parse(LowFamiliarityProposal, out var error);
        Assert.Null(error);
        Assert.NotNull(proposal);

        var seed = GenesisSeedAssembler.Apply(input, GenesisDraftBuilder.Build(input), proposal!, []);
        var state = GenesisStateBuilder.BuildState(seed, 1140, input.Setup);
        var view = DramaFixtures.View(state);

        var husbandFamiliarity = view.DyadDimension(KenAgent, BeckyAgent, "familiarity");
        var otherFamiliarity = view.DyadDimension(BeckyAgent, DeanAgent, "familiarity");

        // The same value in both id orders: Ken sorts before the wife's id, Dean after it, so one read of each pair
        // exercises both orderings of the requested direction.
        Assert.Equal(husbandFamiliarity, view.DyadDimension(BeckyAgent, KenAgent, "familiarity"));
        Assert.Equal(otherFamiliarity, view.DyadDimension(DeanAgent, BeckyAgent, "familiarity"));

        // `novelty` in the finish formula is `1 - familiarity/100`; expressed on the 0-100 grid the operator reasons in,
        // it is `100 - familiarity`.
        var husbandNovelty = 100m - husbandFamiliarity;
        var otherNovelty = 100m - otherFamiliarity;
        Assert.True(husbandNovelty < 40m, $"the husband's novelty is {husbandNovelty:0.##}, expected < 40");
        Assert.True(otherNovelty > 60m, $"the other man's novelty is {otherNovelty:0.##}, expected > 60");
        Assert.True(husbandFamiliarity > otherFamiliarity, "the marriage must be more familiar than the new man");

        // The marriage's familiarity is authored from the couple's own commitment, not a fixed number: every shipped
        // marriage preset's commitment range gives a value above the highest origin familiarity (90).
        var marriage = seed.Couples.Single(couple => couple.A == BeckyAgent && couple.B == KenAgent);
        Assert.InRange(husbandFamiliarity, 93m, 100m);
        Assert.False(string.IsNullOrWhiteSpace(marriage.MarriagePresetRef));
    }

    /// <summary>
    /// D-018/D-024 (2026-11-28): the marriage dyad's TRUST and CLOSENESS were seeded at 0 in every dyad, the couple's
    /// included, so a pair who have been together for years read as two people who do not trust each other — and
    /// <c>GenesisAttraction</c> multiplies a spouse's response by exactly those two dimensions. The marriage preset authors
    /// no trust range, so both are DERIVED from the preset's own love, commitment and resentment, the same way familiarity
    /// is; they are SYMMETRIC (the mean of the spouses' values, stored in both directions), which is also the answer D-019
    /// asks for about which dyad dimensions are symmetric.
    /// </summary>
    [Fact]
    public async Task TheParty_MarriageHasTrustAndCloseness_AndBothReadTheSameInBothIdOrders()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var input = await LoadPartyInputAsync(db);
        var proposal = GenesisProposalParser.Parse(LowFamiliarityProposal, out var error);
        Assert.Null(error);
        Assert.NotNull(proposal);

        var seed = GenesisSeedAssembler.Apply(input, GenesisDraftBuilder.Build(input), proposal!, []);
        var state = GenesisStateBuilder.BuildState(seed, 1140, input.Setup);
        var view = DramaFixtures.View(state);

        foreach (var dimension in new[] { "trust", "closeness" })
        {
            var husbandReads = view.DyadDimension(KenAgent, BeckyAgent, dimension);
            var wifeReads = view.DyadDimension(BeckyAgent, KenAgent, dimension);

            Assert.True(husbandReads > 0m, $"the marriage's {dimension} is {husbandReads}; a marriage is not a zero");
            Assert.Equal(husbandReads, wifeReads);
            Assert.InRange(husbandReads, 0m, 100m);
        }

        // The authorship is the RULE over the preset, not the preset itself: provenance says so, so a reader can tell a
        // derived value from an authored one.
        Assert.Contains(
            seed.Provenance,
            pair => pair.Key.EndsWith(".dimensions.trust", StringComparison.Ordinal)
                && pair.Value.Source == GenesisSource.Rule);
    }

    private static async Task<GenesisInput> LoadPartyInputAsync(DramaTestDb db)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seedValue: 1);
        var record = await db.Sessions.GetSessionAsync(created.SessionId);
        Assert.NotNull(record);
        var snapshot = await new GenesisCatalogBuilder(db.Catalog).LoadAsync(record!, settings);
        return snapshot.Input;
    }
}
