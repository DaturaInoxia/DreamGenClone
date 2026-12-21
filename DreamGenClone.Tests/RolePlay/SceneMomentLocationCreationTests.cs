using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The create-from-moment chooser opens on a derived suggestion but writes nothing. These tests pin the derivation
/// (which mode, which parent, which name) and the confirmation rules, so the button cannot silently grow an automatic
/// creation again: a matched moment defaults to a sub-location inside the matched container, an unmatched moment to a
/// location under the world, and every new node still needs a name and a parent before it may be created.
/// </summary>
public sealed class SceneMomentLocationCreationTests
{
    [Fact]
    public void Derive_WithAMatchedContainer_DefaultsToASubLocationInsideItNamedFromTheSpot()
    {
        var suggestion = new SceneMomentLocationSuggestion(
            Matched: true,
            MatchReason: "matched scenario location by name; spot 'the yard clothesline'",
            Location: new Location { Id = "scenario-loc", Name = "Husband and Wife Trailer" },
            Container: new SceneAsset { Id = "trailer-container", Name = "Husband and Wife Trailer" },
            SpotImage: null,
            SightlineContext: null,
            SpotSuggestion: "the yard clothesline");
        var chain = new SceneMomentLocationChain(
            WorldContainer: new SceneAsset { Id = "world", Name = "Trailer Park" },
            LocationContainer: suggestion.Container,
            SpotSuggestion: "the yard clothesline");

        var defaults = SceneMomentLocationCreationDefaults.Derive(
            suggestion, chain, "Trailer Park → Husband and Wife Trailer - the yard clothesline", "A sandy yard.");

        Assert.Equal(SceneMomentLocationCreationKind.AddSubLocation, defaults.Kind);
        Assert.Equal("trailer-container", defaults.ExistingLocationId);
        Assert.Equal("trailer-container", defaults.ParentId);
        Assert.Equal("the yard clothesline", defaults.Name);
        Assert.Equal("A sandy yard.", defaults.Description);
    }

    /// <summary>
    /// A matched location with no spot suffix has nothing to derive a sub-space NAME from, so the name opens empty and
    /// the operator supplies it. An invented room name would be a silent default the operator never confirmed.
    /// </summary>
    [Fact]
    public void Derive_WithAMatchedContainerButNoSpot_LeavesTheSubLocationNameEmpty()
    {
        var container = new SceneAsset { Id = "trailer-container", Name = "Trailer" };
        var suggestion = new SceneMomentLocationSuggestion(
            Matched: true,
            MatchReason: "matched scenario location 'Trailer' by name.",
            Location: new Location { Id = "scenario-loc", Name = "Trailer" },
            Container: container,
            SpotImage: null,
            SightlineContext: null);
        var chain = new SceneMomentLocationChain(
            WorldContainer: new SceneAsset { Id = "world", Name = "Trailer Park" },
            LocationContainer: container,
            SpotSuggestion: null);

        var defaults = SceneMomentLocationCreationDefaults.Derive(suggestion, chain, "Trailer", "Seed");

        Assert.Equal(SceneMomentLocationCreationKind.AddSubLocation, defaults.Kind);
        Assert.Equal(string.Empty, defaults.Name);
    }

    /// <summary>
    /// The reported failure path: no scenario location matched, so the place is new. It defaults to a location under
    /// the world named from the moment's own place string — and, crucially, nothing is created by deriving it.
    /// </summary>
    [Fact]
    public void Derive_WithNoMatch_DefaultsToANewLocationUnderTheWorldNamedFromTheMomentPlace()
    {
        var suggestion = new SceneMomentLocationSuggestion(
            Matched: false,
            MatchReason: "No scenario location matched — this place is new.",
            Location: null,
            Container: null,
            SpotImage: null,
            SightlineContext: null);
        var chain = new SceneMomentLocationChain(
            WorldContainer: new SceneAsset { Id = "world", Name = "Trailer Park" },
            LocationContainer: null,
            SpotSuggestion: null);

        var defaults = SceneMomentLocationCreationDefaults.Derive(
            suggestion, chain, "Trailer Park → The Old Boat Shed", "A leaning shed.");

        Assert.Equal(SceneMomentLocationCreationKind.AddLocation, defaults.Kind);
        Assert.Null(defaults.ExistingLocationId);
        Assert.Equal("world", defaults.ParentId);
        Assert.Equal("The Old Boat Shed", defaults.Name);
    }

