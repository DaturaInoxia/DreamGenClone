using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.ImageStep;

/// <summary>
/// The seed for one character's WARDROBE slot from that character's LINKED wardrobe items (B-196 §5.1): the same
/// auto-pick that breaks the "generate, read what she wears, then pick the garment, then generate again" loop the
/// location backdrop seed broke for places. The reference comes from the character's linked item through
/// <see cref="ICharacterWardrobeReadinessResolver"/>, so the bound image is an approved garment the character is
/// known to wear.
/// </summary>
/// <remarks>
/// Nothing is invented. An item with no approved image produces a NOTICE and no binding — the operator approves one
/// on the Wardrobe tab. A blueprint that declares no wardrobe slot for the actor is refused by name, so the caller
/// can surface the reason instead of a silently dropped reference. Pre-fill is a convenience the operator can always
/// change or clear: it is never a lock.
/// </remarks>
public static class WardrobeSlotPrefill
{
    public static ReferenceApplicationSelection For(
        ImageStepBlueprint blueprint,
        ImageStepActor actor,
        CharacterWardrobeReadinessItem item)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(item);

        if (!HasWardrobeSlot(blueprint, actor.ActorKey))
        {
            throw new InvalidOperationException(
                $"This step declares no Wardrobe slot for '{actor.DisplayName}', so a linked garment cannot be "
                + "pre-filled. Add the slot to the blueprint the factory builds for this surface, or leave the "
                + "wardrobe as text-only.");
        }

        var image = item.ApprovedImages[0];
        return new ReferenceApplicationSelection
        {
            ElementKey = ReferenceStrategyCatalogue.ElementKeyForSlot(ImageStepSlotKind.Wardrobe),
            SemanticRole = "wardrobe continuity",
            Kind = ImageStepSlotKind.Wardrobe.ToString(),
            ActorKey = actor.ActorKey,
            Source = ImageStepReferenceSourceKind.ApprovedSceneAsset.ToString(),
            Strategy = ReferenceStrategyCatalogue.NativeMultiReference,
            SceneAssetId = item.Asset.Id,
            SceneAssetImageId = image.Id,
            SceneAssetVersion = image.ProductionVersion,
            SceneAssetSha256 = image.Sha256,
            ReferenceLabel = string.IsNullOrWhiteSpace(image.DisplayName) ? item.Asset.Name : image.DisplayName,
            Ordinal = 1
        };
    }

    private static bool HasWardrobeSlot(ImageStepBlueprint blueprint, string actorKey) =>
        blueprint.Slots.Any(slot => slot.SlotKind == ImageStepSlotKind.Wardrobe
            && string.Equals(slot.ActorKey, actorKey, StringComparison.Ordinal));
}
