using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-7 (G): the genesis contradiction rules (CONTENT-S2 section 3.16). A contradiction names a start that is internally
/// tense and offers the operator resolutions. It is a SOFT BLOCK, not a warning: <c>GenesisValidator.ValidateGenesisRules</c>
/// (GEN-008) evaluates the predicate and throws unless the operator has resolved it, so a party start that contradicts
/// itself cannot quietly proceed. Contradiction predicates may use <c>cast.role(...)</c>, which the CEL type checker
/// permits only in contradiction and requirement rules.
/// </summary>
public static class GenesisContradictionConverter
{
    private sealed record ContradictionSpec(
        string Id,
        string Predicate,
        string Message,
        IReadOnlyList<string> Resolutions);

    private static readonly IReadOnlyList<ContradictionSpec> Specs =
    [
        new("contradiction.neglected-marriage-with-caring-husband",
            "agent(cast.role('husband')).disposition.attentiveness >= 95 and couple(cast.role('wife'), cast.role('husband')).intimacy.satisfaction(cast.role('wife')) <= 5",
            "The marriage reads as neglected while the husband is highly attentive; those pull against each other.",
            [
                "Keep it - people are contradictory, and this is the interesting version.",
                "Raise the marriage satisfaction so the neglect is about something else.",
                "Lower the husband's attentiveness so the neglect is earned.",
            ]),
        new("contradiction.guarded-wife-with-pushy-other-man",
            "agent(cast.role('wife')).disposition.boundaryFirmness >= 95 and agent(cast.role('other')).drive.pursuit >= 95",
            "Her boundaries are firm and his pursuit is relentless; expect friction before anything else.",
            [
                "Keep it - the friction is the story.",
                "Lower his pursuit so he is an opportunist rather than a pursuer.",
                "Lower her boundary firmness so the friction is smaller.",
            ]),
        new("contradiction.guilty-wife-with-high-libido",
            "agent(cast.role('wife')).disposition.guiltProneness >= 95 and agent(cast.role('wife')).sex.libido >= 90",
            "High guilt-proneness and high libido means any step forward costs her something.",
            [
                "Keep it - the cost is the engine of the story.",
                "Lower her guilt-proneness so the cost is smaller.",
                "Lower her libido so she is not driven toward what she would regret.",
            ]),
        new("contradiction.cold-war-with-a-compersive-husband",
            "dyad(cast.role('wife'), cast.role('husband')).resentment >= 95 and agent(cast.role('husband')).disposition.compersion >= 95",
            "The couple is in a cold war while the husband is highly compersive; the resentment and the generosity do not fit.",
            [
                "Keep it - generosity under resentment is a real dynamic.",
                "Lower the couple's resentment so the generosity has room.",
                "Lower the husband's compersion so the cold war is consistent.",
            ]),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Rule(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Rule(ContradictionSpec spec)
    {
        var payload = new GenesisRule(
            RuleKind: GenesisRuleKind.Contradiction,
            Target: null,
            Value: null,
            Predicate: spec.Predicate,
            Code: "GEN-W01",
            Message: spec.Message,
            Resolutions: spec.Resolutions);

        return new ContentPackEntry(
            CatalogKinds.GenesisRule,
            spec.Id,
            "Global",
            spec.Id,
            spec.Message,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.16 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
