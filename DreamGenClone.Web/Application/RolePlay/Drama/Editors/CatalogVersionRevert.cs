using DreamGenClone.Application.RolePlay.Drama;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-49: restores one historical payload as a <em>new</em> catalog version. A version is never mutated and
/// never deleted: the historical row is left exactly as it is, the editor validates the old payload against the current
/// schema, and <see cref="DramaEditorModel.SaveAsync"/> writes <c>current.Version + 1</c> through
/// <see cref="IDramaCatalogStore.EditAsync"/> (origin <c>Operator</c>, status <c>Active</c>, recomputed hash).
/// </summary>
public static class CatalogVersionRevert
{
    /// <summary>
    /// Writes <paramref name="version"/>'s payload as the next version of the same <c>(kind, entryId, scope)</c>. The
    /// returned entry is the new version; <paramref name="version"/> and every other row stay untouched.
    /// </summary>
    public static async Task<DramaCatalogEntry> RevertAsync(
        IDramaCatalogStore store,
        DramaCatalogEntry version,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(version);

        var descriptor = DramaKindDescriptors.Get(version.Kind);
        var model = DramaEditorModel.ForExisting(descriptor, version);
        return await model.SaveAsync(store, cancellationToken);
    }
}
