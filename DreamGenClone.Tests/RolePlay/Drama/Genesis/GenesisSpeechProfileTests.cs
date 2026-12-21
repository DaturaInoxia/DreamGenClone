using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-437 (Â§0 ruling 11): the per-session speech draw. A definition with weighted speechOptions is drawn once per
/// session on the genesis sample stream (the personality-preset rail) and pinned on the agent seed; a definition
/// without options pins nothing. The accepted seed is the per-session truth the step path reads.
/// </summary>
public sealed class GenesisSpeechProfileTests
{
    private static readonly SpeechProfile Quiet = new(0, 2, 0, 1, SpeechAdoration.Praise, SpeechHusbandReference.None);
    private static readonly SpeechProfile Bold = new(2, 5, 1, 3, SpeechAdoration.Compare, SpeechHusbandReference.None);

    private static GenesisInput InputWithOptions(long seed)
    {
        var characters = GenesisTestData.Characters();
        characters["char.becky"] = characters["char.becky"] with
        {
            SpeechOptions =
            [
                new SpeechProfileOption(Quiet, 1m),
                new SpeechProfileOption(Bold, 1m),
            ],
        };

        return GenesisTestData.Input(seedValue: seed, characters: characters);
    }

    private static AgentSeed BeckyOf(GenesisDraft draft)
        => draft.Seed.Agents.Single(agent => agent.AgentId == GenesisTestData.Becky);

    [Fact]
    public void TheDraw_PinsOneOfTheAuthoredOptionsOnTheAgentSeed()
    {
        var becky = BeckyOf(GenesisDraftBuilder.Build(InputWithOptions(42)));

        Assert.Contains(becky.SpeechProfile, new[] { Quiet, Bold });

        // Only the character with options is pinned; the rest carry null and their standing profile governs.
        Assert.All(
            GenesisDraftBuilder.Build(InputWithOptions(42)).Seed.Agents.Where(a => a.AgentId != GenesisTestData.Becky),
            a => Assert.Null(a.SpeechProfile));
    }

    [Fact]
    public void TheDraw_IsJournaledOnTheSeed()
    {
        var draft = GenesisDraftBuilder.Build(InputWithOptions(42));

        Assert.Contains(draft.Seed.Draws, draw => draw.Purpose == "speech:" + GenesisTestData.Becky);
    }

    [Fact]
    public void TheDraw_IsDeterministicPerSeed_AndVariesAcrossSeeds()
    {
        var first = BeckyOf(GenesisDraftBuilder.Build(InputWithOptions(42)));
        var second = BeckyOf(GenesisDraftBuilder.Build(InputWithOptions(42)));
        Assert.Equal(first.SpeechProfile, second.SpeechProfile);

        var seen = new HashSet<SpeechProfile>();
        for (var seed = 1; seed <= 40; seed++)
        {
            var profile = BeckyOf(GenesisDraftBuilder.Build(InputWithOptions(seed))).SpeechProfile;
            Assert.NotNull(profile);
            seen.Add(profile);
        }

        Assert.Contains(Quiet, seen);
        Assert.Contains(Bold, seen);
    }

    [Fact]
    public void ADefinitionWithoutOptions_PinsNothing()
    {
        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 42));

        Assert.All(draft.Seed.Agents, agent => Assert.Null(agent.SpeechProfile));
    }

    [Fact]
    public void AManWithTheWifesCompareBand_FailsByNameAtGenesis()
    {
        // D-512: the profile is role-agnostic; the cast binding decides the ladder. The other man's pussy-adoration
        // ladder stops at Adore, so a Compare band authored for a man fails by name instead of being silently lowered.
        var characters = GenesisTestData.Characters();
        characters["char.dean"] = characters["char.dean"] with
        {
            SpeechProfile = new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Compare, SpeechHusbandReference.None),
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 42, characters: characters)));

        Assert.Contains("pussy-adoration", error.Message, StringComparison.Ordinal);
        Assert.Contains("stops at", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_MayCarryTheRestoredHusbandReferenceBand_AtGenesis()
    {
        // D-525: Dean is the other man, so his HusbandReference=Compare is inside his ladder and genesis accepts it.
        var characters = GenesisTestData.Characters();
        characters["char.dean"] = characters["char.dean"] with
        {
            SpeechProfile = new SpeechProfile(
                2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare),
        };

        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 42, characters: characters));

        Assert.NotNull(draft);
    }

    [Fact]
    public void A_WifeHusbandReferenceBand_FailsByNameAtGenesis()
    {
        // D-525: the wife's husband reference stays the Compare/Claim bands of her cock-adoration ladder; the separate
        // husband-reference axis is the other man's, so a wife profile above None fails by name, never silently lowered.
        var characters = GenesisTestData.Characters();
        characters["char.becky"] = characters["char.becky"] with
        {
            SpeechProfile = new SpeechProfile(
                0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.Compare),
        };

        var error = Assert.Throws<DramaConfigurationException>(
            () => GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 42, characters: characters)));

        Assert.Contains("husband-reference (None only)", error.Message, StringComparison.Ordinal);
        Assert.Contains("stops at", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOldProfileMissingTheHusbandReferenceField_DoesNotSilentlyDeserialize()
    {
        // D-525: a profile from before the restored axis has no husbandReference; the required property makes that an
        // explicit deserialization failure, never a silent None.
        const string oldProfile = """{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"adoration":"Praise"}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechProfile>(oldProfile, DramaJson.Options));
    }

    [Fact]
    public void AnOldProfileWithTheRemovedHusbandField_DoesNotSilentlyDeserialize()
    {
        // D-512: a seed or content profile from before the adoration rename carries 'husband' and no 'adoration'. The
        // required Adoration property makes that an explicit deserialization failure; it is never a silent None.
        const string oldProfile = """{"vocalMin":0,"vocalMax":3,"explicitMin":0,"explicitMax":2,"husband":"Mention"}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechProfile>(oldProfile, DramaJson.Options));
    }

    [Fact]
    public void ThePinnedProfile_RoundTripsThroughTheSeedJson()
    {
        var draft = GenesisDraftBuilder.Build(InputWithOptions(42));
        var json = JsonSerializer.Serialize(draft.Seed, DramaJson.Options);
        var seed = JsonSerializer.Deserialize<GenesisSeed>(json, DramaJson.Options)!;

        Assert.Equal(BeckyOf(draft).SpeechProfile, seed.Agents.Single(a => a.AgentId == GenesisTestData.Becky).SpeechProfile);
    }

    private static string Serialize(GenesisSeed seed) => JsonSerializer.Serialize(seed, DramaJson.Options);
}
