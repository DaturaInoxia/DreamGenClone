using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Web.Application.RolePlay.Spatial;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Options;
using NarrativePhase = DreamGenClone.Domain.RolePlay.NarrativePhase;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-4 / acceptance #7: the vantage is per ACTOR, keyed on the canonical character id, gated by node and by flag,
/// and every miss is an explicit no-view rather than a guessed one.
/// </summary>
public sealed class ActorViewTextResolverTests
{
    private const string KitchenNode = "fc7cd9cce3db43a7b628e3f2ad85e2f8";
    private const string BedroomNode = "8b57a88d982b41089b61f8df1b91b7e2";

    [Fact]
    public async Task FlagOff_YieldsNoView_EvenWhenAVantageRowExists()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            await SetVantageAsync(repository, "session-1", "becky", KitchenNode, "hw-kitchen-archway");
            var resolver = CreateResolver(repository, enabled: false);

            var result = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky");

            Assert.Null(result);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task TwoActorsInTheSameLocation_GetDifferentViewBlocks()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            await SetVantageAsync(repository, "session-1", "becky", KitchenNode, "hw-kitchen-archway");
            await SetVantageAsync(repository, "session-1", "dean", KitchenNode, "hw-kitchen-sliders-out");
            var resolver = CreateResolver(repository, enabled: true);

            var becky = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky");
            var dean = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Dean");

            Assert.NotNull(becky);
            Assert.NotNull(dean);
            Assert.NotEqual(becky!.ViewContext, dean!.ViewContext);
            Assert.Equal("Kitchen - from inside the room", becky.VantageName);
            Assert.Equal("Kitchen sliding doors - looking out", dean.VantageName);
            Assert.Contains("inside the kitchen", becky.ViewContext, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("covered deck", dean.ViewContext, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ThePersonaNameVariant_ResolvesToTheCanonicalCharacter()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            await SetVantageAsync(repository, "session-1", "becky", KitchenNode, "hw-kitchen-archway");
            var resolver = CreateResolver(repository, enabled: true);

            var result = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky (Wife)");

            Assert.NotNull(result);
            Assert.Equal("Kitchen - from inside the room", result!.VantageName);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ANodeChange_MakesTheRowStale_ReturnsNull_AndClearsIt()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            await SetVantageAsync(repository, "session-1", "becky", BedroomNode, "hw-bedroom-door");
            var resolver = CreateResolver(repository, enabled: true);

            var result = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky");

            Assert.Null(result);
            Assert.Null(await repository.GetActorVantageAsync("session-1", "becky"));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task MissingAuthoredProse_IsNoView_NotARoomTextFallback()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            var vantage = SpatialSheetFixture.Vantage(SpatialSheetFixture.Load(), "hw-kitchen-archway") with
            {
                ViewContext = null
            };
            await repository.UpsertVantageAsync(vantage);
            await SetVantageAsync(repository, "session-1", "becky", KitchenNode, "hw-kitchen-archway");
            var resolver = CreateResolver(repository, enabled: true);

            var result = await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky");

            Assert.Null(result);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task NoRow_IsNoView()
    {
        var (repository, dbPath) = await CreateRepositoryAsync();
        try
        {
            var resolver = CreateResolver(repository, enabled: true);
            Assert.Null(await resolver.ResolveAsync(CreateScenario(), CreateSession(), "Becky"));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    private static ActorViewTextResolver CreateResolver(SpatialRepository repository, bool enabled)
        => new(
            repository,
            Options.Create(new RolePlayFeatureFlagsOptions { EnableViewContext = enabled }));

    private static async Task SetVantageAsync(
        SpatialRepository repository,
        string sessionId,
        string characterId,
        string nodeId,
        string vantageId)
        => await repository.SetActorVantageAsync(new ActorVantage(
            sessionId, characterId, nodeId, vantageId, "operator", new DateTime(2026, 10, 31, 20, 0, 0, DateTimeKind.Utc)));

    private static Scenario CreateScenario() => new()
    {
        Id = "scenario",
        Name = "Scenario",
        Characters =
        [
            new Character { Id = "becky", Name = "Becky", Role = "Wife" },
            new Character { Id = "dean", Name = "Dean", Role = "Husband" }
        ],
        Locations =
        [
            new Location { Id = "loc-kitchen", Name = "Kitchen", LocationNodeId = KitchenNode }
        ],
        DefaultStartingLocationId = "loc-kitchen"
    };

    private static RolePlaySession CreateSession() => new()
    {
        Id = "session-1",
        ScenarioId = "scenario",
        PersonaName = "You",
        PersonaDescription = "A visitor.",
        PersonaRole = "Hero",
        AdaptiveState = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.BuildUp,
            CurrentSceneLocation = "Kitchen",
            ObservedTurnCount = 1
        }
    };

    private static async Task<(SpatialRepository Repository, string DbPath)> CreateRepositoryAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"spatial-actor-b169-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repository = new SpatialRepository(options);
        await repository.ImportLayoutAsync(SpatialSheetFixture.Load());
        return (repository, dbPath);
    }

    private static void Cleanup(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(dbPath + suffix); } catch { }
        }
    }
}
