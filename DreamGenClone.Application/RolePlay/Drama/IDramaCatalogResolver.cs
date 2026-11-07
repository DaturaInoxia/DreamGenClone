using DreamGenClone.Domain.RolePlay.Drama;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>B-170 DATA-MODEL 2.1: which scope supplied a resolved catalog entry.</summary>
public enum DramaCatalogSource
{
    Global,
    Scenario,
}

/// <summary>A winning catalog entry plus the scope that supplied it (scope inheritance, A-20).</summary>
public sealed record ResolvedDramaCatalogEntry(DramaCatalogEntry Entry, DramaCatalogSource Source);

/// <summary>
/// B-170 DATA-MODEL section 2.1 (scope inheritance, A-20): resolves one <c>(kind, entryId)</c> for a scenario. A
/// <c>Scenario:&lt;scenarioId&gt;</c> entry overrides the <c>Global</c> entry with the same <c>(kind, entryId)</c>.
/// The winning entry and its source are returned; the resolver also emits <c>DramaConfigResolved</c> (DATA-MODEL
/// section 13). Missing in both scopes throws <see cref="DramaConfigurationException"/> (<c>DRAMA-CFG-001</c>).
/// Implemented by <c>DramaCatalogResolver</c> in the Web layer.
/// </summary>
public interface IDramaCatalogResolver
{
    /// <summary>
    /// Returns the winning Active entry for <c>(kind, entryId)</c> plus its source. The scenario-scoped entry wins
    /// when present; otherwise the Global entry wins. Throws <c>DRAMA-CFG-001</c> when neither scope has the entry.
    /// </summary>
    Task<ResolvedDramaCatalogEntry> ResolveAsync(
        string kind,
        string entryId,
        string scenarioId,
        CancellationToken cancellationToken = default);
}
