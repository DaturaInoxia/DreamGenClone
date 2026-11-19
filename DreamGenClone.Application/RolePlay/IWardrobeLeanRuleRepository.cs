namespace DreamGenClone.Application.RolePlay;

using DreamGenClone.Domain.RolePlay;

/// <summary>
/// Persistence for the stat-driven wardrobe lean rules (B-196 D11). Role-scoped, UI-editable configuration — never a
/// hardcoded stat→garment mapping.
/// </summary>
public interface IWardrobeLeanRuleRepository
{
    /// <summary>Every rule, in <see cref="WardrobeLeanRule.SortOrder"/> order.</summary>
    Task<IReadOnlyList<WardrobeLeanRule>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds one rule. Refuses an unknown stat name, an out-of-range threshold, an unknown hint bit and a comparison
    /// value that is not defined — named diagnostics, never a silently ignored row.
    /// </summary>
    Task<WardrobeLeanRule> AddAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default);

    /// <summary>Updates one rule's editable fields. Refuses an unknown id or an invalid field value.</summary>
    Task<WardrobeLeanRule> UpdateAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default);

    /// <summary>Removes one rule by id. Refuses an unknown id.</summary>
    Task RemoveAsync(string ruleId, CancellationToken cancellationToken = default);

    /// <summary>Rewrites every rule's order to the given id sequence. Refuses a sequence that is not exactly the current rules.</summary>
    Task ReorderAsync(IReadOnlyList<string> ruleIdsInOrder, CancellationToken cancellationToken = default);

    /// <summary>
    /// Seeds the operator-confirmed starting rules exactly once (a marker row records that seeding happened, so a
    /// later run never overwrites operator edits). Returns the rules after seeding.
    /// </summary>
    Task<IReadOnlyList<WardrobeLeanRule>> EnsureSeededAsync(CancellationToken cancellationToken = default);
}
