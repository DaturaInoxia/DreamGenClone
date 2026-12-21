using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 section 8.2: the genesis selection becomes a line the writer can read. The preset id alone is opaque, so each
/// line carries the pinned preset's own description; a selection the catalog cannot describe is a configuration error,
/// never a silently shortened prompt.
/// </summary>
public sealed class GenesisPresetNotesTests
{
    [Fact]
    public void Build_StatesEachSelectedLayerWithItsDescription()
    {
        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input());

        var notes = GenesisPresetNotes.Build(draft.Seed, Genres());

        var becky = notes[GenesisTestData.Becky];
        Assert.Equal(
            [
                "Personality (wife.devoted): Devoted; betrayal distresses her.",
                "Sexual self (sexself.balanced): Steady libido.",
            ],
            becky);

        // Every agent in the seed gets its own lines; the other three carry their own presets.
        Assert.Contains("Personality (husband.caring):", notes[GenesisTestData.Ken][0], StringComparison.Ordinal);
        Assert.Contains("Personality (om.charmer):", notes[GenesisTestData.Dean][0], StringComparison.Ordinal);
    }

    [Fact]
    public void Build_CarriesTheCircumstanceLineWhenTheSeedHasOne()
    {
        var seed = GenesisDraftBuilder.Build(GenesisTestData.Input()).Seed;
        var becky = seed.Agents.Single(agent => agent.AgentId == GenesisTestData.Becky);
        seed = seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId == GenesisTestData.Becky
                    ? agent with { PresetRefs = agent.PresetRefs with { Circumstance = "circ.long-hours" } }
                    : agent)
                .ToList(),
        };
        Assert.NotNull(becky);

        var notes = GenesisPresetNotes.Build(seed, Genres());

        Assert.Equal(3, notes[GenesisTestData.Becky].Count);
        Assert.Equal("Circumstance (circ.long-hours): Long hours.", notes[GenesisTestData.Becky][2]);
    }

    [Fact]
    public void AMissingPreset_IsACatalogErrorNamingTheEntry()
    {
        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input());
        var descriptions = Genres();
        descriptions.Remove("sexself.balanced");

        var exception = Assert.Throws<DramaConfigurationException>(
            () => GenesisPresetNotes.Build(draft.Seed, descriptions));

        Assert.Equal("DRAMA-CFG-001", exception.Code);
        Assert.Contains("sexself.balanced", exception.Message, StringComparison.Ordinal);
        Assert.Contains("CharacterPreset", exception.Message, StringComparison.Ordinal);
    }

    private static SortedDictionary<string, string> Genres()
        => new(StringComparer.Ordinal)
        {
            ["wife.devoted"] = "Devoted; betrayal distresses her.",
            ["husband.caring"] = "Attentive and warm.",
            ["om.charmer"] = "Charm is the whole strategy.",
            ["bg.host"] = "Sociable and attentive to the guests.",
            ["sexself.balanced"] = "Steady libido.",
            ["circ.long-hours"] = "Long hours.",
        };
}
