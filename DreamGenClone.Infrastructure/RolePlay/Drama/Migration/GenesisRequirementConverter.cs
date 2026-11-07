using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-7 (G): the genesis requirement rules (CONTENT-S2 section 3.16). A requirement states a condition the seed must
/// satisfy; <c>GenesisValidator.ValidateGenesisRules</c> (GEN-008) evaluates it and throws when it fails, so these are
/// hard blocks with operator resolutions. They guard the two properties a playable Party start cannot do without: a wife
/// who could ever be receptive, and an other man who would ever pursue.
/// </summary>
public static class GenesisRequirementConverter
{
    private sealed record RequirementSpec(
        string Id,
        string Predicate,
        string Message,
        IReadOnlyList<string> Resolutions);

    private static readonly IReadOnlyList<RequirementSpec> Specs =
    [
        new("requirement.wife-can-be-receptive",
            "agent(cast.role('wife')).disposition.receptivity > 0",
            "The wife is so unreceptive that no approach could ever land; the session would have nothing to play.",
            [
                "Raise her receptivity.",
                "Re-roll her personality preset.",
                "Choose a different wife character.",
            ]),
        new("requirement.other-man-pursues-at-all",
            "agent(cast.role('other')).drive.pursuit >= 10",
            "The other man has no pursuit drive at all, so he would never make an opening.",
            [
                "Raise his pursuit drive.",
                "Re-roll his personality preset.",
                "Choose a different other man.",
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

    private static ContentPackEntry Rule(RequirementSpec spec)
    {
        var payload = new GenesisRule(
            RuleKind: GenesisRuleKind.Requirement,
            Target: null,
            Value: null,
            Predicate: spec.Predicate,
            Code: "GEN-W02",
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
