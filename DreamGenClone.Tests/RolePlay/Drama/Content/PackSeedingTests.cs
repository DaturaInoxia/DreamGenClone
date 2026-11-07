using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// T-S2-26: the committed pack must actually seed into a real database through the real seeder, and the scenario setup
/// must then be resolvable in that database. The cross-entry validator proves the pack is self-consistent on disk; this
/// proves it survives the trip through <c>DramaContentSeeder</c> and the catalog store, which is what session creation
/// reads. Seeding twice must be idempotent.
/// </summary>
public sealed class PackSeedingTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string ScenarioScope = "Scenario:" + ScenarioId;

    [Fact]
    public async Task Pack_SeedsIntoAFreshDatabase_AndTheScenarioSetupResolves()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var expectedEntries = Directory.EnumerateFiles(packDirectory, "*.md", SearchOption.AllDirectories).Count();
        Assert.True(expectedEntries > 0, $"No pack entries found under '{packDirectory}'.");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);

        var first = await seeder.SeedAsync(packDirectory);
        Assert.Equal(expectedEntries, first.Inserted.Count);

        var setups = await db.Catalog.QueryAsync(
            CatalogKinds.ScenarioSetup,
            ScenarioScope,
            DramaCatalogStatus.Active,
            CancellationToken.None);
        Assert.Single(setups);

        var second = await seeder.SeedAsync(packDirectory);
        Assert.Empty(second.Inserted);
        Assert.Equal(expectedEntries, second.Unchanged);
    }

    [Fact]
    public async Task Pack_LoadsTheRealSessionOptions_ThroughTheAppPath()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
                new Character { Id = "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Name = "Becky" },
                new Character { Id = "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Name = "Dean" },
                new Character { Id = "e5043e83-e414-4ced-9f79-239623df0ab3", Name = "Ken" },            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);

        Assert.NotNull(options);
        Assert.NotEmpty(options.AgentControl);
        Assert.NotEmpty(options.Tendencies);
    }

    [Fact]
    public async Task Pack_BuildsAValidSessionSettings()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
                new Character { Id = "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Name = "Becky" },
                new Character { Id = "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Name = "Dean" },
                new Character { Id = "e5043e83-e414-4ced-9f79-239623df0ab3", Name = "Ken" },
            ],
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
            "none", // the Party setup leaves the arrangement open (CONTENT-S2 2).
            GenesisMode.AutoAccept,
            autoPlay: false);

        Assert.NotNull(settings);
    }

    [Fact]
    public async Task Pack_CreatesARealSession_AndLoadsItsStepCatalog()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
            ],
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
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            ScenarioId,
            "The Party",
            KenAgent,
            "Ken",
            settings,
            1313);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);

        var catalog = await new DramaStepCatalogBuilder(db.Catalog).LoadAsync(record!, settings);
        Assert.NotNull(catalog.Setup);
        Assert.NotEmpty(catalog.Setup.Cast);

        // The real pack's storylets must resolve by id in the loaded catalog.
        _ = catalog.RequireStorylet("world.arrival");
        _ = catalog.RequireStorylet("ladder.1a");
        _ = catalog.RequireStorylet("closing.arc.affair.recommits");
        _ = catalog.RequireTempo("tempo.steady");
    }

    // A genesis proposal for the REAL Party cast (Becky/Dean/Ken's scenario ids), both open pairs named.
    internal const string RealGenesisProposal = """"""
        {"origins":[{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.husband-best-friend","rationale":"They met through Ken years ago."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.friends-husband","rationale":"Ken counts him a friend."}],"backstory":[],"couples":[],"climate":"A quiet party with old friends and one unresolved history."}
        """""";

    [Fact]
    public async Task Pack_RunsGenesis_ForTheRealPartyCast()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
            ],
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
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(db, RealGenesisProposal);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.NotEqual(DramaSessionStatus.Genesis, record!.Status);

        var step = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step);

        var step2 = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step2);

        var step3 = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step3);

        var auto = await harness.Service.PlayToEndAsync(created.SessionId);
        Assert.NotNull(auto);
}

    [Fact]
    public async Task Pack_ReviewLabels_ResolveARoleByItsCelBindingNameAndItsEntryId()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var labels = await GenesisReviewLabelsLoader.LoadAsync(db.Catalog, ScenarioId);

        // The review screen references roles by CEL binding name; the catalog stores `role.*` entry ids.
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("wife")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("role.wife")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("other")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("husband")));

        // A seed holds a dimension by its bare name; the catalog keys it by its owned state path.
        Assert.False(string.IsNullOrWhiteSpace(labels.Dimension("affect.arousal").Label));
        Assert.False(string.IsNullOrWhiteSpace(labels.Dimension("agent.affect.arousal").Label));
    }

    [Fact]
    public async Task Pack_EverySeedReferenceResolvesThroughTheReviewLabels()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
            ],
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
            arrangement: "none",
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(db, RealGenesisProposal);
        var seed = await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var labels = await GenesisReviewLabelsLoader.LoadAsync(db.Catalog, ScenarioId);

        // The review screen labels every reference the seed holds. A key the labels cannot resolve throws
        // DRAMA-CFG-001 and takes the whole page down, which is exactly what the operator kept hitting.
        foreach (var agent in seed.Agents)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Role(agent.Role)));
            Assert.False(string.IsNullOrWhiteSpace(labels.CharacterDefinition(agent.CharacterDefinitionId)));
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(agent.PresetRefs.Personality)));
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(agent.PresetRefs.SexualSelf)));

            foreach (var dimension in agent.Dimensions.Keys)
            {
                Assert.False(string.IsNullOrWhiteSpace(labels.Dimension(dimension).Label));
            }
        }

        foreach (var dyad in seed.Dyads.Where(dyad => dyad.OriginTypeId is not null))
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.OriginType(dyad.OriginTypeId!)));
        }

        foreach (var couple in seed.Couples)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(couple.MarriagePresetRef)));
        }

        foreach (var fact in seed.Backstory)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.FactType(fact.FactTypeId)));
        }

        foreach (var reason in seed.Reasons)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Reason(reason.ReasonId)));
        }
    }

    /// <summary>
    /// Re-pinning is the operator action DRAMA-CFG-001 names for catalog drift, and it has to work on the session shape
    /// that actually hits the drift: an ACCEPTED genesis seed with nothing played yet. The accepted seed is immutable,
    /// so the re-pin must move only the session's pinned catalog - writing the seed throws
    /// "the genesis seed ... is accepted and immutable".
    /// </summary>
    [Fact]
    public async Task Pack_Repin_MovesTheSessionPinsWithoutTouchingTheAcceptedSeed()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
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
            ],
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
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(db, RealGenesisProposal);
        var accepted = await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var repinned = await harness.Service.RepinAsync(created.SessionId);

        Assert.NotEmpty(repinned.PinnedCatalog);
        Assert.Equal(accepted.PinnedCatalog.Count, repinned.PinnedCatalog.Count);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.NotEqual("{}", record!.PinnedCatalogJson);
    }
}
