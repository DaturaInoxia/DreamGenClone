using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// One linked wardrobe item a character can contribute to a render: the link, the item, and the item's APPROVED
/// images (the usability state every reference binding requires). An item with no approved image is still listed —
/// the caller reports it rather than binding nothing silently.
/// </summary>
public sealed record CharacterWardrobeReadinessItem(
    CharacterWardrobeLink Link,
    SceneAsset Asset,
    IReadOnlyList<SceneAssetImage> ApprovedImages)
{
    /// <summary>True when the item has at least one approved image a reference slot can bind.</summary>
    public bool IsBindable => ApprovedImages.Count > 0;
}

/// <summary>
/// The ONE resolution of a character's linked wardrobe items to bindable reference data (B-196 §5): owner id →
/// identity owner (B-127) → links in order → each item's approved images. Consumed by the Studio's wardrobe pre-fill
/// and by the beat catalogue's wardrobe reference, so both read the same links the same way and no second resolution
/// path exists.
/// </summary>
public interface ICharacterWardrobeReadinessResolver
{
    /// <summary>
    /// The character's linked items in link order, each with its approved images. A linked asset that is missing or
    /// not a wardrobe item is a named failure, never a silent skip — a broken link is a data fault.
    /// </summary>
    Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveForOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The same resolution, or null when the OWNER cannot be resolved to an identity at all (no template, no link
    /// row) — the documented "no identity, no wardrobe" state, not a failure. A resolvable owner with a BROKEN link
    /// still fails by name: this method only tolerates the absence of an identity, never a broken one.
    /// </summary>
    Task<IReadOnlyList<CharacterWardrobeReadinessItem>?> TryResolveForOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default);
}

public sealed class CharacterWardrobeReadinessResolver : ICharacterWardrobeReadinessResolver
{
    private readonly ICharacterIdentityOwnerResolver _ownerResolver;
    private readonly ICharacterWardrobeLinkRepository _links;
    private readonly ISceneAssetRepository _assets;

    public CharacterWardrobeReadinessResolver(
        ICharacterIdentityOwnerResolver ownerResolver,
        ICharacterWardrobeLinkRepository links,
        ISceneAssetRepository assets)
    {
        _ownerResolver = ownerResolver;
        _links = links;
        _assets = assets;
    }

    public async Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveForOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new InvalidOperationException("A character owner id is required to resolve wardrobe readiness.");

        var owner = await _ownerResolver.ResolveAsync(ownerId, cancellationToken);
        return await ResolveLinksAsync(owner.TemplateId, cancellationToken);
    }

    public async Task<IReadOnlyList<CharacterWardrobeReadinessItem>?> TryResolveForOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new InvalidOperationException("A character owner id is required to resolve wardrobe readiness.");

        var kind = await _ownerResolver.IdentifyAsync(ownerId, cancellationToken);
        if (kind is null)
        {
            // The character has no identity owner (no template, no link row): no wardrobe to resolve. Documented
            // absence, not a failure — the same treatment the canonical-appearance resolution gives a character
            // with no body card.
            return null;
        }

        var owner = await _ownerResolver.ResolveAsync(ownerId, cancellationToken);
        return await ResolveLinksAsync(owner.TemplateId, cancellationToken);
    }

    private async Task<IReadOnlyList<CharacterWardrobeReadinessItem>> ResolveLinksAsync(
        string templateId,
        CancellationToken cancellationToken)
    {
        var links = await _links.ListForCharacterAsync(templateId, cancellationToken);

        var results = new List<CharacterWardrobeReadinessItem>(links.Count);
        foreach (var link in links)
        {
            var asset = await _assets.GetAsync(link.WardrobeAssetId, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Wardrobe link '{link.Id}' points at scene asset '{link.WardrobeAssetId}', which does not exist. "
                    + "Unlink it from the character's Wardrobe tab, then link the item again.");
            if (asset.Type != SceneAssetType.Wardrobe)
                throw new InvalidOperationException(
                    $"Wardrobe link '{link.Id}' points at scene asset '{link.WardrobeAssetId}', which is a "
                    + $"{asset.Type}, not a wardrobe item. Unlink it from the character's Wardrobe tab.");

            var approvedImages = (await _assets.ListImagesAsync(asset.Id, cancellationToken))
                .Where(image => image.Status == SceneAssetStatus.Complete
                    && image.ProductionApprovalStatus == SceneAssetProductionApprovalStatus.Approved
                    && image.ProductionVersion is not null
                    && !string.IsNullOrWhiteSpace(image.Sha256))
                .OrderByDescending(image => image.ProductionVersion)
                .ThenBy(image => image.CreatedUtc)
                .ToList();
            results.Add(new CharacterWardrobeReadinessItem(link, asset, approvedImages));
        }

        return results;
    }
}
