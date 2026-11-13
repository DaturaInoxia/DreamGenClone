using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// What the Location stage's create-from-moment chooser offers the operator. Nothing here writes anything: choosing a
/// mode only decides which question the panel asks, and the operator's own confirmation is what creates a container.
/// </summary>
public enum SceneMomentLocationCreationKind
{
    /// <summary>Open a location that already exists in the Asset Manager tree. Creates nothing.</summary>
    UseExisting = 1,

    /// <summary>Add a new <see cref="LocationNodeKind.Location"/> node at a chosen parent (the world by default).</summary>
    AddLocation = 2,

    /// <summary>Add a new <see cref="LocationNodeKind.SubSpace"/> node inside a chosen existing node.</summary>
    AddSubLocation = 3
}

/// <summary>
/// The values the chooser opens on, derived from what the moment and the Asset Manager tree already say. They are
/// PRE-FILLED defaults the operator edits; deliberately not a creation: clicking "Create location from this moment"
/// must not add a container, because the operator may want an existing node instead (reported 2026-11-07).
/// </summary>
public sealed record SceneMomentLocationCreationDefaults(
    SceneMomentLocationCreationKind Kind,
    string? ExistingLocationId,
    string? ParentId,
    string Name,
    string Description)
{
    /// <summary>
    /// Derives the chooser's opening state:
    /// <list type="bullet">
    /// <item>a matched location with a container → <see cref="SceneMomentLocationCreationKind.AddSubLocation"/> under
    /// it, named from the spot suffix when the moment carries one (the place is a room/spot inside the match);</item>
    /// <item>anything else → <see cref="SceneMomentLocationCreationKind.AddLocation"/> under the scenario's world
    /// container, named from the scenario location when the name matched but no container exists, otherwise from the
    /// moment's own place string.</item>
    /// </list>
    /// A default parent or name may be absent (no world mapping, no derivable name); the operator completes it and the
    /// rules below refuse a confirmation that lacks them.
    /// </summary>
    public static SceneMomentLocationCreationDefaults Derive(
        SceneMomentLocationSuggestion? suggestion,
        SceneMomentLocationChain? chain,
        string? momentLocation,
        string? seedDescription)
    {
        var matchedContainerId = !string.IsNullOrWhiteSpace(suggestion?.Container?.Id)
            ? suggestion!.Container!.Id
            : chain?.LocationContainer?.Id;
        var description = seedDescription is null ? string.Empty : seedDescription;

        if (!string.IsNullOrWhiteSpace(matchedContainerId))
        {
            var spot = suggestion?.SpotSuggestion;
            var subLocationName = spot is null ? string.Empty : spot.Trim();
            return new SceneMomentLocationCreationDefaults(
                SceneMomentLocationCreationKind.AddSubLocation,
                ExistingLocationId: matchedContainerId,
                ParentId: matchedContainerId,
                Name: subLocationName,
                Description: description);
        }

        return new SceneMomentLocationCreationDefaults(
            SceneMomentLocationCreationKind.AddLocation,
            ExistingLocationId: null,
            ParentId: chain?.WorldContainer.Id,
            Name: DeriveAddLocationName(suggestion, momentLocation),
            Description: description);
    }

    /// <summary>
    /// The name a NEW location (not a sub-space) starts with: the scenario location's name when the resolver matched
    /// one, otherwise the last segment of the moment's composite place string. Empty is a real answer — the operator
    /// names the place, and the rules refuse an unnamed confirmation rather than inventing a label.
    /// </summary>
    public static string DeriveAddLocationName(SceneMomentLocationSuggestion? suggestion, string? momentLocation)
    {
        var scenarioName = suggestion?.Location?.Name?.Trim();
        if (!string.IsNullOrWhiteSpace(scenarioName))
        {
            return scenarioName;
        }

        var place = momentLocation?.Trim();
        if (string.IsNullOrWhiteSpace(place))
        {
            return string.Empty;
        }

        // The frozen place string is composite ("World → Location → …"); the node's own name is the final segment, not
        // the whole trail, which would make every new location carry its world in its name.
        var lastSegment = place
            .Split('→', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .LastOrDefault();
        return string.IsNullOrWhiteSpace(lastSegment) ? place : lastSegment.Trim();
    }
}

/// <summary>
/// The rules a confirmation must satisfy. Kept separate from the page so "what may be created" is provable without a
/// rendered component — and so the create button, the create action and the service all ask the same question.
/// </summary>
public static class SceneMomentLocationCreationRules
{
    /// <summary>The node kind a newly created node plays. <see cref="SceneMomentLocationCreationKind.UseExisting"/>
    /// creates nothing, so asking for a kind is a caller defect rather than a default.</summary>
    public static LocationNodeKind NodeKindFor(SceneMomentLocationCreationKind kind) => kind switch
    {
        SceneMomentLocationCreationKind.AddLocation => LocationNodeKind.Location,
        SceneMomentLocationCreationKind.AddSubLocation => LocationNodeKind.SubSpace,
        _ => throw new InvalidOperationException(
            $"Choosing '{kind}' creates no node, so it has no location-node kind. Only the add modes create a container.")
    };

    /// <summary>Whether confirming this mode writes a new container, as opposed to opening an existing one.</summary>
    public static bool CreatesContainer(SceneMomentLocationCreationKind kind) => kind
        is SceneMomentLocationCreationKind.AddLocation
        or SceneMomentLocationCreationKind.AddSubLocation;

    /// <summary>
    /// Why this confirmation cannot proceed, or null when it can. A missing value is named explicitly (no silent
    /// substitution): an existing choice needs an id, and a new node needs both a name and a parent to sit under.
    /// </summary>
    public static string? Validate(
        SceneMomentLocationCreationKind kind,
        string? existingLocationId,
        string? parentId,
        string? name)
    {
        if (kind == SceneMomentLocationCreationKind.UseExisting)
        {
            return string.IsNullOrWhiteSpace(existingLocationId)
                ? "Choose the existing location to open — nothing is created from this moment until a location is picked."
                : null;
        }

        var noun = kind == SceneMomentLocationCreationKind.AddSubLocation ? "sub-location" : "location";
        if (string.IsNullOrWhiteSpace(name))
        {
            return $"Name the new {noun} before creating it. A location image has to be told apart from every other view.";
        }

        return string.IsNullOrWhiteSpace(parentId)
            ? $"Choose the location the new {noun} sits inside. A location cannot be created without a place in the tree."
            : null;
    }
}
