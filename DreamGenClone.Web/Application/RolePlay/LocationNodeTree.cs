using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// The location hierarchy as the Asset Manager renders it: every location node — <see cref="LocationNodeKind.World"/>,
/// <see cref="LocationNodeKind.Location"/> and <see cref="LocationNodeKind.SubSpace"/> — with the kind it plays and the
/// chain of parents it sits under.
///
/// <para>
/// The pickers used to be built from the IMAGES they could offer, so a node with no complete image simply vanished from
/// the list: a freshly added sub-room was visible in the Asset Manager tree and absent from the Studio location search
/// and picker (reported live 2026-11-06). This tree is the missing vocabulary between the Asset Manager and those pickers.
/// It is deliberately pure: building it from the asset rows is a decision worth proving on its own, and a component
/// cannot be asked what it would have listed.
/// </para>
///
/// <para>
/// Order is the reading order of the tree: full path first, then kind/name. A parent that is missing from the supplied
/// rows is treated as no parent (the row is still listed), and a parent cycle is cut rather than followed forever.
/// </para>
/// </summary>
public sealed class LocationNodeTree
{
    public static LocationNodeTree Empty { get; } = new([]);

    private readonly IReadOnlyDictionary<string, LocationNodeEntry> _byId;

    private LocationNodeTree(IReadOnlyList<LocationNodeEntry> entries)
    {
        Entries = entries;
        _byId = entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
    }

    /// <summary>Every location node, in tree reading order.</summary>
    public IReadOnlyList<LocationNodeEntry> Entries { get; }

    public int Count => Entries.Count;

    public static LocationNodeTree Build(IReadOnlyList<SceneAsset> assets)
    {
        ArgumentNullException.ThrowIfNull(assets);

        // The same rule SceneAssetTreeService uses: the KIND is the stronger signal, so a World whose Type drifted is
        // still a location node instead of disappearing (and taking its children's paths with it).
        var locations = assets
            .Where(asset => asset.Type == SceneAssetType.Location || asset.LocationNodeKind == LocationNodeKind.World)
            .Where(asset => !string.IsNullOrWhiteSpace(asset.Id))
            .GroupBy(asset => asset.Id, StringComparer.Ordinal)
            .Select(group => group.First())
            .ToList();

        var byId = locations.ToDictionary(asset => asset.Id, StringComparer.Ordinal);
        var entries = locations.Select(asset => BuildEntry(asset, byId)).ToList();
        entries.Sort((left, right) =>
        {
            var byPath = string.Compare(left.Path, right.Path, StringComparison.OrdinalIgnoreCase);
            return byPath != 0
                ? byPath
                : string.Compare(left.Id, right.Id, StringComparison.Ordinal);
        });

        return new LocationNodeTree(entries);
    }

    /// <summary>The entry for a node id, or null when that id is not a location node in this directory.</summary>
    public LocationNodeEntry? Find(string? id)
        => string.IsNullOrWhiteSpace(id) || !_byId.TryGetValue(id, out var entry) ? null : entry;

    public bool Contains(string? id) => Find(id) is not null;

    /// <summary>The full path for a node, or an empty string when the id is not in this directory.</summary>
    public string PathFor(string? id)
    {
        var entry = Find(id);
        return entry is null ? string.Empty : entry.Path;
    }

    private static LocationNodeEntry BuildEntry(
        SceneAsset asset,
        IReadOnlyDictionary<string, SceneAsset> byId)
    {
        var names = new List<string>();
        // A node is its own ancestor if the rows carry a cycle; stop rather than loop forever. The node still lists,
        // with the path that could be established before the cut.
        var seen = new HashSet<string>(StringComparer.Ordinal) { asset.Id };
        var parentId = asset.ParentAssetId;
        while (!string.IsNullOrWhiteSpace(parentId)
            && byId.TryGetValue(parentId, out var parent)
            && seen.Add(parent.Id))
        {
            names.Add(string.IsNullOrWhiteSpace(parent.Name) ? parent.Id : parent.Name);
            parentId = parent.ParentAssetId;
        }

        names.Reverse();
        var name = string.IsNullOrWhiteSpace(asset.Name) ? asset.Id : asset.Name;
        var parentPath = string.Join(" → ", names);
        var path = names.Count == 0 ? name : $"{parentPath} → {name}";
        // A pre-B-168 location row may carry no kind yet. That is a row with no recorded role, so the neutral Location
        // role is stated explicitly rather than left to a fallback.
        var kind = asset.LocationNodeKind is { } recordedKind ? recordedKind : LocationNodeKind.Location;

        return new LocationNodeEntry(
            Asset: asset,
            Id: asset.Id,
            Name: name,
            Kind: kind,
            ParentId: asset.ParentAssetId,
            AncestorNames: names,
            ParentPath: parentPath,
            Path: path,
            Depth: names.Count);
    }
}

/// <summary>One location node in the tree: what it is, what kind it is, and where it sits.</summary>
public sealed record LocationNodeEntry(
    SceneAsset Asset,
    string Id,
    string Name,
    LocationNodeKind Kind,
    string? ParentId,
    IReadOnlyList<string> AncestorNames,
    string ParentPath,
    string Path,
    int Depth)
{
    public string KindLabel => Kind.ToString();

    /// <summary>Whether the operator's query names this node by its name, path or kind.</summary>
    public bool Matches(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var trimmed = query.Trim();
        return Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || Path.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || KindLabel.Contains(trimmed, StringComparison.OrdinalIgnoreCase);
    }
}
