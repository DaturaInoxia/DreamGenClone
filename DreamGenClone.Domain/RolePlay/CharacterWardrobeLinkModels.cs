namespace DreamGenClone.Domain.RolePlay;

/// <summary>
/// One character's link to a wardrobe item (B-196). The item stays in the SHARED library (B-134's decision stands);
/// the link is per-character — the relation B-134 deliberately left out, and the same reference-not-own shape the
/// scenario's location links use (B-168 D8).
/// </summary>
/// <remarks>
/// Keyed by the character TEMPLATE id — the identity key every character-scoped surface already resolves through
/// <c>ICharacterIdentityOwnerResolver</c> (B-127), so one maintenance point per character across scenarios. No
/// versioning, no approval flow: a simple link with an optional operator-authored context note.
/// </remarks>
public sealed class CharacterWardrobeLink
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>The character template that owns this link (the identity key, not a scenario character id).</summary>
    public string CharacterTemplateId { get; set; } = string.Empty;

    /// <summary>The linked wardrobe item (<c>SceneAsset.Id</c>, Type = Wardrobe).</summary>
    public string WardrobeAssetId { get; set; } = string.Empty;

    /// <summary>Manual order in the character's wardrobe list. The RP prompt and the Studio pre-fill read this order.</summary>
    public int Ordinal { get; set; }

    /// <summary>
    /// Optional operator-authored context the RP prompt may quote — "her usual around the trailer". Empty = no note.
    /// </summary>
    public string? ContextNote { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
