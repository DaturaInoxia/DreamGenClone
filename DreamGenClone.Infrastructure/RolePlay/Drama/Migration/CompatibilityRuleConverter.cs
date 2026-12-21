using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4 (G): the S2 compatibility ("click") rules of B-193 section 6. Each applies to an ordered pair (a, b) and adds to
/// the pair's start values. The section's rules 3-6 count the intersection of two tag sets (desires, fantasies, hard
/// limits, attraction tags), which the S2 CEL has no set operation for, and rule 12 draws from the <c>genesis.click</c>
/// stream, which is engine-side seeding rather than a rule expression. Only the expressible rules are authored here.
/// </summary>
public static class CompatibilityRuleConverter
{
    private sealed record RuleSpec(string Id, string Description, string Applies, IReadOnlyList<CompatibilityEffect> Effects);

    private static readonly IReadOnlyList<RuleSpec> Specs =
    [
        new("click.1", "Her attention need meets his attentiveness.",
            "agent(a).need.attention > 0 and agent(b).disposition.attentiveness > 0",
            [
                new CompatibilityEffect(
                    "attraction",
                    "(agent(a).need.attention * agent(b).disposition.attentiveness) / 500"),
            ]),
        new("click.2", "Her validation need meets his warmth and confidence.",
            "agent(a).need.validation > 0 and agent(b).disposition.warmth > 0",
            [
                new CompatibilityEffect(
                    "attraction",
                    "(agent(a).need.validation + agent(b).disposition.warmth + agent(b).affect.confidence) / 15"),
            ]),
        new("click.8", "A guarded woman meets a pushy man.",
            "agent(a).disposition.boundaryFirmness >= 60 and agent(b).drive.pursuit >= 60",
            [
                new CompatibilityEffect(
                    "resentment",
                    "(agent(a).disposition.boundaryFirmness + agent(b).drive.pursuit) / 40"),
            ]),
        new("click.9", "A guarded woman meets a patient man.",
            "agent(a).disposition.boundaryFirmness >= 60 and agent(b).drive.pursuit <= 40",
            [
                new CompatibilityEffect(
                    "trust",
                    "(agent(a).disposition.boundaryFirmness + (100 - agent(b).drive.pursuit) + agent(b).disposition.warmth) / 15"),
            ]),
        new("click.10", "Nurture meets vulnerability.",
            "agent(a).disposition.warmth >= 50 and agent(b).need.validation >= 50",
            [
                new CompatibilityEffect(
                    "closeness",
                    "(agent(a).disposition.warmth + agent(b).need.validation) / 20"),
            ]),
        new("click.11", "Libido match.",
            "agent(a).sex.libido >= 0 and agent(b).sex.libido >= 0",
            [
                new CompatibilityEffect(
                    "attraction",
                    "(100 - abs(agent(a).sex.libido - agent(b).sex.libido)) / 10"),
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

    private static ContentPackEntry Rule(RuleSpec spec)
    {
        var payload = new CompatibilityRule(spec.Applies, spec.Effects);

        return new ContentPackEntry(
            CatalogKinds.CompatibilityRule,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 6 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
