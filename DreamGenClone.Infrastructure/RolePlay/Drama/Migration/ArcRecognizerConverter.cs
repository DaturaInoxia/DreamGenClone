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
            // W4: desire-spoken is now keyed (wife, other) by every writer, so a spoken desire or a spoken-about desire
            // starts the arc whichever of the two spoke; the wife noticing him is the lighter first move.
            Milestone("first-flirt", "A first flirtation", false,
                Any(Fact("desire-spoken", Wife, Other), Fact("wife-desire-others", Wife, Other), Fact("noticed", Wife, Other))),
            Milestone("first-private-moment", "A first private moment", false, Fact("stepped-out", Wife, Other)),
            Milestone("first-kiss", "A first kiss", false, Intimacy("1c")),
            Milestone("crossing", "A crossing", false, Any(Intimacy("2b"), Fact("betrayal-committed", Wife, Other))),
            Milestone("repeat", "They do it again", true, "count(fact('intimacy-step', {a: wife, b: other})) >= 2"),
            Milestone("lie", "A lie to the husband", true, Any(Fact("lied", Wife, Husband), Fact("excuse-cover", Wife, Husband))),
            Milestone("confession", "A confession", false, Fact("confessed", Wife, Husband)),
            Milestone("recommitment", "A recommitment", false, Fact("loyalty-reaffirmed", Wife, Husband)),
            // W3: the arc can see that an advance was refused, so a failed flirt/escalation is not a dead end.
            Milestone("refused", "An advance was refused", true, "exists(fact('advance-refused', {a: wife}))"),
            // W4: a theme's reset facts are the affair's aftermath, and the world's last party beat is the morning after.
            Milestone("aftermath", "The aftermath", false,
                Any(
                    FactOf("deep-regret", Wife),
                    FactOf("guilt-suppressed", Wife),
                    FactOf("emotional-surrender", Wife),
                    FactOf("emotional-transference", Wife))),
            Milestone("morning-after", "The morning after", false, "exists(fact('scene-beat', {code: 'world.morning'}))"),
        };

        var basins = new[]
        {
            // A fling ENDS: it needs the fling to have begun (exactly one step) and then a stretch of the night with no
            // further step - the `since` age over every intimacy-step for the pair (no `code`, so any rung counts), not
            // the number of steps. `count == 1` alone fired on the first step, i.e. on the fling starting. The count also
            // keeps a three-step affair on `hidden-ongoing` (the next basin) instead of ending it here.
            Basin("fling-ended", "A fling that ends", "ending.fling-ended",
                "count(fact('intimacy-step', {a: wife, b: other})) == 1 "
                + "and since(fact('intimacy-step', {a: wife, b: other}), none: 9999) >= 180"),
            Basin("feelings", "He catches feelings", "ending.feelings",
                "agent(other).disposition.attachment >= 60"),
            Basin("hidden-ongoing", "Hidden ongoing affair", "ending.hidden-ongoing",
                "count(fact('intimacy-step', {a: wife, b: other})) >= 3"),
            // She RECOMMITS: there must be something to recommit from. `count >= 2` is the recognizer's own `repeat`
            // milestone ("They do it again"); one warm marital beat alone (wife.couple-time writes loyalty-reaffirmed)
            // ended the night before the affair had any substance.
            Basin("recommits", "She recommits", "ending.recommits",
                "count(fact('intimacy-step', {a: wife, b: other})) >= 2 "
                + "and exists(fact('loyalty-reaffirmed', {a: wife, b: husband}))"),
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
            // W4: the husband's ordinary agendas now feed his suspicion (what he noticed, and the wife/husband tension),
            // and his confrontation milestone reads the two things a confrontation does: ask directly or tell her.
            Milestone("suspicion", "A suspicion forms", false,
                Any(
                    Fact("suspected", Husband, Wife),
                    "exists(fact('noticed', {a: husband}))",
                    Fact("tension-spike", Wife, Husband))),
            Milestone("confrontation", "He says it out loud", false,
                Any(
                    "exists(fact('asked', {a: husband, b: wife}))",
                    "exists(fact('told', {a: husband, b: wife}))")),
            Milestone("near-discovery", "A near miss", true, Fact("near-discovery", Husband, Wife)),
            Milestone("evidence", "Evidence turns up", false, Fact("evidence-found", Husband, Wife)),
            Milestone("discovery", "Discovery", false, Fact("discovered", Husband, Wife)),
            Milestone("refused", "His attempt was refused", true, "exists(fact('advance-refused', {a: husband}))"),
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
            // W4: the stag/ threesome theme facts had no consumer. They ARE the shared arrangement's phases: mutual
            // engagement, the husband's arousal, the exclusion he feels, and the no-exclusion afterwards.
            Milestone("shared", "They share it", false,
                Any(
                    Fact("mutual-engagement", Husband, Wife),
                    Fact("no-exclusion", Husband, Wife),
                    Fact("husband-arousal", Husband, Wife),
                    Fact("exclusion-felt", Husband, Wife))),
            Milestone("refused", "The other man was refused", true, "exists(fact('advance-refused', {a: other}))"),
        };

        var basins = new[]
        {
            // An OPEN arrangement: the husband's standing compersion is the arc's premise (it is also the
            // `husband-allows` milestone), so it cannot also be its ending. It fired the closing on the first
            // recognition pass after ANY fact-backed milestone created the instance - live session 2922374f rested in
            // `open` after the other man's refusal, with no sanctioned contact at all. The arrangement is open once
            // something has actually happened under the sanction (`first-sanctioned`); when he joins in, the next basin
            // names the ending instead.
            Basin("open", "An open arrangement", "ending.open",
                "agent(husband).disposition.compersion >= 60 "
                + "and exists(fact('consensual-contact', {a: wife, b: other})) "
                + "and not exists(fact('shared-pleasure', {a: husband, b: wife}))"),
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

    /// <summary>A fact pattern that names only the actor, for events whose partner is not fixed.</summary>
    private static string FactOf(string factTypeId, string a)
        => $"exists(fact('{factTypeId}', {{a: {a}}}))";

    private static string Any(params string[] disjuncts) => string.Join(" or ", disjuncts);

    private static string Intimacy(string code)
        => $"exists(fact('intimacy-step', {{a: wife, b: other, code: '{code}'}}))";
}
