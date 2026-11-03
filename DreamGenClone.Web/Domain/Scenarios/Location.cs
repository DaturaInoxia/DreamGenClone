namespace DreamGenClone.Web.Domain.Scenarios;

using System.Text.Json.Serialization;

/// <summary>
/// A scenario's reference to a location node (B-168).
///
/// <para>
/// The scenario no longer OWNS the location text: the node (a <c>SceneAsset</c> of type Location) carries the
/// canonical narrative, image prompt, views, sub-spaces and path hints. What stays here is the per-scenario nudge —
/// an optional <see cref="NarrativeOverride"/> — and the id that ties the moment→location link together.
/// </para>
/// </summary>
public class Location
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The scenario's display name for the place. Still the lookup key the moment-location resolver prefix-matches,
    /// so renaming it changes resolution — the NODE ID is the durable relation, not this.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Reference to the location node (<c>SceneAsset.Id</c>) this scenario location points at (B-168).
    /// Null on a payload written before this existed; the next save links it.
    /// </summary>
    public string? LocationNodeId { get; set; }

    /// <summary>
    /// Per-scenario narrative override. Empty = use the node's own <c>NarrativeDescription</c>.
    /// </summary>
    /// <remarks>
    /// Aliased onto <see cref="Description"/> rather than stored twice: the old inline description IS the override,
    /// so a payload written before B-168 reads straight into it and every existing caller keeps compiling.
    /// </remarks>
    [JsonIgnore]
    public string? NarrativeOverride
    {
        get => Description;
        set => Description = value;
    }

    /// <summary>
    /// Kept on the wire under the legacy key <c>Description</c> so pre-B-168 payloads still deserialize. It is the
    /// per-scenario narrative override; the location node owns the canonical text.
    /// </summary>
    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    /// <summary>
    /// Legacy template reference (retired by B-168). Retained so an old payload reads without losing the value;
    /// nothing resolves it any more.
    /// </summary>
    public string? TemplateId { get; set; }
}
