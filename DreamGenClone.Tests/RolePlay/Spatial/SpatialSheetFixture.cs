using DreamGenClone.CorpusRunner;
using DreamGenClone.Domain.RolePlay.Spatial;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// The acceptance views are resolved against the ACTUAL migrated sheet, not a hand-built mock that could silently drift
/// from the content the operator reviews.
/// </summary>
internal static class SpatialSheetFixture
{
    /// <summary>
    /// The pinned acceptance fixture. It is a snapshot of the imported 5-room plan, NOT the live authoring sheet: the
    /// operator edits that sheet, and a content edit must not turn every resolver test red. Content is checked
    /// separately by <c>SpatialLayoutSheetTests.TheLiveTrailerSheet_StillParses</c>.
    /// </summary>
    public static string SheetPath { get; } = Path.Combine(
        RepositoryRootLocator.Find(), "DreamGenClone.Tests", "RolePlay", "Spatial", "fixtures", "husband-wife-trailer.v2.json");

    /// <summary>The live authoring/import sheet under <c>specs/Planning/world-layout</c>.</summary>
    public static string LiveSheetPath { get; } = Path.Combine(
        RepositoryRootLocator.Find(), "specs", "Planning", "world-layout", "husband-wife-trailer.json");

    /// <summary>The live world-level site plan under <c>specs/Planning/world-layout</c>.</summary>
    public static string WorldSheetPath { get; } = Path.Combine(
        RepositoryRootLocator.Find(), "specs", "Planning", "world-layout", "campground-world.json");

    public static string SheetJson => File.ReadAllText(SheetPath);

    public static SpatialLayout Load()
    {
        var result = SpatialLayoutSheet.Parse(SheetJson);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The trailer sheet did not parse: " + string.Join("; ", result.Errors));
        }

        return result.Layout!;
    }

    public static SpatialLayout LoadWorld()
    {
        var result = SpatialLayoutSheet.Parse(File.ReadAllText(WorldSheetPath));
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The campground world sheet did not parse: " + string.Join("; ", result.Errors));
        }

        return result.Layout!;
    }

    public static SpatialVantage Vantage(SpatialLayout layout, string id)
        => layout.VantageById(id) ?? throw new InvalidOperationException($"Vantage '{id}' is missing from the sheet.");

    public static SpatialRoom Room(SpatialLayout layout, string sheetRoomId)
        => layout.RoomById(sheetRoomId) ?? throw new InvalidOperationException($"Room '{sheetRoomId}' is missing from the sheet.");

    /// <summary>The eight real dev-DB node ids; the validator's callback in production queries SceneAssets.</summary>
    public static IReadOnlySet<string> KnownNodeIds { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "6e357034c4764ea6ac9ea863f5261f66",
        "b01a1814d8ee49e4b9389ac1d1e6f986",
        "9c6e6a29699d43cdb52c0f5fee16e788",
        "8b57a88d982b41089b61f8df1b91b7e2",
        "b666b92ef8344e62b95b731516f9e2e1",
        "e88c910322ba4c8cb9fb17bdd204f1ad",
        "fc7cd9cce3db43a7b628e3f2ad85e2f8",
        "02075369639340eb8accabc05e5cf037"
    };

    public static bool NodeExists(string nodeId) => KnownNodeIds.Contains(nodeId);

    public static ViewResolution ResolveVantage(SpatialLayout layout, string vantageId, IReadOnlyList<string>? targets = null)
    {
        var vantage = Vantage(layout, vantageId);
        var room = layout.RoomByNodeId(vantage.LocationNodeId)
            ?? throw new InvalidOperationException($"Vantage '{vantageId}' has no room.");
        return SpatialViewResolver.Resolve(layout, new SpatialViewRequest(
            room.Id,
            vantage.AnchorId,
            vantage.Facing,
            vantage.HalfAngleDeg,
            targets,
            vantage.InFrameAnchorIds));
    }

    public static SpatialLayout WithVantage(SpatialLayout layout, SpatialVantage replacement)
        => layout with
        {
            Vantages = layout.Vantages
                .Select(vantage => string.Equals(vantage.Id, replacement.Id, StringComparison.Ordinal) ? replacement : vantage)
                .ToList()
        };
}