    /// <summary>
    /// The name matched but the scenario location has no container yet. There is nothing to nest inside, so the chooser
    /// offers a NEW location under the world, named from the scenario location rather than from the composite string.
    /// </summary>
    [Fact]
    public void Derive_WhenTheScenarioLocationMatchedWithoutAContainer_DefaultsToALocationNamedFromTheScenarioLocation()
    {
        var suggestion = new SceneMomentLocationSuggestion(
            Matched: true,
            MatchReason: "matched scenario location 'The Old Boat Shed' by name, but it has no container yet.",
            Location: new Location { Id = "scenario-loc", Name = "The Old Boat Shed" },
            Container: null,
            SpotImage: null,
            SightlineContext: null);
        var chain = new SceneMomentLocationChain(
            WorldContainer: new SceneAsset { Id = "world", Name = "Trailer Park" },
            LocationContainer: null,
            SpotSuggestion: null);

        var defaults = SceneMomentLocationCreationDefaults.Derive(
            suggestion, chain, "The Old Boat Shed", "Seed");

        Assert.Equal(SceneMomentLocationCreationKind.AddLocation, defaults.Kind);
        Assert.Equal("world", defaults.ParentId);
        Assert.Equal("The Old Boat Shed", defaults.Name);
    }

    /// <summary>Without a mapped world there is no parent to default to; the rules refuse rather than invent a root.</summary>
    [Fact]
    public void Derive_WithoutAWorldContainer_LeavesTheParentUnsetSoConfirmationIsRefused()
    {
        var defaults = SceneMomentLocationCreationDefaults.Derive(null, chain: null, "Somewhere", "Seed");

        Assert.Equal(SceneMomentLocationCreationKind.AddLocation, defaults.Kind);
        Assert.Null(defaults.ParentId);
        Assert.NotNull(SceneMomentLocationCreationRules.Validate(
            defaults.Kind, existingLocationId: null, parentId: defaults.ParentId, name: defaults.Name));
    }

    [Fact]
    public void Validate_RefusesAnEmptyExistingChoice()
    {
        var blocker = SceneMomentLocationCreationRules.Validate(
            SceneMomentLocationCreationKind.UseExisting, existingLocationId: null, parentId: null, name: null);

        Assert.NotNull(blocker);
        Assert.Contains("Choose the existing location", blocker, StringComparison.Ordinal);
        Assert.Null(SceneMomentLocationCreationRules.Validate(
            SceneMomentLocationCreationKind.UseExisting, existingLocationId: "loc-1", parentId: null, name: null));
    }

    [Fact]
    public void Validate_RefusesANewNodeWithoutANameOrAParent()
    {
        Assert.Contains(
            "Name the new location",
            SceneMomentLocationCreationRules.Validate(
                SceneMomentLocationCreationKind.AddLocation, existingLocationId: null, parentId: "world", name: " ")!,
            StringComparison.Ordinal);

        Assert.Contains(
            "Choose the location the new sub-location sits inside",
            SceneMomentLocationCreationRules.Validate(
                SceneMomentLocationCreationKind.AddSubLocation, existingLocationId: null, parentId: null, name: "Yard")!,
            StringComparison.Ordinal);

        Assert.Null(SceneMomentLocationCreationRules.Validate(
            SceneMomentLocationCreationKind.AddLocation, existingLocationId: null, parentId: "world", name: "Boat shed"));
        Assert.Null(SceneMomentLocationCreationRules.Validate(
            SceneMomentLocationCreationKind.AddSubLocation, existingLocationId: null, parentId: "trailer", name: "Yard"));
    }

    [Fact]
    public void NodeKindFor_MapsTheAddModesAndRefusesTheOpenMode()
    {
        Assert.Equal(
            LocationNodeKind.Location,
            SceneMomentLocationCreationRules.NodeKindFor(SceneMomentLocationCreationKind.AddLocation));
        Assert.Equal(
            LocationNodeKind.SubSpace,
            SceneMomentLocationCreationRules.NodeKindFor(SceneMomentLocationCreationKind.AddSubLocation));

        Assert.Throws<InvalidOperationException>(() =>
            SceneMomentLocationCreationRules.NodeKindFor(SceneMomentLocationCreationKind.UseExisting));
    }

    [Fact]
    public void CreatesContainer_IsTrueOnlyForTheAddModes()
    {
        Assert.False(SceneMomentLocationCreationRules.CreatesContainer(SceneMomentLocationCreationKind.UseExisting));
        Assert.True(SceneMomentLocationCreationRules.CreatesContainer(SceneMomentLocationCreationKind.AddLocation));
        Assert.True(SceneMomentLocationCreationRules.CreatesContainer(SceneMomentLocationCreationKind.AddSubLocation));
    }
}
