using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-7 (G): the genesis seed rules (CONTENT-S2 section 3.16). A <c>NeedSeed</c>/<c>AffectSeed</c> rule names a bare agent
/// dimension as its <c>target</c> and a CEL <c>value</c> evaluated once per agent with <c>self</c> bound. Without these
/// rules the needs and the transient affects would genesis at zero for every character.
/// </summary>
public static class GenesisRuleConverter
{
    private sealed record SeedSpec(string Id, GenesisRuleKind Kind, string Target, string Value, string Description);

    private static readonly IReadOnlyList<SeedSpec> Specs =
    [
        new("seed.need.intimacy", GenesisRuleKind.NeedSeed, "need.intimacy", "55", "How much closeness she needs."),
        new("seed.need.sexual", GenesisRuleKind.NeedSeed, "need.sexual", "50", "How much sexual release she needs."),
        new("seed.need.attention", GenesisRuleKind.NeedSeed, "need.attention", "50", "How much attention she needs."),
        new("seed.need.validation", GenesisRuleKind.NeedSeed, "need.validation", "50", "How much she needs to be told she matters."),
        new("seed.need.novelty", GenesisRuleKind.NeedSeed, "need.novelty", "45", "How much she needs something new."),
        new("seed.affect.arousal", GenesisRuleKind.AffectSeed, "affect.arousal", "25", "How aroused she is at the start."),
        new("seed.affect.guilt", GenesisRuleKind.AffectSeed, "affect.guilt", "10", "How guilty she feels at the start."),
        new("seed.affect.thrill", GenesisRuleKind.AffectSeed, "affect.thrill", "30", "How thrilled she is at the start."),
        new("seed.affect.tension", GenesisRuleKind.AffectSeed, "affect.tension", "25", "How tense she is at the start."),
        new("seed.affect.jealousy", GenesisRuleKind.AffectSeed, "affect.jealousy", "10", "How jealous she is at the start."),
        new("seed.affect.intoxication", GenesisRuleKind.AffectSeed, "affect.intoxication", "0", "How drunk she is at the start."),
        new("seed.affect.confidence", GenesisRuleKind.AffectSeed, "affect.confidence", "50", "How confident she feels at the start."),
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

    private static ContentPackEntry Rule(SeedSpec spec)
    {
        var payload = new GenesisRule(
            RuleKind: spec.Kind,
            Target: spec.Target,
            Value: spec.Value,
            Predicate: null,
            Code: null,
            Message: null,
            Resolutions: null);

        return new ContentPackEntry(
            CatalogKinds.GenesisRule,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.16 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
