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

    /// <summary>
    /// TERMINAL BASINS NEED SUBSTANCE (2026-11-22): the rung evidence the end state must carry. The ladder's own
    /// <c>CrossingBeats</c> table is the source (<see cref="AgendaStoryletConverter.CrossingRungCodes"/> is the same
    /// ordered list the agenda beats use), so a later rung-set change moves both readers together.
    /// <para>
    /// <b>Two floors, because "early kiss" is not "a crossing".</b> The affair and sanctioned arcs use <c>1c</c> (the
    /// first rung that is a real act rather than pre-touch tension), which is what their own crossing/confession gates
    /// already call a crossing. The DISCOVERY arc uses <c>2b</c>: the measured live session
    /// <c>196885ea-62e0-4b99-ae43-601882928e4c</c> landed <c>1c</c> and <c>1d</c> (steps 4 and 5) and then a prose
    /// <c>discovered</c> on the husband's confrontation (step 6). A <c>1c</c> floor would still close that exact night on
    /// <c>confronted</c>, which is the defect this change exists to remove — the "early kiss" the husband confronts is
    /// 1c/1d. <c>2b</c> is the arc's own <c>crossing</c> milestone ("A crossing": 2b or betrayal-committed), so the
    /// substance bar is the milestone the arc already names, not a second invented threshold.
    /// </para>
    /// </summary>
    private static readonly string AffairCrossing = CrossingFrom("1c");

    /// <summary>The discovery arc's deeper crossing bar (see <see cref="AffairCrossing"/>): 2b or deeper.</summary>
    private static readonly string DiscoveryCrossing = CrossingFrom("2b");

    /// <summary>
    /// What a discovery must have BESIDES the knowledge fact. A <c>discovered</c>/<c>hides-knows</c> fact is a claim
    /// about what the husband knows; on its own it can be written by one confrontation beat over a kiss (the measured
    /// defect). Substance is evidence he could have learned it from: something physical (<c>evidence-found</c>), his own
    /// sustained attention (<c>noticed</c>), a near miss (<c>near-discovery</c>), a betrayal, or a real crossing at
    /// <c>2b</c> or deeper. The facts are bound husband→wife so a background guest's <c>noticed</c> does not satisfy it.
    /// </summary>
    private static readonly string DiscoverySubstance =
        "("
        + Fact("evidence-found", Husband, Wife)
        + " or " + Fact("noticed", Husband, Wife)
        + " or " + Fact("near-discovery", Husband, Wife)
        + " or " + Fact("betrayal-committed", Wife, Other)
        + " or " + DiscoveryCrossing
        // THE CHEATING GRADIENT (2026-11-23): a betrayal ACT is substance in its own right, and it is read by how much of
        // one it was - a discovery about hands or a mouth closes without needing a ladder rung, and the band is the
        // record of what he actually learned. Added to the old bars (never replacing them), so no discovery that used to
        // count stops counting.
        + " or " + BetrayalBand("hands")
        + " or " + BetrayalBand("mouth")
        + " or " + BetrayalBand("sex")
        + ")";

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): the committed act record at one band. The band is derived from the authored
    /// weight by the commit-stage pass (contact &lt; 25, hands 25-44, mouth 45-79, sex 80+), so a reader that says "a real
    /// intimate act" cannot drift from the weight the act was authored with.
    /// </summary>
    private static string BetrayalBand(string band)
        => $"exists(fact('betrayal-act', {{a: wife, band: '{band}'}}))";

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
            // THE CHEATING GRADIENT (2026-11-23): the arc distinguishes what a blowjob is from what intercourse is. A
            // hand/oral act is a crossing (the milestone above); INTERCOURSE is the sex band (betrayal weight 80), and this
            // milestone is the record that the affair was consummated. Additive: an old night without the new fact reads
            // exactly as before.
            Milestone("consummation", "They have sex", false, BetrayalBand("sex")),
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
            // A fling ENDS: the fling must have REACHED A CROSSING and then the night must go on without another step.
            // TERMINAL BASINS NEED SUBSTANCE (2026-11-22): the old `count == 1 and since(...) >= 180` fired on a single
            // pre-touch rung (live session d28f74fa ended after one `ladder.1a`), and it cannot be repaired by adding a
            // crossing to `count == 1`: reaching 1c on the ladder needs 1a and 1b to have landed, so the only one-step
            // state is an EARLY rung. The count was a proxy for "the fling began"; the crossing is the real "began", and
            // `since` over every intimacy-step is the real "ended" (no `code`: any later rung resets the lull). A
            // three-step affair that is still going therefore stays in `hidden-ongoing` (below, ambient); one that has
            // stopped for the threshold is a fling that ended, however many rungs it reached first.
            Basin("fling-ended", "A fling that ends", "ending.fling-ended",
                AffairCrossing
                + " and since(fact('intimacy-step', {a: wife, b: other}), none: 9999) >= 180"),
            // TERMINAL BASINS NEED SUBSTANCE: attachment is a genesis reading with no writer in a night (the measurement
            // test pins that), so this basin is already unreachable by play; it still must not claim a fling that never
            // crossed. Same crossing bar as fling-ended.
            Basin("feelings", "He catches feelings", "ending.feelings",
                "agent(other).disposition.attachment >= 60 and " + AffairCrossing),
            // She RECOMMITS: there must be something to recommit from. `count >= 2` is the recognizer's own `repeat`
            // milestone ("They do it again"); one warm marital beat alone (wife.couple-time writes loyalty-reaffirmed)
            // ended the night before the affair had any substance.
            // TERMINAL BASINS NEED SUBSTANCE (2026-11-22): `count >= 2` counts ANY two rungs and does NOT mean two
            // crossings (1a+1b are both pre-touch; the predicate test pins that). The explicit crossing is the missing
            // half. This basin is placed BEFORE `hidden-ongoing`: a recommitment is a TERMINAL ending, and the ambient
            // ongoing state (count >= 3) would otherwise mask it — a four-step affair with a reaffirmation named
            // `hidden-ongoing` in the inspector and could never surface `recommits` at all.
            Basin("recommits", "She recommits", "ending.recommits",
                "count(fact('intimacy-step', {a: wife, b: other})) >= 2 "
                + "and " + AffairCrossing + " "
                + "and exists(fact('loyalty-reaffirmed', {a: wife, b: husband}))"),
            // COMPLETION-TERMINAL (2026-11-22): hidden-ongoing is an AMBIENT state, not an ending. A three-step affair
            // that is still going is where the arc RESTS; the night ends when the span ends, not because the affair is
            // hidden and ongoing. Live session 8cc80afd closed at beat 7 on this basin with only the affair instantiated.
            Basin("hidden-ongoing", "Hidden ongoing affair", "ending.hidden-ongoing",
                "count(fact('intimacy-step', {a: wife, b: other})) >= 3", ambient: true),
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
            // TERMINAL BASINS NEED SUBSTANCE (2026-11-22): the bare `discovered` fact is what ONE confrontation beat can
            // write over a kiss (live session 196885ea-62e0-4b99-ae43-601882928e4c: 1a/1b/1c/1d at steps 2-5, prose
            // `discovered` at step 6, closing on `confronted`). The discovery must now carry evidence the husband could
            // have learned it from (DiscoverySubstance; the crossing floor there is 2b because 1c/1d is the measured
            // "early kiss"). `discovered` alone and `discovered` over a kiss are both false; evidence/notice/near-miss
            // or a real crossing still closes it.
            Basin("confronted", "Discovered and confronted", "ending.confronted",
                "exists(fact('discovered', {a: husband, b: wife})) and " + DiscoverySubstance),
            // Likewise for the pretence: knowing and hiding it needs the same substance. `hides-knows` is written in
            // both directions by content; the predicate names the husband→wife direction (he knows and hides), so the
            // wife's concealment (`{a: wife, b: husband}`) does not satisfy it.
            Basin("pretends", "He discovers and pretends not to know", "ending.pretends",
                "exists(fact('hides-knows', {a: husband, b: wife})) and " + DiscoverySubstance),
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
            // HUSBAND-DISPOSITION (2026-11-21): the arc now sees the husband ENABLING it and the husband TAKING the sting
            // of it. Both are milestones, not basins: an arc instance exists from the moment he facilitates, but no ending
            // is decided by these facts (see the basins below, which still need a real sanctioned contact).
            Milestone("husband-facilitates", "The husband makes it happen", false,
                "exists(fact('facilitated', {a: husband}))"),
            Milestone("husband-humiliated", "The husband takes the sting of it", true,
                "exists(fact('humiliation', {b: husband}))"),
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
            // TERMINAL BASINS NEED SUBSTANCE (2026-11-22): consent facts are records of permission/arrangement, not of a
            // crossing. A consensual-contact or shared-pleasure fact with only pre-touch rungs is not an arrangement
            // that happened; both basins now require a real crossing (1c or deeper, the same bar the affair arc uses).
            Basin("open", "An open arrangement", "ending.open",
                "agent(husband).disposition.compersion >= 60 "
                + "and exists(fact('consensual-contact', {a: wife, b: other})) "
                + "and not exists(fact('shared-pleasure', {a: husband, b: wife})) "
                + "and " + AffairCrossing),
            Basin("joins", "The husband joins in", "ending.joins",
                "exists(fact('shared-pleasure', {a: husband, b: wife})) and " + AffairCrossing),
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

    private static Basin Basin(string id, string label, string ending, string predicate, bool ambient = false)
        => new(id, label, ending, predicate, ["closing:" + id], ambient);

    private static string Fact(string factTypeId, string a, string b)
        => $"exists(fact('{factTypeId}', {{a: {a}, b: {b}}}))";

    /// <summary>A fact pattern that names only the actor, for events whose partner is not fixed.</summary>
    private static string FactOf(string factTypeId, string a)
        => $"exists(fact('{factTypeId}', {{a: {a}}}))";

    private static string Any(params string[] disjuncts) => string.Join(" or ", disjuncts);

    /// <summary>
    /// The CEL disjunction over the pair's landed rungs at or after <paramref name="firstRung"/>. The rung set is
    /// <see cref="AgendaStoryletConverter.CrossingRungCodes"/> — the same ordered 1c..8g list the agenda beats' crossing
    /// evidence uses — so the recognizer and the storylet gates cannot drift. The codes are enumerated because CEL has
    /// no ordered string comparison; <paramref name="firstRung"/> is compared with the same ordinal order the ladder
    /// uses everywhere else.
    /// </summary>
    private static string CrossingFrom(string firstRung)
    {
        var parts = new List<string>();
        foreach (var code in AgendaStoryletConverter.CrossingRungCodes)
        {
            if (string.CompareOrdinal(code, firstRung) >= 0)
            {
                parts.Add(Intimacy(code));
            }
        }

        return "(" + string.Join(" or ", parts) + ")";
    }

    private static string Intimacy(string code)
        => $"exists(fact('intimacy-step', {{a: wife, b: other, code: '{code}'}}))";
}
