using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// The stat-driven wardrobe lean rule operations (B-196 D11). A thin layer over the repository: the validation owner
/// is <see cref="WardrobeLeanRuleRepository.Validate"/> (one owner, two surfaces — this UI and the repository refuse
/// with the same message), and this service adds the seed-once guarantee the first open of the editor relies on.
/// </summary>
public interface IWardrobeLeanRuleService
{
    /// <summary>Every rule in order, seeding the operator-confirmed starting rules on first use.</summary>
    Task<IReadOnlyList<WardrobeLeanRule>> ListAsync(CancellationToken cancellationToken = default);

    Task<WardrobeLeanRule> AddAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default);

    Task<WardrobeLeanRule> UpdateAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default);

    Task RemoveAsync(string ruleId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WardrobeLeanRule>> ReorderAsync(
        IReadOnlyList<string> ruleIdsInOrder,
        CancellationToken cancellationToken = default);
}

public sealed class WardrobeLeanRuleService : IWardrobeLeanRuleService
{
    private readonly IWardrobeLeanRuleRepository _rules;

    public WardrobeLeanRuleService(IWardrobeLeanRuleRepository rules)
    {
        _rules = rules;
    }

    public Task<IReadOnlyList<WardrobeLeanRule>> ListAsync(CancellationToken cancellationToken = default) =>
        _rules.EnsureSeededAsync(cancellationToken);

    public Task<WardrobeLeanRule> AddAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default) =>
        _rules.AddAsync(rule, cancellationToken);

    public Task<WardrobeLeanRule> UpdateAsync(WardrobeLeanRule rule, CancellationToken cancellationToken = default) =>
        _rules.UpdateAsync(rule, cancellationToken);

    public Task RemoveAsync(string ruleId, CancellationToken cancellationToken = default) =>
        _rules.RemoveAsync(ruleId, cancellationToken);

    public async Task<IReadOnlyList<WardrobeLeanRule>> ReorderAsync(
        IReadOnlyList<string> ruleIdsInOrder,
        CancellationToken cancellationToken = default)
    {
        await _rules.ReorderAsync(ruleIdsInOrder, cancellationToken);
        return await _rules.ListAsync(cancellationToken);
    }
}
