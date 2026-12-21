using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The pickable location vocabulary: every World / Location / Sub-space node, with its kind and its parent path.
/// The Studio pickers used to derive their groups from images, which silently dropped a node that had no complete
/// image yet — a freshly added sub-room was visible in the Asset Manager and absent from the Studio (2026-11-06).
/// </summary>
public sealed class LocationNodeTreeTests
{
    [Fact]
    public void Build_ListsEveryNodeWithItsKindAndFullParentPath()
    {
        var world = Location("world", "Trailer Park", LocationNodeKind.World);
        var trailer = Location("trailer", "Husband and Wife Trailer", LocationNodeKind.Location, world.Id);
        var bedroom = Location("bedroom", "Bedroom", LocationNodeKind.SubSpace, trailer.Id);
        var bathroom = Location("bathroom", "Bathroom", LocationNodeKind.SubSpace, trailer.Id);

        var directory = LocationNodeTree.Build([world, trailer, bedroom, bathroom]);

        Assert.Equal(4, directory.Count);
        var bedroomEntry = Assert.Single(directory.Entries, entry => entry.Id == bedroom.Id);
        Assert.Equal(LocationNodeKind.SubSpace, bedroomEntry.Kind);
        Assert.Equal("SubSpace", bedroomEntry.KindLabel);
        Assert.Equal("Trailer Park → Husband and Wife Trailer → Bedroom", bedroomEntry.Path);
        Assert.Equal("Trailer Park → Husband and Wife Trailer", bedroomEntry.ParentPath);
        Assert.Equal(2, bedroomEntry.Depth);
        Assert.True(directory.Contains(bathroom.Id));
        Assert.False(directory.Contains("not-a-node"));
    }

    /// <summary>
    /// The reported failure: a node with no image was not in the list. The directory is built from the asset rows, so
    /// image count cannot decide membership. This is what the zero-image group in the picker relies on.
    /// </summary>
    [Fact]
    public void Build_KeepsNodesThatHaveNoImage_AndStillSortsThemInTreeOrder()
    {
        var world = Location("world", "Trailer Park", LocationNodeKind.World);
        var trailer = Location("trailer", "Husband and Wife Trailer", LocationNodeKind.Location, world.Id);
        var emptyRoom = Location("empty", "Empty Room", LocationNodeKind.SubSpace, trailer.Id);

        var directory = LocationNodeTree.Build([world, trailer, emptyRoom]);

        Assert.Contains(emptyRoom.Id, directory.Entries.Select(entry => entry.Id));
        Assert.Equal(
            ["Trailer Park", "Trailer Park → Husband and Wife Trailer", "Trailer Park → Husband and Wife Trailer → Empty Room"],
            directory.Entries.Select(entry => entry.Path));
    }

    /// <summary>
    /// A World whose Type drifted is still a location node, because the KIND is the stronger signal and dropping it
    /// would strand every child as an unfiled root. This mirrors the Asset Manager tree's own rule.
    /// </summary>
    [Fact]
    public void Build_TreatsAWorldByKindAsALocationNodeEvenWhenItsTypeDrifted()
    {
        var driftedWorld = Location("world", "Trailer Park", LocationNodeKind.World);
        driftedWorld.Type = SceneAssetType.Prop;

        var directory = LocationNodeTree.Build([driftedWorld]);

        Assert.True(directory.Contains(driftedWorld.Id));
        Assert.Equal(LocationNodeKind.World, directory.Find(driftedWorld.Id)!.Kind);
    }

    [Fact]
    public void Build_DoesNotDependOnTheNodeBeingTheFirstRowWithItsId()
    {
        var trailer = Location("trailer", "Trailer", LocationNodeKind.Location);
        var duplicate = Location("trailer", "Duplicate row", LocationNodeKind.SubSpace);

        var directory = LocationNodeTree.Build([trailer, duplicate]);

        Assert.Single(directory.Entries);
        Assert.Equal("Trailer", directory.Find("trailer")!.Name);
    }

    [Fact]
    public void Build_CutsAParentCycleInsteadOfLoopingForever()
    {
        var first = Location("a", "First", LocationNodeKind.Location);
        var second = Location("b", "Second", LocationNodeKind.SubSpace, first.Id);
        first.ParentAssetId = second.Id;

        var directory = LocationNodeTree.Build([first, second]);

        Assert.Equal(2, directory.Count);
        // The cut is deterministic: a node starts its walk from itself, so it never counts itself as an ancestor.
        Assert.DoesNotContain("First → Second → First", directory.Entries.Select(entry => entry.Path));
        Assert.All(directory.Entries, entry => Assert.True(entry.Depth < 2));
    }

    [Fact]
    public void Matches_ReachesTheNamePathAndKind_SoDuplicateSubRoomsAreDistinguishable()
    {
        var world = Location("world", "Trailer Park", LocationNodeKind.World);
        var trailer = Location("trailer", "Husband and Wife Trailer", LocationNodeKind.Location, world.Id);
        var bedroom = Location("bedroom", "Bedroom", LocationNodeKind.SubSpace, trailer.Id);
        var entry = Assert.Single(LocationNodeTree.Build([world, trailer, bedroom]).Entries, item => item.Id == bedroom.Id);

        Assert.True(entry.Matches("bedroom"));
        Assert.True(entry.Matches("Husband and Wife"));
        Assert.True(entry.Matches("subspace"));
        Assert.False(entry.Matches("Kitchen"));
        Assert.True(entry.Matches(" "));
    }

    [Fact]
    public void Empty_IsSafeToAskAndListsNothing()
    {
        Assert.Empty(LocationNodeTree.Empty.Entries);
        Assert.Equal(0, LocationNodeTree.Empty.Count);
        Assert.Null(LocationNodeTree.Empty.Find("anything"));
        Assert.False(LocationNodeTree.Empty.Contains("anything"));
        Assert.Equal(string.Empty, LocationNodeTree.Empty.PathFor("anything"));
    }

    private static SceneAsset Location(
        string id,
        string name,
        LocationNodeKind kind,
        string? parentId = null) => new()
    {
        Id = id,
        Name = name,
        Type = SceneAssetType.Location,
        LocationNodeKind = kind,
        ParentAssetId = parentId
    };
}
