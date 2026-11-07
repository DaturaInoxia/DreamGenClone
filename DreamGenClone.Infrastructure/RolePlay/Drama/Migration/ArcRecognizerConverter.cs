using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4 (G): the three S2 arc recognizers (B-193 DESIGN-SPEC section 7.2, CONTENT-S2 section 3.4). Each declares its
/// role bindings, the milestone fact patterns it watches, the named basins with their O-15 ending, and the required
/// unnamed basin. Basins are CEL predicates over facts and state; nothing reads them during selection.
/// </summary>
public static class ArcRecognizerConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>
        {
            Affair(),
            Discovery(),
            Sanctioned(),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Affair()
    {
        var roles = new[]
        {
            new ArcRole(Wife, "true"),
            new ArcRole(Other, "true"),
            new ArcRole(Husband, "true"),
        };

        var milestones = new[]
        {
            Milestone("first-flirt", "A first flirtation", false, Fact("desire-spoken", Wife, Other)),
            Milestone("first-private-moment", "A first private moment", false, Fact("stepped-out", Wife, Other)),
            Milestone("first-kiss", "A first kiss", false, Intimacy("1c")),
            Milestone("crossing", "A crossing", false, Intimacy("2b")),
            Milestone("repeat", "They do it again", true, "count(fact('intimacy-step', {a: wife, b: other})) >= 2"),
            Milestone("lie", "A lie to the husband", true, Fact("lied", Wife, Husband)),
            Milestone("confession", "A confession", false, Fact("confessed", Wife, Husband)),
            Milestone("recommitment", "A recommitment", false, Fact("loyalty-reaffirmed", Wife, Husband)),
        };

        var basins = new[]
        {
            Basin("fling-ended", "A fling that ends", "ending.fling-ended",
                "count(fact('intimacy-step', {a: wife, b: other})) == 1"),
            Basin("feelings", "He catches feelings", "ending.feelings",
                "agent(other).disposition.attachment >= 60"),
            Basin("hidden-ongoing", "Hidden ongoing affair", "ending.hidden-ongoing",
                "count(fact('intimacy-step', {a: wife, b: other})) >= 3"),
            Basin("recommits", "She recommits", "ending.recommits",
                "exists(fact('loyalty-reaffirmed', {a: wife, b: husband}))"),
        };

        return Entry("arc.affair", "The affair (wife x other man)",
            "Tracks the pair escalation from first flirtation to a crossing, a lie, and a confession, ending in a fling, "
            + "feelings, a hidden ongoing affair, or a recommitment.",
            roles, milestones, basins, "Nothing happened between them.");
    }

    private static ContentPackEntry Discovery()
    {
        var roles = new[]
        {
            new ArcRole(Husband, "true"),
            new ArcRole(Wife, "true"),
            new ArcRole(Other, "true"),
        };

        var milestones = new[]
        {
            Milestone("suspicion", "A suspicion forms", false, Fact("suspected", Husband, Wife)),
            Milestone("near-discovery", "A near miss", true, Fact("near-discovery", Husband, Wife)),
            Milestone("evidence", "Evidence turns up", false, Fact("evidence-found", Husband, Wife)),
            Milestone("discovery", "Discovery", false, Fact("discovered", Husband, Wife)),
        };

        var basins = new[]
        {
            Basin("confronted", "Discovered and confronted", "ending.confronted",
                "exists(fact('discovered', {a: husband, b: wife}))"),
            Basin("pretends", "He discovers and pretends not to know", "ending.pretends",
                "exists(fact('hides-knows', {a: husband, b: wife}))"),
        };

        return Entry("arc.discovery", "Discovery (husband x wife x other man)",
            "Tracks the husband's suspicion and what he learns; ends in a confrontation or in pretending not to know.",
            roles, milestones, basins, "The husband never found out.");
    }

    private static ContentPackEntry Sanctioned()
    {
        var roles = new[]
        {
            new ArcRole(Wife, "true"),
            new ArcRole(Husband, "true"),
            new ArcRole(Other, "true"),
        };

        var milestones = new[]
        {
            Milestone("husband-allows", "The husband allows it", false, "agent(husband).disposition.compersion >= 60"),
            Milestone("first-sanctioned", "A first sanctioned night", false, Fact("consensual-contact", Wife, Other)),
            Milestone("husband-joins", "The husband joins in", false, Fact("shared-pleasure", Husband, Wife)),
        };

        var basins = new[]
        {
            Basin("open", "An open arrangement", "ending.open",
                "agent(husband).disposition.compersion >= 60"),
            Basin("joins", "The husband joins in", "ending.joins",
                "exists(fact('shared-pleasure', {a: husband, b: wife}))"),
        };

        return Entry("arc.sanctioned", "A sanctioned arrangement (couple x other man)",
            "Tracks a sanctioned arrangement: the husband allows it, and may join in.",
            roles, milestones, basins, "The arrangement never happened.");
    }

    private static ContentPackEntry Entry(
        string id,
        string title,
        string description,
        IReadOnlyList<ArcRole> roles,
        IReadOnlyList<Milestone> milestones,
        IReadOnlyList<Basin> basins,
        string unnamedLabel)
    {
        var payload = new ArcRecognizer(
            Roles: roles,
            Milestones: milestones,
            Episode: null,
            Basins: basins,
            UnnamedBasin: new UnnamedBasin(unnamedLabel, ["closing:" + id]));

        return new ContentPackEntry(
            CatalogKinds.ArcRecognizer,
            id,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 7.2 " + id)),
            MigrationCommon.Serialize(payload));
    }

    private static Milestone Milestone(string id, string label, bool repeatable, string factPattern)
        => new(id, label, repeatable, factPattern);

    private static Basin Basin(string id, string label, string ending, string predicate)
        => new(id, label, ending, predicate, ["closing:" + id]);

    private static string Fact(string factTypeId, string a, string b)
        => $"exists(fact('{factTypeId}', {{a: {a}, b: {b}}}))";

    private static string Intimacy(string code)
        => $"exists(fact('intimacy-step', {{a: wife, b: other, code: '{code}'}}))";
}
