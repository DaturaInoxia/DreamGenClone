namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>
/// The single place that answers "what does the engine call this catalog entry?".
/// <para>
/// A catalog entry id and the identity the engine references are not always the same string. A
/// <see cref="Payloads.RoleDefinition"/> is stored as <c>role.wife</c> but referenced as <c>wife</c>, because the role's
/// reference is its CEL binding name and a hyphen (as in <c>other-man</c>) would parse as subtraction. A
/// <see cref="Payloads.DimensionDefinition"/> is stored with its owner prefix (<c>agent.affect.arousal</c>) but a seed
/// holds the bare dimension name (<c>affect.arousal</c>). Every other kind happens to have entry id == reference.
/// </para>
/// <para>
/// Any consumer that indexes catalog entries by a key its own input uses - a label projection, a review screen, a
/// resolver - MUST key by this function as well as the entry id. Deriving the key independently is how the genesis
/// review screen ended up unable to resolve roles and dimensions (DRAMA-CFG-001) while every engine test passed.
/// </para>
/// </summary>
public static class DramaCatalogReference
{
    /// <summary>The identity the engine uses for <paramref name="entryId"/> of <paramref name="kind"/>.</summary>
    public static string KeyOf(string kind, string entryId, object payload)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(entryId);
        ArgumentNullException.ThrowIfNull(payload);

        return kind switch
        {
            CatalogKinds.RoleDefinition when payload is Payloads.RoleDefinition role => role.RoleId,
            CatalogKinds.DimensionDefinition when payload is Payloads.DimensionDefinition dimension
                => BareDimensionPath(dimension.Path),
            _ => entryId,
        };
    }

    /// <summary>A dimension's path without its owner prefix (<c>agent.affect.arousal</c> to <c>affect.arousal</c>).</summary>
    public static string BareDimensionPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var separator = path.IndexOf('.', StringComparison.Ordinal);
        return separator > 0 && separator < path.Length - 1 ? path[(separator + 1)..] : path;
    }
}
