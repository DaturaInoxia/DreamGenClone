using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4 (G): the four reasons to transgress (B-193 section 7.1, CONTENT-S2 section 3.5). A reason has an entry condition,
/// an exit condition, the facts that advance it and an hourly drift. Reasons explain a run; they never script it, and the
/// crossing still needs its own check.
/// <para>
/// 2026-11-23: the <c>crossingSupport</c> expression is gone (operator decision). No runtime read it: the crossing
/// propensity is the state-driven resistance gate, not a per-reason decimal. The field was removed from the payload, the
/// model, both validators and the editor, and the four payloads are regenerated without it.
/// </para>
/// </summary>
public static class ReasonDefinitionConverter
{
    private sealed record ReasonSpec(
        string Id,
        string SubjectRole,
        string Description,
        string Entry,
        string Exit,
        IReadOnlyList<ReasonProgress> Progress,
        string DriftPerHour);

    private static readonly IReadOnlyList<ReasonSpec> Specs =
    [
        new("reason.neglect", "wife",
            "She wants attention she is not getting.",
            "agent(self).need.attention >= 6",
            "agent(self).need.attention <= 2",
            [
                new ReasonProgress("husband-neglect-felt", null, "10"),
                new ReasonProgress("exclusion-felt", null, "5"),
                new ReasonProgress("shared-pleasure", null, "-8"),
            ],
            "2"),
        new("reason.revenge", "wife",
            "She wants to get back at a husband who strayed first.",
            "agent(self).affect.jealousy >= 5",
            "agent(self).affect.jealousy <= 2",
            [
                new ReasonProgress("evidence-found", null, "8"),
                new ReasonProgress("loyalty-reaffirmed", null, "-12"),
            ],
            "1"),
        new("reason.curiosity", "wife",
            "She wants to know what it would be like.",
            "agent(self).need.novelty >= 5",
            "agent(self).need.novelty <= 2",
            [
                new ReasonProgress("desire-spoken", null, "6"),
                new ReasonProgress("wife-desire-other", null, "6"),
            ],
            "0"),
        new("reason.connection", "wife",
            "She is lonely, and it is not really about sex.",
            "agent(self).need.intimacy >= 7",
            "agent(self).need.intimacy <= 3",
            [
                new ReasonProgress("husband-neglect-felt", null, "6"),
                new ReasonProgress("shared-pleasure", null, "-10"),
                new ReasonProgress("intimacy-step", null, "4"),
            ],
            "1"),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Reason(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Reason(ReasonSpec spec)
    {
        var payload = new ReasonDefinition(
            SubjectRole: spec.SubjectRole,
            Entry: spec.Entry,
            Exit: spec.Exit,
            Progress: spec.Progress,
            DriftPerHour: spec.DriftPerHour);

        return new ContentPackEntry(
            CatalogKinds.ReasonDefinition,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 7.1 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
