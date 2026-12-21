using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// The Drama cast's voyeur flag comes from the scenario character's encounter profile — the same
/// <c>Voyeurism &gt; 45</c> / <c>HiddenVoyeur</c> rule the RP path uses — and is snapshotted on the setup. No
/// generated dimension and no profile means no voyeur path.
/// </summary>
public sealed class DramaCastVoyeurResolverTests
{
    [Fact]
    public async Task ResolveAsync_UsesTheCharactersEncounterProfileVoyeurism()
    {
        var setup = Setup(
            Cast("ken", "char.ken"),
            Cast("host", "char.host"));
        var scenario = Scenario(
            Character("ken", "profile-voyeur"),
            Character("host", "profile-ordinary"));

        var resolved = await DramaCastVoyeurResolver.ResolveAsync(
            scenario,
            setup,
            new StubProfiles(
                Profile("profile-voyeur", voyeurism: 100),
                Profile("profile-ordinary", voyeurism: 5)));

        Assert.True(resolved.Cast.Single(member => member.AgentId == "ken").Voyeur);
        Assert.False(resolved.Cast.Single(member => member.AgentId == "host").Voyeur);
    }

    [Fact]
    public async Task ResolveAsync_RequiresAProfileAndTreatsTheThresholdAsStrictlyGreater()
    {
        var setup = Setup(Cast("ken", "char.ken"), Cast("host", "char.host"));
        var scenario = Scenario(
            Character("ken", "profile-at-threshold"),
            Character("host", profileId: null));

        var resolved = await DramaCastVoyeurResolver.ResolveAsync(
            scenario,
            setup,
            new StubProfiles(Profile("profile-at-threshold", voyeurism: 45)));

        Assert.False(resolved.Cast.Single(member => member.AgentId == "ken").Voyeur);
        Assert.False(resolved.Cast.Single(member => member.AgentId == "host").Voyeur);
    }

    [Fact]
    public async Task ResolveAsync_ExplicitHiddenVoyeurFlagIsAlsoASource()
    {
        var setup = Setup(Cast("ken", "char.ken"));
        var scenario = Scenario(Character("ken", "profile-hidden"));

        var resolved = await DramaCastVoyeurResolver.ResolveAsync(
            scenario,
            setup,
            new StubProfiles(Profile("profile-hidden", voyeurism: 5, hiddenVoyeur: true)));

        Assert.True(resolved.Cast.Single().Voyeur);
    }

    private static ScenarioSetup Setup(params CastMember[] cast) => DramaFixtures.Setup() with { Cast = cast };

    private static CastMember Cast(string agentId, string characterDefinitionId) => new(
        agentId,
        agentId,
        characterDefinitionId,
        "wife",
        CastControl.Engine,
        Principal: true,
        StatedFacts: []);

    private static Scenario Scenario(params Character[] characters) => new()
    {
        Id = "party",
        Characters = characters.ToList(),
    };

    private static Character Character(string id, string? profileId) => new()
    {
        Id = id,
        Name = id,
        DefaultEncounterProfileId = profileId,
    };

    private static CharacterProfile Profile(string id, int voyeurism, bool hiddenVoyeur = false) => new()
    {
        Id = id,
        Name = id,
        HiddenVoyeur = hiddenVoyeur,
        EncounterStats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Voyeurism"] = voyeurism,
        },
    };

    private sealed class StubProfiles(params CharacterProfile[] profiles) : ICharacterProfileService
    {
        public Task<CharacterProfile?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(profiles.FirstOrDefault(profile => profile.Id == id));

        public Task<IReadOnlyList<CharacterProfile>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterProfile>>(profiles);

        public Task<IReadOnlyList<CharacterProfile>> GetByRoleAsync(string targetRole, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterProfile>>(profiles);

        public Task SaveAsync(CharacterProfile profile, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task EnsureDefaultsAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
