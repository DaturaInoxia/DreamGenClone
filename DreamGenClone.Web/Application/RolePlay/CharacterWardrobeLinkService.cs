using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// The per-character wardrobe link operations (B-196). The ONE place that turns an owner id — a character template id,
/// a scenario character id or a character asset id, whichever namespace the caller holds — into that character's
/// wardrobe links, through the single identity-owner resolution path (B-127). No caller resolves the template itself.
/// </summary>
public interface ICharacterWardrobeLinkService
{
    /// <summary>The character's links in order, plus the template id and display name they resolved to.</summary>
    Task<CharacterWardrobeLinkSet> ListForOwnerAsync(string ownerId, CancellationToken cancellationToken = default);

    /// <summary>Links one wardrobe item to the character (appended last).</summary>
    Task<CharacterWardrobeLinkSet> AddLinkAsync(string ownerId, string wardrobeAssetId, CancellationToken cancellationToken = default);

    /// <summary>Removes one of the character's links. Refuses a link that belongs to a different character.</summary>
    Task<CharacterWardrobeLinkSet> RemoveLinkAsync(string ownerId, string linkId, CancellationToken cancellationToken = default);

    /// <summary>Rewrites the character's link order.</summary>
    Task<CharacterWardrobeLinkSet> ReorderAsync(string ownerId, IReadOnlyList<string> linkIdsInOrder, CancellationToken cancellationToken = default);

    /// <summary>Sets one of the character's links' context note.</summary>
    Task<CharacterWardrobeLinkSet> SetContextNoteAsync(string ownerId, string linkId, string? contextNote, CancellationToken cancellationToken = default);
}

/// <summary>The character's links, the template id they resolved to, and the name the UI shows for that character.</summary>
public sealed record CharacterWardrobeLinkSet(
    string CharacterTemplateId,
    string OwnerDisplayName,
    IReadOnlyList<CharacterWardrobeLink> Links);

public sealed class CharacterWardrobeLinkService : ICharacterWardrobeLinkService
{
    private readonly ICharacterIdentityOwnerResolver _ownerResolver;
    private readonly ICharacterWardrobeLinkRepository _links;

    public CharacterWardrobeLinkService(
        ICharacterIdentityOwnerResolver ownerResolver,
        ICharacterWardrobeLinkRepository links)
    {
        _ownerResolver = ownerResolver;
        _links = links;
    }

    public async Task<CharacterWardrobeLinkSet> ListForOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var owner = await RequireOwnerAsync(ownerId, cancellationToken);
        return await LoadAsync(owner, cancellationToken);
    }

    public async Task<CharacterWardrobeLinkSet> AddLinkAsync(
        string ownerId,
        string wardrobeAssetId,
        CancellationToken cancellationToken = default)
    {
        var owner = await RequireOwnerAsync(ownerId, cancellationToken);
        await _links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = owner.TemplateId,
            WardrobeAssetId = wardrobeAssetId
        }, cancellationToken);
        return await LoadAsync(owner, cancellationToken);
    }

    public async Task<CharacterWardrobeLinkSet> RemoveLinkAsync(
        string ownerId,
        string linkId,
        CancellationToken cancellationToken = default)
    {
        var owner = await RequireOwnerAsync(ownerId, cancellationToken);
        await RequireOwnedLinkAsync(owner.TemplateId, linkId, cancellationToken);
        await _links.RemoveAsync(linkId, cancellationToken);
        return await LoadAsync(owner, cancellationToken);
    }

    public async Task<CharacterWardrobeLinkSet> ReorderAsync(
        string ownerId,
        IReadOnlyList<string> linkIdsInOrder,
        CancellationToken cancellationToken = default)
    {
        var owner = await RequireOwnerAsync(ownerId, cancellationToken);
        await _links.ReorderAsync(owner.TemplateId, linkIdsInOrder, cancellationToken);
        return await LoadAsync(owner, cancellationToken);
    }

    public async Task<CharacterWardrobeLinkSet> SetContextNoteAsync(
        string ownerId,
        string linkId,
        string? contextNote,
        CancellationToken cancellationToken = default)
    {
        var owner = await RequireOwnerAsync(ownerId, cancellationToken);
        await RequireOwnedLinkAsync(owner.TemplateId, linkId, cancellationToken);
        await _links.SetContextNoteAsync(linkId, contextNote, cancellationToken);
        return await LoadAsync(owner, cancellationToken);
    }

    private async Task<CharacterIdentityOwner> RequireOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new InvalidOperationException("A character owner id is required to resolve wardrobe links.");
        return await _ownerResolver.ResolveAsync(ownerId, cancellationToken);
    }

    private async Task<CharacterWardrobeLinkSet> LoadAsync(
        CharacterIdentityOwner owner,
        CancellationToken cancellationToken)
    {
        var links = await _links.ListForCharacterAsync(owner.TemplateId, cancellationToken);
        return new CharacterWardrobeLinkSet(
            owner.TemplateId,
            owner.IsInstance ? owner.InstanceName : owner.TemplateName,
            links);
    }

    private async Task RequireOwnedLinkAsync(
        string templateId,
        string linkId,
        CancellationToken cancellationToken)
    {
        var links = await _links.ListForCharacterAsync(templateId, cancellationToken);
        if (!links.Any(link => string.Equals(link.Id, linkId.Trim(), StringComparison.Ordinal)))
            throw new InvalidOperationException(
                $"Wardrobe link '{linkId.Trim()}' does not belong to character template '{templateId}'.");
    }
}
