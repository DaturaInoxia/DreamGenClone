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
