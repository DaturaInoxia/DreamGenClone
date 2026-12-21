namespace DreamGenClone.Application.RolePlay;

using DreamGenClone.Domain.RolePlay;

/// <summary>
/// Persistence for the per-character wardrobe links (B-196). One row per (character template, wardrobe item); the
/// item stays in the shared library, the link is per-character.
/// </summary>
public interface ICharacterWardrobeLinkRepository
{
    /// <summary>The character's links, in <see cref="CharacterWardrobeLink.Ordinal"/> order.</summary>
    Task<IReadOnlyList<CharacterWardrobeLink>> ListForCharacterAsync(
        string characterTemplateId,
        CancellationToken cancellationToken = default);

    /// <summary>Every link that points at one wardrobe item, across characters (the delete guard reads this).</summary>
    Task<IReadOnlyList<CharacterWardrobeLink>> ListForAssetAsync(
        string wardrobeAssetId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds one link. Refuses a duplicate (character, asset) pair, a missing character template and a missing or
    /// non-wardrobe asset — named diagnostics, never a silent dedupe.
    /// </summary>
    Task<CharacterWardrobeLink> AddAsync(
        CharacterWardrobeLink link,
        CancellationToken cancellationToken = default);

    /// <summary>Removes one link by id. Refuses an unknown id.</summary>
    Task RemoveAsync(string linkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Rewrites the character's link order to the given id sequence. Refuses a sequence that is not exactly the
    /// character's current links.
    /// </summary>
    Task ReorderAsync(
        string characterTemplateId,
        IReadOnlyList<string> linkIdsInOrder,
        CancellationToken cancellationToken = default);

    /// <summary>Updates one link's operator-authored context note. Refuses an unknown id.</summary>
    Task<CharacterWardrobeLink> SetContextNoteAsync(
        string linkId,
        string? contextNote,
        CancellationToken cancellationToken = default);
}
