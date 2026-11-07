using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the <c>DriftRule</c> set (CONTENT-S2 section 3.6). Unmet needs grow, arousal / tension / guilt /
/// intoxication decay, attraction and closeness grow through contact, and the couple's satisfaction drifts with
/// frequency. Each rule applies at most once per elapsed clock hour (the world advancer's drift pass). The values are
/// pure (no database read), so the converter is deterministic.
/// </summary>
public static class DriftRuleConverter
{
    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();
        return Convert();
    }

    /// <summary>The deterministic entry set (exposed for the tests that assert the values directly).</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Rule("drift.need.attention", DriftOwner.Agent, "An unmet need for attention grows while she is not noticed.",
                "add(agent(self).need.attention, 2)"),
            Rule("drift.need.intimacy", DriftOwner.Agent, "An unmet need for closeness grows while she is alone in a room of people.",
                "add(agent(self).need.intimacy, 1)"),
            Rule("drift.affect.arousal", DriftOwner.Agent, "Arousal fades when nothing sustains it.",
                "add(agent(self).affect.arousal, -2)"),
            Rule("drift.affect.tension", DriftOwner.Agent, "Tension eases when nothing sustains it.",
                "add(agent(self).affect.tension, -2)"),
            Rule("drift.affect.guilt", DriftOwner.Agent, "Guilt fades slowly unless something reinforces it.",
                "add(agent(self).affect.guilt, -0.5)"),
            Rule("drift.affect.intoxication", DriftOwner.Agent, "Drink wears off over the evening.",
                "add(agent(self).affect.intoxication, -1)"),
            Rule("drift.dyad.attraction", DriftOwner.Dyad, "Attraction grows slowly through continued contact.",
                "add(dyad(a, b).attraction, 0.5)"),
            Rule("drift.dyad.closeness", DriftOwner.Dyad, "Closeness grows slowly through continued contact.",
                "add(dyad(a, b).closeness, 0.5)"),
            Rule("drift.couple.satisfaction", DriftOwner.Couple, "A couple's satisfaction drifts down while nothing renews it.",
                "add(couple(a, b).intimacy.satisfaction(a), -1)", "add(couple(a, b).intimacy.satisfaction(b), -1)"),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Rule(string id, DriftOwner owner, string description, params string[] effects)
    {
        var payload = new DriftRule(owner, Applies: "true", PerHour: effects);

        return new ContentPackEntry(
            CatalogKinds.DriftRule,
            id,
            "Global",
            id,
            description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.6 " + id)),
            MigrationCommon.Serialize(payload));
    }
}
