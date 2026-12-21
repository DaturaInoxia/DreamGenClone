using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// B-193 section 4.2-4.5: a preset family belongs to a role, so the genesis review picker offers the agent's own family
/// (plus universally scoped presets) instead of every active preset in the layer. The agent's current selection stays
/// visible so a draft that already holds another role's preset still renders its value.
/// </summary>
public sealed class GenesisReviewLabelsTests
{
    [Fact]
    public void PersonalityPicker_OffersTheAgentsRole_NotAnotherRolesFamily()
    {
        var ids = Ids(Labels().PresetsForLayer(PresetLayer.Personality, "wife"));

        Assert.Contains("wife.devoted", ids);
        Assert.DoesNotContain("husband.caring", ids);
        Assert.DoesNotContain("husband.controlling", ids);
    }

    [Fact]
    public void PersonalityPicker_KeepsTheCurrentSelectionVisible_EvenWhenAnotherRoleOwnsIt()
    {
        var ids = Ids(Labels().PresetsForLayer(PresetLayer.Personality, "wife", "husband.controlling"));

        Assert.Contains("husband.controlling", ids);
        Assert.DoesNotContain("husband.caring", ids);
    }

    [Fact]
    public void SexualSelfPicker_OffersUniversallyScopedPresetsToEveryRole()
    {
        var labels = Labels();

        Assert.Contains("sexself.balanced", Ids(labels.PresetsForLayer(PresetLayer.SexualSelf, "husband")));
        Assert.Contains("sexself.balanced", Ids(labels.PresetsForLayer(PresetLayer.SexualSelf, "background")));
        Assert.Contains("sexself.exhibitionist", Ids(labels.PresetsForLayer(PresetLayer.SexualSelf, "wife")));
    }

    /// <summary>
    /// The pack stores a preset's roles as RoleDefinition entry ids (`role.wife`) while an agent's Role is the engine key
    /// (`wife`). The loader must resolve that identity through the catalog, or the filtered picker matches nothing.
    /// </summary>
    [Fact]
    public async Task Loader_ResolvesPresetRoleEntryIds_ToTheAgentsEngineRoleKey()
    {
        var store = new InMemoryDramaCatalogStore();
        store.AddPayload(CatalogKinds.RoleDefinition, "role.wife", "Global", Role("wife"));
        store.AddPayload(CatalogKinds.RoleDefinition, "role.husband", "Global", Role("husband"));
        store.AddPayload(CatalogKinds.CharacterPreset, "wife.devoted", "Global", Preset(PresetLayer.Personality, ["role.wife"]));
        store.AddPayload(CatalogKinds.CharacterPreset, "husband.caring", "Global", Preset(PresetLayer.Personality, ["role.husband"]));
        store.AddPayload(CatalogKinds.CharacterPreset, "sexself.balanced", "Global", Preset(PresetLayer.SexualSelf, []));

        var labels = await GenesisReviewLabelsLoader.LoadAsync(store, "scenario-1");

        var wifePersonality = Ids(labels.PresetsForLayer(PresetLayer.Personality, "wife"));
        Assert.Contains("wife.devoted", wifePersonality);
        Assert.DoesNotContain("husband.caring", wifePersonality);

        var husbandSexualSelf = Ids(labels.PresetsForLayer(PresetLayer.SexualSelf, "husband"));
        Assert.Contains("sexself.balanced", husbandSexualSelf);
    }

    private static RoleDefinition Role(string roleId)
        => new(roleId, [], [], [], []);

    private static CharacterPreset Preset(PresetLayer layer, IReadOnlyList<string> roles)
        => new(layer, roles, [], null, null, null, null, null, null, null);

    private static IReadOnlyList<string> Ids(IReadOnlyList<KeyValuePair<string, string>> presets)
        => presets.Select(preset => preset.Key).ToList();

    private static GenesisReviewLabels Labels()
        => new(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife.devoted"] = "wife.devoted",
                ["husband.caring"] = "husband.caring",
                ["husband.controlling"] = "husband.controlling",
                ["sexself.balanced"] = "sexself.balanced",
                ["sexself.exhibitionist"] = "sexself.exhibitionist",
            },
            new SortedDictionary<string, PresetLayer>(StringComparer.Ordinal)
            {
                ["wife.devoted"] = PresetLayer.Personality,
                ["husband.caring"] = PresetLayer.Personality,
                ["husband.controlling"] = PresetLayer.Personality,
                ["sexself.balanced"] = PresetLayer.SexualSelf,
                ["sexself.exhibitionist"] = PresetLayer.SexualSelf,
            },
            new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["wife.devoted"] = ["wife"],
                ["husband.caring"] = ["husband"],
                ["husband.controlling"] = ["husband"],
                ["sexself.balanced"] = [],
                ["sexself.exhibitionist"] = [],
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            new SortedDictionary<string, GenesisDimensionInfo>(StringComparer.Ordinal));
}
